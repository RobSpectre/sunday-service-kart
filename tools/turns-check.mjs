// Extended real-time software-rendering check. A single keyboard handles
// all four full laps through the same offline file a family receives.
import { chromium } from "playwright";
import { pathToFileURL } from "node:url";
import assert from "node:assert/strict";
import { resolve } from "node:path";
import { existsSync, mkdirSync } from "node:fs";

const shots = process.env.SSK_SHOTS;
if (shots) mkdirSync(shots, { recursive: true });
const browser = await chromium.launch({
  executablePath: process.env.CHROME_PATH || ["/usr/bin/google-chrome", "/usr/bin/chromium"].find(existsSync),
  args:["--enable-unsafe-swiftshader","--num-raster-threads=2"],
});
try {
  const page = await browser.newPage({ viewport: { width: 800, height: 450 } });
  page.setDefaultTimeout(180000);
  const errors = [];
  page.on("pageerror", error => errors.push(error.message));
  page.on("console", message => {
    if (message.type() === "error") errors.push(message.text().slice(0, 250));
  });
  page.on("request", req => { if (/^https?:/.test(req.url())) errors.push(req.url()); });
  const snap = async name => {
    await page.evaluate(() => document.fonts.ready);
    if (shots) await page.screenshot({animations:"disabled",path: resolve(shots, "turn-" + name + ".png")});
    console.log(new Date().toISOString(), name);
  };
  const names = ["Callan", "Gavin", "Brian", "Nolan"];
  const button = name => page.locator("dialog[open]").getByRole("button", {name, exact: true});
  const enabled = async (locator, value) =>
    assert.equal(await locator.getAttribute("aria-pressed"), String(value));
  await page.goto(pathToFileURL(resolve("Sunday Service Kart.html")).href);
  await page.click("#mute");
  await page.click("#splitScreen");
  await page.click('[data-cc="50"]');
  await page.click("#turnMode");
  await page.selectOption("#localCount","4");
  await page.selectOption("#localCourse",process.env.SSK_COURSE || "20");
  assert.equal(await page.locator("#localRace").isEnabled(),true);
  assert.equal(await page.locator('#localSeats select[aria-label$="controls"]:visible').count(),0);
  await page.click("#localSeats article:nth-child(2) .assist-switch");
  await snap("setup");
  await page.click("#localRace");
  for (let i=0;i<names.length;i++) {
    const name=names[i], seat=i+1;
    await page.waitForSelector("#passPad");
    assert.equal(await page.locator("#passPad strong").textContent(), name + "’s turn");
    await enabled(page.locator("#turnAssist"), i!==1);
    await snap(name + "-ready");
    await button("Race!").click();
    await page.waitForSelector("#race canvas:not(#map)");
    await page.keyboard.down("w");
    await page.waitForFunction(() => parseInt(document.querySelector("#speed").textContent)>15);
    await snap(name + "-grid");
    if (i===1) {
      await page.keyboard.up("w");
      await page.click("#pause");
      const toggle = button("P2 steering assist");
      await enabled(toggle,false);
      await toggle.click();
      await enabled(toggle,true);
      await snap("assist");
      await button("Resume").click();
      await page.keyboard.down("w");
    }
    if (i%2===0) await page.keyboard.down("ControlLeft");
    await page.waitForSelector("#rematch",{timeout:1800000});
    await page.keyboard.up("ControlLeft");
    await page.keyboard.up("w");
    assert.equal(await page.textContent("#rematch"),i===3?"See results":"Next player");
    const summary = await page.textContent(".result");
    console.log(name,summary);
    assert.ok(summary.includes(i%2===0 ? "6/6" : "4/6"), summary);
    await page.waitForTimeout(1700);
    await snap(name+"-lap");
    assert.deepEqual(errors,[]);
    if (i === 0) {
      await page.focus("#rematch");
      await page.keyboard.down("Enter");
      await page.waitForSelector("#passPad");
      await page.keyboard.down("Enter");
      await page.keyboard.up("Enter");
      assert.equal(await page.isVisible("#passPad"), true, "Wait for the next driver to press Race");
    } else await page.click("#rematch");
  }
  await page.waitForSelector("#familyResults");
  assert.deepEqual(await page.locator(".turn-row strong").allTextContents(),names);
  assert.equal(await page.locator('[alt="Most stars"]').count(),2);
  assert.ok(await page.locator('[alt="Fastest race"]').count()>0);
  assert.ok(await page.locator('[alt="Most tags"]').count()>0);
  for (const [name,width,height] of [["desk",1280,720],["portrait",390,844],["short",844,390],["small",320,568]]) {
    await page.setViewportSize({width,height});
    await snap("results-"+name);
  }
  await button("Play again").click();
  await page.waitForSelector("#passPad");
  assert.equal(await page.locator("#passPad strong").textContent(),"Callan’s turn");
  await page.keyboard.press("Escape");
  await page.waitForSelector("main:not([hidden])");
  assert.equal(await page.textContent("#totalStars"),"6");
  await page.reload();
  await page.waitForSelector(".lineup button");
  assert.equal(await page.textContent("#totalStars"),"6");
  assert.deepEqual(errors,[]);
  console.log("All four turns, P2 assist, star awards, summary, replay and persistent team record passed.");
} finally {
  await browser.close();
}
