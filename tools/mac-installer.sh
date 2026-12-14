#!/bin/bash
# Create and verify a drag-to-Applications image on a Mac from the player ZIP.
set -euo pipefail
[[ "$(uname -s)" == Darwin && ( $# == 2 || ( $# == 3 && "${3:-}" == --verify ) ) ]] || {
  echo "Usage on macOS: mac-installer.sh PLAYER.zip IMAGE.dmg [--verify]" >&2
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
# Only repair a Unity export when building. Verify published files untouched.
# Ad-hoc signing checks integrity only. It is not a Developer ID signature.
if [[ $# == 2 ]] && ! codesign --verify --deep --strict "$app"; then
  codesign --force --deep --sign - --timestamp=none "$app"
  portable="${2%.dmg}-portable.zip"
  ditto -c -k --norsrc --keepParent "$folder" "$work/portable.zip"
  ditto -x -k "$work/portable.zip" "$work/portable"
  codesign --verify --deep --strict "$work/portable/$name/$name.app"
  diff -rq "$folder" "$work/portable/$name"
  mv "$work/portable.zip" "$portable"
  shasum -a 256 "$portable"
fi
codesign --verify --deep --strict "$app"
mkdir "$work/stage" "$work/check"
mv "$app" "$work/stage/"
ln -s /Applications "$work/stage/Applications"
mv "$folder" "$work/stage/Read Me"
image="$2"
if [[ $# == 2 ]]; then
  image="$work/player.dmg"
  hdiutil create -volname "$name" -srcfolder "$work/stage" -fs HFS+ -format UDZO -imagekey zlib-level=7 "$image"
fi
hdiutil verify "$image"
hdiutil attach "$image" -readonly -nobrowse -mountpoint "$work/check"
mounted=1
[[ "$(readlink "$work/check/Applications")" == /Applications ]]
cd "$work/check"
[[ -x "$name.app/Contents/MacOS/$name" ]]
codesign --verify --deep --strict "$name.app"
diff -rq "$work/stage/$name.app" "$name.app"
cd - >/dev/null
hdiutil detach "$work/check"
mounted=0
if [[ $# == 2 ]]; then mv "$image" "$2"; fi
shasum -a 256 "$2"
