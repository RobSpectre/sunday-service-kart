// Race the real desktop game online: a relay on this computer, several
// players with virtual pads on their own virtual screens, and a comparison of
// everything they believe happened. Linux, needs xvfb-run.
//   node tools/check-desktop-online.mjs <SundayServiceKart.x86_64> <folder> [full|rough] [courses=1,3]
// Without "full" ten people on three computers race both courses to the
// finish, go back to the room and start again, and one computer leaves. With
// it a computer with four players finds two places left and brings two.
// "rough" fills the room with three families who all want the same drivers.
// Computers leave in mid-air, in a crash, on foot and on the results page,
// the host among them, and come back. One stalls, one is slow, one loses pads.
import { spawn } from "node:child_process";
import { once } from "node:events";
import { existsSync, mkdirSync, readFileSync, readdirSync, rmSync, writeFileSync } from "node:fs";
import { createServer } from "node:http";
import { resolve } from "node:path";
import { attachRooms } from "../rooms.mjs";

const [game,target,...words] = process.argv.slice(2);
if (!game || !target) throw new Error("Pass the player and a folder for the results.");
const folder = resolve(target), full = words.includes("full"), rough = words.includes("rough");
const courses = words.find(w => w.startsWith("courses="))?.slice(8) ?? (full ? "3" : "1,3");
rmSync(folder,{recursive:true,force:true});
mkdirSync(folder,{recursive:true});

const shared = ["cc=100",...full || rough ? ["people=12","rematch=900"] : ["people=10","rematch=1500"],...rough ? ["alike=1"] : [],"courses="+courses];
// Different frame rates on purpose. They must not matter.
const clients = rough ? [
  {name:"a",words:["seats=4","frames=60","seed=11","stall=0:2000","leave=0:results"]},
  {name:"b",words:["join=a","seats=4","frames=15","seed=22","unplug=0:3000","stay=0:6","leave=1:4000"]},
  {name:"c",words:["join=a","seats=4","frames=120","seed=33","leave=0:wild","stall=1:2000","unplug=1:5000"]},
] : [
  {name:"a",words:["seats=4","frames=60","seed=11"]},
  {name:"b",words:["join=a","seats=4","frames=25","seed=22"]},
  {name:"c",words:["join=a","seats=2","frames=120","seed=33",...full ? [] : ["leave=2:700"]]},
  ...full ? [{name:"d",words:["join=a","seats=4","fewer=2","frames=60","seed=44"],late:true}] : [],
];

const server = createServer((request,response) => response.writeHead(204).end());
const log = (event,detail) => console.log("Relay:",event,JSON.stringify(detail ?? ""));
const stop = attachRooms(server,{partyOnly:true,log});
server.listen(0,"127.0.0.1");
await once(server,"listening");
const address = "ws://127.0.0.1:"+server.address().port;

// Nothing may reach the speakers, the desktop or the saves of whoever runs
// this: no sound server, a virtual screen and a home folder of its own.
function start({name,words},index) {
  const home = `${folder}/home-${name}`;
  mkdirSync(home+"/run",{recursive:true,mode:0o700});
  writeFileSync(home+"/asound.conf","pcm.!default { type null }\nctl.!default { type null }\n");
  const env = {...process.env,HOME:home,XDG_CONFIG_HOME:home+"/.config",XDG_DATA_HOME:home+"/.local/share",XDG_RUNTIME_DIR:home+"/run",
    PULSE_SERVER:`unix:${home}/none`,PULSE_RUNTIME_PATH:home+"/run",PIPEWIRE_REMOTE:"none",PIPEWIRE_RUNTIME_DIR:home+"/run",
    ALSA_CONFIG_PATH:home+"/asound.conf",SDL_AUDIODRIVER:"dummy",JACK_NO_START_SERVER:"1"};
  for (const key of ["DISPLAY","WAYLAND_DISPLAY","PULSE_COOKIE","DBUS_SESSION_BUS_ADDRESS","SSK_SERVER"]) delete env[key];
  const size = process.env.SSK_SIZE ?? "1280x720", [width,height] = size.split("x");
  const child = spawn("xvfb-run",["-a","-n",String(210+index*20),"-s",`-screen 0 ${size}x24`,resolve(game),
    "-screen-fullscreen","0","-screen-width",width,"-screen-height",height,...process.env.SSK_PLAYER_ARGS?.split(" ") ?? [],
    "-logFile",`${folder}/${name}.log`,"--server",address,"--test-online",folder,"name="+name,...shared,...words],
    {env,stdio:"ignore",detached:true});
  child.done = once(child,"exit").then(([code]) => { console.log(`Computer ${name} left with ${code}`); return code; });
  return child;
}

const problems = [];
const running = [];
const end = () => { for (const child of running) try { process.kill(-child.pid,"SIGTERM"); } catch {} };
process.on("SIGINT",() => { end(); process.exit(1); });
process.on("SIGTERM",() => { end(); process.exit(1); });
const pause = ms => new Promise(go => setTimeout(go,ms));
for (const [i,client] of clients.entries()) {
  // The big family arrives when the others are in.
  if (client.late) for (let n = 0; n < 120 && !existsSync(folder+"/c-in.txt"); n++) await pause(500);
  running.push(start(client,i));
}
const codes = await Promise.race([
  Promise.all(running.map(child => child.done)),
  // One that stops early leaves the others waiting for it.
  ...running.map(child => child.done.then(async code => { if (code === 0) await new Promise(() => {}); await pause(3000); end(); return Promise.all(running.map(c => c.done)); })),
]);
stop();
server.close();
codes.forEach((code,i) => { if (code !== 0) problems.push(`Computer ${clients[i].name} stopped with ${code}`); });

