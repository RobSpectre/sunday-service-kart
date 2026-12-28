# Packaging Paintball Party installers

Use the [Paintball release guide](../docs/paintball-releases.md) for the version and source checkout. `npm run build:party` builds from the current commit and stages the installers, offline page, printable tickets and public SHA-256 list in `UnityClient/Builds/Paintball/Distribute/<commit>/`. The build stays local. There is no startup update service or installer network dependency.

`python3 tools/package-party.py` still packages the internal portable players, prepared Unity project, server and extras in `UnityClient/Builds/Paintball/Release/`. Run `python3 tools/package-party.py --check` to verify that set. It has a separate checksum list. The public step reads the validated player archives from the same build and checks each against that list.

## Prepare the Linux builder

On Ubuntu 24.04 x86-64 with FFmpeg, curl, CMake, make, g++, zlib1g-dev and libbz2-dev available, run this once from the repository root.

```sh
bash tools/prepare-party-tools.sh
```

The script downloads Ubuntu packages with APT and extracts them under the ignored `.unity-local/paintball-tools`. It builds [Mozilla’s libdmg-hfsplus](https://github.com/mozilla/libdmg-hfsplus) from a pinned archive with a checked SHA-256. No root access is needed on the builder.

For a pre-provisioned runner, put NSIS 3 with amd64 Unicode stubs, FFmpeg, 7-Zip, mkfs.hfsplus, hfsplus, dmg, dpkg-deb and desktop-file-validate on PATH.

Close the game before updating. The installers are unsigned. The Mac app has a local signature and has no Developer ID or notarization.

## Windows

Run `Sunday-Service-Kart-Paintball-Setup.exe`. Setup installs in `%LOCALAPPDATA%\Programs\Sunday Service Kart Paintball` for the current account. Desktop and Start menu shortcuts open `SundayServiceKart.exe` directly. Use Installed apps to uninstall. The uninstaller deletes individual packaged files and removes only empty folders. Saved games and settings live outside the install directory.

The builder makes the icon from `UnityClient/Assets/Icon` (`AppIconSmall.png` up to 48 pixels, `AppIcon.png` above), checks for uninstaller code and compares the extracted setup files with the Windows payload using 7-Zip.

## macOS

Open `Sunday-Service-Kart-Paintball-macOS.dmg`. Drag the app to Applications. Copy Extras separately if you want the tickets, guide and credits. Eject the image. Move the app to the Trash to uninstall. Older PKG installs kept a separate folder inside Applications.

The builder checks the bundle identifier, version, resource seal and Intel and Apple silicon slices. It creates an HFS+ disk image with an Applications shortcut, then extracts and compares the files and executable permissions.

## Debian and Ubuntu (amd64)

From your download folder, run `sudo apt install ./Sunday-Service-Kart-Paintball-Linux.deb`. Open **Sunday Service Kart Paintball** from the applications menu. Run `sudo apt remove sunday-service-kart-paintball` to remove the package.

The game installs in `/opt/sunday-service-kart-paintball` for all users. A previous per-user .run installation can override the new launcher. If migrating, move any personal files out of that old installation folder and use `./Sunday-Service-Kart-Paintball-Linux.run --uninstall` as that user. The DEB leaves per-user files alone.

## Checks

Run `python3 tools/test_party_installers.py`. Set `PAINTBALL_TEST_VERSION` to the version in the local Release archives to build and extract all three installers and verify the public checksums.

Dispatch `installers.yml` on **kid-friendly** with the version and the verified `mac_sha256`, `deb_sha256` and `setup_sha256` values. Disposable runners mount and copy the Mac app, verify its local signature and both architectures, and exercise installation, repair and removal on Linux and Windows.
