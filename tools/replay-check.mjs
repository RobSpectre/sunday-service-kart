// Play full laps and operate the podium with the browser's Gamepad API.
// Disconnect a live pad, then use another one to rematch and change course.
import { chromium } from "playwright";
import assert from "node:assert/strict";
import { pathToFileURL } from "node:url";
import { existsSync, mkdirSync } from "node:fs";
import { resolve } from "node:path";

const shots=process.env.SSK_SHOTS;
if(shots)mkdirSync(shots,{recursive:true});
const browser=await chromium.launch({
  executablePath:process.env.CHROME_PATH || ["/usr/bin/google-chrome","/usr/bin/chromium"].find(existsSync),
  args:["--enable-unsafe-swiftshader","--num-raster-threads=3"],
});
try {
  const page=await browser.newPage({viewport:{width:840,height:480}});
  page.setDefaultTimeout(900000);
  const errors=[];
  page.on("pageerror",e=>errors.push(e.message));
  page.on("console",m=>{if(m.type()==="error")errors.push(m.text().slice(0,200));});
  const shot=async name=>{if(shots)await page.screenshot({path:resolve(shots,name+".png")});};
  await page.addInitScript(()=>{
    const pad={index:0,connected:true,mapping:"standard",id:"Player one",axes:[0,0],
      buttons:Array.from({length:17},()=>({pressed:false,value:0}))};
    navigator.getGamepads=()=>pad.connected?[pad]:[];
    window.pad=pad;
  });
  const gas = pressed => page.evaluate(pressed => {
    pad.buttons[2] = { pressed, value: Number(pressed) };
  }, pressed);
  const press=async id=>{
    await page.evaluate(async id=>{
      const frame=()=>new Promise(requestAnimationFrame);
      const b=pad.buttons[id];
      await frame();
      b.pressed=true;b.value=1;
      await frame();await frame();
      b.pressed=false;b.value=0;
      await frame();await frame();
    },id);
  };
  await page.goto(pathToFileURL(resolve(process.env.SSK_HTML || "Sunday Service Kart.html")).href);
  await page.click("#mute");
  await page.click("#controller");
  await page.click("dialog .graphics");
  await page.click("dialog footer button");
  await page.click("#engineCC");
  await page.click('[data-cc="50"]');
  await page.click("#start");
  await page.waitForSelector("#race:not(.parade) canvas:not(#map)");
  await gas(true);
  await page.waitForFunction(()=>parseInt(document.querySelector("#speed").textContent)>12);
  await press(6);
  await page.evaluate(()=>{pad.connected=false;});
  await page.waitForSelector("#pauseAssist");
  await gas(false);
  const clock=await page.textContent("#timer");
  await page.evaluate(()=>{pad.index=2;pad.connected=true;});
  assert.equal(await page.textContent("#timer"),clock);
  await press(9);
  await page.waitForSelector("dialog[open]",{state:"hidden"});
  await gas(true);
  await page.waitForSelector("#rematch");
  await gas(false);
  const marks=await page.evaluate(()=>JSON.parse(localStorage.getItem("ssk.v2.party.race3.20.123123.50cc.pace")));
  assert.equal(marks.length,4);
  for(let i=0;i<4;i++)assert.ok(marks[i]>(marks[i-1]||0));
  console.log("First finish",marks);
  await press(1);
  await page.waitForSelector("#rematch",{state:"detached"});
  await page.waitForSelector("#race:not(.parade) canvas:not(#map)");
  await gas(true);
  await page.waitForFunction(()=>document.querySelector("#split").textContent);
  await shot("chase");
  assert.match(await page.textContent("#split"),/ahead|to best|On pace/);
  await page.waitForSelector("#nextCourse");
  await gas(false);
  assert.match(await page.textContent(".result"),/faster|to best|On pace/);
  await page.waitForTimeout(900);
  await press(15);
  assert.equal(await page.evaluate(()=>document.activeElement.id),"nextCourse");
  await shot("next");
  await page.setViewportSize({width:360,height:740});
  const buttons=await page.locator(".again button").evaluateAll(bs=>bs.map(b=>b.getBoundingClientRect().toJSON()));
  assert.ok(buttons.every(b=>b.left>=0&&b.right<=360&&b.top>=0&&b.bottom<=740));
  await shot("phone");
  await press(1);
  await page.waitForFunction(()=>document.querySelector("#race").dataset.course==="Pumpkin Parade");
  await page.waitForSelector("#race:not(.parade) canvas:not(#map)");
  assert.equal(await page.textContent("#record"),"");
  assert.equal(await page.textContent("#split"),"");
  assert.deepEqual(errors,[]);
  console.log("PASS disconnect, rematch, splits, controller navigation, narrow podium and next course");
} finally {await browser.close();}
