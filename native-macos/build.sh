#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
DIST_DIR="$SCRIPT_DIR/dist"
APP_VERSION="1.1.3"
if [ -f "$ROOT_DIR/VERSION" ]; then
  APP_VERSION="$(tr -d '[:space:]' < "$ROOT_DIR/VERSION")"
fi
APP_BUNDLE="$DIST_DIR/CaptureUltra.app"
CONTENTS="$APP_BUNDLE/Contents"
MACOS_DIR="$CONTENTS/MacOS"
RES_DIR="$CONTENTS/Resources"

rm -rf "$APP_BUNDLE"
mkdir -p "$MACOS_DIR" "$RES_DIR"

SRC_FILES=(
  "$SCRIPT_DIR/src/Strings.swift"
  "$SCRIPT_DIR/src/Models.swift"
  "$SCRIPT_DIR/src/Renderer.swift"
  "$SCRIPT_DIR/src/OcrEngine.swift"
  "$SCRIPT_DIR/src/OverlayWindow.swift"
  "$SCRIPT_DIR/src/TranscriptionWindow.swift"
  "$SCRIPT_DIR/src/AppDelegate.swift"
  "$SCRIPT_DIR/src/SelfTest.swift"
  "$SCRIPT_DIR/src/main.swift"
)

FRAMEWORKS=(-framework Cocoa -framework CoreImage -framework Vision -framework Carbon -framework CoreGraphics)

echo "Compiling CaptureUltra macOS Universal (arm64 + x86_64)..."
swiftc -O -swift-version 5 -target arm64-apple-macos12.0 "${FRAMEWORKS[@]}" "${SRC_FILES[@]}" -o "$DIST_DIR/CaptureUltra-arm64"
swiftc -O -swift-version 5 -target x86_64-apple-macos12.0 "${FRAMEWORKS[@]}" "${SRC_FILES[@]}" -o "$DIST_DIR/CaptureUltra-x86_64"
lipo -create "$DIST_DIR/CaptureUltra-arm64" "$DIST_DIR/CaptureUltra-x86_64" -output "$MACOS_DIR/CaptureUltra"
rm -f "$DIST_DIR/CaptureUltra-arm64" "$DIST_DIR/CaptureUltra-x86_64"
chmod +x "$MACOS_DIR/CaptureUltra"

# Build AppIcon.icns from assets/capturultra.png
ICONSET="$DIST_DIR/AppIcon.iconset"
SRC_PNG="$ROOT_DIR/assets/capturultra.png"
if [ -f "$SRC_PNG" ]; then
  mkdir -p "$ICONSET"
  for sz in 16 32 128 256 512; do
    sips -z "$sz" "$sz" "$SRC_PNG" --out "$ICONSET/icon_${sz}x${sz}.png" >/dev/null
    sz2=$((sz * 2))
    sips -z "$sz2" "$sz2" "$SRC_PNG" --out "$ICONSET/icon_${sz}x${sz}@2x.png" >/dev/null
  done
  iconutil -c icns "$ICONSET" -o "$RES_DIR/AppIcon.icns" || true
  rm -rf "$ICONSET"
fi

cat > "$CONTENTS/Info.plist" << EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key>
  <string>CaptureUltra</string>
  <key>CFBundleDisplayName</key>
  <string>CaptureUltra</string>
  <key>CFBundleIdentifier</key>
  <string>com.captureultra.mac</string>
  <key>CFBundleVersion</key>
  <string>${APP_VERSION}</string>
  <key>CFBundleShortVersionString</key>
  <string>${APP_VERSION}</string>
  <key>CFBundleExecutable</key>
  <string>CaptureUltra</string>
  <key>CFBundleIconFile</key>
  <string>AppIcon</string>
  <key>CFBundlePackageType</key>
  <string>APPL</string>
  <key>LSMinimumSystemVersion</key>
  <string>12.0</string>
  <key>LSUIElement</key>
  <true/>
  <key>NSHighResolutionCapable</key>
  <true/>
  <key>NSScreenCaptureUsageDescription</key>
  <string>CaptureUltra captures your screen locally to annotate, blur private data, and extract text offline with OCR.</string>
</dict>
</plist>
EOF

# Localized InfoPlist.strings for OS Screen Recording prompt (en, es, it, fr, de, pt)
write_infoplist_lproj() {
  local code="$1"
  local desc="$2"
  mkdir -p "$RES_DIR/${code}.lproj"
  printf '"NSScreenCaptureUsageDescription" = "%s";\n' "$desc" > "$RES_DIR/${code}.lproj/InfoPlist.strings"
}
write_infoplist_lproj "en" "CaptureUltra captures your screen locally to annotate, blur private data, and extract text offline with OCR."
write_infoplist_lproj "es" "CaptureUltra necesita capturar la pantalla localmente para anotar, difuminar datos privados y leer texto offline con OCR."
write_infoplist_lproj "it" "CaptureUltra cattura lo schermo localmente per annotare, sfocare dati privati ed estrarre testo offline con OCR."
write_infoplist_lproj "fr" "CaptureUltra capture l'écran localement pour annoter, flouter des données privées et lire le texte hors ligne par OCR."
write_infoplist_lproj "de" "CaptureUltra nimmt den Bildschirm lokal auf, um Markierungen hinzuzufügen, Daten unkenntlich zu machen und Text offline per OCR zu lesen."
write_infoplist_lproj "pt" "O CaptureUltra captura a tela localmente para anotar, desfocar dados privados e extrair texto offline via OCR."

codesign --force --deep --sign - "$APP_BUNDLE" >/dev/null 2>&1 || true

echo "Built: $APP_BUNDLE ($(du -sh "$APP_BUNDLE" | cut -f1))"
"$MACOS_DIR/CaptureUltra" --self-test "$SCRIPT_DIR/selftest_report.txt"
