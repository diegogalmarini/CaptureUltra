#!/usr/bin/env bash
set -euo pipefail

DIR="$(cd "$(dirname "$0")" && pwd)"
mkdir -p "$HOME/.local/bin" "$HOME/.local/share/applications" "$HOME/.local/share/icons/hicolor/256x256/apps"

cp "$DIR/captureultra" "$HOME/.local/bin/captureultra"
chmod +x "$HOME/.local/bin/captureultra"
if [ -f "$DIR/captureultra.png" ]; then
  cp "$DIR/captureultra.png" "$HOME/.local/share/icons/hicolor/256x256/apps/captureultra.png"
fi

cat > "$HOME/.local/share/applications/captureultra.desktop" << EOF
[Desktop Entry]
Type=Application
Name=CaptureUltra
Comment=Capturas locales, difuminado y OCR offline
Exec=$HOME/.local/bin/captureultra
Icon=captureultra
Terminal=false
Categories=Utility;Graphics;
EOF

update-desktop-database "$HOME/.local/share/applications" >/dev/null 2>&1 || true
echo "CaptureUltra instalado en $HOME/.local/bin/captureultra"
echo "Consejo: en Ajustes del sistema -> Teclado -> Atajos personalizados, asigna ImprPant a: $HOME/.local/bin/captureultra"
