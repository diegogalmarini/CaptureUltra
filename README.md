<p align="center">
  <img src="assets/capturultra.png" alt="CaptureUltra logo" width="110">
</p>

<h1 align="center">CaptureUltra</h1>

<p align="center">
  <strong>~230 KB native screenshot, Liquid Glass annotation &amp; local OCR utility for Windows.</strong><br>
  Inspired by classic LightShot speed — 100% local, zero ads, zero tracking, MIT open source.
</p>

<p align="center">
  <a href="https://captureultra.com">Website (captureultra.com)</a> ·
  <a href="https://github.com/diegogalmarini/captureultra/releases/latest">Download Latest Release</a> ·
  <a href="https://captureultra.com/#support">Support the Creator</a>
</p>

---

<p align="center">
  <img src="website/assets/preview-light.png" alt="CaptureUltra Liquid Glass overlay" width="760">
</p>

## Why CaptureUltra?

- **Tiny native footprint (~230 KB)**: Single Windows executable compiled directly with `csc.exe`. 15× smaller than LightShot (~3.5 MB).
- **100% private & offline**: Never uploads screenshots to the cloud.
- **Built-in local OCR (`O`)**: Uses Windows' native offline OCR engine with automatic language detection (`es`, `en`, etc.) and auto-copy to clipboard.
- **Instant privacy blur (`B`)**: Gaussian blur or block pixelation (right-click icon to toggle).
- **Apple Liquid Glass floating bars**: Pencil (`P`), Line (`L`), Arrow (`A`, Shift 45° snap), Rectangle (`R`), Blur (`B`), Text (`T`), Undo (`Ctrl+Z`), OCR (`O`), Copy (`Ctrl+C`), Save (`Ctrl+S`).
- **Live scroll-wheel brush sizing**: Roll mouse wheel anytime to adjust stroke or blur diameter with a live circle indicator.
- **Global `PrintScreen` hook** (`RegisterHotKey` + `WH_KEYBOARD_LL` fallback) + customizable secondary shortcut (`Ctrl+Shift+4`).

## Install on Windows 10 / 11

1. Download **`CaptureUltra.exe`** (standalone portable) or **`CaptureUltra-Windows-x64.zip`** from [Releases](https://github.com/diegogalmarini/captureultra/releases/latest).
2. To install into Start Menu and auto-start with Windows, extract the ZIP and run **`Instalar-CaptureUltra.cmd`**.
3. Press **`PrintScreen` (`Imp Pant`)** anytime.

> **Note on SmartScreen**: Unsigned open-source builds may trigger a one-time SmartScreen prompt until reputation builds. Every release includes `SHA256SUMS.txt` and you can build from source in 3 seconds below.

## Build & Verify from Source

```powershell
# Compile ~230 KB native Windows executable
powershell -NoProfile -ExecutionPolicy Bypass -File .\native-csharp\build.ps1

# Run automated verification (Gaussian/pixel blur, local WinRT OCR, hotkeys, icon checks)
$p = Start-Process -FilePath .\native-csharp\dist\CaptureUltra.exe -ArgumentList "--self-test", ".\native-csharp\selftest_report.txt" -Wait -PassThru
Get-Content .\native-csharp\selftest_report.txt
```

The repository also retains the original Python + PySide6 reference prototype under `capturultra/` (`pytest` suite) and the Cloudflare Pages static site under `website/`.

## Roadmap

- **Windows 10 / 11 (x64)**: Ready (~230 KB native C#).
- **macOS (Apple Silicon / Intel)**: Planned — lightweight native Swift + AppKit + Apple Vision local OCR (free open-source).
- **Linux (X11 / Wayland)**: Planned — lightweight native build with Tesseract OCR (free open-source).

## License

MIT — see [LICENSE](LICENSE).
