import assert from "node:assert/strict";
import { once } from "node:events";
import { createServer } from "node:http";
import test from "node:test";
import { setTimeout as wait } from "node:timers/promises";
import { attachRooms } from "../rooms.mjs";
import { joinSplit } from "../split-room.js";

async function until(check, label) {
  const deadline = Date.now() + 4000;
  while (!check()) {
    if (Date.now() > deadline) assert.fail("Timed out waiting for " + label);
    await wait(5);
  }
}

async function serve(t, connections = []) {
  const server = createServer();
  server.on("connection", (socket) => connections.push(socket));
  server.listen(0, "127.0.0.1");
  await once(server, "listening");
  const stop = attachRooms(server, { exclusive: true });
  const players = [];
  t.after(() => {
    for (const player of players) player.close();
    stop();
    server.close();
  });
  return function connect(options = {}) {
    const player = {
      rounds: [],
      errors: [],
      closes: [],
      ...joinSplit({
        url: "ws://127.0.0.1:" + server.address().port + "/race",
        onLobby(data) {
          player.lobby = data;
          options.onUpdate?.(data);
        },
        onStart: (net) => player.rounds.push(net),
        onError: (message) => player.errors.push(message),
        onClose: (message) => player.closes.push(message),
        ...options,
      }),
    };
    players.push(player);
    return player;
  };
}

test("two split groups share six seats, one input stream and rematches", async (t) => {
  const connect = await serve(t);
  const host = connect({ drivers: [5, 2, 4, 3], where: 10 });
  await until(() => host.lobby, "four seats");
  const { code } = host.lobby;
  assert.match(code, /^[A-F0-9]{4}$/);
  assert.deepEqual(host.lobby.localIds, [5, 2, 4, 3]);
  assert.equal(host.lobby.host, true);
  // Player 1 requested a taken driver. Leave 0 available for player 2.
  const guest = connect({
    drivers: [5, 0],
    code: code.toLowerCase(),
    where: 1,
  });
  await until(() => guest.lobby && host.lobby.drivers.length === 6, "guest");
  assert.deepEqual(guest.lobby.localIds, [1, 0]);
  assert.equal(guest.lobby.host, false);
  assert.equal(guest.lobby.where, 10);
  assert.deepEqual(host.lobby.drivers, [5, 2, 4, 3, 1, 0]);
  host.send({ type: "course", id: 11 });
  await until(() => guest.lobby.where === 11, "course");
  host.send({ type: "start" });
  await until(() => host.rounds.length && guest.rounds.length, "start");
  const a = host.rounds[0],
    b = guest.rounds[0];
  assert.deepEqual(a.grid, host.lobby.drivers);
  assert.deepEqual(a.grid, b.grid);
  assert.equal(a.seed, b.seed);
  assert.equal(b.where, 11);
  assert.deepEqual(b.localIds, [1, 0]);
  a.send({ type: "loaded" });
  b.send({ type: "loaded" });
  a.send({ type: "input", mask: 1, actions: 0 }, 3);
  b.send({ type: "input", mask: 9, pressure: 111, actions: 4 }, 1);
  const pulse = (111 << 15) | (4 << 5) | 9;
  for (const net of [a, b]) {
    await until(() => net.queue.some((tick) => tick[5] === pulse), "hop");
    await until(
      () =>
        net.queue.some((tick) => tick[3] === 1 && tick[5] === (pulse & ~128)),
      "held inputs",
    );
    assert.ok(net.running);
    assert.equal(net.queue.filter((tick) => tick[5] === pulse).length, 1);
  }
  const before = guest.lobby;
  a.send({ type: "back" });
  b.send({ type: "back" });
  await until(() => guest.lobby !== before, "rematch lobby");
  assert.equal(a.done, true);
  assert.equal(b.done, true);
  host.send({ type: "start" });
  await until(() => guest.rounds.length === 2, "rematch");
  assert.equal(guest.rounds[1].done, false);
  assert.deepEqual(guest.rounds[1].queue, []);
  assert.deepEqual(guest.errors, []);
});

