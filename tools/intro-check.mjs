// Run after npm run build, or set URL to a running dev server.
import assert from "node:assert/strict";
import { chromium } from "playwright";

const browser = await chromium.launch({
  executablePath: "/usr/bin/google-chrome",
  args: ["--no-sandbox", "--enable-unsafe-swiftshader"],
});
try {
  const page = await browser.newPage({ viewport: { width: 920, height: 580 } });
  const errors = [];
  page.on("pageerror", (e) => errors.push(e.message));
  page.setDefaultTimeout(90000);
  await page.addInitScript(() => {
    // Trace actual playback through the music and master faders. Ignore the
    // engine's one-second noise loop and short effects.
    const outputs = new WeakMap();
    const playing = new Set();
    window.titleCalls = [];
    const { connect, disconnect } = AudioNode.prototype;
    AudioNode.prototype.connect = function (to, ...args) {
      outputs.set(this, to);
      return connect.call(this, to, ...args);
    };
    AudioNode.prototype.disconnect = function (...args) {
      outputs.delete(this);
      return disconnect.apply(this, args);
    };
    const { start } = AudioBufferSourceNode.prototype;
    AudioBufferSourceNode.prototype.start = function (...args) {
      start.apply(this, args);
      if (!this.loop && this.buffer.duration > 2)
        window.titleCalls.push({
          scene: document.querySelector("#title").dataset.intro,
          running: this.context.state === "running",
          hasSound: this.buffer
            .getChannelData(0)
            .some((x) => Math.abs(x) > 0.1),
        });
      if (!this.loop || this.buffer.duration <= 2) return;
      if (!this.buffer.getChannelData(0).some((x) => Math.abs(x) > 0.001))
        throw new Error("Silent music buffer");
      playing.add(this);
      this.addEventListener("ended", () => playing.delete(this));
    };
    window.audibleLoops = () => {
      const tracks = [];
      for (const source of playing) {
        if (source.context.state !== "running") continue;
        let gain = 1;
        for (let n = source; n; n = outputs.get(n)) {
          if (n instanceof GainNode) gain *= n.gain.value;
          if (n === source.context.destination && gain > 0.0001)
            tracks.push(source.buffer.duration);
        }
      }
      return tracks;
    };
  });
  await page.goto(
    process.env.URL ||
      new URL("../Sunday Service Kart.html", import.meta.url).href,
  );
  await page.click("#sound");
  await page.waitForFunction(() => window.audibleLoops().length === 1);
  const intro = await page.evaluate(() => window.audibleLoops()[0]);
  const menuOnly = () =>
    page.waitForFunction((duration) => {
      const loops = window.audibleLoops();
      return loops.length === 1 && loops[0] === duration;
    }, intro);
  const silent = () =>
    page.waitForFunction(() => !window.audibleLoops().length);

  await page.fill("#effectsVolume", "0");
  await page.fill("#musicVolume", "0");
  await silent();
  await page.fill("#musicVolume", "75");
  await page.fill("#effectsVolume", "80");
  await menuOnly();
  await page.check("#muteAll");
  await silent();
  await page.uncheck("#muteAll");
  await menuOnly();
  await page.click("#listen");
  await page.waitForFunction((duration) => {
    const loops = window.audibleLoops();
    return loops.length === 1 && loops[0] !== duration;
  }, intro);
  await page.click("dialog footer button:first-child");
  await menuOnly();
  // Replay with browser audio unlocked. The spoken title should coincide
  // with the logo and leave the menu loop playing exactly once.
  await page.evaluate(() => {
    window.titleCalls.length = 0;
  });
  await page.click("#replayIntro");
  await page.waitForSelector("#title:not([data-intro]) #entry");
  await menuOnly();
  assert.deepEqual(await page.evaluate(() => window.titleCalls), [
    { scene: "card", running: true, hasSound: true },
  ]);
  assert.equal(await page.locator("#opening canvas").count(), 0);
  await page.keyboard.press("r");
  await page.keyboard.press("Escape");
  assert.ok(await page.isVisible("#enter"));
  assert.equal(await page.locator("#opening canvas").count(), 0);
  assert.equal(await page.evaluate(() => window.titleCalls.length), 1);
  await page.click("#enter");
  await page.waitForSelector('main[data-screen="driver"]');
  await menuOnly();
  await page.keyboard.press("Enter");
  await page.waitForSelector('main[data-screen="track"]');
  await menuOnly();
  await page.keyboard.press("Enter");
  await page.waitForSelector("#race canvas:not(#map)");
  await page.waitForFunction(
    (duration) => !window.audibleLoops().includes(duration),
    intro,
  );
  await page.keyboard.press("Escape");
  await page.getByRole("button", { name: "Exit race" }).click();
  await menuOnly();
  assert.deepEqual(errors, []);
  console.log(
    `Intro (${intro.toFixed(2)}s), volume, mute, preview, race handoff and return passed.`,
  );
} finally {
  await browser.close();
}
