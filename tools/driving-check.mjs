// Drive the real page by keyboard, a few fixed ticks per frame, and check the
// pedals and the chase view. Set SSK_SHOTS to a folder to keep pictures.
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
        .replace("      draw(frameDt);\n", "      me.safeUntil = Infinity; window.kart = me; window.lens = cam; window.clock = time; draw(dt);\n")
        // Software rendering is slow. Only paint the ticks that are looked at.
        .replaceAll("renderer.render(scene, cam);", "if (!(window.ticks > 1)) renderer.render(scene, cam);");
    },
  }],
});
await server.listen();
const browser = await chromium.launch({
  executablePath: process.env.CHROME_PATH || ["/usr/bin/google-chrome", "/usr/bin/chromium"].find(existsSync),
  args: ["--no-sandbox", "--mute-audio", "--enable-unsafe-swiftshader"],
});
try {
  const page = await browser.newPage({ viewport: { width: 1120, height: 640 } });
  const errors = [];
  page.on("pageerror", e => errors.push(e.message));
  page.setDefaultTimeout(90000);
  await page.goto(server.resolvedUrls.local[0]);
  const click = s => page.locator(s).evaluate(b => b.click());
  const skip = page.getByText("Skip intro", { exact: true });
  await page.waitForSelector(".lineup button, button:has-text('Skip intro')");
  if (await skip.count()) await skip.evaluate(b => b.click());
  await page.waitForSelector(".lineup button");
  await click("#engineCC");
  await click('[data-cc="100"]');
  await click("#start");
  await page.waitForFunction(() => window.kart && document.querySelector("#race:not(.parade)"));
  const run = async (ticks, name) => {
    await page.evaluate(n => { window.ticks = n; }, ticks);
    await page.waitForFunction(() => !window.ticks);
    await page.waitForTimeout(60);
    if (shots && name) await page.screenshot({ path: resolve(shots, name + ".png") });
    return page.evaluate(() => {
      const { v, d, x, yaw, reverse, backing, slide, level, turboEnd, topSpeed } = kart;
      const ahead = lens.getWorldDirection(lens.position.clone()), f = kart.shown.ground.f;
      return { v, d, x, yaw, reverse: !!reverse, backing: !!backing, slide, level, turboEnd, topSpeed, clock: window.clock,
        facing: ahead.x * f.x + ahead.z * f.z, wrongWay: !!kart.exploring && Math.cos(kart.exploring.slant) < -.9, shown: parseInt(document.querySelector("#speed").textContent) };
    });
  };
  const hold = async (...keys) => { for (const k of keys) await page.keyboard.down(k); };
  const drop = async (...keys) => { for (const k of keys) await page.keyboard.up(k); };

  while ((await run(20)).clock < 0);
  await hold("KeyW");
  await run(30, "1-launch");
  const cruise = await run(150, "2-cruise");
  assert.ok(cruise.v > 20 && cruise.facing > .8);
  await hold("KeyA");
  await run(14, "3-steer-left");
  await drop("KeyA");
  await run(40);
  await hold("KeyD");
  await run(4);
  await hold("Space");
  const slide = await run(80, "4-slide");
  assert.equal(slide.slide, 1, "Holding the hop with the wheel turned slides");
  assert.ok(slide.level > 0 && slide.yaw > .3, JSON.stringify(slide));
  await drop("Space", "KeyD");
  const release = await run(16, "5-release");
  assert.ok(!release.slide && release.turboEnd > release.clock, "Letting go pays out a turbo");

  await drop("KeyW");
  await hold("KeyS");
  await run(24, "6-brake");
  let now = await run(20);
  for (let i = 0; i < 60 && !now.reverse; i++) now = await run(5);
  assert.ok(now.reverse, "Holding the brake reverses");
  const from = now.d;
  await run(40, "7-turning-round");
  const back = await run(170, "8-reverse");
  assert.ok(back.reverse && back.backing && back.d < from && back.facing < -.8, "The view should follow the kart backwards");
  assert.ok(back.v > cruise.v * .8 && back.shown > 40, "Backwards is as quick as forwards: " + JSON.stringify([cruise, back]));
  await hold("KeyA");
  const left = await run(20, "9-reverse-left");
  await drop("KeyA");
  // The nose points the other way, so the left of the view is positive.
  assert.ok(left.x > back.x, "Left is the left of the view");
  await drop("KeyS");
  await hold("KeyW");
  now = await run(20);
  for (let i = 0; i < 60 && now.reverse; i++) now = await run(5);
  now = await run(120, "10-forward-again");
  assert.ok(!now.backing && now.facing > .8);

  // With steering help on, slow down, hold the wheel and come right round.
  await drop("KeyW");
  await hold("KeyS");
  while (now.v > 8) now = await run(2);
  await drop("KeyS");
  await hold("KeyA");
  await run(55);
  await hold("KeyW");
  await run(60, "11-coming-round");
  await run(60);
  await drop("KeyA");
  now = await run(150, "12-the-other-way");
  assert.ok(now.wrongWay && !now.reverse && now.v > cruise.topSpeed * .8, "Turned round and up to speed: " + JSON.stringify(now));
  assert.deepEqual(errors, []);
  console.log("Browser pedals, reverse speed, slides, turning round and the view around them passed.");
} finally {
  await browser.close();
  await server.close();
}
