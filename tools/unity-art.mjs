// Re-run with 'node tools/unity-art.mjs' after changing the game's art.
// Chromium supplies the same Canvas2D, Path2D and font rasterizer as the game.
// All requests are fulfilled from this repository. No application server,
// physical GPU, Unity installation or network access is needed.
import { chromium } from "playwright";
import { existsSync } from "node:fs";
import { mkdir, readFile, readdir, unlink, writeFile } from "node:fs/promises";
import { fileURLToPath } from "node:url";
import { resolve } from "node:path";
import { gzipSync } from "node:zlib";
import { createHash } from "node:crypto";
import { writeSolids } from "./unity-solids.mjs";
import { localDesktopCircuits } from "../catalog.js";
import { names } from "../models.js";
import { liveries, chassisOf } from "../costumes.js";
import { buddyNames } from "../buddy-art.js";
import { stationNames } from "../station-art.js";
import { vehicleCount } from "../stunt-cars.js";
import { aircraftFiles } from "./unity-art-aircraft.js";

const root = fileURLToPath(new URL("../", import.meta.url));
const output = resolve(root, "UnityClient/Assets/StreamingAssets/KartArt");
const portraits = resolve(root, "UnityClient/Assets/Resources/UI");
// Only the question crate and coin are physical pickups. Power-ups apply
// as soon as the kart collects a crate.
const pickups = [13,15];
const jobs = [
  ["driver", names.length],
  ["buddy", buddyNames.length],
  ["station", stationNames.length],
  ["vehicle", vehicleCount],
  ["livery", liveries],
  ["item", pickups],
  ["aircraft", aircraftFiles.length],
  ["course", localDesktopCircuits.length],
].flatMap(([kind, n]) =>
  (Array.isArray(n) ? n : Array.from({ length: n }, (_, i) => i))
    .map(id => ({ kind, id, name: kind === "aircraft" ? aircraftFiles[id] : kind + id,
      file: kind === "livery" ? `vehicle${chassisOf(id)}-${id}` : kind === "aircraft" ? aircraftFiles[id] : kind + id })),
);
const args = process.argv.slice(2);
if (args.some((a) => !jobs.some((j) => j.name === a || j.kind === a)))
  throw Error(
    "Use no args for the full export, or select e.g. vehicle2 item course0",
  );
const picks = jobs.filter(
  (j) => !args.length || args.includes(j.kind) || args.includes(j.name),
);
await mkdir(output, { recursive: true });
await mkdir(portraits, { recursive: true });
const chrome =
  process.env.CHROME_PATH ||
  ["/usr/bin/google-chrome", "/usr/bin/chromium"].find(existsSync);
const browser = await chromium.launch({
  executablePath: chrome,
  headless: true,
  args: ["--enable-unsafe-swiftshader"],
});
const imports = {
  three: "/node_modules/three/build/three.module.js",
  "three/examples/": "/node_modules/three/examples/",
  "/terrain.js": "/tools/unity-art-roads.js",
  "/routes.js": "/tools/unity-art-roads.js",
};
let total = 0;
const textures = new Set();
try {
  const page = await browser.newPage();
  page.on("requestfailed", (req) =>
    console.error(req.url(), req.failure()?.errorText),
  );
  await page.route("**/*", async (route) => {
    const url = new URL(route.request().url());
    if (url.hostname !== "art.local") return route.abort();
    const path = decodeURIComponent(url.pathname).slice(1);
    if (!path)
      return route.fulfill({
        contentType: "text/html",
        body: '<!doctype html><link rel="icon" href="data:,"><script type="importmap">' +
          JSON.stringify({imports}) + '</script>',
      });
    if (
      !/^[a-zA-Z0-9_@./-]+\.(js|json|woff2)$/.test(path) ||
      path.includes("..")
    )
      return route.abort();
    const type = path.endsWith("json")
      ? "application/json"
      : path.endsWith("js")
        ? "application/javascript"
        : "font/woff2";
    await route.fulfill({
      contentType: type,
      body: await readFile(resolve(root, path)),
    });
  });
  await page.exposeFunction("saveArtTexture", async (base64) => {
    const bytes = Buffer.from(base64, "base64");
    const key = createHash("sha256").update(bytes).digest("hex").slice(0, 24);
    const filename = key + (bytes[0] === 255 ? ".jpg" : ".png");
    if (!textures.has(filename)) {
      await writeFile(resolve(output, filename), bytes);
      textures.add(filename);
      total += bytes.length;
    }
    return filename;
  });
  await page.exposeFunction("saveKartPortrait", async (id, data, series) => {
    const count = new Map([
      ["Kart", vehicleCount], ["Driver", names.length], ["Build", names.length],
      ["Car", names.length], ["Livery", names.length], ["Buddy", buddyNames.length], ["Station", stationNames.length],
    ]).get(series);
    if (!count) throw Error("Bad series");
    if (!Number.isInteger(id) || id < 0 || id >= count) throw Error("Unknown kart portrait");
    await writeFile(resolve(portraits, series + id + ".png"), Buffer.from(data, "base64"));
  });
  let parts = [];
  await page.exposeFunction("sendArtBytes", (data) => {
    parts.push(Buffer.from(data, "base64"));
  });
  await page.goto("http://art.local/");
  await page.evaluate(async () => {
    const { prepare, convert } = await import("./tools/unity-art-browser.js");
    const { takeAudience } = await import("./tools/unity-art-roads.js");
    window.takeAudience = takeAudience;
    await prepare();
    window.convert = convert;
  });
  for (const { kind, id, name, file } of picks) {
    parts = [];
    const stats = await page.evaluate(
      ([k, i]) => window.convert(k, i),
      [kind, id],
    );
    if (kind === "station") {
      console.log(name, stationNames[id], "menu stamp");
      continue;
    }
    const encoded = gzipSync(Buffer.concat(parts), { level: 5 });
    if (kind === "course") {
      stats.solids = writeSolids(id, encoded);
      const actors = await page.evaluate(() => window.takeAudience());
      stats.actors = actors.length;
      await writeFile(resolve(output, "audience" + id + ".json"), JSON.stringify({ actors }));
    }
    await writeFile(resolve(output, file + ".kart"), encoded);
    total += encoded.length;
    console.log(name, (encoded.length / 1048576).toFixed(2) + " MiB", stats);
  }
  if (args.includes("buddy")) {
    const preview = await page.evaluate(async () => {
      const { buddyLineup } = await import("./tools/unity-art-buddies.js");
      return buddyLineup();
    });
    await writeFile(resolve(root, "docs/flying-buddies.png"), Buffer.from(preview, "base64"));
  }
  // An older desktop checkout may have left generated item models in this
  // ignored folder. Unity ships all of StreamingAssets, including stale files.
  if (!args.length || args.includes("item")) {
    for (const file of await readdir(output)) {
      const match = /^item(\d+)\.kart(?:\.meta)?$/.exec(file);
      if (match && !pickups.includes(Number(match[1]))) await unlink(resolve(output,file));
      // Only a full export knows every live texture. Keep old storefront
      // signs out of builds even after switching from another branch.
      const texture = /^([a-f0-9]{24}\.(?:png|jpg))(?:\.meta)?$/.exec(file);
      if (!args.length && texture && !textures.has(texture[1])) await unlink(resolve(output,file));
    }
  }
  console.log(
    picks.length +
      " art jobs, " +
      textures.size +
      " texture files, " +
      (total / 1048576).toFixed(2) +
      " MiB",
  );
} finally {
  await browser.close();
}
