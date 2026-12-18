// Drive the normal handlers on a controlled clock. Suppress the expensive
// software rasterizer except for checkpoints that need a real frame.
import assert from "node:assert/strict";
import { createServer } from "vite";
import { chromium } from "playwright";
const server = await createServer({
  configFile: false,
  server: { host: "127.0.0.1", port: 0, hmr: false, watch: null },
  plugins: [
    {
      name: "controlled-clock",
      enforce: "pre",
      transform(code, id) {
        if (!id.endsWith("/race.js")) return;
        return code
          .replaceAll(
            "renderer.render(scene, cam);",
            "if(window.paint) renderer.render(scene, cam);",
          )
          .replace(
            "raf = requestAnimationFrame(loop);",
            "window.stepGame = (dt) => loop(last + dt); window.racer = me;",
          );
      },
    },
  ],
});
await server.listen();
const browser = await chromium.launch({
  executablePath: "/usr/bin/google-chrome",
  args: ["--no-sandbox", "--enable-unsafe-swiftshader"],
});
try {
  const p = await browser.newPage({ viewport: { width: 1050, height: 670 } });
  p.setDefaultTimeout(45000);
  const errors = [];
  p.on("pageerror", (e) => {
    errors.push(e);
    console.error(e);
  });
  await p.goto(server.resolvedUrls.local[0]);
  const click = (sel) => p.locator(sel).evaluate((node) => node.click());
  await click("#sound");
  await p.fill("#musicVolume", "28");
  await p.fill("#effectsVolume", "83");
  await click("#listen");
  await p.waitForTimeout(300);
  await p.screenshot({ path: "/tmp/sound-check.jpg" });
  await click("#muteAll");
  await click("dialog footer button:first-child");
  await p.reload();
  await click("#sound");
  assert.equal(await p.inputValue("#musicVolume"), "28");
  assert.equal(await p.inputValue("#effectsVolume"), "83");
  assert.ok(await p.isChecked("#muteAll"));
  await click("#muteAll");
  await click("dialog footer button:first-child");
  await click("#enter");
  await click("#drivers button:nth-child(3)");
  await click("#start");
  await click("#start");
  await p.waitForFunction(() => window.stepGame);
  const advance = (ms, paint = false) =>
    p.evaluate(
      ([ms, paint]) => {
        while (ms > 100) {
          window.stepGame(100);
          ms -= 100;
        }
        window.paint = paint;
        window.stepGame(ms);
        window.paint = false;
        const { air, slide, level, chain, x, charge } = window.racer;
        return { air, slide, level, chain, x, charge };
      },
      [ms, paint],
    );
  const kb = p.keyboard;
  await kb.down("w");
  await advance(3720);
  await kb.down("Shift");
  await kb.down("d");
  const flat = await advance(100);
  assert.equal(flat.slide, 0);
  assert.equal(flat.air, 0);
  await kb.up("Shift");
  await kb.up("d");
  await kb.press("Space");
  const hop = await advance(70);
  assert.ok(hop.air && !hop.chain);
  await kb.press("x");
  assert.equal((await advance(20)).chain, 0);
  await kb.press("Space");
  assert.equal((await advance(30)).chain, 1);
  await advance(270);
  await kb.press("m");
  assert.equal(await p.textContent("#song"), "×");
  await kb.press("m");
  await kb.press("p");
  assert.equal(await p.inputValue("#musicVolume"), "28");
  await p.fill("#effectsVolume", "0");
  await p.waitForTimeout(300);
  await p.screenshot({ path: "/tmp/paused-check.jpg" });
  await click("dialog footer button:first-child");
  assert.equal(
    await p.evaluate(
      () => JSON.parse(localStorage.getItem("ssk.v2.audio")).effects,
    ),
    0,
  );
  await kb.down("w");
  await kb.down("d");
  await kb.down("Space");
  const air = await advance(240);
  assert.ok(air.air > 0 && !air.slide && !air.level);
  // A side hop during the kick boost performs a longer barrel roll.
  const landed = await advance(air.air * 1000 + 95);
  assert.equal(landed.slide, 1, JSON.stringify(landed));
  await kb.up("d");
  const drift = await advance(245);
  assert.ok(drift.level >= 1);
  await kb.up("Space");
  assert.equal((await advance(45)).slide, 0);
  assert.equal(await p.textContent("#charge"), "Turbo");
  console.log(
    "Sound levels, preview, mute, persistence, hop, trick and drift passed.",
  );
  await click("#pause");
  await click("dialog footer button:nth-child(2)");
  await p.waitForFunction(
    () => document.querySelector("#loading").hidden && window.racer.d === -15,
  );
  await kb.down("w");
  for (let i = 0; i < 68; i++) {
    await advance(100);
    if ((await p.getAttribute("#item", "data-state")) === "rolling") break;
  }
  assert.equal(await p.getAttribute("#item", "data-state"), "rolling");
  const reel = () =>
    p.locator(".reel-strip").evaluate((e) => e.style.transform);
  const a = await reel();
  await kb.press("f");
  await kb.press("e");
  await advance(260, true);
  assert.notEqual(await reel(), a);
  assert.ok(await p.isDisabled("#item"));
  await p.screenshot({ path: "/tmp/reel-check.jpg" });
  await advance(850, true);
  assert.equal(await p.getAttribute("#item", "data-state"), "ready");
  assert.ok(await p.isEnabled("#item"));
  await p.screenshot({ path: "/tmp/item-check.jpg" });
  console.log(
    "Rolling reel, lockout, and ready item passed.",
    await p.textContent("#item"),
  );
  for (let i = 0; i < 250; i++) {
    await advance(100);
    if (await p.evaluate(() => !!window.racer.reserve)) break;
  }
  await advance(1150, true);
  const queued = await p.evaluate(() => window.racer.reserve?.item);
  assert.ok(Number.isInteger(queued));
  assert.ok(await p.locator("#item .reel-reserve").isVisible());
  await p.screenshot({ path: "/tmp/spare-item-check.jpg" });
  await kb.press("e");
  await advance(50);
  assert.equal(await p.evaluate(() => window.racer.item), queued);
  assert.ok(await p.locator("#item .reel-reserve").isHidden());
  await kb.press("f");
  await advance(50);
  const after = await p.evaluate(() => [window.racer.item, window.racer.peppers]);
  assert.deepEqual(after, queued === 9 ? [9, 2] : [null, 0]);
  console.log("Second crate, drop and use passed.");
  assert.deepEqual(errors, []);
} finally {
  await browser.close();
  await server.close();
}
