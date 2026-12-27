// Redraw both app icons in an isolated, offline WebGL page. The desktop game,
// the installers and the browser tab all read these two files.
import { chromium } from "playwright";
import { existsSync } from "node:fs";
import { readFile, writeFile } from "node:fs/promises";

const root = new URL("../", import.meta.url);
const icons = [["AppIcon", 1024, "appIcon"], ["AppIconSmall", 256, "appIconSmall"]];
const imports = {
  three: "/node_modules/three/build/three.module.js",
  "three/examples/": "/node_modules/three/examples/",
};
const browser = await chromium.launch({
  executablePath: process.env.CHROME_PATH ||
    ["/usr/bin/google-chrome", "/usr/bin/chromium"].find(existsSync),
  args: ["--enable-unsafe-swiftshader"],
});
try {
  const page = await browser.newPage();
  await page.route("**/*", async route => {
    const url = new URL(route.request().url());
    if (url.hostname !== "art.local") return route.abort();
    if (url.pathname === "/")
      return route.fulfill({
        contentType: "text/html",
        body: '<!doctype html><link rel="icon" href="data:,"><script type="importmap">' +
          JSON.stringify({ imports }) + '</script>',
      });
    if (!/^\/[a-zA-Z0-9_./@-]+\.js$/.test(url.pathname) || url.pathname.includes(".."))
      return route.abort();
    await route.fulfill({
      contentType: "application/javascript",
      body: await readFile(new URL(url.pathname.slice(1), root)),
    });
  });
  await page.goto("http://art.local/");
  // The large icon averages 64 photographs. Without a graphics card that takes
  // a minute or two.
  for (const [name, size, draw] of icons) {
    const image = Buffer.from(await page.evaluate(async draw => (await import("/tools/app-icon.js"))[draw](), draw), "base64");
    const width = image.readUInt32BE(16), height = image.readUInt32BE(20);
    if (width !== size || height !== size) throw Error(`Expected ${name} at ${size} × ${size}.`);
    await writeFile(new URL(`UnityClient/Assets/Icon/${name}.png`, root), image);
    console.log(`Rendered ${name} at ${size} × ${size}`);
  }
} finally {
  await browser.close();
}
