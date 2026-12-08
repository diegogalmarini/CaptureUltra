#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
APP_VERSION="1.1.2"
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
CaptureUltra para Linux (X11 y Wayland, MIT)
=============================================

1. INSTALAR (Menu de aplicaciones + comando `captureultra`):
   ./Instalar-CaptureUltra.sh

2. USAR SIN INSTALAR:
   ./captureultra

3. OCR OFFLINE (opcional si no viene instalado):
   sudo apt install tesseract-ocr tesseract-ocr-spa tesseract-ocr-eng
   (En Wayland instala tambien `grim` y `wl-clipboard`.)

4. ATAJO DEL SISTEMA:
   En Configuracion de Ubuntu / GNOME / KDE -> Atajos de teclado:
   Asigna la tecla ImprPant (Print) al comando: captureultra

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
Comment=Capturas locales ligeras, difuminado y OCR offline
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
