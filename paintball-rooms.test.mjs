import assert from "node:assert/strict";
import { once } from "node:events";
import { createServer } from "node:http";
import { WebSocket } from "ws";
import { attachRooms } from "./rooms.mjs";
import { partyRoutes } from "./paintball-rooms.mjs";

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
    async read(type,wait=3000) {
      const end = Date.now()+wait;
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
  const pages = "https://robspectre.github.io";
  const crossplay = "/paintball-web-v11";
  for (const origin of [undefined, "null", "https://other.example", pages+".example"])
    await assert.rejects(open(crossplay,origin), /403/);
  await assert.rejects(open("/paintball-v11",pages), /403/);
  const host11 = await open("/paintball-v11");
  host11.send("create",{...spec,mode:4,arena:3,layout:[]});
  const mixed = await host11.read("lobby");
  const legacy = await open("/paintball-web-v6","null");
  legacy.send("join",{...spec,code:mixed.code});
  await legacy.read("error");
  const guest11 = await open(crossplay,pages);
  guest11.send("join",{...spec,code:mixed.code});
  const seats = await guest11.read("lobby");
  assert.deepEqual(seats.localIds,[8,9]);
  assert.deepEqual((await host11.read("lobby")).drivers,seats.drivers);
  host11.send("start");
  const desktopStart = await host11.read("start"), browserStart = await guest11.read("start");
  assert.equal(browserStart.seed,desktopStart.seed);
  assert.equal(browserStart.mode,4);
  assert.equal(browserStart.arena,3);
  assert.deepEqual(browserStart.grid,desktopStart.grid);
  for (const peer of [guest11,host11]) peer.send("loaded",{seed:browserStart.seed});
  assert.deepEqual(await guest11.read("tick"),await host11.read("tick"));
  guest11.send("input",{inputs:[2048,32]});
  let guestFrame;
  do { guestFrame=await host11.read("tick"); } while (!guestFrame.inputs[2] && guestFrame.frame<30);
  assert.deepEqual(guestFrame.inputs.slice(2,4),[2048,32]);
  assert.deepEqual((await host11.read("tick")).inputs.slice(2,4),[2048,0]);
  host11.close();
  assert.equal((await guest11.read("host")).host,true);
  guest11.close();
  const invalid = await open("/paintball-v10");
  invalid.send("create",{...spec,mode:3,arena:4,layout:[]});
  await invalid.read("error");
  const previous = await open("/paintball-v10");
  previous.send("create",{...spec,mode:4,arena:2,layout:[]});
  await previous.read("error");
  const latest = await open("/paintball-v11");
  latest.send("create",{...spec,mode:5,arena:0,layout:[]});
  await latest.read("error");
  for (const version of [9,10,11]) for (let mode=0; mode<=(version===11 ? 4 : 3); mode++) {
    const leader=await open("/paintball-v"+version);
    leader.send("create",{...spec,mode,arena:0,layout:[]});
    const room=await leader.read("lobby");
    const old=await open("/paintball-v"+(version-1));
    old.send("join",{...spec,code:room.code});
    await old.read("error");
    const friend=await open("/paintball-v"+version);
    friend.send("join",{...spec,code:room.code});
    assert.equal((await friend.read("lobby")).mode,mode);
    leader.send("course",{where:0,arena:3,cc:100});
    assert.equal((await friend.read("lobby")).arena,3);
    leader.send("start");
    for (const client of [leader,friend]) {
      const start=await client.read("start");
      assert.equal(start.mode,mode);
      assert.equal(start.arena,3);
      client.send("loaded",{seed:start.seed});
    }
    await friend.read("tick");
    const tap = mode===4 ? (128|32)<<5 : 1<<13;
    leader.send("input",{inputs:[tap|(64<<5),0]});
    let tick;
    do { tick=await friend.read("tick"); } while (!tick.inputs[0] && tick.frame<30);
    assert.equal(tick.inputs[0],tap|(64<<5));
    assert.equal((await friend.read("tick")).inputs[0],64<<5);
    leader.close();friend.close();
  }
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
  for (const path of ["/paintball-v2","/paintball-web-v2","/paintball-v3","/paintball-web-v3","/paintball-v4","/paintball-web-v4","/paintball-v5","/paintball-web-v5","/paintball-v6","/paintball-web-v6","/paintball-v7","/paintball-web-v7","/paintball-v8","/paintball-web-v8"]) {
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
  for (const path of ["/paintball-v3","/paintball-web-v3","/paintball-v4","/paintball-web-v4","/paintball-v5","/paintball-web-v5","/paintball-v6","/paintball-web-v6","/paintball-v7","/paintball-web-v7","/paintball-v8","/paintball-web-v8"]) {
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
  await assert.rejects(open("/paintball-v5","null"),/403/);
  await assert.rejects(open("/paintball-web-v5","https://other.example"),/403/);
  await assert.rejects(open("/paintball-v6","null"),/403/);
  await assert.rejects(open("/paintball-web-v6","https://other.example"),/403/);
  await assert.rejects(open("/paintball-v7","null"),/403/);
  await assert.rejects(open("/paintball-web-v7","https://other.example"),/403/);
  await assert.rejects(open("/paintball-v8","null"),/403/);
  await assert.rejects(open("/paintball-web-v8","https://other.example"),/403/);
  console.log("PASS synced 50/100/200cc, host-only choices, class retention and v3 to v8 isolation");
  // Older editions still seat six of ten drivers. v5 to v8 seat all twelve, with
  // one-seat and split-screen devices sharing the room.
  for (const [version,limit] of [[4,6],[5,12],[6,12],[7,12],[8,12]]) for (const path of ["/paintball-v","/paintball-web-v"].map(s=>s+version)) {
    const cast=[6,7,8,9,10,11,0,1,2,3,4,5].filter(id=>version>=5 || id<10).slice(0,limit);
    const party=[], groups=[cast.slice(0,4),cast.slice(4,6),...cast.slice(6).map(id=>[id])];
    let code, seated=0;
    for (const drivers of groups) {
      const left=limit-seated;
      if (left<4) {
        // A family of four hears how many can come, and may try again.
        const family=await open(path);
        family.send("join",{code,drivers:[0,1,2,3],vehicles:[0,1,2,3]});
        assert.equal((await family.read("error")).message,`Only ${left} open seat${left===1 ? "" : "s"} in this room. Choose fewer drivers.`);
      }
      const p=await open(path);
      p.send(party.length ? "join" : "create",{...spec,code,drivers,vehicles:drivers,cc:100});
      const lobby=await p.read("lobby");
      code=lobby.code;
      seated=lobby.drivers.length;
      assert.deepEqual(lobby.localIds,drivers);
      for (const q of party) assert.equal((await q.read("lobby")).drivers.length,lobby.drivers.length);
      party.push(p);
    }
    const extra=await open(path);
    extra.send("join",{code,drivers:[0],vehicles:[0]});
    assert.equal((await extra.read("error")).message,"This room is full.");
    const stranger=await open(path);
    stranger.send("create",{...spec,drivers:[version>=5 ? 12 : 10],vehicles:[0]});
    await stranger.read("error");
    party[0].send("start");
    const starts=await Promise.all(party.map(p=>p.read("start")));
    for (const m of starts) assert.deepEqual([m.grid,m.seed],[cast,starts[0].seed]);
    for (const p of party) p.send("loaded");
    const ticks=await Promise.all(party.map(p=>p.read("tick")));
    assert.ok(ticks.every(m=>m.inputs.length===limit && m.frame===0));
    party.at(-1).send("input",{inputs:groups.at(-1).map((_,i,all)=>i===all.length-1 ? 9 : 0)});
    // Whoever fell out of the race may knock again when it is over.
    const late=await open(path);
    late.send("join",{code,drivers:[0],vehicles:[0]});
    assert.equal((await late.read("error")).message,"Race underway. Join when it is over.");
    let held;
    do { held=await party[0].read("tick"); } while (!held.inputs[limit-1] && held.frame<60);
    assert.deepEqual(held.inputs,[...Array(limit-1).fill(0),9]);
    // Analog steering in the last second must not use up the lobby's budget.
    for (let i=0;i<60;i++) party[0].send("input",{inputs:groups[0].map(()=>i%2)});
    // Everyone returns, then the same full room starts a rematch.
    for (const p of party) p.send("back");
    const lobbies=await Promise.all(party.map(p=>p.read("lobby")));
    assert.ok(lobbies.every(m=>m.drivers.length===limit));
    party[0].send("start");
    assert.deepEqual((await party.at(-1).read("start")).grid,cast);
    for (const p of party) p.close();
  }
  console.log("PASS full rooms of six on v4 and twelve on v5 to v8, unique drivers and rematch");
  {
    // Somebody leaves while a slow computer loads, and the host starts again.
    // The race waits for the slow one to load that race, not the first.
    const [quick,slow,gone]=[await open("/paintball-v8"),await open("/paintball-v8"),await open("/paintball-v8")];
    quick.send("create",{...spec,cc:100});
    const {code}=await quick.read("lobby");
    for (const p of [slow,gone]) { p.send("join",{...spec,code}); await p.read("lobby"); }
    quick.send("start");
    const {seed}=await slow.read("start");
    await quick.read("start");
    gone.close();
    do {} while ((await quick.read("lobby")).devices!==2);
    quick.send("start");
    const again=(await quick.read("start")).seed;
    quick.send("loaded",{seed:again});
    slow.send("loaded",{seed});
    await assert.rejects(quick.read("tick",300),/Missing tick/);
    slow.send("loaded",{seed:again});
    assert.equal((await quick.read("tick")).frame,0);
    quick.close(); slow.close();
  }
  console.log("PASS a race waits for everyone, also after a start that was called off");
  // Older editions don't have the Grand Prix circuits to load.
  for (const path of [...partyRoutes].filter(p => /-v[45]$/.test(p))) {
    const latest = path.endsWith("5"), host = await open(path);
    host.send("create",{...spec,where:latest ? 26 : 21});
    assert.equal((await host.read("lobby")).where,latest ? 26 : 21);
    host.send("course",{where:latest ? 27 : 22});
    host.send("course",{where:latest ? 22 : 20});
    assert.equal((await host.read("lobby")).where,latest ? 22 : 20);
    host.close();
    const guest = await open(path);
    guest.send("create",{...spec,where:latest ? 27 : 22});
    assert.match((await guest.read("error")).message,/course/);
  }
  await assert.rejects(open("/paintball-v2","null"),/403/);
  await assert.rejects(open("/paintball-web-v2","https://other.example"),/403/);
  console.log("PASS v2 host succession, private routes, held aim, CPU handoff, solo rematch");
  console.log("PASS Paintball room isolation, seats, host, course, grid, input ordering, rematch and cancelled loading");
} finally {
  for(const s of sockets) s.close();
  shutdown();server.close();
}
