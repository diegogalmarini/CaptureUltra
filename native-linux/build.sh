#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
APP_VERSION="1.1.3"
if [ -f "$ROOT_DIR/VERSION" ]; then
  APP_VERSION="$(tr -d '[:space:]' < "$ROOT_DIR/VERSION")"
fi
DIST_DIR="$SCRIPT_DIR/dist"
PKG_DIR="$SCRIPT_DIR/pkg"
BIN="$DIST_DIR/captureultra"

mkdir -p "$DIST_DIR"

echo "Compiling CaptureUltra native Linux binary (C11 + GTK3 + Cairo)..."
CFLAGS="$(pkg-config --cflags gtk+-3.0 gdk-pixbuf-2.0 cairo)"
LIBS="$(pkg-config --libs gtk+-3.0 gdk-pixbuf-2.0 cairo) -lm"

gcc -O2 -std=c11 -Wall -Wextra \
  $CFLAGS \
  "$SCRIPT_DIR/src/i18n.c" \
  "$SCRIPT_DIR/src/models.c" \
  "$SCRIPT_DIR/src/renderer.c" \
  "$SCRIPT_DIR/src/ocr.c" \
  "$SCRIPT_DIR/src/transcription.c" \
  "$SCRIPT_DIR/src/overlay.c" \
  "$SCRIPT_DIR/src/selftest.c" \
  "$SCRIPT_DIR/src/main.c" \
  -o "$BIN" $LIBS

strip -s "$BIN" || true
chmod +x "$BIN"
ls -lh "$BIN"

echo "Running Linux self-tests..."
"$BIN" --self-test "$SCRIPT_DIR/selftest_report.txt"

# Package portable tar.gz
STAGE_TAR="$PKG_DIR/tar_stage"
rm -rf "$STAGE_TAR"
mkdir -p "$STAGE_TAR"
cp "$BIN" "$STAGE_TAR/captureultra"
cp "$ROOT_DIR/assets/capturultra.png" "$STAGE_TAR/captureultra.png"
cp "$SCRIPT_DIR/Instalar-CaptureUltra.sh" "$STAGE_TAR/Instalar-CaptureUltra.sh"
cp "$SCRIPT_DIR/Desinstalar-CaptureUltra.sh" "$STAGE_TAR/Desinstalar-CaptureUltra.sh"
chmod +x "$STAGE_TAR/captureultra" "$STAGE_TAR/Instalar-CaptureUltra.sh" "$STAGE_TAR/Desinstalar-CaptureUltra.sh"

cat > "$STAGE_TAR/LEEME-Linux.txt" << 'EOF'
CaptureUltra for Linux (X11 & Wayland, MIT)
============================================

1. INSTALL / INSTALAR (Application menu + `captureultra` command):
   ./Instalar-CaptureUltra.sh

2. PORTABLE / USAR SIN INSTALAR:
   ./captureultra

3. OFFLINE OCR (optional) / OCR OFFLINE:
   sudo apt install tesseract-ocr tesseract-ocr-eng tesseract-ocr-spa
   (On Wayland also install `grim` and `wl-clipboard`.)

4. SHORTCUT & LANGUAGES / ATAJO E IDIOMAS:
   In GNOME / KDE Keyboard Shortcuts, map PrintScreen to: captureultra
   6 UI languages (EN, ES, IT, FR, DE, PT) via OS locale (LANG / LC_MESSAGES).

Web: https://captureultra.com | GitHub: https://github.com/diegogalmarini/CaptureUltra
EOF

tar -czf "$DIST_DIR/CaptureUltra-v${APP_VERSION}-Linux-x64.tar.gz" -C "$STAGE_TAR" .

# Package .deb (Debian / Ubuntu / Mint / Pop!_OS)
DEB_ROOT="$PKG_DIR/deb_root"
rm -rf "$DEB_ROOT"
mkdir -p "$DEB_ROOT/DEBIAN" \
         "$DEB_ROOT/usr/bin" \
         "$DEB_ROOT/usr/share/applications" \
         "$DEB_ROOT/usr/share/icons/hicolor/256x256/apps"

cp "$BIN" "$DEB_ROOT/usr/bin/captureultra"
chmod 755 "$DEB_ROOT/usr/bin/captureultra"
cp "$ROOT_DIR/assets/capturultra.png" "$DEB_ROOT/usr/share/icons/hicolor/256x256/apps/captureultra.png"

cat > "$DEB_ROOT/usr/share/applications/captureultra.desktop" << 'EOF'
[Desktop Entry]
Type=Application
Name=CaptureUltra
Comment=Lightweight local screenshot, privacy blur, and offline OCR
Comment[es]=Capturas locales ligeras, difuminado y OCR offline
Comment[it]=Screenshot locali leggeri, sfocatura privacy e OCR offline
Comment[fr]=Captures locales légères, floutage et OCR hors ligne
Comment[de]=Leichtgewichtige Screenshots, Unschärfe und Offline-OCR
Comment[pt]=Capturas locais leves, desfoque de privacidade e OCR offline
Exec=captureultra
Icon=captureultra
Terminal=false
Categories=Utility;Graphics;
Keywords=screenshot;ocr;blur;capture;
EOF

cat > "$DEB_ROOT/DEBIAN/control" << EOF
Package: captureultra
Version: ${APP_VERSION}
Section: graphics
Priority: optional
Architecture: amd64
Depends: libgtk-3-0, libgdk-pixbuf-2.0-0 | libgdk-pixbuf2.0-0, libcairo2
Recommends: tesseract-ocr, tesseract-ocr-spa, tesseract-ocr-eng
Maintainer: Diego Galmarini <info@captureultra.com>
Homepage: https://captureultra.com
Description: Lightweight local screenshot, annotation, privacy blur, and offline OCR tool
 Native GTK3/Cairo screenshot utility with movable annotations, Gaussian/pixelate
 privacy blur, scroll-wheel stroke sizing, and offline OCR via Tesseract.
EOF

dpkg-deb --build --root-owner-group "$DEB_ROOT" "$DIST_DIR/CaptureUltra-v${APP_VERSION}-Linux-x64.deb"
ls -lh "$DIST_DIR"
