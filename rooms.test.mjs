import { once } from "node:events";
import assert from "node:assert/strict";
import { createServer } from "node:http";
import { WebSocket } from "ws";
import { attachRooms } from "./rooms.mjs";

const server = createServer(),
  peers = [];
const shutdown = attachRooms(server, {
  maxRooms: 1,
  maxClients: 7,
  exclusive: true,
});
server.listen(0, "127.0.0.1");
await once(server, "listening");
async function open(origin, path = "/race", target = server) {
  const socket = new WebSocket(
    "ws://127.0.0.1:" + target.address().port + path,
    {
      origin,
    },
  );
  await once(socket, "open");
  peers.push(socket);
  return socket;
}
function next(socket, test) {
  return new Promise((resolve, reject) => {
    const timer = setTimeout(() => reject(Error("Room timed out")), 3000);
    function handle(data) {
      const msg = JSON.parse(data);
      if (test(msg)) {
        clearTimeout(timer);
        socket.off("message", handle);
        resolve(msg);
      }
    }
    socket.on("message", handle);
  });
}
function send(socket, type, data = {}) {
  socket.send(JSON.stringify({ type, ...data }));
}
try {
  await assert.rejects(open("https://other.example"), /403/);
  await assert.rejects(open(undefined, "/elsewhere"), /404/);
  const host = await open("https://127.0.0.1:" + server.address().port);
  send(host, "create");
  const { code } = await next(host, (m) => m.type === "lobby");
  for (let i = 1; i < 6; i++) {
    const p = await open();
    send(p, "join", { code });
    const lobby = await next(p, (m) => m.type === "lobby");
    assert.equal(lobby.who, i);
  }
  const extra = await open();
  send(extra, "join", { code });
  assert.equal(
    (await next(extra, (m) => m.type === "error")).message,
    "Room is full.",
  );
  send(extra, "create");
  assert.match((await next(extra, (m) => m.type === "error")).message, /busy/);
  await assert.rejects(open(), /503/);
  const limited = once(extra, "close");
  for (let i = 0; i < 42; i++) send(extra, "unknown");
  assert.equal((await limited)[0], 1008);
  for (const id of [4, 5, 6, 7, 8, 9, 10, 11]) {
    send(host, "course", { id });
    await next(peers[5], (m) => m.type === "lobby" && m.where === id);
  }
  send(peers[1], "driver", { id: 0 });
  send(peers[1], "course", { id: 2 });
  send(host, "start");
  const round = await next(host, (m) => m.type === "start");
  assert.deepEqual(round.grid, [0, 1, 2, 3, 4, 5]);
  for (const p of peers.slice(0, 6)) send(p, "loaded");
  send(peers[1], "input", { mask: 1, actions: 2 });
  await next(host, (m) => m[1] === 65);
  await next(host, (m) => m[1] === 1);
  send(peers[1], "input", { mask: 9, actions: 4, pressure: 123 });
  await next(host, (m) => m[1] === ((123 << 15) | 137));
  await next(host, (m) => m[1] === ((123 << 15) | 9));
  peers[2].close();
  await next(host, (m) => m[2] === -1);
  for (const p of peers.slice(0, 6)) if (p.readyState === 1) send(p, "back");
  const lobby = await next(host, (m) => m.type === "lobby");
  assert.equal(lobby.where, 11);
  assert.deepEqual(lobby.drivers, [0, 1, 3, 4, 5]);
  const closed = once(host, "close");
  shutdown();
  assert.equal((await closed)[0], 1001);
  console.log(
    "Six seats, full room, input relay, CPU takeover and rematch passed.",
  );
} finally {
  for (const p of peers) p.terminate();
  server.close();
}

const proxy = createServer();
const origin = "https://race.example";
attachRooms(proxy, { gameOrigin: origin, joinTimeout: 250, lobbyTimeout: 250 });
proxy.listen(0, "127.0.0.1");
await once(proxy, "listening");
try {
  await assert.rejects(open("http://race.example", "/race", proxy), /403/);
  const unseated = await open(origin, "/race", proxy);
  const dropped = once(unseated, "close");
  const idle = await open(origin, "/race", proxy);
  const expired = once(idle, "close");
  send(idle, "create");
  await next(idle, (m) => m.type === "lobby");
  assert.equal((await dropped)[0], 1008);
  assert.equal((await expired)[0], 1001);
  console.log(
    "Origins, connection and room limits, rate and idle bounds passed.",
  );
} finally {
  for (const p of peers) p.terminate();
  proxy.close();
}

