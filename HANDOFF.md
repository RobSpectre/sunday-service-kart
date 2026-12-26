# Paintball Party development notes

The `kid-friendly` branch starts at `fd61962`. Keep its player archives, settings and distribution separate from the original game. The Unity product name is Sunday Service Kart Paintball and the standalone identifier is `com.sundayservice.kart.paintball`. The paintball packages launch directly without the original game's updater.

The standalone HTML and generated Unity imports are ignored by Git. When switching editions in one checkout, run `npm run build` and `npm run unity:prepare` on the destination branch before playing or building from source. Separate worktrees keep each edition's generated files independent.

## Shared art

- The six original driver IDs stay at 0–5. Callan, Gavin, Brian and Nolan occupy 6–9 in photo order. The reference photo is private and is not required to build the game. The family dogs Ada and Zelda are drivers 10 and 11. `dog-drivers.js` puts their trackside faces from `sharon-animals.js` on the driver rig, so change a face there. Their liveries belong to the driver, so another driver in the same kart gets the standard paint. Everyone in the game is a real person or dog. Do not add invented drivers.
- Edit outfits in `costumes.js`. The models feed both the browser and the Unity export. Run `npm run unity:prepare` before rebuilding Unity. Commit driver portrait changes in `UnityClient/Assets/Resources/UI` since the browser also uses them.
- The browser assigns a kart to each driver. The desktop version lets every driver choose any kart. In the Unity garage the starter choices are in `Selection.cs`.

## Races

- In the browser, `main.js` handles the picker and local setup, `race.js` runs the race and `paintballs.js` handles splashes and boosts. Use the checks in the [browser guide](README.md).
- On desktop, `SimRace.cs` advances at 60 Hz. `SimRounds.cs` handles paint trajectories and tags. `RacePaint.cs` draws the result for each camera. See the [desktop guide](UnityClient/README.md) for build and test commands.
- The shared Render host uses the server from main. `paintball-rooms.mjs` runs code-only races on versioned desktop and browser routes, v1 to v5. Keep the server module in sync across branches. Use a new route when incompatible input or simulation changes ship.
- Both games use twelve karts and three laps. Size per-seat arrays and masks from `SimRace.GridSize`. Start without a marker. Every marker fires paint. Kart HP moves with the chassis and driver HP stays with the driver. Both recover automatically.
- `party-music.js` and `tools/unity-routes.mjs` load the original title, twelve themes, New York finish and four instrumental encores. Leave the original voice recordings and installers outside the playable builds. Verify the offline file with `npm run test:music`.
- Edit Zelda in `sharon-animals.js`. The desktop exporter in `tools/unity-zelda.mjs` samples her joints and exports a single mesh set for all seats. Rebuild with `npm run unity:prepare` before running the player tests.

## The Clubhouse

- Browser menus use `localCups` for 19 tracks with stable route IDs 0–11 and 20–26. The desktop export uses `localDesktopCups` for all 27. Cloud Carnival is the default. Regenerate the two bonus course pictures with `node tools/cloud-carnival-card.mjs` and `node tools/pumpkin-parade-card.mjs`.
- `block-party.js` and `SimParty.cs` place six activities on clear intervals, using the shared routes and pad positions. A build code records the activities in order. Classic races omit the stations. Three-lap records include the class and layout, while each star book entry takes the maximum across layouts and individual local racers.
- `party-profile.js` and `PartyProfile.cs` store steering help by seat and buddies by driver. Keep manual throttle independent of steering help. Pressing gas on 2 and holding through GO activates the rocket start. Shared celebration timing lives in `VictoryMoves.json`.
- The Paintball Party GitHub workflow tests the web game and saves a downloadable offline archive. A licensed builder can also produce all three desktop players. Use the [release guide](docs/paintball-releases.md) to publish a versioned Paintball prerelease and update the download links. Keep Pages and the original game's update feed separate.

## Paintball Party 0.18.0

See [playtest results and family session notes](docs/playtest-0.18.0.md) for the driving and graphics checks.

