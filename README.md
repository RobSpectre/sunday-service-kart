# Sunday Service Kart · Paintball Party

![Callan, Gavin, Brian and Nolan in their Halloween costumes](docs/costume-drivers.png)

Pick a driver, choose a course and race one lap. Play solo or share a screen with up to three friends. Your kart accelerates automatically and helps you turn. Hold the paint button to splash a kart ahead and earn a quick boost. The other driver keeps racing at full speed.

Callan wears a blue pixel glider suit, Gavin wears wizard robes, Brian wears a green explorer outfit and Nolan wears a black flight suit with a red visor ring. Choose **More drivers** in the browser to find the original six racers.

## Try the new courses

| Cloud Carnival | Pumpkin Parade |
| --- | --- |
| ![Toy castle, rainbow blocks and balloons](UnityClient/Assets/Resources/UI/CloudCarnival.png) | ![The Pumpkin King in a festival of lights](UnityClient/Assets/Resources/UI/PumpkinParade.png) |
| Catch the star above the rainbow ramp. Look for the giant duck and the sky coaster. | Follow the lanterns past the candy floats. Try the Cider Press and Lantern Loft shortcuts. |

## Play together

Choose **Split screen** to race at the same time. Two players can share a keyboard. Add a controller for each extra player.

Choose **Take turns** to play a whole round with one keyboard or controller. Pick two to four drivers and a course. Pass the controls at each handoff and press **Race!** when the next driver is ready. Everyone gets a full-screen lap, with their own steering setting. The family results show trophies for the fastest lap, most paint tags and most stars. Ties share a prize.

## Make it your race

**Steering assist** starts on. Use the title screen in the browser or **Options** on desktop to switch it off. In split screen, each racer has a separate switch. You can also pause with Esc, change your setting and resume the same lap. Auto gas stays on either way. Your device remembers the setting for each seat.

Open the **Clubhouse** any time before a race. In the browser, press B on a keyboard or X on a controller.

- **Build a race** by choosing six blocks. Fly through the star on a Sky ramp, hold paint to pop balloons, or steer through either Turbo gate. Pick **Mix it up!** for a surprise, or turn blocks off for a classic lap.
- **Try a friend's build** by typing six numbers on the Build a race screen. Try `332211` for two gates, two balloon groups and two jumps. You can also tap each block to match the numbers.
- **Buddies** lets you pair any driver with Pip, Twinkle, Sprout or Zip. A buddy follows along and celebrates your stars. Choose **No buddy** to race solo.
- **Star book** keeps the best number of stars any family member earned in a single lap on each course. Pick a course here to try for all six. Your stars stay on this device.

### Family race tickets

Print the [four race tickets](docs/race-tickets.pdf) and give each racer a challenge. In **Clubhouse → Build a race**, type the code or match the six pictures. Choose any course, color in the stars you earn and trade tickets for the next lap.

| Driver and buddy | Code | Challenge |
| --- | --- | --- |
| Callan and Pip | `111111` | Fly through six star hoops. |
| Gavin and Twinkle | `222222` | Pop a balloon in each group. |
| Brian and Sprout | `333333` | Alternate between the left and right gates. |
| Nolan and Zip | `332211` | Try two gates, two balloon groups and two jumps. |

![Pip, Twinkle, Sprout and Zip](docs/flying-buddies.png)

## Play in a browser

Open **Sunday Service Kart.html** in a WebGL 2 browser. The standalone file works offline. Choose **Race!** for a solo game, or **Play together** for two to four racers. There are 14 courses, starting with Cloud Carnival and Pumpkin Parade.

| Action | First keyboard player | Second keyboard player |
| --- | --- | --- |
| Steer | A / D | Left / Right |
| Paint | F | Enter |
| Slow down | S | Down |
| Hop | Space | Right Shift |
| Pause | Esc | Esc |

Solo drivers can also steer with the arrows or the on-screen buttons. On a controller, steer with the left stick and use the left trigger for paint on the default layout. Drive through the question boxes for a boost. Everyone gets to finish the lap.

## Play on desktop

The [desktop guide](UnityClient/README.md) covers the Unity edition, with all ten drivers, 25 selectable karts and 22 courses. Both editions use local play. The desktop game has its own settings and build folder.

## Build from source

Use Node.js 22.12 or newer. From the repository root, run the following commands.

```sh
npm ci
npm run build
```

Open the resulting `Sunday Service Kart.html`. GitHub Actions also builds the offline game for pushes to `kid-friendly`. Download **Paintball-Party-Offline** from a successful **Build Paintball Party** run and extract the ZIP. For development, use `npm run dev`. For static hosting, see [Hosting](HOSTING.md).

Run `npm test` for the course, handling, input and race simulations. After building, run `npm run test:browser` with Chrome or Chromium installed. The longer `npm run test:turns` check drives all four players through complete laps. Run `npm run test:tour` for an extended playtest across every browser course. Set `CHROME_PATH` if the browser lives outside the standard Linux locations.

See [development notes](HANDOFF.md), [course sources](MAPS.md) and [third-party notices](public/credits.txt).
