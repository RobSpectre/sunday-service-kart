#!/bin/bash
# Create and verify a drag-to-Applications image on a Mac from the player ZIP.
set -euo pipefail
[[ $# == 2 && "$(uname -s)" == Darwin ]] || {
  echo "Usage on macOS: mac-installer.sh PLAYER.zip OUTPUT.dmg" >&2
  exit 2
}
work="$(mktemp -d)"
mounted=0
cleanup() {
  if [[ "$mounted" == 1 ]]; then hdiutil detach "$work/check" -quiet || return; fi
  rm -rf -- "$work"
}
trap cleanup EXIT
name='Sunday Service Kart'
ditto -x -k "$1" "$work/in"
folder="$work/in/$name"
app="$folder/$name.app"
[[ -x "$app/Contents/MacOS/$name" ]]
lipo "$app/Contents/MacOS/$name" -verify_arch x86_64 arm64
plutil -lint "$app/Contents/Info.plist"
[[ "$(plutil -extract CFBundleIdentifier raw "$app/Contents/Info.plist")" == com.sundayservice.kart ]]
[[ "$(plutil -extract CFBundleShortVersionString raw "$app/Contents/Info.plist")" == "$(cat "$folder/version.txt")" ]]
# Unity's local signature may have been invalidated during export.
# Ad-hoc signing checks integrity only. It is not a Developer ID signature.
if ! codesign --verify --deep --strict "$app"; then
  codesign --force --deep --sign - --timestamp=none "$app"
fi
codesign --verify --deep --strict "$app"
mkdir "$work/stage" "$work/check"
mv "$app" "$work/stage/"
ln -s /Applications "$work/stage/Applications"
mv "$folder" "$work/stage/Read Me"
hdiutil create -volname "$name" -srcfolder "$work/stage" -fs HFS+ -format UDZO -imagekey zlib-level=7 "$work/player.dmg"
hdiutil verify "$work/player.dmg"
hdiutil attach "$work/player.dmg" -readonly -nobrowse -mountpoint "$work/check"
mounted=1
[[ "$(readlink "$work/check/Applications")" == /Applications ]]
cd "$work/check"
[[ -x "$name.app/Contents/MacOS/$name" ]]
codesign --verify --deep --strict "$name.app"
diff -rq "$work/stage/$name.app" "$name.app"
cd - >/dev/null
hdiutil detach "$work/check"
mounted=0
mv "$work/player.dmg" "$2"
shasum -a 256 "$2"
