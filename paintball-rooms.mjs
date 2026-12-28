// Paintball Party uses a different simulation and driver catalog from Sunday
// Service Kart. Only the socket budget, heartbeat and 60 Hz clock are shared.
import { randomBytes, randomInt } from "node:crypto";

// Lockstep clients can only share a grid if they simulate the same rules.
// v2 added manual aim. v3 added engine classes and free shortcut re-entry.
// v4 races last three laps and require manual throttle from the grid.
// v5 races a field of twelve. Ada and Zelda take the last two seats.
// v6 adds dodging, sliding, trick combos, tumbling crashes and aircraft.
// v7 counts a lap over the grass beside the arch, on desktop.
// v8 retunes the handling and adds coins to lose, paint that slows, crawling
// back to the kart and animals on the road, on desktop.
export const partyRoutes = new Set([1,2,3,4,5,6,7,8].flatMap(v => [`/paintball-v${v}`, `/paintball-web-v${v}`]));
// v9 is desktop only. It adds crews, arenas, directional throws and run-overs.
partyRoutes.add("/paintball-v9");
// Battle karts change movement and hit detection in desktop 0.27.1.
partyRoutes.add("/paintball-v10");
// Desktop 0.28.0 adds crew battles, more vehicles and paint launchers.
partyRoutes.add("/paintball-v11");
// The WebGL build runs the same Unity simulation as desktop 0.28.
export const crossplayRoute = "/paintball-web-v11";
partyRoutes.add(crossplayRoute);
const validClass = cc => cc === 50 || cc === 100 || cc === 200;
// v5 adds the Grand Prix, courses 22 to 26.
const venues = route => Number(route.split("-v").pop()) >= 5 ? 27 : 22;
const valid = (n, limit) => Number.isInteger(n) && n >= 0 && n < limit;
const drivers = [6,7,8,9,0,1,2,3,4,5];
const roster = version => version >= 5 ? [...drivers,10,11] : drivers;
const capacity = version => version >= 5 ? 12 : 6;
const field = room => room.people.flatMap(p => p.seats);
const matchSettings = room => room.version >= 9 ? {mode:room.mode,arena:room.arena} : {};
const ids = seats => seats.map(s => s.id);
const edges = 1023 << 5;
const paint = 64 << 5;

