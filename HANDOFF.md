# Paintball Party development notes

The `kid-friendly` branch starts at `fd61962`. Keep its player archives, settings and distribution separate from the original game. The Unity product name is Sunday Service Kart Paintball and the standalone identifier is `com.sundayservice.kart.paintball`. The paintball packages launch directly without the original game's updater.

The standalone HTML and generated Unity imports are ignored by Git. When switching editions in one checkout, run `npm run build` and `npm run unity:prepare` on the destination branch before playing or building from source. Separate worktrees keep each edition's generated files independent.

## Shared art

- The six original driver IDs stay at 0–5. Callan, Gavin, Brian and Nolan occupy 6–9 in photo order. The reference photo is private and is not required to build the game. The family dogs Ada and Zelda are drivers 10 and 11. `dog-drivers.js` puts their trackside faces from `sharon-animals.js` on the driver rig, so change a face there. Their liveries belong to the driver, so another driver in the same kart gets the standard paint. Everyone in the game is a real person or dog. Do not add invented drivers.
- Edit outfits in `costumes.js`. The models feed both the browser and the Unity export. Run `npm run unity:prepare` before rebuilding Unity. Commit driver portrait changes in `UnityClient/Assets/Resources/UI` since the browser also uses them.
- Redraw the app icon with `npm run art:icon` after editing `tools/app-icon.js`, then commit `AppIcon.png` (64 pixels and up) and `AppIconSmall.png` (48 and down) in `UnityClient/Assets/Icon`, since they feed the desktop game, the installers and the browser tab.
- `aircraft-models.js` holds the biplane, the gyrocopter, their parking spots, the parachute and the scarf for both games. After a change run `node tools/unity-art.mjs aircraft`, since the exported files are not in Git. Seat, muzzle and smoke points appear again in `KartArtAircraft.cs` with X mirrored, and `aircraft-models.test.mjs` compares them. Parts in the color `TINT` take the pilot's paint. `--test-aircraft-art` takes pictures of everything on desktop.
- `SimAircraft.cs` flies them. `Airfields` lists the parking spots and the pace for every course, and `Gantries` lists what hangs over the road, since bridges and arches are not in the solids. Both were measured from the course models. After moving a road or a building, run `npm run test:unity -- --aircraft` and look at `--test-aircraft <folder> spots`. `RaceAircraft.cs` draws them and `RaceHUDAircraft.cs` holds the gauges and hints.
- The browser assigns a kart to each driver. The desktop version lets every driver choose any kart. In the Unity garage the starter choices are in `Selection.cs`.

## Races

- In the browser, `main.js` handles the picker and local setup, `race.js` runs the race and `paintballs.js` handles splashes and boosts. Use the checks in the [browser guide](README.md).
- On desktop, `SimRace.cs` advances at 60 Hz. `SimRounds.cs` handles paint trajectories and tags. `RacePaint.cs` draws the result for each camera. See the [desktop guide](UnityClient/README.md) for build and test commands.
- The shared Render host uses the server from main. `paintball-rooms.mjs` runs code-only races on versioned desktop and browser routes, v1 to v11. Keep the server module in sync across branches. Use a new route when incompatible input or simulation changes ship.
- Both games use twelve karts and three laps. Size per-seat arrays and masks from `SimRace.GridSize`. Start without a marker. Every marker fires paint. Kart HP moves with the chassis and driver HP stays with the driver. Both recover automatically.
- `party-music.js` and `tools/unity-routes.mjs` load the original title, twelve themes, New York finish, four instrumental encores and eleven instrumentals from Snazzikopia. The Grand Prix files carry their course number: the first take is `soundtrack/22.mp3` to `26.mp3`, the second is under `UnityClient/LegacyAudio/Encores/`. They are trimmed to the music and set to -16.5 LUFS at 128 kbps to match the other songs. Leave the original voice recordings and installers outside the playable builds. Verify the offline file with `npm run test:music`.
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

## Tricks, footwork and crashes in the browser

