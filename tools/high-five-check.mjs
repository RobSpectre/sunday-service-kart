// Watch the same arrows a driver sees, then steer with ordinary keyboard
// controls. An untouched lap and a perfect lap should have different rewards.
import assert from "node:assert/strict";
import { chromium } from "playwright";
import { pathToFileURL } from "node:url";
import { resolve } from "node:path";
import { existsSync, mkdirSync } from "node:fs";
const shots = process.env.SSK_SHOTS;
if (shots) mkdirSync(shots, {recursive:true});
const browser = await chromium.launch({
  executablePath: process.env.CHROME_PATH || ["/usr/bin/google-chrome","/usr/bin/chromium"].find(existsSync),
  args: ["--enable-unsafe-swiftshader","--num-raster-threads=3"],
});
try {
  const errors = [];
  const page = await browser.newPage({viewport:{width:960,height:540}});
  page.on("pageerror",e => errors.push(e.message));
  page.on("console",m => {if(m.type()==="error") errors.push(m.text().slice(0,240));});
  page.setDefaultTimeout(300000);
  const shot = async name => {
    if (shots) await page.screenshot({path:resolve(shots,name+".png")});
  };
  await page.goto(pathToFileURL(resolve(process.env.SSK_HTML || "Sunday Service Kart.html")).href);
  await page.click("#mute");
  await page.click("#controller");
  await page.click("dialog .graphics");
  await page.click("dialog footer button");
  await page.click("#club");
  await page.keyboard.type(process.env.SSK_CODE || "131313");
  await page.getByText("Done", {exact:true}).click();
  await page.click("#engineCC");
  await page.click('[data-cc="50"]');
  if (process.env.SSK_PUMPKIN) await page.keyboard.press("ArrowDown");
  await page.click("#start");
  const stars = page.locator("#partyStars");
  await page.waitForSelector("#race canvas:not(#map)");
  await page.keyboard.down("w");
  await page.keyboard.down("ControlLeft");
  for (let i=1;i<=3;i++) {
    await page.waitForFunction(()=>document.querySelector("#rematch") ||
      document.querySelector("#partyStars").dataset.tip?.includes("High five"));
    const tip = await stars.getAttribute("data-tip");
    assert.match(tip, /High five/);
    const direction = tip.startsWith("◀") ? "ArrowLeft" : "ArrowRight";
    await page.keyboard.down(direction);
    console.log("Turn",i,direction,await page.textContent("#timer"));
    if (shots) {
      await page.waitForFunction(start=>{
        const clock=document.querySelector("#timer").textContent.split(":").map(Number);
        const from=start.split(":").map(Number);
        return (clock[0]-from[0])*60 + clock[1]-from[1] >= .80;
      }, await page.textContent("#timer"));
      await shot("pal-"+i);
    }
    await page.waitForFunction(old=>document.querySelector("#partyStars").dataset.tip !== old,tip);
    await page.keyboard.up(direction);
    console.log("High five",i,await stars.getAttribute("data-tip"),await page.textContent("#timer"));
    if (i===3) await shot("flock");
  }
  await page.waitForSelector("#rematch",{timeout:1200000});
  await page.keyboard.up("w");
  await page.keyboard.up("ControlLeft");
  const summary = await page.textContent(".result");
  console.log(summary);
  await page.waitForTimeout(900);
  await shot("parade");
  assert.match(summary,/Duck parade! Crown earned!/);
  await page.click("#select");
  await page.reload();
  await page.click("#club");
  await page.getByText("Star book",{exact:true}).click();
  await shot("star-book");
  const id = process.env.SSK_PUMPKIN ? 21 : 20;
  assert.equal(await page.textContent('#starBook button[value="'+id+'"] em'),"3/3");
  assert.equal(await page.locator('#starBook button.crowned[value="'+id+'"]').count(),1);
  assert.deepEqual(errors,[]);
} finally { await browser.close(); }
