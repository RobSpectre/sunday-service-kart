import { partyRoutes, partyRelay, crossplayRoutes } from "./paintball-rooms.mjs";
import { venues, cups, desktopVenues, desktopCups } from "./catalog.js";
import { randomBytes, randomInt } from "node:crypto";
import { WebSocketServer } from "ws";

// Per-device balances follow local seats. As with finishing order, the game
// reports its local results. The relay validates prices and locks orders once.
const garageShop = "/race-v17";
const classicRoom = "/race-v21";
const garagePrices = [0, 200, 350, 450, 650, 800];
const paddockPrices = [...garagePrices, 550, 950, 400, 600, 500, 700, 850, 300];
const meleePrices = [...paddockPrices, 250, 300, 400];
const fieldPrices = [...meleePrices, 450, 500, 300, 450, 350]; // Hook, grapple, smoke, claymore, spring pad
// Each version's slot count also determines its armor offset. Keep the
// released tables intact when appending new choices to SimWallet.
const shopPrices = new Map([
  [garageShop, garagePrices],
  ["/race-v18", paddockPrices],
  ["/race-v19", meleePrices],
  ["/race-v20", fieldPrices],
  [classicRoom, fieldPrices],
]);
const hasShop = protocol => shopPrices.has(protocol);
const hasPaddock = protocol => hasShop(protocol) && protocol !== garageShop;
const cupRooms = new Set(["/race-v11", "/race-v12", "/race-v13", "/race-v14", "/race-v15", "/race-v16", ...shopPrices.keys()]);
function cost(protocol, kit) {
  const prices = shopPrices.get(protocol);
  if (!Number.isInteger(kit) || kit < 0 || kit >= 3 * prices.length) return Infinity;
  return prices[kit % prices.length] + Math.floor(kit / prices.length) * 250;
}
const purses = [1000, 850, 700, 600, 500, 400];
const coinValue = 10;
const cosmoVenues = desktopVenues.slice(0, 19);
const cosmoCups = desktopCups.map(c => ({ ...c, tracks: c.tracks.filter(id => id < 19) }));
const cosmoRoom = "/race-v16";
const hasClasses = protocol => protocol === "/race-v15" || protocol === cosmoRoom || hasShop(protocol);
const vehicleCount = protocol => protocol === classicRoom ? 25 : hasShop(protocol) ? 22 :
  protocol === cosmoRoom ? 20 : protocol === "/race-v15" ? 16 : protocol === "/race-v14" ? 7 : 6;
// Appending tracks to the catalogue must not expose new IDs to older players.
const stuntVenues = desktopVenues.slice(0, 15);
const stuntCups = desktopCups.slice(0, 3);
const hasSetups = protocol => protocol === "/race-v14" || hasClasses(protocol);
const validClass = cc => cc === 50 || cc === 100 || cc === 200;
const tracksFor = protocol => hasShop(protocol) ? desktopVenues : protocol === cosmoRoom ? cosmoVenues : protocol === "/race-v15" ? stuntVenues : venues;
const fastRooms = new Set(["/race-v10", ...cupRooms]);
const garageRoutes = new Set(["/race-v3", "/race-v4", "/race-v5", "/race-v6", "/race-v7", "/race-v8", "/race-v9", ...fastRooms]);

// Browser clients play on the host serving the game. Proxies which rewrite
// Host can pin the public scheme, hostname and port with GAME_ORIGIN.
function allowed(request, gameOrigin) {
  const { origin, host } = request.headers;
  if (gameOrigin) return origin === gameOrigin;
  if (!origin) return true; // Existing non-browser players and room tests.
  return origin === "https://" + host || origin === "http://" + host;
}

// A browser socket represents one seat. Native clients submit all their
// seats together, so a host can never start with half a device joined.
const seats = (room) => room.people.flatMap((p) => p.seats);

