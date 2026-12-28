#!/bin/bash
# One-time setup on Ubuntu 24.04 x86-64. No sudo or system package changes.
set -euo pipefail
dest="$(cd "$(dirname "$0")/.." && pwd)/.unity-local/paintball-tools"
work="$(mktemp -d)"
trap 'rm -rf -- "$work"' EXIT
cd "$work"
apt-get download nsis nsis-common 7zip hfsprogs desktop-file-utils
for package in *.deb; do
    dpkg-deb -x "$package" "$dest"
done

revision=fa1f1561cad074f5bd75811d3914a4d6191679e1
curl -fsSL "https://codeload.github.com/mozilla/libdmg-hfsplus/tar.gz/$revision" -o dmg.tar.gz
echo 'edfd8feffd2a4115405116ab1d96e3f25e00e7be7a334ac1851aff02077844e1  dmg.tar.gz' | sha256sum -c -
mkdir dmg
tar -xzf dmg.tar.gz -C dmg --strip-components=1
cmake -S dmg -B build -DCMAKE_BUILD_TYPE=Release
cmake --build build -j4
install -m 755 build/hfs/hfsplus build/dmg/dmg "$dest/usr/bin/"
echo "Paintball Party tools ready in $dest"