const mixed = createServer();
mixed.listen(0, "127.0.0.1");
await once(mixed, "listening");
attachRooms(mixed, { gameOrigin: origin, exclusive: true });
const native = () => open(undefined, "/race-v2", mixed);
const browser = () => open(origin, "/race", mixed);
const message = (socket, type) => next(socket, (m) => m.type === type);
try {
  await assert.rejects(open("https://other.example", "/race-v2", mixed), /403/);
  const web = await browser();
  send(web, "create");
  const webLobby = await message(web, "lobby");
  const host = await native();
  send(host, "join", { code: webLobby.code, drivers: [0] });
  assert.equal((await message(host, "error")).message, "Room not found.");
  send(host, "create", { drivers: [0, 1, 2, 3, 4] });
  assert.match((await message(host, "error")).message, /four drivers/);
  send(host, "create", { drivers: [5, 2, 4, 1], where: 8 });
  const home = await message(host, "lobby");
  const { code } = home;
  assert.equal(home.where, 8);
  assert.equal(home.host, true);
  assert.deepEqual(home.localIds, [5, 2, 4, 1]);
  const webGuest = await browser();
  send(webGuest, "join", { code });
  assert.equal((await message(webGuest, "error")).message, "Room not found.");
  send(host, "driver", { index: 1, id: 3 });
  assert.deepEqual((await message(host, "lobby")).drivers, [5, 3, 4, 1]);

  const guest = await native();
  send(guest, "join", { code, drivers: [1, 2, 3] });
  assert.equal((await message(guest, "error")).message, "Room is full.");
  send(guest, "join", { code, drivers: [5, 0] });
  const away = await message(guest, "lobby");
  assert.equal(away.host, false);
  assert.deepEqual(away.drivers, [5, 3, 4, 1, 2, 0]);
  assert.deepEqual(away.localIds, [2, 0]);
  send(host, "course", { id: 11 });
  assert.equal((await message(guest, "lobby")).where, 11);
  send(guest, "course", { id: 1 });
  send(guest, "driver", { index: 0, id: 4 });
  send(host, "start");
  const [a, b] = await Promise.all([
    message(host, "start"),
    message(guest, "start"),
  ]);
  assert.equal(b.where, 11);
  assert.equal(a.seed, b.seed);
  assert.deepEqual(a.grid, [0, 1, 2, 3, 4, 5]);
  assert.deepEqual(b.grid, a.grid);
  assert.deepEqual(a.localIds, [5, 3, 4, 1]);
  assert.deepEqual(b.localIds, [2, 0]);

  // Both packets precede loaded on their own socket. Edges accumulate only
  // until the first authoritative tick, while the latest pressure persists.
  const held = (237 << 15) | 9;
  send(guest, "input", { inputs: [42, 16] });
  send(guest, "input", { inputs: [held | 64, 16] });
  send(guest, "input", { inputs: [0x800000, 0] }); // Old rooms still accept only 23 bits.
  send(guest, "input", { inputs: [-1, -1] });
  send(guest, "input", { inputs: [1] });
  send(host, "input", { inputs: [5, 3, 4, 1] });
  send(host, "loaded");
  send(guest, "loaded");
  const [first, copy] = await Promise.all([
    message(host, "tick"),
    message(guest, "tick"),
  ]);
  assert.deepEqual(first, {
    type: "tick",
    frame: 0,
    inputs: [16, 1, held | 96, 3, 4, 5],
  });
  assert.deepEqual(copy, first);
  const second = await message(host, "tick");
  assert.equal(second.frame, 1);
  assert.deepEqual(second.inputs, [16, 1, held, 3, 4, 5]);
  send(guest, "back");
  await next(
    host,
    (m) => m.type === "tick" && m.inputs[0] === -1 && m.inputs[2] === -1,
  );
  send(host, "back");
  assert.equal((await message(host, "lobby")).drivers.length, 6);

  send(host, "start");
  await message(guest, "start");
  send(guest, "loaded");
  host.close();
  const cpu = await message(guest, "tick");
  assert.deepEqual(cpu, {
    type: "tick",
    frame: 0,
    inputs: [0, -1, 0, -1, -1, -1],
  });
  send(guest, "back");
  const rematch = await message(guest, "lobby");
  assert.equal(rematch.host, true);
  assert.deepEqual(rematch.drivers, [2, 0]);
  send(guest, "start");
  assert.deepEqual((await message(guest, "start")).grid, [0, 2]);
  send(guest, "back");
  await message(guest, "lobby");
  console.log(
    "Isolated native rooms, atomic seats, sorted inputs, disconnect and rematch passed.",
  );
} finally {
  for (const p of peers) p.terminate();
  mixed.close();
}

