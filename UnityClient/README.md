# Sunday Service Kart for desktop

## Desktop 0.16.0

[Download desktop 0.16.0](https://github.com/RobSpectre/sunday-service-kart/releases/tag/v0.16.0-desktop) for Windows, macOS or Linux. Race **20 courses** with **six drivers and 25 karts**. Play solo or split-screen offline without a Unity account. Choose **Online** to [host or join a room](#get-on-the-grid) on the public server. Everyone in the room needs the same desktop version.

* **Three new rides.** Look for the [Funk Wagon, Ford Granada and Delta 88 Brougham](#cars-and-circuits) at the end of the garage.
* **Screen selection.** Open [Options → Screen](#hardware) from the title or pause menu to move the game to another monitor.
* **On-foot camera.** Tap [D-pad left, Z or Home](#on-foot-gear-and-movement) to change camera distance. Use **Y**, **Q** or **Slash** to switch shoulders while armed.

Race the **Cosmo Cup** in Grand Prix, or pick any of its five rounds in Single race and Time trial.

| Round | City | Along the route |
| --- | --- | --- |
| 1 | London | The London Eye turns above the Thames. Cross Tower Bridge and watch for red double-deckers. |
| 2 | St. Petersburg | Race the white nights past Palace Square and the Church of the Savior on Spilled Blood. |
| 3 | Prague | Ride the cobbles by Charles Bridge and watch for the swinging metronome and cream-and-red trams. |
| 4 | Shenzhen | Dive beneath the Civic Center and chase the neon skyline past Ping An Finance Centre. |
| 5 | Tokyo | Hold hop and steer through bends to drift a total of 60 m on pavement before the finish. |

On the offline course screen, select **City tour**, press **T** or use Xbox **LB**. Left and right browse landmarks. Up and down change cities. Enter or Xbox **B** starts or pauses automatic playback. Back returns to your selections.

The city layouts compress real places into racing circuits. See the [course notes](../MAPS.md#cosmo-cup) for landmarks, shortcuts and references.

## Install or update

Quit all running copies before updating. The title and pause screens show which version you’re running. For a portable copy, extract the entire archive and keep the data folder beside the executable.

* On Linux, extract the [Linux archive](https://github.com/RobSpectre/sunday-service-kart/releases/download/v0.16.0-desktop/Sunday-Service-Kart-Linux.tar.gz). Run **`./sunday-service-kart`** for automatic updates or `./SundayServiceKart.x86_64` to start the player directly.
* On Windows, run [Sunday-Service-Kart-Setup.exe](https://github.com/RobSpectre/sunday-service-kart/releases/download/v0.16.0-desktop/Sunday-Service-Kart-Setup.exe) to install for your account. Launch from Start or the desktop shortcut for automatic updates. For a portable copy, run `SundayServiceKart.exe` inside the extracted [Windows ZIP](https://github.com/RobSpectre/sunday-service-kart/releases/download/v0.16.0-desktop/Sunday-Service-Kart-Windows.zip).
* On macOS, open [Sunday-Service-Kart-macOS.dmg](https://github.com/RobSpectre/sunday-service-kart/releases/download/v0.16.0-desktop/Sunday-Service-Kart-macOS.dmg). Drag **Sunday Service Kart** onto the **Applications** shortcut, then eject the disk and open the game from Applications. Alternatively, extract the [macOS ZIP](https://github.com/RobSpectre/sunday-service-kart/releases/download/v0.16.0-desktop/Sunday-Service-Kart-macOS.zip) and move the app to Applications. The universal app supports Intel and Apple silicon.

The Windows portable ZIP and macOS app require manual updates. Windows Setup has no publisher certificate and the macOS app has no Apple notarization. Your operating system may warn you or block installation.

## Windows startup updates

If you installed the original 0.8.0 or an older version, run the [0.16.0 installer](https://github.com/RobSpectre/sunday-service-kart/releases/download/v0.16.0-desktop/Sunday-Service-Kart-Setup.exe) once over your existing copy to keep your saves and settings. Use the new Start menu or desktop shortcut. Old pins pointing to `SundayServiceKart.exe` bypass updates.

The shortcuts run `SundayServiceKartLauncher.exe`. It checks GitHub for newer desktop releases, including previews, and verifies the Ed25519 signature, download size and SHA-256 before running Setup. If the check fails or you're offline, it starts the installed game. See `%LOCALAPPDATA%\Sunday Service Kart\launcher.log` for the latest check. Use `--no-update` to skip one check, `--update-only` to update without playing, or set `SSK_AUTO_UPDATE=0` to disable automatic checks.

## Hardware

Open **Options → Screen** from the title or pause menu. Use the left and right controls or click either side of the row to move the whole game, including all split-screen views. The row shows the screen number and resolution. The footer shows the display name. The game saves a successful selection and uses an available screen if your usual one is disconnected. Launch with `-monitor` and the screen number to override your choice for one session.

Choose **Options → Graphics** from the title or pause screen. Try **Performance** on an older laptop or mini PC. **Auto** selects Performance on Intel HD, UHD and Iris graphics even when the driver reports several gigabytes of shared memory. A preset you picked manually stays selected until you change it.

All presets keep the HUD at screen resolution, share one tire smoke effect across split views and use the same physics. Performance simplifies small trim, round props and thin window panels, and packs untextured scenery into smaller vertex buffers. It keeps full showroom models and animates distant spectators less often. Start a new race to see changes to models and scenery.

Performance uses fewer triangles on distant karts and drivers. Race audio loads before the green light. Solo Performance races use up to three Unity job workers unless you specified `-job-worker-count`. Leaving the race restores the previous count. Split-screen, Balanced and Quality retain their usual worker counts. Use `--race-stats` to see the active count and the render size of each view.

| Preset | Combined racing view budget at 16∶9 | Scenery and shadows |
| --- | --- | --- |
| Performance | Up to 1280 × 720 | Simpler planting, shorter crowd range, contact shadows |
| Balanced | Up to 1920 × 1080 | Full planting, shorter hard shadows |
| Quality | Native resolution | Full draw distance, soft shadows and antialiasing |

For a one-run comparison, pass `--graphics auto`, `--graphics performance`, `--graphics balanced` or `--graphics quality` to the player. Add `--race-stats` to log the size of each racing view and five-second samples of frame rate, frame time and smoke particle counts. Each sample also includes the longest frame, the number of frames over 33.3 ms and the number of garbage collections.

The Linux build targets x86-64. Allow 1 GB of free space for the player, an update and the previous version. Start with 8 GB of system memory for solo or 16 GB for four views. Those are estimates. A minimum GPU and guaranteed frame rate have yet to be established. See [Unity 6.3 desktop player requirements](https://docs.unity3d.com/6000.3/Documentation/Manual/system-requirements.html) for supported operating systems and graphics APIs.

## Linux startup updates

Keep the game in its own writable folder. The launcher checks this project's GitHub desktop releases on startup, including desktop previews. A newer Linux archive must have a valid Ed25519 signature over the version, filename, size and SHA-256 digest. The launcher verifies the download and its contents before swapping folders. The previous game stays beside the new one with its version number in the folder name. Preferences and ghosts live outside these folders.

If the check fails or the machine is offline, the installed game still starts. Use `./sunday-service-kart --no-update` to skip one check, `--version` to print the installed version, `--check-update` to check without installing or `--update-only` to install without starting the game. Set `SSK_AUTO_UPDATE=0` to disable startup checks. Updating uses Python 3.9+, OpenSSL 3 and a Linux filesystem supporting atomic directory exchange.

## Opening lap and controller guide

Follow Rob through Sharon as his friends catch up. The 17-second opening plays in the game engine. Skip controls activate after the fade-in so a launch click cannot dismiss the movie. Press **Esc**, **Space**, **Enter**, **A**, **B** or **Menu**, or click, to skip. On the title screen, press **R** or Xbox **X** to replay. Pass `--skip-intro` at launch to go straight to the title. The announcer and engine effects use the Effects slider.

Select **? Controls**, press **F1** or **?**, or use **View / Select** at the title, in setup, during selection, in Options or at a pit stop. The guide covers racing, tricks, walking, survival, kart setup, menus, Gymkhana, weapons, tools and unused inputs. Move with the arrows, stick, D-pad or bumpers. Close with **Esc** or **A**. Your picks remain in place. Look under Racing for the Xbox layout selected in Options. Online races continue while you read the guide.

## Get on the grid

1. Choose **Race** or **Online**. In race setup, use up and down to select a row and left and right to change the mode, local player count, engine class or assigned controls. Confirm the mode to continue. **Enter**, **Space** or Xbox **B** selects. **Esc** or Xbox **A** goes back.
2. Each player locks in a unique driver, then picks a kart. Six drivers and 25 karts give you 150 combinations. In solo selection, move up or down to jump between rows or click a vehicle thumbnail. Two drivers can take the same model. The chassis sets top speed. **Rob** is the largest driver, with better braking, grip and resistance to knockback. **Curly** is the smallest, with quicker acceleration and tighter steering. These traits stay with the driver during a kart swap.
3. Confirm the kart to ready up, or open [Setup](#kart-setup) first. Once everyone is ready, choose a cup with left or right and a track with up or down. All 20 course portraits are in the gallery. Confirm again to race.

The full-body portraits show how the drivers compare. Traffas has broad shoulders, Keegan is tall and lean, Rob has a heavy build, Jess has a light frame, Brock is stocky and Curly is the featherweight. Their new looks carry over to the cockpit and the track. The handling bonuses stay the same.

On a shared keyboard the WASD player chooses with **W/A/S/D**, confirms with **Space** and goes back with **Q**. The arrows player uses **all four arrows**, **Enter** and **Backspace**. Each gamepad uses its own stick or D-pad, **B** and **A**. Choose up to four local drivers with one input per player.

* **Single race** fills the six-driver grid with CPU rivals.
* **Grand Prix** runs five races per cup. Select **Next race** to keep your driver, car and setup. **Leave cup** ends the series. Each round awards 10, 7, 5, 3, 2 and 0 points. The last race breaks a tie.
* **Time trial** saves your quickest run on each course as a local ghost. Race solo from a seated start with three cider charges and no combat. Tokyo still requires 60 m of drift. Race records, cup placings and time trial ghosts are separate for each engine class. Earlier saves stay intact.
* **Host online** opens a room. Press **C** to copy the four-character code. Friends choose **Join online**, set up their local group, then type, paste or enter the code with the D-pad. Once two to six players are ready, the host can click **Grand Prix** or move **Left** from the first course column and confirm with **Enter** or Xbox **B**. **Tab** or Xbox **X** also switches race type. Confirm again to start. Choose a course or a full cup. Online and offline cups use the same tracks, points and tiebreaker.

Online races continue during pause. The last lap shows live positions without changing the gaps. You must be driving a kart to finish. Once anyone crosses first, including a CPU, the remaining drivers have at most **20 seconds**. Results appear earlier if all human players finish. Anyone still racing at the cutoff gets a DNF, zero points and no finishing purse. On results, confirm or go back to advance, or wait 15 seconds. Each device keeps its seats and controller assignments. The next round starts when all connected groups advance. Single races and completed cups return you to course selection with the same room code, drivers and karts. Back unlocks a kart. Click **Leave**, press **L** in selection, or choose **Leave room** during pause to disconnect. If the host leaves, the next connected computer takes over.

Desktop 0.16.0 connects to `wss://sunday-service-kart.onrender.com/race-v21` by default. Desktop 0.15.0 stays on `/race-v20`. Browser players and earlier desktop versions use separate rooms. For a [private server](../HOSTING.md#unity-desktop-rooms), launch with `--server ws://127.0.0.1:8080` on the host. Use the host’s LAN address on other computers. The game adds the room path automatically.

## Paddock and Le Mans start

Single races and Grand Prix rounds start in the paddock. Time trials skip it and start in the car.

Walk up to a stand using the left stick, D-pad, WASD or arrow keys. You have **20 seconds** once everyone has loaded. The race clock stays stopped and weapons stay disabled. To lock in your choices, walk up the middle through the starting gate or use the Ready button. When everyone is ready, the countdown starts early.

| Action | Gamepad | WASD | Arrows |
| --- | --- | --- | --- |
| Buy, swap or return gear | B | Space | Enter |
| Ready | Y | R | Right Shift |

Use the same weapon stand again to return it. The armor stand cycles through 50 points, 100 points and no armor. Each 50 costs $250. If the next upgrade would cost too much, you can return the vest. The timer locks in the last affordable order. Leaving before the grid locks costs nothing.

| Weapon or tool | Price | Range |
| --- | ---: | ---: |
| Taser | $200 | 19 m |
| [Golf club](#melee-weapons) | $250 | 6 m |
| [Hockey stick](#melee-weapons) | $300 | 7.4 m |
| Spike strip | $300 | 2 m |
| [Smoke grenade](#on-foot-gear-and-movement) | $300 | 24 m |
| [Spring pad](#on-foot-gear-and-movement) | $350 | 3 m |
| SMG | $350 | 160 m |
| [Barbed-wire bat](#melee-weapons) | $400 | 4.4 m |
| Hand cannon | $400 | 240 m |
| [Claymore](#on-foot-gear-and-movement) | $450 | 8 m |
| [Snaphook](#on-foot-gear-and-movement) | $450 | 24 m |
| Shotgun | $450 | 90 m |
| [Grapple hook](#on-foot-gear-and-movement) | $500 | 32 m |
| .30-06 lever-action rifle | $500 | 430 m |
| Assault rifle | $550 | 280 m |
| Burst carbine | $600 | 320 m |
| Sniper rifle | $650 | 550 m |
| Plasma gun | $700 | 165 m |
| Gatling gun | $800 | 210 m |
| Portal gun | $850 | 54 m |
| RPG | $950 | 180 m |

The hand cannon hits hard with a longer pause between shots. A tap on the burst carbine fires three rounds. The .30-06 lever action can hit two drivers in line, dealing less damage to the second. The plasma gun fires glowing orbs with a four-metre splash radius.

The portal gun and spike strips work **only on foot**, outside the safe zone. Tap **RT**, **F** or **Enter** while standing on the main road. Getting into a car stows your gear until you step out again.

* **Portal gun** — Aim along a clear straight. Drivers can run or drive through the linked gates in either direction for 12 seconds. A wall, corner, shortcut or start line can shorten or block the link.
* **Spike strip** — Lay a strip across part of the lane. It arms after 0.4 seconds and lasts up to 20 seconds. It damages and slows the first vulnerable rival car to cross it. You can drive over your own strip.

Each local seat starts with **$1,000**. Choose one weapon or tool, add a vest if you like, or skip either purchase to save cash. Armor absorbs damage before driver HP. Unspent cash and race winnings stay with that seat until you quit. The six finishing positions pay $1,000, $850, $700, $600, $500 and $400. A sixth-place finish pays cash and zero cup points. Purchases last one race.

Every track coin you collect in a race adds **$10** at the results screen. This includes magnet pickups and coins beyond the 20-coin speed cap. The green dollar counter shows this race’s coin earnings. Getting hit or looted can cost speed, but you keep the cash, even on a DNF. Coins taken from another driver and time trial pickups pay no cash.

On **GO**, move forward to sprint across the track to your car. You get in automatically when close or can press **E**, **Delete** or **R3**. The marked grid and pit area protects everyone from attacks and carjacking. On each lap, stop for **1.5 seconds** in the left lane immediately past the line to restore driver HP and kart durability. Armor is separate.

## On-foot gear and movement

Use **sprint, slide and dodge roll** to reach a spare kart or escape another driver. The lower right of your screen shows your bindings while you're on foot. A blue highlight means sprint is active. The slide and roll bars refill independently. See **F1 → On foot** and **F1 → Tools** for the controls.

| Move | Xbox | WASD | Arrows |
| --- | --- | --- | --- |
| Sprint | Click L3 while moving forward | Hold Left Shift + W | Hold End + Up |
| Slide | Move + X | Move + C | Move + Insert |
| Dodge roll | A | G | Comma |
| Jump | RB | Space | Right Shift |
| Zoom on foot | D-pad down | V | Period |
| Camera distance on foot | D-pad left | Z | Home |
| Switch shoulders while armed | Y | Q | Slash |

Tap **D-pad left** on foot to cycle **Standard → Far → Close → Standard** with or without a weapon. Each local player can pick a distance independently. The camera eases between views and moves in when a wall blocks the shot. Use the left stick to move or strafe.

Sprint ends when you stop pushing forward. Slide feet first to duck under high shots. Pick a direction before rolling. The first 0.15 seconds of a roll protect you from hits and a roll breaks a snaphook. A slide recharges in 1.2 seconds and a roll in 1.4 seconds.

Each course has **36 on-foot pickups**. Buy any of these six tools in the paddock or find them for free along the road. Step out of the car and leave the safe zone, then tap **RT**, **left click**, **F** or **Enter**.

| Gear | Price | How to use it |
| --- | ---: | --- |
| Snaphook | $450 | Reel in another runner up to 24 m away. They can roll to break the cable. |
| Grapple hook | $500 | Pull yourself up to 32 m toward the sight. Aim down for a shorter pull. |
| Smoke grenade | $300 | Lob a cloud up to 24 m away. It breaks aim locks through the smoke for five seconds. Bullets still pass through. |
| Spike strip | $300 | Set a strip on the main road to slow and damage the next vulnerable rival kart. |
| Claymore | $450 | Face the direction you want to guard. After 0.75 seconds, a runner entering the marked 8 m arc sets it off. It hits rival runners in the arc for 68 damage before armor. Cars pass safely. |
| Spring pad | $350 | Drop one in your path. The first runner or kart to cross it gets launched, including you. |

## Speed classes

Pick **Engine** in Race setup, click a class on the course screen, or cycle with **G** or Xbox **Y**. Your choice carries across sessions. The host sets the pace online. Joiners keep their own defaults for their next local race.

| Class | How it drives |
| --- | --- |
| **50cc · Cruise** | Gentler launches and 68% of stock top speed. Try this class with the optional racing line while learning the roads. |
| **100cc · Sport** | The default. Full stock acceleration and top speed. |
| **200cc · Expert** | 20% more top speed, harder launches, stronger brakes and more steering authority over jumps. Start your turn before landing. |

The classes are arcade pace settings for every vehicle, including the electric cars and rockets. The garage and gear chart show the selected class before coin bonuses.

## Cars and circuits

From the first kart, move left once for the Delta 88, twice for the Granada or three times for the Funk Wagon.

* The **Funk Wagon** is a 1972 Chevy G20 van with rainbow stripes, a quick launch and strong traction on dirt.
* The **1972 Ford Granada** takes the European Mk I shape, with purple clouds down both sides and quick turn-in.
* The **Oldsmobile Delta 88 Brougham** has strong brakes and a 62 cm chrome tow ball. The oversized hitch is cosmetic.

* Try the **Gymkhana Cossie**, **Audi Sport quattro S1** (Group B), **Subaru BRZ** or **1985 Nissan Fairlady Z 300ZX**. Use **T** at kart selection to tune tires, wing, suspension and gearing.
* The Fairlady wears the red, white and blue No. 23 livery of the [1985 All Japan Rally champion in Nissan’s Heritage Collection](https://www.nissan-global.com/EN/HERITAGE_COLLECTION/fairlady_z_300zx_100.html). Look for its raised headlights, twin rally lamps and mesh wheels.
* The **Corvette C8 Z06** and silver and blue **Skyline GT-R R34** now load correctly with either the Sport or High downforce rear wing.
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

Steering is manual in every class. The game never turns you into a corner or brakes for you. On contact with a wall, steer away while applying throttle or reversing. The racing line follows the player through a kart swap. Parts and damage follow the vehicle. Old Guided setups retain a visible racing line.

## Driving

The on-foot camera pulls back to show the approach to your car and more of the track around you. Cycle the camera with **V** or **Period**. On Xbox, use **D-pad down** on foot or **click the left stick** in the kart. With the sniper rifle equipped, the close view magnifies your aim.

Watch the rear tires as you turn. Smoke builds with tire slip during hard turns, braking, launches and turbo runs. During a drift the plume thickens and picks up the current spark color. Burnouts and donuts leave larger clouds above the skid marks. Loose surfaces throw up brown dust.

A connected controller and the keyboard both work for a single local driver. In split screen, a spare keyboard controls P1. A keyboard assigned to a specific player stays with that player. Hold brake at zero speed to reverse, including with auto acceleration enabled. Light steering inputs make small corrections at speed. Hold a direction for full lock, or release to settle the kart quickly.

The mouse belongs to the WASD player, then the arrows player, or P1 if the keyboard is free. In a kart, left-click to use an item, hold right-click to look back and middle-click to change camera. On foot with a pickup, move the mouse to aim and hold left-click to fire. A/D or Left/Right now strafe. Pausing or getting back in releases the pointer.

Carry **two items**. The large icon is active. The smaller **NEXT** icon shows the reserve. Using the last charge or dropping the active stack moves the reserve forward. Dropping discards the stack without firing it. Each question box disappears for everyone for three seconds after collection. The other boxes in its row stay available. Coins 1–10 add 0.36 percentage points of top speed each. Coins 11–20 add 0.18 each for a maximum of 5.4%. A hit costs two coins. Overlapping boosts each expire on their own timer. The strongest active boost sets your speed limit. To draft, follow a moving kart in the same direction.

| Action | Keyboard 1 | Keyboard 2 | Xbox default |
| --- | --- | --- | --- |
| Accelerate | W | Up | B or X |
| Brake | S | Down | A |
| Turn | A / D | Left / Right | Left stick or D-pad |
| Hop, drift, trick | Space | Right Shift | RB or RT |
| Use front item | F | Enter | LT (B with trigger throttle) |
| Drop front stack | G | Comma | LB / L1 |
| Look behind while driving | Q | Slash | Y or D-pad up |
| Change camera in kart | V | Period | Left stick click |
| Zoom on foot | V | Period | D-pad down |
| Get out / get in | E | Delete | Right stick click |
| Walk and turn | WASD | Arrow keys | Left stick |
| Loot or carjack on foot | Left Ctrl | Right Ctrl | B |
| Use equipment on foot | Hold F | Hold Enter | Hold RT or LB |
| Camera distance on foot | Z | Home | D-pad left |
| Switch shoulders while armed | Q | Slash | Y |
| Aim on foot | Turn with A/D | Turn with Left/Right | Right stick |
| Recover | R | Backspace | View |
| Pause | Esc or P | Esc or P | Menu |

## Gymkhana

Every kart can do these moves. Try them in **Time trial** to practice without traffic. The **Gymkhana** tab in the controls guide shows the buttons for your current controller layout.

* **Burnout** — Hold both pedals from a stop (W + S, Up + Down or Xbox B + A by default). Even with auto gas, press the throttle yourself. Release only the brake when the four segments fill, about 1.2 seconds in, to launch.
* **Donuts** — Steer left or right while holding both pedals. Ease the stick to open up the circle. The camera rises and the counter tracks each complete spin. Three arrows show the launch direction. Aim at your exit, keep the gas down and release the brake. The arrows show where you are pointing.
* **Reverse entry** — Above 60 mph, steer and hold brake plus drift (S + Space, Down + Right Shift or Xbox A + RB by default). The rear comes around while you keep moving forward. Watch the angle gauge. Release the brake or countersteer once it reaches 95° for a boost. Catch it before 1.15 seconds or before the car slows too much.

## Drifting and jumps

Hop and hold while steering to drift. A light turn at takeoff locks in your direction. If you jump straight, you can still pick a side in the air or just after landing. Steer into the bend to tighten your line and countersteer to open it up. Sparks build as the kart turns. Straightening out holds the charge. Release to boost. If a drift turbo is still active, reach orange or higher to chain another turbo. Try the rails and two shortcuts on each track.

**Charge jumps.** Hops and charged jumps give you airtime without a speed boost. Land a trick or release a charged drift to gain speed. Hold jump while driving straight. Release after 0.2, 0.4 or 0.6 seconds to launch on blue, pink or gold. At 0.75 seconds the kart takes off automatically. Steering before the first tier starts a side hop. After the first tier you can aim the jump. Launching from pavement can clear grass. Hopping across grass keeps the off-road speed limit until you reach pavement.

**Barrel roll.** Hold left or right when releasing a charged jump or jumping under boost. The kart rolls once in that direction. Keep holding hop during a turbo side hop to drift on landing.

**Tricks.** Tap jump again in the air for a 360 or a nose grab on a short hop. Add left or right for a kickflip or heelflip. Hold brake while tapping to backflip, or combine brake with left or right for a corkscrew or rodeo. Chain up to three moves. Repeating a command can add a big spin, a 720 or a hardflip. Varied, harder moves earn bigger landing boosts. For another boost from a hop or charged jump, take off moving forward at 16 mph or more, at least one second after the last rewarded landing from one of these jumps. You can still do tricks during that second. Ramps and rails keep their own rewards.

**Christ Air and 360 Flip.** While airborne in a kart, hold the matching Ctrl key or push the right stick up and tap jump. Stay straight to lift out of the seat for a Christ Air. Steer either way to spin and roll the kart in a 360 Flip.

**Grinds.** Ride onto the cyan ramp. Queue a trick on entry, jump off during the grind, or ride to the end for an automatic 360 Flip. Longer grinds build speed, points and airtime.

### Course challenges

* **Slalom** rewards three blue gates in sequence. The three segments show your progress. A miss or recovery breaks the chain.
* **Air rings** sit beyond orange ramps. Drive through the gold ring in the air for a boost. Add a trick for a longer burst.
* **Sprint lanes** have yellow arrows and award a boost once per lap. For repairs, use the pits on the start/finish straight.

### Melee weapons

Walk back along the left row of the [paddock](#paddock-and-le-mans-start) to buy one of these weapons. You can also pick up each one for free at a different roadside stop on every course. Step out of your car, leave the safe zone and face a rival. Hold **RT**, **F** or **Enter** to swing. The HUD shows **IN REACH** when a rival is in the swing arc and clear of cover.

| Weapon | Price | Reach | Driver damage before armor | Best use |
| --- | ---: | ---: | ---: | --- |
| Golf club | $250 | 6 m | 24 | Line up a narrow shot to drive a rival back. |
| Hockey stick | $300 | 7.4 m | 17 | Sweep several rivals in front of you at once. |
| Barbed-wire baseball bat | $400 | 4.4 m | 46 | Get close for a heavy hit. Allow time for the next swing. |

### Driver and kart damage

Every driver starts with **100 HP** and each kart has **220 durability**. If either reaches zero, you crawl for six seconds, then restart **on foot at the start of lap one** with full health and two seconds of protection. Your old car is gone. Follow the spare marker and use **R3**, **E** or **Delete** to take a replacement, or hijack a rival outside the safe zone.

You lose all lap, checkpoint and Tokyo drift progress. You keep coin earnings and any gear that wasn't looted. Stuns, ejections and leaving a car voluntarily preserve lap progress.

To loot, get out near a crawling rival and tap **Ctrl** or **B** within 4.5 metres. Each downed driver can be looted once per fall. You can take up to five coins, a held item or equipment if there’s space, or salvage for repairs.

Light taps are forgiving. Repeated hard impacts leave scrapes and smoke. A wreck blasts rivals within eight metres. **New Glenn** is a separate kart with a **34-metre** blast that can set off other damaged vehicles. Watch for the danger marker. A shield or solid cover can protect you.

Question boxes offer **18 items** including the limited Storm Chaser. The **Taser** works only on foot against one runner at a time. **Stun grenade** disables a group. **Boom barrel** explodes on contact or when its fuse runs out and pushes drivers away within 14 metres. **Land mine** drops behind you, arms in 0.6 seconds and blasts out to 16 metres. Mines can set off other armed mines. Keep clear of your own explosives. Use solid cover.

**Storm Chaser** follows the leader, even during a last-second pass. Jump at the strike, shield or use a cowbell. Only racers in fourth to sixth can draw it, starting 20 seconds into the race. The entire field shares a maximum of two charges per race, with at least 45 seconds between shots. Time trials skip combat and damage.

### On foot and off course

Click **R3**, press **E** or use **Delete** on the arrow layout to hop out. Walk back within 5.5 metres of your parked kart and use the same button to get in. Time trials, rocket failures and the Wichita thief have separate exit rules.

On foot, tap **B**, **Left Ctrl** or **Right Ctrl** on the arrow layout within nine metres of a rival. Catch the door, pull the driver out and swing into the seat while the kart brakes. An empty kart is ready to drive immediately. You keep your race progress and get the new kart's handling. A displaced racer must find a roadside car or take another ride.

On foot, follow the gold **PICKUP** gun icon and its distance to the nearest available pickup. The side arrow tells you which way to turn when it’s out of view. Your kart has a separate return arrow. On Sharon, look for the barn on the right 70 metres past the starting line.

The **Master Sword & Shield** briefly guards you during a swing. Aim a **Katana** straight at a rival to deal heavy damage. Use **Nunchucks** for quick attacks up close or sweep with the **Bo** to reach nearly seven metres. Press **F1** and open **Weapons** to check the moves.

Each course has **36 pickups**, including the [six field tools](#on-foot-gear-and-movement), sniper rifle, Gatling gun, Slugger, Fair mallet and Taser. Most are in open barns and service bays. The others are outdoors. Each spot restocks after 16 seconds. The infinity symbol means unlimited shots. Walk onto a different color to switch. Your driver keeps the equipment through kart changes and equips it again the next time you step out. Your kart item stays separate.

Move and strafe on the left stick and aim on the right. Aim near a visible driver to lock on. Hold the trigger and release the right stick to track their movement. Move the stick firmly to break lock. The mint brackets show the driver and range. The sight shows where to lead the shot. The mouse stays manual. Tap **Y** to swap shoulders while armed, including when zoomed. **D-pad left** sets camera distance on foot, steers in a kart and navigates menus. Use **D-pad up** to look back.

The shotgun reaches 90 metres, SMG 160, RPG 180, Gatling gun 210, assault rifle 280 and sniper rifle 550. Rounds travel over time with weapon-specific speed, spread and gravity. Cover can stop them. The shotgun fires three pellets, the sniper rifle has a narrow aim window and the Gatling gun sustains rapid fire. The [reticle](../docs/desktop-aim.jpg) turns mint when lined up, flashes gold on a hit, blue on an armor break or red on a knockout or ejection. It disappears when you get back in. Hold **RT** or **LB** for a continuous burst, and use **RB** to hop. Hold **F** or **Enter** on the keyboard to fire forward with assisted targeting. You can also fire into open space. The portrait shows who is selected. White pickups are a prank. The blue, orange and purple blasters add one, three and two marks respectively. A hit jolts a moving kart toward the shoulder. Six marks pop the driver out and leave the kart parked. Get back in after landing, or grab someone else's ride. A shield blocks marks. The green RPG immediately ejects vulnerable drivers within six metres of the impact. Solid scenery blocks the effect. You can reboard after landing.

A nearby shot sends people running for cover. The crowd regroups after about five quiet seconds. Startling a heckler interrupts their windup. Anything already in the air keeps moving. Pedestrians take no damage.

**Roadside hazards.** On the Kansas courses outside the plant, the red warning points to a crying heckler. Change lanes after the windup to dodge the can.

**Options → Audio out** cycles through playback devices with Left/Right. The choice is saved for this game. Select **System default** to follow your OS. If the chosen device is unavailable the game uses the default. Reopen Options to refresh the list after connecting a device. Linux uses the system OpenAL library (`libopenal.so.1`) for alternate outputs.

**Options** also changes music, effects, gamepad mapping and local auto acceleration. Use **M** to toggle music during a race. Each Air Capitol course alternates a new arrangement with the original race music. For music credits and third-party notices, see `credits.txt` and `ENCORES.txt`.

## Out on the course

* The main road is 18 metres wide, with room to race four abreast. Shortcuts are tighter. The speed penalty ramps up across the shoulder. With stock equipment in deep grass you retain 85% of top speed, or 93% in the combine. Items and boosts work off-road. Thrown kart items follow the direction of launch and rebound from walls and solid scenery. Drive or walk as far as you want on dry land. Water and the edge of the map trigger automatic recovery. Bridges and roads over water are safe. When you reach pavement, the kart picks up the road or shortcut under its wheels and resumes racing there, even after a long detour. Crossing the extended finish line forward from the final approach counts even beyond the shoulder. A cross-map jump can still leave a timing gate outstanding. Go back to that checkpoint or press **View / R** to recover there.
* Hit [striped barricades](../docs/breakaway.jpg), traffic cones, hay stacks, wooden fencing and removable bridge rails to knock them loose. Pieces tumble clear and leave a gap for the rest of that race. A high enough jump clears them. Ramps and structural supports stay in place.
* Solid walls, roofs, cliffs and [Kiowa’s freight cars](../docs/kiowa-train.jpg) stop karts and runners. Glancing hits slide along the wall. Ram a weak storefront, market stall or freight wagon, or break it with explosives. A breach stays open for the rest of the race. Large buildings, landmarks, locomotives and bridge supports stay solid. The Old Town freight crossing leaves room to drive underneath. Walls block shots and kart theft. Enter pickup bays through the open ends.
* In Sun City, watch for the sheriff outside the Velvet Rose brothel opposite Buster’s Saloon. Dodge the highlighted lane, jump or use a shield. Time trials keep the street clear.
* Kiowa’s rolling round bales are now six metres across. The rectangular Idiot Cubes from karts grew by about 14% from 0.8.1.
* The [Sharon marchers](../docs/sharon-march.jpg) carry double-sided signs opposing the data center, including one with explicit language. The four chants rotate between encounters. The new call-and-response clips were produced offline with Kokoro and [this generator](../tools/unity-rally.py). Spectators react to passing racers, the band performs at South by Sharon, and the Boeing picketers and New York marchers gather at the verge before crossing.
* The ground rises and falls gently in Barber County, with steeper grades in the cities. Watch your line when the surface changes beneath the tires. In Sharon, a crowd campaigning against the data center blocks most of the road. Follow the arrow to pass through the opening.
* In Wichita, change lanes when the thief calls out, hop over him or use a shield. A clean dodge earns a boost. If he takes your ride, keep accelerating and steering on foot. Look for a spare car by the road.
* At the **Boeing Plant**, yellow hard hats wave you on. Workers in red MAGA caps throw spinning wrenches. Watch the landing mark and change lanes. On one randomly chosen lap, seven picketers form a line, chant “Scab!” and leave one side open. Follow the yellow arrow, hop over the line or use a shield. Contact briefly slows you down.
* In New York, watch for protesters and SantaCon stragglers. Drive through the guitarist’s floating notes for an **Encore** boost.
* New Shepard can blow up on the last lap. Find another car to cross the line. Each eligible race has one 20% roll for the whole field, even if several players chose the rocket. After a failure is scheduled, the next four races with a human rocket choice are protected. Protection persists on the device and is shared in the room. Time trials and races without a human rocket choice do not spend protection.

## Open the project

The complete Unity source archive includes the generated art, roads and audio. The art exporter also generates the collision files. After changing the packed scenery, run `node tools/unity-solids.mjs` to regenerate just those files or use `--check` to verify them. For a Git checkout, run these commands at the repository root first with Node 22.12+ and Chrome or Chromium installed. The exporter uses Playwright's Chromium if it cannot find Chrome on Linux. Set `CHROME_PATH` to choose a different installation.

```sh
npm ci
npx playwright install chromium
npm run unity:prepare
```

Open this directory in Unity 6000.3.30f1 with desktop build support for your target. Open `Assets/Scenes/Sunday.unity` and press Play. Artwork is instantiated at runtime. The **Sunday Service Kart** editor menu validates all 20 routes and builds the active desktop target. From the repository root, a Linux example is

```sh
Unity -batchmode -nographics -quit -projectPath "$PWD/UnityClient" -buildTarget Linux64 -executeMethod SundayServiceKart.BuildClient.Build -logFile -
python3 tools/unity-package.py linux
```

### Test course loading

Run the focused desktop player with `--test-controls` to check all three layouts using a virtual gamepad. It tests camera distance, shoulder swaps, steering, strafing, zoom and movement. It also checks Z and Home on the keyboard. Look for `PASS desktop controls`.

With two displays attached, use **Options → Screen** to move the game both ways in windowed and fullscreen modes. Check the pause menu during a race and resume on the other screen. Relaunch to verify the selected screen, then disconnect it and check that the game opens on the remaining screen.

Run the built player with `--test-course-loads` on a graphical display. On Linux with Xvfb, run this from the repository root.

```sh
timeout 300s xvfb-run -a UnityClient/Builds/Linux/SundayServiceKart.x86_64 -force-glcore -screen-fullscreen 0 --graphics performance --test-course-loads -logFile -
```

Require exit code 0 and the final `PASS course loads` log line. The test walks both rows of paddock stands, starts a solo race in Old Town, starts Towne West Mall twice with upgraded rear wings on the Corvette and Skyline, runs the three new vehicles together at the Mall with upgrades, then loads every cup course with four local players. Look for `PASS Funk Wagon, Granada and Delta 88 with upgrades` and two `PASS on-foot views` lines covering solo and split-screen cameras. The Mall tests also equip the new weapons and tools. In Sharon it exercises all three sports weapons, knocks a driver out on lap three and checks the on-foot restart. Look for `PASS melee and on-foot restart`. In Shenzhen and Tokyo the test deploys all six tools and draws the slide, sprint and dodge roll in split-screen. Look for two `PASS field gear and movement` lines. The test uses in-memory setups and wallets.

Look for `PASS solo race and worker restoration` to confirm that the game handed the worker pool back after the solo race. Each course checks that music stayed queued in the paddock and started at the green light. The test also checks automatic graphics selection and verifies that the race music and encores are compressed in memory. This prevents a full song decode at the green light. Look for `PASS graphics presets`.

### Benchmark a race

Run the desktop player on the display and GPU you want to measure. This Linux example starts four views of Shenzhen and exits after the sample.

```sh
UnityClient/Builds/Linux/SundayServiceKart.x86_64 -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 \
  --graphics auto --benchmark-race 18 --benchmark-views 4 --benchmark-frames 900 --benchmark-uncapped -logFile -
```

Choose a course index from 0 through 19, one to four views and 60 to 6,000 measured frames. Try Sharon (0) solo, Towne West Mall (7) solo and Shenzhen (18) with four views. Each run uses six CPU drivers, stock local setups, 100 cc and seed 42. After 330 simulation steps and 120 warm-up frames, the player runs one physics tick per rendered frame with the race HUD and audio. This makes the racing sequence repeatable. Normal play advances the simulation at 60 ticks per second.

Read the `BENCH` line in the player log. The `load` value covers synchronous race setup and `green` covers the tick that starts the music. Both are separate from the measured frames. Compare p95 and p99 frame times and the number of frames over 33.33 ms alongside average FPS. A lower frame time is better. Render counters depend on platform support. Repeat runs at the same resolution, graphics API and view count. Omit `--benchmark-uncapped` to test normal display synchronization.

For a solo comparison on an Intel mini PC, run the same command with `--benchmark-views 1 --benchmark-frames 1500 --race-stats` and each of `--benchmark-race 0`, `--benchmark-race 7` and `--benchmark-race 18`. Test each build twice, reversing their order for the second pair. Keep the display, power mode and CPU affinity fixed. Compare `over16.67` against the same number of measured frames. The first green-light tick is measured separately from those frames.

### Simulation checks and packaging

For a driving comparison, run `npm run test:unity -- --handling` from the repository root. It runs one lap per course with two keyboard sampling intervals and an analog profile. It reports steering changes, lap time, off-road time, mean lateral offset and recoveries. Run `npm run test:unity -- --classes` to cover all 25 cars, 20 courses, three engine classes and three input profiles (4,500 laps). Run `npm run test:unity -- --rivals` to check 960 CPU finishes at 50cc and 200cc across four starting seeds. Run `npm run test:unity -- --balance-all` for 9,000 laps comparing all 150 stock pairings in each class. This uses the same scripted inputs and normalizes times by course average.

For Windows and macOS use `Win64` and `OSXUniversal` respectively. Package with `windows`, `mac` or `source`. The package script writes to `Builds/Release` by default. The simulation suite runs independently of the editor with .NET 8 using `dotnet run -c Release --project Tests/Simulation.csproj` from this directory.

For maintainers publishing an update, set the bundle version before rebuilding. After rebuilding all three platforms, run `python3 tools/prepare-desktop-release.py --notes-file <notes.md>` at the repository root on the signing machine. It packages the players, signs and verifies the Linux archive, writes initial checksums and prints a GitHub preview command. For a stable release, remove `--prerelease`. Follow the [installer guide](../tools/INSTALLERS.md) for Windows Setup and the macOS disk image. Include both launcher signatures and regenerate checksums for all final files. Review the commit and assets before publishing under `vX.Y.Z-desktop`. A push to main alone publishes Pages. Keep the private signing key outside the repository.
