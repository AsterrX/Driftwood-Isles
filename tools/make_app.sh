#!/bin/bash
# Builds "Driftwood Isles.app" for one kind of Mac.   usage: tools/make_app.sh osx-arm64|osx-x64 OUTPUT_DIR
set -euo pipefail
cd "$(dirname "$0")/.."
RID="$1"; OUT="$2"
APP_NAME="Driftwood Isles"
APP="$OUT/$APP_NAME.app"
VERSION="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' DriftwoodIsles.csproj)"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

mkdir -p "$OUT"
rm -rf "$OUT/publish" "$APP"
dotnet publish DriftwoodIsles.csproj -c Release -r "$RID" --self-contained true -p:DebugType=none -o "$OUT/publish" >/dev/null

# app icon, from the same picture Windows uses
ICONSET="$OUT/AppIcon.iconset"
rm -rf "$ICONSET"; mkdir -p "$ICONSET"
sips -s format png tools/icon.ico --out "$OUT/icon.png" >/dev/null
for s in 16 32 128 256 512; do
  sips -z $s $s "$OUT/icon.png" --out "$ICONSET/icon_${s}x${s}.png" >/dev/null
  d=$((s*2)); sips -z $d $d "$OUT/icon.png" --out "$ICONSET/icon_${s}x${s}@2x.png" >/dev/null
done

mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp -R "$OUT/publish/." "$APP/Contents/MacOS/"
# data files belong in Resources (code signing rejects them next to the program)
[ -d "$APP/Contents/MacOS/assets" ] && mv "$APP/Contents/MacOS/assets" "$APP/Contents/Resources/assets"
iconutil -c icns "$ICONSET" -o "$APP/Contents/Resources/AppIcon.icns"
cat > "$APP/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key><string>$APP_NAME</string>
  <key>CFBundleDisplayName</key><string>$APP_NAME</string>
  <key>CFBundleIdentifier</key><string>com.driftwoodisles.game</string>
  <key>CFBundleVersion</key><string>$VERSION</string>
  <key>CFBundleShortVersionString</key><string>$VERSION</string>
  <key>CFBundleExecutable</key><string>DriftwoodIsles</string>
  <key>CFBundleIconFile</key><string>AppIcon</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>LSMinimumSystemVersion</key><string>MINOS</string>
  <key>LSApplicationCategoryType</key><string>public.app-category.games</string>
  <key>NSHighResolutionCapable</key><true/>
</dict>
</plist>
PLIST
# the oldest macOS the bundled .NET runtime supports
MINOS="$(otool -l "$APP/Contents/MacOS/libcoreclr.dylib" | awk '/minos|^ *version [0-9]+\.[0-9]+$/ {print $2; exit}')"
sed -i '' "s/MINOS/${MINOS:-14.0}/" "$APP/Contents/Info.plist"
codesign --force --deep -s - "$APP" 2>/dev/null
codesign --verify --deep --strict "$APP"
rm -rf "$OUT/publish" "$ICONSET" "$OUT/icon.png"