- **Karts.** `kart-ratings.js` holds speed, launch, steering, grip on dirt, weight and hang. Keep the shared columns in step with `SimRatings.cs`. After a change, run `node tools/kart-laps.mjs`. Every kart should stay within 3% of the average in all three driving styles.
- **On foot.** `footwork.js` holds the timings and the state in `r.foot`. `kart-party.js` moves the walker, and `foot-poses.js` and `foot-dust.js` only draw. Ask `evading(r)` before anything hits a walker. Slide is both side hops in one tick and roll is the trick modifier alone, so the room server sends nothing new.
- **Tricks.** `trick-table.js` is the book of moves and `tricks.js` runs them from the jump button, the wheel and the brake. `trick-moves.js` draws them. A racer in the air, on a rail or in a wheelie always goes through `ride` and then `flight`.
- **Crashes.** `throwKart` throws a kart. Ask `canThrow` first. While `r.crash` is set, `crashStep` moves the kart and nobody steers it. `throwShell` is the empty kart after a knockout and `throwDriver` the driver. `crash-view.js` draws all three and never writes to the race.
- **Together.** A throw calls `loseCombo`, which also clears every trick. `pose` in `motion.js` draws tricks only for somebody in a seat with the wheels under control. Anything new that takes a racer out of the seat has to call `dropTricks`. Hands and feet carry their own `side`, because a trick can swing a hand across the kart.
- **Saves.** Jump within a quarter of a second of touchdown saves a crash. One early press is forgiven. `catchLanding` and `SimCrash.cs` have to agree on both.

## New in 0.28.0

Team battle uses the race crew slots and the battle arenas. In the simulation, `Teams` covers both crew modes, `Battle` is the on-foot free-for-all, and `CrewBattle` is the paired arena game. Chassis IDs 4–7 add a tank, APC, motorcycle and chopper to the four kart pads. `SimBattleFleet.cs` handles vehicle selection and flight. `SimAirDefence.cs` owns deployable paint launchers. Art and seat binding live in `BattleArt.cs` and `RaceFleet.cs`.

Use `/paintball-v11` for this desktop release. Leave older room routes in place. Sync the relay and tests to main before deploying the public server. Run the simulation with `--matches`, then run the player with `--test-matches <directory>` to capture the split-screen controls and all five vehicles.

## New in 0.27.1

Paint Battle adds four shared karts on every map. `SimBattleKarts.cs` manages the first four chassis by kart ID. The player holding a reference to an empty kart may be anywhere on the map. Refer to `ParkedPose` and `ParkedInBattle` for its location and availability. Resolve boarding before movement, and runovers before paint. The desktop route is now `/paintball-v10`. Keep v9 for the previous builds and sync the relay to main before deployment.

## New in 0.27.0

Desktop uses `/paintball-v9`. The browser still uses `/paintball-web-v6`. Before opening public rooms, sync the relay and its tests to main and deploy the server. Keep all older routes. The new mode and arena numbers travel in the lobby and start messages. Bit 13 marks a rear throw on the same tick as the item action.

- `SimMatches.cs` pairs adjacent seats for Team race and runs the two arena games. `SimArena.cs` defines the layouts shared by movement, bots, the camera, art and minimaps. `SimRounds.RunOver` uses the tumble animation with a separate recovery for glancing impacts.
- Run `npm run test:unity -- --matches` and `npm run test:rooms`. Use `--test-matches <directory>` on a built desktop player to check menus, split screens and results.
- `lab-coat.js` supplies Zelda's colours to both editions. Regenerate the trackside rig, driver mesh and portraits together.

## New in 0.26.0

Desktop only. The browser game is unchanged and stays on `/paintball-web-v6`. Desktop races use `/paintball-v8`. The shared relay on main needs the v8 route in `paintball-rooms.mjs` for these desktop clients. Keep v7 and earlier routes for older releases.

