# Paintball Party 0.18.0 playtest

## A first family session

Start on Cloud Carnival with auto gas and steering assist. Let the driver discover the paw prints. After the flag, see whether they choose to repeat the lap, move to a new course or quit. Ask which corner felt tricky and what they want to try again. On the second lap, check whether they can read a time split while steering. Try the same turn with assist off.

For a shared game, try Take turns on Pumpkin Parade. See if each player can hand off a single controller, choose their own steering setting and start without help. Try a rematch before revealing the Clubhouse surprise in the [game guide](../README.md).

## What the automated drivers found

These checks measure control response, opportunities to race and reachable goals. How often the kids choose another lap still needs a family session.

| Check | Result |
| --- | --- |
| Browser drift exits across 12 courses | All 4,680 comparisons favored drifting. The average gain over steering alone was 0.476 seconds per tested segment. |
| Browser frame pacing | The same Cloud Carnival inputs at 15, 30, 60, 90, 120 and 144 Hz produced the same order, scores and times. Callan finished in 46.75 seconds with six stars and nine tags. |
| High fives with a delayed steering response | The simulated driver reached all 42 browser and 66 desktop targets on the default layout. |
| Desktop handling | No recoveries across 4,950 laps covering 22 courses, 25 karts, three engine classes and three input patterns. |
| Desktop balance | Across 16,500 laps the spread in normalized average pace was 2.96–3.03% by engine class. Individual tracks varied more. |

In one fixed starting grid per desktop track at 50cc, hands-off drivers won 3 of 22 races. Holding paint won 13 and earned a podium every time. With paint and the accelerator held together the driver won 21. This leaves a low barrier for a first win. For experienced players the bigger challenge is getting a crown or improving a time.

## Hardware coverage

Chrome completed the 14-course tour with 84 stars. Separate checks covered a narrow touch layout, blocked audio and gamepads, WebGL startup failure, context loss and restoration, controller replacement, four handoffs and a rematch. The Linux player loaded all 22 courses in four-player split screen and passed the controls, handoffs, resize and rematch checks. Windows and macOS builds passed archive checks. They still need a launch and controller test on their respective operating systems.

The graphics checks used Linux Vulkan and virtual X displays. Presentation overhead and other tasks on this machine affected the results. Full-size 4K was slow at 4.1 fps in a solo Cloud Carnival run. A 1280 × 720 window on a 4K display reached 46 fps. For a slow display, try **Options → Window** and **Graphics → Performance**. Intel integrated graphics selected Performance automatically, including when the driver reported a large shared memory budget.

The two packaged Linux players ran back to back on each adapter on Cloud Carnival with Auto graphics and four views. Each run measured 180 frames after warmup. The Intel runs used software presentation to the virtual display.

| Adapter and output | Build | Draws per frame | Triangles per frame | Mean fps | 99th percentile frame time |
| --- | --- | ---: | ---: | ---: | ---: |
| RTX 4090, 1080p | 0.17.0 | 3,384 | 15,071,583 | 20.2 | 97.77 ms |
| RTX 4090, 1080p | 0.18.0 | 952 | 1,150,902 | 18.3 | 89.56 ms |
| Intel RPL-S, 720p | 0.17.0 | 965 | 1,241,118 | 58.3 | 36.71 ms |
| Intel RPL-S, 720p | 0.18.0 | 951 | 1,202,020 | 46.7 | 67.92 ms |

The new player substantially reduces scene complexity on the dedicated GPU. Average frame rate was lower in both pairs of runs, and it varied with host load. Retest using a physical monitor before setting a frame-rate target.

Reproduce the checks with the [browser commands](../README.md#build-from-source) and the [desktop tests](../UnityClient/README.md). Use a separate save profile for automated player tests.
