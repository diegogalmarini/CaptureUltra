"""Análisis, formato y traducción de atajos de teclado entre nombres legibles, Qt y Win32 VK."""

from __future__ import annotations

from dataclasses import dataclass

from PySide6.QtCore import Qt
from PySide6.QtGui import QKeyEvent

VK_SHIFT = 0x10
VK_CONTROL = 0x11
VK_MENU = 0x12
VK_LWIN = 0x5B
VK_RWIN = 0x5C
VK_SNAPSHOT = 0x2C

MODIFIER_VKS = {
    VK_SHIFT,
    0xA0,  # LSHIFT
    0xA1,  # RSHIFT
    VK_CONTROL,
    0xA2,  # LCONTROL
    0xA3,  # RCONTROL
    VK_MENU,
    0xA4,  # LMENU
    0xA5,  # RMENU
    VK_LWIN,
    VK_RWIN,
}

# Tabla canónica nombre -> código Win32 VK
NAME_TO_VK: dict[str, int] = {
    "PrintScreen": VK_SNAPSHOT,
    "Insert": 0x2D,
    "Delete": 0x2E,
    "Home": 0x24,
    "End": 0x23,
    "PageUp": 0x21,
    "PageDown": 0x22,
    "Space": 0x20,
    "Tab": 0x09,
    "Pause": 0x13,
    "ScrollLock": 0x91,
    "Up": 0x26,
    "Down": 0x28,
    "Left": 0x25,
    "Right": 0x27,
}

for _i in range(26):
    _ch = chr(ord("A") + _i)
    NAME_TO_VK[_ch] = ord(_ch)

for _i in range(10):
    _d = str(_i)
    NAME_TO_VK[_d] = ord(_d)

for _f in range(1, 25):
    NAME_TO_VK[f"F{_f}"] = 0x6F + _f  # F1=0x70 .. F24=0x87

ALIASES: dict[str, str] = {
    "prtsc": "PrintScreen",
    "prtscr": "PrintScreen",
    "print": "PrintScreen",
    "printscreen": "PrintScreen",
    "imppant": "PrintScreen",
    "imp pant": "PrintScreen",
    "imprpant": "PrintScreen",
    "snapshot": "PrintScreen",
    "ins": "Insert",
    "del": "Delete",
    "supr": "Delete",
    "pgup": "PageUp",
    "pgdn": "PageDown",
    "esc": "Escape",
    "ctrl": "Ctrl",
    "control": "Ctrl",
    "alt": "Alt",
    "shift": "Shift",
    "mayus": "Shift",
    "win": "Win",
    "super": "Win",
    "meta": "Win",
}

DISPLAY_NAMES: dict[str, str] = {
    "PrintScreen": "Imp Pant",
    "Insert": "Insert",
    "Delete": "Supr",
    "Space": "Espacio",
    "PageUp": "Re Pág",
    "PageDown": "Av Pág",
    "Home": "Inicio",
    "End": "Fin",
}

QT_KEY_TO_NAME: dict[int, str] = {
    Qt.Key.Key_Print: "PrintScreen",
    Qt.Key.Key_SysReq: "PrintScreen",
    Qt.Key.Key_Insert: "Insert",
    Qt.Key.Key_Delete: "Delete",
    Qt.Key.Key_Home: "Home",
    Qt.Key.Key_End: "End",
    Qt.Key.Key_PageUp: "PageUp",
    Qt.Key.Key_PageDown: "PageDown",
    Qt.Key.Key_Space: "Space",
    Qt.Key.Key_Tab: "Tab",
    Qt.Key.Key_Pause: "Pause",
    Qt.Key.Key_ScrollLock: "ScrollLock",
    Qt.Key.Key_Up: "Up",
    Qt.Key.Key_Down: "Down",
    Qt.Key.Key_Left: "Left",
    Qt.Key.Key_Right: "Right",
}

for _i in range(26):
    QT_KEY_TO_NAME[int(Qt.Key.Key_A) + _i] = chr(ord("A") + _i)
