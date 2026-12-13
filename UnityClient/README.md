# Sunday Service Kart for desktop

The desktop edition runs locally in Unity. No Unity account, web browser or internet connection is needed to play solo or on the couch. Extract the full player archive first. Keep the data folder beside the executable.

* On Linux, run `./SundayServiceKart.x86_64`.
* On Windows, open `SundayServiceKart.exe`.
* On macOS, open **Sunday Service Kart.app**. The preview builds have no publisher signature or Apple notarization. Your operating system may prevent them from opening.

## Get on the grid

Press **Enter** at the title, then **Space** in the garage to start in Sharon. Use the up and down arrows to move through the garage and left and right to change a selection. **Enter** or **B** on an Xbox controller chooses the highlighted entry. **Esc** or **A** goes back. Select **Start engines** on a controller.

* **Single race** fills the six-driver grid with CPU rivals.
* **Grand Prix** runs four races in Barber County, Air Capitol or New York. Each round awards 10, 7, 5, 3, 2 and 1 points. The last race breaks a tie.
* **Time trial** saves your quickest run on each course as a local ghost. Race solo without items or traffic.
* **Players** sets the local group size. Two people can share one keyboard. For three or four, connect extra gamepads and choose one input per driver. Picking another player's driver or input swaps them.
* **Host online** opens a six-seat room. Send the six-character code to friends. They can choose **Join online**, configure their own local drivers, then type or paste the code or enter it with the D-pad. Press **Space** as host to launch with two or more racers. Online races keep going while the pause menu is open. Leaving hands your seats to the CPU.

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