const garageServer = createServer();
const stopGarage = attachRooms(garageServer, { exclusive: true });
garageServer.listen(0, "127.0.0.1");
await once(garageServer, "listening");
try {
  const current = "/race-v10";
  const host = await open(undefined, current, garageServer);
  const guest = await open(undefined, current, garageServer);
  const pick = async (socket, type, fields = {}) => {
    const response = message(socket, "lobby");
    send(socket, type, fields);
    return response;
  };
  const {code} = await pick(host,"create",{drivers:[3,1],where:0});
  // Old clients can still play one another without joining a different
  // simulation, even when the lobby and input formats match exactly.
  assert.match(code, /^[A-F0-9]{4}$/);
  const newerRooms = [code];
  const earlierGarages = ["/race-v9", "/race-v8", "/race-v7", "/race-v6", "/race-v5", "/race-v4", "/race-v3"];
  for (const path of [...earlierGarages, "/race-v2", "/race"]) {
    const previous = await open(undefined, path, garageServer);
    for (const newer of newerRooms) {
      send(previous, "join", { code: newer, drivers: [0] });
      assert.match((await message(previous, "error")).message, /not found/);
    }
    if (earlierGarages.includes(path)) {
      const lobby = await pick(previous, "create", { drivers: [4, 5], where: 8 });
      assert.deepEqual(lobby.stages, [0, 0]);
      assert.match(lobby.code, /^[A-F0-9]{6}$/);
      newerRooms.push(lobby.code);
      send(guest, "join", { code: lobby.code, drivers: [0] });
      assert.match((await message(guest, "error")).message, /not found/);
      const peer = await open(undefined, path, garageServer);
      const joined = await pick(peer, "join", { code: lobby.code, drivers: [0] });
      assert.deepEqual(joined.drivers, [4, 5, 0]);
    }
  }
  const arrival = message(host,"lobby");
  await pick(guest,"join",{code,drivers:[4]});
  assert.deepEqual((await arrival).stages,[0,0,0]);
  send(host,"course",{id:9});
  send(host,"start");
  assert.equal((await pick(host,"confirm",{index:0,stage:0})).where,0);
  await pick(host,"cycle",{index:0,stage:1,dir:1});
  await pick(host,"confirm",{index:0,stage:1,protectedRocket:true});
  await pick(host,"confirm",{index:1,stage:0});
  await pick(host,"cycle",{index:1,stage:1,dir:1});
  await pick(host,"confirm",{index:1,stage:1});
  send(guest,"cycle",{index:0,stage:0,dir:-1});
  const skipLocked = await next(guest, m => m.localIds?.[0] === 2);
  assert.deepEqual(skipLocked.drivers,[3,1,2]);
  await pick(guest,"confirm",{index:0,stage:0});
  const allReady = next(host,(m)=>m.stages?.every(s=>s===2));
  await pick(guest,"confirm",{index:0,stage:1});
  const ready = await allReady;
  assert.deepEqual(ready.vehicles,[4,2,2]);
  await pick(host,"course",{id:7});
  await pick(host,"unlock",{index:0,stage:1});
  send(host,"start");
  await pick(host,"confirm",{index:0,stage:1,protectedRocket:true});
  send(host,"start");
  const [race,copy] = await Promise.all([message(host,"start"),message(guest,"start")]);
  assert.deepEqual(race.grid,[1,2,3]);
  assert.deepEqual(race.vehicles,[2,2,4]);
  assert.deepEqual(race.vehicles,copy.vehicles);
  assert.equal(race.rocketSeat,-1);
  assert.equal(copy.rocketSeat,-1);
  assert.equal(race.where,7);
  send(host,"back");
  assert.deepEqual((await message(host,"lobby")).stages,[0,0,-1]);
  const picking = await pick(host,"confirm",{index:0,stage:0});
  assert.deepEqual(picking.stages,[1,0,-1]);
  send(host,"start");
  send(guest,"back");
  assert.deepEqual((await message(host,"lobby")).stages,[1,0,0]);
  console.log("Garage locks, kart selection, rocket protection, version isolation and rematch passed.");

  // Four local seats on one socket, in a different order from the grid.
  // One-shot dismount and carjack inputs can arrive in separate snapshots
  // before the same server tick, alongside held gas and analog steering.
  const couch = await open(undefined, current, garageServer);
  await pick(couch, "create", { drivers: [5, 1, 3, 0] });
  for (let index = 0; index < 4; index++) {
    await pick(couch, "confirm", { index, stage: 0 });
    await pick(couch, "confirm", { index, stage: 1 });
  }
  send(couch, "start");
  assert.deepEqual((await message(couch, "start")).grid, [0, 1, 3, 5]);
  const dismount = 8 << 5, carjack = 32 << 5, pulse = 64 << 5;
  const held = (255 << 15) | 9;
  const aim = (0x3d << 23) | held, centre = 0x88 << 23;
  send(couch, "input", { inputs: [dismount, 0, dismount, 0] });
  send(couch, "input", {
    code: "", drivers: [], inputs: [held, aim | pulse, held | carjack, 0x7fffffff],
    where: 0, index: 0, id: 0, stage: 0, dir: 0, protectedRocket: false,
  });
  // An invalid extra bit must reject the entire snapshot, even valid seats.
  send(couch, "input", { inputs: [0, 0, 0, 0x80000000] });
  const first = message(couch, "tick");
  const second = next(couch, (m) => m.type === "tick" && m.frame === 1);
  send(couch, "loaded");
  assert.deepEqual((await first).inputs, [
    0x7fffffff, aim | pulse, held | dismount | carjack, held | dismount,
  ]);
  assert.deepEqual((await second).inputs, [(0xffff << 15) | 31, aim, held, held]);
  // A neutral stick on one seat must leave other players' aim untouched.
  send(couch, "input", { inputs: [0, centre, aim | pulse, 0] });
  const centred = await next(couch, (m) => m.type === "tick" && m.inputs[1] === centre);
  assert.deepEqual(centred.inputs, [0, centre, aim | pulse, 0]);
  assert.deepEqual((await message(couch, "tick")).inputs, [0, centre, aim, 0]);
  send(couch, "input", { inputs: [0, 0, 0, 0] });
  await next(couch, (m) => m.type === "tick" && m.inputs.every((n) => n === 0));
  console.log("Four-seat dismount, carjack, badge edges, both sticks and packet limits passed.");

  // Compare a full field on two devices over two seconds of real ticks.
  const four = await open(undefined, current, garageServer);
  const two = await open(undefined, current, garageServer);
  const full = await pick(four, "create", { drivers: [0, 1, 2, 3] });
  await pick(two, "join", { code: full.code, drivers: [4, 5] });
  for (const [socket, count] of [[four, 4], [two, 2]]) {
    for (let index = 0; index < count; index++) {
      for (const stage of [0, 1]) await pick(socket, "confirm", { index, stage });
    }
  }
  send(four, "start");
  await Promise.all([message(four, "start"), message(two, "start")]);
  const samples = [[], []];
  const times = [];
  const received = [four, two].map((socket, i) => next(socket, m => {
    if (m.type !== "tick") return false;
    samples[i].push(m);
    if (i === 0) times.push(performance.now());
    return m.frame === 120;
  }));
  send(four, "input", { inputs: [1, 2, 3, 4] });
  send(two, "input", { inputs: [5, 6] });
  send(four, "loaded");
  send(two, "loaded");
  await Promise.all(received);
  assert.deepEqual(samples[0], samples[1]);
  assert.equal(samples[0].length, 121);
  for (const [frame, packet] of samples[0].entries()) {
    assert.equal(packet.frame, frame);
    assert.deepEqual(packet.inputs, [1, 2, 3, 4, 5, 6]);
  }
  const hz = 120000 / (times[120] - times[0]);
  assert.ok(hz > 55 && hz < 65, `Relay at ${hz} Hz`);
  const backAt = performance.now();
  const returned = await pick(four, "back");
  const latency = performance.now() - backAt;
  assert.deepEqual(returned.stages, [0, 0, 0, 0, -1, -1]);
  const ongoing = await next(two, m => m.type === "tick" && m.inputs[0] === -1);
  assert.deepEqual(ongoing.inputs, [-1, -1, -1, -1, 5, 6]);
  assert.deepEqual((await pick(two, "back")).stages, [0, 0, 0, 0, 0, 0]);
  console.log(`Six seats: ${hz.toFixed(2)} Hz, 121 identical ticks, lobby reply in ${latency.toFixed(1)} ms.`);
} finally {
  for (const p of peers) p.terminate();
  stopGarage();
  garageServer.close();
}

