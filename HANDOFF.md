# Paintball Party development notes

The `kid-friendly` branch starts at `fd61962`. Keep its player archives, settings and distribution separate from the original game. The Unity product name is Sunday Service Kart Paintball and the standalone identifier is `com.sundayservice.kart.paintball`. The paintball packages launch directly without the original game's updater.

The standalone HTML and generated Unity imports are ignored by Git. When switching editions in one checkout, run `npm run build` and `npm run unity:prepare` on the destination branch before playing or building from source. Separate worktrees keep each edition's generated files independent.

## Shared art

- The six original driver IDs stay at 0–5. Callan, Gavin, Brian and Nolan occupy 6–9 in photo order. The reference photo is private and is not required to build the game.
- Edit outfits in `costumes.js`. The models feed both the browser and the Unity export. Run `npm run unity:prepare` before rebuilding Unity. Commit driver portrait changes in `UnityClient/Assets/Resources/UI` since the browser also uses them.
- The browser assigns a kart to each driver. The desktop version lets every driver choose any kart. In the Unity garage the starter choices are in `Selection.cs`.

## Races

- In the browser, `main.js` handles the picker and local setup, `race.js` runs the race and `paintballs.js` handles splashes and boosts. Use the checks in the [browser guide](README.md).
- On desktop, `SimRace.cs` advances at 60 Hz. `SimRounds.cs` handles paint trajectories and tags. `RacePaint.cs` draws the result for each camera. See the [desktop guide](UnityClient/README.md) for build and test commands.
- The shared Render host uses the server from main. `paintball-rooms.mjs` runs code-only races on two versioned routes. Keep the server module in sync across branches. Use a new route when incompatible input or simulation changes ship.
- Both games use six karts and three laps. Start without a marker. Every marker fires paint. Kart HP moves with the chassis and driver HP stays with the driver. Both recover automatically.
- `party-music.js` and `tools/unity-routes.mjs` load the original title, twelve themes, New York finish and four instrumental encores. Leave the original voice recordings and installers outside the playable builds. Verify the offline file with `npm run test:music`.
- Edit Zelda in `sharon-animals.js`. The desktop exporter in `tools/unity-zelda.mjs` samples her joints and exports a single mesh set for all seats. Rebuild with `npm run unity:prepare` before running the player tests.

## The Clubhouse

- Browser menus use `localCups` for 14 tracks with stable route IDs 0–11, 20 and 21. The desktop export uses `localDesktopCups` for all 22. Cloud Carnival is the default. Regenerate the two bonus course pictures with `node tools/cloud-carnival-card.mjs` and `node tools/pumpkin-parade-card.mjs`.
- `block-party.js` and `SimParty.cs` place six activities on clear intervals, using the shared routes and pad positions. A build code records the activities in order. Classic races omit the stations. Three-lap records include the class and layout, while each star book entry takes the maximum across layouts and individual local racers.
- `party-profile.js` and `PartyProfile.cs` store steering help by seat and buddies by driver. Keep manual throttle independent of steering help. Pressing gas on 2 and holding through GO activates the rocket start. Shared celebration timing lives in `VictoryMoves.json`.
- The Paintball Party GitHub workflow tests the web game and saves a downloadable offline archive. A licensed builder can also produce all three desktop players. Use the [release guide](docs/paintball-releases.md) to publish a versioned Paintball prerelease and update the download links. Keep Pages and the original game's update feed separate.

## Paintball Party 0.18.0

See [playtest results and family session notes](docs/playtest-0.18.0.md) for the driving and graphics checks.

- `UnityClient/Assets/Resources/PawPals.json` holds the shared art. Keep the figure order stable across `paw-pals.js` and `PawPals.cs`. Both games use three positions per Block Party track. Check `high-five.js` and `SimHighFive.cs` together when changing a route, a ramp or prompt timing.
- The family can earn stars and paws on different laps. A crown requires all nine on one kart in one lap. Code `131313` takes precedence over the usual crowned visitors. Crowned ducklings still join a perfect lap.
- `lap-pace.js` and `LapPace.cs` keep three checkpoint times with the corresponding finish time. Only a faster finish replaces them. Old lap times still count even when there are no saved checkpoints.
- `race-graphics.js` and `RaceGraphics.cs` adapt rendering separately from the fixed simulation. Use the 60 Hz simulation for controls, contact, pickups and records. Only the poses used for presentation are interpolated.
- `npm run test:unity -- --playtest` runs all 22 tracks using delayed steering responses, then compares hands-off, paint and paint-plus-gas races. Treat these as regression checks. Ask actual drivers about corner feel and whether they want another lap.

## Sharing one controller

`turns.js` and `TakeTurns.cs` run independent solo laps with the same course and CPU pace choices for each family member. Seat numbers refer to the person playing, even though only one controller slot is active. Finishing a lap advances the round. A restart gives the same player another try. Turn results are kept in memory and discarded when the family returns to the menu.
