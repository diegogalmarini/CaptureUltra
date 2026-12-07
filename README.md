<p align="center">
  <img src="assets/capturultra.png" alt="CaptureUltra logo" width="110">
</p>

<h1 align="center">CaptureUltra</h1>

<p align="center">
  <strong>I couldn't find the perfect ~230 KB local screenshot &amp; OCR utility — so I built it.</strong><br>
  100% local, zero ads, zero tracking, Apple Liquid Glass tools, MIT open source.
</p>

<p align="center">
  <a href="https://captureultra.com">Website (captureultra.com)</a> ·
  <a href="https://github.com/diegogalmarini/CaptureUltra/releases/latest">Download Latest Release</a> ·
  <a href="https://captureultra.com/#suggestions">Suggestions</a> ·
  <a href="https://captureultra.com/#support">Support the Creator</a>
</p>

---

<p align="center">
  <img src="website/assets/preview-light.png" alt="CaptureUltra Liquid Glass overlay" width="760">
</p>

## Why CaptureUltra?

- **Tiny native footprint (~230 KB)**: Single Windows executable compiled directly with `csc.exe`. Under a quarter of a megabyte — 15× lighter than typical screenshot apps, with zero Electron or background updater bloat.
- **100% private & offline**: Never uploads screenshots to the cloud.
- **Built-in local OCR (`O`)**: Uses Windows' native offline OCR engine with automatic language detection (`es`, `en`, etc.) and auto-copy to clipboard.
- **Instant privacy blur (`B`)**: Gaussian blur or block pixelation (right-click icon to toggle).
- **Apple Liquid Glass floating bars**: Pencil (`P`), Line (`L`), Arrow (`A`, Shift 45° snap), Rectangle (`R`), Blur (`B`), Text (`T`), Undo (`Ctrl+Z`), OCR (`O`), Copy (`Ctrl+C`), Save (`Ctrl+S`).
- **Live scroll-wheel brush sizing**: Roll mouse wheel anytime to adjust stroke or blur diameter with a live circle indicator.
- **Global `PrintScreen` hook** (`RegisterHotKey` + `WH_KEYBOARD_LL` fallback) + customizable secondary shortcut (`Ctrl+Shift+4`).

## Downloads (`Windows`, `macOS`, `Linux`)

- **Windows 10 / 11 (`x64`, ~241 KB native C#)**: Download [`CaptureUltra-Windows-x64.zip`](https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-Windows-x64.zip) (or portable [`CaptureUltra.exe`](https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra.exe)), extract, and run `Instalar-CaptureUltra.cmd`. Shortcut: `PrintScreen` / `Ctrl+Shift+4`.
- **macOS 12+ Universal (`Intel & Apple Silicon`, Swift + Apple Vision OCR)**: Download [`CaptureUltra-macOS-Universal.zip`](https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-macOS-Universal.zip), drag `CaptureUltra.app` to Applications. First launch on unsigned OSS builds: right-click → Open (or Settings → Privacy & Security → *Open Anyway*) and allow Screen Recording. Shortcut: `Cmd+Shift+6`.
- **Linux (`x64` X11 & Wayland, C11 + GTK3 + Tesseract OCR)**: Download [`CaptureUltra-Linux-x64.deb`](https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-Linux-x64.deb) (`sudo apt install ./CaptureUltra-Linux-x64.deb`) or portable [`CaptureUltra-Linux-x64.tar.gz`](https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-Linux-x64.tar.gz). Optional OCR packages: `tesseract-ocr tesseract-ocr-spa tesseract-ocr-eng` (`grim` on Wayland).

> **Note on SmartScreen & Gatekeeper**: Unsigned open-source builds do not carry paid commercial code-signing certificates yet. Every release publishes unified `SHA256SUMS.txt` and compiles directly from source in GitHub Actions (`release.yml`).

## Build & Verify from Source

```powershell
# Windows (~241 KB native C#)
powershell -NoProfile -ExecutionPolicy Bypass -File .\native-csharp\build.ps1
$p = Start-Process -FilePath .\native-csharp\dist\CaptureUltra.exe -ArgumentList "--self-test", ".\native-csharp\selftest_report.txt" -Wait -PassThru
Get-Content .\native-csharp\selftest_report.txt
```

```bash
# macOS Universal (arm64 + x86_64)
./native-macos/build.sh

# Linux (C11 + GTK3 + Cairo + Tesseract)
./native-linux/build.sh
```

The repository also retains the original Python + PySide6 prototype under `capturultra/` (`pytest` suite) and the Cloudflare Pages site under `website/`.

## Roadmap & Feedback

- **Windows 10/11**, **macOS 12+ Universal**, **Linux X11/Wayland**: Ready (`v1.1.0`, MIT).
- Next: numbered step stamps (`1-2-3`), delayed timer capture, and signed/notarized installers.
- Have an idea or feature request? Send it at [captureultra.com/#suggestions](https://captureultra.com/#suggestions) or email `info@captureultra.com`.

## License

MIT — see [LICENSE](LICENSE).
