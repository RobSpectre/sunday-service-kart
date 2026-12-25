# Packaging the desktop installers

These installer instructions apply to the original game on `main`. For this branch use the [Paintball Party build guide](../UnityClient/README.md) and `python3 tools/package-party.py` for local archives.

Build all three 64-bit players from the same revision. Check that the Windows and macOS version files match Unity's bundle version. Run `python3 tools/prepare-desktop-release.py` on the signing machine to make the portable archives, source project and signed Linux update.

## Windows

Run `python3 tools/windows-installer.py --sign` with Go 1.22+, NSIS 3, FFmpeg, 7-Zip and OpenSSL 3 installed. This produces `UnityClient/Builds/Release/Sunday-Service-Kart-Setup.exe`. The build checks extracted files against the Windows player. Setup installs for the current user and leaves saves and unrelated files alone. The smoke test runs only on a fresh hosted Windows runner.

Publish Setup and `Windows.ed25519` together under `vX.Y.Z-desktop`, including for previews. Signing uses the same private key as Linux and binds the tag, installer name, byte count and SHA-256. Include both signatures in `SHA256SUMS.txt`. Omitting `--sign` produces a local installer that cannot be distributed as an automatic update. Only the installer includes the launcher. Keep the Windows ZIP manual.

Run `SSK_TEST_RELEASE="$PWD/../../UnityClient/Builds/Release" go test -count=1 ./...` from `tools/windows-launcher` after signing. The signature test reads the release tag from `UnityClient/Builds/Windows/version.txt`. Keep that player and the signed Setup at the same version.

Enable **Exercise Windows startup update** only for the newest signed public desktop release, version 0.10.0 or later. The runner verifies the SHA-256 hashes of the original 0.7.0 and 0.8.4 installers, installs 0.7.0 and manually upgrades it to 0.8.4. It runs the installed 0.8.4 launcher from the Start menu shortcut target and waits for the updated Unity player to report its version. A second launch via the desktop shortcut target must report the requested version is current and start the game again. Both runs use the normal startup path with headless Unity arguments. The test checks both shortcuts, registry and installed versions, all 15 courses, all 16 vehicles and preservation of an unrelated file through repair and removal. For older releases, leave startup updates disabled to test manual installation, repair and removal.

## macOS

On a Mac, run the following command from the repository root.

```sh
cd UnityClient/Builds/Release
bash ../../../tools/mac-installer.sh Sunday-Service-Kart-macOS.zip Sunday-Service-Kart-macOS.dmg
```

The script checks both architectures, prepares the application and Applications shortcut, and mounts the resulting image read-only to verify its contents. The app uses a local signature. The build does not request a Developer ID certificate or notarization. If Unity's local signature needed repair, the script also creates and verifies `Sunday-Service-Kart-macOS-portable.zip`. Publish that file as `Sunday-Service-Kart-macOS.zip` in place of the original export. Run the same command with `--verify` appended to test both final downloads without modifying either.

## Hosted checks

Use a published GitHub desktop release with the Windows setup file and macOS ZIP. Read-only runners cannot download a draft. Run **Verify desktop installers** with the three-part version and the two SHA-256 digests. If the DMG is already available, supply its SHA-256 too. Both runners verify the uploaded bytes before use. The Windows job installs, reinstalls and removes the game in a disposable profile. The macOS job builds its own verified DMG as the workflow artifact `macOS-disk-image` and separately mounts and compares the published image when provided.

Compare the SHA-256 of each file in the artifact with the runner log. Update SHA256SUMS.txt for every file you publish and check all release assets. The workflow has read-only repository access and cannot publish a release.