// A slow loader can cancel a grid for everyone. Neither the device that
// reported loaded nor the one still loading should pay for that attempt.
const retry = createServer();
attachRooms(retry, { exclusive: true, loadingTimeout: 500 });
retry.listen(0, "127.0.0.1");
await once(retry, "listening");
try {
  const host = await open(undefined, "/race-v17", retry);
  const guest = await open(undefined, "/race-v17", retry);
  const pair = [host, guest];
  const both = type => Promise.all(pair.map(s => message(s, type)));
  const ready = () => Promise.all(pair.map(s => next(s,
    m => m.type === "lobby" && m.stages.every(stage => stage === 2))));
  send(host, "create", { drivers: [5], balances: [1600] });
  const { code } = await message(host, "lobby");
  send(guest, "join", { code, drivers: [0], balances: [650] });
  await both("lobby");

  async function selectGrid() {
    const selected = ready();
    for (const s of pair)
      for (const stage of [0, 1]) send(s, "confirm", { index: 0, stage });
    await selected;
  }
  async function buy(expected, hostKit = 5, guestKit = 4) {
    send(host, "start");
    await both("shop");
    send(host, "buy", { orders: [hostKit] });
    send(guest, "buy", { orders: [guestKit] });
    for (const m of await both("start")) assert.deepEqual(m.orders, expected);
  }
  await selectGrid();
  await buy([4, 5]);
  send(host, "loaded");
  for (const m of await both("lobby")) assert.deepEqual(m.stages, [0, 0]);
  await selectGrid();
  await buy([4, 5]);
  for (const s of pair) send(s, "loaded");
  await both("tick");
  const returned = ready();
  for (const s of pair) {
    send(s, "loaded"); // A duplicate must not debit any wallet twice.
    send(s, "back");
  }
  await returned;
  await buy([0, 5]); // Guest spent exactly $650. Host still has $800.
  console.log("Cancelled grid, unchanged balances and single charge at race start passed.");

  // Both seats now start with zero. Course earnings can exceed the 20-coin
  // speed cap, and a DNF keeps collected coins without a finishing purse.
  async function finish(hostReport, guestReport) {
    for (const s of pair) send(s, "loaded");
    await next(host, m => m.type === "tick" && m.frame === 70);
    const completed = ready();
    send(host, "back", hostReport);
    send(host, "back", hostReport);
    send(guest, "back", guestReport);
    await completed;
  }
  await finish({ prizes: [400], coinWinnings: [250] }, { prizes: [0], coinWinnings: [650] });
  await buy([4, 4], 4, 4);
  // A repeated report, invalid denomination or impossible count must not
  // fund a second purchase. Neither should extra seats or numeric strings.
  await finish({ coinWinnings: [655] }, { coinWinnings: [99990] });
  await buy([0, 0], 1, 1);
  await finish({ coinWinnings: [650, 650] }, { coinWinnings: ["650"] });
  await buy([0, 0], 1, 1);
  console.log("Course coin payouts, DNF earnings and duplicate or malformed reports passed.");
} finally {
  for (const p of peers) p.terminate();
  retry.close();
}

