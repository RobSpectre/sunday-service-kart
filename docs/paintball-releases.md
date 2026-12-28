# Sharing Paintball Party

For a family, send the [download page](https://github.com/RobSpectre/sunday-service-kart/tree/kid-friendly#readme) or copy the link for their platform. Choose Windows Setup, the macOS disk image or the Debian package. The installers are unsigned and have no automatic updater. See the [platform instructions](../tools/INSTALLERS.md) for installation and removal.

## Make a release

Use a Linux builder with Git, Python 3.11+, Node 22.12+, Chrome or Chromium, and the licensed Unity editor version in `UnityClient/ProjectSettings/ProjectVersion.txt`. Install the Linux, Windows and macOS build modules. The script looks in `~/Unity/Hub/Editor/<version>/Editor/Unity`. Set `UNITY_EDITOR` to override that path and `CHROME_PATH` to select a browser. Publishing also needs the GitHub CLI signed into an account with release access.

Follow the [Linux installer tool setup](../tools/INSTALLERS.md#prepare-the-linux-builder) once on each builder. Portable players, Unity source and server archives stay in `UnityClient/Builds/Paintball/Release/` for internal use.

1. Work on `kid-friendly`. For a new release increase `bundleVersion` in `UnityClient/ProjectSettings/ProjectSettings.asset` and run `npm run links:party` to refresh the download links. Commit the version, README and game changes together.
2. Push that commit to `kid-friendly`. When ready to publish, run `npm run release:party` from the repository root. This builds and publishes in one command.
3. Open the resulting release page. Share its direct links. Each release keeps its own versioned URLs.

To test before publishing, split step 2 into `npm run build:party` and `npm run publish:party`. The build runs from an export of the current commit, so include all new files in Git first. It installs locked dependencies, runs the game tests, prepares art, builds and tests the offline page, builds the three native players and verifies the packages. Find the deliverables in `UnityClient/Builds/Paintball/Distribute/<commit>/` and Unity logs one level above. Run `sha256sum -c SHA256SUMS.txt` inside the folder to check the downloads.

Publishing checks the remote branch, creates a draft and verifies the uploaded files before making a GitHub prerelease public. If the connection drops, rerun `npm run publish:party` with the same build. A conflicting draft or existing published version stops publication. Keep the `paintball-v` tag prefix so the original game's desktop update feed ignores these packages. The release leaves the repository's default release unchanged.

## GitHub Actions

The [branch workflow](../.github/workflows/paintball.yml) checks the README download links against the version, runs the installer tests that need no players and builds the offline game on every push. The optional desktop job uses the same build command and uploads the verified public files together as **Paintball-Party-Installers**. CI artifacts last 14 days. Use the published release for distribution.

To enable the desktop job, provide a dedicated, isolated Linux x64 runner labeled `paintball-unity` with the prerequisites above and set the repository variable `PAINTBALL_UNITY_RUNNER` to `enabled`. The workflow accepts pushes to `kid-friendly` only and has read-only repository access. Keep the editor license on the build host. Publishing remains an explicit command.

## Online web player

Use the same prepared project and matching Unity Web build module as the desktop release. Run the following commands with UNITY_EDITOR set to the editor executable.

```sh
"$UNITY_EDITOR" -batchmode -nographics -quit -projectPath "$PWD/UnityClient" -buildTarget WebGL -executeMethod SundayServiceKart.BuildClient.Build -logFile -
python3 tools/package-crossplay.py
unzip UnityClient/Builds/Paintball/Sunday-Service-Kart-Paintball-Web.zip -d UnityClient/Builds/WebTest
node tools/check-crossplay.mjs UnityClient/Builds/WebTest
```

The ZIP contains the hosted build. Its game data already includes course files. Upload the ZIP as an additional release asset and pin its tag and SHA-256 in the main branch Pages workflow. The download links in the offline game point to the hosted player. Keep the web and desktop room versions paired only while their simulations match. Deploy the matching relay, then run `node tools/check-crossplay.mjs --live`. On Linux with Xvfb set SSK_DESKTOP to the actual Linux game executable to test a native host.
