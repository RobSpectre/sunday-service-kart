// Use the offline file and Chromium's real decoder. Observe existing buffer
// playback without changing the music clock or the simulation.
import assert from "node:assert/strict";
import { chromium } from "playwright";
import { existsSync, readFileSync } from "node:fs";
import { resolve } from "node:path";
import { pathToFileURL } from "node:url";

const file = resolve(process.env.SSK_HTML || "Sunday Service Kart.html");
const html = readFileSync(file, "utf8");
const clips = ["UnityClient/Assets/Resources/Toasty.mp3", "intro.mp3", "soundtrack/ny-finish.mp3",
  ...Array.from({ length: 12 }, (_, i) => "soundtrack/" + i + ".mp3"),
  ...[2, 6, 7, 8].map(i => "UnityClient/LegacyAudio/Encores/" + i + ".mp3")];
for (const clip of clips) assert.ok(html.includes(readFileSync(clip).toString("base64")), clip);
assert.equal(html.match(/data:audio\/mpeg;base64,/g)?.length, clips.length);
const browser = await chromium.launch({
  executablePath: process.env.CHROME_PATH ||
    ["/usr/bin/google-chrome", "/usr/bin/chromium"].find(existsSync),
  args: ["--enable-unsafe-swiftshader"],
});
try {
  const page = await browser.newPage({ viewport: { width: 960, height: 540 } });
  page.setDefaultTimeout(120000);
  const errors = [];
  page.on("pageerror", e => errors.push(e.message));
  await page.addInitScript(() => {
    navigator.getGamepads = () => [];
    window.loops = [];
    const start = AudioBufferSourceNode.prototype.start;
    AudioBufferSourceNode.prototype.start = function(...args) {
      if (this.loop && this.buffer?.duration > 8)
        window.loops.push({ seconds: this.buffer.duration, offset: args[1] || 0 });
      return start.apply(this, args);
    };
  });
  await page.goto(pathToFileURL(file).href);
  await page.click("#controller");
  await page.waitForFunction(() => window.loops.length === 1);
  const volume = page.locator("dialog .music-level");
  assert.equal(await volume.textContent(), "Music · 50%");
  await volume.click();
  await page.click("dialog footer button");
  await page.click("#engineCC");
  await page.click('[data-cc="50"]');
  await page.click("#start");
  await page.waitForFunction(() => window.loops.length === 2);
  await page.keyboard.down("w");
  await page.waitForFunction(() => parseInt(document.querySelector("#speed").textContent) > 15);
  await page.keyboard.up("w");
  await page.click("#pause");
  await page.keyboard.press("m");
  assert.equal(await volume.textContent(), "Music off");
  await page.keyboard.press("m");
  assert.equal(await volume.textContent(), "Music · 75%");
  await page.getByRole("button", {name:"Resume"}).click();
  await page.waitForFunction(() => window.loops.length === 3);
  await page.click("#pause");
  await page.getByRole("button", {name:"Exit race"}).click();
  await page.waitForFunction(() => window.loops.length === 4);
  const [menu,race,resume,home] = await page.evaluate(() => window.loops);
  assert.notEqual(menu.seconds, race.seconds);
  assert.equal(menu.seconds, home.seconds);
  assert.equal(race.seconds, resume.seconds);
  assert.ok(resume.offset > 0);
  await page.reload();
  await page.click("#controller");
  assert.equal(await volume.textContent(), "Music · 75%");
  assert.deepEqual(errors, []);
  console.log("PASS 18 music files, Toasty voice, menu, race, pause, resume, mute and saved volume");
} finally {
  await browser.close();
}
