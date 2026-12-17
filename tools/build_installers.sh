#!/bin/bash
# Builds every installer into build/installers (run on a Mac; needs: brew install dotnet makensis).
set -euo pipefail
cd "$(dirname "$0")/.."
APP_NAME="Driftwood Isles"
VERSION="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' DriftwoodIsles.csproj)"
OUT="$PWD/build/installers"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
# players read these in the game after every update
grep -q "new(\"$VERSION\"" src/Data/PatchNotes.cs || { echo "Version $VERSION has no patch notes. Add them to src/Data/PatchNotes.cs first." >&2; exit 1; }
rm -rf "$OUT"; mkdir -p "$OUT"

for pair in osx-arm64:Mac-AppleSilicon osx-x64:Mac-Intel; do
  RID="${pair%%:*}"; NAME="${pair##*:}"
  echo "==> $NAME"
  tools/make_app.sh "$RID" "build/$RID"
  STAGE="build/$RID/dmg"
  rm -rf "$STAGE"; mkdir -p "$STAGE"
  cp -R "build/$RID/$APP_NAME.app" "$STAGE/"
  ln -s /Applications "$STAGE/Applications"
  hdiutil create -quiet -volname "$APP_NAME" -srcfolder "$STAGE" -ov -format UDZO "$OUT/DriftwoodIsles-$VERSION-$NAME.dmg"
  rm -rf "$STAGE"
done

echo "==> Windows"
rm -rf build/win-x64
dotnet publish DriftwoodIsles.csproj -c Release -r win-x64 --self-contained true -p:DebugType=none -o build/win-x64 >/dev/null
# the uninstaller deletes exactly the files that were installed
LIST="$PWD/build/win-files.nsh"
(cd build/win-x64
  find . -type f | sed 's:^\./::' | tr / '\\' | sed 's:.*:Delete "$INSTDIR\\&":'
  find . -mindepth 1 -depth -type d | sed 's:^\./::' | tr / '\\' | sed 's:.*:RMDir "$INSTDIR\\&":') > "$LIST"
makensis -V2 -DFILELIST="$LIST" -DVERSION="$VERSION" -DSRC="$PWD/build/win-x64" -DOUT="$OUT/DriftwoodIsles-$VERSION-Windows-Setup.exe" tools/windows_installer.nsi

(cd "$OUT" && shasum -a 256 ./* > SHA256SUMS.txt && ls -lh)
