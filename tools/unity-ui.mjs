// Refresh the two backgrounds from the source art. The logo is checked in,
// and unity-art.mjs renders driver and kart portraits directly from the models.
import { chromium } from "playwright";
import { existsSync } from "node:fs";
import { readFile, writeFile } from "node:fs/promises";
const root = new URL("../", import.meta.url);
const browser = await chromium.launch({
  executablePath: process.env.CHROME_PATH ||
    ["/usr/bin/google-chrome", "/usr/bin/chromium"].find(existsSync),
});
try {
  const page = await browser.newPage();
  for (const [file, name, width, height] of [
    ["circuit-art.webp", "Atlas", 1536, 1024],
    ["sunset.webp", "Prairie", 1672, 941],
  ]) {
    const source = await readFile(new URL(file, root), "base64");
    const pixels = await page.evaluate(async ({ source, width, height }) => {
      const image = new Image();
      image.src = "data:image/webp;base64," + source;
      await image.decode();
      const canvas = document.createElement("canvas");
      canvas.width = width;
      canvas.height = height;
      canvas.getContext("2d").drawImage(image, 0, 0, width, height);
      return canvas.toDataURL("image/jpeg", 0.94).split(",")[1];
    }, { source, width, height });
    await writeFile(new URL(`UnityClient/Assets/Resources/UI/${name}.jpg`, root), pixels, "base64");
  }
} finally {
  await browser.close();
}
