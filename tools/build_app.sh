#!/bin/bash
# Builds "Driftwood Isles.app", installs it to ~/Applications and puts a shortcut on the Desktop.
set -euo pipefail
cd "$(dirname "$0")/.."
APP_NAME="Driftwood Isles"
RID=osx-arm64; [ "$(uname -m)" = x86_64 ] && RID=osx-x64

echo "==> Building $APP_NAME.app ($RID)"
tools/make_app.sh "$RID" build/local

echo "==> Installing to ~/Applications"
mkdir -p "$HOME/Applications"
rm -rf "$HOME/Applications/$APP_NAME.app"
cp -R "build/local/$APP_NAME.app" "$HOME/Applications/"
ln -sfn "$HOME/Applications/$APP_NAME.app" "$HOME/Desktop/$APP_NAME"
touch "$HOME/Applications/$APP_NAME.app"
echo "Done! Launch it from Launchpad, Spotlight, ~/Applications or the Desktop shortcut."