for _i in range(10):
    QT_KEY_TO_NAME[int(Qt.Key.Key_0) + _i] = str(_i)
for _f in range(1, 25):
    QT_KEY_TO_NAME[int(Qt.Key.Key_F1) + (_f - 1)] = f"F{_f}"


@dataclass(frozen=True)
class ParsedHotkey:
    """Representación normalizada de un atajo de teclado."""

    canonical: str
    vk: int
    ctrl: bool = False
    alt: bool = False
    shift: bool = False
    win: bool = False

    def display(self) -> str:
        return format_hotkey_display(self.canonical)


def _normalize_token(token: str) -> str:
    cleaned = token.strip()
    if not cleaned:
        return ""
    low = cleaned.lower()
    if low in ALIASES:
        return ALIASES[low]
    for name in NAME_TO_VK:
        if name.lower() == low:
            return name
    return cleaned


def parse_hotkey(spec: str) -> ParsedHotkey | None:
    """Convierte una cadena tipo 'Ctrl+Shift+S' o 'PrintScreen' a ParsedHotkey."""
    if not spec or not spec.strip():
        return None

    parts = [p for p in spec.replace(" ", "").split("+") if p]
    # Caso especial: 'Imp Pant' con espacio antes de normalizar
    if not parts:
        return None
    if len(parts) == 1 and spec.strip().lower() in ALIASES:
        parts = [spec.strip()]

    ctrl = alt = shift = win = False
    main_key: str | None = None

    for raw in parts:
        norm = _normalize_token(raw)
        if norm == "Ctrl":
            ctrl = True
        elif norm == "Alt":
            alt = True
        elif norm == "Shift":
            shift = True
        elif norm == "Win":
            win = True
        elif norm in NAME_TO_VK:
            if main_key is not None:
                return None
            main_key = norm
        else:
            return None

    if main_key is None:
        return None

    canonical_parts: list[str] = []
    if ctrl:
        canonical_parts.append("Ctrl")
    if alt:
        canonical_parts.append("Alt")
    if shift:
        canonical_parts.append("Shift")
    if win:
        canonical_parts.append("Win")
    canonical_parts.append(main_key)

    return ParsedHotkey(
        canonical="+".join(canonical_parts),
        vk=NAME_TO_VK[main_key],
        ctrl=ctrl,
        alt=alt,
        shift=shift,
        win=win,
    )


def format_hotkey_display(spec: str) -> str:
    """Formatea un atajo para mostrarlo en español (ej. 'PrintScreen' -> 'Imp Pant')."""
    parsed = parse_hotkey(spec)
    if parsed is None:
        return "Sin asignar"
    tokens = parsed.canonical.split("+")
    pretty = [DISPLAY_NAMES.get(t, t) for t in tokens]
    return " + ".join(pretty)


def qt_key_event_to_spec(event: QKeyEvent) -> str | None:
    """Convierte un QKeyEvent en una cadena canónica de atajo si contiene tecla principal válida."""
    key = event.key()
    # Ignorar si solo se pulsó un modificador o Escape
    if key in (
        Qt.Key.Key_Control,
        Qt.Key.Key_Shift,
        Qt.Key.Key_Alt,
        Qt.Key.Key_AltGr,
        Qt.Key.Key_Meta,
        Qt.Key.Key_Escape,
        Qt.Key.Key_unknown,
    ):
        return None

    main_name = QT_KEY_TO_NAME.get(key)
    if not main_name and event.nativeVirtualKey() == VK_SNAPSHOT:
        main_name = "PrintScreen"
    if not main_name:
        return None

    mods = event.modifiers()
    parts: list[str] = []
    if mods & Qt.KeyboardModifier.ControlModifier:
        parts.append("Ctrl")
    if mods & Qt.KeyboardModifier.AltModifier:
        parts.append("Alt")
    if mods & Qt.KeyboardModifier.ShiftModifier:
        parts.append("Shift")
    if mods & Qt.KeyboardModifier.MetaModifier:
        parts.append("Win")
    parts.append(main_name)

    parsed = parse_hotkey("+".join(parts))
    return parsed.canonical if parsed else None
