// Render one local diorama in an isolated, offline WebGL page. Course art
// does not need the route, a running game, or a full Unity asset export.
import { chromium } from "playwright";
import { existsSync } from "node:fs";
import { readFile, writeFile } from "node:fs/promises";

const root = new URL("../", import.meta.url);
const types = { js: "application/javascript", json: "application/json", woff2: "font/woff2" };
export async function renderCourseCard(name, draw, spec) {
  const browser = await chromium.launch({
    executablePath: process.env.CHROME_PATH ||
      ["/usr/bin/google-chrome", "/usr/bin/chromium"].find(existsSync),
    args: ["--enable-unsafe-swiftshader"],
  });
  try {
    const page = await browser.newPage();
    const imports = {
      three: "/node_modules/three/build/three.module.js",
      "three/examples/": "/node_modules/three/examples/",
    };
    await page.route("**/*", async route => {
      const url = new URL(route.request().url());
      if (url.hostname !== "art.local") return route.abort();
      if (url.pathname === "/")
        return route.fulfill({
          contentType: "text/html",
          body: '<!doctype html><link rel="icon" href="data:,"><script type="importmap">' +
            JSON.stringify({ imports }) + '</script>',
        });
      if (!/^\/[a-zA-Z0-9_./@-]+\.(js|json|woff2)$/.test(url.pathname) || url.pathname.includes(".."))
        return route.abort();
      await route.fulfill({
        contentType: types[url.pathname.split(".").pop()],
        body: await readFile(new URL(url.pathname.slice(1), root)),
      });
    });
    await page.goto("http://art.local/");
    const image = Buffer.from(await page.evaluate(draw, spec), "base64");
    const width = image.readUInt32BE(16), height = image.readUInt32BE(20);
    if (width !== 960 || height !== 540) throw Error("Expected a 960 × 540 course image.");
    const file = new URL("UnityClient/Assets/Resources/UI/" + name + ".png", root);
    await writeFile(file, image);
    console.log("Rendered " + name + " at 960 × 540");
  } finally {
    await browser.close();
  }
}
