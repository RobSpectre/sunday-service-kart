import { mkdtempSync } from "node:fs";
import { circuits } from "./catalog.js";
import { chromium } from "playwright";
const b = await chromium.launch({
  executablePath: "/usr/bin/google-chrome",
  args: ["--no-sandbox", "--enable-unsafe-swiftshader"],
});
let p = await b.newPage({ viewport: { width: 1360, height: 820 } });
p.on("pageerror", console.log);
p.on("console", (m) => console.log(m.text().slice(0, 200)));
if (process.argv.includes("--stunts"))
  // The keyboard-only replay steps one frame callback at a time.
  await p.addInitScript(() =>
    Object.defineProperty(navigator, "getGamepads", { value: undefined }),
  );
await p.goto(new URL("./Sunday Service Kart.html", import.meta.url).href);
await p.keyboard.press("Escape");
if (process.argv.includes("--stunts")) {
  // Replay the first rail with a controlled frame clock to inspect the airborne poses.
  await p.setViewportSize({ width: 960, height: 600 });
  await p.keyboard.press("Enter");
  await p.keyboard.press("Enter");
  await p.evaluate(() => {
    let now = performance.now(),
      frame;
    performance.now = () => now;
    window.requestAnimationFrame = (fn) => {
      frame = fn;
      return 1;
    };
    window.tick = (ms) => frame((now += ms));
  });
  await p.keyboard.press("Enter");
  await p.waitForSelector("#loading", { state: "hidden" });
  await p.keyboard.down("w");
  let landed = false;
  const tick = async (dt = 175) => {
    const message = await p.evaluate((ms) => {
      window.tick(ms);
      return document.querySelector("#alert").textContent;
    }, dt);
    if (message === "Triple boost!") landed = true;
  };
  for (let i = 0; i <= 31; i++) {
    if (i === 22) await p.keyboard.down("d");
    if (i === 27) await p.keyboard.up("d");
    await tick();
    if (i === 0) await p.screenshot({ path: "/tmp/grid.jpg" });
    if (i === 29) await p.keyboard.press("f");
  }
  console.log(await p.locator("#alert").textContent());
  if (process.argv.includes("--capture")) {
    const dir = mkdtempSync("/tmp/kart-frames-");
    console.log(dir);
    for (let j = 0; j < 51; j++) {
      if ([2, 13, 21].includes(j)) await p.keyboard.press("Space");
      await tick(1000 / 30);
      await p.screenshot({ path: dir + "/" + j + ".jpg", quality: 92 });
    }
    console.log("Triple boost:", landed);
    await b.close();
    if (!landed) throw Error("Failed stunt replay");
    process.exit(0);
  }
  await p.keyboard.press("Space");
  await tick(175);
  await tick(175);
  await p.screenshot({ path: "/tmp/spin.jpg" });
  await p.keyboard.press("Space");
  await tick(125);
  await tick(125);
  await p.screenshot({ path: "/tmp/flip.jpg" });
  await p.keyboard.press("Space");
  await tick(125);
  await tick(125);
  await p.screenshot({ path: "/tmp/roll.jpg" });
  await tick();
  await tick();
  const landing = await p.locator("#alert").textContent();
  console.log(landing);
  await b.close();
  if (!landed) throw Error("Triple trick failed");
  process.exit(0);
}
if (process.argv.includes("--drift")) {
  await p.setViewportSize({ width: 1000, height: 650 });
  await p.keyboard.press("Enter");
  await p.locator("#drivers button").nth(2).click();
  await p.keyboard.press("Enter");
  await p.keyboard.press("Enter");
  await p.waitForSelector("#loading", { state: "hidden" });
  await p.keyboard.down("w");
  await p.waitForFunction(
    () => parseInt(document.querySelector("#speed").textContent) >= 22,
    null,
    { timeout: 90000 },
  );
  await p.keyboard.down("a");
  await p.keyboard.down("Space");
  await p.waitForFunction(
    () => document.querySelector("#charge").classList.contains("level4"),
    null,
    { timeout: 60000 },
  );
  await p.keyboard.up("a");
  await p.screenshot({ path: "/tmp/drift.jpg" });
  await p.keyboard.up("Space");
  await p.waitForFunction(
    () => document.querySelector("#charge").textContent === "Turbo",
  );
  await p.screenshot({ path: "/tmp/turbo.jpg" });
  console.log(await p.locator("#speed").textContent());
  await b.close();
  process.exit(0);
}
await p.waitForTimeout(1800);
await p.screenshot({ path: "/tmp/menu.jpg" });

await p.setViewportSize({ width: 390, height: 844 });
await p.screenshot({ path: "/tmp/small.jpg" });
await p.keyboard.press("Enter");
if (process.argv.includes("--garage")) {
  await p.setViewportSize({ width: 1360, height: 820 });
  for (let i = 0; i < 6; i++) {
    await p.locator("#drivers button").nth(i).click();
    await p.waitForTimeout(310);
    await p.screenshot({
      path: "/tmp/hero" + i + ".jpg",
      clip: { x: 650, y: 60, width: 705, height: 625 },
    });
  }
  await b.close();
  process.exit(0);
}
await p.keyboard.press("ArrowRight");
await p.waitForTimeout(400);
await p.screenshot({ path: "/tmp/sdriver.jpg" });
await p.setViewportSize({ width: 1360, height: 820 });
await p.screenshot({ path: "/tmp/dSelect.jpg" });
await p.keyboard.press("Enter");
await p.waitForTimeout(400);
await p.screenshot({ path: "/tmp/tSelect.jpg" });
await p.setViewportSize({ width: 390, height: 844 });
await p.screenshot({ path: "/tmp/stSelect.jpg" });
await p.setViewportSize({ width: 1000, height: 650 });
for (let i of process.argv.includes("--quick") ? [0] : [0, 1, 2, 3]) {
  if (i) {
    await p.setViewportSize({ width: 960, height: 600 });
    await p.locator("#drivers button").nth([1, 0, 2, 5][i]).click();
    await p.click("#start");
    await p.locator("#cups button").nth(circuits[i].cup).click();
    await p.locator("#tracks button").nth(i).click();
  }
  await p.click("#start");
  await p.waitForSelector("#loading", { state: "hidden" });
  await p.keyboard.down("ArrowUp");
  await p.waitForTimeout(i === 0 ? 5800 : 600);
  console.log(await p.locator("#hud").textContent());
  await p.screenshot({ path: "/tmp/race" + i + ".jpg" });
  if (!i) await p.setViewportSize({ width: 390, height: 844 });
  await p.waitForTimeout(600);
  if (!i) await p.screenshot({ path: "/tmp/mobileRace.jpg" });
  await p.keyboard.up("ArrowUp");
  await p.click("#pause");
  await p.getByText("Exit race").click();
}
await b.close();