// Paddock clients shop in the loaded world. Accelerate only the test clock.
const paddockServer = createServer();
const stopPaddock = attachRooms(paddockServer, {
  exclusive: true, loadingTimeout: 450, paddockTimeout: 350,
});
paddockServer.listen(0, "127.0.0.1");
await once(paddockServer, "listening");
async function checkPaddock(protocol, slots) {
  const connect = () => open(undefined, protocol, paddockServer);
  const armoredRpg = slots + 7, heavyRpg = 2 * slots + 7;
  const armoredRifle = slots + 6, heavyRifle = 2 * slots + 6;
  const heavyCarbine = 2 * slots + 9;
  const host = await connect();
  send(host, "create", { drivers: [5, 0], balances: [1600, 1200], where: 7 });
  const { code } = await message(host, "lobby");
  let guest;
  const both = type => Promise.all([host, guest].map(s => message(s, type)));
  const ready = () => Promise.all([host, guest].map(s => next(s,
    m => m.type === "lobby" && m.stages.every(stage => stage === 2))));
  const events = [];
  host.on("message", raw => {
    const m = JSON.parse(raw);
    if (m.type !== "lobby" && (m.type !== "tick" || m.frame === 0)) events.push(m.type);
  });
  async function join() {
    guest = await connect();
    send(guest, "join", { code, drivers: [3], balances: [950] });
    await both("lobby");
  }
  async function select() {
    const selected = ready();
    for (const [socket, index] of [[host, 0], [host, 1], [guest, 0]])
      for (const stage of [0, 1]) send(socket, "confirm", { index, stage });
    await selected;
  }
  async function load() {
    events.length = 0;
    send(host, "start");
    for (const m of await both("start")) {
      assert.deepEqual(m.grid, [0, 3, 5]);
      assert.deepEqual(m.orders, [0, 0, 0]);
    }
    send(host, "loaded");
  }
  async function shop() {
    await load();
    send(guest, "loaded");
    for (const m of await both("shop")) assert.equal(m.where, 7);
  }
  async function grid(expected) {
    const racing = both("tick");
    for (const m of await both("grid")) assert.deepEqual(m.orders, expected);
    for (const m of await racing) assert.equal(m.frame, 0);
    assert.deepEqual(events, ["start", "shop", "grid", "tick"]);
  }
  async function finish(hostPurses = [], guestPurses = []) {
    const returned = ready();
    for (const [socket, prizes] of [[host, hostPurses], [guest, guestPurses]]) {
      send(socket, "loaded");
      send(socket, "back", { prizes });
    }
    await returned;
  }

  await join();
  await select();
  await load();
  for (const m of await both("lobby")) assert.deepEqual(m.stages, [0, 0, 0]);
  assert.deepEqual(events, ["start"]); // No shop until the slowest player has loaded.

  await select();
  await load();
  guest.terminate();
  assert.deepEqual((await message(host, "lobby")).stages, [0, 0]);
  assert.deepEqual(events, ["start"]);

  await join();
  await select();
  await shop();
  send(host, "buy", { orders: [5, armoredRpg], ready: true });
  send(guest, "back");
  for (const m of await both("lobby")) assert.deepEqual(m.stages, [0, 0, 0]);
  assert.deepEqual(events, ["start", "shop"]);

  await select();
  await shop();
  send(host, "buy", { orders: [5, armoredRpg], ready: true });
  guest.terminate();
  assert.deepEqual((await message(host, "lobby")).stages, [0, 0]);
  assert.deepEqual(events, ["start", "shop"]);

  await join();
  await select();
  await shop();
  const opened = performance.now();
  send(host, "buy", { orders: [0, 0] }); // A v17 request cannot lock a paddock.
  send(host, "buy", { orders: [heavyRifle, heavyCarbine], ready: false });
  send(host, "buy", { orders: [5, armoredRpg], ready: false });
  send(host, "buy", { orders: ["0", heavyRpg], ready: false }); // Invalid and too expensive.
  send(host, "buy", { orders: [-1, 3 * slots], ready: false });
  await grid([armoredRpg, 0, 5]); // No order from the guest.
  assert.ok(performance.now() - opened >= 300);
  await finish();

  await shop();
  send(host, "buy", { orders: [6, 0], ready: false });
  send(host, "buy", { orders: [5, 1], ready: true });
  send(host, "buy", { orders: [0, 0], ready: true });
  send(guest, "buy", { orders: [7], ready: true });
  await grid([0, 7, 5]); // Exactly $800, $0 and $950 were left.
  await finish();
  await shop();
  send(host, "buy", { orders: [1, 1], ready: true });
  send(guest, "buy", { orders: [1], ready: true });
  await grid([0, 0, 0]);
  await finish([600, 400], [850]);
  await shop();
  send(host, "buy", { orders: [9, 8], ready: true });
  send(guest, "buy", { orders: [armoredRifle], ready: true });
  await grid([8, armoredRifle, 9]); // Carbine, hand cannon, and armored assault rifle.
  await finish([1000, 1000], [1000]);
  await shop();
  send(host, "buy", { orders: [heavyCarbine, heavyRifle], ready: true });
  send(guest, "buy", { orders: [heavyRifle], ready: true });
  await grid([0, heavyRifle, 0]); // Only the guest can afford the $1050 kit.
  await finish([], [1000]);
  await shop();
  send(host, "buy", { orders: [10, 11], ready: true });
  send(guest, "buy", { orders: [12], ready: true });
  await grid([11, 12, 10]); // Plasma, portal and lever action.
  await finish();
  await shop();
  send(host, "buy", { orders: [10, 13], ready: true });
  send(guest, "buy", { orders: [13], ready: true });
  await grid([13, 0, 10]); // Exact $300 and $500 balances, guest is out of cash.
  host.terminate();
  guest.terminate();
  console.log(protocol, "paddock load cancellation, revisions, timeout, grid ordering and single charges passed.");
}