test("one-player defaults, local driver changes and succession", async (t) => {
  const connect = await serve(t);
  const host = connect();
  await until(() => host.lobby, "single player");
  assert.deepEqual(host.lobby.localIds, [0]);
  assert.equal(host.lobby.where, 0);
  const guest = connect({ code: host.lobby.code, drivers: [3, 2] });
  await until(() => guest.lobby, "two guests");
  guest.send({ type: "driver", id: 4 }, 1);
  host.send({ type: "driver", id: 5 });
  await until(() => guest.lobby.drivers.join() === "5,3,4", "driver changes");
  assert.deepEqual(guest.lobby.localIds, [3, 4]);
  host.close();
  await until(() => guest.lobby.host, "new host");
  guest.send({ type: "course", id: 8 });
  await until(() => guest.lobby.where === 8, "new host course");
  assert.deepEqual(guest.lobby.drivers, [3, 4]);
  assert.deepEqual(host.closes, []);
});

test("failed groups release partial seats and report only one error", async (t) => {
  const connect = await serve(t);
  const host = connect({ drivers: [4, 5, 2, 1] });
  await until(() => host.lobby, "host");
  const code = host.lobby.code;
  const overflow = connect({ code, drivers: [0, 1, 2] });
  await until(
    () => overflow.errors.length && host.lobby.drivers.length === 4,
    "overflow release",
  );
  const guest = connect({ code, drivers: [0, 3] });
  await until(() => guest.lobby, "replacement");
  const full = connect({ code });
  await until(() => full.errors.length, "full room");
  assert.deepEqual(full.errors, ["Room is full."]);
  assert.equal(overflow.errors.length, 1);
  assert.deepEqual(overflow.closes, []);
  assert.equal(overflow.lobby, undefined);
});

test("host starts during a partial join without blocking the race", async (t) => {
  const connect = await serve(t);
  const host = connect({
    onUpdate(lobby) {
      if (lobby.drivers.length === 2) host.send({ type: "start" });
    },
  });
  await until(() => host.lobby, "host");
  const guest = connect({ code: host.lobby.code, drivers: [4, 3, 2, 1] });
  await until(() => host.rounds.length && guest.errors.length, "partial exit");
  const net = host.rounds[0];
  net.send({ type: "loaded" });
  await until(() => net.queue.some((tick) => tick[1] === -1), "CPU takeover");
  assert.deepEqual(guest.rounds, []);
  assert.equal(guest.errors.length, 1);
});

test("remote launch before the final change honors the server's grid", async (t) => {
  const connect = await serve(t);
  const host = connect({
    onUpdate(lobby) {
      if (lobby.drivers.join() === "0,1,2") host.send({ type: "start" });
    },
  });
  await until(() => host.lobby, "host");
  const guest = connect({ code: host.lobby.code, drivers: [1, 5] });
  await until(() => host.rounds.length && guest.rounds.length, "race start");
  const net = guest.rounds[0];
  assert.deepEqual(net.localIds, net.grid.slice(1));
  net.send({ type: "loaded" });
  host.rounds[0].send({ type: "loaded" });
  await until(() => net.running, "guest inputs");
  const before = guest.lobby;
  net.send({ type: "back" });
  host.rounds[0].send({ type: "back" });
  await until(() => guest.lobby !== before, "guest returns");
  assert.deepEqual(guest.lobby.localIds, net.localIds);
});

test("losing a non-lead socket releases the whole local group", async (t) => {
  const connections = [];
  const connect = await serve(t, connections);
  const host = connect();
  await until(() => host.lobby, "host");
  const guest = connect({ code: host.lobby.code, drivers: [1, 2, 3] });
  await until(() => guest.lobby && host.lobby.drivers.length === 4, "guest");
  connections[2].destroy();
  await until(
    () => guest.closes.length && host.lobby.drivers.length === 1,
    "group disconnect",
  );
  assert.deepEqual(guest.errors, []);
  assert.equal(guest.closes.length, 1);
  assert.deepEqual(host.closes, []);
});