- **Tuning.** `SimTuning.cs` is one table of values shared by every kart. A row holds the shipped value, the slider's limits and its hint. Read a value with `Tune[Knob.X]` and never cache it across ticks. An online race always uses `SimTuning.Shipped`, and `SimTuning.Classic` is how 0.25.1 drove. `TuningPanel.cs` is the panel. It only exists in the tuning build (`SSK_TUNING`), which has its own product name so no tuned lap gets into the family's records. `tools/apply-tuning.mjs` writes a saved file into the table and expects one row to a line.
- **Handling.** The tyres hold a small slip angle, let go as it grows and take hold again (`Tread`). `Lead` brings the nose back along the road when the wheel is let go. The 0.26.0 defaults come from the saved 200cc Suzuka tune. Opposite steering can reverse the turn during a held slide without losing sparks. Two tests guard the karts' characters: the Prius has to turn in 25% faster than the Mercedes, and no kart may be the best on more than seven courses. "Karts alike" above zero breaks both, so it ships at zero.
- **Flight.** The left stick controls height in both aircraft. In flight, bit 16 of the input word selects half-speed lift. On foot the same bit holds a jump. The gyro gun still uses the right stick.
- **Coins.** `SimPaintLoad.cs`. Call `LoseCoins` from anything new that hits a racer. Loose coins are part of the race, so they have to be the same on every computer.
- **Paint weight.** `PaintOn` counts units and `PaintDrag` is what is left of the top speed. A new paint weapon calls `Soak` next to `Stain`.
- **Crawling.** `MustReturn` on the ground is a crawl. Home is the only place to go, so whoever reaches the kart climbs in whatever they press. Do not bring back a button for it: tapping to scramble used to switch that off and left people crawling around beside their kart.
- **Animals and washers.** `SimCritters.cs` works out where each one stands from the race clock, so only the last fright is remembered. `OpenRoad` keeps them out of bends, hoops and shortcuts. Time trials have none. `CritterArt.cs` and `RaceRoadLife.cs` draw them. The washers are nobody in particular. Keep it that way.
- **Lasers.** `Laser` and `Beam` in `SimRounds.cs` reach their target in the tick they are fired. Each aircraft's muzzles are listed in `KartArtAircraft.cs`. On the desktop biplane they are the wing pods, and the browser keeps its guns.
- **Dares.** `SimDares.cs` only watches a race. Nothing in the simulation may read it.
- **Items.** `PrizeArt.cs` builds the items, `RaceItemShow.cs` shows them in the boxes, on the karts and as icons, and `RacePrizeEffects.cs` does the effects.
- **Kept between races.** `CourseScenery.ForRace` returns the last course if it is the same one, and `KartArt.Keep` holds on to racers for the session. Anything a race changes on the scenery has to be undone in `PutAway`. `--test-glow <folder> again` races nine courses twice and fails if the second race ends differently.
- **HUD text.** `RaceHUDText.cs` collects labels and draws each font in one go at `Flush`. Call `Flush` before drawing something that has to cover a label. A font atlas can be rebuilt at any time, so nothing may keep glyph positions past `ClearLayouts`.
- **Music.** The songs load in the background during the countdown (`RaceMusicImporter.cs`). Loading them at the green light froze the game for up to three quarters of a second.
- **Player checks.** `--test-turns`, `--test-controls` and `--test-replay` need a focused window on a screen of at least 1920×1200. On a bare virtual screen they fail for that reason alone.

## New in 0.25.1

Only the desktop simulation changed, so desktop races use `/paintball-v7` and 0.25.0 keeps `/paintball-v6`. The browser game is the same as in 0.25.0 and stays on `/paintball-web-v6`. The v7 rooms are on main and deployed.

- **Laps on the grass.** `CrossFlag` counts the finish line for 60 m to either side of the arch, in a kart or on foot. The browser game still wants the kart under the arch.
  - Someone who left the road in the last 450 m gets the lap as they cross. If they go even wider, they get it back on the road. The place on the road stays where they left it, now that far before the line, so turning back gains nothing.
  - Someone who left the road earlier gets the lap on the road past the line (`PastLine`). At Monaco a lower stretch runs by just beyond the grass, and a driver from there may only be turning round. Going back over the line or a recall cancels it.
  - Do not loosen this to "left late, came back early". At Suzuka two stretches are 63 m apart, and that version gave laps and finishes for hopping between them.
  - Leaving the road within 150 m after the line and coming back within 150 m before it is only a loop around the arch, so it earns nothing.
  - Leaving more than 450 m before the line and passing more than 60 m wide still loses the lap, as before.
