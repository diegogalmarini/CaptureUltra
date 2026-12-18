<p align="center">
  <img src="assets/capturultra.png" alt="CaptureUltra logo" width="110">
</p>

<h1 align="center">CaptureUltra</h1>

<p align="center">
  <strong>I couldn't find the perfect 294 KB local screenshot &amp; OCR utility, so I built it.</strong><br>
  100% local, zero ads, zero tracking, 6-language native UI, floating glass toolbars, MIT open source.
</p>

<p align="center">
  <a href="https://captureultra.com">Website (captureultra.com)</a> ·
  <a href="https://github.com/diegogalmarini/CaptureUltra/releases/latest">Download Latest Release (v1.3.0)</a> ·
  <a href="https://captureultra.com/#suggestions">Suggestions</a> ·
  <a href="https://captureultra.com/#support">Support the Creator</a>
</p>

---

<p align="center">
  <img src="website/assets/preview-light.png" alt="CaptureUltra floating glass toolbars preview" width="760">
</p>

## Why CaptureUltra?

- **Tiny native footprint (294 KB)**: Single Windows executable compiled directly with `csc.exe`, zero Electron or background processes.
- **6-language native UI (`EN, ES, IT, FR, DE, PT`)**: Automatically matches your OS language (falling back to English) with an in-app language selector on Windows & macOS.
- **100% private & offline**: Never uploads screenshots to the cloud.
- **Built-in local OCR (`O`)**: Uses native offline OCR (`Windows.Media.Ocr`, Apple Vision, or Tesseract) with auto language detection and clipboard copy. Right-click OCR (`Shift+O`) to transcribe only a sub-region.
- **Instant privacy blur (`B`)**: Three privacy modes, applied to the image itself before it is copied, saved or sent to OCR. Right-click the Blur icon to cycle Gaussian → Pixelate → Redact:
  - **Pixelate** (default): each block becomes the exact average of its own pixels, and blocks are never smaller than a third of the rectangle height, so a line of text cannot stay readable.
  - **Redact**: fills the area with a solid opaque color (black, or dark gray in settings). No original pixel survives, so it cannot be reversed or guessed whatever the text size. **Use Redact for API keys, tokens, passwords and email addresses.**
  - **Gaussian**: multi-pass blur that keeps the look of the screenshot. Fine for faces or background details; avoid it for short secrets, since blurred text can sometimes be matched or reconstructed.
- **Floating glass toolbars & movable annotations**: Select/Move (`V`), Pencil (`P`), Line (`L`), Arrow (`A`, Shift 45° snap), Rectangle (`R`), Blur (`B`), Text (`T`), Undo (`Ctrl+Z` / `Cmd+Z`), OCR (`O`), Copy (`Ctrl+C`), Save (`Ctrl+S`).
- **Live scroll-wheel brush sizing**: Roll mouse wheel anytime to adjust stroke or blur diameter (`2-24 px` / `8-36 px`) with a live circle indicator.
- **Global capture shortcuts**: `PrintScreen` or `Ctrl+Shift+4` on Windows, `Cmd+Shift+6` on macOS, `captureultra` on Linux.

## Downloads (`Windows`, `macOS`, `Linux`)

- **Windows 10 / 11 (`x64`, 294 KB native C#)**: Download [`CaptureUltra-v1.3.0-Windows-x64.zip`](https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v1.3.0-Windows-x64.zip) (or portable [`CaptureUltra-v1.3.0.exe`](https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v1.3.0.exe)), extract, and run `Instalar-CaptureUltra.cmd`. Shortcut: `PrintScreen` / `Ctrl+Shift+4`.
- **macOS 12+ Universal (`Intel & Apple Silicon`, Swift + Apple Vision OCR, 1.65 MB)**: Download [`CaptureUltra-v1.3.0-macOS-Universal.zip`](https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v1.3.0-macOS-Universal.zip) and drag `CaptureUltra.app` to Applications. On first launch (unsigned OSS build), run in Terminal `xattr -cr /Applications/CaptureUltra.app && open /Applications/CaptureUltra.app` (or Settings -> Privacy & Security -> *Open Anyway*) and allow Screen Recording. Shortcut: `Cmd+Shift+6`.
- **Linux (`x64` X11 & Wayland, C11 + GTK3 + Tesseract OCR, 166 KB)**: Download [`CaptureUltra-v1.3.0-Linux-x64.deb`](https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v1.3.0-Linux-x64.deb) (`sudo apt install ./CaptureUltra-v1.3.0-Linux-x64.deb`) or portable [`CaptureUltra-v1.3.0-Linux-x64.tar.gz`](https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/CaptureUltra-v1.3.0-Linux-x64.tar.gz). Optional OCR packages: `tesseract-ocr tesseract-ocr-spa tesseract-ocr-eng` (`grim` on Wayland).

> **Note on SmartScreen & Gatekeeper**: Unsigned open-source builds do not carry paid commercial code-signing certificates yet. Every release publishes unified [`SHA256SUMS.txt`](https://github.com/diegogalmarini/CaptureUltra/releases/latest/download/SHA256SUMS.txt) and compiles directly from source in GitHub Actions (`release.yml`).

## Build & Verify from Source

```powershell
# Windows (294 KB native C#)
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

- **Windows 10/11**, **macOS 12+ Universal**, **Linux X11/Wayland**: Ready (`v1.3.0`, MIT).
- Next: numbered step stamps (`1-2-3`), delayed timer capture, and signed/notarized installers.
- Have an idea or feature request? Send it at [captureultra.com/#suggestions](https://captureultra.com/#suggestions) or email `info@captureultra.com`.

## Author & License

Built by [Diego Galmarini](https://diegogalmarini.com) · [VER AI Labs](https://verailabs.com) · [LinkedIn](https://www.linkedin.com/in/diegogalmarini/).

MIT License - see [LICENSE](LICENSE).
