// Render the two transparent HUD prizes. Optional --preview writes a
// 48 px / 96 px proof on dark and light backgrounds in the temp directory.
import { chromium } from "playwright";
import { existsSync } from "node:fs";
import { readFile, writeFile } from "node:fs/promises";
import { tmpdir } from "node:os";
import { join } from "node:path";

const root = new URL("../", import.meta.url);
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
    if (!/^\/[a-zA-Z0-9_./-]+\.js$/.test(url.pathname) || url.pathname.includes(".."))
      return route.abort();
    await route.fulfill({
      contentType: "application/javascript",
      body: await readFile(new URL(url.pathname.slice(1), root)),
    });
  });
  await page.goto("http://art.local/");
  const { images, proof } = await page.evaluate(async () => {
    const { renderPrizes } = await import("/tools/party-prizes.js");
    return renderPrizes();
  });
  for (const [i, image] of images.entries()) {
    const file = new URL("UnityClient/Assets/Resources/UI/Prize" + i + ".png", root);
    await writeFile(file, image, "base64");
  }
  if (process.argv.includes("--preview"))
    await writeFile(join(tmpdir(), "party-prizes.png"), proof, "base64");
  console.log("Rendered two 640 × 640 transparent prizes.");
} finally {
  await browser.close();
}
