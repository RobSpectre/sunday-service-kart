// Use a real Chromium tab and a desktop room. With --live, test the published
// web player and relay. Otherwise serve the unpacked Web.zip over loopback.
import { chromium } from "playwright";
import { spawn } from "node:child_process";
import { tmpdir } from "node:os";
import { WebSocket } from "ws";
import { createServer } from "node:http";
import { once } from "node:events";
import { createReadStream, existsSync, readFileSync, statSync, mkdtempSync, mkdirSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import assert from "node:assert/strict";
import { attachRooms } from "../rooms.mjs";
const live = process.argv.includes("--live");
const site = resolve(process.argv[2] || ".");
const server = createServer((req,res) => {
  const path = resolve(site,"." + (req.url === "/" ? "/index.html" : req.url.split("?")[0]));
  if (!path.startsWith(site+"/") || !existsSync(path) || !statSync(path).isFile()) return res.writeHead(404).end();
  const type = path.endsWith(".html") ? "text/html" : path.endsWith(".js") ? "application/javascript" : "application/octet-stream";
  res.writeHead(200,{"Content-Type":type,"Content-Length":statSync(path).size});
  createReadStream(path).pipe(res);
});
const stop = attachRooms(server,{partyOnly:true});
server.listen(0,"127.0.0.1");
await once(server,"listening");
const local = "127.0.0.1:"+server.address().port;
const address = live ? "wss://sunday-service-kart.onrender.com" : "ws://"+local;
const url = live ? "https://robspectre.github.io/sunday-service-kart/paintball/" : "http://"+local+"/";
const delay = ms => new Promise(resolve=>setTimeout(resolve,ms));
async function until(test, description, timeout=90000) {
  const end=Date.now()+timeout;
  while(!test()) {
    if(Date.now()>end) throw Error("Timed out waiting for "+description);
    await delay(100);
  }
}
const browser=await chromium.launch({executablePath:process.env.CHROME_PATH||"/usr/bin/google-chrome",
  args:["--mute-audio","--enable-unsafe-swiftshader","--disable-background-timer-throttling","--disable-renderer-backgrounding"]});
const page = await browser.newPage({viewport:{width:960,height:540}});
// Exercise keyboard input in isolation, even on hosts with physical or
// keyboard-emulated HID gamepads that the WebGL backend cannot enumerate.
if(!process.env.SSK_USE_HID)await page.addInitScript(()=>{
  navigator.getGamepads=()=>[];
  window.addEventListener("gamepadconnected",e=>e.stopImmediatePropagation(),true);
});
const battle=process.argv.includes("--battle");
let folder,board,scores,strafe=false,boost=false,native,host,code,lobby,start,loaded=false,frame=-1,ready=false,driving=false;
const errors=[];
page.on("console",m=>{
  const text=m.text();
  if(/Exception|Session ended|abort\(/.test(text))errors.push(text);
  if(m.type()!=="warning" || errors.length) console.log(m.type(),text.slice(0,360));
});
page.on("pageerror",e=>{errors.push(e.message);console.log(e.message);});
page.on("dialog",async d=>{errors.push(d.message());console.log(d.message());await d.dismiss();});
page.on("websocket",socket=>{
  console.log("Browser socket",socket.url());
  socket.on("framesent",({payload})=>{
    const m=JSON.parse(payload);
    if(m.type==="loaded") loaded=true;
    if(m.type!=="input") console.log("Client",m.type);
  });
  socket.on("framereceived",({payload})=>{
    const m=JSON.parse(payload);
    if(m.type==="lobby") lobby=m;
    if(m.type==="start")start=m;
    if(m.type==="board" && m.rows[0]===3)board=m;
    if(m.type==="results")scores=m.rows;
    if(m.type==="tick"){
      frame=m.frame;
      const i=start.grid.indexOf(lobby.localIds[0]);
      ready ||= (m.inputs[i] & (1<<14))!==0;
      driving ||= (m.inputs[i] & 1)!==0;
      strafe ||= !!(m.inputs[i]&8) && !!(m.inputs[i]>>>24);
      boost ||= !!(m.inputs[i]&(1<<16));
    }
    if(m.type==="error")errors.push(m.message);
  });
});
try {
  if(process.env.SSK_DESKTOP){
    folder=mkdtempSync(tmpdir()+"/kart-crossplay-");
    const name="host";
    console.log("Desktop logs",folder);
    const home = `${folder}/home-${name}`;
    mkdirSync(home+"/run",{recursive:true,mode:0o700});
    writeFileSync(home+"/asound.conf","pcm.!default { type null }\nctl.!default { type null }\n");
    const env = {...process.env,HOME:home,XDG_CONFIG_HOME:home+"/.config",XDG_DATA_HOME:home+"/.local/share",XDG_RUNTIME_DIR:home+"/run",
      PULSE_SERVER:`unix:${home}/none`,PULSE_RUNTIME_PATH:home+"/run",PIPEWIRE_REMOTE:"none",PIPEWIRE_RUNTIME_DIR:home+"/run",
      ALSA_CONFIG_PATH:home+"/asound.conf",SDL_AUDIODRIVER:"dummy",JACK_NO_START_SERVER:"1"};
    for (const key of ["DISPLAY","WAYLAND_DISPLAY","PULSE_COOKIE","DBUS_SESSION_BUS_ADDRESS","SSK_SERVER"]) delete env[key];
    native=spawn("xvfb-run",["-a","-s","-screen 0 960x540x24",resolve(process.env.SSK_DESKTOP),
      "-screen-fullscreen","0","-screen-width","960","-screen-height","540","-logFile",folder+"/host.log",
      "--server",address,"--test-online",folder,"name=host","seats=1","people=2","frames=30","courses=1",battle?"battle=1":"battle=0"],
      {env,stdio:"ignore",detached:true});
    const note=folder+"/host-in.txt";
    await until(()=>existsSync(note)||native.exitCode!==null,"native room");
    code=readFileSync(note,"utf8").trim();
  } else {
    host=new WebSocket(address+"/paintball-v12");
    const send=(type,params={})=>host.send(JSON.stringify({type,...params}));
    host.on("message",data=>{
      const m=JSON.parse(data);
      if(m.type==="lobby"){
        code=m.code;
        if(m.devices===2 && !m.pending)setTimeout(()=>send("start"),1200);
      }
      if(m.type==="start")send("loaded",{seed:m.seed});
    });
    await once(host,"open");
    send("create",{series:true,where:0,cc:100,arena:0,mode:Number(process.env.SSK_MODE||0),drivers:[6],vehicles:[2],layout:[]});
    await until(()=>code,"room");
  }
  await page.goto(url+"#join="+code+"&driver=11");
  await until(()=>lobby||errors.length,"browser room",155000);
  assert.deepEqual(errors,[]);
  assert.equal(lobby.devices,2);
  assert.equal(lobby.code,code);
  console.log("Shared lobby",lobby.drivers,lobby.mode);
  // Crossplay invitations now let guests select a driver and kart.
  for(let i=0;i<10 && lobby.selecting && !start;i++){
    await page.waitForTimeout(800);
    await page.keyboard.press("Enter",{delay:140});
  }
  await until(()=>frame>5||errors.length,"race start");
  assert.deepEqual(errors,[]);
  assert.ok(loaded);
  await page.keyboard.down("w");
  await until(()=>frame>32||errors.length,"preview");
  if(process.env.SSK_SHOTS)await page.screenshot({path:process.env.SSK_SHOTS+"/panorama.png"});
  if(battle) {
    await until(()=>frame>=235 || errors.length,"battle controls");
    await page.keyboard.down("d");
    await page.keyboard.down("Space");
    await page.waitForTimeout(820);
    await page.keyboard.up("Space");
    await page.keyboard.up("d");
    await until(()=>board || errors.length,"live battle scores",20000);
    assert.deepEqual(board.rows,[3,0,1,0]);
    if(process.env.SSK_SHOTS)await page.screenshot({path:process.env.SSK_SHOTS+"/battle.png"});
  }
  await until(()=>frame>520||errors.length,"race controls");
  await page.keyboard.up("w");
  assert.deepEqual(errors,[]);
  assert.ok(ready,"Browser marked its seat ready");
  assert.ok(driving,"Browser throttle reached the relay");
  if(battle){
    assert.ok(strafe && boost,"Browser sent sideways motion and held jump");
    await until(()=>scores && existsSync(folder+"/scores.txt"),"matching desktop and WebGL results",30000);
    assert.deepEqual(scores,readFileSync(folder+"/scores.txt","utf8").trim().split(",").map(Number));
    assert.equal(scores[5],10);
    assert.equal(scores[11],1);
    await page.waitForTimeout(2000);
    assert.deepEqual(errors,[]);
    if(process.env.SSK_SHOTS)await page.screenshot({path:process.env.SSK_SHOTS+"/battle-scores.png"});
    console.log("Battle scores and controls passed",scores);
  }
  console.log("Crossplay passed",frame,"ticks");
  if(!live && host && process.argv.includes("--next")){
    const {next,seed}=start;
    const rows=Array.from({length:12},(_,id)=>[id,102000+100*id,2*id,id%7,id%4,0]).flat();
    host.send(JSON.stringify({type:"finished",seed,rows,laps:Array(12).fill(34000)}));
    await page.waitForTimeout(2800);
    if(process.env.SSK_SHOTS)await page.screenshot({path:process.env.SSK_SHOTS+"/results.png"});
    await until(()=>start.seed!==seed || errors.length,"second start",20000);
    assert.deepEqual(errors,[]);
    assert.equal(start.where,next);
    console.log("Shared results and automatic next course",start.where);
  }
} finally {
  if (process.env.SSK_SHOTS) await page.screenshot({path:process.env.SSK_SHOTS+"/crossplay.png",timeout:15000}).catch(()=>{});
  host?.close();
  if(native?.pid && native.exitCode===null) process.kill(-native.pid,"SIGTERM");
  await browser.close();
  stop();
  server.close();
}
