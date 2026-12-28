// Smoke-test the actual offline file. No dev server, room server or remote assets.
import { chromium } from "playwright";
import { items } from "../pickups.js";
import { pathToFileURL } from "node:url";
import assert from "node:assert/strict";
import { resolve } from "node:path";
import { existsSync, mkdirSync } from "node:fs";

const chrome = process.env.CHROME_PATH ||
  ["/usr/bin/google-chrome", "/usr/bin/chromium"].find(existsSync);
if (process.env.SSK_SHOTS) mkdirSync(process.env.SSK_SHOTS,{recursive:true});
const browser = await chromium.launch({
  executablePath: chrome, args: ["--enable-unsafe-swiftshader"],
});
try {
  const page = await browser.newPage({ viewport: { width: 1280, height: 720 } });
  // Keep the two keyboard seats deterministic on a builder with live pads.
  // graphics-check exercises the four-seat gamepad and replacement paths.
  await page.addInitScript(() => { navigator.getGamepads = () => []; });
  page.setDefaultTimeout(170000);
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
      await page.screenshot({animations: "disabled", path: resolve(process.env.SSK_SHOTS, "party-" + name + ".png")});
  };
  await page.goto(pathToFileURL(resolve("Sunday Service Kart.html")).href);
  await page.waitForSelector(".lineup button");
  await page.evaluate(() => document.fonts.ready);
  assert.deepEqual(await page.locator(".lineup button").allTextContents(),
    ["Callan", "Gavin", "Brian", "Nolan", "Ada", "Zelda"]);
  assert.equal(await page.textContent("#engineCC b"), "50cc");
  await shot("wide");
  await page.click("#items");
  const guide = page.locator("#itemGuide");
  await guide.waitFor();
  assert.equal(await guide.locator("[aria-current]").count(), 0);
  await shot("guide");
  const seen = new Set();
  for (let i = 0; i < 3; i++) {
    for (const name of await guide.locator("li h3").allTextContents()) seen.add(name);
    await page.keyboard.press("ArrowRight");
  }
  assert.equal(seen.size, 18);
  assert.ok([...seen].some(name => name.startsWith("Cowbell")));
  assert.equal(await guide.locator(".guide-tabs [aria-pressed=true]").textContent(), "Blasters");
  assert.ok(await guide.locator("canvas").count() > 0);
  await shot("guide-blasters");
  await page.keyboard.press("ArrowDown");
  await page.keyboard.press("ArrowRight");
  assert.match(await guide.textContent(), /Ack-Ack/);
  await page.keyboard.press("Escape");
  await guide.waitFor({state:"detached"});
  await page.keyboard.press("i");
  await guide.getByRole("button", {name:"Collectibles"}).click();
  assert.match(await guide.textContent(), /Duck Parade/);
  await guide.getByRole("button", {name:"Close"}).click();
  await guide.waitFor({state:"detached"});
  await page.setViewportSize({ width: 390, height: 844 });
  await shot("mobile");
  await page.click("#items");
  await shot("guide-phone");
  assert.equal(await guide.evaluate(g => g.scrollWidth <= g.clientWidth), true);
  await page.keyboard.press("Escape");
  await page.click("#engineCC");
  assert.deepEqual(await page.locator(".engines b").allTextContents(), ["50cc","100cc","200cc"]);
  await page.click('[data-cc="200"]');
  assert.equal(await page.evaluate(() => JSON.parse(localStorage.getItem("ssk.v2.party.cc"))), 200);
  await page.waitForSelector("#start");
  await shot("course-phone");
  await page.keyboard.press("Escape");
  assert.equal(await page.locator(".engines :focus").getAttribute("data-cc"),"200");
  await page.keyboard.press("Escape");
  await page.click("#kartStats");
  assert.match(await page.locator(".kart-stats figcaption").textContent(), /Callan.*200cc/);
  assert.equal(await page.locator(".kart-stats strong").first().textContent(), "188 mph");
  await page.getByText("Next", {exact:true}).click();
  assert.match(await page.locator(".kart-stats figcaption").textContent(), /Gavin/);
  await shot("stats");
  await page.getByText("Back", {exact:true}).click();
  await page.keyboard.press("c");
  await page.keyboard.press("ArrowDown");
  await page.keyboard.press("Enter");
  assert.equal(await page.textContent("#engineCC b"), "50cc");
  await page.keyboard.press("Escape");
  await page.keyboard.press("Escape");
  assert.equal(await page.locator(".lineup [aria-pressed=true]").textContent(), "Callan");
  await page.click("#more");
  assert.equal(await page.locator(".lineup button").count(), 6);
  await shot("six");
  await page.click("#more");
  await page.setViewportSize({ width: 960, height: 540 });
  await page.click("#mute");
  await page.keyboard.press("ArrowRight");
  await page.keyboard.press("c");
  await shot("engines");
  await page.keyboard.press("Enter");
  await shot("course");
  assert.equal(await page.locator(".course b").textContent(), "Cloud Carnival");
  await page.keyboard.press("ArrowDown");
  assert.equal(await page.locator(".course b").textContent(), "Pumpkin Parade");
  await page.keyboard.press("ArrowDown");
  assert.equal(await page.locator(".course b").textContent(), "Monaco");
  await shot("grand-prix");
  for (let i = 0; i < 5; i++) await page.keyboard.press("ArrowDown");
  assert.equal(await page.locator(".course b").textContent(), "Sharon");
  for (let i = 0; i < 6; i++) await page.keyboard.press("ArrowUp");
  await page.keyboard.press("ArrowUp");
  assert.equal(await page.locator(".lineup [aria-pressed=true]").textContent(), "Gavin");
  await page.click("#start");
  await page.waitForSelector("#race canvas:not(#map)");
  await page.keyboard.down("w");
  await shot("grid");
  await page.waitForFunction(() => parseInt(document.querySelector("#speed").textContent) > 15);
  assert.match(await page.textContent("#hud"), /50cc/);
  await page.waitForSelector('#item[data-state="ready"]');
  assert.ok(await page.locator("#item .reel-strip i").count());
  await shot("race");
  await page.keyboard.press("Escape");
  await page.waitForSelector(".open-guide");
  const heldID = await page.getAttribute("#item", "data-item");
  assert.ok(heldID);
  await page.keyboard.press("i");
  await guide.waitFor();
  const heldCard = guide.locator("li[aria-current=true]");
  const heldName = () => heldCard.locator("h3").evaluate(h => h.firstChild.textContent.toLowerCase());
  assert.equal(await heldName(), items[heldID].toLowerCase());
  assert.equal(await heldCard.locator("strong").textContent(), "HELD");
  await shot("guide-held");
  await guide.getByRole("button", {name:"Blasters"}).click();
  assert.equal(await heldCard.count(), 0);
  await guide.getByRole("button", {name:"Race items"}).click();
  assert.equal(await heldName(), items[heldID].toLowerCase());
  await page.keyboard.press("Escape");
  await guide.waitFor({state:"detached"});
  await page.getByText("Resume", {exact:true}).click();
  await page.keyboard.press("ControlLeft");
  await page.waitForFunction(() => document.querySelector("#item").dataset.state !== "ready" ||
    document.querySelector("#item").textContent.includes("×2"));
  await page.keyboard.up("w");
  // A rail can still be under this driver when the first reel stops.
  for (let tries = 0; tries < 8; tries++) {
    await page.keyboard.press("e");
    await page.waitForFunction(() => !document.querySelector(".paint-swap").textContent.includes("Exit") ||
      document.querySelector("#alert").textContent.includes("Land first"));
    if (!(await page.textContent(".paint-swap")).includes("Exit")) break;
    await page.waitForFunction(() => !document.querySelector("#alert").textContent.includes("Land first"));
  }
  // Anything still in hand works on foot. Three peppers and a spare at most.
  for (let tries = 0; tries < 6; tries++) {
    await page.waitForFunction(() => ["ready", "walking"].includes(document.querySelector("#item").dataset.state));
    if ((await page.getAttribute("#item", "data-state")) === "walking") break;
    const held = await page.textContent("#item");
    await page.keyboard.press("ControlLeft");
    await page.waitForFunction(text => document.querySelector("#item").textContent !== text, held);
  }
  assert.match(await page.textContent("#item"), /Find a blaster/);
  await page.keyboard.press("r");
  await page.waitForFunction(() => document.querySelector("#item").dataset.state !== "walking");
  await page.keyboard.press("Escape");
  await page.waitForSelector("dialog[open]");
  const pausedAt = await page.textContent("#timer");
  await page.click(".open-guide");
  await guide.getByRole("button", {name:"Blasters"}).click();
  await guide.getByRole("button", {name:"Next page"}).click();
  await page.keyboard.press("Escape");
  assert.equal(await page.textContent("dialog h2"), "Paused");
  assert.equal(await page.textContent("#timer"), pausedAt);
  await guide.waitFor({state:"detached"});
  await page.keyboard.press("i");
  await guide.waitFor();
  await page.keyboard.press("i");
  await guide.waitFor({state:"detached"});
  assert.equal(await page.textContent("#timer"), pausedAt);
  await page.click("#pauseAssist button");
  assert.equal(await page.locator("#pauseAssist button").getAttribute("aria-pressed"), "false");
  assert.equal(await page.textContent("#timer"), pausedAt);
  await shot("pause");
  await page.getByText("Resume", {exact:true}).click();
  await page.waitForFunction(value => document.querySelector("#timer").textContent !== value, pausedAt);
  await page.keyboard.press("Escape");
  await page.waitForSelector("dialog[open]");
  assert.equal(await page.locator("#pauseAssist button").getAttribute("aria-pressed"), "false");
  await page.getByText("Exit race", {exact:true}).click();
  assert.equal(await page.locator("#assist").getAttribute("aria-pressed"), "false");
  // The last driver's partner wraps round to the first of the crew.
  await page.click('.lineup button[value="11"]');
  await page.click("#splitScreen");
  await page.click('[data-cc="100"]');
  await page.waitForSelector("#localRace");
  assert.deepEqual(await page.locator("#localSeats article select:first-of-type").evaluateAll(all => all.map(el => el.value)), ["11", "6"]);
  await page.selectOption("#localCount", "4");
  assert.equal(await page.locator("#localSeats article").count(), 4);
  await page.selectOption("#localCount", "2");
  await page.selectOption('[aria-label="P1 driver"]', "9");
  await page.selectOption('[aria-label="P2 driver"]', "6");
  assert.equal(await page.locator("#localSeats article").count(), 2);
  await shot("crew");
  await page.click("#localRace");
  await page.waitForSelector(".sv-pane");
  assert.equal(await page.locator(".sv-pane").count(), 2);
  assert.deepEqual(await page.locator(".sv-tag span").allTextContents(), ["Nolan", "Callan"]);
  await page.waitForFunction(() => [...document.querySelectorAll(".sv-rank span")].every(el => el.textContent.includes("100cc")));
  await shot("split");
  await page.click("#pause");
  await page.waitForSelector("#pauseAssist button");
  const states = () => page.locator("#pauseAssist button").evaluateAll(
    buttons => buttons.map(b => b.getAttribute("aria-pressed")));
  assert.deepEqual(await states(), ["false","true"]);
  await page.locator("#pauseAssist button").nth(1).click();
  assert.deepEqual(await states(), ["false","false"]);
  await page.locator("#pauseAssist button").first().click();
  assert.deepEqual(await states(), ["true","false"]);
  await shot("split-assist");
  assert.deepEqual(errors, []);
  console.log("Offline lineup, item roll, walking, pause and local split screen passed");
} finally {
  await browser.close();
}
