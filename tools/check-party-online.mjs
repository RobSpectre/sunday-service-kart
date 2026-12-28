// Exercise the real menus in two isolated browsers. Use the loopback relay
// by default. Pass --live to exercise the downloaded file with Render.
import { once } from "node:events";
import { readFileSync, existsSync } from "node:fs";
import { createServer } from "node:http";
import { pathToFileURL } from "node:url";
import { resolve } from "node:path";
import assert from "node:assert/strict";
import { chromium } from "playwright";
import { attachRooms } from "../rooms.mjs";
import { gridSize } from "../starting-grid.js";
const file=resolve("Sunday Service Kart.html");
const page=readFileSync(file);
const server=createServer((req,res)=>{
  if(req.url!=="/"){res.writeHead(204);res.end();return;}
  res.setHeader("Content-Type","text/html; charset=utf-8");
  res.end(page);
});
const stop=attachRooms(server,{partyOnly:true});
server.listen(0,"127.0.0.1");
await once(server,"listening");
const url=process.argv.includes("--live") ? pathToFileURL(file).href :
  "http://127.0.0.1:"+server.address().port+"/";
const chrome=process.env.CHROME_PATH||["/usr/bin/google-chrome","/usr/bin/chromium"].find(existsSync);
const browser=await chromium.launch({executablePath:chrome,args:["--mute-audio","--enable-unsafe-swiftshader","--disable-background-timer-throttling","--disable-renderer-backgrounding"]});
const errors=[];
const games=[];
const peanuts=process.argv.includes("--peanuts");
try {
  for(const n of [0,1]) {
    const tab=await browser.newPage({viewport:{width:860,height:540}});
    games.push(tab);
    tab.setDefaultTimeout(115000);
    await tab.addInitScript(()=>{navigator.getGamepads=()=>[];});
    if(peanuts) await tab.addInitScript(()=>{
      window.shouts=0;
      const play=AudioBufferSourceNode.prototype.start;
      AudioBufferSourceNode.prototype.start=function(...args){
        if(!this.loop && Math.abs(this.buffer?.duration-2.24)<.05)window.shouts++;
        return play.apply(this,args);
      };
    });
    tab.on("pageerror",e=>{errors.push(e.message);console.log("Page error",e.message.slice(0,145));});
    tab.on("console",e=>{if(e.type()==="error") console.log("Page",e.text().slice(0,130));});
    await tab.goto(url);
    await tab.locator("#party-intro canvas").waitFor();
    if(process.env.SSK_SHOTS)await tab.screenshot({path:process.env.SSK_SHOTS+"/intro"+n+".jpg"});
    await tab.locator("#party-intro button").click();
    await tab.locator(".lineup button").nth(n).click();
    await tab.locator("#partyOnline").click();
  }
  const [a,b]=games;
  await a.getByText("Create room",{exact:true}).click();
  const circuit=process.argv.includes("--circuit");
  await a.getByText("Circuit",{exact:true}).waitFor();
  const title=await a.locator("dialog h2").textContent();
  assert.match(title,/^Room [0-9]{6}$/);
  await a.getByText(circuit?"Circuit":"Race",{exact:true}).click();
  await a.locator('[data-cc="200"]').click();
  if(peanuts){
    const course=a.locator(".course b");
    for(let i=0;i<22 && await course.textContent()!=="Pumpkin Parade";i++)await a.click("#next");
    assert.equal(await course.textContent(),"Pumpkin Parade");
  }
  if(circuit)await a.locator("[data-cup]").last().click();
  else await a.click("#start");
  await a.locator("dialog h2").filter({hasText:/Room \d{6}/}).waitFor();
  const code=(await a.locator("dialog h2").textContent()).slice(-6);
  await b.locator(".room-code").fill(code);
  await b.getByText("Join",{exact:true}).click();
  await a.locator(".room-grid div").nth(1).waitFor();
  await b.locator(".room-grid div").nth(1).waitFor();
  assert.match(await a.locator("dialog").innerText(),/You're the host/);
  assert.match(await b.locator("dialog").innerText(),/Callan is hosting/);
  for (const tab of games) assert.match(await tab.locator("dialog").innerText(),/200cc/);
  assert.equal(title,"Room "+code);
  await b.locator("dialog footer").getByText("Options",{exact:true}).click();
  await b.locator(".bind-keys").click();
  const gas=b.locator("#bindings section button").first();
  await gas.click();
  await b.keyboard.press("ArrowRight");
  assert.match(await b.locator("#bindings p").innerText(),/Already used/);
  await b.keyboard.press("u");
  assert.equal(await gas.textContent(),"U");
  if(process.env.SSK_SHOTS)await b.screenshot({path:process.env.SSK_SHOTS+"/bindings.png"});
  await a.getByText(circuit?"Start circuit":"Start race",{exact:true}).click();
  console.log("Both drivers joined");
  await Promise.all(games.map(async tab=>{
    await tab.waitForSelector("#race canvas:not(#map)");
    await tab.locator("#flyover").waitFor();
    if(circuit)assert.match(await tab.locator("#flyover").innerText(),/monaco/i);
    if(process.env.SSK_SHOTS && tab===b)await b.screenshot({path:process.env.SSK_SHOTS+"/flyover.png"});
    await tab.keyboard.down(tab===a?"w":"u");
  }));
  await Promise.all(games.map(tab=>tab.waitForFunction(()=>parseInt(document.querySelector("#speed").textContent)>12)));
  for (const tab of games) assert.match(await tab.textContent("#hud"),/200cc/);
  assert.equal(await b.textContent("#engineCC b"),"50cc");
  await a.keyboard.press("Escape");
  await a.getByText("Race still running").waitFor();
  await b.keyboard.down("ControlLeft");
  await a.getByText("Resume",{exact:true}).click();
  await a.keyboard.down("w");
  if(process.env.SSK_SHOTS)for(const [i,tab] of games.entries())await tab.screenshot({path:process.env.SSK_SHOTS+"/browser"+i+".jpg"});
  if(peanuts || process.argv.includes("--lap")){
    for (const lap of [2,3]) {
      await Promise.all(games.map(tab=>tab.locator("#hud").filter({hasText:"Lap "+lap+"/3"}).waitFor({timeout:240000})));
      console.log("Both drivers on lap",lap);
    }
    await Promise.all(games.map(tab=>tab.locator(".again button").first().waitFor({timeout:240000})));
    const order=await Promise.all(games.map(tab=>tab.locator(".standings > span").allTextContents()));
    assert.equal(order[0].length,gridSize);
    assert.deepEqual(order[0],order[1],"The two clients must agree on the finishing order");
    if(peanuts){
      assert.deepEqual(await Promise.all(games.map(tab=>tab.evaluate(()=>window.shouts))),[1,1]);
      console.log("PASS matching podium and one peanut warning per client");
    }
    await Promise.all(games.map(tab=>tab.locator(".next-count").waitFor({state:"detached",timeout:20000})));
    for(const tab of games)assert.ok(!await tab.locator("dialog").isVisible());
    console.log("PASS automatic next race");
  }
  assert.deepEqual(errors,[]);
  console.log("PASS browser room, host start, two live drivers, pause and resume");
} finally {
  await browser.close();
  stop();
  server.close();
}