- **Finishing on the grass.** `Coast` rolls a kart to a stop where it is and lands one that crossed in the air. A runner finishes the leap. A kart that comes down in water goes back to the road.

## New in 0.25.0

Both editions changed their simulation, so the 0.25.0 clients use `/paintball-v6` and `/paintball-web-v6`. Edition 0.24.0 stays on the v5 rooms, because the two versions would drift apart in one race. Both sets of rooms are already on main and deployed. A later room change needs its `paintball-rooms.mjs` on main and then a manual deploy in Render, which does not deploy by itself.

- **Desktop first.** The family plays the desktop game. The browser file ships with the same karts, tricks, crashes and aircraft and passes its tests, but this version was only reviewed and played through on desktop.
- **Seats.** A desktop brings one to four drivers into a room and a browser brings one. A room holds twelve.
- **Karts.** `SimRatings.cs` and `kart-ratings.js` hold the wider differences. Keep the shared columns in step.
- **Where to look.** Tricks and footwork, crashes, and aircraft each have a section or a bullet of their own in this file.

## New in 0.24.0

Edition 0.24.0 races on the v5 rooms. Routes before v5 still seat six and refuse courses 22 and up.

- **Reverse.** Brake alone now drives backwards. To park a kart in a test, hold gas and brake (mask 3). `Speed` and `r.v` stay positive. Read `Reverse` and `Course` in C#, or `r.reverse` and `way(r)` in JavaScript, for the direction. `SimAssist.cs` steers for people and `SimRivals.Guide` only drives the CPU. The assist also turns back a kart that is lost for ten seconds or wedged for four, so `Recoveries` can rise for people too.
- **Items.** The power and odds tables appear once per game, in `pickups.js` and `SimPrizes.cs`. Change both and update the expected hands in `items.test.mjs` and `PickupTests.cs`. `roadside-pickups.js` and `SimStands.cs` place the stands and prize boxes.
- **Paint coats.** The simulation records who hit whom, where and how hard. `paint-coat.js` and `SimCoat.cs` age the layers from the race clock and the shaders draw them. A new paint weapon has to call `Stain` or `splash` with the shooter and the point of impact, or it leaves no color.
- **High fives.** `PawPals.json` holds the figures and their moves. Keep the poses in `pal-moves.js` and `PalMoves.cs` in step. Set the dogs' sizes in `sharon-animals.js` and export again.
- **Trackside.** `trackside.js`, `street-kits.js`, `cloud-park.js` and `pumpkin-park.js` build the browser and bonus scenery. `CourseProps.cs` and `CourseDressing.cs` dress desktop courses 0–19. Scenery keeps clear of every pickup, and solids must not depend on the graphics tier.
- **Grand Prix.** `grand-prix-traces.js` holds the five centerlines in metres and `grand-prix-routes.js` their scale and height profiles. Each world is in its own `gp-*.js` file and shares `gp-kit.js`. Suzuka crosses itself, so any ground lookup there needs the height of the level you mean. See [MAPS.md](MAPS.md) for the sources.
- **Drawing.** Karts and drivers on desktop have two simpler levels and a separate shadow shape per joint, all built in `KartArtDetails.cs`. Those shadow parts only cast, so switch them with `enabled`. `KartArtCircuit.cs` drops small distant pieces and simplifies shadows on courses 20–26.

## Crashes on desktop

