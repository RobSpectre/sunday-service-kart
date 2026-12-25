// Verify the no-server game in wide, portrait and short landscape windows.
import { chromium } from "playwright";
import { pathToFileURL } from "node:url";
import assert from "node:assert/strict";
import { resolve } from "node:path";
import { existsSync, mkdirSync } from "node:fs";

const shots = process.env.SSK_SHOTS;
if (shots) mkdirSync(shots, { recursive: true });
const browser = await chromium.launch({
  executablePath: process.env.CHROME_PATH || ["/usr/bin/google-chrome", "/usr/bin/chromium"].find(existsSync),
});
try {
  const page = await browser.newPage({ reducedMotion: "reduce", viewport: { width: 1280, height: 720 } });
  // Keep physical gamepads from moving focus during the keyboard checks.
  await page.addInitScript(() => { navigator.getGamepads = () => []; });
  const errors = [];
  page.on("pageerror", error => errors.push(error.message));
  page.on("request", req => { if (/^https?:/.test(req.url())) errors.push(req.url()); });
  const snap = async name => {
    await page.evaluate(async () => {
      await document.fonts.ready;
      await Promise.all(Array.from(document.images).filter(img=>img.src).map(img=>img.decode()));
    });
    if (shots) await page.screenshot({ path: resolve(shots, "club-" + name + ".png") });
  };
  const btn = value => page.getByRole("button", { name: value, exact: true });
  const pressed = async (selector, expected) =>
    assert.equal(await page.locator(selector).getAttribute("aria-pressed"), String(expected));
  await page.goto(pathToFileURL(resolve("Sunday Service Kart.html")).href);
  await page.waitForSelector(".lineup button");
  await snap("home");
  await pressed("#assist", true);
  // A held key should switch steering once and leave that preference saved.
  await page.focus("#assist");
  await page.keyboard.down("Enter");
  await pressed("#assist", false);
  await page.keyboard.down("Enter");
  await page.keyboard.up("Enter");
  await pressed("#assist", false);
  await page.keyboard.press("b");
  assert.equal(await page.locator("#slots button").count(), 6);
  await snap("builder");
  await page.click("#slots button");
  assert.equal(await page.locator("#slots button").first().getAttribute("data-type"), "1");
  await page.keyboard.type("332211");
  assert.match(await page.locator("#buildRecipe").textContent(), /332 – 211/);
  await page.click("#blockSwitch");
  await pressed("#blockSwitch", false);
  await page.click("#shuffle");
  await pressed("#blockSwitch", true);
  const code = await page.locator("#buildRecipe").textContent();
  await btn("Buddies").click();
  await btn("Sprout").click();
  await snap("pets");
  await page.selectOption("#buddyPreview select", "9");
  await btn("No buddy").click();
  await btn("Star book").click();
  await snap("book");
  await page.locator("#starBook button").first().click();
  assert.equal(await page.locator(".lineup button .mini-pet").count(), 3);
  await page.reload();
  await page.waitForSelector(".lineup button");
  await pressed("#assist", false);
  await page.click("#club");
  assert.equal(await page.locator("#buildRecipe").textContent(), code);
  await btn("Buddies").click();
  await pressed('#petChoices [value="2"]', true);
  await page.selectOption("#buddyPreview select", "9");
  await pressed("#noBuddy", true);
  await btn("Zip").click();
  await page.selectOption("#buddyPreview select", "6");
  await btn("Pip").click();
  await btn("Build a race").click();
  await btn("Reset blocks").click();
  await page.keyboard.press("Escape");
  await page.click("#splitScreen");
  await page.click('[data-cc="50"]');
  await page.selectOption("#localCount", "4");
  await pressed("#localSeats article:nth-child(1) .assist-switch", false);
  await pressed("#localSeats article:nth-child(2) .assist-switch", true);
  await page.click("#localSeats article:nth-child(3) .assist-switch");
  await pressed("#localSeats article:nth-child(3) .assist-switch", false);
  await pressed("#localSeats article:nth-child(2) .assist-switch", true);
  assert.equal(await page.locator("#localRace").isDisabled(), true);
  await snap("seats");
  await page.click("#turnMode");
  assert.equal(await page.locator("#localRace").isEnabled(), true);
  await pressed("#turnMode", true);
  await page.selectOption('[aria-label="P4 driver"]', "6");
  assert.equal(await page.inputValue('[aria-label="P1 driver"]'),"9");
  await page.click("#splitMode");
  assert.equal(await page.locator("#localRace").isDisabled(), true);
  await page.click("#turnMode");
  await page.click("#localRace");
  await pressed("#turnAssist", false);
  assert.equal(await page.textContent("#passPad strong"),"Nolan’s turn");
  await page.focus("#turnAssist");
  await page.keyboard.down("Enter");
  await page.keyboard.down("Enter");
  await page.keyboard.up("Enter");
  await pressed("#turnAssist", true);
  await page.click("#turnAssist");
  await pressed("#turnAssist", false);
  await snap("shared");
  await page.keyboard.press("Escape");
  await page.click("#assist");
  for (const [name, width, height] of [["portrait",390,844],["short",844,390],["small",320,568],["tablet",1024,768]]) {
    await page.setViewportSize({ width, height });
    await snap(name);
    await page.click("#club");
    await snap(name + "-builder");
    await btn("Buddies").click();
    await snap(name + "-pets");
    await page.keyboard.press("Escape");
    await page.click("#splitScreen");
    await page.click('[data-cc="50"]');
    await page.click("#splitMode");
    await page.selectOption("#localCount","2");
    await snap(name + "-split");
    await page.click("#turnMode");
    await page.selectOption("#localCount","4");
    await snap(name + "-turns");
    await page.click("#localRace");
    await snap(name + "-ready");
    await page.keyboard.press("Escape");
  }
  // Stress the same controls used by the live race with long labels. Doing
  // this here lets us resize repeatedly without allocating a new WebGL frame.
  await page.evaluate(() => {
    document.querySelector("main").hidden = true;
    document.querySelector("#race").hidden = false;
    document.querySelector("#hop").dataset.prompt = "Launch";
    document.querySelector("#item").textContent = "Paint · LT • 123 tags";
  });
  for (const [width, height] of [[320,568], [390,844], [400,320], [460,320], [480,320],
      [512,320], [521,320], [568,320], [667,375], [760,410]]) {
    await page.setViewportSize({width,height});
    const bounds = await page.locator("#touch button, #actions button").evaluateAll(buttons =>
      buttons.map(b => {
        const {left, right, top, bottom} = b.getBoundingClientRect();
        return {key: b.id || b.dataset.key, left, right, top, bottom};
      }));
    assert.equal(bounds.length,7);
    for (const key of ["ArrowUp","ArrowDown","KeyQ"])
      assert.ok(bounds.some(b => b.key === key), "Missing touch control " + key);
    for (const [i,a] of bounds.entries()) {
      assert.ok(a.left >= 0 && a.right <= width && a.bottom <= height && a.top >= 0 &&
        a.right - a.left >= 44 && a.bottom - a.top >= 44, JSON.stringify({width,height,a}));
      for (const b of bounds.slice(i+1)) {
        assert.ok(a.right <= b.left || b.right <= a.left || a.bottom <= b.top || b.bottom <= a.top,
          JSON.stringify({width,height,a,b}));
      }
    }
    if (width === 512 || width === 400) await snap("touch-" + width);
  }
  assert.deepEqual(errors, []);
  console.log("Clubhouse builder, buddies, star book, steering, split seats and saves passed.");
} finally {
  await browser.close();
}
