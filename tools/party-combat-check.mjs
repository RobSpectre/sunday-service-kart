// Runs source modules on a controlled clock, without building the offline file.
import assert from "node:assert/strict";
import { existsSync } from "node:fs";
import { createServer } from "vite";
import { chromium } from "playwright";
const server = await createServer({
  configFile: false,
  optimizeDeps: { entries: ["index.html"] },
  server: { host: "127.0.0.1", port: 0, hmr: false, watch: null },
  plugins: [{
    name: "party-test-clock", enforce: "pre",
    transform(code, id) {
      if (id.endsWith("/race.js")) return code
        .replaceAll("renderer.render(scene, cam);", "if (window.showFrame) renderer.render(scene, cam);")
        .replaceAll("raf = requestAnimationFrame(loop);",
          "window.tick = ms => loop(last + ms); window.racers = racers; window.course = route;");
    },
  }],
});
await server.listen();
let browser;
try {
  browser = await chromium.launch({
    executablePath: process.env.CHROME_PATH || ["/usr/bin/google-chrome", "/usr/bin/chromium"].find(existsSync),
    args: ["--mute-audio","--enable-unsafe-swiftshader"],
  });
  const page = await browser.newPage({ viewport: { width: 960, height: 540 }, reducedMotion: "reduce" });
  const errors = [];
  page.on("pageerror", e => { errors.push(e.message); console.error(e.message); });
  await page.addInitScript(() => {
    window.pad = { connected: true, index: 0, mapping: "standard", axes: [0,0,0,0],
      buttons: Array.from({length: 17}, () => ({ pressed: false, value: 0 })) };
    navigator.getGamepads = () => [window.pad];
  });
  await page.goto(server.resolvedUrls.local[0], {waitUntil: "domcontentloaded", timeout: 90000});
  await page.click("#mute");
  await page.click("#engineCC");
  await page.click('[data-cc="50"]');
  await page.click("#start");
  await page.waitForFunction(() => window.tick);
  async function run(ms, shot) {
    await page.evaluate(([ms, render]) => {
      while (ms > 100) { window.tick(100); ms -= 100; }
      window.showFrame = render;
      window.tick(ms);
      window.showFrame = false;
    }, [ms, !!(shot && process.env.SSK_SHOTS)]);
    if (shot && process.env.SSK_SHOTS)
      await page.screenshot({path: process.env.SSK_SHOTS + "/" + shot + ".png"});
  }
  const previewFrames = await page.evaluate(async () => (await import("/race.js")).previewFrames);
  await page.keyboard.down("w");
  await run(previewFrames * 1000 / 60 + 3100);
  assert.ok(await page.evaluate(() => window.racers[0].v > 0 && window.racers[0].launch == null),
    "Holding through all three lights gives an ordinary start");
  await page.evaluate(() => {
    const r = window.racers[0];
    r.d = window.course.pads.find(p => p.type === "crate").d - .01;
    r.x = 0;
    r.v = 22;
  });
  await run(1200, "reel");
  assert.equal(await page.getAttribute("#item", "data-state"), "ready");
  await page.evaluate(() => Object.assign(window.racers[0], { item: 9, peppers: 3 }));
  await run(20);
  assert.match(await page.textContent("#item"), /Fire peppers ×3/);
  await page.keyboard.down("ControlLeft");
  await run(450);
  await page.keyboard.up("ControlLeft");
  await page.keyboard.up("w");
  assert.match(await page.textContent("#item"), /×2/);
  const stand = await page.evaluate(async () => {
    const {pickupRows} = await import("/roadside-pickups.js");
    const {d, x} = pickupRows(window.course).blasters[0];
    Object.assign(window.racers[0], {
      d, x: 7 * Math.sign(x), air: 0, ramp: null, rail: null, v: 0, height: 0, boost: 0,
    });
    return {d, x};
  });
  await page.keyboard.press("e");
  await run(50, "stand");
  const side = stand.x > 0 ? "d" : "a";
  await page.keyboard.down(side);
  await run((Math.abs(stand.x) - 4.5) * 1000 / 9);
  await page.keyboard.up(side);
  assert.match(await page.textContent("#item"), /Paint/);
  await page.mouse.move(710, 345);
  await page.mouse.down();
  await page.keyboard.down("s");
  await run(150, "paint");
  await page.keyboard.up("s");
  await page.mouse.up();
  const mouse = await page.evaluate(() => {
    const r = window.racers[0];
    return [r.d, r.aim, r.paintReady, r.x];
  });
  assert.ok(mouse[0] < stand.d && Math.sin(mouse[1]) > .9 && mouse[2] > 0, JSON.stringify(mouse));
  await page.evaluate(() => { window.pad.axes = [-1, 0, 0, 1]; });
  await page.evaluate(() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve))));
  await run(200);
  const stick = await page.evaluate(() => [window.racers[0].aim, window.racers[0].x]);
  assert.ok(Math.cos(stick[0]) < -.99 && stick[1] < mouse[3], JSON.stringify(stick));
  await page.evaluate(async () => {
    window.pad.axes = [0,0,0,0];
    const { splash, resetKart } = await import("/kart-party.js");
    const r = window.racers[0];
    resetKart(r, 2.8);
    splash(r, { driver: 100, kart: 20 }, 2.8);
    const cpu = window.racers[1];
    cpu.shield = 0;
    splash(cpu, { driver: 20, kart: 100 }, 2.8);
  });
  await run(800, "tumble");
  assert.ok(await page.evaluate(() => window.racers[0].height > 2));
  await run(1400, "return");
  // A driver who lands beside the kart is already back in it.
  assert.ok(await page.evaluate(() => {
    const r = window.racers[1];
    return r.returning ? r.walking : r.kartNote === "Hop in!";
  }));
  await page.keyboard.press("r");
  await run(100);
  assert.match(await page.textContent("#item"), /Run back/);
  await run(1400);
  assert.ok(await page.evaluate(() => !window.racers[1].onFoot && window.racers[1].v > 0));
  assert.deepEqual(errors, []);
  console.log("Chrome passed item use, blaster collection, independent mouse and pad aim, ejection and landing.");
} finally {
  await browser?.close();
  await server.close();
}
