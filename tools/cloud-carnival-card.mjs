// Rebuild only the Cloud Carnival course card with a local browser renderer.
// No development server or network requests are needed.
import { chromium } from "playwright";
import { existsSync } from "node:fs";
import { readFile, writeFile } from "node:fs/promises";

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
  const image = await page.evaluate(async () => {
    const { carnivalCard } = await import("/tools/cloud-carnival-card.js");
    return carnivalCard();
  });
  const file = new URL("UnityClient/Assets/Resources/UI/CloudCarnival.png", root);
  await writeFile(file, image, "base64");
  console.log("Rendered Cloud Carnival at 960 × 540");
} finally {
  await browser.close();
}