for (const {name} of clients) {
  const told = existsSync(`${folder}/${name}.log`) ? readFileSync(`${folder}/${name}.log`,"utf8") : "";
  for (const line of told.split("\n")) if (line.startsWith("ONLINE")) console.log(line);
  if (existsSync(`${folder}/${name}-errors.txt`)) problems.push(`Computer ${name}: ${readFileSync(`${folder}/${name}-errors.txt`,"utf8").slice(0,1500)}`);
}

function diary(file) {
  const book = {ticks:new Map(),order:[],left:[],deeds:"",host:""};
  let page;
  for (const line of readFileSync(file,"utf8").split("\n")) {
    if (line.startsWith("TICK ")) {
      const [,tick,hash] = line.split(" ");
      book.ticks.set(+tick,page = {hash,changed:[]});
    }
    else if (line.startsWith("ORDER ")) book.order.push(line.slice(6));
    else if (line.startsWith("LEFT ")) book.left.push(line.slice(5));
    else if (line.startsWith("HOST ")) book.host = line.slice(5);
    else if (line.startsWith("DEEDS ")) book.deeds = line.slice(6);
    else if (line) page.changed.push(line);
  }
  return book;
}
const races = [...new Set(readdirSync(folder).map(f => f.match(/^\w-race-(\d+)\.txt$/)?.[1]).filter(Boolean))].sort();
if (!races.length) problems.push("Nobody raced");
for (const race of races) {
  const books = clients.filter(c => existsSync(`${folder}/${c.name}-race-${race}.txt`))
    .map(c => ({name:c.name,...diary(`${folder}/${c.name}-race-${race}.txt`)}));
  if (books.length < clients.length) problems.push(`Race ${race} has only ${books.length} computers`);
  const [first,...others] = books;
  for (const other of others) {
    let same = 0;
    for (const [tick,page] of first.ticks) {
      const twin = other.ticks.get(tick);
      if (!twin) continue;
      if (twin.hash === page.hash) { same++; continue; }
      const seen = new Set(page.changed), odd = [...page.changed.filter(l => !twin.changed.includes(l)).map(l => first.name+" "+l),
        ...twin.changed.filter(l => !seen.has(l)).map(l => other.name+" "+l)];
      problems.push(`Race ${race}: ${first.name} and ${other.name} drifted apart between ticks ${tick-60} and ${tick}\n  `+odd.slice(0,60).join("\n  "));
      break;
    }
    console.log(`Race ${race}: ${first.name} and ${other.name} agree at ${same} of ${Math.min(first.ticks.size,other.ticks.size)} checks`);
  }
  // Whoever left on the way has no result.
  const finishers = books.filter(b => b.order.length), [winner,...rest] = finishers;
  const {ticks,deeds} = winner ?? first;
  console.log(`Race ${race} at tick ${Math.max(...ticks.keys())}: ${deeds}`);
  if (!winner) continue;
  console.log("  Order: "+winner.order.map(o => o.split(" ").slice(0,2).join(" in ")).join(", "));
  for (const other of rest) {
    if (winner.order.join() !== other.order.join()) problems.push(`Race ${race}: ${winner.name} finished ${winner.order.join(" | ")}, ${other.name} ${other.order.join(" | ")}`);
    if (winner.left.join() !== other.left.join()) problems.push(`Race ${race}: ${winner.name} and ${other.name} disagree on who left`);
  }
  const hosts = finishers.map(b => b.host.split(" "));
  if (new Set(hosts.map(h => h[0])).size > 1 || hosts.filter(h => h[1] === "True").length !== 1)
    problems.push(`Race ${race} has the hosts ${finishers.map(b => b.name+" "+b.host).join(", ")}`);
  // A quiet race proves little.
  for (const deed of deeds.split(",")) if (deed.endsWith("=0") && !/swap/.test(deed)) problems.push(`Race ${race} without any ${deed.slice(0,-2)}`);
  // The computer carries on for everyone who left, from wherever they were.
  const went = winner.left.map(l => l.split(" "));
  for (const [id,deed,at,from,end,to,time] of went) {
    const pace = (to-from)/(end-at)*60;
    console.log(`  Driver ${id} left ${deed} at tick ${at}, ${from} m. The computer ${time < 0 ? "was at "+to+" m" : "finished in "+time+" s"}`);
    if (time < 0 && pace < 15) problems.push(`Race ${race}: driver ${id} left ${deed} and only made ${pace.toFixed(1)} m a second`);
  }
  if (rough && race === "0") for (const deed of ["flying","crashing","walking"])
    if (!went.some(w => w[1] === deed)) problems.push(`Nobody left the race ${deed}`);
  if (rough && !went.length) problems.push(`Nobody left race ${race}`);
}
for (const {name} of clients) rmSync(`${folder}/home-${name}`,{recursive:true,force:true});
if (problems.length) {
  console.log("FAIL\n"+problems.join("\n"));
  process.exit(1);
}
console.log("PASS desktop players agree online");
process.exit(0);
