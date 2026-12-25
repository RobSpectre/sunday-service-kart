# Sunday Service Kart · Paintball Party

## Start a race

Extract the whole archive. Keep the game and its data folder together. Open `SundayServiceKart.x86_64` on Linux, `SundayServiceKart.exe` on Windows or `Sunday Service Kart.app` on macOS.

1. Choose **Play solo** or **Play together**. For a shared game, select two to four players. Use the **Mode** row to switch between **Split screen** and **Take turns**.
2. In split screen, assign a keyboard layout or a controller for each player. Pick a driver and a kart. The four costume racers are Callan, Gavin, Brian and Nolan. All ten drivers can use any of the 25 karts.
3. Choose one of the 22 courses. Each race is one lap at 50cc, with six karts on the road.

Press a key to skip the opening ride. Your kart accelerates automatically. Pick up a blaster on the road, then hold Paint to tag racers. Driver and kart each have 100 HP. If either bar empties, a brief timeout or repair lets you recover.

Press **E** or click the right stick to hop out. Run to a parked or occupied kart, then press the same button to take it. A displaced driver gets a spare. Call your own kart with **R** or **View**. Race progress stays with the driver. Kart HP stays with the vehicle.

## Online rooms

1. Use Paintball Party 0.20.0 or later on all computers for the full set of challenges. Windows, macOS and Linux can share a room. Choose **Online** and set the number of local drivers and their controls.
2. Choose **Create room** and select drivers, karts and course. Give the six digits to your friends. Only share them with people you want in the room.
3. Other players choose **Join room**, enter those digits, then pick their drivers and karts. If two players choose the same driver the newcomer gets an available one.
4. Check the roster before choosing **Start race**. A room needs at least two devices and supports up to six drivers. The host's course and Clubhouse layout apply to everyone. Choose **Back to room** on every device to play again.

Online races continue when someone pauses. A computer driver takes over for disconnected seats. Rooms have no chat or public directory. The browser edition and original game use separate rooms on the same server.

## On the course

Find **Cloud Carnival** under Air Capitol and **Pumpkin Parade** under Barber County. With either selected, press T or LB for a scenic tour. Use left and right to look around and Esc or A to return.

On **Sharon**, **Times Square** and **Pumpkin Parade**, listen for Toasty on the right side of the road. When he calls out, aim for either outside lane to dodge the three marked peanut landings. A spin costs speed but leaves your HP alone. Online rooms with an older 0.19 player skip this challenge.

Look for **Zelda**, the chocolate Labrador with the teal collar, running a loop near the finish line on the last stretch of every course.

## Music

The title theme plays in the garage and the race music starts at the green light. Air Capitol encores alternate with the original arrangements. Press **M** to mute or restore music. Change **Options → Music** and **Options → Effects** independently. See `credits.txt` for music credits.

## One controller for everyone

In **Take turns**, choose each driver in the **Play together** menu, then pick a course. Each driver uses their starter kart. Share one keyboard or controller. Press **Race!** to start your lap and **Next player** to hand over. Each player can change their steering assist at the handoff or by pausing. After the last lap, check the family results for the fastest time, most tags and most stars.

## Try another lap

Watch the meter above the lap strip. Follow close behind a kart to fill the draft meter. A quick turn through a bend builds drift sparks and a burst of speed on exit. Hold a straight jump to charge it and release to spring into the air.

At the finish, choose **Race again** for a rematch or **Next course** to keep your drivers and karts. On solo laps, watch for time comparisons with your best lap at a quarter, halfway and three quarters. Records stay separate for each course and block layout.

## Steering assist and Clubhouse

**Steering assist** starts on. Open **Options** to change it for player one. In **Play together**, each player can pick their own setting. Pause during a race to switch any seat on or off without losing your place. Auto gas stays on. Each seat remembers its own preference.

Open **Clubhouse** from the title to choose a flying buddy, mix a race or look through the family star book. Use the arrows or stick to move. Choose a block to change it, or type a six-digit code. A 1 gives you a ramp, a 2 gives you balloons to pop with paint, and a 3 gives you a pair of turbo gates. Try `332211`. Turn blocks off to race a classic lap.

