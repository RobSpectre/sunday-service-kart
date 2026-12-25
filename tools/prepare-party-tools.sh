#!/bin/bash
# One-time setup on Ubuntu 24.04 x86-64. No sudo or system package changes.
set -euo pipefail
dest="$(cd "$(dirname "$0")/.." && pwd)/.unity-local/paintball-tools"
work="$(mktemp -d)"
trap 'rm -rf -- "$work"' EXIT
cd "$work"
apt-get download nsis nsis-common 7zip libarchive-tools golang-1.22-go golang-1.22-src
for package in *.deb; do
    dpkg-deb -x "$package" "$dest"
done

revision=c247002e2f49878bab32dd0fcf805810ae0992cb
curl -fsSL "https://codeload.github.com/hogliux/bomutils/tar.gz/$revision" -o bomutils.tar.gz
echo '286e49560a3f84650b5a60ca0f22f775c0526aa4fb199db7a66f4d310378d4dd  bomutils.tar.gz' | sha256sum -c -
tar -xzf bomutils.tar.gz
cd "bomutils-$revision"
# Restore the 0.2 reader's Paths comparison. The pinned reader otherwise tries
# to walk unrelated records as path trees and crashes. mkbom is unchanged.
sed -i 's/strstr(name.c_str(),"Paths") == 0/name == "Paths"/' src/lsbom.cpp
make -j4 all
install -m 755 build/bin/{mkbom,lsbom} "$dest/usr/bin/"
echo "Paintball Party tools ready in $dest"
