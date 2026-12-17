# Hosting Sunday Service Kart

One public Node service can host the entire group. It serves the game at `/` and carries the room traffic over a WebSocket at `/race` on the same port. Each browser renders its own views. Each local player uses one WebSocket and one of six driver slots. There is no database, user sign-in or Suno API dependency.

## Unity desktop rooms

The desktop 0.10.0 development build needs `/race-v15` for its 16 vehicles, 15 courses, five-race cups and Gymkhana inputs. The host chooses 50cc, 100cc or 200cc for the whole field. The server includes that choice in every lobby and start message, including rematches and later rounds. Run the updated room server before connecting these clients.

Desktop 0.9.0 keeps `/race-v14` with seven vehicles and four-race cups. Desktop 0.8.4 uses `/race-v13` for jumps without automatic boosts. The same Node process keeps desktop 0.8.3 at `/race-v12` and 0.8.1 at `/race-v11` in separate rooms. One connection carries a group of one to four local drivers. The host can select a single course or a cup and start once all two to six players have locked a driver and readied a kart. The server sends the same vehicle order and New Shepard draw to everyone. From v14 onward it also sends the validated setup codes in grid order for every round.

The server relays 120 ordered samples per second on routes v11 through v15. Each pair supplies one 60 Hz simulation step with the most recent held inputs and taps from either sample. The player buffers a few steps and interpolates kart and camera poses. Rooms stay open while a device remains connected. Drivers and karts stay locked across cup rounds. The server selects the next course from `catalog.js` after every device advances. Each client calculates points by driver ID. Returning groups can unlock their karts after a single race or the final round.

Desktop 0.8.0 keeps its 60 Hz relay at `/race-v10`. Log lines for race start and return include loading time, tick rate and the longest server tick gap. They omit room codes and inputs. Everyone in a room must use the same simulation so identical inputs produce the same race. Earlier releases retain six-character rooms and 30 Hz packets at `/race-v9` (0.7.0), `/race-v8` (0.6.0), `/race-v7` (0.5.1), `/race-v6` (0.5.0), `/race-v5` (0.4), `/race-v4` (0.3), `/race-v3` (0.2) and `/race-v2` (0.1). Browser rooms at `/race` use their own pool. The server never needs Unity, a graphics card or a second port.

Launch the [desktop player](UnityClient/README.md) with `--server ws://127.0.0.1:8080` for a local server. For a custom deployment set `SSK_SERVER` to the server's HTTPS origin or pass the origin via `--server`. The client appends the route automatically. Keep the service on one instance since rooms live in process memory.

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

Open [localhost](http://localhost:8080/) for local testing. For a shared service, route an HTTPS hostname to one instance. Forward the original Host header and allow WebSocket upgrades on `/race`. Keep the proxy's idle timeout above the 15-second heartbeat. Use a single process and replica because separate instances have independent room lists.

| Setting | Default | Purpose |
| --- | --- | --- |
| `PORT` | `8080` | HTTP and WebSocket listening port |
| `HOST` | `0.0.0.0` | Bind address. Use `127.0.0.1` for local-only testing |
| `GAME_ORIGIN` | Same host | Set to the exact public HTTPS origin if the proxy rewrites Host |

Health checks use `GET /healthz` or `HEAD /healthz`. The default relay accepts up to 32 rooms and 192 sockets. A room code is a casual invitation. Anyone who has it can join an open lobby. There is no server-side verification of finishes. Keep private race links within your group.

## Verify a deployment

Run `npm run test:rooms` to exercise six connections against a temporary local server. With Chrome installed at `/usr/bin/google-chrome`, run `npm run test:browser` against a running local copy. To check your hosted game, prefix that command with `URL=https://your-service.example`. This creates a temporary two-player room, starts a race and checks that the other browser receives analog steering changes.
