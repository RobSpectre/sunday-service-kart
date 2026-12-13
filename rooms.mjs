import { venues } from "./catalog.js";
import { randomBytes } from "node:crypto";
import { WebSocketServer } from "ws";

// Browser clients play on the host serving the game. Proxies which rewrite
// Host can pin the public scheme, hostname and port with GAME_ORIGIN.
function allowed(request, gameOrigin) {
  const { origin, host } = request.headers;
  if (gameOrigin) return origin === gameOrigin;
  if (!origin) return true; // Existing non-browser players and room tests.
  return origin === "https://" + host || origin === "http://" + host;
}

export function attachRooms(
  http,
  {
    gameOrigin,
    exclusive = false,
    maxClients = 192,
    maxRooms = 32,
    joinTimeout = 15_000,
    lobbyTimeout = 30 * 60_000,
  } = {},
) {
  const rooms = new Map();
  const wss = new WebSocketServer({
    noServer: true,
    maxPayload: 512,
    maxFragments: 32,
    closeTimeout: 1500,
  });
  http.on("upgrade", (request, socket, head) => {
    function reject(status) {
      socket.end(
        `HTTP/1.1 ${status}\r\nConnection: close\r\nContent-Length: 0\r\n\r\n`,
      );
    }
    if (request.url !== "/race") {
      // Leave Vite's hot reload socket to Vite during development.
      if (exclusive) reject("404 Not Found");
      return;
    }
    if (!allowed(request, gameOrigin)) return reject("403 Forbidden");
    if (wss.clients.size >= maxClients)
      return reject("503 Service Unavailable");
    wss.handleUpgrade(request, socket, head, (client) =>
      wss.emit("connection", client, request),
    );
  });
  function send(p, data) {
    if (p.readyState === 1) {
      if (p.bufferedAmount > 256000) p.terminate();
      else p.send(JSON.stringify(data));
    }
  }
  function broadcast(room, message) {
    for (const p of room.people) send(p, message);
  }
  function lobby(room) {
    room.phase = "lobby";
    room.until = Date.now() + lobbyTimeout;
    const drivers = room.people.map((p) => p.driver);
    for (const p of room.people)
      send(p, {
        type: "lobby",
        code: room.code,
        drivers,
        where: room.where,
        who: p.driver,
      });
  }
  function synchronize(room) {
    if (!room.people.length) return;
    if (room.phase === "loading" && room.people.every((p) => p.loaded)) {
      room.phase = "race";
      room.until = Date.now() + 15 * 60 * 1000;
    }
    if (room.phase === "race" && room.people.every((p) => p.back)) lobby(room);
  }
  wss.on("connection", (p) => {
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
            code = randomBytes(3).toString("hex").toUpperCase();
          } while (rooms.has(code));
          room = { code, where: 0, people: [] };
          rooms.set(code, room);
        } else if (m.type === "join") {
          const target = rooms.get(m.code);
          if (
            !target ||
            target.phase !== "lobby" ||
            target.people.length >= 6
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
        } else return;
        clearTimeout(pending);
        p.driver = [0, 1, 2, 3, 4, 5].find(
          (n) => !room.people.some((q) => q.driver === n),
        );
        room.people.push(p);
        lobby(room);
        return;
      }
      const host = p === room.people[0];
      if (room.phase === "lobby") {
        if (
          m.type === "driver" &&
          Number.isInteger(m.id) &&
          m.id >= 0 &&
          m.id < 6 &&
          !room.people.some((q) => q.driver === m.id)
        )
          p.driver = m.id;
        else if (
          host &&
          m.type === "course" &&
          Number.isInteger(m.id) &&
          m.id >= 0 &&
          m.id < venues.length
        )
          room.where = m.id;
        else if (host && m.type === "start" && room.people.length >= 2) {
          room.phase = "loading";
          room.until = Date.now() + 60000;
          for (const q of room.people) {
            q.loaded = q.back = false;
            q.mask = q.actions = 0;
          }
          room.grid = room.people.map((q) => q.driver);
          broadcast(room, {
            type: "start",
            grid: room.grid,
            seed: randomBytes(4).readUInt32LE(),
          });
          return;
        } else return;
        lobby(room);
      } else {
        if (m.type === "loaded") p.loaded = true;
        if (m.type === "back") p.back = true;
        if (
          m.type === "input" &&
          Number.isInteger(m.mask) &&
          Number.isInteger(m.actions)
        ) {
          // Bits 0–4 are held inputs, 5–14 carry edges for one tick, and
          // 15–22 retain analog stick pressure between network updates.
          const pressure = Number.isInteger(m.pressure) ? m.pressure & 255 : 0;
          p.mask = (m.mask & 31) | (pressure << 15);
          p.actions |= m.actions & 1023;
        }
        synchronize(room);
      }
    });
    p.on("close", () => {
      clearTimeout(pending);
      if (!room) return;
      room.people = room.people.filter((q) => q !== p);
      if (!room.people.length) rooms.delete(room.code);
      else if (room.phase === "lobby") lobby(room);
      else synchronize(room);
    });
  });
  // One ordered input stream for all browsers. A disconnected seat becomes CPU.
  const frames = setInterval(() => {
    const now = Date.now();
    for (const room of rooms.values()) {
      if (now > room.until) {
        if (room.phase === "lobby") {
          for (const p of room.people) p.close(1001, "Lobby expired");
        } else lobby(room);
        continue;
      }
      if (room.phase !== "race") continue;
      const tick = room.grid.map((driver) => {
        const p = room.people.find((q) => q.driver === driver);
        if (!p || p.back) return -1;
        const input = p.mask | (p.actions << 5);
        p.actions = 0;
        return input;
      });
      broadcast(room, tick);
    }
  }, 1000 / 30);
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
    clearInterval(frames);
    clearInterval(ping);
    wss.close();
  });
  return () => {
    for (const p of wss.clients) p.close(1001, "Server restarting");
  };
}