// Buy each new stand at each armor tier with exactly enough money
// and again with one dollar less. Seat order differs from sorted grid order.
const paddockSlots = new Map([["/race-v18", 14], ["/race-v19", 17], ["/race-v20", 22], ["/race-v21", 22]]);
async function checkPrices(protocol, tier, stands) {
  const host = await open(undefined, protocol, paddockServer);
  const guest = await open(undefined, protocol, paddockServer);
  const both = type => Promise.all([host, guest].map(s => message(s, type)));
  const balances = stands.map(([, price]) => price + tier * 250);
  const orders = stands.map(([slot]) => slot + tier * paddockSlots.get(protocol));
  send(host, "create", { drivers: [4, 0, 2], balances });
  const { code } = await message(host, "lobby");
  send(guest, "join", { code, drivers: [5, 1, 3], balances: balances.map(n => n - 1) });
  await both("lobby");
  const ready = next(host, m => m.stages?.every(stage => stage === 2));
  for (const peer of [host, guest])
    for (const index of orders.keys())
      for (const stage of [0, 1]) send(peer, "confirm", { index, stage });
  await ready;
  send(host, "start");
  await both("start");
  for (const peer of [host, guest]) send(peer, "loaded");
  await both("shop");
  for (const peer of [host, guest]) send(peer, "buy", { orders, ready: true });
  for (const m of await both("grid"))
    assert.deepEqual(m.orders, [orders[1], 0, orders[2], 0, orders[0], 0]);
  host.terminate();
  guest.terminate();
}
try {
  for (const [protocol, slots] of paddockSlots) await checkPaddock(protocol, slots);
  const melee = [[14, 250], [15, 300], [16, 400]];
  for (const tier of [0, 1, 2]) {
    await checkPrices("/race-v19", tier, melee);
    for (const protocol of ["/race-v20", "/race-v21"]) {
      await checkPrices(protocol, tier, melee);
      await checkPrices(protocol, tier, [[17, 450], [18, 500], [19, 300]]);
      await checkPrices(protocol, tier, [[13, 300], [20, 450], [21, 350]]);
    }
  }
  console.log("v19–v21 melee, tool prices and armor tiers passed.");
} finally {
  for (const p of peers) p.terminate();
  stopPaddock();
  paddockServer.close();
}

