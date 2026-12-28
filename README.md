# Sunday Service Kart · Paintball Party

> **0.29.0 playtest.** Install 0.29.0 or refresh the [online player](https://robspectre.github.io/sunday-service-kart/paintball/) to join the same rooms. Players on 0.28.0 can still play together in separate rooms. The lightweight HTML game has its own rooms. Choose **Join desktop** to open the full online player.

<!-- paintball-downloads -->
## [Download Paintball Party 0.29.0](https://github.com/RobSpectre/sunday-service-kart/releases/tag/paintball-v0.29.0)

[Play online](https://robspectre.github.io/sunday-service-kart/paintball/) · [Windows setup (.exe)](https://github.com/RobSpectre/sunday-service-kart/releases/download/paintball-v0.29.0/Sunday-Service-Kart-Paintball-Setup.exe) · [macOS (.dmg)](https://github.com/RobSpectre/sunday-service-kart/releases/download/paintball-v0.29.0/Sunday-Service-Kart-Paintball-macOS.dmg) · [Linux (.deb)](https://github.com/RobSpectre/sunday-service-kart/releases/download/paintball-v0.29.0/Sunday-Service-Kart-Paintball-Linux.deb) · [Offline HTML](https://github.com/RobSpectre/sunday-service-kart/releases/download/paintball-v0.29.0/Sunday-Service-Kart-Paintball-Crossplay.html) · [Race tickets](https://github.com/RobSpectre/sunday-service-kart/releases/download/paintball-v0.29.0/race-tickets.pdf) · [Checksums](https://github.com/RobSpectre/sunday-service-kart/releases/download/paintball-v0.29.0/SHA256SUMS.txt)
<!-- /paintball-downloads -->

Close the game before installing. Run Setup on Windows. On macOS, open the DMG and drag the app to Applications. On Debian or Ubuntu x86-64, run `sudo apt install ./Sunday-Service-Kart-Paintball-Linux.deb` in your download folder. The installers are unsigned and updates are manual. See the [installation guide](tools/INSTALLERS.md) for older installs.

![Callan, Gavin, Brian and Nolan in their Halloween costumes](docs/costume-drivers.png)

Watch the opening ride or press a key to skip. Pick a driver, choose your engine and race three laps on a course. Play solo, share a screen with up to three friends or race online. Steering corrections are 70% lighter than in 0.18.1. You can turn them off per player.

Callan wears a blue pixel glider suit, Gavin wears wizard robes, Brian wears a green explorer outfit and Nolan wears a black flight suit with a red visor ring. Ada and Zelda, the family dogs, race too. Ada flies a pink rocket and Zelda drives a teal combine. Choose **More drivers** in the browser to find the original six racers. Twelve karts line up for a standard race.

## Games in the playtest

Choose **Play solo**, **Play together → Split screen** or **Online → Create room**. Pick **Race** for the usual three laps, or choose a new game.

- **Team race** puts two players on each kart. The driver races and uses items. The rear gunner can turn all the way around and fire paint. Each pair shares a place.
- **Crown chase** gives you two seconds of protection when you collect the crown. Keep moving to score. A paint hit or two seconds parked will knock it loose. Hold it for 30 seconds in total to win.
- **Paint battle** starts on foot. Explore the arena for nine blaster upgrades and eight parked vehicles. **E** boards a ride. **X** swaps to your previous blaster. First to 10 knockouts wins.
- **Team battle** pairs a driver with a rear gunner. Aim independently of the driver. **E** cycles vehicles at spawn. First crew to 10 knockouts wins. All three arena games are players only.

Ground drivers and runners can press **R**, **Backspace** or **View** to deploy a SAM or ack-ack gun against enemy choppers. All three arena games have four maps and a three-minute limit.

Hold Look back as you use a throwable item to send it behind you. On foot, a moving kart can send you flying. Jump or dodge to avoid the hit.

See the [game guide](UnityClient/README.md) for controls and the [item guide](ITEMS.md) for prizes, blasters and special pickups.

## Race online

1. Choose **Online → Create room** to get the six-digit code. Share it with your group. The host can then choose the game, course or arena and set the race options.
2. Other players choose **Join room**, enter the code, then pick their drivers and karts. The roster shows drivers and gunners. Up to twelve players can join. You can change your options while waiting.
3. The host starts the race or match. Online play continues while you pause. If you disconnect, rejoin with the code on the same device. A returning player can reclaim a seat. New players can wait for the next grid.
4. Race and Team race show shared results for seven seconds and advance automatically. Choose **Circuit** to keep points across the cup. The fastest completed lap earns one extra point. Arena players use **Back to room** after a match.

The next connected player takes over if the host leaves. The host sends scores and results to the relay, which checks the sender and forwards a common table. The relay does not independently simulate the race. Rooms have no public directory or chat.

## Pick a kart and race

After choosing your driver and kart, pick **50cc Cruise**, **100cc Sport** or **200cc Expert** on the engine screen. Click a class, or move with the arrows or stick and confirm with **Enter** or **B**. Then choose your course. Go back one screen to change the engine. In the browser, select **Choose engine** or press **C** after choosing a driver. The host sets the speed for everyone online.

**Hold the gas to drive.** Use **W**, **↑**, **B / X** on the default controller layout or the on-screen **Gas** button. For a rocket start, wait until the second light shows **2**, then press and hold the gas through **GO**. Holding it from **3** gives a normal start. Release to coast. Use **S** or **↓** to brake. Hold **Q** to look behind you.

Compare speed, launch, handling, dirt, weight and air on the kart screen. Every bar runs from the worst kart to the best. A heavy kart shoves a light one aside, and a floaty one hangs longer over a jump. In the browser, open **Kart stats** or press **K** to compare signature rides. Choose **Pick** to switch drivers.

Shortcuts count toward your lap. Rejoin the road where you like and keep racing. Turn off **Steering assist** to explore beyond the shoulder. You can use the reset control if you need a hand getting back. Cross the line under the arch three times. Your place locks in on the third crossing, then the kart coasts past the flag. The first human finisher starts a countdown for the rest of the field.

On desktop, hold Jump as you turn to drift. Steer the other way to widen the turn and keep charging sparks. Release Jump for a boost.

## Tricks

Ramps, rails and hops are made for tricks. In the air, tap **Space** for a flip or hold it for a grab. Steer or brake to pick another trick, and let go before you land. Lean as you reach a rail to choose your grind. Land with **Space** held and the wheel straight for a wheelie, then let go to jump again.

Do one trick after another for a combo. Every different trick makes the whole line worth more. Drive on for a moment to bank it and get a boost. Crash first and it's gone. Banked combos fill your star. When it's full, press brake and **Space** in the air for your driver's own move. The results page shows the best combo of the race.

## Question blocks and paint blasters

Open **Item guide** on the title screen or pause menu, or press **I**. Choose a section to see the race prizes, blasters, special weapons or collectibles. Left and right turn pages, up and down switch sections, and Esc goes back. In the full game you can also open the guide from online rooms. The lightweight HTML guide lists that edition’s own blasters and marks the equipment exclusive to the full game.

During a race or battle, pause and open **Item guide** to see the item or weapon you can use. Look for **HELD** or **EQUIPPED**. The guide keeps a spinning prize and your reserve hidden.

Drive through a **?** block to roll a kart item. You can carry two. Tap **Left Ctrl** to use the first one, or press **X** to drop it. Fire peppers give you three boosts. The farm magnet attracts coins. A lucky shoe protects you. Look out for the rare Storm chaser when you're near the back.

Both games use the original 17 regular prize draws with kid-friendly effects. Alongside the boosts and shields you'll find a puzzle cube, mud pail, tumbleweed, hot cider, rooster, cowbell, corn volley, twister, prickly pear, pumpkin bounce, bouncy mallet, paint balloon, paint barrel and splash pad.

Get hit and your kart goes flying. A mallet squashes it flat, a storm turns it into a helicopter and a barrel sends it end over end. It always comes down on the road and rolls on by itself. Press **Space** just as you touch down for a nice save and a little boost. One early press is fine. After two there's no save.

Press **E** to hop out. Walk up to a blaster stand beside the road to collect a paintball gun. Move with **WASD** or the left stick, aim with the **mouse or right stick**, and hold **Left Ctrl** or the fire control to paint. The sight follows the paintball’s path. Let the right stick rest near a moving kart for help leading it, or move the stick to aim freely. Your gun stays with you when you board a kart. You can only fire it on foot.

You start at a jog and build up to a full run in half a second. **Space** jumps. Tap it for a hop, or hold it to leap right over a parked kart. **C** slides feet first. Paint flies over you, and a slide into a kart puts you in the driver's seat. **G** rolls the way you're moving, and nothing can hit you for the first part of the roll. The buttons fill up again when the next slide or roll is ready. Computer drivers on foot sometimes roll away from your paint too.

Press **E** beside a parked or occupied kart to hop in. If someone takes your ride, you get a spare. Drivers and karts each have 100 HP. Empty either bar while driving and the kart cartwheels away, the driver tumbles out and you have to run back and hop in. With steering help on, just hold the gas and you find the way. You can't call a spare to skip that run, but one turns up if it takes too long.

## Hop out for blasters and prizes

Rows of glowing stands line both sides of every course, about 32 metres apart. One side has a blaster and the other has a prize box, then they swap. Walk into either one to pick it up. Prize boxes refill in three seconds. In the browser, each racer has their own. Every prize also works on foot. Cider, the lucky shoe, peppers and the magnet give you quick feet.

Prizes depend on your place. The leader gets light ones such as the mud pail, pumpkin or cube. The further back you are, the more likely you are to find a rooster, a twister, fire peppers or a storm.

Hit someone and they wear your paint. Each new hit covers more of the kart and driver, and other colors land on top. It runs down and drips off over about 12 seconds.

## Take to the air

Look for the yellow beams beside the road. Two aircraft wait on every course except Towne West Mall. Country courses have biplanes and most city courses have gyrocopters. Stop nearby, press **E** to hop out, walk up to one and press **E** again to take off.

Hold the gas to fly forward, **Space** to climb and the brake to dive. On desktop, you can also tilt the left stick up or down to change height. Center it to hold your height. Hold **Left Ctrl** to spray paint and press **X** to drop a paint balloon. You have fuel for 35 seconds. Press **E** to float back to your kart early. Watch out for computer drivers, who borrow one now and then.

## Dodge the peanuts

On **Sharon**, **Times Square** and **Pumpkin Parade**, watch the right shoulder near the halfway point. When Toasty shouts “Let him have it, boys!” look for three gold rings on the road. Steer wide to miss them or hop over the peanuts. A hit sends your kart round a loop and costs speed. You keep all your HP.

## Look for Ada and Zelda

Watch for **Ada** on the right just past the starting arch in East Village, Battery Park, Times Square, Williamsburg Waterfront and Two Bridges. Look for her white blaze, pink bone tag and the little fang on the left side of her underbite. Two Bridges is a desktop course.

![Zelda beside Callan near the Traffas Farm finish line](docs/zelda.png)

Watch the right side of the finish line on the last stretch of lap three. One golden Labrador runs a loop there, shared across the split-screen views.

## Music

The original title music, twelve course themes, four Air Capitol encores and the New York finish music are back. Each Grand Prix course has its own song from *Snazzikopia* in two takes, with another for the finish. Tap or press a key to start browser audio. Use **M** to mute or restore music without changing the engine sounds. Adjust music in **How to play** or the browser pause menu, or under **Options → Music** on desktop. The [music credits](public/credits.txt) travel with the game.

## Try the new courses

| Cloud Carnival | Pumpkin Parade |
| --- | --- |
| ![Toy castle, rainbow blocks and balloons](UnityClient/Assets/Resources/UI/CloudCarnival.png) | ![The Pumpkin King in a festival of lights](UnityClient/Assets/Resources/UI/PumpkinParade.png) |
| Catch the star above the rainbow ramp. Look for the giant duck and the sky coaster. | Follow the lanterns past the candy floats. Try the Cider Press and Lantern Loft shortcuts. |

## Race the Grand Prix cup

![Climbing to the casino in Monaco](docs/grand-prix.png)

Five famous circuits follow their real maps and hills, sized for karts. Tight corners such as Monaco's hairpin are opened up to fit the road.

| Course | Look for |
| --- | --- |
| Monaco | The climb to Casino Square, the hairpin, the tunnel and the yachts in the harbor |
| Spa-Francorchamps | The plunge to Eau Rouge and the climb up Raidillon into the forest |
| Shanghai | The long spiral of the first four turns and the giant wings over the grandstand |
| Suzuka | The Ferris wheel, cherry blossom and the bridge where the track crosses over itself |
| Interlagos | The drop through the Senna S, the lakes and the long climb to the line. This one runs anticlockwise. |

## Meet the Paw Pals

![Callan high-fives Biscuit on Pumpkin Parade](docs/paw-pals.png)

On a Block Party lap, follow the paw prints as they light up along the road. Your pal leans out from a painted crate and your driver reaches out to meet the slap. Poppy the cat, Biscuit the pup and Sprig the frog each give a speed boost. Find all three during a race and Waffles brings the duck parade.

Collect all six stars and three high fives **with one driver in the same race** to earn a crown. Look in the family Star book, then come back to see who is wearing it. For a different surprise, try `131313` in **Clubhouse → Build a race**.

After the flag, pick **Race again** for another try or **Next course** to keep the same drivers and move on. A solo rematch shows how far ahead or behind you are at three points in the race. Each class, course and block layout has its own three-lap record. Previous one-lap times stay separate.

## Play together

Choose **Split screen** to race at the same time. Two players can share a keyboard. Add a controller for each extra player.

Choose **Take turns** to play a whole round with one keyboard or controller. Pick two to four drivers and a course. Pass the controls at each handoff and press **Race!** when the next driver is ready. Everyone gets a full-screen race, with their own steering setting. The family results show trophies for the fastest race, most paint tags and most stars. Ties share a prize.

## Make it your race

**Steering assist** starts on. Use the title screen in the browser or **Options** on desktop to switch it off. In split screen, each racer has a separate switch. You can also pause with Esc, change your setting and resume the same lap. You control the gas either way. Your device remembers the setting for each seat.

Open the **Clubhouse** any time before a race. In the browser, press B on a keyboard or X on a controller.

- **Build a race** by choosing six blocks. Fly through the star on a Sky ramp, pop balloons with paint on foot, or steer through either Turbo gate. Pick **Mix it up!** for a surprise, or turn blocks off for a classic race.
- **Try a friend's build** by typing six numbers on the Build a race screen. Try `332211` for two gates, two balloon groups and two jumps. You can also tap each block to match the numbers.
- **Buddies** lets you pair any driver with Pip, Twinkle, Sprout or Zip. A buddy follows along and celebrates your stars. Choose **No buddy** to race solo.
- **Star book** keeps the best number of stars any family member earned in a single race on each course. Pick a course here to try for all six. Your stars stay on this device.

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

Open **Sunday Service Kart.html** in a WebGL 2 browser. The standalone file works offline. Select **Choose engine** for a solo game, or **Play together** for two to four racers. There are 19 courses, including Cloud Carnival, Pumpkin Parade and the Grand Prix cup.

| Action | First keyboard player | Second keyboard player |
| --- | --- | --- |
| Accelerate | W | Up |
| Steer | A / D | Left / Right |
| Use an item or paint on foot | Left Ctrl | Enter |
| Drop an item | X | Semicolon |
| Get out or take a kart | E | Comma |
| Call your kart | R | Backspace |
| Brake, then reverse | S | Down |
| Hop | Space | Right Shift |
| Jump on foot, held for a leap | Space | Right Shift |
| Slide on foot | C | Quote or Insert |
| Dodge roll on foot | G | Left bracket |
| Throw an item on foot | X | Semicolon |
| Pause | Esc | Esc |

Hold the brake to stop and then drive backwards, as fast as you go forwards. Left is still left on the screen, and the camera turns to show where you're going. Hold gas and brake together to stay put. With steering help on, slow down and hold the wheel to turn right round.

Solo drivers can also steer with the arrows or the on-screen buttons. On a controller, steer with the left stick and use the left trigger for paint on the default layout. Use LB to get out or take a kart. Use the right stick to aim on foot. Click the left stick to drop a kart item.

On foot, A jumps and X slides on every controller layout. RB still jumps too. The controllers work the same way in the desktop game. On a touch screen, Slide and Roll appear when you hop out.

| On foot | Default layout | By letters | Classic |
| --- | --- | --- | --- |
| Jump | A or RB | A or RB | A or RB |
| Slide | X | X | X |
| Dodge roll | B | B | LT |

### Smoother racing

Open **How to play** or pause to change **Graphics**. Auto adjusts the scene to the device and number of players. Choose Performance for lighter scenery, Balanced for more detail or Quality for the sharpest picture. A browser graphics reset pauses the race while WebGL reconnects. If your active controller disconnects, reconnect it or press Start on a replacement before resuming.

## Play on desktop

The [desktop guide](UnityClient/README.md) covers the Unity edition, with all twelve drivers, 25 selectable karts and 27 courses. Both editions support local play and online rooms. The desktop game has its own settings and build folder.

## Build from source

Use Node.js 22.12 or newer. From the repository root, run the following commands.

```sh
npm ci
npm run build
```

Open the resulting `Sunday Service Kart.html`. GitHub Actions also builds the offline game for pushes to `kid-friendly`. For development, use `npm run dev`. See [desktop builds and releases](docs/paintball-releases.md) for all three platforms and [Hosting](HOSTING.md) for static hosting.

Run `npm run test:rooms` for relay isolation, connection limits and lobby behavior. After building the browser game, `npm run test:online -- --lap` runs two browser clients against a temporary local relay through the finish and rematch.

Run `npm test` for the courses, input, steering, render budgets, replay and high-five simulations. Use `npm run test:drift` for all 5,616 drift comparisons. Run `npm run test:rates` to compare the same race at six frame rates from 15 to 144 Hz.

After building, use Chrome or Chromium for these offline checks. Set `CHROME_PATH` if the browser lives outside the standard Linux locations.

| Command | Checks |
| --- | --- |
| `npm run test:browser` | Menus, steering, paint, split screen, touch, GPU recovery, resizing and controller replacements |
| `npm run test:music` | Check all 29 bundled music files and play the title and race tracks through pause, mute and resume |
| `npm run test:pals` | Drive by the arrows, earn a crown, then reload and check the Star book |
| `npm run test:replay` | Disconnect a pad, finish, rematch, compare splits and change tracks from the podium |
| `npm run test:turns` | Share one input across four complete laps |
| `npm run test:tour` | Run all 19 courses with different drivers and layouts in one browser session |

See [development notes](HANDOFF.md), [course sources](MAPS.md) and [third-party notices](public/credits.txt).
