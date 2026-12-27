# Packaging Paintball Party installers

Use the [Paintball release guide](../docs/paintball-releases.md) for the version and source checkout. `npm run build:party` builds from the current commit and stages the installers, offline page, printable tickets and public SHA-256 list in `UnityClient/Builds/Paintball/Distribute/<commit>/`. The build stays local. There is no startup update service or installer network dependency.

`python3 tools/package-party.py` still packages the internal portable players, prepared Unity project, server and extras in `UnityClient/Builds/Paintball/Release/`. Run `python3 tools/package-party.py --check` to verify that set. It has a separate checksum list. The public step reads the validated player archives from the same build and checks each against that list.

## Prepare the Linux builder

On Ubuntu 24.04 x86-64 with FFmpeg, curl, make and g++ available, run this once from the repository root.

```sh
bash tools/prepare-party-tools.sh
```

The script downloads Ubuntu packages with APT and extracts them under the ignored `.unity-local/paintball-tools`. It also builds [bomutils](https://github.com/hogliux/bomutils) from a checksum-pinned source archive with a fix for its `lsbom` reader. No root access is needed. The Go cache stays in that directory. The build checks for tools before starting Unity.

For a pre-provisioned runner, put NSIS 3 with the amd64 Unicode stubs, FFmpeg, 7-Zip (`7z` or `7zz`), libarchive's `bsdtar` with XAR and odc support, working `mkbom` and `lsbom`, and Go 1.22+ on PATH. A clean CI checkout can remove ignored directories.

Close the game before installing a newer release. The installers are unsigned. Windows or macOS may warn or block opening them. The Mac package has no Developer ID signature or notarization.

## Windows

Run `Sunday-Service-Kart-Paintball-Setup.exe`. Setup installs in `%LOCALAPPDATA%\Programs\Sunday Service Kart Paintball` for the current account. Desktop and Start menu shortcuts open `SundayServiceKart.exe` directly. Use Installed apps to uninstall. The uninstaller deletes individual packaged files and removes only empty folders. Saved games and settings live outside the install directory.

The builder makes the icon from `UnityClient/Assets/Icon` (`AppIconSmall.png` up to 48 pixels, `AppIcon.png` above), checks for uninstaller code and compares the extracted setup files with the Windows payload using 7-Zip.

## macOS

Open `Sunday-Service-Kart-Paintball-macOS.pkg` in Installer. The game, tickets, credits and guide go in `/Applications/Sunday Service Kart Paintball/`. Open `Sunday Service Kart Paintball.app` there. To remove the game, move the installed folder to the Trash.

The Linux builder checks the Paintball bundle ID, version and both Intel and Apple silicon slices. It preserves the contents of the Unity app, creates a gzip-compressed cpio payload with matching bill of materials and wraps it in a flat XAR distribution. It reads the result back and checks files, permissions and receipt entries. The package uses no install scripts.

## Linux

From the download folder, run the following commands as the player.

```sh
chmod +x Sunday-Service-Kart-Paintball-Linux.run
./Sunday-Service-Kart-Paintball-Linux.run
```

The static x86-64 executable contains the compressed player and icon. It verifies the embedded checksum and extracts to a staging folder before replacing an existing installation. Start **Sunday Service Kart - Paintball Party** from the applications menu. The default location is `~/.local/share/sunday-service-kart-paintball`. A configured absolute `XDG_DATA_HOME` replaces `~/.local/share`.

Run the same installer with `--check` to verify the payload in a temporary directory or `--uninstall` to remove the game and its menu entry. Move added files out of the installation folder before reinstalling or removing it. Player settings stay separate.

## Test without Unity or publishing

```sh
python3 tools/test_party_installers.py
PAINTBALL_TEST_VERSION=0.24.0 python3 tools/test_party_installers.py -v
```

Set the version in the second command to the version inside the local `Release` archives. It builds all three installers in temporary storage, verifies the public checksums, reads the Mac package metadata and exercises Linux install, repair and removal in a disposable profile. It leaves the archives and public distribution folders alone.

Before distributing, test Windows install, both shortcuts, reinstall and removal on a Windows machine. On a Mac, check the package in Installer, open the installed app and verify the app signature with `codesign --verify --deep --strict`. Linux extraction tests cannot exercise those platform checks.

### Hosted installation checks

On the published prerelease, dispatch `installers.yml` on **kid-friendly** with the bare version (for example `0.24.0`), `mac_sha256` and `setup_sha256` from the local verified checksums. This uses disposable Windows and macOS runners and a read-only token. The Windows job checks both shortcuts, repair and uninstall. The Mac job runs Installer and checks the receipt, both architectures and the app's local signature.