// All cup protocols keep each computer's seat order while the race grid is sorted by driver.
for (let version = 11; version <= 21; version++) {
  const protocol = "/race-v" + version, previous = "/race-v" + (version - 1);
  const paddock = version >= 18;
  const shop = protocol === "/race-v17" || paddock;
  const cosmo = shop || protocol === "/race-v16";
  const stunt = cosmo || protocol === "/race-v15";
  const classics = version >= 21;
  const lastKart = classics ? 24 : shop ? 21 : cosmo ? 19 : stunt ? 15 : version === 14 ? 6 : 5;
  const vehicles = [lastKart, 1, 2, classics ? 22 : shop ? 20 : cosmo ? 17 : stunt ? 11 : 3, classics ? 23 : 4, 5];
  const cupServer = createServer();
  const stopCup = attachRooms(cupServer, { exclusive: true });
  cupServer.listen(0, "127.0.0.1");
  await once(cupServer, "listening");
  try {
    const host = await open(undefined, protocol, cupServer);
    const guest = await open(undefined, protocol, cupServer);
    const old = await open(undefined, previous, cupServer);
    const groups = [[4, 2, 5, 0], [3, 1]];
    const both = type => Promise.all([host, guest].map(s => message(s, type)));
    send(host, "create", { drivers: groups[0], cc:50, where:cosmo?18:12 });
    const {code, cc, where:initial} = await message(host, "lobby");
    assert.equal(cc,stunt ? 50 : undefined);
    assert.equal(initial,cosmo ? 18 : stunt ? 12 : 0);
    assert.match(code, /^[A-F0-9]{4}$/);
    send(old, "join", {code, drivers:[0]});
    assert.match((await message(old, "error")).message, /not found/);
    send(guest, "join", {code, drivers:groups[1]});
    await both("lobby");
    const ready = Promise.all([host,guest].map(s => next(s,m => m.stages?.every(stage => stage === 2))));
    for (const [i, s] of [host, guest].entries())
      for (const index of groups[i].keys())
        for (const stage of [0, 1]) {
          const driver = groups[i][index];
          if (stage === 1 && driver === 0)
            send(s, "cycle", {index, stage, dir:-1});
          if (stunt && stage === 1 && (driver === 3 || (classics && driver === 4))) {
            send(s, "kart", {index, stage, dir:vehicles[driver]});
            send(s, "kart", {index, stage, dir:lastKart+1}); // Out of range for this client.
            send(s, "confirm", {index, stage, vehicle:driver, setup:72}); // Stale turntable.
          }
          const setup = [1265624, -1, "22", 1265625, 224, 693][driver];
          send(s, "confirm", {index, stage, setup, vehicle:vehicles[driver]});
        }
    await ready;
    send(guest, "course", {id:9, grand:true, cc:100});
    send(host, "course", {id:cosmo?18:stunt?13:7, grand:true, cc:200});
    const choice = await both("lobby");
    assert.ok(choice.every(c => c.grand && c.where === (cosmo?15:2) && c.cc === (stunt?200:undefined)));
    send(host, "start");
    const legs = shop ? [15,16,17,18,19] : cosmo ? [15,16,17,18] : stunt ? [2,6,7,8,13] : [2,6,7,8];
    async function purchase(round, where) {
      assert.ok((await both("shop")).every(m => m.where===where && m.round===round));
      const lock = paddock ? {ready:true} : {};
      send(host,"buy",{orders:[0], ...lock}); // Wrong seat count must not lock the device.
      const overBudget = paddock ? paddockSlots.get(protocol) + 7 : 17;
      send(host,"buy",{orders:[0,overBudget,99,round===0?10:0], ...lock});
      send(host,"buy",{orders:[0,0,0,0], ...lock}); // Already locked.
      send(guest,"buy",{orders:[0,round===0?5:round===1?4:0], ...lock});
    }
    for (const [round, where] of legs.entries()) {
      if(shop && !paddock) await purchase(round, where);
      const expected = [round===0?10:0,round===0?5:round===1?4:0,0,0,0,0];
      const starts = await both("start");
      for (const [i,m] of starts.entries()) {
        assert.deepEqual(m.localIds, groups[i]);
        assert.equal(m.round,round);
        if(shop) assert.deepEqual(m.orders,paddock ? [0,0,0,0,0,0] : expected);
        assert.equal(m.where,where);
        assert.equal(m.grand,true);
        assert.equal(m.seed,starts[0].seed);
        assert.equal(m.cc,stunt ? 200 : undefined);
        assert.deepEqual(m.vehicles,vehicles);
        assert.deepEqual(m.setups,stunt || protocol === "/race-v14" ? [1265624,0,0,0,224,693] : undefined);
      }
      const times = [];
      const samples = [[],[]];
      const done = [host,guest].map((s,i) => next(s,m=>{
        if (m.type !== "tick") return false;
        if (!i) times.push(performance.now());
        samples[i].push(m);
        return m.frame === (round ? 3 : 120);
      }));
      for (const [i,s] of [host,guest].entries()) {
        send(s, "input", {inputs:groups[i].map(id=>id===0 ? 1 | (512<<5) : id+1)});
        send(s, "loaded");
      }
      if (paddock) {
        await purchase(round, where);
        for (const m of await both("grid")) assert.deepEqual(m.orders, expected);
      }
      await Promise.all(done);
      assert.deepEqual(samples[0],samples[1]);
      for(const [frame,m] of samples[0].entries()) {
        assert.equal(m.frame,frame);
        assert.deepEqual(m.inputs,[1 | (512<<5),2,3,4,5,6]);
      }
      if(!round) {
        const hz = 120000 / (times[120]-times[0]);
        assert.ok(hz>110 && hz<130, "Relay at "+hz+" Hz");
        console.log("Six seats at "+hz.toFixed(2)+" Hz on "+protocol+".");
      }
      send(host, "back");
      if(round+1<legs.length) {
        send(host, "unlock", {index:0,stage:0});
        send(host, "course", {id:9,grand:false});
        await next(guest,m=>m.type==="tick" && m.inputs[0]===-1);
      } else {
        assert.deepEqual((await message(host,"lobby")).stages,[2,2,2,2,-1,-1]);
      }
      send(guest, "back", shop ? {prizes:[0,500]} : {});
    }
    for(const [i,m] of (await both("lobby")).entries()) {
      assert.equal(m.code,code);
      assert.deepEqual(m.localIds,groups[i]);
      assert.deepEqual(m.stages,[2,2,2,2,2,2]);
    }
    send(host,"course",{id:stunt ? 14 : 11, grand:false, cc:250});
    await both("lobby");
    send(host,"start");
    if(shop && !paddock){await both("shop");send(host,"buy",{orders:[0,0,0,0]});send(guest,"buy",{orders:[0,0]});}
    assert.ok((await both("start")).every(m=>!m.grand && m.round===0 && m.where===(stunt ? 14 : 11) && m.cc===(stunt ? 200 : undefined)));
    send(host,"loaded");send(guest,"loaded");
    if(paddock){
      await both("shop");
      send(host,"buy",{orders:[0,0,0,0], ready:true});
      send(guest,"buy",{orders:[0,0], ready:true});
      for(const m of await both("grid"))assert.deepEqual(m.orders,[0,0,0,0,0,0]);
    }
    await both("tick");
    send(guest,"back");
    await message(guest,"lobby");
    host.close();
    const promoted = await next(guest,m=>m.type==="lobby"&&m.host);
    assert.equal(promoted.code,code);
    assert.deepEqual(promoted.localIds,groups[1]);
    console.log("Online cup, seat persistence, single rematch and host migration passed.");
  } finally {
    for(const p of peers)p.terminate();
    stopCup(); cupServer.close();
  }
}
