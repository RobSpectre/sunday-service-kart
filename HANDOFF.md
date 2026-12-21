# Sunday Service Kart · Agent handoff

**December 20, 2026** · Start in the repository root. Run `git status -sb` and `git log -3 --oneline` before editing. Preserve any newer work. Use the owner's next request to set scope.

## Desktop 0.16.0

The [desktop guide](UnityClient/README.md#hardware) covers **Options → Screen** and independent on-foot camera distances. D-pad left, Z or Home cycles Standard, Far and Close. Y, Q or Slash swaps shoulders while armed. Check `--test-controls` and `--test-course-loads` before shipping.

The Funk Wagon, Granada and Delta 88 use IDs 22–24. Run `npm run unity:prepare` on a fresh checkout. To regenerate just these models after editing the art, run `node tools/unity-art.mjs vehicle22 vehicle23 vehicle24`. [Desktop 0.16.0](https://github.com/RobSpectre/sunday-service-kart/releases/tag/v0.16.0-desktop) uses the [v21 server](HOSTING.md#unity-desktop-rooms). Keep the public 0.15.0 rooms on v20.

## Desktop 0.15.0

**D-pad left** and **Y** swap the armed on-foot camera. Run `--test-controls` in a focused player for all three gamepad layouts. The minimum-spec pass packs Performance scenery, simplifies small model details, reuses HUD text and skips redundant effect updates. Terrain queries share indexed bluff triangles across cells. Compare the [benchmark](UnityClient/README.md#benchmark-a-race) with the same view count, graphics tier, display size and CPU affinity.

Solo Performance races cap Unity job workers at three while the race is open. Explicit launch overrides take priority. The desktop Mono player warms race methods during the first course load. Music and local voice clips are prepared before driving. The [course checks](UnityClient/README.md#test-course-loading) now include a solo Old Town start before the two Mall setups and all 20 four-player starts. Check `green`, frame-time tails and the next race's worker count when changing this path.

For a solo baseline, compare the Min Spec and Solo previews on Sharon, Towne West Mall and Shenzhen. Two 1,500-frame runs per track on Linux used an i7-1355U with Iris Xe, four efficiency cores, Auto and a 1920 × 1080 window. Vulkan went from 121.9 to 134.8 FPS with 46 then 8 frames over 16.67 ms. OpenGL went from 141.7 to 138.4 FPS with 29 then 5 frames over 16.67 ms. Check both renderers when tuning Shenzhen. These results use the [uncapped benchmark](UnityClient/README.md#benchmark-a-race) and are specific to this machine.

The [0.15.0 desktop player](https://github.com/RobSpectre/sunday-service-kart/releases/tag/v0.15.0-desktop) uses [the v20 relay](HOSTING.md#unity-desktop-rooms) at `/race-v20`. Keep v19 for 0.14.0 players. [Field gear](UnityClient/README.md#on-foot-gear-and-movement) in slots 17–21 adds snaphook, grapple, smoke, claymore and spring pad. Spike strips stay in slot 13. Each armor tier adds 22 to the order. The paddock has 21 gear stands and one armor stand.

`npm run test:unity -- --foot` checks movement, tools and all 720 pickups. Also run `--combat`, `--session`, `npm run test:rooms` and the [player checks](UnityClient/README.md#test-course-loading). Keep the held sprint and tap handling in sync across paired input frames. A nonzero high byte marks input sampled on foot, including a reserved value for keyboard movement without aim.

## Desktop 0.14.0

The [0.14.0 desktop player](https://github.com/RobSpectre/sunday-service-kart/releases/tag/v0.14.0-desktop) uses [the v19 relay](HOSTING.md#unity-desktop-rooms) at `/race-v19`. Auto selects Performance on Intel HD, UHD and Iris graphics. The race captures the model detail setting at load time. Start a new race after changing presets to compare geometry. The showroom keeps full detail.

For integrated graphics, run the [standalone race benchmark](UnityClient/README.md#benchmark-a-race) and [course load checks](UnityClient/README.md#test-course-loading). Compare Auto and forced Performance separately. Keep physics and cover independent of visual detail. `RaceMusicImporter` configures generated race tracks and encores to avoid decoding a full song at the green light.

For a performance reference, two 900-frame runs per build on Linux with an i7-1355U, Iris Xe, Vulkan and a 1920 × 1080 window averaged 49.9 FPS before and 77.4 FPS after in four-way Shenzhen. Both builds used `--graphics performance --benchmark-uncapped`. Frames over 33.3 ms fell from 34 to 7 across the 1,800 measured frames. Check the first green light separately with `--race-stats` in normal play. The benchmark warms up before sampling and can miss an initial hitch.

The [new melee weapons](UnityClient/README.md#melee-weapons) use shop slots 14–16. Add 17 to the order code for every 50 armor points. Keep the v18 room prices separate for the published 0.13.0 build. Knockouts and wrecks restart a driver on foot at the line with zero lap credit. Run `npm run test:unity -- --combat` for all-course replacement cars, `npm run test:unity -- --session` for checkout, `npm run test:rooms` for protocol isolation and the [built player test](UnityClient/README.md#test-course-loading) for swings and respawn.

## Desktop 0.13.0

[Desktop 0.13.0](https://github.com/RobSpectre/sunday-service-kart/releases/tag/v0.13.0-desktop) keeps the 20 courses, 22 vehicles and six driver IDs. The [paddock](UnityClient/README.md#paddock-and-le-mans-start) opens after course loading. Single races and cup rounds give players 20 seconds to shop. Time trials skip the paddock. The [v18 relay](HOSTING.md#unity-desktop-rooms) waits for every device to load, accepts revised orders and sends one final grid before the first race tick. Keep the v17 shop and its prices separate for 0.12.0.

Run `npm run test:unity -- --session` for orders and payouts, `npm run test:unity -- --combat` for the new weapons, portals and spike strips, and `npm run test:rooms` for checkout and version isolation. Run the [built player course test](UnityClient/README.md#test-course-loading) as well. It exercises all 20 courses and checks both upgraded wing styles on the Corvette and Skyline at Towne West Mall.

The six drivers have distinct models and full-body portraits. Keep their handling profiles in `SimDriver.cs`. After a full export, use `node tools/unity-art.mjs driver` to refresh just the drivers and their portraits or `node tools/unity-art.mjs vehicle19` for the 1985 Fairlady Z. Include the corresponding PNG and Unity metadata changes.

## Desktop 0.12.0

The [desktop player guide](UnityClient/README.md) covers the 20 courses, 22 karts and four five-round cups. Use a matching [v17 room server](HOSTING.md#unity-desktop-rooms). The browser game still has twelve courses. The desktop client uses new record and ghost keys to keep times from different driving models separate.

Re-export routes and scenery together with `npm run unity:prepare`, then run `node tools/unity-solids.mjs --check`. Run `npm run test:unity` for the simulation, `npm run test:unity -- --session` for the wallet, drift and finish cutoff, and `npm run test:rooms` for the relay. Keep the preview archives in `UnityClient/Builds/Preview-0.12.0`. The [voice recording list](docs/voiceovers.md) covers the current cues and import checks.

## Desktop 0.11.0

The [player guide](UnityClient/README.md) covers the 19 courses, 20 karts, variable driver builds, manual steering, combat and the four-round Cosmo Cup. The first three cups each retain five races. The city tour is available from the offline course picker with T or Xbox LB. [MAPS.md](MAPS.md#cosmo-cup) lists the geography and references. The browser game retains its twelve courses.

Desktop 0.11.0 uses `/race-v16` on the [shared Render service](HOSTING.md#unity-desktop-rooms). Keep `/race-v15` for 0.10.0. For local tests, run the matching server and launch with `--server ws://127.0.0.1:8080`. Keep the preview archives in `UnityClient/Builds/Preview-0.11.0`. The `--output-dir` option on both packaging scripts keeps the release directory separate.

After changing the routes, geometry, collision volumes or portraits, run `npm run unity:prepare` and `node tools/unity-solids.mjs --check` before building. The route and scenery files are used together. Avoid testing an earlier export with newer scripts. Check the full simulation plus `--classes` (3,420 laps), `--balance-all` (6,840 stock laps), `--rivals` (912 CPU finishes), `--combat`, `--scenery` and `--garage`. See the desktop guide for the commands. Check rooms separately with `npm run test:rooms`.

## Published desktop 0.10.0 · December 16, 2026

The Unity project adds nine vehicles (IDs 7–15), three cup finales (IDs 12–14), 50cc / 100cc / 200cc, burnouts, donuts, reverse entries and tire smoke. Keep the 12 browser courses and the previous desktop IDs stable. `desktopCups` and `desktopCircuits` in `catalog.js` append Gyp Hills, Hutchinson and Two Bridges. Their music uses the Sun City, Old Town and Battery Park arrangements. The [course notes](MAPS.md) and [portrait prompt](docs/course-portrait-prompt.md) cover the new visuals.

The 0.10.0 desktop player uses `/race-v15` on the [shared Render service](HOSTING.md#unity-desktop-rooms). The host controls the engine class. v8 records and ghosts include the class and course ID. Saved vehicle setups keep their v1 keys. Both pedals set a held bit in a kart, shared with the on-foot trigger. Keep it separate from taps and auto acceleration.

Portable players, the prepared Unity project, matching server, gameplay video, checksums and game captures are in `UnityClient/Builds/Preview-0.10.0`. Keep this folder separate from published artifacts. Use `--output-dir UnityClient/Builds/Preview-0.10.0` with both packaging scripts. Test handling with `npm run test:unity -- --classes` for all 2,160 one-lap combinations. The [desktop guide](UnityClient/README.md#gymkhana) covers the inputs.

## Previous local desktop 0.9.0 · December 16, 2026

This local build introduced features now available in 0.10.0, including driver HP, crawling and loot, chassis damage, seven vehicles including New Glenn, individual question box cooldowns of 180 ticks, 18 reel items, 30 on-foot pickups per course and new stunt and service gates. See the [player guide](UnityClient/README.md) and [landmark references](MAPS.md). Rebuild art and routes together. The visible rails and their simulation share the lane and length helpers in `catalog.js`.

**Setup** is optional at kart selection. Press T, Right Shift or Xbox X. Parts follow the chassis and assistance follows the driver. The 0.9.0 client uses `/race-v14` and v7 ghosts. Use the matching local server for online tests. Keep the setup encoding and server limits in sync. Run `npm run test:unity -- --handling` to compare input profiles after changing steering.

The three portable builds, prepared project, server, checksums and screenshots are in `UnityClient/Builds/Preview-0.9.0`. Both `tools/unity-package.py` and `tools/package-server.py` take `--output-dir UnityClient/Builds/Preview-0.9.0`. Use that option for local previews to preserve published artifacts. The Linux player was tested on a virtual display with keyboard and virtual controllers. A packaged Linux client joined a five-seat local race with Guided steering, a sport wing and soft suspension. Windows and Mac were cross-built and archive-tested. Physical controllers, hardware performance and cross-platform races still need testing.

## Desktop 0.8.4

Plain hops and charged jumps grant no automatic speed bonus. Manual jump tricks need a moving start and a one-second break after a rewarded landing. Keep the speed limit on grass hops, separate boost timers, turn-based spark charging, blue turbo limit and same-direction kart drafting. Recovery must not sweep up pickups between timing stations. The 0.8.4 client uses `/race-v13` and separate race records and ghosts.

- Existing rooms can close during deployment. 0.8.3 and 0.8.1 clients still have separate routes. 0.8.2 was a local test build only.
- 0.8.3 changes grip, steering, item physics and race endings. Preserve the off-road finish plane, the kart-only finish rule and the zero points for drivers on foot at race end. The host can move left from the first column to select Grand Prix. Check the final-lap standings in split screen.
- `AudioOutput.cs` routes the listener mix. Test a device switch, disconnect and fallback on each OS. Linux uses OpenAL, Windows uses waveOut and Mac uses the system OpenAL framework.
- Rebuild Sharon and Riverwalk from `sharon-road.js`, `tools/unity-relief.js` and `track-worlds.js`. The course 6 collision export changed with the Keeper model.

## 0.10.0 release checks

- [Desktop 0.10.0 downloads](https://github.com/RobSpectre/sunday-service-kart/releases/tag/v0.10.0-desktop) · [Public repository](https://github.com/RobSpectre/sunday-service-kart) · [Browser game](https://robspectre.github.io/sunday-service-kart/) · [Render health](https://sunday-service-kart.onrender.com/healthz)
- The desktop release and Render service share [`864f761`](https://github.com/RobSpectre/sunday-service-kart/commit/864f761a9aaa23008ba37ff15fe4d58e3d7f6321). All nine GitHub assets matched `UnityClient/Builds/Release`. Use the published Mac ZIP with its repaired ad hoc signature. The older 0.8.4 assets are in `UnityClient/Builds/Release-0.8.4`.
- Two simulated clients with four and two seats joined a private production room. Both received the same 421 ordered samples across five rounds at 200cc and a rematch at 100cc. The test simulated finishes, changed karts and returned to the lobby. It verified that a 0.8.4 client could not enter the 0.10.0 room even with seats open.
- Disposable Linux installations of 0.8.3 and 0.8.4 upgraded directly to 0.10.0 on launch. Both kept a previous version, opened the game in a virtual display and matched all 477 files in the signed release. A second launch reported 0.10.0 current. The regular Linux installation was left at 0.8.3 for the next launch.
- Windows installations from the original 0.8.0 or earlier require one manual upgrade. The refreshed 0.8.0 installer and later versions include the launcher. Launch from Start or the desktop shortcut for signed updates. The Windows portable ZIP and Mac app require manual updates.
- [Hosted installer checks](https://github.com/RobSpectre/sunday-service-kart/actions/runs/49957847185) started the 0.8.4 Windows launcher through the Start menu shortcut target, verified a signed upgrade and saw Unity boot at 0.10.0. The desktop shortcut target then launched 0.10.0 again without reinstalling. Repair and removal preserved an unrelated file. The Mac runner checked the universal app and mounted the published disk image for comparison with the ZIP. Full races and audio device switching on Windows and Mac remain unverified.

## Product decisions to preserve

The active game is a standalone **Unity desktop client**. The original Three.js game still works and supplies much of the source art and course data. For a general gameplay request, start in Unity. Keep solo, up to four local players and six-player online rooms with mixed split-screen groups working. Aim for an arcade game with readable action, expressive motion and little overlay text. Keep the illustrated track portraits, animated opening and surprise soundtrack.

- Drivers are Traffas, Keegan, Rob, Jess, Brock and Curly. Players pick a driver, then a vehicle independently, then ready up before course selection. Preserve the order of IDs in `models.js` and `catalog.js`. The 20 desktop course IDs differ from cup display order.
- Xbox menus use **B to confirm**, **A to back out**, both stick axes and the D-pad. Space or RB handles hops, charged jumps and tricks. Drifting follows a hop. View opens the guide at the title. See the [full controls](UnityClient/README.md#driving).
- Each course has 36 on-foot pickups. Equipment stays with the driver across kart swaps. Dry land is explorable. Re-enter pavement anywhere while respecting timing gates. Test road, shortcut and bridge re-entry separately.

## Where to edit

Unity loads `UnityClient/Assets/Scenes/Sunday.unity` and creates most of the world at runtime. The following C# files live under `UnityClient/Assets/Scripts/`.

| Task | Start here |
| --- | --- |
| Game flow, controller input, menus | `ServiceKart.cs`, `Controls.cs`, `ControlGuide.cs`, `GarageUI.cs`, `Selection.cs` |
| Gymkhana and tire effects | `SimGymkhana.cs`, `RaceSmoke.cs`, `RaceLines.cs`, `KartArtInstance.cs`, `KartSound.cs` |
| Garage and driving aids | `GarageTuning.cs`, `SimSetup.cs`, `KartPreview.cs`, `KartArtTuning.cs`, `RaceLines.cs` |
| Paddock, wallets and grid | `GridShop.cs`, `PaddockView.cs`, `SimWallet.cs`, `SimPaddock.cs` |
| On-foot weapons and tools | `SimFinds.cs`, `SimRounds.cs`, `SimTools.cs`, `SimFieldGear.cs`, `RaceGunEffects.cs`, `RaceTools.cs`, `RaceFieldTools.cs`, `HideoutGadgets.cs` |
| Damage, items and gates | `SimDamage.cs`, `SimArsenal.cs`, `SimGates.cs`, `RaceCondition.cs`, `RaceImpacts.cs`, `RaceGates.cs` |
| Driving and race rules | `SimRace.cs`, `SimDriving.cs`, `SimTrack.cs`, `SimItems.cs`, `SimRocketChance.cs` |
| Walking, pickups, crowd response, collision | `SimWalking.cs`, `SimMovement.cs`, `SimFinds.cs`, `SimCrowd.cs`, `SimExploration.cs`, `SimSolids.cs` |
| Visuals, cameras, opening, sound | `RaceWorld.cs`, `RaceHUD.cs`, `CourseAudience.cs`, `CourseScenery.cs`, `OpeningRide.cs`, `KartSound.cs`, `AudioOutput.cs` |
| Online play | `NativeRoom.cs`, `ServiceKart.cs`, then root `rooms.mjs` and `server.mjs` |

For shared content, start with [map provenance](MAPS.md), `routes.js`, `courses.js`, `models.js`, `driver-details.js`, `faces.js` and `caps.js`. The exporters are `tools/unity-routes.mjs`, `tools/unity-art.mjs` and `tools/unity-solids.mjs`. Edit the source and regenerate. Most exported content is ignored by Git. The 20 `solids*.json` files are tracked. Review their diffs and keep Unity metadata paired with its assets.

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

The room tests open a temporary loopback port. A sandbox `listen EPERM` requires permission for localhost. The .NET suite covers the `Sim*.cs` game logic. Verify UI, rendering, audio and controller changes in an actual Unity build.

Unity **6000.3.30f1** is installed locally. Close any editor using this project before a batch build. Run one target at a time.

```bash
"$HOME/Unity/Hub/Editor/6000.3.30f1/Editor/Unity" -batchmode -nographics -quit \
  -projectPath "$PWD/UnityClient" -buildTarget Linux64 -job-worker-count 2 \
  -executeMethod SundayServiceKart.BuildClient.Build -logFile /tmp/ssk-build-linux.log
```

Run `UnityClient/Builds/Linux/SundayServiceKart.x86_64` directly. For local multiplayer, use `npm run build` then `HOST=127.0.0.1 PORT=8081 npm start` in another terminal. Pass `--server ws://127.0.0.1:8081` to the game. An older process may already own port 8080. Leave unrelated sessions alone.

**First playtest.** Watch the opening, navigate vertically with the left stick and start a solo race in Sharon. Leave the road, exit the kart with R3 and look for the barn on the right about 70 metres past the start. Collect a blaster, reboard and return to pavement. Check that grip and engine sound recover even if a timing gate is still outstanding. Exit again to confirm the blaster returns. For solid scenery, try the Kiowa train and the Old Town underpass.

## Keep multiplayer compatible

The Node service relays inputs. Desktop 0.16.0 uses `/race-v21`. Desktop 0.15.0 uses `/race-v20`, 0.14.0 uses `/race-v19`, 0.13.0 uses `/race-v18`, 0.12.0 uses `/race-v17`, 0.11.0 uses `/race-v16`, 0.10.0 uses `/race-v15`, 0.9.0 uses `/race-v14`, 0.8.4 uses `/race-v13`, 0.8.3 uses `/race-v12` and 0.8.1 uses `/race-v11`, with 120 Hz input pairs merged into one deterministic 60 Hz step. 0.8.0 uses `/race-v10` with one step per 60 Hz packet. Earlier desktop releases run two steps per 30 Hz packet. Keep presentation effects separate from simulation state. Browser rooms use `/race`, desktop 0.7.0 uses `/race-v9`, and older clients have separate routes.

If identical inputs would now produce different results, give the new client a separate route. Update `ServiceKart.RoomPath`, the route set and input limits in `rooms.mjs`, `rooms.test.mjs` and [HOSTING.md](HOSTING.md). The owner allows existing rooms to close during deployments. Test a four-plus-two lobby, a rematch and version isolation. A healthy HTTP endpoint alone cannot verify room compatibility.

## When a release is requested

1. A push to `main` triggers Pages. Render deploys and desktop releases are separate. Render holds rooms in memory, so rooms close on restart. Deploy the matching revision before distributing a client that needs a new route.
2. Set `bundleVersion` in `UnityClient/ProjectSettings/ProjectSettings.asset`. Build `Linux64`, `Win64` and `OSXUniversal` sequentially. Check all three `version.txt` files under `UnityClient/Builds`. Confirm the intended commit before tagging.
3. Follow [desktop packaging](UnityClient/README.md#open-the-project) and [installer instructions](tools/INSTALLERS.md). `python3 tools/prepare-desktop-release.py` packages existing builds, signs Linux and prints a proposed preview command. For a stable release, remove `--prerelease`. Build the EXE, Windows signature and DMG separately. Regenerate `SHA256SUMS.txt` for the final files. Keep the private signing key and local credentials out of Git.
4. Publish the Linux archive and matching `Linux.ed25519` together under `vX.Y.Z-desktop`. Build Setup with `python3 tools/windows-installer.py --sign` and publish it with `Windows.ed25519`. Published previews reach both launchers. Windows portable ZIPs and Mac require manual updates. There is no Windows publisher certificate, Apple Developer ID signature or Apple notarization. OS warnings or blocks are possible.
5. Run **Verify desktop installers** from `main` against the published release. Its read-only token cannot fetch drafts. Supply the numeric version and **all three SHA-256 values** for the Mac ZIP, Windows EXE and Mac DMG. Enable the Windows startup test for the newest signed release. If the Mac build repairs a signature, use its verified portable ZIP under the canonical Mac ZIP name. Recheck the public files after any replacement.

For further QA, prioritize a real controller race on Windows and Apple silicon, then a mixed-platform lobby. These are coverage gaps. No new release or purchase is required for this handoff.