function assign(room, choices) {
  const free = new Set([0, 1, 2, 3, 4, 5]);
  for (const seat of seats(room)) free.delete(seat.driver);
  // Reserve available choices first so a fallback cannot steal a later pick.
  const drivers = choices.map((id) => (free.delete(id) ? id : null));
  const remaining = free.values();
  return drivers.map((id) => ({ driver: id ?? remaining.next().value }));
}

// In the garage protocol the driver is a unique seat identity. Multiple
// drivers can use the same kart. A locked selection cannot be taken away.
function choose(room, seat, msg) {
  if (!seat) return;
  if (msg.type === "unlock") {
    if (msg.stage === 0 || (msg.stage === 1 && seat.stage === 2))
      seat.stage = msg.stage;
    return;
  }
  if (seat.stage !== msg.stage || seat.stage === 2) return;
  if (msg.type === "confirm") {
    if (seat.stage === 1) {
      // Refuse a Ready pressed before the new kart reached the turntable.
      // The lobby echo lets the player confirm the correct saved setup.
      if (hasClasses(room.protocol) && msg.vehicle !== undefined && msg.vehicle !== seat.vehicle) return;
      seat.protected = msg.protectedRocket === true;
      // Match SimSetup.Limit. Four three-way parts, six five-way ratios.
      if (hasSetups(room.protocol))
        seat.setup = Number.isInteger(msg.setup) && msg.setup >= 0 && msg.setup < 81 * 15625 ? msg.setup : 0;
    }
    seat.stage++;
    return;
  }
  if (hasClasses(room.protocol) && seat.stage === 1 && msg.type === "kart") {
    if (Number.isInteger(msg.dir) && msg.dir >= 0 && msg.dir < vehicleCount(room.protocol)) seat.vehicle = msg.dir;
    return;
  }
  const portrait = msg.type === "portrait" && seat.stage === 0;
  if (portrait) {
    if (!Number.isInteger(msg.dir) || msg.dir < 0 || msg.dir > 5) return;
  } else if (msg.type !== "cycle" || ![-1, 1].includes(msg.dir)) return;
  if (seat.stage === 1) {
    const count = vehicleCount(room.protocol);
    seat.vehicle = (seat.vehicle + msg.dir + count) % count;
  } else {
    const field = seats(room);
    for (let step = 1; step < 6; step++) {
      const pick = portrait ? msg.dir : (seat.driver + step * msg.dir + 6) % 6;
      const other = field.find((s) => s.driver === pick);
      if (other && other.stage !== 0) continue;
      if (other) other.vehicle = other.driver = seat.driver;
      seat.vehicle = seat.driver = pick;
      break;
    }
  }
}

function garageGrid(room) {
  const byId = new Map(seats(room).map((s) => [s.driver, s]));
  const vehicles = room.grid.map((driver) => byId.get(driver).vehicle);
  const rockets = room.grid.flatMap((driver, i) => vehicles[i] === 4 ? [i] : []);
  let rocketSeat = -1, rest = room.rocketRest;
  if (rockets.length) {
    // Roll once per race, independent of how many New Shepards were picked.
    // Respect the cooldown on each player's machine and in this room.
    if (rest > 0) rest--;
    else if (!seats(room).some((s) => s.protected) && randomInt(5) === 0) {
      rocketSeat = rockets[randomInt(rockets.length)];
      rest = 4;
    }
  }
  // A cancelled load should consume neither cash nor a protected race.
  if (hasShop(room.protocol)) room.pendingRest = rest;
  else room.rocketRest = rest;
  if (hasSetups(room.protocol)) {
    const setups = room.grid.map((driver) => byId.get(driver).setup ?? 0);
    if (hasShop(room.protocol)) {
      const orders = room.grid.map(id => byId.get(id).order);
      return { vehicles, rocketSeat, setups, orders };
    }
    return { vehicles, rocketSeat, setups };
  }
  return { vehicles, rocketSeat };
}

