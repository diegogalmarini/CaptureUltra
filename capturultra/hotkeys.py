"""Gestor de atajos globales en Windows mediante hook de bajo nivel WH_KEYBOARD_LL."""

from __future__ import annotations

import ctypes
import ctypes.wintypes as wintypes
import threading
from typing import Iterable

from PySide6.QtCore import QObject, Signal

from capturultra.hotkey_parser import (
    MODIFIER_VKS,
    VK_CONTROL,
    VK_LWIN,
    VK_MENU,
    VK_RWIN,
    VK_SHIFT,
    ParsedHotkey,
    parse_hotkey,
)

WH_KEYBOARD_LL = 13
WM_KEYDOWN = 0x0100
WM_KEYUP = 0x0101
WM_SYSKEYDOWN = 0x0104
WM_SYSKEYUP = 0x0105
WM_QUIT = 0x0012
LLKHF_INJECTED = 0x00000010

# Tipos seguros para Windows 64 bits
LRESULT = ctypes.c_ssize_t
WPARAM = ctypes.c_size_t
LPARAM = ctypes.c_ssize_t
HHOOK = ctypes.c_void_p
HINSTANCE = ctypes.c_void_p
ULONG_PTR = ctypes.c_size_t


class KBDLLHOOKSTRUCT(ctypes.Structure):
    _fields_ = [
        ("vkCode", wintypes.DWORD),
        ("scanCode", wintypes.DWORD),
        ("flags", wintypes.DWORD),
        ("time", wintypes.DWORD),
        ("dwExtraInfo", ULONG_PTR),
    ]


HOOKPROC = ctypes.WINFUNCTYPE(LRESULT, ctypes.c_int, WPARAM, LPARAM)

_user32 = ctypes.WinDLL("user32", use_last_error=True)
_kernel32 = ctypes.WinDLL("kernel32", use_last_error=True)

_user32.SetWindowsHookExW.argtypes = [ctypes.c_int, HOOKPROC, HINSTANCE, wintypes.DWORD]
_user32.SetWindowsHookExW.restype = HHOOK

_user32.CallNextHookEx.argtypes = [HHOOK, ctypes.c_int, WPARAM, LPARAM]
_user32.CallNextHookEx.restype = LRESULT

_user32.UnhookWindowsHookEx.argtypes = [HHOOK]
_user32.UnhookWindowsHookEx.restype = wintypes.BOOL

_user32.GetMessageW.argtypes = [ctypes.POINTER(wintypes.MSG), wintypes.HWND, wintypes.UINT, wintypes.UINT]
_user32.GetMessageW.restype = wintypes.BOOL

_user32.TranslateMessage.argtypes = [ctypes.POINTER(wintypes.MSG)]
_user32.TranslateMessage.restype = wintypes.BOOL

_user32.DispatchMessageW.argtypes = [ctypes.POINTER(wintypes.MSG)]
_user32.DispatchMessageW.restype = LRESULT

_user32.PostThreadMessageW.argtypes = [wintypes.DWORD, wintypes.UINT, WPARAM, LPARAM]
_user32.PostThreadMessageW.restype = wintypes.BOOL

_user32.GetAsyncKeyState.argtypes = [ctypes.c_int]
_user32.GetAsyncKeyState.restype = ctypes.c_short

_kernel32.GetCurrentThreadId.argtypes = []
_kernel32.GetCurrentThreadId.restype = wintypes.DWORD


def _is_vk_pressed(vk: int) -> bool:
    return bool(_user32.GetAsyncKeyState(vk) & 0x8000)


