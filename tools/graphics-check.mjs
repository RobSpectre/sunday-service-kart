// Real offline WebGL, with device limits and failures that can be reproduced
// on CI. No race-only hooks or changes to the game's clock.
import { chromium } from "playwright";
import { existsSync } from "node:fs";
import { resolve } from "node:path";
import { pathToFileURL } from "node:url";
import assert from "node:assert/strict";

const browser = await chromium.launch({
  executablePath: process.env.CHROME_PATH || ["/usr/bin/google-chrome", "/usr/bin/chromium"].find(existsSync),
  args: ["--enable-unsafe-swiftshader", "--enable-precise-memory-info"],
});
const url = pathToFileURL(resolve(process.env.SSK_HTML || "Sunday Service Kart.html")).href;
try {
  const errors = [];
  const page = await browser.newPage({
    viewport: { width: 390, height: 844 }, deviceScaleFactor: 3, hasTouch: true,
  });
  page.setDefaultTimeout(120000);
  page.on("pageerror", error => errors.push(error.message));
  page.on("console", m => { if (m.type() === "error") errors.push(m.text().slice(0, 200)); });
  page.on("request", req => { if (/^https?:/.test(req.url())) errors.push(req.url()); });
  await page.addInitScript(() => {
    window.noGL = true;
    Object.defineProperty(navigator, "hardwareConcurrency", { value: 2 });
    Object.defineProperty(navigator, "deviceMemory", { value: 2 });
    navigator.getGamepads = () => { throw new DOMException("Gamepads blocked", "SecurityError"); };
    window.AudioContext = class { constructor() { throw new Error("No audio device"); } };
    const get = HTMLCanvasElement.prototype.getContext;
    HTMLCanvasElement.prototype.getContext = function (kind, ...rest) {
      if (kind === "webgl2" && window.noGL) return null;
      return get.call(this, kind, ...rest);
    };
  });
  await page.goto(url);
  await page.tap("#engineCC");
  await page.tap('[data-cc="50"]');
  await page.tap("#start");
  await page.getByText("Graphics unavailable").waitFor();
  await page.click("dialog footer button");
  await page.evaluate(() => { window.noGL = false; });
  await page.tap("#engineCC");
  await page.tap('[data-cc="50"]');
  await page.tap("#start");
  const canvas = page.locator("#race canvas:not(#map)");
  await canvas.waitFor();
  const pixels = () => canvas.evaluate(c => c.width * c.height);
  assert.equal(await pixels(), 390 * 844);
  await page.setViewportSize({ width: 844, height: 390 });
  await page.waitForFunction(() => document.querySelector("#race canvas:not(#map)").width === 844);
  // The flyover hides the touch controls until the starting lights.
  const pedal = page.locator('#touch [data-key="ArrowUp"]');
  await pedal.waitFor({state:"visible"});
  const gas = await pedal.boundingBox();
  await page.mouse.move(gas.x + gas.width/2, gas.y + gas.height/2);
  await page.mouse.down();
  await page.waitForFunction(() => parseInt(document.querySelector("#speed").textContent) > 40);
  await page.mouse.up();
  await canvas.evaluate(c => {
    window.loss = c.getContext("webgl2").getExtension("WEBGL_lose_context");
    window.loss.loseContext();
  });
  await page.waitForSelector("dialog[open] #displayStatus");
  const at = await page.textContent("#timer");
  const resume = page.getByRole("button", {name:"Resume"});
  assert.ok(await resume.isDisabled());
  await page.evaluate(() => window.loss.restoreContext());
  await page.waitForSelector("dialog footer button:enabled:first-child");
  assert.equal(await page.textContent("#timer"), at);
  await resume.click();
  await page.waitForFunction(t => document.querySelector("#timer").textContent !== t, at);
  await page.tap("#pause");
  await page.tap("dialog .graphics");
  assert.equal(await page.textContent("dialog .graphics"), "Graphics · Performance");
  await page.setViewportSize({ width: 2560, height: 1440 });
  await page.waitForFunction(() => document.querySelector("#race canvas:not(#map)").width === 1280);
  assert.ok(await pixels() <= 921600);
  await page.setViewportSize({ width: 640, height: 360 });
  await page.getByText("Exit race", {exact:true}).click();
  await page.reload();
  await page.evaluate(() => { window.noGL = false; });
  await page.click("#controller");
  assert.equal(await page.textContent("dialog .graphics"), "Graphics · Performance");
  await page.click("dialog footer button");
  await page.setViewportSize({width:960,height:540});
  await page.evaluate(() => {
    const pad = index => ({
      id:"Test controller", mapping:"standard", connected:true, index, axes:[0,0],
      buttons:Array.from({length:17},()=>({value:0,pressed:false})),
    });
    window.pads=[pad(0),pad(1)];
    navigator.getGamepads = () => window.pads;
  });
  await page.click("#splitScreen");
  await page.click('[data-cc="50"]');
  await page.selectOption("#localCount","4");
  await page.click("#localRace");
  await page.waitForSelector(".sv-pane");
  assert.equal(await page.locator(".sv-pane").count(),4);
  const ids=await page.locator(".sv-tag span").allTextContents();
  await page.evaluate(()=>{window.pads[0].connected=false;});
  await page.waitForSelector("#seatHints");
  assert.match(await page.textContent("#displayStatus"),/P1 pad offline/);
  assert.match(await page.textContent("#seatHints"),/P2 · Controller 2/);
  await page.evaluate(()=>{
    const replacement=window.pads[0];
    replacement.connected=true;
    replacement.index=2;
    replacement.buttons[0]={pressed:true,value:1};
  });
  await page.waitForFunction(()=>document.querySelector("#seatHints")?.textContent.includes("P1 · Controller 3"));
  await page.evaluate(()=>{window.pads[0].buttons[0]={pressed:false,value:0};});
  await resume.click();
  await page.waitForSelector("dialog[open]",{state:"hidden"});
  await page.setViewportSize({width:640,height:480});
  await page.waitForFunction(()=>document.querySelector("#race canvas:not(#map)").width===640);
  assert.deepEqual(await page.locator(".sv-tag span").allTextContents(),ids);
  await page.keyboard.press("Escape");
  await page.getByText("Exit race", {exact:true}).click();
  assert.deepEqual(errors, []);
  console.log("Offline touch, blocked audio/controllers, WebGL failure, recovery, resize, saved graphics and four-seat hotplug passed.");
} finally {
  await browser.close();
}
