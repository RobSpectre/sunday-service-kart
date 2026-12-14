# Packaging the desktop installers

Build all three 64-bit players from the same revision. Check that the Windows and macOS version files match Unity's bundle version. Run `python3 tools/prepare-desktop-release.py` on the signing machine to make the portable archives, source project and signed Linux update.

## Windows

Run `python3 tools/windows-installer.py` with NSIS 3, FFmpeg and 7-Zip installed. This produces `UnityClient/Builds/Release/Sunday-Service-Kart-Setup.exe`. The build checks extracted files against the Windows player. Setup installs for the current user and leaves saves and unrelated files alone. The smoke test runs only on a fresh hosted Windows runner.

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