- `SimCrash.cs` holds the whole tumble. A flight is solved first and aimed at open road, then the spin is chosen so whole turns end at touchdown. Corners that hit the road give the next hop. Everything runs on the fixed tick from the race seed. `TossFor` lists how each hit feels.
- Call `Topple(kart, kind, pushX, pushZ)` to throw a kart and check `CanTopple` first. While `Crashing` is true nobody steers and `Hit` stays ahead of the clock, so older checks still hold. `Eject` throws the driver out and `Wreck` is the empty kart until it lands at `ParkedPose`.
- A throw never crosses the stripe, reaches a hoop's run-up or enters water, scenery or a ramp. It also leaves the line that steering help follows alone, so a child holding only the gas still makes every hoop.
- `RaceCrashes.cs` and `KartArtRagdoll.cs` only draw. Elbows, gloves, knees, shoes and heads are loose points in the world, and the race never reads them back.
- Blaster damage and shove are the `Bite` and `Push` columns in `SimRounds.cs`. `KnockoutHits` gives the hits needed.

## Tricks and footwork on desktop

- `SimTricks.cs` is the trick book, the combo and the star meter. `RaceTricks.cs`, `KartArtTricks.cs` and `TrickHUD.cs` draw it. `Score(kart, move)` adds a trick, `Points` adds to one that is held, and the combo banks after `ComboGap` runs out on four wheels. A repeat in a small hop scores without keeping the combo open, and a manual counts from its twelfth tick.
- `SimFootwork.cs` holds the run-up, leap, slide and roll. `Dodging` means nothing can hit the runner and `Sliding` makes them lower. Any new way to hurt somebody on foot has to respect both and call `Evaded` when it misses.
- `LoseCombo` is the only way to lose points. `Topple` and `Eject` call it, and it also ends the move in progress through `StopTricks`, so no pose survives a crash. Taking somebody's kart banks the points instead.
- One press does one job. The press that saves a crash is removed from the input in `LateSave`, and `PlanLanding` remembers a roll, a slide or a jump pressed while a thrown-out driver is still in the air.
- Desktop only: `Rest` gives anybody who crashes or is knocked out again within five seconds of driving off more peace each time, 1.5, 3 and then 4.5 seconds, and `RivalPace` slows a computer kart by up to 5% while it leads alone. Trying to speed up the karts chasing a player hardly changed any race, so nothing does that.
- `Weight` and `Hang` from `SimRatings.cs` shape ramps, bumps and crashes alike. A throw is scaled by the square root of hang over weight, held between .86 and 1.14 like in `crash.js`.
- Heavy karts do not ram anybody at 50cc or in the first five seconds, while the grid is still packed.
- A trick in a little hop gives a weaker boost than one off a ramp, in `PayCombo`. Without that a keyboard player who keeps tapping jump finishes half a place to a whole place higher.
- A pilot has `Running` set, so check `Piloting`, `Falling` or `Aloft` before touching anybody on foot. `Armour` in `SimAircraft.cs` is the share of blaster damage an aircraft takes. Change it together with `Bite`.
- Paint from a computer pilot is `Gentle` and leaves everybody `SparedHP`.
- `HandsOff` marks a thrown-out driver who has pressed no button since the landing. They climb back in at the kart by themselves.
- Players press the kart button a little too early or too late on the run back. `BoardUntil` keeps an early press for `HurriedThumb` ticks, and `HurryUntil` ignores a late one so it doesn't throw the driver out again.
- A controller button still held from the kart is not a new press on foot, and the gas button keeps meaning gas until it is let go. `carried` in `Controls.cs` tracks those buttons.
- `MixedTests.cs` covers one mix of flying, footwork and crashes at a time. `TogetherTests.cs` runs all of it in one race. Compare every field of `SimKart` there when adding one, because it is the same list two computers in a room must agree on.

Known gaps:

- On desktop course 2, about five computer karts per race boost into the shortcut near 1,045 m, run wide and get put back on the road, at 100cc and 200cc. `Guide` does not slow them for the bends inside a shortcut. Computer karts now steer in the air in every class, which cut 100cc rescues across all courses from 81 to 7.
- `turns-check` and `party-tour` have not completed since the field grew to twelve. `replay-check` drives two whole races in real time. It passes in about eight minutes when Chrome may use the graphics card. `input-check`, `solo-check`, `intro-check` and `xbox-check` look for menu buttons this branch no longer has.
- `rooms.test.mjs` measures a 120 Hz relay in real time and can fail on a busy machine. Run it alone to confirm.
