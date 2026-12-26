# Hosting Paintball Party

For offline play, open the single file produced by `npm run build`. The game includes its artwork, fonts, scripts and styles. Local play makes no connection to the relay. Choosing **Online** opens a WebSocket on the same Render service as the original game. The standalone file connects to `wss://sunday-service-kart.onrender.com/paintball-web-v5`. Desktop uses `/paintball-v5`. The host sets the engine class for the whole three-lap race. The older room versions stay available for earlier builds. The games have different simulations, so each route keeps its own rooms. Leave the original web game and deployed service on main.

Rooms have six-digit invite codes, one to twelve driver slots (six on routes before v5) and no chat. Each room has one host device. The first remaining device in join order takes over if the host leaves. The host can start alone or with friends. The relay assigns unique driver IDs and distributes the grid, seed, course, block layout and ordered 60 Hz inputs. In a race, disconnected seats switch to CPU. All clients respond with `back` for another round. Restarting the service clears open rooms.

Run `npm run test:rooms` to check old and new clients locally. After building the standalone page, run `npm run test:online -- --lap` to test two browsers with a loopback relay. Add `--live` for an explicit smoke test against Render using a temporary room.

## Static hosting

Run `npm ci` and `npm run build:pages` with Node.js 22.12 or newer. Serve the contents of `dist-pages/` from a separate directory or site. The links are relative so a subdirectory works.

## Local HTTP server

Run `npm run build`, then `HOST=127.0.0.1 npm start`. Open [the game](http://127.0.0.1:8080/). The server responds to GET and HEAD on `/` and `/healthz`. It reads `HOST` and `PORT` at startup. The defaults are `0.0.0.0` and `8080`. Opening the game on localhost or 127.0.0.1 uses that server's browser room endpoint. Downloaded files and GitHub Pages use Render. For desktop, pass `--server ws://127.0.0.1:8080` or set `SSK_SERVER` to the origin of your relay. Use the host's LAN IP from other computers. The branch server exposes only Paintball routes. The v1 routes stay available to older releases. Version 2 reserves input bits 24–30 for held aim and reports host changes during racing without altering the starting grid.

To package the page and server together, run `python3 tools/package-server.py`. Extract `Sunday-Service-Kart-Paintball-Server.zip` and run `node server.mjs`. The archive includes all runtime dependencies.

## Docker

```sh
docker build -t sunday-service-kart-paintball .
docker run --rm -p 127.0.0.1:8080:8080 sunday-service-kart-paintball
```
