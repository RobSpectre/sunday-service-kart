# Sunday Service Kart · Agent handoff

**December 13, 2026** · Start in the repository root. Run `git status -sb` and `git log -3 --oneline` before editing. Preserve any newer work. Use the owner's next request to set scope.

## Local desktop 0.10.0 · December 16, 2026

The Unity project adds nine vehicles (IDs 7–15), three cup finales (IDs 12–14), 50cc / 100cc / 200cc, burnouts, donuts, reverse entries and tire smoke. Keep the 12 browser courses and the previous desktop IDs stable. `desktopCups` and `desktopCircuits` in `catalog.js` append Gyp Hills, Hutchinson and Two Bridges. Their music uses the Sun City, Old Town and Battery Park arrangements. The [course notes](MAPS.md) and [portrait prompt](docs/course-portrait-prompt.md) cover the new visuals.

Use `/race-v15` for local multiplayer. The host controls the engine class. v8 records and ghosts include the class and course ID. Saved vehicle setups keep their v1 keys. Both pedals set a held bit in a kart, shared with the on-foot trigger. Keep it separate from taps and auto acceleration.

Portable players, the prepared Unity project, matching server, gameplay video, checksums and game captures are in `UnityClient/Builds/Preview-0.10.0`. Keep this folder separate from published artifacts. Use `--output-dir UnityClient/Builds/Preview-0.10.0` with both packaging scripts. Test handling with `npm run test:unity -- --classes` for all 2,160 one-lap combinations. The [desktop guide](UnityClient/README.md#gymkhana) covers the inputs.

## Previous local desktop 0.9.0 · December 16, 2026

Unpublished Unity work includes driver HP, crawling and loot, chassis damage, seven vehicles including New Glenn, individual question box cooldowns of 180 ticks, 18 reel items, 30 on-foot pickups per course and new stunt and service gates. See the [player guide](UnityClient/README.md) and [landmark references](MAPS.md). Rebuild art and routes together. The visible rails and their simulation share the lane and length helpers in `catalog.js`.

**Setup** is optional at kart selection. Press T, Right Shift or Xbox X. Parts follow the chassis and assistance follows the driver. The 0.9.0 client uses `/race-v14` and v7 ghosts. Use the matching local server for online tests. Keep the setup encoding and server limits in sync. Run `npm run test:unity -- --handling` to compare input profiles after changing steering.

The three portable builds, prepared project, server, checksums and screenshots are in `UnityClient/Builds/Preview-0.9.0`. Both `tools/unity-package.py` and `tools/package-server.py` take `--output-dir UnityClient/Builds/Preview-0.9.0`. Use that option for local previews to preserve published artifacts. The Linux player was tested on a virtual display with keyboard and virtual controllers. A packaged Linux client joined a five-seat local race with Guided steering, a sport wing and soft suspension. Windows and Mac were cross-built and archive-tested. Physical controllers, hardware performance and cross-platform races still need testing.

## Desktop 0.8.4

Plain hops and charged jumps grant no automatic speed bonus. Manual jump tricks need a moving start and a one-second break after a rewarded landing. Keep the speed limit on grass hops, separate boost timers, turn-based spark charging, blue turbo limit and same-direction kart drafting. Recovery must not sweep up pickups between timing stations. The live client uses `/race-v13` and separate race records and ghosts.

- Existing rooms can close during deployment. 0.8.3 and 0.8.1 clients still have separate routes. 0.8.2 was a local test build only.
- 0.8.3 changes grip, steering, item physics and race endings. Preserve the off-road finish plane, the kart-only finish rule and the zero points for drivers on foot at race end. The host can move left from the first column to select Grand Prix. Check the final-lap standings in split screen.
- `AudioOutput.cs` routes the listener mix. Test a device switch, disconnect and fallback on each OS. Linux uses OpenAL, Windows uses waveOut and Mac uses the system OpenAL framework.
- Rebuild Sharon and Riverwalk from `sharon-road.js`, `tools/unity-relief.js` and `track-worlds.js`. The course 6 collision export changed with the Keeper model.

## Where things stand

- [Desktop 0.8.4 downloads](https://github.com/RobSpectre/sunday-service-kart/releases/tag/v0.8.4-desktop) · [Public repository](https://github.com/RobSpectre/sunday-service-kart) · [Browser game](https://robspectre.github.io/sunday-service-kart/) · [Render health](https://sunday-service-kart.onrender.com/healthz)
- The published desktop preview and live Render server use [`31fdabd`](https://github.com/RobSpectre/sunday-service-kart/commit/31fdabdff9dce6ef7fb34a6c5526ebd06ad4f161). The signed updates, archives, installers, Unity source and final checksums in `UnityClient/Builds/Release` matched all nine GitHub assets at publication.
- Six clients on the public server received 1,801 identical ordered samples each at about 120 Hz. Lobby replies took 22–29 ms. A separate live test exercised all four Grand Prix rounds with simulated finishes, a rematch and host migration. Local tests covered 72 CPU finishes, 216 browser drift comparisons and a single-race rematch. Unity ran with software rendering. Measure frame rates separately on gaming hardware.
- Windows installations from the original 0.8.0 or earlier require one manual upgrade. The refreshed 0.8.0 installer and later versions include the launcher. Launch from Start or the desktop shortcut for signed updates. The Windows portable ZIP and Mac app require manual updates.
- A temporary Linux installation upgraded from 0.8.3 to 0.8.4 via the signed launcher. All 375 files matched the release archive. The packaged game launched in a virtual display. The regular installation was last checked at 0.8.3. Verify with `~/.local/bin/sunday-service-kart --version`. Use `UnityClient/Builds/Linux` to test unpublished changes.
- [Final Windows and Mac installer checks](https://github.com/RobSpectre/sunday-service-kart/actions/runs/49210646512) cover the Windows upgrade and shortcuts, signed startup updates, repair and removal, the universal Mac app and the published disk image. Full races and audio device switching on Windows and Mac remain unverified.

## Product decisions to preserve

The active game is a standalone **Unity desktop client**. The original Three.js game still works and supplies much of the source art and course data. For a general gameplay request, start in Unity. Keep solo, up to four local players and six-player online rooms with mixed split-screen groups working. Aim for an arcade game with readable action, expressive motion and little overlay text. Keep the illustrated track portraits, animated opening and surprise soundtrack.

- Drivers are Traffas, Keegan, Rob, Jess, Brock and Curly. Players pick a driver, then a vehicle independently, then ready up before course selection. Preserve the order of IDs in `models.js` and `catalog.js`. The 15 desktop course IDs differ from cup display order.
- Xbox menus use **B to confirm**, **A to back out**, both stick axes and the D-pad. Space or RB handles hops, charged jumps and tricks. Drifting follows a hop. View opens the guide at the title. See the [full controls](UnityClient/README.md#driving).
- 0.8.1 has 24 arcade gun pickups per course, nearby crowd dispersal, building and freight-car collision, and improved off-road movement. Pickups have unlimited uses and stay with the driver across kart swaps. Dry land is explorable. Re-enter pavement anywhere while respecting timing gates. Test road, shortcut and bridge re-entry separately.

## Where to edit

Unity loads `UnityClient/Assets/Scenes/Sunday.unity` and creates most of the world at runtime. The following C# files live under `UnityClient/Assets/Scripts/`.

| Task | Start here |
| --- | --- |
| Game flow, controller input, menus | `ServiceKart.cs`, `Controls.cs`, `ControlGuide.cs`, `GarageUI.cs`, `Selection.cs` |
| Gymkhana and tire effects | `SimGymkhana.cs`, `RaceSmoke.cs`, `RaceLines.cs`, `KartArtInstance.cs`, `KartSound.cs` |
| Garage and driving aids | `GarageTuning.cs`, `SimSetup.cs`, `KartPreview.cs`, `KartArtTuning.cs`, `RaceLines.cs` |
| Damage, items and gates | `SimDamage.cs`, `SimArsenal.cs`, `SimGates.cs`, `RaceCondition.cs`, `RaceImpacts.cs`, `RaceGates.cs` |
| Driving and race rules | `SimRace.cs`, `SimDriving.cs`, `SimTrack.cs`, `SimItems.cs`, `SimRocketChance.cs` |
| Walking, pickups, crowd response, collision | `SimWalking.cs`, `SimFinds.cs`, `SimCrowd.cs`, `SimExploration.cs`, `SimSolids.cs` |
| Visuals, cameras, opening, sound | `RaceWorld.cs`, `RaceHUD.cs`, `CourseAudience.cs`, `CourseScenery.cs`, `OpeningRide.cs`, `KartSound.cs`, `AudioOutput.cs` |
| Online play | `NativeRoom.cs`, `ServiceKart.cs`, then root `rooms.mjs` and `server.mjs` |

For shared content, start with [map provenance](MAPS.md), `routes.js`, `courses.js`, `models.js`, `faces.js` and `caps.js`. The exporters are `tools/unity-routes.mjs`, `tools/unity-art.mjs` and `tools/unity-solids.mjs`. Edit the source and regenerate. Most exported content is ignored by Git. The 15 `solids*.json` files are tracked. Review their diffs and keep Unity metadata paired with its assets.

## Set up and verify

Run commands from the repository root. A fresh checkout needs Node 22.12+, Chrome or Chromium, the .NET 8 SDK on `PATH`, and `npm ci`. Run `npm run unity:prepare` on a fresh checkout or after shared asset changes. Set `CHROME_PATH` if needed. The original Linux workspace has generated content and used a temporary SDK at `/tmp/ssk-dotnet`. It may disappear after reboot. Use a trusted SDK installation for the checks below.

```bash
dotnet --version
npm run test:unity
node tools/unity-solids.mjs --check
npm run test:rooms
npm test
python3 -B tools/test_linux_launcher.py
```

These checks passed at handoff, including 90 CPU finishes and 14 updater tests. The room tests open a temporary loopback port. A sandbox `listen EPERM` requires permission for localhost. The .NET suite covers the `Sim*.cs` game logic. Verify UI, rendering, audio and controller changes in an actual Unity build.

Unity **6000.3.30f1** is installed locally. Close any editor using this project before a batch build. Run one target at a time.

```bash
"$HOME/Unity/Hub/Editor/6000.3.30f1/Editor/Unity" -batchmode -nographics -quit \
  -projectPath "$PWD/UnityClient" -buildTarget Linux64 -job-worker-count 2 \
  -executeMethod SundayServiceKart.BuildClient.Build -logFile /tmp/ssk-build-linux.log
```

Run `UnityClient/Builds/Linux/SundayServiceKart.x86_64` directly. For local multiplayer, use `npm run build` then `HOST=127.0.0.1 PORT=8081 npm start` in another terminal. Pass `--server ws://127.0.0.1:8081` to the game. An older process may already own port 8080. Leave unrelated sessions alone.

**First playtest.** Watch the opening, navigate vertically with the left stick and start a solo race in Sharon. Leave the road, exit the kart with R3 and look for the barn on the right about 70 metres past the start. Collect a blaster, reboard and return to pavement. Check that grip and engine sound recover even if a timing gate is still outstanding. Exit again to confirm the blaster returns. For solid scenery, try the Kiowa train and the Old Town underpass.

## Keep multiplayer compatible

The Node service relays inputs. The development build uses `/race-v15`, 0.9.0 uses `/race-v14`, 0.8.4 uses `/race-v13`, 0.8.3 uses `/race-v12` and 0.8.1 uses `/race-v11`, with 120 Hz input pairs merged into one deterministic 60 Hz step. 0.8.0 uses `/race-v10` with one step per 60 Hz packet. Earlier desktop releases run two steps per 30 Hz packet. Keep presentation effects separate from simulation state. Browser rooms use `/race`, desktop 0.7.0 uses `/race-v9`, and older clients have separate routes.

If identical inputs would now produce different results, give the new client a separate route. Update both C# endpoint definitions, the route set and input limits in `rooms.mjs`, `rooms.test.mjs` and [HOSTING.md](HOSTING.md). The owner allows existing rooms to close during deployments. Test a four-plus-two lobby, a rematch and version isolation. A healthy HTTP endpoint alone cannot verify room compatibility.

## When a release is requested

1. A push to `main` triggers Pages. Render deploys and desktop releases are separate. Render holds rooms in memory, so rooms close on restart. Deploy the matching revision before distributing a client that needs a new route.
2. Set `bundleVersion` in `UnityClient/ProjectSettings/ProjectSettings.asset`. Build `Linux64`, `Win64` and `OSXUniversal` sequentially. Check all three `version.txt` files under `UnityClient/Builds`. Confirm the intended commit before tagging.
3. Follow [desktop packaging](UnityClient/README.md#open-the-project) and [installer instructions](tools/INSTALLERS.md). `python3 tools/prepare-desktop-release.py` packages existing builds, signs Linux and prints a proposed release command. It omits the EXE and DMG. Build those separately and regenerate `SHA256SUMS.txt` for the final files. Keep the private signing key and local credentials out of Git.
4. Publish the Linux archive and matching `Linux.ed25519` together under `vX.Y.Z-desktop`. Build Setup with `python3 tools/windows-installer.py --sign` and publish it with `Windows.ed25519`. Published previews reach both launchers. Windows portable ZIPs and Mac require manual updates. There is no Windows publisher certificate, Apple Developer ID signature or Apple notarization. OS warnings or blocks are possible.
5. Run **Verify desktop installers** from `main` against the published release. Its read-only token cannot fetch drafts. Supply the numeric version and **all three SHA-256 values** for the Mac ZIP, Windows EXE and Mac DMG. If the Mac build repairs a signature, use its verified portable ZIP under the canonical Mac ZIP name. Recheck the public files after any replacement.

For further QA, prioritize a real controller race on Windows and Apple silicon, then a mixed-platform lobby. These are coverage gaps. No new release or purchase is required for this handoff.
