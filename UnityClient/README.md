# Sunday Service Kart for desktop

## Desktop 0.11.0

Race the **Cosmo Cup** in Grand Prix, or pick any of its four rounds in Single race and Time trial.

| Round | City | Along the route |
| --- | --- | --- |
| 1 | London | The London Eye turns above the Thames. Cross Tower Bridge and watch for red double-deckers. |
| 2 | St. Petersburg | Race the white nights past Palace Square and the Church of the Savior on Spilled Blood. |
| 3 | Prague | Ride the cobbles by Charles Bridge and watch for the swinging metronome and cream-and-red trams. |
| 4 | Shenzhen | Dive beneath the Civic Center and chase the neon skyline past Ping An Finance Centre. |

On the offline course screen, select **City tour**, press **T** or use Xbox **LB**. Left and right browse landmarks. Up and down change cities. Enter or Xbox **B** starts or pauses automatic playback. Back returns to your selections.

The city layouts compress real places into racing circuits. See the [course notes](../MAPS.md#cosmo-cup) for landmarks, shortcuts and references.

[Download desktop 0.11.0](https://github.com/RobSpectre/sunday-service-kart/releases/tag/v0.11.0-desktop) for Windows, macOS or Linux. Play solo or split-screen offline without a Unity account. Choose **Online** to [host or join a room](#get-on-the-grid) on the public server. Everyone in the room needs the same desktop version.

## Install or update

Quit all running copies before updating. The title and pause screens show which version you’re running. For a portable copy, extract the entire archive and keep the data folder beside the executable.

* On Linux, run **`./sunday-service-kart`** for automatic updates or `./SundayServiceKart.x86_64` to start the player directly.
* On Windows, run **Sunday-Service-Kart-Setup.exe** to install for your account. Launch from Start or the desktop shortcut for automatic updates. For a portable copy, run `SundayServiceKart.exe` inside the extracted Windows ZIP.
* On macOS, open **Sunday-Service-Kart-macOS.dmg**. Drag **Sunday Service Kart** onto the **Applications** shortcut, then eject the disk and open the game from Applications. Alternatively, extract the [macOS ZIP](https://github.com/RobSpectre/sunday-service-kart/releases/download/v0.11.0-desktop/Sunday-Service-Kart-macOS.zip) and move the app to Applications. The universal app supports Intel and Apple silicon.

The Windows portable ZIP and macOS app require manual updates. Windows Setup has no publisher certificate and the macOS app has no Apple notarization. Your operating system may warn you or block installation.

## Windows startup updates

If you installed the original 0.8.0 or an older version, run the [0.11.0 installer](https://github.com/RobSpectre/sunday-service-kart/releases/download/v0.11.0-desktop/Sunday-Service-Kart-Setup.exe) once over your existing copy to keep your saves and settings. Use the new Start menu or desktop shortcut. Old pins pointing to `SundayServiceKart.exe` bypass updates.

The shortcuts run `SundayServiceKartLauncher.exe`. It checks GitHub for newer desktop releases, including previews, and verifies the Ed25519 signature, download size and SHA-256 before running Setup. If the check fails or you're offline, it starts the installed game. See `%LOCALAPPDATA%\Sunday Service Kart\launcher.log` for the latest check. Use `--no-update` to skip one check, `--update-only` to update without playing, or set `SSK_AUTO_UPDATE=0` to disable automatic checks.

## Hardware

The Linux build targets x86-64. Allow 1 GB of free space for the player, an update and the previous version. Start with 8 GB of system memory for solo or 16 GB for four views. Those are estimates. A minimum GPU and guaranteed frame rate have yet to be established. See [Unity 6.3 desktop player requirements](https://docs.unity3d.com/6000.3/Documentation/Manual/system-requirements.html) for supported operating systems and graphics APIs.

## Linux startup updates

Keep the game in its own writable folder. The launcher checks this project's GitHub desktop releases on startup, including desktop previews. A newer Linux archive must have a valid Ed25519 signature over the version, filename, size and SHA-256 digest. The launcher verifies the download and its contents before swapping folders. The previous game stays beside the new one with its version number in the folder name. Preferences and ghosts live outside these folders.

If the check fails or the machine is offline, the installed game still starts. Use `./sunday-service-kart --no-update` to skip one check, `--version` to print the installed version, `--check-update` to check without installing or `--update-only` to install without starting the game. Set `SSK_AUTO_UPDATE=0` to disable startup checks. Updating uses Python 3.9+, OpenSSL 3 and a Linux filesystem supporting atomic directory exchange.

## Opening lap and controller guide

Follow Rob through Sharon as his friends catch up. The 17-second opening plays in the game engine. Skip controls activate after the fade-in so a launch click cannot dismiss the movie. Press **Esc**, **Space**, **Enter**, **A**, **B** or **Menu**, or click, to skip. On the title screen, press **R** or Xbox **X** to replay. Pass `--skip-intro` at launch to go straight to the title. The announcer and engine effects use the Effects slider.

Select **? Controls**, press **F1** or **?**, or use **View / Select** at the title, in setup, during selection, in Options or at a pit stop. The eight pages cover racing, tricks, walking, survival, kart setup, menus, Gymkhana and unused inputs. Move with the arrows, stick, D-pad or bumpers. Close with **Esc** or **A**. Your picks remain in place. Look under Racing for the Xbox layout selected in Options. Online races continue while you read the guide.

## Get on the grid

1. Choose **Race** or **Online**. In race setup, use up and down to select a row and left and right to change the mode, local player count, engine class or assigned controls. Confirm the mode to continue. **Enter**, **Space** or Xbox **B** selects. **Esc** or Xbox **A** goes back.
2. Each player locks in a unique driver, then picks a kart. Six drivers and 20 karts give you 120 combinations. In solo selection, move up or down to jump between rows or click a vehicle thumbnail. Two drivers can take the same model. The chassis sets top speed. **Rob** is the largest driver, with better braking, grip and resistance to knockback. **Curly** is the smallest, with quicker acceleration and tighter steering. These traits stay with the driver during a kart swap.
3. Confirm the kart to ready up, or open [Setup](#kart-setup) first. Once everyone is ready, choose a cup with left or right and a track with up or down. All 19 course portraits are in the gallery. Confirm again to race.

On a shared keyboard the WASD player chooses with **W/A/S/D**, confirms with **Space** and goes back with **Q**. The arrows player uses **all four arrows**, **Enter** and **Backspace**. Each gamepad uses its own stick or D-pad, **B** and **A**. Choose up to four local drivers with one input per player.

* **Single race** fills the six-driver grid with CPU rivals.
* **Grand Prix** runs four races in Cosmo or five races in Barber County, Air Capitol or New York. Each round awards 10, 7, 5, 3, 2 and 1 points. The last race breaks a tie.
* **Time trial** saves your quickest run on each course as a local ghost. Race solo without items, street events or rocket failures. Race records, cup placings and time trial ghosts are separate for each engine class. Earlier saves stay intact.
* **Host online** opens a room. Press **C** to copy the four-character code. Friends choose **Join online**, set up their local group, then type, paste or enter the code with the D-pad. Once two to six players are ready, the host can click **Grand Prix** or move **Left** from the first course column and confirm with **Enter** or Xbox **B**. **Tab** or Xbox **X** also switches race type. Confirm again to start. Choose a course or a full cup. Online and offline cups use the same tracks, points and tiebreaker.

Online races continue during pause. The last lap shows live positions without changing the gaps. You must be driving a kart to finish. Once the first human finishes, the other human drivers have up to 90 seconds. Drivers who are crawling get to recover within that time. Results appear once no human driver is still racing in a kart or waiting to revive. Anyone still on foot then gets a DNF and no points for that round. On results, confirm or go back to advance, or wait 15 seconds. Each device keeps its seats and controller assignments. The next round starts when all connected groups advance. Single races and completed cups return you to course selection with the same room code, drivers and karts. Back unlocks a kart. Click **Leave**, press **L** in selection, or choose **Leave room** during pause to disconnect. If the host leaves, the next connected computer takes over.

Desktop and browser players have separate rooms on the same service. To use a private server, see [Hosting desktop rooms](https://github.com/RobSpectre/sunday-service-kart/blob/main/HOSTING.md#unity-desktop-rooms).

## Speed classes

Pick **Engine** in Race setup, click a class on the course screen, or cycle with **G** or Xbox **Y**. Your choice carries across sessions. The host sets the pace online. Joiners keep their own defaults for their next local race.

| Class | How it drives |
| --- | --- |
| **50cc · Cruise** | Gentler launches and 68% of stock top speed. Try this class with the optional racing line while learning the roads. |
| **100cc · Sport** | The default. Full stock acceleration and top speed. |
| **200cc · Expert** | 20% more top speed, harder launches, stronger brakes and more steering authority over jumps. Start your turn before landing. |

The classes are arcade pace settings for every vehicle, including the electric cars and rockets. The garage and gear chart show the selected class before coin bonuses.

## New cars and circuits

* **Gymkhana Cossie**, **Audi Sport quattro S1** (Group B), **Subaru BRZ** and **1983 Nissan Fairlady Z** (rally trim) join the 0.11.0 garage. Use **T** at kart selection to tune tires, wing, suspension and gearing.
* **New Glenn** joins New Shepard in the garage. Watch its durability gauge. A [wreck](#driver-and-kart-damage) can set off other damaged karts nearby.
* **Ford Explorer Police Interceptor**, **Tesla Model 3 Plaid** and **Audi R8** bring a patrol SUV, an instant-launch EV and a V10 to the garage. The Plaid is a custom in-game Model 3. All ratings are fictional.
* **Hoonicorn**, **Hoonipig** (Hoonipigasus) and **Hoonitron** trade off straight-line speed, cornering and electric acceleration. **Airslayer**, **Family Huckster** and **BRATAROO** round out the Subaru lineup.

The three original cups each end with a fifth course. You can also pick any of them directly in Single race or Time trial.

| Cup | Fifth round | Look for |
| --- | --- | --- |
| Barber County | **Gyp Hills** | Red mesas, Flower Pot Mound and Twin Peaks |
| Air Capitol | **Hutchinson** | The Cosmosphere, Gowans Stadium and the Fox Theatre marquee |
| New York | **Two Bridges** | Brooklyn Bridge, Jane’s Carousel, Manhattan Bridge and City Hall Park |

## Kart setup

On the kart screen, press **T**, **Right Shift** on the arrow layout or **X** on an Xbox controller. You can also click **Setup**. Move up or down to select a part and left or right to adjust it. The kart turns to show the part you’re changing. Press the setup key again to save, or go back to discard your changes. Each local player has a separate setup for every vehicle. Choose **Reset to stock** and save to restore the defaults.

| Part | What changes |
| --- | --- |
| Tires | All-round is the default. Slicks grip asphalt and lose more speed on dirt. Rally tires help on grass. |
| Rear wing | Sport and high downforce tighten fast turns at the cost of top speed. |
| Suspension | Firm lowers the body and quickens turn-in. Soft raises it, smooths out rough ground and reduces crash damage. |
| Racing line | Off, Full or Braking. Arrows give visual cues only. Ease off for amber and brake for red. |
| Gearing | Short accelerates harder. Long stretches fifth gear. Balanced restores the stock ratios. |

For individual adjustments, choose **Edit gear ratios**. Each of the five forward gears and the final drive has five settings. A larger number increases pull and lowers the speed of the next upshift. Leaving too big a gap between adjacent gears costs acceleration. Engine power limits how much extra speed a tall fifth can deliver. Final drive changes all five gears together. The solo chart shows shift speeds and top speed in mph before coins or boosts. Choose **Done** to return, then **Save setup**. Shifting is automatic.

Steering is manual in every class. The game never turns you into a corner or brakes for you. The racing line follows the player through a kart swap. Parts and damage follow the vehicle. Old Guided setups retain a visible racing line.

## Driving

A connected controller and the keyboard both work for a single local driver. In split screen, a spare keyboard controls P1. A keyboard assigned to a specific player stays with that player. Hold brake at zero speed to reverse, including with auto acceleration enabled. Light steering inputs make small corrections at speed. Hold a direction for full lock, or release to settle the kart quickly.

The mouse belongs to the WASD player, then the arrows player, or P1 if the keyboard is free. In a kart, left-click to use an item, hold right-click to look back and middle-click to change camera. On foot with a pickup, move the mouse to aim and hold left-click to fire. A/D or Left/Right now strafe. Pausing or getting back in releases the pointer.

Each question box disappears for everyone for three seconds after collection. The other boxes in its row stay available. Coins 1–10 add 0.36 percentage points of top speed each. Coins 11–20 add 0.18 each for a maximum of 5.4%. A hit costs two coins. Overlapping boosts each expire on their own timer. The strongest active boost sets your speed limit. To draft, follow a moving kart in the same direction.

| Action | Keyboard 1 | Keyboard 2 | Xbox default |
| --- | --- | --- | --- |
| Accelerate | W | Up | B or X |
| Brake | S | Down | A |
| Turn | A / D | Left / Right | Left stick or D-pad |
| Hop, drift, trick | Space | Right Shift | RB or RT |
| Use item | F | Enter | LB or LT |
| Look behind | Q | Slash | Y or D-pad up |
| Change camera | V | Period | Left stick click |
| Get out / get in | E | Delete | Right stick click |
| Walk and turn | WASD | Arrow keys | Left stick |
| Loot or carjack on foot | Left Ctrl | Right Ctrl | B |
| Use equipment on foot | Hold F | Hold Enter | Hold RT or LB |
| Aim on foot | Turn with A/D | Turn with Left/Right | Right stick |
| Recover | R | Backspace | View |
| Pause | Esc or P | Esc or P | Menu |

## Gymkhana

Every kart can do these moves. Try them in **Time trial** to practice without traffic. The **Gymkhana** tab in the controls guide shows the buttons for your current controller layout.

* **Burnout** — Hold both pedals from a stop (W + S, Up + Down or Xbox B + A by default). Even with auto gas, press the throttle yourself. Release only the brake when the four segments fill, about 1.2 seconds in, to launch.
* **Donuts** — Steer left or right while holding both pedals. Ease the stick to open up the circle. The camera rises and the counter tracks each complete spin. Three arrows show the launch direction. Aim at your exit, keep the gas down and release the brake. The arrows show where you are pointing.
* **Reverse entry** — Above 60 mph, steer and hold brake plus drift (S + Space, Down + Right Shift or Xbox A + RB by default). The rear comes around while you keep moving forward. Watch the angle gauge. Release the brake or countersteer once it reaches 95° for a boost. Catch it before 1.15 seconds or before the car slows too much.

## Drifting and jumps

Hop and hold while steering to drift. A light turn at takeoff locks in your direction. If you jump straight, you can still pick a side in the air or just after landing. Steer into the bend to tighten your line and countersteer to open it up. Sparks build as the kart turns. Straightening out holds the charge. Release to boost. If a drift turbo is still active, reach orange or higher to chain another turbo. Try the rails, wall rides and two shortcuts on each track.

**Charge jumps.** Hops and charged jumps give you airtime without a speed boost. Land a trick, ride a wall or release a charged drift to gain speed. Hold jump while driving straight. Release after 0.2, 0.4 or 0.6 seconds to launch on blue, pink or gold. At 0.75 seconds the kart takes off automatically. Steering before the first tier starts a side hop. After the first tier you can aim the jump. Launching from pavement can clear grass. Hopping across grass keeps the off-road speed limit until you reach pavement.

**Tricks.** Tap jump again in the air for a 360 or a nose grab on a short hop. Add left or right for a kickflip or heelflip. Hold brake while tapping to backflip, or combine brake with left or right for a corkscrew or rodeo. Chain up to three moves. Repeating a command can add a big spin, a 720 or a hardflip. Varied, harder moves earn bigger landing boosts. For another boost from a hop or charged jump, take off moving forward at 16 mph or more, at least one second after the last rewarded landing from one of these jumps. You can still do tricks during that second. Ramps, rails and wall rides keep their own rewards.

**Christ Air and 360 Flip.** While airborne in a kart, hold the matching Ctrl key or push the right stick up and tap jump. Stay straight to lift out of the seat for a Christ Air. Steer either way to spin and roll the kart in a 360 Flip.

**Grinds.** Ride onto the cyan ramp. Queue a trick on entry, jump off during the grind, or ride to the end for an automatic 360 Flip. Longer grinds build speed, points and airtime.

### Course challenges

* **Slalom** rewards three blue gates in sequence. The three segments show your progress. A miss or recovery breaks the chain.
* **Air rings** sit beyond orange ramps. Drive through the gold ring in the air for a boost. Add a trick for a longer burst.
* **Service lanes** split the road. The green cross restores 22 HP and 54 kart points. The yellow arrows give a sprint boost. Each split pays out once per lap.

### Driver and kart damage

Every driver starts with **100 HP**. At zero, steer and crawl for six seconds before returning with full health and two seconds of protection. To loot, get out near a crawling rival and tap **Ctrl** or **B** within 4.5 metres. Each downed driver can be looted once per fall. You can take up to five coins, a held item or equipment if there’s space, or salvage for repairs.

Each kart starts with **220 durability**. Light taps are forgiving. Repeated hard impacts leave scrapes and smoke, then a wreck knocks you out of the race for six seconds. Wrecks reach eight metres. **New Glenn** is a separate kart with a **34-metre** blast that can set off other damaged vehicles. Watch for the danger marker. A shield or solid cover can protect you. A destroyed kart is replaced when you revive.

Question boxes offer **20 items**. **Taser** needs a clear shot at one rival ahead and keeps its charge without a lock. **Stun grenade** disables a group. **Boom barrel** explodes on contact or when its fuse runs out and pushes drivers away within 14 metres. **Land mine** drops behind you, arms in 0.6 seconds and blasts out to nine metres. Mines can set off other armed mines. Keep clear of your own explosives. Use solid cover.

**Storm Chaser** follows the leader, even during a last-second pass. Jump at the strike, shield or use a cowbell. Only racers in fourth to sixth can draw it, starting 20 seconds into the race. The entire field shares a maximum of two charges per race, with at least 45 seconds between shots. **Pit kit** restores 45 HP and 90 kart points and gives a short boost. Time trials skip combat, damage and service lanes.

### On foot and off course

Click **R3**, press **E** or use **Delete** on the arrow layout to hop out. Walk back within 5.5 metres of your parked kart and use the same button to get in. Time trials, rocket failures and the Wichita thief have separate exit rules.

On foot, tap **B**, **Left Ctrl** or **Right Ctrl** on the arrow layout within nine metres of a rival. Catch the door, pull the driver out and swing into the seat while the kart brakes. An empty kart is ready to drive immediately. You keep your race progress and get the new kart's handling. A displaced racer can grab another ride or wait five seconds for a replacement.

On foot, follow the gold **PICKUP** gun icon and its distance to the nearest available pickup. The side arrow tells you which way to turn when it’s out of view. Your kart has a separate return arrow. On Sharon, look for the barn on the right 70 metres past the starting line.

The **Master Sword & Shield** briefly guards you during a swing. Aim a **Katana** straight at a rival to deal heavy damage. Use **Nunchucks** for quick attacks up close or sweep with the **Bo** to reach nearly seven metres. Press **F1** and open **Weapons** to check the moves.

Each course has **30 pickups**, including the Slugger, Fair mallet and Taser alongside the original arcade equipment. Most are in open barns and service bays. The others are outdoors. Each spot restocks after 16 seconds. The infinity symbol means unlimited shots. Walk onto a different color to switch. Your driver keeps the equipment through kart changes and equips it again the next time you step out. Your kart item stays separate.

With a blaster, move and strafe on the left stick and aim on the right. The [reticle](../docs/desktop-aim.jpg) turns mint when lined up, flashes gold on a hit and disappears when you get back in. Hold **RT** or **LB** for a continuous burst, and use **RB** to hop. Hold **F** or **Enter** on the keyboard to fire forward with assisted targeting. You can also fire into open space. The portrait shows who is selected. White pickups are a prank. The blue, orange and purple blasters add one, three and two marks respectively. A hit jolts a moving kart toward the shoulder. Six marks pop the driver out and leave the kart parked. Get back in after landing, or grab someone else's ride. A shield blocks marks. The green RPG immediately ejects vulnerable drivers within six metres of the impact. Solid scenery blocks the effect. You can reboard after landing.

A nearby shot sends people running for cover. The crowd regroups after about five quiet seconds. Startling a heckler interrupts their windup. Anything already in the air keeps moving. Pedestrians take no damage.

**Roadside hazards.** On the Kansas courses outside the plant, the red warning points to a crying heckler. Change lanes after the windup to dodge the can.

**Options → Audio out** cycles through playback devices with Left/Right. The choice is saved for this game. Select **System default** to follow your OS. If the chosen device is unavailable the game uses the default. Reopen Options to refresh the list after connecting a device. Linux uses the system OpenAL library (`libopenal.so.1`) for alternate outputs.

**Options** also changes music, effects, gamepad mapping and local auto acceleration. Use **M** to toggle music during a race. Each Air Capitol course alternates a new arrangement with the original race music. For music credits and third-party notices, see `credits.txt` and `ENCORES.txt`.

## Out on the course

* The main road is 18 metres wide, with room to race four abreast. Shortcuts are tighter. The speed penalty ramps up across the shoulder. With stock equipment in deep grass you retain 85% of top speed, or 93% in the combine. Items and boosts work off-road. Thrown kart items follow the direction of launch and rebound from walls and solid scenery. Drive or walk as far as you want on dry land. Water and the edge of the map trigger automatic recovery. Bridges and roads over water are safe. When you reach pavement, the kart picks up the road or shortcut under its wheels and resumes racing there, even after a long detour. Crossing the extended finish line forward from the final approach counts even beyond the shoulder. A cross-map jump can still leave a timing gate outstanding. Go back to that checkpoint or press **View / R** to recover there.
* Hit [striped barricades](../docs/breakaway.jpg), traffic cones, hay stacks, wooden fencing and removable bridge rails to knock them loose. Pieces tumble clear and leave a gap for the rest of that race. A high enough jump clears them. Ramps, wall rides and structural supports stay in place.
* Solid walls, roofs, cliffs and [Kiowa’s freight cars](../docs/kiowa-train.jpg) stop karts and runners. Glancing hits slide along the wall. Ram a weak storefront, market stall or freight wagon, or break it with explosives. A breach stays open for the rest of the race. Large buildings, landmarks, locomotives and bridge supports stay solid. The Old Town freight crossing leaves room to drive underneath. Walls block shots and kart theft. Enter pickup bays through the open ends.
* In Sun City, watch for the sheriff outside the Velvet Rose brothel opposite Buster’s Saloon. Dodge the highlighted lane, jump or use a shield. Time trials keep the street clear.
* Kiowa’s rolling round bales are now six metres across. The rectangular Idiot Cubes from karts grew by about 14% from 0.8.1.
* The [Sharon marchers](../docs/sharon-march.jpg) carry double-sided signs opposing the data center, including one with explicit language. The four chants rotate between encounters. The new call-and-response clips were produced offline with Kokoro and [this generator](../tools/unity-rally.py). Spectators react to passing racers, the band performs at South by Sharon, and the Boeing picketers and New York marchers gather at the verge before crossing.
* The ground rises and falls gently in Barber County, with steeper grades in the cities. Watch your line when the surface changes beneath the tires. In Sharon, a crowd campaigning against the data center blocks most of the road. Follow the arrow to pass through the opening.
* In Wichita, change lanes when the thief calls out, hop over him or use a shield. A clean dodge earns a boost. If he takes your ride, keep accelerating and steering on foot. Your kart comes back after seven seconds.
* At the **Boeing Plant**, yellow hard hats wave you on. Workers in red MAGA caps throw spinning wrenches. Watch the landing mark and change lanes. On one randomly chosen lap, seven picketers form a line, chant “Scab!” and leave one side open. Follow the yellow arrow, hop over the line or use a shield. Contact briefly slows you down.
* In New York, watch for protesters and SantaCon stragglers. Drive through the guitarist’s floating notes for an **Encore** boost.
* New Shepard can blow up on the last lap. A replacement arrives after seven seconds so you can drive across the line. Each eligible race has one 20% roll for the whole field, even if several players chose the rocket. After a failure is scheduled, the next four races with a human rocket choice are protected. Protection persists on the device and is shared in the room. Time trials and races without a human rocket choice do not spend protection.

## Open the project

The complete Unity source archive includes the generated art, roads and audio. The art exporter also generates the collision files. After changing the packed scenery, run `node tools/unity-solids.mjs` to regenerate just those files or use `--check` to verify them. For a Git checkout, run these commands at the repository root first with Node 22.12+ and Chrome or Chromium installed. The exporter uses Playwright's Chromium if it cannot find Chrome on Linux. Set `CHROME_PATH` to choose a different installation.

```sh
npm ci
npx playwright install chromium
npm run unity:prepare
```

Open this directory in Unity 6000.3.30f1 with desktop build support for your target. Open `Assets/Scenes/Sunday.unity` and press Play. Artwork is instantiated at runtime. The **Sunday Service Kart** editor menu validates all 15 routes and builds the active desktop target. From the repository root, a Linux example is

```sh
Unity -batchmode -nographics -quit -projectPath "$PWD/UnityClient" -buildTarget Linux64 -executeMethod SundayServiceKart.BuildClient.Build -logFile -
python3 tools/unity-package.py linux
```

For a driving comparison, run `npm run test:unity -- --handling` from the repository root. It runs one lap per course with two keyboard sampling intervals and an analog profile. It reports steering changes, lap time, off-road time, mean lateral offset and recoveries. Run `npm run test:unity -- --classes` to cover all 20 cars, 19 courses, three engine classes and three input profiles (3,420 laps). Run `npm run test:unity -- --rivals` to check 912 CPU finishes at 50cc and 200cc across four starting seeds. Run `npm run test:unity -- --balance-all` for 6,840 laps comparing all 120 stock pairings in each class. This uses the same scripted inputs and normalizes times by course average.

For Windows and macOS use `Win64` and `OSXUniversal` respectively. Package with `windows`, `mac` or `source`. The package script writes to `Builds/Release` by default. To keep local previews separate, run `python3 tools/unity-package.py --output-dir UnityClient/Builds/Preview-0.11.0 all` from the repository root. The simulation suite runs independently of the editor with .NET 8 using `dotnet run -c Release --project Tests/Simulation.csproj` from this directory.

For maintainers publishing an update, set the bundle version before rebuilding. After rebuilding all three platforms, run `python3 tools/prepare-desktop-release.py --notes-file <notes.md>` at the repository root on the signing machine. It packages and signs the player, verifies the Linux installation against the launcher key, writes the checksums and prints the GitHub release command. Review the commit and run that command when ready. A push to main alone publishes Pages. Publish the Linux tarball and its matching `Linux.ed25519` signature together under `vX.Y.Z-desktop` on GitHub. Keep the private signing key outside the repository.