export function partyRelay({ send, joinTimeout, lobbyTimeout, loadingTimeout, maxRooms, log }) {
  const rooms = new Map();
  // Join order is stable across rematches. Elect a device, never a seat
  // (a device may own four seats and the race grid keeps disconnected CPUs).
  function role(room, p) {
    return {host:p === room.people[0],hostId:room.people[0].seats[0].id};
  }
  function lobby(room) {
    room.phase = "lobby";
    room.until = Date.now() + lobbyTimeout;
    const seats = field(room);
    for (const p of room.people) {
      p.back = p.loaded = false;
      send(p, { type: "lobby", code: room.code, ...role(room,p), ...matchSettings(room),
        devices: room.people.length, drivers: ids(seats), vehicles: seats.map(s => s.vehicle),
        localIds: ids(p.seats), where: room.where, layout: room.layout, cc: room.cc });
    }
  }
  function finish(room) {
    if (room.people.every(p => p.back)) return lobby(room);
  }
  function connect(p, route) {
    const version = Number(route.split("-v").pop());
    let room, reset = 0, requests = 0, racing = false;
    const joinTimer = setTimeout(() => p.close(1008, "Join timed out"), joinTimeout);
    p.alive = true;
    p.on("pong", () => p.alive = true);
    p.on("error", () => p.terminate());
    function reject(message) {
      send(p, {type:"error",message});
      p.close(1008);
    }
    p.on("message", data => {
      if (p.readyState !== 1) return;
      const now = Date.now();
      const live = room?.phase === "race";
      // A busy last second of racing must not count against the lobby.
      if (now >= reset || live !== racing) { reset = now + 1000; requests = 0; racing = live; }
      if (++requests > (live ? 360 : 40)) return reject("Please reconnect.");
      let m;
      try { m = JSON.parse(data); } catch { return; }
      if (!m || typeof m !== "object") return;
      if (!room) {
        if (!["create","join"].includes(m.type)) return;
        if (!Array.isArray(m.drivers) || !m.drivers.length || m.drivers.length > 4 ||
            !m.drivers.every(id => valid(id,roster(version).length)) || !Array.isArray(m.vehicles) ||
            m.vehicles.length !== m.drivers.length || !m.vehicles.every(id => valid(id,25)))
          return reject("Choose a driver and kart for each seat.");
        if (m.type === "create") {
          if (rooms.size >= maxRooms) return reject("Rooms are busy. Try again soon.");
          if (!valid(m.where,venues(route)) || !Array.isArray(m.layout) || ![0,6].includes(m.layout.length) ||
              !m.layout.every(n => valid(n,3))) return reject("Check your course and blocks.");
          let code;
          do { code = String(randomInt(1000000)).padStart(6,"0"); } while (rooms.has(code));
          room = {code, route, version, people:[], where:m.where, layout:m.layout};
          if (version >= 9) {
            if (!valid(m.mode,version >= 11 ? 5 : 4) || !valid(m.arena,4) || (m.mode && m.layout.length)) {
              room = null;
              return reject("Check your mode and arena.");
            }
            room.mode = m.mode;
            room.arena = m.arena;
          }
          if (version >= 3) room.cc = validClass(m.cc) ? m.cc : 50;
          rooms.set(code,room);
        } else {
          const match = rooms.get(m.code);
          if (!match || match.route !== route) return reject("Check the code and use the same edition.");
          if (match.phase !== "lobby") return reject("Race underway. Join when it is over.");
          const open = capacity(version)-field(match).length;
          if (m.drivers.length > open) return reject(open ? `Only ${open} open seat${open === 1 ? "" : "s"} in this room. Choose fewer drivers.` : "This room is full.");
          room = match;
        }
        clearTimeout(joinTimer);
        const free = new Set(roster(version));
        for (const seat of field(room)) free.delete(seat.id);
        const selected = m.drivers.map(id => free.delete(id) ? id : null);
        const fallback = free.values();
        p.seats = selected.map((id,i) => ({id:id ?? fallback.next().value,vehicle:m.vehicles[i]}));
        room.people.push(p);
        return lobby(room);
      }
      if (room.phase === "lobby") {
        if (p !== room.people[0]) return;
        if (m.type === "course" && valid(m.where,venues(route))) {
          if (room.version >= 9) {
            if (!valid(m.arena,4)) return;
            room.arena = m.arena;
          }
          room.where = m.where;
          if (room.version >= 3 && validClass(m.cc)) room.cc = m.cc;
          return lobby(room);
        }
        if (m.type !== "start" || (room.version === 1 && room.people.length < 2)) return;
        room.phase = "loading";
        room.until = now + loadingTimeout;
        room.grid = field(room);
        room.frame = 0;
        for (const seat of room.grid) seat.held = seat.taps = 0;
        const seed = room.seed = randomBytes(4).readUInt32LE();
        for (const q of room.people) send(q, {type:"start",seed,grid:ids(room.grid),...role(room,q), ...matchSettings(room),
          localIds:ids(q.seats),vehicles:room.grid.map(s => s.vehicle),where:room.where,layout:room.layout,cc:room.cc});
        return;
      }
      if (room.phase === "loading") {
        // A slow computer may still report the race that somebody's leaving
        // called off. Editions without the seed can only be believed.
        if (m.type !== "loaded" || (m.seed ?? room.seed) !== room.seed) return;
        p.loaded = true;
        if (room.people.every(q => q.loaded)) {
          room.phase = "race";
          room.until = now + 15*60*1000;
          log?.("Paintball race ready",{course:room.where,seats:room.grid.length});
        }
        return;
      }
      if (p.back) return;
      if (m.type === "back") {
        p.back = true;
        for (const seat of p.seats) seat.held = -1;
        return finish(room);
      }
      if (m.type !== "input" || !Array.isArray(m.inputs) || m.inputs.length !== p.seats.length ||
          !m.inputs.every(n => valid(n,room.version >= 2 ? 2**31 : 1<<24))) return;
      p.seats.forEach((seat,i) => {
        const bits = m.inputs[i];
        // One-shot commands survive a press and release within one tick.
        // Paint is held. Bit 23 carries manual steering on every frame.
        seat.held = bits & ~(edges ^ paint);
        seat.taps |= bits & edges;
      });
    });
    p.on("close", () => {
      clearTimeout(joinTimer);
      if (!room) return;
      const wasHost = p === room.people[0];
      room.people = room.people.filter(q => q !== p);
      if (!room.people.length) return rooms.delete(room.code);
      if (room.phase !== "race") return lobby(room);
      for (const seat of p.seats) seat.held = -1;
      finish(room);
      // Do not send a lobby or re-index anyone in a running race. Include
      // players already waiting on the results screen in the handoff.
      if (wasHost && room.phase === "race" && room.version >= 2)
        for (const q of room.people) send(q,{type:"host",...role(room,q)});
    });
  }
  function tick(now) {
    for (const room of rooms.values()) {
      if (now > room.until) {
        if (room.phase === "lobby") {
          for (const p of room.people) p.close(1001,"Room expired");
        } else lobby(room);
        continue;
      }
      if (room.phase !== "race") continue;
      const inputs = room.grid.map(s => {
        const n = s.held | s.taps;
        s.taps = 0;
        return n;
      });
      const packet = JSON.stringify({type:"tick",frame:room.frame++,inputs});
      for (const p of room.people) if (!p.back) send(p,packet);
    }
  }
  return { connect, tick };
}
