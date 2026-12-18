// Chrome integration test for the standard Xbox mapping. Drive an unmodified
// input poll and the real menu / race handlers on a controlled frame clock.
import assert from "node:assert/strict";
import { createServer } from "vite";
import { chromium } from "playwright";

const server = await createServer({
  configFile: false,
  server: { host: "127.0.0.1", port: 0, hmr: false, watch: null },
  plugins: [
    {
      name: "xbox-clock",
      enforce: "pre",
      transform(code, id) {
        if (id.endsWith("/gamepad.js"))
          return code.replace(
            "frame = requestAnimationFrame(poll);",
            "window.pollXbox = poll;",
          );
        if (id.endsWith("/race.js"))
          return code.replaceAll("renderer.render(scene, cam);", "").replace(
            "raf = requestAnimationFrame(loop);",
            `window.stepGame=ms=>loop(last+ms);
          window.crossFinish=()=>{me.d = 3*length;loop(last+20)};
          window.readKart=()=>{
            const {v,turn,hopping,slide,chain,level,ciders}=me;
            const f=frame(me.d,me.x,me.cut).f;
            return {v,turn,hopping,slide,chain,level,ciders,keys:[...keys],
             rear:cam.getWorldDirection(f.clone()).dot(f)<0,
             hop:hopButton.textContent,item:itemButton.textContent};
          };`,
          );
      },
    },
  ],
});
await server.listen();
let browser;
try {
  browser = await chromium.launch({
    executablePath: "/usr/bin/google-chrome",
    args: ["--no-sandbox", "--enable-unsafe-swiftshader"],
  });
  const p = await browser.newPage({
    viewport: { width: 960, height: 620 },
    reducedMotion: "reduce",
  });
  p.setDefaultTimeout(45000);
  const errors = [];
  p.on("pageerror", (e) => {
    errors.push(e);
    console.error(e);
  });
  await p.addInitScript(() => {
    const pad = {
      id: "Xbox Wireless Controller",
      mapping: "standard",
      index: 1,
      connected: true,
      axes: [0, 0, 0, 0],
      buttons: Array.from({ length: 17 }, () => ({ pressed: false, value: 0 })),
    };
    Object.defineProperty(navigator, "getGamepads", {
      value: () => [null, pad.connected ? pad : null],
    });
    let now = 0;
    window.pushXbox = ({ buttons, x, y, ms, connected }) => {
      pad.connected = connected;
      pad.axes[0] = x;
      pad.axes[1] = y;
      pad.buttons.forEach((b, i) => {
        b.value = buttons.includes(i) ? 1 : 0;
        b.pressed = b.value > 0;
      });
      window.pollXbox((now += 16));
      if (!window.stepGame || document.querySelector("#race").hidden) return;
      while (ms > 100) {
        window.stepGame(100);
        ms -= 100;
      }
      window.stepGame(ms);
      return window.readKart();
    };
  });
  await p.goto(server.resolvedUrls.local[0]);
  const frame = (buttons = [], ms = 0, x = 0, connected = true, y = 0) =>
    p.evaluate((data) => window.pushXbox(data), {
      buttons,
      x,
      y,
      ms,
      connected,
    });
  const tap = async (key) => {
    await frame([key]);
    await frame();
  };
  const nudge = async (x, y = 0) => {
    await frame([], 0, x, true, y);
    await frame();
  };
  const focus = async (selector) =>
    assert.ok(await p.locator(selector + ":focus").isVisible(), selector);
  const prompt = (selector) =>
    p
      .locator(selector)
      .evaluate((button) => getComputedStyle(button, "::before").content);
  const entry = async (selector) => {
    await focus(selector);
    assert.equal(await prompt(selector), '"B"');
    const outlined = await p.locator(selector).evaluate((button) => {
      const style = getComputedStyle(button);
      return (
        style.outlineStyle !== "none" && parseFloat(style.outlineWidth) > 0
      );
    });
    assert.ok(outlined, selector + " must be highlighted after pointer use");
  };
  const selected = async (group, text) => {
    const button = p.locator(group + ' button[aria-pressed="true"]');
    assert.ok(await button.isVisible(), group + " should show a selection");
    assert.ok((await button.textContent()).includes(text), text);
  };
  const screen = () => p.getAttribute("main", "data-screen");
  const A = 0,
    B = 1,
    X = 2,
    Y = 3,
    LB = 4,
    RB = 5,
    LT = 6,
    RT = 7,
    menu = 9,
    left = 14,
    right = 15;
  await frame();
  // A real pointer click suppresses the browser's keyboard focus indicator.
  // Stick navigation still needs a visible highlight and the correct B target.
  await p.click("#controller");
  await tap(A);
  await nudge(0.4);
  await entry("#online");
  await tap(B);
  assert.ok(await p.locator("#create").isVisible());
  await tap(A);
  await nudge(-0.4);
  await entry("#enter");
  await nudge(0, 0.4);
  await entry("#online");
  await nudge(0, -0.4);
  await entry("#enter");
  await tap(Y);
  assert.equal(await p.inputValue("#padLayout"), "position");
  await focus("#padLayout");
  await nudge(0.4);
  assert.equal(await p.inputValue("#padLayout"), "letters");
  await nudge(-0.4);
  assert.equal(await p.inputValue("#padLayout"), "position");
  await nudge(0, 0.4);
  await focus("dialog footer button");
  await nudge(0, -0.4);
  await focus("#padLayout");
  for (const expected of ["letters", "classic", "position"]) {
    await tap(right);
    assert.equal(await p.inputValue("#padLayout"), expected);
  }
  await tap(A);
  assert.equal(await p.locator("dialog").isVisible(), false);
  await tap(B);
  assert.equal(await screen(), "driver");
  assert.equal(await prompt("#back"), '"A"');
  assert.equal(await prompt("#start"), '"B"');
  await nudge(0.4);
  await selected("#drivers", "Keegan");
  await nudge(0, 0.4);
  await selected("#drivers", "Brock");
  await nudge(0, -0.4);
  await selected("#drivers", "Keegan");
  await nudge(-0.4);
  await selected("#drivers", "Traffas");
  await tap(right);
  assert.equal(
    await p.getAttribute("#drivers button:nth-child(2)", "aria-pressed"),
    "true",
  );
  await tap(left);
  // Time trial supplies three known items with no rival collisions.
  await tap(LB);
  assert.equal(
    await p.getAttribute("#modes button:nth-child(3)", "aria-pressed"),
    "true",
  );
  await tap(B);
  assert.equal(await screen(), "track");
  await nudge(0.4);
  await selected("#cups", "Air Capitol");
  await selected("#tracks", "Old Town");
  await nudge(0, 0.4);
  await selected("#tracks", "Riverwalk");
  await nudge(0, -0.4);
  await selected("#tracks", "Old Town");
  await nudge(-0.4);
  await selected("#cups", "Barber County");
  await selected("#tracks", "Sharon");
  await tap(A);
  assert.equal(await screen(), "driver");
  await tap(B);
  await tap(B);
  await p.waitForFunction(
    () => window.stepGame && document.querySelector("#loading").hidden,
  );
  console.log(
    "Xbox stick highlight, B select, A back, layouts, drivers, cups, courses and D-pad passed.",
  );
  const launch = await frame([B], 3780);
  assert.ok(launch.v > 7, JSON.stringify(launch));
  assert.match(launch.hop, /RB/);
  assert.match(launch.item, /LT/);
  assert.equal(launch.ciders, 3);
  const brake = await frame([A], 100);
  assert.ok(brake.v < launch.v);
  const gas = await frame([X], 250);
  assert.ok(gas.v > brake.v);
  assert.equal((await frame([B], 60, 0.1)).turn, 0);
  const partial = await frame([B], 110, 0.52);
  assert.ok(
    partial.turn > 0.25 && partial.turn < 0.65,
    JSON.stringify(partial),
  );
  const full = await frame([B, right], 130);
  assert.ok(full.turn > 0.85);
  const hop = await frame([B, RB], 200, 1);
  assert.ok(hop.hopping && !hop.slide);
  const drift = await frame([B, RB], 390, 1);
  assert.ok(drift.slide === 1 && drift.level > 0, JSON.stringify(drift));
  assert.equal((await frame([B], 60)).slide, 0);
  assert.equal(await p.textContent("#charge"), "Turbo");
  const jump = await frame([RT], 70);
  assert.ok(jump.hopping && !jump.chain, JSON.stringify(jump));
  await frame([], 20);
  assert.equal((await frame([RT], 20)).chain, 1);
  await frame([], 380);
  assert.equal((await frame([LB], 50)).ciders, 2);
  assert.equal((await frame([LB], 50)).ciders, 2);
  await frame();
  assert.equal((await frame([LT], 50)).ciders, 1);
  assert.equal((await frame([Y], 140)).rear, true);
  assert.equal((await frame([], 140)).rear, false);
  assert.equal((await frame([12, B], 140)).rear, true);
  assert.equal((await frame([B], 140)).rear, false);
  console.log(
    "B/X throttle, A brake, analog and D-pad steering, jump, drift, trick, items and rear view passed.",
  );
  await tap(menu);
  assert.ok(await p.locator("dialog").isVisible());
  await focus("dialog footer button:first-child");
  await nudge(0.4);
  await focus("dialog footer button:nth-child(2)");
  await nudge(-0.4);
  await focus("dialog footer button:first-child");
  await nudge(0, -0.4);
  await focus("#steerAssist");
  await nudge(0, 0.4);
  await focus("dialog footer button:first-child");
  await tap(B);
  assert.equal(await p.locator("dialog").isVisible(), false);
  await tap(menu);
  await nudge(0.4);
  await focus("dialog footer button:nth-child(2)");
  await tap(A);
  assert.equal(await p.locator("dialog").isVisible(), false);
  const held = await frame([B], 70);
  assert.ok(held.keys.includes("ArrowUp"));
  const unplugged = await frame([], 60, 0, false);
  assert.ok(!unplugged.keys.includes("ArrowUp"));
  assert.match(unplugged.hop, /Space/);
  await p.keyboard.down("w");
  assert.ok((await frame([], 60, 0, false)).keys.includes("KeyW"));
  await p.keyboard.up("w");
  await p.evaluate(() => window.crossFinish());
  await p.waitForSelector("#rematch");
  await nudge(0.4);
  await focus("#select");
  await nudge(-0.4);
  await focus("#rematch");
  await nudge(0, 0.4);
  await tap(B);
  assert.ok(
    await p.locator("#race").isHidden(),
    "B should open selected setup",
  );
  assert.deepEqual(errors, []);
  console.log(
    "Pause, resume, controller removal, keyboard fallback and finish menu passed.",
  );
} finally {
  await browser?.close();
  await server.close();
}
