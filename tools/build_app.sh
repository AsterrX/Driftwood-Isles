#!/bin/bash
# Builds "Driftwood Isles.app", installs it to ~/Applications and puts a shortcut on the Desktop.
set -e
cd "$(dirname "$0")/.."
ROOT="$(pwd)"
APP_NAME="Driftwood Isles"
BUILD="$ROOT/build"
APP="$BUILD/$APP_NAME.app"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

echo "==> Publishing (self-contained, Apple Silicon)"
rm -rf "$BUILD/publish" "$APP"
dotnet publish -c Release -r osx-arm64 --self-contained true -p:PublishSingleFile=false -o "$BUILD/publish" >/dev/null

echo "==> Making the app icon"
ICONSET="$BUILD/AppIcon.iconset"
rm -rf "$ICONSET"; mkdir -p "$ICONSET"
"$BUILD/publish/DriftwoodIsles" --export-icon "$BUILD/icon_1024.png" >/dev/null 2>&1 || true
for s in 16 32 64 128 256 512; do
  sips -z $s $s "$BUILD/icon_1024.png" --out "$ICONSET/icon_${s}x${s}.png" >/dev/null
  d=$((s*2)); sips -z $d $d "$BUILD/icon_1024.png" --out "$ICONSET/icon_${s}x${s}@2x.png" >/dev/null
done
iconutil -c icns "$ICONSET" -o "$BUILD/AppIcon.icns"

echo "==> Assembling $APP_NAME.app"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp -R "$BUILD/publish/." "$APP/Contents/MacOS/"
cp "$BUILD/AppIcon.icns" "$APP/Contents/Resources/AppIcon.icns"
cat > "$APP/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key><string>$APP_NAME</string>
  <key>CFBundleDisplayName</key><string>$APP_NAME</string>
  <key>CFBundleIdentifier</key><string>com.driftwoodisles.game</string>
  <key>CFBundleVersion</key><string>1.0</string>
  <key>CFBundleShortVersionString</key><string>1.0</string>
  <key>CFBundleExecutable</key><string>DriftwoodIsles</string>
  <key>CFBundleIconFile</key><string>AppIcon</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>LSMinimumSystemVersion</key><string>12.0</string>
  <key>LSApplicationCategoryType</key><string>public.app-category.games</string>
  <key>NSHighResolutionCapable</key><true/>
</dict>
</plist>
PLIST
codesign --force --deep -s - "$APP" >/dev/null 2>&1

echo "==> Installing to ~/Applications"
mkdir -p "$HOME/Applications"
rm -rf "$HOME/Applications/$APP_NAME.app"
cp -R "$APP" "$HOME/Applications/"
ln -sfn "$HOME/Applications/$APP_NAME.app" "$HOME/Desktop/$APP_NAME"
touch "$HOME/Applications/$APP_NAME.app"
echo "Done! Launch it from Launchpad, Spotlight, ~/Applications or the Desktop shortcut."