function record(seat, packed, heldBadge = false, aimMode = false) {
  // v11 repurposes bit 14 for sustained badge use. Latch short taps
  // for one sample too, even when release arrives in the same interval.
  const mouse = aimMode && (packed >>> 23) !== 0;
  seat.held = packed & ~((mouse ? 255 : heldBadge ? 511 : 1023) << 5);
  seat.edges |= packed & ((mouse ? 767 : 1023) << 5);
}

export function attachRooms(
  http,
  {
    gameOrigin,
    exclusive = false,
    partyOnly = false,
    log,
    maxClients = 192,
    maxRooms = 32,
    joinTimeout = 15_000,
    lobbyTimeout = 30 * 60_000,
    loadingTimeout = 60_000,
    paddockTimeout = 20_000,
  } = {},
) {
  const rooms = new Map();
  const wss = new WebSocketServer({
    noServer: true,
    maxPayload: 512,
    maxFragments: 32,
    closeTimeout: 1500,
  });
  const party = partyRelay({send, joinTimeout, lobbyTimeout, loadingTimeout, maxRooms, log});
  http.on("upgrade", (request, socket, head) => {
    function reject(status) {
      socket.end(
        `HTTP/1.1 ${status}\r\nConnection: close\r\nContent-Length: 0\r\n\r\n`,
      );
    }
    if (partyRoutes.has(request.url)) {
      const origin = request.headers.origin;
      const crossplay = crossplayRoutes.has(request.url);
      // Only the hosted Unity build shares the matching native grid. A local
      // HTML download (opaque origin) still uses its browser-only protocol.
      if (request.url.startsWith("/paintball-v")) {
        if (origin !== undefined) return reject("403 Forbidden");
      } else if (crossplay && (!origin || origin === "null")) {
        return reject("403 Forbidden");
      } else if (origin !== "null" && origin !== "https://robspectre.github.io" && !allowed(request, gameOrigin)) {
        return reject("403 Forbidden");
      }
      if (wss.clients.size >= maxClients) return reject("503 Service Unavailable");
      const route = crossplayRoutes.get(request.url) ?? request.url;
      return wss.handleUpgrade(request, socket, head, client => party.connect(client, route));
    }
    if (partyOnly) return reject("404 Not Found");
    const garage = garageRoutes.has(request.url);
    const native = garage || request.url === "/race-v2";
    if (!native && request.url !== "/race") {
      // Leave Vite's hot reload socket to Vite during development.
      if (exclusive) reject("404 Not Found");
      return;
    }
    // Desktop ClientWebSocket does not send a browser Origin header.
    if ((!native || request.headers.origin) && !allowed(request, gameOrigin))
      return reject("403 Forbidden");
    if (wss.clients.size >= maxClients)
      return reject("503 Service Unavailable");
    wss.handleUpgrade(request, socket, head, (client) =>
      wss.emit("connection", client, native, garage, request.url),
    );
  });
  function send(p, data) {
    if (p.readyState === 1) {
      if (p.bufferedAmount > 256000) p.terminate();
      else p.send(typeof data === "string" ? data : JSON.stringify(data));
    }
  }

  // v10 drivers can choose their next kart while other screens are still
  // showing results. Never change an active seat or send it a lobby mid-race.
  function lobby(room, partial = false) {
    if (!partial) {
      if (room.garage && room.phase && room.phase !== "lobby")
        for (const p of room.people)
          if (!fastRooms.has(room.protocol) || !p.back)
            for (const s of p.seats) s.stage = 0;
      if (room.grand) room.where = cupTracks(room)[0];
      room.phase = "lobby";
      room.until = cupRooms.has(room.protocol) ? Infinity : Date.now() + lobbyTimeout;
      room.round = 0;
    }
    const drivers = seats(room).map((seat) => seat.driver);
    for (const p of room.people) {
      if (partial && !p.back) continue;
      send(p, {
        type: "lobby",
        code: room.code,
        drivers,
        ...(room.garage && {
          vehicles: seats(room).map((s) => s.vehicle),
          stages: seats(room).map((s) => s.stage),
        }),
        where: room.where,
        ...(hasClasses(room.protocol) && { cc: room.cc }),
        ...(cupRooms.has(room.protocol) && { grand: room.grand }),
        ...(room.native
          ? {
              localIds: p.seats.map((seat) => seat.driver),
              host: p === room.people[0],
            }
          : { who: p.seats[0].driver }),
      });
    }
  }
  function cupTracks(room) {
    const roster = hasShop(room.protocol) ? desktopCups : room.protocol === cosmoRoom ? cosmoCups : room.protocol === "/race-v15" ? stuntCups : cups;
    return roster.find(c => c.tracks.includes(room.where)).tracks;
  }
  function anotherRound(room) {
    return room.grand && room.round + 1 < cupTracks(room).length;
  }
  function startRace(room) {
    if (room.grand) room.where = cupTracks(room)[room.round];
    if (hasShop(room.protocol)) {
      for (const q of room.people) {
        q.back = q.bought = false;
        for (const seat of q.seats) seat.order = 0;
      }
    }
    // v17 shops in the garage. Paddock clients load the world with empty kits.
    if (room.protocol === garageShop) openShop(room);
    else loadRace(room);
  }
  function openShop(room) {
    room.phase = "shop";
    room.until = Date.now() + (hasPaddock(room.protocol) ? paddockTimeout : 30_000);
    for (const q of room.people)
      send(q, { type: "shop", cc: room.cc, where: room.where, grand: room.grand, round: room.round });
  }
  function finishShop(room) {
    if (room.protocol === garageShop) loadRace(room);
    else launch(room);
  }
  function loadRace(room) {
    const { native, garage, protocol } = room;
    room.phase = "loading";
    room.loading = performance.now();
    room.until = Date.now() + loadingTimeout;
    room.frame = 0;
    for (const q of room.people) q.loaded = q.back = false;
    room.grid = seats(room).map((seat) => {
      seat.held = seat.edges = 0;
      return seat.driver;
    });
    if (native) room.grid.sort((a, b) => a - b);
    const seed = randomBytes(4).readUInt32LE();
    const choices = garage ? garageGrid(room) : {};
    if (fastRooms.has(protocol)) for (const seat of seats(room)) seat.stage = -1;
    for (const q of room.people)
      send(q, {
        type: "start",
        grid: room.grid,
        ...(hasClasses(room.protocol) && { cc: room.cc }),
        ...(cupRooms.has(room.protocol) && { grand: room.grand, round: room.round }),
        ...choices,
        seed,
        ...(native && {
          where: room.where,
          localIds: q.seats.map((seat) => seat.driver),
        }),
      });
  }
  function launch(room) {
    if (hasPaddock(room.protocol) && room.people.some(p => p.readyState !== 1)) return;
    room.phase = "race";
    if (hasShop(room.protocol)) {
      room.rocketRest = room.pendingRest;
      for (const seat of seats(room)) seat.cash -= cost(room.protocol, seat.order);
      if (hasPaddock(room.protocol)) {
        const byId = new Map(seats(room).map(s => [s.driver, s.order]));
        const orders = room.grid.map(id => byId.get(id));
        for (const p of room.people) send(p, { type: "grid", orders });
      }
    }
    if (fastRooms.has(room.protocol)) {
      room.started = performance.now();
      room.lastTick = room.started;
      room.maxGap = 0;
      log?.("Race ready", { course: room.where, seats: room.grid.length, loadMs: room.loadMs });
    }
    room.until = Date.now() + 15 * 60 * 1000;
  }
  function synchronize(room, changed = false) {
    if (!room.people.length) return;
    if (room.phase === "shop") {
      if (room.people.every(q => q.bought)) finishShop(room);
      return;
    }
    if (room.phase === "loading" && room.people.every((p) => p.loaded)) {
      room.loadMs = Math.round(performance.now() - room.loading);
      if (hasPaddock(room.protocol)) return openShop(room);
      launch(room);
    }
    if (room.phase === "race" && room.people.every((p) => p.back)) {
      if (anotherRound(room)) {
        room.round++;
        startRace(room);
      } else lobby(room);
    } else if (changed && fastRooms.has(room.protocol) && !anotherRound(room)) lobby(room, true);
  }
  wss.on("connection", (p, native, garage, protocol) => {
    // v8 adds X and Y in bits 23–26 and 27–30. Leave the sign bit
    // unused so a controller can never send the CPU sentinel (-1).
    const maxInput = fastRooms.has(protocol) || protocol === "/race-v8" || protocol === "/race-v9" ? 0x7fffffff : 0x7fffff;
    let room;
    const pending = setTimeout(
      () => p.close(1008, "Join timed out"),
      joinTimeout,
    );
    let resetAt = 0,
      requests = 0,
      racing = false;
    p.alive = true;
    p.on("pong", () => (p.alive = true));
    p.on("error", () => p.terminate());
    p.on("message", (raw) => {
      if (p.readyState !== 1) return;
      const now = Date.now();
      const inRace = room?.phase === "race" || room?.phase === "loading";
      if (now >= resetAt || inRace !== racing) {
        resetAt = now + 1000;
        requests = 0;
        racing = inRace;
      }
      // Allow high-refresh analog updates, but keep broadcast-heavy lobby
      // changes and room lookups at a much lower rate.
      if (++requests > (racing ? 360 : 40)) {
        p.close(1008, "Too many messages");
        return;
      }
      let m;
      try {
        m = JSON.parse(raw);
      } catch {
        return;
      }
      if (!m || typeof m !== "object") return;
      if (!room) {
        if (m.type !== "create" && m.type !== "join") return;
        const choices = native ? m.drivers : [0];
        if (
          !Array.isArray(choices) ||
          choices.length < 1 ||
          choices.length > 4 ||
          choices.some((id) => !Number.isInteger(id) || id < 0 || id >= 6)
        ) {
          send(p, { type: "error", message: "Choose one to four drivers." });
          return;
        }
        if (m.type === "create") {
          if (rooms.size >= maxRooms) {
            send(p, {
              type: "error",
              message: "All rooms are busy. Try again shortly.",
            });
            return;
          }
          let code;
          do {
            code = randomBytes(!native || fastRooms.has(protocol) ? 2 : 3).toString("hex").toUpperCase();
          } while (rooms.has(code));
          const where =
            native && Number.isInteger(m.where) && tracksFor(protocol)[m.where]
              ? m.where
              : 0;
          room = { code, where, cc: validClass(m.cc) ? m.cc : 100, people: [], native, garage, protocol, rocketRest: 0, grand: false };
          rooms.set(code, room);
        } else {
          const candidate = typeof m.code === "string" && rooms.get(m.code.trim().toUpperCase());
          // Clients simulate collisions locally. Even a single different
          // roadside event can change race results with identical inputs.
          const target = candidate?.protocol === protocol ? candidate : null;
          if (
            !target ||
            target.phase !== "lobby" ||
            seats(target).length + choices.length > 6
          ) {
            send(p, {
              type: "error",
              message: !target
                ? "Room not found."
                : target.phase !== "lobby"
                  ? "Race in progress."
                  : "Room is full.",
            });
            return;
          }
          room = target;
        }
        clearTimeout(pending);
        p.seats = assign(room, choices);
        if (garage) for (const seat of p.seats) {
          seat.vehicle = seat.driver;
          seat.stage = 0;
        }
        if (hasShop(protocol)) p.seats.forEach((seat,i) => {
          const balance = m.balances?.[i];
          seat.cash = Number.isInteger(balance) && balance >= 0 && balance <= 99999 ? balance : 1000;
        });
        room.people.push(p);
        lobby(room);
        return;
      }
      if (hasPaddock(protocol) && (room.phase === "loading" || room.phase === "shop")) {
        if (m.type === "back" || (room.phase === "loading" && now >= room.until)) return lobby(room);
        if (room.phase === "shop" && now >= room.until) return finishShop(room);
      }
      if (room.phase === "shop") {
        if (p.bought || m.type !== "buy" || !Array.isArray(m.orders) || m.orders.length !== p.seats.length) return;
        if (hasPaddock(protocol) && typeof m.ready !== "boolean") return;
        p.seats.forEach((seat,i) => {
          const kit = m.orders[i];
          // A bad revision cannot replace a previously validated choice.
          if (cost(protocol, kit) <= seat.cash) seat.order = kit;
        });
        p.bought = protocol === garageShop || m.ready;
        synchronize(room);
        return;
      }
      const host = p === room.people[0];
      const returned = fastRooms.has(protocol) && room.phase !== "lobby" && p.back;
      // Between cup rounds the grid is locked. Never send a lobby to a
      // waiting device or accept changes to the next race's seats.
      if (returned && anotherRound(room)) return;
      if (room.phase === "lobby" || returned) {
        const index = native ? m.index : 0;
        if (garage && (["cycle", "confirm", "unlock", "portrait"].includes(m.type) || (hasClasses(protocol) && m.type === "kart"))) {
          if (Number.isInteger(index)) choose(room, p.seats[index], m);
          lobby(room, returned);
          return;
        }
        if (returned) return;
        if (garage && (seats(room).length < 2 || seats(room).some((s) => s.stage !== 2))) return;
        if (
          !garage && m.type === "driver" &&
          Number.isInteger(index) &&
          p.seats[index] &&
          Number.isInteger(m.id) &&
          m.id >= 0 &&
          m.id < 6 &&
          !seats(room).some((seat) => seat.driver === m.id)
        )
          p.seats[index].driver = m.id;
        else if (
          host &&
          m.type === "course" &&
          Number.isInteger(m.id) &&
          m.id >= 0 &&
          m.id < tracksFor(protocol).length
        ) {
          room.where = m.id;
          if (hasClasses(protocol) && validClass(m.cc)) room.cc = m.cc;
          if (cupRooms.has(protocol) && typeof m.grand === "boolean") room.grand = m.grand;
          if (room.grand) room.where = cupTracks(room)[0];
        } else if (host && m.type === "start" && seats(room).length >= 2) {
          startRace(room);
          return;
        } else return;
        lobby(room);
      } else {
        if (m.type === "loaded") p.loaded = true;
        if (m.type === "back" && (!cupRooms.has(protocol) || room.phase === "race")) {
          if (fastRooms.has(protocol) && room.phase === "race") {
            const elapsed = performance.now() - room.started;
            log?.("Race return", {
              course: room.where, ticks: room.frame, elapsedMs: Math.round(elapsed),
              hz: Math.round(room.frame * 10000 / Math.max(1, elapsed)) / 10,
              maxGapMs: Math.round(room.maxGap), otherDevices: room.people.filter(q => q !== p && !q.back).length,
            });
          }
          if (hasShop(protocol) && !p.back) {
            // Each local seat can earn a purse and a separate coin payout,
            // including coins collected past the speed cap or before a DNF.
            const payouts = values => Array.isArray(values) && values.length === p.seats.length ? values : [];
            const prizes = payouts(m.prizes), coins = payouts(m.coinWinnings);
            // Two network frames per step. Allow a road pickup and a magnet
            // pickup on every step, even during the starting countdown.
            const maxCoins = Math.min(99999, room.frame * coinValue);
            p.seats.forEach((seat, i) => {
              const prize = purses.includes(prizes[i]) ? prizes[i] : 0;
              const value = coins[i];
              const bonus = Number.isInteger(value) && value >= 0 && value <= maxCoins &&
                value % coinValue === 0 ? value : 0;
              seat.cash = Math.min(99999, seat.cash + prize + bonus);
            });
          }
          p.back = true;
          if (fastRooms.has(protocol)) for (const seat of p.seats) {
            seat.stage = cupRooms.has(protocol) ? 2 : 0;
            if (cupRooms.has(protocol)) seat.protected = m.protectedRocket === true;
          }
          if (native) p.loaded = true;
        }
        if (
          m.type === "input" &&
          native &&
          Array.isArray(m.inputs) &&
          m.inputs.length === p.seats.length &&
          m.inputs.every((n) => Number.isInteger(n) && n >= 0 && n <= maxInput)
        ) {
          p.seats.forEach((seat, i) => record(seat, m.inputs[i], cupRooms.has(protocol), hasShop(protocol)));
        } else if (
          m.type === "input" &&
          !native &&
          Number.isInteger(m.mask) &&
          Number.isInteger(m.actions)
        ) {
          // Bits 0–4 are held inputs, 5–14 carry edges for one tick, and
          // 15–22 retain analog stick pressure between network updates.
          const pressure = Number.isInteger(m.pressure) ? m.pressure & 255 : 0;
          record(
            p.seats[0],
            (m.mask & 31) | ((m.actions & 1023) << 5) | (pressure << 15),
          );
        }
        synchronize(room, m.type === "back");
      }
    });
    p.on("close", () => {
      clearTimeout(pending);
      if (!room) return;
      room.people = room.people.filter((q) => q !== p);
      if (!room.people.length) rooms.delete(room.code);
      else if (room.phase === "lobby" ||
        (hasPaddock(protocol) && (room.phase === "loading" || room.phase === "shop"))) lobby(room);
      else synchronize(room, true);
    });
  });
  // Each room has one ordered input stream. Disconnected seats become CPU.
  // Node truncates fractional timer delays. Schedule against a monotonic
  // clock. Cup rooms sample twice per 60 Hz simulation step. Preserve the
  // original packet rates for v10 (60 Hz) and older rooms (30 Hz).
  let deadline = performance.now(), phase = 0, frames;
  function tick() {
    const now = Date.now();
    if (!(phase % 2)) party.tick(now);
    for (const room of rooms.values()) {
      if (now > room.until) {
        if (room.phase === "shop") { finishShop(room); continue; }
        if (room.phase === "lobby") {
          for (const p of room.people) p.close(1001, "Lobby expired");
        } else lobby(room);
        continue;
      }
      if (room.phase !== "race") continue;
      if (!cupRooms.has(room.protocol) && (phase % (fastRooms.has(room.protocol) ? 2 : 4))) continue;
      if (fastRooms.has(room.protocol)) {
        const at = performance.now();
        room.maxGap = Math.max(room.maxGap, at - room.lastTick);
        room.lastTick = at;
      }
      const active = room.people.flatMap((p) => (p.back ? [] : p.seats));
      const inputs = room.grid.map((driver) => {
        const seat = active.find((s) => s.driver === driver);
        if (!seat) return -1;
        const input = seat.held | seat.edges;
        seat.edges = 0;
        return input;
      });
      const payload = JSON.stringify(
        room.native ? { type: "tick", frame: room.frame++, inputs } : inputs,
      );
      for (const p of room.people)
        if (!p.back || !fastRooms.has(room.protocol)) send(p, payload);
    }
    phase = (phase + 1) % 4;
    const nowMs = performance.now();
    // Bound catch-up after a long host suspension.
    deadline = Math.max(deadline + 1000 / 120, nowMs - 50);
    frames = setTimeout(tick, Math.max(1, Math.ceil(deadline - nowMs)));
  }
  tick();
  const ping = setInterval(() => {
    for (const p of wss.clients) {
      if (!p.alive) p.terminate();
      else {
        p.alive = false;
        p.ping();
      }
    }
  }, 15000);
  http.on("close", () => {
    clearTimeout(frames);
    clearInterval(ping);
    wss.close();
  });
  return () => {
    for (const p of wss.clients) p.close(1001, "Server restarting");
  };
}
