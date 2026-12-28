// Exercise the actual standalone build across consecutive races. This
// intentionally uses the real clock, WebGL renderer, menus and local records.
import { chromium } from "playwright";
import { pathToFileURL } from "node:url";
import { existsSync, mkdirSync } from "node:fs";
import { resolve } from "node:path";
import assert from "node:assert/strict";
import { localCups, localVenues } from "../catalog.js";

const all = localCups.flatMap(cup => cup.tracks);
const ids = process.argv.length > 2 ? process.argv.slice(2).map(Number) : [...all.slice(-2), ...all.slice(0,-2)];
const shots = process.env.SSK_SHOTS;
if (shots) mkdirSync(shots, {recursive:true});
const browser = await chromium.launch({
  executablePath: process.env.CHROME_PATH || ["/usr/bin/google-chrome", "/usr/bin/chromium"].find(existsSync),
  args:["--enable-unsafe-swiftshader","--num-raster-threads=2","--enable-precise-memory-info",
    "--js-flags=--max-old-space-size=896"],
});
try {
  const page = await browser.newPage({viewport:{width:720,height:420},reducedMotion:"reduce"});
  page.setDefaultTimeout(240000);
  const errors = [];
  page.on("pageerror",e=>errors.push(e.message));
  page.on("console",m=>{if(m.type()==="error")errors.push(m.text().slice(0,250));});
  page.on("request",req=>{if(/^https?:/.test(req.url()))errors.push(req.url());});
  await page.goto(pathToFileURL(resolve(process.env.SSK_HTML || "Sunday Service Kart.html")).href);
  await page.click("#mute");
  const button=name=>page.locator("dialog[open]").getByRole("button",{name,exact:true});
  const snap=async name=>{
    if(shots)await page.screenshot({path:resolve(shots,name+".png"),animations:"disabled"});
  };
  let total=0;
  const misses=[];
  for (const [j,id] of ids.entries()) {
    assert.ok(all.includes(id),"Bad course ID "+id);
    const driver=(j+6)%12;
    const selector=`.lineup button[value="${driver}"]`;
    if(!(await page.locator(selector).count()))await page.click("#more");
    await page.click(selector);
    await page.click("#club");
    const code=["123123","321321","111111","222222","333333","213132"][j%6];
    await page.keyboard.type(code);
    const built=(await page.textContent("#buildRecipe")).replace(/[^123]/g,"");
    assert.equal(built,code);
    await button("Star book").click();
    await page.click(`#starBook button[value="${id}"]`);
    await page.click("#engineCC");
    await page.click('[data-cc="50"]');
    assert.equal(await page.textContent(".course b"),localVenues[id]);
    const name=await page.textContent(selector);
    const before=Date.now();
    console.log(new Date().toISOString(),"Start",id,localVenues[id],name,code);
    await page.click("#start");
    await page.waitForSelector("#race canvas:not(#map)");
    await page.keyboard.down("w");
    await page.waitForFunction(()=>parseInt(document.querySelector("#speed").textContent)>10);
    await page.keyboard.down("ControlLeft");
    await snap("grid-"+id);
    await page.waitForSelector("#rematch",{timeout:1500000});
    await page.keyboard.up("ControlLeft");
    await page.keyboard.up("w");
    const summary=await page.textContent(".result");
    const stars=Number(/★ (\d)\/6/.exec(summary)?.[1]);
    assert.ok(Number.isFinite(stars),summary);
    if(stars!==6)misses.push({id,name,stars,code});
    total+=stars;
    await page.waitForTimeout(1200);
    await snap("finish-"+id);
    console.log(new Date().toISOString(),"Finish",id,summary,Math.round((Date.now()-before)/1000)+"s real time");
    await page.click("#select");
    await page.waitForSelector(".lineup button");
    assert.equal(await page.textContent("#totalStars"),String(total));
    console.log("Live heap after menu", await page.evaluate(() =>
      Math.round(performance.memory.usedJSHeapSize / 1048576)), "MiB");
    assert.deepEqual(errors,[]);
  }
  await page.reload();
  await page.waitForSelector(".lineup button");
  assert.equal(await page.textContent("#totalStars"),String(total));
  await page.click("#club");
  await button("Star book").click();
  await page.setViewportSize({width:1280,height:720});
  await snap("tour-book");
  assert.equal(await page.locator("#starBook button.complete").count(),ids.length-misses.length);
  assert.deepEqual(errors,[]);
  assert.deepEqual(misses,[]);
  console.log("PASS",ids.length,"courses,",total,"stars in one browser profile");
} finally { await browser.close(); }
