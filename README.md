# Sunday Service Kart

[**Play Sunday Service Kart**](https://robspectre.github.io/sunday-service-kart/) · [**Create or join a room**](https://sunday-service-kart.onrender.com/?online) · [Music credits](#music-credits) · [Course maps](MAPS.md)

Six friends from a Sunday call race through Kansas and New York. Take the farm combine over a creek, drift a matte gray AMG through Old Town or barrel-roll a rocket over the Williamsburg waterfront. All twelve tracks use Three.js and work in a WebGL 2 browser.

[![Rob and Jess lead the field in Sharon](docs/grid.jpg)](https://robspectre.github.io/sunday-service-kart/)

## Desktop development build 0.10.0

The [Unity project](UnityClient/README.md) now has 16 karts, three speed classes and five races per cup. Try a [burnout or reverse entry](UnityClient/README.md#gymkhana) on the way to the Cosmosphere, race the Gyp Hills or make a round trip across the East River. Press **G** or Xbox **Y** on Courses to switch between 50cc, 100cc and 200cc.

The [optional racing setups](UnityClient/README.md#kart-setup), course challenges, driver HP, wrecks and loot carry over. Press **T** or Xbox **X** at kart selection. Use a local [v15 room server](HOSTING.md) for multiplayer. The published downloads below remain at 0.8.4.

## [Desktop preview 0.8.4](https://github.com/RobSpectre/sunday-service-kart/releases/tag/v0.8.4-desktop)

[Windows installer](https://github.com/RobSpectre/sunday-service-kart/releases/download/v0.8.4-desktop/Sunday-Service-Kart-Setup.exe) · [macOS disk image](https://github.com/RobSpectre/sunday-service-kart/releases/download/v0.8.4-desktop/Sunday-Service-Kart-macOS.dmg) · [Linux download](https://github.com/RobSpectre/sunday-service-kart/releases/download/v0.8.4-desktop/Sunday-Service-Kart-Linux.tar.gz)

If you’re using the original 0.8.0 or earlier on Windows, close the game and run Setup once. Use the new Start menu or desktop shortcut for [automatic updates](UnityClient/README.md#windows-startup-updates). The portable ZIP stays manual.

[Download the desktop preview](https://github.com/RobSpectre/sunday-service-kart/releases) or [build the Unity project](UnityClient/README.md). Pick a driver and a kart separately. Once everyone is ready, choose from all twelve illustrated tracks. The desktop game supports solo ghosts, up to four local racers and six-seat online rooms. Try the wider roads, dodge a Wichita kart thief or chase an Encore boost in New York. If New Shepard blows up, a replacement arrives after seven seconds.

[Opening lap](docs/desktop-opening.jpg) · [Controller guide](docs/desktop-controls.jpg) · [Rodeo](docs/desktop-rodeo.jpg) · [On foot](docs/desktop-on-foot.jpg) · [Kart swap](docs/kart-swap.jpg) · [Kiowa hideout](docs/kiowa-hideout.jpg)

Open **? Controls** from the desktop garage with View / Select, F1 or a click. [See the new opening and racing controls](UnityClient/README.md#opening-lap-and-controller-guide). Hold jump while driving straight to charge three levels, chain tricks, or click the right stick to get out and explore. On foot, B or Left Ctrl lets you grab another kart.

Find [24 pickups per course](UnityClient/README.md#on-foot-and-off-course). Follow the gold **PICKUP** icon to a barn, service bay or outdoor hiding spot. The arcade guns have unlimited shots and stay with the driver. On foot, use the [right stick and RT](docs/desktop-aim.jpg) or hold F or Enter. Nearby crowds scatter, and six marks eject a driver. Buildings and [freight cars](docs/kiowa-train.jpg) are solid. Hold the brake at a stop to reverse. If you get inside a building, you can drive out through the wall. Only water and the edge of the map send you back automatically.

In 0.8.4, hops give airtime without a speed bonus. Land a trick or hold a drift through a turn to earn a boost. Previous records and ghosts stay on disk, and the new physics use a fresh set.

In the desktop garage, use up and down as well as left and right. Try a small steering input as you hop, hold through the bend, then release for a turbo. Look for [Traffas’s backwards cap](docs/desktop-traffas.png) and the [Sharon protest](docs/sharon-march.jpg) and the [breakaway barriers](docs/breakaway.jpg).

At the Boeing Plant, watch the [wrench landing marks](docs/boeing-wrench.png) and find the gap in the [union picket line](docs/boeing-picket.png). On Linux, run `./sunday-service-kart` to check for signed updates at launch. [Linux launcher options](UnityClient/README.md#linux-startup-updates) include offline play.

Use the same desktop version as your friends. In 0.8.4, once everyone is ready, the host can click **Grand Prix** or move **Left** from the first course column and confirm with **Enter** or Xbox **B**. **Tab** or Xbox **X** also switches race type. All four races use the same tracks and scoring as the offline cup. Browser and desktop groups share the server and race in separate rooms.

[See all twelve course portraits in the desktop gallery](docs/desktop-courses.png)

![Traffas and Rob on the split-screen starting grid in Times Square](docs/desktop-split.png)

## Getting started

Play online at the link above or open the built **Sunday Service Kart.html** offline. To build it from source, install Node.js 22.12 or newer and run `npm ci` followed by `npm run build`. Run `npm run dev` for the live development server.

If your browser blocks audio autoplay, click **Start** or press Enter for the opening movie. Press Esc, A on Xbox or **Skip** to jump to the title screen. Use the replay arrow or R there to watch again. The game skips the movie for room invitations and when your device prefers reduced motion. At the title screen, choose **Solo play** or press Enter. In the garage, use Q and E to change mode and WASD or the arrows to pick a driver. Enter confirms and Esc goes back. On the course screen, left and right select a cup and up and down select a track. Touch and mouse controls are also available.

## Solo play

- **Single race** puts you on any of the 12 starting grids with five CPU rivals.
- **Grand Prix** runs the four courses of a cup in order. Select any thumbnail to preview it. Start Cup always begins at the first track. Opponents get faster with each round. Places earn 10, 7, 5, 3, 2 and 1 points. The better finish in the latest race wins a tie. Enter on the cooldown lap continues to the next race. Restarting from pause retries the current course. Exiting the race ends the cup.
- **Time trial** gives you the track to yourself for three laps. Use F for one of your three cider boosts. Beat your best time to save a new ghost. The split below the clock compares your pace with the ghost at the same point on the course.

Best finishes, times, ghosts and driving assists are saved in browser storage on the current device. The offline and hosted editions may use different storage. If storage is disabled, records last until you close the page.

| Cup | Round 1 | Round 2 | Round 3 | Round 4 |
| --- | --- | --- | --- | --- |
| Barber County | Sharon | Kiowa | Sun City | Medicine Lodge |
| Air Capitol | Old Town | Riverwalk | Towne West Mall | Boeing Plant |
| New York | East Village | Battery Park | Times Square | Williamsburg Waterfront |

See [Course geography](MAPS.md) for map sources and fictional sections. The selection screen uses illustrated previews. Three.js renders the courses in real time.

## Split screen

Choose **Split screen** on the title screen. Pick two, three or four drivers and give each one a controller or keyboard layout. Press a button on each connected controller to make it appear. Selecting another player's driver or controls swaps the assignments.

- **Race here** starts a three-lap race with CPU rivals in the spare seats. It works offline. Pause stops the race for everyone on that screen.
- **Host online** brings your lineup into a room. On GitHub Pages, confirm your lineup on the room server. Use **Copy invite link** to invite friends.
- **Join** takes your whole group into an existing room. Enter its code or open the invitation and choose **Split screen**. If someone has already taken your driver, check the P1–P4 labels in the lobby for your new assignment. Use **Change driver** to pick a free driver for a specific seat.

Each screen supports up to four controllers, or a mix of controllers and the two keyboard layouts below. Two players can share one keyboard. For three players add at least one controller, and for four add at least two. Some keyboards have limits on simultaneous key presses.

| Keyboard | Drive | Hop, drift, trick | Item | Look back | Camera | Reset |
| --- | --- | --- | --- | --- | --- | --- |
| WASD | W A S D | Space | F | Q | V | R |
| Arrows | ↑ ← ↓ → | Right Shift | Enter | / | . | Backspace |

With three players, the fourth panel shows the map and standings. With four, each player has a quarter of the screen. Split races leave solo records, ghosts and driving assists unchanged.

## Online multiplayer

Choose **Multiplayer** on the [title screen](https://robspectre.github.io/sunday-service-kart/) or [open the lobby directly](https://sunday-service-kart.onrender.com/?online). The first visit after a quiet stretch can take a minute while the server wakes up. A room holds six drivers total. For example, four on one screen can race two on another, or two friends on separate computers. No account or installation is needed.

1. Choose **Create room** and **Copy invite link**. Send the link to your friends. They can open it and select **Join**, or enter your four-character code in the lobby.
2. Each player picks a unique driver. The host chooses a single race from any of the 12 courses and starts with 2–6 people. CPUs fill unused seats.
3. Everyone uses the usual controls. Opening the menu leaves the race running. A CPU takes over a disconnected kart. Rejoining is available between races.
4. The first human finish starts a 30-second countdown. Finished drivers automatically cruise. Remaining drivers are ranked by progress at the cutoff. Choose **Return to room** for another round. The lobby reopens once all players return or leave.

### Run your own server

[Server setup and checks](HOSTING.md) · [Deploy another instance on Render](https://render.com/deploy?repo=https://github.com/RobSpectre/sunday-service-kart)

For a LAN or private room server, run `npm ci`, `npm run build` and `npm start` in order. The game and room server share port 8080. Use [localhost](http://localhost:8080/) for two browsers on one computer. For a LAN race, open the host’s network address before copying an invite. Room codes work only on the server that issued them.

The server sends browser inputs at 30 Hz. Desktop 0.8.1, 0.8.3 and 0.8.4 rooms use separate 120 Hz input streams and a 60 Hz simulation. Desktop 0.8.0 keeps its separate 60 Hz stream. Each browser runs two fixed physics steps per packet with the same starting grid and random seed. This is designed for friendly play. The server does not independently adjudicate race physics. Try `npm run test:rooms` for a six-connection check or `npm run test:browser` with the server running locally and Chrome installed.

## Racing

Single races and Grand Prix rounds last three laps against five computer drivers. The standings lock when you finish. All six drivers take a cooldown lap. Press Enter to race again or Esc to change setup. Hold W or ↑ for gas, S or ↓ for brakes and A/D or ←/→ to steer. On touchscreens, hold Gas and steer with the arrows. P or Esc pauses. V cycles three camera views. Hold Q or D-pad ↑ to look back. R resets your kart on the road.

- Look for your gold-ringed portrait and direction arrow on the upper-right map. When the pack bunches up, lines connect nearby portraits to their actual positions. Teal arrows mark shortcuts, pink arrows indicate wall rides and orange arrows warn of tight bends.
- Start holding gas when the countdown shows **1**. Hold it through GO for a rocket start. Follow closely behind another kart for about a second to earn a slipstream boost. Gold coins give a small kick and improve acceleration by 0.5% each, up to ten. You lose two on a hit.
- **G** toggles automatic acceleration. **H** toggles steering assist in solo play. Solo players can also change these settings from the pause menu.
- Brake before turning in. Steering changes your heading and the tyres take time to grip. Start unwinding before the exit and try a tighter line to shorten the distance around each bend. Aim for about 40–45 mph on the tightest corners.
- Watch the turquoise countdown and steer into the indicated outside lane before the fork. Enter at least 2.5 m from the centerline. The narrower alternate route rejoins automatically. Follow the center of the main track to keep collecting crates and riding rails. Rivals can take either path.
- Collect a floating crate to spin the reel. After it stops, press F, LB or LT on the default Xbox layout, or tap the item. Each racer draws from a shuffled set of 13 items before any repeat. Time trials keep their three ready-to-use ciders.
- Tap **Space**, **RB** or **RT** on the default Xbox layout or the on-screen **Hop** button to jump. Steer as you jump for a side hop. A plain hop gives no speed boost. Hopping in grass keeps the grass speed limit. Hop toward a pink wall at speed to ride it. Jump again to launch a trick. Longer rides earn more landing boost.
- Gravity pulls you down faster on a hop than on a ramp or rail jump. On level ground a hop lasts about 0.28 seconds and a full jump lasts about 0.84 seconds. A rising road can cut that time short. Start your tricks as soon as you leave the ground.
- To **drift**, hold jump and steer through landing at 16 mph or faster. If you prefer, Shift, C or the trigger layout’s RB can take over the hold during the jump. A fresh jump is required for each drift. Once sliding, ease off steering to hold the line or countersteer to widen it. Each spark tier adds speed while you hold the slide. On a straight, holding countersteer stops the meter from filling. Reach orange or better to chain a turbo while the previous one is still active. Turning into a bend charges faster. Listen for a rising note each time the meter fills another segment. Release for a turbo. Blue, orange, pink and gold sparks give 0.72, 1.08, 1.54 and 2.12 seconds respectively.
- For **tricks**, tap jump again early in a hop for a kick. For another kick boost, start the next hop at 16 mph or faster at least one second after the last rewarded kick landed. Orange ramps launch you automatically. Jump on a cyan rail to launch early or wait until the end. In the air, tap jump for a 360°, brake and jump for a backflip, or steer and jump for a barrel roll. Start early and leave at least 0.11 seconds between taps to chain up to three. A kick, single, double or triple landing gives 0.21, 0.39, 0.65 or 0.96 seconds of boost.
- On Sharon, the route passes from tractor-marked farm dirt onto gravel, town asphalt, concrete around the elevator and asphalt by St. Boniface. Both shortcuts have timber planks. Surface textures leave the existing handling and lap distances intact.
- The Massey Ferguson retains speed off-road, the Subaru Outback balances steering and traction, the matte gray Mercedes E63 AMG reaches 186 mph before boosts, the Prius has the sharpest steering and brakes, Brock’s winged Blue Origin New Shepard rocket kart has the quickest launch, and the Chrysler Pacifica combines steady steering with strong brakes. These are arcade settings. Driver likenesses and vehicle bodies are stylized. No source photos are included.

| Driver | Top speed before boosts | Launch acceleration |
| --- | ---: | ---: |
| Traffas | 168 mph | 18 m/s² |
| Keegan | 176 mph | 21 m/s² |
| Rob | 186 mph | 15 m/s² |
| Jess | 172 mph | 23 m/s² |
| Brock | 180 mph | 26 m/s² |
| Curly | 174 mph | 20 m/s² |

## Xbox controllers

Connect by USB or pair via Bluetooth. Focus the game and press a controller button. The controller icon lights up green once the browser detects a compatible pad. One controller navigates the menus at a time. Split screen reads each assigned controller independently during the race. If your browser blocks [gamepad access](https://developer.mozilla.org/en-US/docs/Web/API/Navigator/getGamepads), open the game directly on localhost or HTTPS.

Use the left stick or D-pad to steer. Push the stick partway for a gentler turn. Hold jump and steer through landing to drift, release for a boost, or tap jump again in the air to trick. Menu pauses or resumes, View resets the kart and clicking the right stick cycles cameras.

| Layout | Gas | Brake | Hop, drift, trick | Use item | Hold to look back |
| --- | --- | --- | --- | --- | --- |
| Kart positions (default) | B or X | A | RB or RT | LB or LT | Y or D-pad ↑ |
| Match letters | A or Y | B | RB or RT | LB or LT | X or D-pad ↑ |
| Trigger throttle | RT | LT | A | LB or B | X or D-pad ↑ |

In menus, move the left stick or D-pad to highlight a choice. Nudge once for a single step or hold to scroll. **B selects** and **A goes back** in every layout. LB and RB change mode. Press Y or select the controller icon to open the guide. Use left and right to change the layout. The pause menu also has a layout selector. Your choice is saved on this device.

## Items

When you touch a crate, the reel spins for just over a second. A chime and flash tell you when the item is ready. Nearby rivals show what they are holding. Watch for red and orange chevrons behind your kart if a projectile is closing in. A shrinking ring indicates how long Lucky Shoe or Farm Magnet will last when the slot is otherwise empty.

**▼ means the item fires backward.** Hold Q or D-pad ↑ to check who’s drafting you. Press the usual item button to launch. You can also fire while facing forward.

| Pickup | Effect |
| --- | --- |
| Corn Volley | Sends three bouncing cobs across adjacent lanes. |
| Prickly Pear ▼ | Homes in on the nearest unprotected kart behind you on your route. |
| Pumpkin Bounce ▼ | Rolls backward, bouncing from one side of the track to the other. |
| Twister | Sweeps from side to side and can catch several rivals once each. |
| Fire Peppers | Grants three separate dashes. Press once per dash. |
| Farm Magnet | Pulls in coins across your route for seven seconds. Each coin gives a quick boost. |
| Hay Bale | Rolls straight ahead. |
| Mud Pail | Drops a slowing puddle behind you. |
| Tumbleweed | Tracks a rival ahead. |
| Rooster | Chases a rival with faster steering. |
| Cowbell | Clears nearby projectiles and stuns nearby rivals. |
| Hot Cider | Gives 2.45 seconds of boost. |
| Lucky Shoe | Boosts and protects you for five seconds. Watch for gold and white sparks. |

## Roadside events

All 12 circuits have moving hazards that slow any racer who fails to dodge. Watch for warnings above the kart. Steer around people or jump clear of spills. The events and characters are fictional.

In Sharon, look right around the 2.16 km mark for the band and pulsing stage lights at **South by Sharon**. About 300 m later, a crane towers over the fictional Google data center construction site on your left. Zelda, a chocolate Labrador, runs alongside the course. Chickens and spotted guinea fowl sometimes cross the road. The animals keep clear of racers and appear even in time trials.

On all eight Air Capitol and New York tracks, watch for drivers who change lanes and brake suddenly. Flashing amber chevrons show the direction of a lane change. Bright brake lights mean a driver is slowing down. On Towne West Mall, watch for cleaning carts and three ghost crossings per lap. Hot Topic and Spencer’s Gifts are imagined storefronts along the indoor route. Traffic and roadside hazards stay out of time trials.

![Traffas and Zelda race past the farm](docs/farm.jpg)

<details>
<summary>Browser soundtrack and music credits (spoilers)</summary>

| Course | Hazard | Chiptune |
|---|---|---|
| Sharon | Anti-data-center protesters with picket signs | Real Small Town |
| Medicine Lodge | A fictional temperance heckler shouts and tosses a spinning hatchet token | Red Dirt Farm |
| Old Town | A drive-by car and a fictional clinic blast with a smoke cloud | What’s Wrong with Me |
| East Village | SantaCon revelers crossing the road and leaving green puddles | I’m Not Sick |
| Kiowa | Runaway bale | What’s Wrong with Me |
| Sun City | Bison crossing | Lonely Misses Me |
| Riverwalk | Geese | Real Small Town |
| Towne West Mall | Mall ghosts | Lonely Misses Me |
| Boeing Plant | Airport tug | Red Dirt Farm |
| Battery Park | Pigeon flock | Heartbleed |
| Times Square | Yellow cab | No Spoilers Allowed |
| Williamsburg Waterfront | Freight cart | WFH |

## Music credits

The opening follows Zelda, Traffas and the pack to Brock’s barrel roll. The synthetic Kokoro announcer calls “Sunday Service Kart!” as the title appears. Adjust the voice with **Effects**.

**Honk If You’re Early** is the menu theme. The first [Suno take](https://suno.com/song/cd3b33a2-f3cf-4646-b094-c604d4a4ef8f) was edited into a 32-bar loop, embedded in the game as `intro.mp3`. Some browsers wait for a click, tap or key press before playing audio. The theme continues through the garage and course picker, pauses for track previews and stops at race loading. Playing the game does not require Suno or a network connection.

Use the speaker on the title or setup screen to open **Sound check**. Slide Music and Effects independently, preview the current track or mute everything. The same sliders are in the pause and online race menus. The mix is saved on this browser. M or the music note toggles music during a race and restores your previous level.

**Kansas** features eight arrangements of [Aaron Traffas Band songs](https://aarontraffas.band/songs/). MIDI transcriptions of the vocal melodies guided Suno v6-wild’s chiptune arrangements. Each cooldown lap switches to a synthesized victory arrangement of another song.

We edited the selected take for each Kansas course into a 32-bar loop. The links open the original Suno recordings.

| Course | Aaron Traffas Band song | Selected take | Alternate take |
| --- | --- | --- | --- |
| Sharon | Real Small Town | [Kansas Hoedown · 1](https://suno.com/song/031b6c8b-adb6-47e7-8a4b-c00b909ba56d) | [Turbo Banjo Dash · 2](https://suno.com/song/64d0d086-ff19-4279-80dc-497f2427162d) |
| Kiowa | What’s Wrong with Me | [Turbo Kart Dash · 1](https://suno.com/song/943d8323-908e-4363-aa37-ab1b694dea9a) | [Turbo Kart Dash · 2](https://suno.com/song/34370327-86f2-450a-8de5-75ea1e213e8f) |
| Sun City | Lonely Misses Me | [Dust and Waves · 1](https://suno.com/song/1236d78c-3acd-4f6f-bc68-e8bcb5c1cd67) | [Red Hills at Sunset · 2](https://suno.com/song/1f7704cf-9bec-46bb-b0ea-d7b4b9454a33) |
| Medicine Lodge | Red Dirt Farm | [Outlaw Prairie Chase · 1](https://suno.com/song/9c3cafb9-1275-44ed-bdc2-901f812d0951) | [Dusty Trail Dash · 2](https://suno.com/song/83da05ae-797d-4d43-871d-3422d14e777b) |
| Old Town | What’s Wrong with Me | [Kart-Racing Friday · 2](https://suno.com/song/72b32493-4242-4176-8587-39cda5ecb63c) | [Downtown Friday Night · 1](https://suno.com/song/058c2910-e879-4b0f-88c6-8e8d11f8f189) |
| Riverwalk | Real Small Town | [Waterfront Lap · 1](https://suno.com/song/31abf6b4-a145-4749-82c1-6fce6ce6cd58) | [Waterfront Dash · 2](https://suno.com/song/03f004ed-7340-40ea-b74a-45dbf6358ff5) |
| Towne West Mall | Lonely Misses Me | [Phantom Lap · 1](https://suno.com/song/0520c22b-bfde-4daa-9c63-0be095893351) | [Midnight Mall Madness · 2](https://suno.com/song/23da48c2-2b3f-46b8-a577-463373846aed) |
| Boeing Plant | Red Dirt Farm | [Turbo Arcade Run · 1](https://suno.com/song/90650262-e32b-4a69-b9f9-f868df4c9323) | [Arcade Overdrive · 2](https://suno.com/song/ef51a9c8-6390-4073-a7b2-02414271e1d6) |

**New York** features five songs from [*MVP* by Adventure Capitalists](https://adcap.biz/free-music/), created by James Dennis and Rob Spectre and released under [Creative Commons Attribution 3.0 United States](https://creativecommons.org/licenses/by/3.0/us/). The four race songs listed above and the victory theme “Someone on the Internet (Is Wrong)” were rearranged as instrumental chiptune loops for the game. The score in [tools/adcap.py](tools/adcap.py) transcribes the hooks, changes the tempos and adds new variations. Running it with NumPy, SciPy and FFmpeg renders all five tracks entirely from oscillators and synthesized percussion. It needs no band recordings or samples.

The GitHub Pages build fetches tracks as needed. The standalone game embeds each course song as `soundtrack/{course ID}.mp3` and the New York victory theme as `soundtrack/ny-finish.mp3`. Web Audio decodes the selected song on demand for both previews and races. If a file is missing or decoding fails, the game plays its built-in synthesized score.

On Medicine Lodge, the trackside heckler rotates through nine original jokes voiced with a synthetic Kokoro voice. She speaks at most once per lap with at least 30 seconds between lines. The clips play offline and follow the Effects slider. The dialogue is fictional. [Kansas Historical Society](https://www.kansashistory.gov/p/carry-a-nation-part-4/10592) places Carry Nation's move to Medicine Lodge in 1890. The [City of Leavenworth](https://www.leavenworthks.gov/visitors/page/wayside-tour-3-cyclone-carry) documents the nickname “Cyclone Carry” and counts 30 arrests.

For music attribution and license notices for bundled libraries and typefaces, see [credits.txt](public/credits.txt).

</details>

## Maps

Courses use [US Census Bureau 2024 TIGER/Line](https://www.census.gov/cgi-bin/geo/shapefiles/index.php?layergroup=Roads&year=2024) junctions and hand-shaped spline controls. The farm loop, landmarks (especially the former school), shortcuts, jumps and scenery are approximate or fictional. These courses are for racing only.

| Circuit | Main lap | Shortcut distances saved | Scenery |
|---|---:|---|---|
| Sharon | 4.73 km | Hayloft 55 m, Creek bed 39 m | Traffas Farm, grain elevator, Sharon High, St. Boniface, South Barn and back to Traffas |
| Medicine Lodge | 3.16 km | Mill run 73 m, Stockade pass 70 m | Red brick, [stockade](https://www.medicinelodgestockade.org/visit-us) and Carry Nation Home |
| Old Town, Wichita | 2.49 km | Freight yard 59 m, Viaduct 40 m | Farm & Art Market stalls, Museum of World Treasures, [Union Station](https://ictunionstation.com/) and brick warehouses |
| East Village | 2.40 km | Park path 29 m, Back alley 70 m | [Tompkins Square Park](https://nycgovparks.org/parks/tompkins-square-park), storefronts, fire escapes and rooftop water tanks |

The extracted roads.json is included. To regenerate it, install pyshp 3 and shapely 2, then run from the project directory:

```sh
mkdir -p mapdata
for county in 20007 20173 36061; do
  curl -fSL "https://www2.census.gov/geo/tiger/TIGER2024/ROADS/tl_2024_${county}_roads.zip" -o "mapdata/$county.zip"
done
python3 tools/extract.py
```

## Development

Use Node.js 22.12 or newer. Run `npm ci` then `npm run dev`. Run `npm test` for geometry, terrain, controls, mechanics, particles, item, audio and deterministic multiplayer checks. Run `npm run test:drift` to compare steering, a tap-hop and a held drift over the same 218 m sectors on all 12 courses. The comparison excludes traffic, shortcuts, items and jumps from track features. Use `npm run test:xbox` to drive a time trial with simulated Xbox input in Chrome. Run `npm run test:inputs` for the input, reel and saved volume checks or `npm run test:audio` for the Web Audio mix in Chrome. Use `npm run test:cups` to drive all three cups and replay a ghost, or `npm run test:solo` to exercise the menus, standings and ghost storage in an accelerated headless Chrome session. Run `npm run build` to regenerate the standalone file and the server build in dist. Run `npm run test:intro` after building to check the announcer, replay, skip, menu playback and the race handoff. Use `npm run test:album` to check all thirteen course and victory files in Chrome. For a browser smoke test on Linux with Chrome installed, run `node check.mjs` after building. Use `node check.mjs --stunts` to replay a triple trick on the first Sharon rail, or `node check.mjs --drift` to test a gold turbo.

Driver data and geometry live in models.js, with facial textures in faces.js. Racing lines live in routes.js and cup-routes.js. See track-worlds.js, courses.js and scenery.js for the environments, race.js for physics and AI, championship.js for scoring, trial.js for ghosts and catalog.js for the course order. The original title and course selection artwork appears in sunset.webp and circuit-art.webp. See motion.js for the driver and kart animation, driving.js for handling and tricks, roadside.js for events, music.js for the tracker scores and detail.js for textures and shadow setup.
