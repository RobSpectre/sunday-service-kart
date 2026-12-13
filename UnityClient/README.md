# Sunday Service Kart for desktop

The desktop edition runs locally in Unity. No Unity account, web browser or internet connection is needed to play solo or on the couch. Extract the full player archive first. Keep the data folder beside the executable.

* On Linux, run `./SundayServiceKart.x86_64`.
* On Windows, open `SundayServiceKart.exe`.
* On macOS, open **Sunday Service Kart.app**. The preview builds have no publisher signature or Apple notarization. Your operating system may prevent them from opening.

## Get on the grid

1. Choose **Race** or **Online**. In race setup, use up and down to select a row and left and right to change the mode, local player count or assigned controls. Confirm the mode to continue. **Enter**, **Space** or Xbox **B** selects. **Esc** or Xbox **A** goes back.
2. Each player locks in a unique driver, then picks a kart. All 36 combinations work. Two drivers can take the same model. Speed, launch and handling follow the kart.
3. Confirm the kart to ready up. Once everyone is ready, choose a cup with left or right and a track with up or down. All twelve course portraits are in the gallery. Confirm again to race.

On a shared keyboard the WASD player chooses with **A/D**, confirms with **Space** and goes back with **Q**. The arrows player uses **Left/Right**, **Enter** and **Backspace**. Each gamepad uses its own stick or D-pad, **B** and **A**. Choose up to four local drivers with one input per player.

* **Single race** fills the six-driver grid with CPU rivals.
* **Grand Prix** runs four races in Barber County, Air Capitol or New York. Each round awards 10, 7, 5, 3, 2 and 1 points. The last race breaks a tie.
* **Time trial** saves your quickest run on each course as a local ghost. Race solo without items, street events or rocket failures. The new pace has its own records and ghosts. Older files stay intact.
* **Host online** opens a room. Press **C** to copy the six-character code. Friends choose **Join online**, set up their local group, then type, paste or enter the code with the D-pad. With two to six players ready, the host chooses the course and starts the race. Going back to change a kart reopens selection. Online races keep going while the pause menu is open. Leaving hands your seats to the CPU.

The desktop and browser versions use the same room service. They have separate rooms because the desktop simulation runs in C# and the browser runs in JavaScript. Use the same desktop release as your friends. The server orders inputs and assigns seats. It does not simulate physics or reconcile divergent clients.

## Driving

| Action | Keyboard 1 | Keyboard 2 | Xbox default |
| --- | --- | --- | --- |
| Accelerate | W | Up | B or X |
| Brake | S | Down | A |
| Turn | A / D | Left / Right | Left stick or D-pad |
| Hop, drift, trick | Space | Right Shift | RB or RT |
| Use item | F | Enter | LB or LT |
| Look behind | Q | Slash | Y or D-pad up |
| Change camera | V | Period | Right stick click |
| Recover | R | Backspace | View |
| Pause | Esc or P | Esc or P | Menu |

Turn while hopping and keep the button down to slide. Release to spend the sparks on a boost. Tap hop in the air for a trick. Try the rails, wall rides and two shortcuts on each track. The red warning points to a crying heckler on the eight Kansas courses. Change lanes after the windup to dodge the can.

**Options** changes music, effects, gamepad mapping and local auto acceleration. Use **M** to toggle music during a race. See `credits.txt` for songs and third-party notices.

## Out on the course

* The main road is 18 metres wide, with room to race four abreast. Shortcuts are tighter. Go over the edge and the motor sputters as you lose grip and speed. Steer back or use **Recover**. Stray far enough and the game brings you back automatically.
* In Wichita, change lanes when the thief calls out, hop over him or use a shield. A clean dodge earns a boost. If he takes your ride, keep accelerating and steering on foot. Your kart comes back after seven seconds.
* In New York, watch for protesters and SantaCon stragglers. Drive through the guitarist’s floating notes for an **Encore** boost.
* New Shepard can blow up on the last lap. Sprint to the flag with the same controls. Each eligible race has one 20% roll for the whole field, even if several players chose the rocket. After a failure is scheduled, the next four races with a human rocket choice are protected. Protection persists on the device and is shared in the room. Time trials and races without a human rocket choice do not spend protection.

## Open the project

The complete Unity source archive includes the generated art, roads and audio. For a Git checkout, run these commands at the repository root first with Node 22.12+ and Chrome or Chromium installed. The exporter uses Playwright's Chromium if it cannot find Chrome on Linux. Set `CHROME_PATH` to choose a different installation.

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

The Unity player defaults to the shared Render service. Override the endpoint with `--server ws://127.0.0.1:8080` or the `SSK_SERVER` environment variable. For local hosting see [HOSTING.md](https://github.com/RobSpectre/sunday-service-kart/blob/main/HOSTING.md).
