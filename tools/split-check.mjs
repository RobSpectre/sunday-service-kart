// Two and four seats on one screen, a few fixed ticks per frame: one driver
// backs up while the other races, and both wear paint. Set SSK_SHOTS to a
// folder to keep pictures. Rooms are covered by check-party-online.mjs.
import assert from "node:assert/strict";
import { existsSync, mkdirSync } from "node:fs";
import { resolve } from "node:path";
import { chromium } from "playwright";
import { createServer } from "vite";

const shots = process.env.SSK_SHOTS;
if (shots) mkdirSync(shots, { recursive: true });
const server = await createServer({
  configFile: false,
  server: { host: "127.0.0.1", port: 0, hmr: false, watch: null, fs: { strict: false } },
  plugins: [{
    name: "step-by-tick",
    enforce: "pre",
    transform(source, id) {
      if (!id.endsWith("/race.js")) return;
      return source
        .replace("let dt = frameDt;", "const skip = Math.min(6, Math.max(1, window.ticks - 1)), dt = window.ticks > 0 ? skip / 60 : 0; if (dt) window.ticks -= skip;")
        .replace("      draw(frameDt);\n", "      window.racers = racers; window.clock = time; draw(dt);\n");
    },
  }],
});
await server.listen();
const browser = await chromium.launch({
  executablePath: process.env.CHROME_PATH || ["/usr/bin/google-chrome", "/usr/bin/chromium"].find(existsSync),
  args: ["--no-sandbox", "--mute-audio", "--enable-unsafe-swiftshader"],
});
try {
  const page = await browser.newPage({ viewport: { width: 1280, height: 640 }, reducedMotion: "reduce" });
  const errors = [];
  page.on("pageerror", e => errors.push(e.message));
  page.on("console", m => { if (m.type() === "error") errors.push(m.text().slice(0, 250)); });
  page.setDefaultTimeout(120000);
  await page.addInitScript(() => {
    window.pads = [];
    navigator.getGamepads = () => window.pads;
  });
  await page.goto(server.resolvedUrls.local[0]);
  await page.waitForSelector(".lineup button");
  const click = s => page.locator(s).evaluate(b => b.click());
  const run = async (ticks, name) => {
    await page.evaluate(n => { window.ticks = n; }, ticks);
    await page.waitForFunction(() => !(window.ticks > 0));
    await page.waitForTimeout(80);
    if (shots && name) await page.screenshot({ path: resolve(shots, name + ".png") });
    return page.evaluate(() => ({ clock: window.clock, karts: window.racers.map(r =>
      ({ id: r.id, d: r.d, v: r.v, lap: r.lap, reverse: !!r.reverse, backing: !!r.backing })) }));
  };
  async function setup(count) {
    await click("#splitScreen");
    await click('[data-cc="100"]');
    await page.waitForSelector("#localRace");
    await page.selectOption("#localCount", String(count));
    await page.waitForFunction(() => !document.querySelector("#localRace").disabled);
    await page.evaluate(() => { window.racers = null; window.ticks = 0; });
    await click("#localRace");
    await page.waitForFunction(n => window.racers && document.querySelectorAll(".sv-pane").length === n, count);
    let now = await run(10);
    while (now.clock < 0) now = await run(20);
  }
  const paint = () => page.evaluate(() => {
    for (const [i, r] of racers.entries()) r.stains.push({ paint: (r.id + 5) % 12, dose: .7, kart: r.kart.id,
      at: r.base.position.clone().add({ x: i % 2 ? .8 : -.8, y: 1.4, z: .4 }) });
  });

  await setup(2);
  await page.keyboard.down("KeyW");
  await page.keyboard.down("ArrowUp");
  await run(100);
  await page.keyboard.up("ArrowUp");
  await page.keyboard.down("ArrowDown");
  let now = await run(30);
  for (let i = 0; i < 60 && !now.karts[1].backing; i++) now = await run(5);
  const [ahead, back] = now.karts;
  assert.ok(back.reverse && back.backing && !ahead.backing, "Only the seat that holds its brake turns round");
  await paint();
  now = await run(50, "split-reverse");
  assert.ok(now.karts[0].d > ahead.d && now.karts[1].d < back.d);
  const seen = await page.locator(".sv-speed strong").allTextContents();
  assert.ok(seen.every(v => Number(v) > 20), seen.join());
  assert.deepEqual(now.karts.slice(0, 2).map(k => k.lap), [1, 1]);
  await page.keyboard.up("ArrowDown");
  await page.keyboard.down("ArrowUp");
  for (let i = 0; i < 60 && now.karts[1].backing; i++) now = await run(5);
  now = await run(90, "split-forward");
  assert.ok(!now.karts[1].reverse && now.karts[1].v > 20);
  await page.keyboard.up("KeyW");
  await page.keyboard.up("ArrowUp");
  await page.keyboard.press("p");
  await page.getByRole("button", { name: "Resume" }).click();
  await page.keyboard.press("Escape");
  await page.getByRole("button", { name: "Exit race" }).click();
  await page.waitForSelector("main:not([hidden])");
  assert.equal(await page.locator(".sv-deck").count(), 0);

  await page.evaluate(() => {
    window.pads = [0, 1, 2, 3].map(index => ({ id: "Test controller", mapping: "standard", connected: true, index,
      axes: [0, 0, 0, 0], buttons: Array.from({ length: 17 }, () => ({ value: 0, pressed: false })) }));
  });
  for (const count of [3, 4]) {
    await setup(count);
    await paint();
    now = await run(40, "split-" + count);
    assert.equal(now.karts.length, 12);
    assert.equal(await page.locator(".sv-board li").count(), count === 3 ? 12 : 0);
    await page.keyboard.press("Escape");
    await page.getByRole("button", { name: "Exit race" }).click();
    await page.waitForSelector("main:not([hidden])");
  }
  assert.deepEqual(errors, []);
  console.log("Split-screen reverse, paint, pause, standings and exits passed.");
} finally {
  await browser.close();
  await server.close();
}