Steer over the glowing paw prints to high-five Poppy, Biscuit and Sprig for a boost. All three bring a duck parade. Earn six stars and three high fives with one kart in the same lap to win a crown for that course. Visit the course again to see the crown, or try `131313` for a bunny surprise. Stars, high fives, crowns, times and buddies stay on the device.

## Screens and controllers

Use **Options → Graphics** to pick Auto, Performance, Balanced or Quality. Auto considers your graphics card, number of players and frame times. If the game feels slow, try Performance and a smaller size under **Options → Window**. The Screen row moves the game between monitors. Scenery detail updates when you load the next race.

If a controller disconnects, the local pause menu opens. Online races continue. Reconnect it or press Start on a new pad, then resume. The other players keep their seats.

Try the four printable challenges in `race-tickets.pdf`, included next to this guide in the desktop downloads. Each code works on every course. Match the six pictures in **Build a race** if you're playing with a controller.

## Controls

Use the arrow keys or the stick to move through menus. Confirm with Enter or B and go back with Esc or A. Press F1 or the controller View button in a menu to see the controls for your chosen layout.

| Action | WASD | Arrows | Xbox default |
| --- | --- | --- | --- |
| Steer | A / D | Left / Right | Left stick or D-pad |
| Paint | F | Enter | LT or LB |
| Exit or take a kart | E | Right Ctrl | Click right stick |
| Call your kart | R | Backspace | View |
| Speed up | W | Up | B or X |
| Slow down | S | Down | A |
| Hop | Space | Right Shift | RB or RT |
| Look back | Q | Slash | D-pad up |
| Pause | Esc | Esc | Menu |

## Build the desktop game

The project uses Unity 6000.3.30f1 and the Input System. Install the build module for your target platform. From a repository checkout, use Node.js 22.12 or newer, Chrome or Chromium, and the following commands in the repository root.

```sh
npm ci
npm run unity:prepare
node tools/unity-solids.mjs --check
```

The preparation step exports the routes, drivers, karts, scenery, coin and question box. It refreshes the driver catalog and removes stale generated assets. Set `CHROME_PATH` to select a browser if needed. A prepared Unity source archive already contains the generated imports.

Open the UnityClient folder in Unity, select the target platform and choose **Sunday Service Kart → Build desktop player**. The build goes in `Builds/Paintball`. For a Linux command-line build from the repository root, run this command with the Unity editor on your path.

```sh
Unity -batchmode -nographics -quit -projectPath "$PWD/UnityClient" -buildTarget Linux64 -executeMethod SundayServiceKart.BuildClient.Build -logFile -
python3 tools/unity-package.py linux
```

The packager validates the game files and writes to `UnityClient/Builds/Paintball/Release`. It also accepts `windows`, `mac` or `source`.

## Local game set

After building the offline page and all three desktop players, run `python3 tools/package-party.py` from the repository root. This collects the standalone page, server ZIP, Windows, Linux, macOS, prepared Unity project and SHA-256 checksums in `UnityClient/Builds/Paintball/Release`. To verify an existing set, run `python3 tools/package-party.py --check`. These commands stay local.

## Verify changes

With the .NET 8 SDK available, run these from the repository root after preparing the game.

```sh
npm run test:unity -- --party
npm run test:unity -- --playtest
npm run test:unity -- --rivals
npm run test:unity -- --classes
npm run test:unity -- --balance-all
```

Launch the built player with `--test-course-loads` to check the garage, solo launch and all 22 courses in four-player split screen. Run it separately with `--test-controls` and keep the game window focused to check the three controller layouts. Run `--test-turns` in a focused window to verify four handoffs and saved steering preferences with a virtual controller. All three checks exit automatically.

Run `--test-party-views <output-folder> --test-pals` for screenshots of the high fives and parades. For a resize and rematch test, run `-screen-fullscreen 0 -screen-width 1280 -screen-height 720 --test-replay <output-folder>` on a 1920×1080 or larger screen. Use a separate test profile for player checks.

To compare render performance, run `--race-stats --graphics Auto --benchmark-race 20 --benchmark-views 4 --benchmark-frames 180 --benchmark-uncapped`. The log reports the graphics adapter, view size, frame-time percentiles, frames over budget, draw calls and triangle counts. Use the same display, resolution, driver, course, view count and background load for comparisons.
