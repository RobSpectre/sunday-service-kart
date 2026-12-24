// Smoke-test the actual offline file. No dev server, room server or remote assets.
import { chromium } from "playwright";
import { pathToFileURL } from "node:url";
import assert from "node:assert/strict";
import { resolve } from "node:path";
import { existsSync } from "node:fs";

const chrome = process.env.CHROME_PATH ||
  ["/usr/bin/google-chrome", "/usr/bin/chromium"].find(existsSync);
const browser = await chromium.launch({
  executablePath: chrome, args: ["--enable-unsafe-swiftshader"],
});
try {
  const page = await browser.newPage({ viewport: { width: 1280, height: 720 } });
  page.setDefaultTimeout(90000);
  const errors = [];
  page.on("pageerror", error => errors.push(error.message));
  page.on("console", message => {
    if (message.type() === "error") errors.push(message.text().slice(0, 250));
  });
  page.on("request", req => {
    if (/^https?:/.test(req.url())) errors.push("Unexpected request " + req.url());
  });
  const shot = async name => {
    if (process.env.SSK_SHOTS)
      await page.screenshot({path: resolve(process.env.SSK_SHOTS, "party-" + name + ".png")});
  };
  await page.goto(pathToFileURL(resolve("Sunday Service Kart.html")).href);
  await page.waitForSelector(".lineup button");
  await page.evaluate(() => document.fonts.ready);
  assert.deepEqual(await page.locator(".lineup button").allTextContents(),
    ["Callan", "Gavin", "Brian", "Nolan"]);
  await shot("wide");
  await page.setViewportSize({ width: 390, height: 844 });
  await shot("mobile");
  await page.click("#more");
  assert.equal(await page.locator(".lineup button").count(), 6);
  await shot("six");
  await page.click("#more");
  await page.setViewportSize({ width: 960, height: 540 });
  await page.click("#mute");
  await page.keyboard.press("ArrowRight");
  await page.keyboard.press("ArrowDown");
  assert.equal(await page.locator(".lineup [aria-pressed=true]").textContent(), "Gavin");
  await page.click("#start");
  await page.waitForSelector("#race canvas:not(#map)");
  await shot("grid");
  await page.keyboard.down("f");
  await page.waitForFunction(() => parseInt(document.querySelector("#speed").textContent) > 15);
  await page.waitForFunction(() => /★ [1-9]/.test(document.querySelector("#item").textContent));
  await shot("race");
  await page.keyboard.up("f");
  await page.keyboard.press("Escape");
  await page.waitForSelector("dialog[open]");
  await shot("pause");
  await page.getByText("Exit race", {exact:true}).click();
  await page.click("#splitScreen");
  await page.waitForSelector("#localRace");
  await page.selectOption("#localCount", "4");
  assert.equal(await page.locator("#localSeats article").count(), 4);
  await page.selectOption("#localCount", "2");
  await page.selectOption('[aria-label="P1 driver"]', "9");
  await page.selectOption('[aria-label="P2 driver"]', "6");
  await shot("crew");
  await page.click("#localRace");
  await page.waitForSelector(".sv-pane");
  assert.equal(await page.locator(".sv-pane").count(), 2);
  assert.deepEqual(await page.locator(".sv-tag span").allTextContents(), ["Nolan", "Callan"]);
  await shot("split");
  assert.deepEqual(errors, []);
  console.log("Offline lineup, race, paint tags, pause and local split screen passed");
} finally {
  await browser.close();
}
