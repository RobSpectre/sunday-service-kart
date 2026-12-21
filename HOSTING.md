# Hosting Sunday Service Kart

One public Node service can host the entire group. It serves the browser game at `/` and carries browser room traffic over a WebSocket at `/race` on the same port. Each browser renders its own views. Each local browser player uses one WebSocket and one of six driver slots. There is no database, user sign-in or Suno API dependency.

## Unity desktop rooms

[Desktop 0.16.0](https://github.com/RobSpectre/sunday-service-kart/releases/tag/v0.16.0-desktop) connects to `wss://sunday-service-kart.onrender.com/race-v21` by default. Choose **Online** on the title screen to [host or join a room](UnityClient/README.md#get-on-the-grid). Everyone in a room needs the same desktop release. Browser players use separate rooms at `/race`.

To host desktop 0.16.0, run the [matching server](https://github.com/RobSpectre/sunday-service-kart/releases/download/v0.16.0-desktop/Sunday-Service-Kart-Server.zip) or [start the server from the same checkout](#local-or-self-hosted). Allow WebSocket upgrades on `/race-v21`. Desktop 0.15.0 uses `/race-v20` with the original 22 vehicles. Desktop 0.14.0 and 0.13.0 use separate rooms on `/race-v19` and `/race-v18` respectively.

Launch the game on the host with `--server ws://127.0.0.1:8080`. Use the host’s LAN address from another machine.

On v20 and v21, slots 17–21 add the snaphook ($450), grapple hook ($500), smoke grenade ($300), claymore ($450) and spring pad ($350). Spike strips stay in slot 13 ($300).

Versions v18 through v21 load the course before opening the [paddock](UnityClient/README.md#paddock-and-le-mans-start). On v19, the shop adds a golf club ($250), hockey stick ($300) and barbed-wire bat ($400).

| Step | Paddock on v18 through v21 |
| --- | --- |
| Load | The server sends `start` with empty orders. Each device loads the course and replies `loaded`. |
| Shop | Once every device has loaded, `shop` opens a 20-second buying period. Send `buy` with `orders` in local seat order and `ready: false` to revise choices. Send `ready: true` with the final order to lock that device. |
| Race | When all devices lock in or time runs out, the server charges each seat once for its last valid choice. A seat without a valid order spends nothing. Everyone receives the same `grid` orders in driver order before the first `tick`. |
| Cancel | If loading takes over 60 seconds or a device leaves before `grid`, the remaining players return to the lobby. No one pays or uses a New Shepard cooldown race. |

Desktop 0.12.0 on `/race-v17` keeps its pre-load shop and charges each seat once all devices load. The order number combines a gear slot with an armor tier. For each 50 armor points, add 6 to the slot on v17, 14 on v18, 17 on v19 or 22 on v20 and v21. Each tier costs $250, up to 100 armor points. Slot 0 means no weapon.

On routes v17 through v21, devices report seat balances when joining and report finishing purses and coin payouts after each race. The relay checks each price and trusts reported results and starting balances, so use it for friendly play. Money lasts until the local client exits.

Desktop 0.16.0 supports 20 tracks and 25 vehicles. The Funk Wagon, Granada and Delta 88 Brougham use vehicle IDs 22, 23 and 24 on v21. All four cups have five races. One connection carries one to four local drivers. Once all two to six players are ready, the host can start a single race or a full cup. The host picks 50cc, 100cc or 200cc for the whole field. The server sends the engine class in each lobby and start message, including rematches and later rounds. It sends the same vehicle order, kart setups and New Shepard draw to everyone.

The server relays 120 ordered samples per second on routes v11 through v21. Each pair supplies one 60 Hz simulation step with the most recent held inputs and taps from either sample. The player buffers a few steps and interpolates kart and camera poses. Rooms stay open while a device remains connected. Drivers and karts stay locked across cup rounds. The server selects the next course from `catalog.js` after every device advances. Each client calculates points by driver ID. Returning groups can unlock their karts after a single race or the final round.

The same server keeps older clients in separate rooms. Desktop 0.11.0 uses `/race-v16`, 0.10.0 uses `/race-v15`, 0.9.0 uses `/race-v14`, 0.8.4 uses `/race-v13`, 0.8.3 uses `/race-v12` and 0.8.1 uses `/race-v11`. Desktop 0.8.0 keeps its 60 Hz relay at `/race-v10`. Earlier releases retain six-character rooms and 30 Hz packets at `/race-v9` (0.7.0), `/race-v8` (0.6.0), `/race-v7` (0.5.1), `/race-v6` (0.5.0), `/race-v5` (0.4), `/race-v4` (0.3), `/race-v3` (0.2) and `/race-v2` (0.1).

To use a [local server](#local-or-self-hosted) on the same computer, launch the player with `--server ws://127.0.0.1:8080`. For a custom deployment set `SSK_SERVER` to the server's HTTPS origin or pass the origin via `--server`. The client sets the WebSocket path automatically. The server needs no Unity installation, graphics card or second port. Race start and return logs include loading time, tick rate and the longest server tick gap. They omit room codes and inputs.

## Join the Sunday call

The [public game](https://robspectre.github.io/sunday-service-kart/) opens the [shared Render lobby](https://sunday-service-kart.onrender.com/?online) when you select **Multiplayer**. Select **Create room** and **Copy invite link** to bring in friends. Open the lobby before the call to give an idle server time to wake up. Check [server health](https://sunday-service-kart.onrender.com/healthz) if it takes longer than expected.

## Deploy your own instance

1. Open [Deploy to Render](https://render.com/deploy?repo=https://github.com/RobSpectre/sunday-service-kart) and sign in. Review the [blueprint](render.yaml), then deploy one web service. It requests the free plan in Ohio. You can change the region or use another WebSocket-capable host.
2. Visit the assigned HTTPS address with `/healthz` appended. Expect `ok`. On the [free plan](https://render.com/docs/free), an idle service sleeps after 15 minutes. Open the game a little before the call to let it wake up.
3. Open the root of the same address. Choose **Multiplayer → Create room** and **Copy invite link**. A second driver opens the link, selects **Join** and picks a driver. The host chooses the course and launches. Two to six drivers can play in a room, with up to four on each screen. For a group, select **Split screen** and then **Host online** or **Join**.
4. Leave the service running until the group finishes. Rooms are in memory, so restarting or redeploying clears them. The blueprint disables automatic deployments to avoid interrupting a race. Deploy updates between sessions.

[Render's WebSocket guide](https://render.com/docs/websocket) covers TLS termination and connection lifetimes. If the service name is taken, pick a new name. A URL is assigned when deployment succeeds.

## Connect the title screen

The static [Pages edition](https://robspectre.github.io/sunday-service-kart/) serves solo and local split-screen races even if the room server is offline. Its Multiplayer button uses the repository Actions variable `MULTIPLAYER_URL`, currently `https://sunday-service-kart.onrender.com`. Pages forwards a valid four-character `?room=` code to that host. The multiplayer game loads from the same server as the socket so all room clients use the same build. When updating the game, deploy the latest commit on Render between sessions so the room server has the current controls and split-screen setup.

To switch hosts, check the new service’s `/healthz` endpoint and confirm two players can join a room. Set `MULTIPLAYER_URL` to the new public HTTPS origin, then run **Publish Sunday Service Kart** from the Actions tab. Use the origin only, without credentials, path or query. Changing the variable takes effect on the next Pages build. Update the direct links in this guide and the README as well.

## Local or self-hosted

Use Node 22.12+ or build the container. From the project directory run either of the following.

```sh
npm ci
npm run build
npm start
```

```sh
docker build -t sunday-service-kart .
docker run --rm -p 8080:8080 sunday-service-kart
```

Open [localhost](http://localhost:8080/) for local testing. For a shared service, route an HTTPS hostname to one instance. Forward the original Host header and allow WebSocket upgrades on `/race` for browsers, `/race-v21` for desktop 0.16.0, `/race-v20` for desktop 0.15.0, `/race-v19` for desktop 0.14.0, `/race-v18` for desktop 0.13.0, `/race-v17` for desktop 0.12.0, `/race-v16` for 0.11.0, `/race-v15` for desktop 0.10.0 and any older desktop paths you support. Keep the proxy's idle timeout above the 15-second heartbeat. Use a single process and replica because separate instances have independent room lists.

| Setting | Default | Purpose |
| --- | --- | --- |
| `PORT` | `8080` | HTTP and WebSocket listening port |
| `HOST` | `0.0.0.0` | Bind address. Use `127.0.0.1` for local-only testing |
| `GAME_ORIGIN` | Same host | Set to the exact public HTTPS origin if the proxy rewrites Host |

Health checks use `GET /healthz` or `HEAD /healthz`. The default relay accepts up to 32 rooms and 192 sockets. A room code is a casual invitation. Anyone who has it can join an open lobby. There is no server-side verification of finishes. Keep private race links within your group.

## Verify a deployment

Run `npm run test:rooms` to exercise six connections against a temporary local server. With Chrome installed at `/usr/bin/google-chrome`, run `npm run test:browser` against a running local copy. To check your hosted game, prefix that command with `URL=https://your-service.example`. This creates a temporary two-player room, starts a race and checks that the other browser receives analog steering changes.
