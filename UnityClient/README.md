# Sunday Service Kart for desktop

The desktop edition runs locally in Unity. No Unity account, web browser or internet connection is needed to play solo or on the couch. The [release page](https://github.com/RobSpectre/sunday-service-kart/releases) includes installers and portable archives. For a portable copy, extract the full archive and keep the data folder beside the executable.

* On Linux, run **`./sunday-service-kart`** for automatic updates or `./SundayServiceKart.x86_64` to start the player directly.
* On Windows, run **Sunday-Service-Kart-Setup.exe** to install for your account. Launch from Start or the desktop shortcut for automatic updates. For a portable copy, run `SundayServiceKart.exe` inside the extracted Windows ZIP.
* On macOS, open **Sunday-Service-Kart-macOS.dmg**. Drag **Sunday Service Kart** onto the **Applications** shortcut, then eject the disk and open the game from Applications. The universal app supports Intel and Apple silicon.

The preview installers have no publisher certificate or Apple notarization. Your OS may warn or block them. The Windows portable ZIP and macOS app require manual updates.

## Windows startup updates

If you installed the original 0.8.0 or an older version, close the game and run the [0.8.4 installer](https://github.com/RobSpectre/sunday-service-kart/releases/download/v0.8.4-desktop/Sunday-Service-Kart-Setup.exe) once over your existing copy. Keep your saves and settings. Use the new Start menu or desktop shortcut. Old pins pointing to `SundayServiceKart.exe` bypass updates.

The shortcuts run `SundayServiceKartLauncher.exe`. It checks GitHub for newer desktop releases, including previews, and verifies the Ed25519 signature, download size and SHA-256 before running Setup. If the check fails or you're offline, it starts the installed game. See `%LOCALAPPDATA%\Sunday Service Kart\launcher.log` for the latest check. Use `--no-update` to skip one check, `--update-only` to update without playing, or set `SSK_AUTO_UPDATE=0` to disable automatic checks.

## Hardware

The Linux build targets x86-64. Allow 1 GB of free space for the player, an update and the previous version. Start with 8 GB of system memory for solo or 16 GB for four views. Those are estimates. A minimum GPU and guaranteed frame rate have yet to be established. See [Unity 6.3 desktop player requirements](https://docs.unity3d.com/6000.3/Documentation/Manual/system-requirements.html) for supported operating systems and graphics APIs.

## Linux startup updates

The title and pause screens show the running version. Quit all running copies before you relaunch to install an update. Keep the game in its own writable folder. The launcher checks this project's GitHub desktop releases on startup, including desktop previews. A newer Linux archive must have a valid Ed25519 signature over the version, filename, size and SHA-256 digest. The launcher verifies the download and its contents before swapping folders. The previous game stays beside the new one with its version number in the folder name. Preferences and ghosts live outside these folders.

If the check fails or the machine is offline, the installed game still starts. Use `./sunday-service-kart --no-update` to skip one check, `--version` to print the installed version, `--check-update` to check without installing or `--update-only` to install without starting the game. Set `SSK_AUTO_UPDATE=0` to disable startup checks. Updating uses Python 3.9+, OpenSSL 3 and a Linux filesystem supporting atomic directory exchange.

## Opening lap and controller guide

Follow Rob through Sharon as his friends catch up. The 17-second opening plays in the game engine. Skip controls activate after the fade-in so a launch click cannot dismiss the movie. Press **Esc**, **Space**, **Enter**, **A**, **B** or **Menu**, or click, to skip. On the title screen, press **R** or Xbox **X** to replay. Pass `--skip-intro` at launch to go straight to the title. The announcer and engine effects use the Effects slider.

Select **? Controls**, press **F1** or **?**, or use **View / Select** at the title, in setup, during selection, in Options or at a pit stop. The five pages cover racing, tricks, walking, menus and unused inputs. Move with the arrows, stick, D-pad or bumpers. Close with **Esc** or **A**. Your picks remain in place. Look under Racing for the Xbox layout selected in Options. Online races continue while you read the guide.

## Get on the grid

1. Choose **Race** or **Online**. In race setup, use up and down to select a row and left and right to change the mode, local player count or assigned controls. Confirm the mode to continue. **Enter**, **Space** or Xbox **B** selects. **Esc** or Xbox **A** goes back.
2. Each player locks in a unique driver, then picks a kart. All 36 combinations work. Two drivers can take the same model. Speed, launch and handling follow the kart.
3. Confirm the kart to ready up. Once everyone is ready, choose a cup with left or right and a track with up or down. All twelve course portraits are in the gallery. Confirm again to race.

On a shared keyboard the WASD player chooses with **W/A/S/D**, confirms with **Space** and goes back with **Q**. The arrows player uses **all four arrows**, **Enter** and **Backspace**. Each gamepad uses its own stick or D-pad, **B** and **A**. Choose up to four local drivers with one input per player.

* **Single race** fills the six-driver grid with CPU rivals.
* **Grand Prix** runs four races in Barber County, Air Capitol or New York. Each round awards 10, 7, 5, 3, 2 and 1 points. The last race breaks a tie.
* **Time trial** saves your quickest run on each course as a local ghost. Race solo without items, street events or rocket failures. The new jump physics use separate records and ghosts. Your 0.8.3 files stay intact.
* **Host online** opens a room. Press **C** to copy the four-character code. Friends choose **Join online**, set up their local group, then type, paste or enter the code with the D-pad. Once two to six players are ready, the host can click **Grand Prix** or move **Left** from the first course column and confirm with **Enter** or Xbox **B**. **Tab** or Xbox **X** also switches race type. Confirm again to start. Choose a course or a four-race cup. Online and offline cups use the same tracks, points and tiebreaker.

Online races continue during pause. The last lap shows live positions without changing the gaps. You must be driving a kart to finish. Once the first human finishes, the other human drivers have up to 90 seconds. Results appear as soon as no human drivers are still racing in karts. Anyone still on foot then gets a DNF and no points for that round. On results, confirm or go back to advance, or wait 15 seconds. Each device keeps its seats and controller assignments. The next round starts when all connected groups advance. Single races and completed cups return you to course selection with the same room code, drivers and karts. Back unlocks a kart. Click **Leave**, press **L** in selection, or choose **Leave room** during pause to disconnect. If the host leaves, the next connected computer takes over.

The desktop and browser versions use the same room service. They have separate rooms because the desktop simulation runs in C# and the browser runs in JavaScript. Use the same desktop release as your friends. The server orders inputs and assigns seats. It does not simulate physics or reconcile divergent clients.

## Driving

A connected controller and the keyboard both work for a single local driver. In split screen, a spare keyboard controls P1. A keyboard assigned to a specific player stays with that player. Hold brake at zero speed to reverse, including with auto acceleration enabled. Light steering inputs make small corrections at speed. Hold a direction for full lock, or release to settle the kart quickly.

The mouse belongs to the WASD player, then the arrows player, or P1 if the keyboard is free. In a kart, left-click to use an item, hold right-click to look back and middle-click to change camera. On foot with a pickup, move the mouse to aim and hold left-click to fire. A/D or Left/Right now strafe. Pausing or getting back in releases the pointer.

Each question box disappears for everyone for ten seconds after collection. The other boxes in its row stay available. Each coin adds one percentage point to top speed up to 20 coins (+20%). A hit costs two coins. Overlapping boosts each expire on their own timer. The strongest active boost sets your speed limit. To draft, follow a moving kart in the same direction.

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
| Carjack while on foot | Left Ctrl | Right Ctrl | B |
| Use an arcade gun on foot | Hold F | Hold Enter | Hold RT or LB |
| Aim on foot | Turn with A/D | Turn with Left/Right | Right stick |
| Recover | R | Backspace | View |
| Pause | Esc or P | Esc or P | Menu |

Hop and hold while steering to drift. A light turn at takeoff locks in your direction. If you jump straight, you can still pick a side in the air or just after landing. Steer into the bend to tighten your line and countersteer to open it up. Sparks build as the kart turns. Straightening out holds the charge. Release to boost. If a drift turbo is still active, reach orange or higher to chain another turbo. Try the rails, wall rides and two shortcuts on each track.

**Charge jumps.** Hops and charged jumps give you airtime without a speed boost. Land a trick, ride a wall or release a charged drift to gain speed. Hold jump while driving straight. Release after 0.2, 0.4 or 0.6 seconds to launch on blue, pink or gold. At 0.75 seconds the kart takes off automatically. Steering before the first tier starts a side hop. After the first tier you can aim the jump. Launching from pavement can clear grass. Hopping across grass keeps the off-road speed limit until you reach pavement.

**Tricks.** Tap jump again in the air for a 360 or a nose grab on a short hop. Add left or right for a kickflip or heelflip. Hold brake while tapping to backflip, or combine brake with left or right for a corkscrew or rodeo. Chain up to three moves. Repeating a command can add a big spin, a 720 or a hardflip. Varied, harder moves earn bigger landing boosts. For another boost from a hop or charged jump, take off moving forward at 16 mph or more, at least one second after the last rewarded landing from one of these jumps. You can still do tricks during that second. Ramps, rails and wall rides keep their own rewards.

**Christ Air and 360 Flip.** While airborne in a kart, hold the matching Ctrl key or push the right stick up and tap jump. Stay straight to lift out of the seat for a Christ Air. Steer either way to spin and roll the kart in a 360 Flip.

**Grinds.** Ride onto the cyan ramp. Queue a trick on entry, jump off during the grind, or ride to the end for an automatic 360 Flip. Longer grinds build speed, points and airtime.

### On foot and off course

Click **R3**, press **E** or use **Delete** on the arrow layout to hop out. Walk back within 5.5 metres of your parked kart and use the same button to get in. Time trials, rocket failures and the Wichita thief have separate exit rules.

On foot, tap **B**, **Left Ctrl** or **Right Ctrl** on the arrow layout within nine metres of a rival. Catch the door, pull the driver out and swing into the seat while the kart brakes. An empty kart is ready to drive immediately. You keep your race progress and get the new kart's handling. A displaced racer can grab another ride or wait five seconds for a replacement.

On foot, follow the gold **PICKUP** gun icon and its distance to the nearest available pickup. The side arrow tells you which way to turn when it’s out of view. Your kart has a separate return arrow. On Sharon, look for the barn on the right 70 metres past the starting line.

Each course has **24 pickups** with six each in blue, orange and purple, four white and two green. Most are in open barns and service bays. The others are outdoors. Each spot restocks after 16 seconds. The infinity symbol means unlimited shots. Walk onto a different color to switch. Your driver keeps the arcade gun through kart changes and equips it again the next time you step out. Your kart item stays separate.

With a blaster, move and strafe on the left stick and aim on the right. The [reticle](../docs/desktop-aim.jpg) turns mint when lined up, flashes gold on a hit and disappears when you get back in. Hold **RT** or **LB** for a continuous burst, and use **RB** to hop. Hold **F** or **Enter** on the keyboard to fire forward with assisted targeting. You can also fire into open space. The portrait shows who is selected. White pickups are a prank. The blue, orange and purple blasters add one, three and two marks respectively. A hit jolts a moving kart toward the shoulder. Six marks pop the driver out and leave the kart parked. Get back in after landing, or grab someone else's ride. A shield blocks marks. The green RPG immediately ejects vulnerable drivers within six metres of the impact. Solid scenery blocks the effect. You can reboard after landing.

A nearby shot sends people running for cover. The crowd regroups after about five quiet seconds. Startling a heckler interrupts their windup. Anything already in the air keeps moving. Pedestrians take no damage.

**Roadside hazards.** On the Kansas courses outside the plant, the red warning points to a crying heckler. Change lanes after the windup to dodge the can.

**Options → Audio out** cycles through playback devices with Left/Right. The choice is saved for this game. Select **System default** to follow your OS. If the chosen device is unavailable the game uses the default. Reopen Options to refresh the list after connecting a device. Linux uses the system OpenAL library (`libopenal.so.1`) for alternate outputs.

**Options** also changes music, effects, gamepad mapping and local auto acceleration. Use **M** to toggle music during a race. Each Air Capitol course alternates a new arrangement with the original race music. For music credits and third-party notices, see `credits.txt` and `ENCORES.txt`.

## Out on the course

* The main road is 18 metres wide, with room to race four abreast. Shortcuts are tighter. The speed penalty ramps up across the shoulder. In deep grass you retain 85% of top speed, or 93% in the combine. Items and boosts work off-road. Thrown kart items follow the direction of launch and rebound from walls and solid scenery. Drive or walk as far as you want on dry land. Water and the edge of the map trigger automatic recovery. Bridges and roads over water are safe. When you reach pavement, the kart picks up the road or shortcut under its wheels and resumes racing there, even after a long detour. Crossing the extended finish line forward from the final approach counts even beyond the shoulder. A cross-map jump can still leave a timing gate outstanding. Go back to that checkpoint or press **View / R** to recover there.
* Hit [striped barricades](../docs/breakaway.jpg), traffic cones, hay stacks, wooden fencing and removable bridge rails to knock them loose. Pieces tumble clear and leave a gap for the rest of that race. A high enough jump clears them. Ramps, wall rides, buildings and structural supports stay in place.
* Buildings and [Kiowa’s freight cars](../docs/kiowa-train.jpg) stop karts and runners. Glancing hits slide along the wall. If you end up inside a building or barn, drive or walk out through the wall. The Old Town freight crossing leaves space to drive underneath. Buildings block shots and grabbing a kart through a wall. Both ends of a pickup bay stay open.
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

Open this directory in Unity 6000.3.30f1 with desktop build support for your target. Open `Assets/Scenes/Sunday.unity` and press Play. Artwork is instantiated at runtime. The **Sunday Service Kart** editor menu validates all 12 routes and builds the active desktop target. From the repository root, a Linux example is

```sh
Unity -batchmode -nographics -quit -projectPath "$PWD/UnityClient" -buildTarget Linux64 -executeMethod SundayServiceKart.BuildClient.Build -logFile -
python3 tools/unity-package.py linux
```

For Windows and macOS use `Win64` and `OSXUniversal` respectively. Package with `windows`, `mac` or `source`. The package script writes to `Builds/Release`. The simulation suite runs independently of the editor with .NET 8 using `dotnet run -c Release --project Tests/Simulation.csproj` from this directory.

For maintainers publishing an update, set the bundle version before rebuilding. After rebuilding all three platforms, run `python3 tools/prepare-desktop-release.py --notes-file <notes.md>` at the repository root on the signing machine. It packages and signs the player, verifies the Linux installation against the launcher key, writes the checksums and prints the GitHub release command. Review the commit and run that command when ready. A push to main alone publishes Pages. Publish the Linux tarball and its matching `Linux.ed25519` signature together under `vX.Y.Z-desktop` on GitHub. Keep the private signing key outside the repository.

The Unity player defaults to the shared Render service. Override the endpoint with `--server ws://127.0.0.1:8080` or the `SSK_SERVER` environment variable. For local hosting see [HOSTING.md](https://github.com/RobSpectre/sunday-service-kart/blob/main/HOSTING.md).
