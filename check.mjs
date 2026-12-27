import { circuits } from "./catalog.js";
import { chromium } from "playwright";
const b = await chromium.launch({
  executablePath: "/usr/bin/google-chrome",
  args: ["--no-sandbox", "--enable-unsafe-swiftshader"],
});
let p = await b.newPage({ viewport: { width: 1360, height: 820 } });
p.on("pageerror", console.log);
p.on("console", (m) => console.log(m.text().slice(0, 200)));
await p.goto(new URL("./Sunday Service Kart.html", import.meta.url).href);
await p.keyboard.press("Escape");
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
