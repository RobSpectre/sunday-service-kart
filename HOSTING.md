# Hosting Paintball Party

For offline play, open the single file produced by `npm run build`. The game includes its artwork, fonts, scripts and styles. Each family plays on one device. Hosting the page does not connect players to one another.

## Static hosting

Run `npm ci` and `npm run build:pages` with Node.js 22.12 or newer. Serve the contents of `dist-pages/` from a separate directory or site. The links are relative so a subdirectory works.

## Local HTTP server

Run `npm run build`, then `HOST=127.0.0.1 npm start`. Open [the game](http://127.0.0.1:8080/). The server responds to GET and HEAD on `/` and `/healthz`. It reads `HOST` and `PORT` at startup. The defaults are `0.0.0.0` and `8080`.

To package the page and server together, run `python3 tools/package-server.py`. Extract `Sunday-Service-Kart-Paintball-Server.zip` and run `node server.mjs`. The archive includes all runtime dependencies.

## Docker

```sh
docker build -t sunday-service-kart-paintball .
docker run --rm -p 127.0.0.1:8080:8080 sunday-service-kart-paintball
```