class GlobalHotkeyManager(QObject):
    """Escucha atajos globales (incluyendo Imp Pant) en segundo plano sin bloquear el sistema."""

    triggered = Signal(str)
    hook_error = Signal(str)

    def __init__(self, parent: QObject | None = None) -> None:
        super().__init__(parent)
        self._lock = threading.Lock()
        self._hotkeys: list[ParsedHotkey] = []
        self._paused = False
        self._thread: threading.Thread | None = None
        self._thread_id: int = 0
        self._hook_handle: HHOOK | None = None
        self._hook_proc: HOOKPROC | None = None
        self._ready_event = threading.Event()
        self._running = False
        self._consumed_vks: set[int] = set()
        self._active_down_vks: set[int] = set()

    def set_hotkeys(self, specs: Iterable[str]) -> list[ParsedHotkey]:
        parsed: list[ParsedHotkey] = []
        seen: set[str] = set()
        for spec in specs:
            p = parse_hotkey(spec)
            if p and p.canonical not in seen:
                parsed.append(p)
                seen.add(p.canonical)
        with self._lock:
            self._hotkeys = parsed
        return parsed

    def set_paused(self, paused: bool) -> None:
        with self._lock:
            self._paused = bool(paused)
            if paused:
                self._active_down_vks.clear()

    def is_running(self) -> bool:
        return self._running and self._hook_handle is not None

    def start(self) -> bool:
        if self._thread is not None and self._thread.is_alive():
            return self.is_running()
        self._ready_event.clear()
        self._thread = threading.Thread(target=self._run_loop, name="CapturUltraHotkeyThread", daemon=True)
        self._thread.start()
        self._ready_event.wait(timeout=2.0)
        return self.is_running()

    def stop(self) -> None:
        tid = self._thread_id
        if tid:
            _user32.PostThreadMessageW(tid, WM_QUIT, 0, 0)
        if self._thread is not None and self._thread.is_alive():
            self._thread.join(timeout=2.0)
        self._thread = None
        self._thread_id = 0
        self._running = False

    def _match_hotkey(self, vk: int) -> ParsedHotkey | None:
        if vk in MODIFIER_VKS:
            return None
        ctrl = _is_vk_pressed(VK_CONTROL)
        alt = _is_vk_pressed(VK_MENU)
        shift = _is_vk_pressed(VK_SHIFT)
        win = _is_vk_pressed(VK_LWIN) or _is_vk_pressed(VK_RWIN)

        with self._lock:
            if self._paused:
                return None
            candidates = list(self._hotkeys)

        for hk in candidates:
            if hk.vk == vk and hk.ctrl == ctrl and hk.alt == alt and hk.shift == shift and hk.win == win:
                return hk
        return None

    def _run_loop(self) -> None:
        self._thread_id = int(_kernel32.GetCurrentThreadId())

        def low_level_callback(nCode: int, wParam: int, lParam: int) -> int:
            if nCode >= 0 and lParam:
                kb = ctypes.cast(lParam, ctypes.POINTER(KBDLLHOOKSTRUCT)).contents
                # Ignorar eventos sintéticos inyectados
                if not (kb.flags & LLKHF_INJECTED):
                    vk = int(kb.vkCode)
                    if wParam in (WM_KEYDOWN, WM_SYSKEYDOWN):
                        if vk in self._consumed_vks:
                            return 1
                        if vk not in self._active_down_vks:
                            matched = self._match_hotkey(vk)
                            if matched is not None:
                                self._active_down_vks.add(vk)
                                self._consumed_vks.add(vk)
                                self.triggered.emit(matched.canonical)
                                return 1
                    elif wParam in (WM_KEYUP, WM_SYSKEYUP):
                        self._active_down_vks.discard(vk)
                        if vk in self._consumed_vks:
                            self._consumed_vks.discard(vk)
                            return 1

            return int(_user32.CallNextHookEx(self._hook_handle, nCode, wParam, lParam))

        # Conservar referencia viva al callback mientras el hook esté instalado
        self._hook_proc = HOOKPROC(low_level_callback)
        self._hook_handle = _user32.SetWindowsHookExW(WH_KEYBOARD_LL, self._hook_proc, None, 0)
        if not self._hook_handle:
            err = ctypes.get_last_error()
            self._running = False
            self._ready_event.set()
            self.hook_error.emit(f"No se pudo instalar el hook de teclado (error Win32 {err}).")
            return

        self._running = True
        self._ready_event.set()

        msg = wintypes.MSG()
        while _user32.GetMessageW(ctypes.byref(msg), None, 0, 0) > 0:
            _user32.TranslateMessage(ctypes.byref(msg))
            _user32.DispatchMessageW(ctypes.byref(msg))

        if self._hook_handle:
            _user32.UnhookWindowsHookEx(self._hook_handle)
            self._hook_handle = None
        self._hook_proc = None
        self._running = False
