import { createHash } from "node:crypto";
import { readFileSync, statSync, createReadStream } from "node:fs";
import { createServer } from "node:http";
import { gzipSync } from "node:zlib";
import { attachRooms } from "./rooms.mjs";

const page = readFileSync(
  new URL("./Sunday Service Kart.html", import.meta.url),
);
const compressed = gzipSync(page, { level: 4 });
const etag =
  'W/"' + createHash("sha256").update(page).digest("base64url") + '"';

// The local crossplay bundle is optional. Only serve its known player
// files. In particular, never turn the project tree into a file server.
const player = new Map([
  ["/paintball/index.html","text/html; charset=utf-8"],
  ["/paintball/kart.png","image/png"],
  ["/paintball/credits.txt","text/plain; charset=utf-8"],
  ["/paintball/Build/WebGL.loader.js","application/javascript"],
  ...["data","framework.js","wasm"].map(ext=>["/paintball/Build/WebGL."+ext+".unityweb","application/octet-stream"])
]);

const http = createServer(
  { headersTimeout: 15_000, requestTimeout: 30_000 },
  (req, res) => {
    const path = req.url.split("?")[0];
    res.setHeader("X-Content-Type-Options", "nosniff");
    res.setHeader("Referrer-Policy", "no-referrer");
    if (req.method !== "GET" && req.method !== "HEAD") {
      res.writeHead(405, { Allow: "GET, HEAD" });
      return res.end();
    }
    if (path === "/healthz") {
      res.writeHead(200, {
        "Content-Type": "text/plain",
        "Cache-Control": "no-store",
      });
      return res.end("ok\n");
    }
    const file=path==="/paintball/" ? "/paintball/index.html" : path;
    if(player.has(file)) {
      const url=new URL("."+file,import.meta.url);
      const info=statSync(url,{throwIfNoEntry:false});
      if(!info?.isFile()) return res.writeHead(404).end();
      res.writeHead(200,{"Content-Type":player.get(file),"Content-Length":info.size,"Cache-Control":"no-cache"});
      if(req.method==="HEAD")return res.end();
      const stream=createReadStream(url);
      stream.on("error",()=>res.destroy());
      res.once("close",()=>stream.destroy());
      return stream.pipe(res);
    }
    if (path !== "/") {
      res.writeHead(404);
      return res.end();
    }

    // The whole game is one large asset. Compress once at startup and let
    // repeat visits validate the build without transferring the album again.
    res.setHeader("Cache-Control", "no-cache");
    res.setHeader("Vary", "Accept-Encoding");
    res.setHeader("ETag", etag);
    if (req.headers["if-none-match"] === etag) {
      res.writeHead(304);
      return res.end();
    }
    const gzip = req.headers["accept-encoding"]?.split(",").some((entry) => {
      const [name, quality = "q=1"] = entry
        .trim()
        .toLowerCase()
        .split(/\s*;\s*/);
      return name === "gzip" && Number(quality.slice(2)) > 0;
    });
    const body = gzip ? compressed : page;
    if (gzip) res.setHeader("Content-Encoding", "gzip");
    res.writeHead(200, {
      "Content-Type": "text/html; charset=utf-8",
      "Content-Length": body.length,
    });
    res.end(body);
  },
);
http.maxConnections = 512;
http.setTimeout(60_000);
const stopRooms = attachRooms(http, {
  partyOnly: true,
  exclusive: true,
  log: (event, stats) => console.log(event, JSON.stringify(stats)),
  gameOrigin:
    process.env.GAME_ORIGIN && new URL(process.env.GAME_ORIGIN).origin,
});

function shutdown() {
  http.close();
  stopRooms();
  setTimeout(() => http.closeAllConnections(), 5000).unref();
}
process.once("SIGINT", shutdown);
process.once("SIGTERM", shutdown);
http.listen(
  Number(process.env.PORT || 8080),
  process.env.HOST || "0.0.0.0",
  () =>
    console.log(
      "Sunday Service Kart at http://localhost:" + http.address().port,
    ),
);