- `UnityClient/Assets/Resources/PawPals.json` holds the shared art. Keep the figure order stable across `paw-pals.js` and `PawPals.cs`. Both games use three positions per Block Party track. Check `high-five.js` and `SimHighFive.cs` together when changing a route, a ramp or prompt timing.
- The family can earn stars and paws on different laps. A crown requires all nine on one kart in one lap. Code `131313` takes precedence over the usual crowned visitors. Crowned ducklings still join a perfect lap.
- `lap-pace.js` and `LapPace.cs` keep three checkpoint times with the corresponding finish time. Only a faster finish replaces them. Old lap times still count even when there are no saved checkpoints.
- `race-graphics.js` and `RaceGraphics.cs` adapt rendering separately from the fixed simulation. Use the 60 Hz simulation for controls, contact, pickups and records. Only the poses used for presentation are interpolated.
- `npm run test:unity -- --playtest` runs all 27 tracks using delayed steering responses, then compares hands-off, paint and paint-plus-gas races. Treat these as regression checks. Ask actual drivers about corner feel and whether they want another lap.

## Sharing one controller

`turns.js` and `TakeTurns.cs` run independent solo laps with the same course and CPU pace choices for each family member. Seat numbers refer to the person playing, even though only one controller slot is active. Finishing a lap advances the round. A restart gives the same player another try. Turn results are kept in memory and discarded when the family returns to the menu.

## New in 0.24.0

Both editions changed their simulation, so the clients use `/paintball-v5` and `/paintball-web-v5`. Those rooms need this version of `paintball-rooms.mjs` on main and then a manual deploy in Render, which does not deploy by itself. The older routes still seat six and refuse courses 22 and up.

- **Reverse.** Brake alone now drives backwards. To park a kart in a test, hold gas and brake (mask 3). `Speed` and `r.v` stay positive. Read `Reverse` and `Course` in C#, or `r.reverse` and `way(r)` in JavaScript, for the direction. `SimAssist.cs` steers for people and `SimRivals.Guide` only drives the CPU. The assist also turns back a kart that is lost for ten seconds or wedged for four, so `Recoveries` can rise for people too.
- **Items.** The power and odds tables appear once per game, in `pickups.js` and `SimPrizes.cs`. Change both and update the expected hands in `items.test.mjs` and `PickupTests.cs`. `roadside-pickups.js` and `SimStands.cs` place the stands and prize boxes.
- **Paint coats.** The simulation records who hit whom, where and how hard. `paint-coat.js` and `SimCoat.cs` age the layers from the race clock and the shaders draw them. A new paint weapon has to call `Stain` or `splash` with the shooter and the point of impact, or it leaves no color.
- **High fives.** `PawPals.json` holds the figures and their moves. Keep the poses in `pal-moves.js` and `PalMoves.cs` in step. Set the dogs' sizes in `sharon-animals.js` and export again.
- **Trackside.** `trackside.js`, `street-kits.js`, `cloud-park.js` and `pumpkin-park.js` build the browser and bonus scenery. `CourseProps.cs` and `CourseDressing.cs` dress desktop courses 0–19. Scenery keeps clear of every pickup, and solids must not depend on the graphics tier.
- **Grand Prix.** `grand-prix-traces.js` holds the five centerlines in metres and `grand-prix-routes.js` their scale and height profiles. Each world is in its own `gp-*.js` file and shares `gp-kit.js`. Suzuka crosses itself, so any ground lookup there needs the height of the level you mean. See [MAPS.md](MAPS.md) for the sources.
- **Drawing.** Karts and drivers on desktop have two simpler levels and a separate shadow shape per joint, all built in `KartArtDetails.cs`. Those shadow parts only cast, so switch them with `enabled`. `KartArtCircuit.cs` drops small distant pieces and simplifies shadows on courses 20–26.

Known gaps:

- On desktop course 2, about five computer karts per race boost into the shortcut near 1,045 m, run wide and get put back on the road, at 100cc and 200cc. `Guide` does not slow them for the bends inside a shortcut. Computer karts now steer in the air in every class, which cut 100cc rescues across all courses from 81 to 7.
- `replay-check`, `turns-check` and `party-tour` have not completed since the field grew to twelve. `input-check`, `solo-check`, `intro-check` and `xbox-check` look for menu buttons this branch no longer has.
- `rooms.test.mjs` measures a 120 Hz relay in real time and can fail on a busy machine. Run it alone to confirm.
