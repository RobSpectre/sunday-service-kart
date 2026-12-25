import assert from "node:assert/strict";
import { once } from "node:events";
import { createServer } from "node:http";
import { WebSocket } from "ws";
import { attachRooms } from "./rooms.mjs";

const server = createServer();
const shutdown = attachRooms(server,{exclusive:true,loadingTimeout:1500});
server.listen(0,"127.0.0.1");
await once(server,"listening");
const sockets = [];
const desktop = "/paintball-v1", web = "/paintball-web-v1";
async function open(path = desktop, origin) {
  const socket = new WebSocket("ws://127.0.0.1:"+server.address().port+path,{origin});
  await once(socket,"open");
  sockets.push(socket);
  const queue = [];
  socket.on("message", data => queue.push(JSON.parse(data)));
  return {
    send(type,data={}) {socket.send(JSON.stringify({type,...data}));},
    close(){socket.close();},
    async read(type) {
      const end = Date.now()+3000;
      while(Date.now()<end) {
        if (!queue.length) await new Promise(r=>setTimeout(r,4));
        const m=queue.shift();
        if(m?.type===type) return m;
      }
      throw Error("Missing "+type);
    }
  };
}
const spec={drivers:[6,7],vehicles:[24,8],where:20,layout:[2,1,0,0,1,2]};
try {
  await assert.rejects(open(web,"https://other.example"),/403/);
  await assert.rejects(open(desktop,"null"),/403/);
  await assert.rejects(open("/race","null"),/403/);
  const bad=await open();
  bad.send("create",{...spec,where:22});
  await bad.read("error");
  const host=await open();
  host.send("create",spec);
  const {code}=await host.read("lobby");
  assert.match(code,/^\d{6}$/);
  for (const other of [await open(web,"null"),await open("/race-v21")]) {
    other.send("join",{code,drivers:[0],vehicles:[0]});
    await other.read("error");
  }
  const b=await open();
  b.send("join",{...spec,code,drivers:[6,8]});
  assert.deepEqual((await b.read("lobby")).localIds,[9,8]);
  assert.equal((await host.read("lobby")).devices,2);
  b.send("course",{where:5});
  b.send("start");
  host.send("course",{where:21});
  assert.equal((await b.read("lobby")).where,21);
  await host.read("lobby");
  host.send("start");
  const a=await host.read("start"), j=await b.read("start");
  assert.equal(a.seed,j.seed);
  assert.deepEqual(a.grid,[6,7,9,8]);
  assert.deepEqual(a.layout,spec.layout);
  assert.equal(a.where,21);
  host.send("loaded"); b.send("loaded");
  assert.deepEqual(await host.read("tick"),await b.read("tick"));
  host.send("input",{inputs:[-1,100]});
  b.send("input",{inputs:[(1<<23)|2048,1024]});
  b.send("input",{inputs:[(1<<23)|2048,0]});
  let frame;
  do {
    frame=await host.read("tick");
    assert.deepEqual(frame,await b.read("tick"));
  } while(!frame.inputs[2] && frame.frame<10);
  assert.deepEqual(frame.inputs,[0,0,(1<<23)|2048,1024]);
  assert.deepEqual((await host.read("tick")).inputs,[0,0,(1<<23)|2048,0]);
  host.send("back"); b.send("back");
  assert.equal((await b.read("lobby")).code,code);
  host.send("start");
  await b.read("start");
  host.close();
  assert.equal((await b.read("lobby")).host,true);
  // A split-screen host's passengers must never become the next host.
  // Disconnect in each phase, including a rematch with one client waiting.
  for (const path of ["/paintball-v2","/paintball-web-v2","/paintball-v3","/paintball-web-v3","/paintball-v4","/paintball-web-v4"]) {
    const classes=!path.endsWith("-v2");
    const connect=()=>open(path,path.includes("web")?"null":undefined);
    const creator=await connect();
    creator.send("create",{...spec,cc:100});
    const first=await creator.read("lobby");
    assert.ok(first.host);
    assert.equal(first.cc,classes ? 100 : undefined);
    const seat=async id=>{
      const p=await connect();
      p.send("join",{code:first.code,drivers:[id],vehicles:[id]});
      assert.equal((await p.read("lobby")).host,false);
      return p;
    };
    const old=await open(path.replace(/v(\d)$/,(_,v)=>"v"+(Number(v)-1)),path.includes("web")?"null":undefined);
    old.send("join",{code:first.code,drivers:[1],vehicles:[2]});
    await old.read("error");
    const next=await seat(3);
    creator.close();
    const promoted=await next.read("lobby");
    assert.equal(promoted.host,true);
    assert.equal(promoted.hostId,3);
    assert.equal(promoted.cc,first.cc);
    const last=await seat(4);
    const guest=await seat(5);
    await last.read("lobby");
    next.send("course",{where:9,cc:200});
    const picked=await last.read("lobby");
    assert.equal(picked.where,9);
    assert.equal(picked.cc,classes ? 200 : undefined);
    await guest.read("lobby");
    next.send("start");
    await last.read("start");
    assert.equal((await guest.read("start")).cc,picked.cc);
    next.close();
    assert.equal((await last.read("lobby")).host,true);
    assert.equal((await guest.read("lobby")).hostId,4);
    last.send("start");
    await Promise.all([last.read("start"),guest.read("start")]);
    last.send("loaded"); guest.send("loaded");
    await guest.read("tick");
    const angle=127<<24;
    guest.send("input",{inputs:[angle]});
    let aimed;
    do { aimed=await guest.read("tick"); } while (aimed.inputs[1]!==angle && aimed.frame<60);
    assert.equal(aimed.inputs[1],angle);
    assert.equal((await guest.read("tick")).inputs[1],angle);
    last.close();
    assert.deepEqual(await guest.read("host"),{type:"host",host:true,hostId:5});
    assert.deepEqual((await guest.read("tick")).inputs,[-1,angle]);
    guest.send("back");
    const rematch=await guest.read("lobby");
    assert.equal(rematch.host,true);
    assert.equal(rematch.cc,picked.cc);
    const returning=await seat(2);
    guest.send("start");
    await Promise.all([guest.read("start"),returning.read("start")]);
    guest.send("loaded"); returning.send("loaded");
    await returning.read("tick");
    returning.send("back");
    guest.close();
    assert.equal((await returning.read("lobby")).host,true);
    returning.send("start");
    assert.deepEqual((await returning.read("start")).grid,[2]);
    returning.close();
  }
  for (const path of ["/paintball-v3","/paintball-web-v3","/paintball-v4","/paintball-web-v4"]) {
    const master=await open(path), peer=await open(path);
    master.send("create",{...spec,cc:"200"});
    const lobby=await master.read("lobby");
    assert.equal(lobby.cc,50);
    peer.send("join",{...spec,code:lobby.code,cc:200});
    assert.equal((await peer.read("lobby")).cc,50);
    await master.read("lobby");
    peer.send("course",{where:2,cc:100});
    master.send("course",{where:4,cc:999});
    assert.equal((await peer.read("lobby")).cc,50);
    master.send("start");
    assert.equal((await peer.read("start")).cc,50);
    master.close(); peer.close();
  }
  await assert.rejects(open("/paintball-v3","null"),/403/);
  await assert.rejects(open("/paintball-web-v3","https://other.example"),/403/);
  await assert.rejects(open("/paintball-v4","null"),/403/);
  await assert.rejects(open("/paintball-web-v4","https://other.example"),/403/);
  console.log("PASS synced 50/100/200cc, host-only choices, class retention and v3/v4 isolation");
  await assert.rejects(open("/paintball-v2","null"),/403/);
  await assert.rejects(open("/paintball-web-v2","https://other.example"),/403/);
  console.log("PASS v2 host succession, private routes, held aim, CPU handoff, solo rematch");
  console.log("PASS Paintball room isolation, seats, host, course, grid, input ordering, rematch and cancelled loading");
} finally {
  for(const s of sockets) s.close();
  shutdown();server.close();
}
