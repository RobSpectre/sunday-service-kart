// Paintball Party uses a different simulation and driver catalog from Sunday
// Service Kart. Only the socket budget, heartbeat and 60 Hz clock are shared.
import { localCups, localDesktopCups } from "./catalog.js";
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
// Keep the released simulations separate. Web v9 is the lightweight
// browser game. WebGL and native v12 both run the same C# simulation.
export const crossplayRoutes = new Map([
  ["/paintball-web-v11","/paintball-v11"], ["/paintball-web-v12","/paintball-v12"]
]);
for (const [web,native] of crossplayRoutes) { partyRoutes.add(web); partyRoutes.add(native); }
partyRoutes.add("/paintball-web-v9");
const validClass = cc => cc === 50 || cc === 100 || cc === 200;
// v5 adds the Grand Prix, courses 22 to 26.
const venues = route => Number(route.split("-v").pop()) >= 5 ? 27 : 22;
const valid = (n, limit) => Number.isInteger(n) && n >= 0 && n < limit;
const drivers = [6,7,8,9,0,1,2,3,4,5];
const roster = version => version >= 5 ? [...drivers,10,11] : drivers;
const capacity = version => version >= 5 ? 12 : 6;
const field = room => room.people.flatMap(p => p.seats);
const matchSettings = room => room.version >= 9 ? {mode:room.mode,arena:room.arena,...(room.version>=12?{playersOnly:!!room.playersOnly}:{})} : {};
const ids = seats => seats.map(s => s.id);
const edges = 1023 << 5;
const paint = 64 << 5;

export function partyRelay({ send, joinTimeout, lobbyTimeout, loadingTimeout, maxRooms, log }) {
  const rooms = new Map();
  const schedules = {"/paintball-v12":localDesktopCups, "/paintball-web-v9":localCups};
  const podiumSeconds = 7;
  const cupOf = (room,id) => schedules[room.route].find(cup => cup.tracks.includes(id));
  const pickCourse = (room,id) => room.circuit ? cupOf(room,id).tracks[0] : id;

  function selectSeats(room,p,m) {
    const free = new Set(roster(room.version));
    for (const q of room.people) if (q !== p)
      for (const seat of q.seats) free.delete(seat.id);
    const selected = m.drivers.map(id => free.delete(id) ? id : null);
    const fallback = free.values();
    p.seats = selected.map((id,i) => ({id:id ?? fallback.next().value,vehicle:m.vehicles[i]}));
  }

  // A device can reclaim its old seats with the private ticket it received
  // in its lobby. Other arrivals reserve a place on the next grid.
  function admit(room,p,m) {
    const saved=room.vacancies.get(m.ticket);
    const available=saved && saved.length===m.drivers.length &&
      !saved.some(s=>field(room).some(t=>s.id===t.id));
    p.selecting=false;
    p.waiting=true;
    if (available) {
      p.seats=saved;
      p.ticket=m.ticket;
      room.vacancies.delete(m.ticket);
    } else selectSeats(room,p,m);
    room.people.push(p);
    showRoom(room,p);
    if (available && !room.scored && saved.every(s=>room.grid.includes(s))) {
      p.waiting=false;
      p.replay=0;
      p.loaded=false;
      send(p,{...room.start,...role(room,p),localIds:ids(saved)});
    }
  }

  // A bounded, packed history per race. Stream in small groups so neither
  // a slow connection nor a long race blocks another player's live ticks.
  function replay(room,p) {
    const width=room.grid.length;
    const batch=Math.floor(240/width);
    for(let n=0;n<8 && p.replay<room.frame;n++) {
      if(p.bufferedAmount>64000)return;
      const end=Math.min(room.frame,p.replay+batch);
      send(p,{type:"history",frame:p.replay,inputs:Array.from(room.history.subarray(p.replay*width,end*width))});
      p.replay=end;
    }
    if(p.replay===room.frame) {
      p.replay=null;
      if(room.board)send(p,room.board);
      for(const seat of p.seats) {
        seat.held=seat.resumeInput??0;
        delete seat.resumeInput;
      }
    }
  }

  // Start every heat with fresh input state, including when someone leaves
  // during loading and the surviving drivers need a new seat assignment.
  function startRace(room, now, continuing = false) {
    room.phase = "loading";
    room.continuing = continuing;
    room.until = now + loadingTimeout;
    room.grid = field(room);
    room.vacancies = new Map();
    room.frame = room.nextAt = 0;
    room.scored = false;
    room.board = null;
    for (const seat of room.grid) seat.held = seat.taps = 0;
    const seed = room.seed = randomBytes(4).readUInt32LE();
    // Never mix different simulation rules in the same lockstep race.
    const cups = schedules[room.route];
    room.shared = !!cups && room.people.every(p => p.series);
    room.continuous = room.shared && (!room.mode || room.mode === 1);
    const rotation = {};
    if (room.continuous) {
      const cup = cupOf(room,room.where);
      const round = cup.tracks.indexOf(room.where);
      const nextCup = cups[(cups.indexOf(cup)+1)%cups.length];
      room.next = cup.tracks[round+1] ?? nextCup.tracks[0];
      if (!continuing || round===0) room.points = Array(12).fill(0);
      Object.assign(rotation,{continuous:true,next:room.next,circuit:room.circuit,
        round:round+1,rounds:cup.tracks.length});
    }
    // 15 minute room timeout, 60 simulation frames per second.
    room.history=room.shared ? new Int32Array(15*60*61*room.grid.length) : null;
    room.start={type:"start",seed,grid:ids(room.grid),...matchSettings(room),
      ...rotation,gentleBots:room.shared,vehicles:room.grid.map(s=>s.vehicle),
      where:room.where,layout:room.layout,cc:room.cc};
    for (const q of room.people) {
      q.waiting = q.back = q.loaded = false;
      q.report = q.replay = q.laps = null;
      send(q,{...room.start,...role(room,q),localIds:ids(q.seats)});
    }
  }

  // One validated host snapshot for every screen. Rows are in finishing
  // order: driver, elapsed ms (negative encodes DNF progress), tags, stars,
  // high fives and arena score. Never accept markup or player-supplied totals.
  function validReport(room,rows) {
    const arena=room.mode>=2 || room.playersOnly;
    if (!Array.isArray(rows) || rows.length !== (arena ? room.grid.length : 12)*6) return false;
    const seen = new Set();
    for (let i=0;i<rows.length;i+=6) {
      const [id,ms,tags,stars,fives,score] = rows.slice(i,i+6);
      if ((arena && !ids(room.grid).includes(id)) || !valid(id,12) || seen.has(id) || !valid(ms+100,1000101) || !Number.isInteger(ms) ||
          !valid(tags,100000) || !valid(stars,7) || !valid(fives,4) || !valid(score,100000)) return false;
      seen.add(id);
    }
    return true;
  }

  function publishResults(room, now) {
    const rows = room.people[0].report;
    let fastest=-1, lapMs=0;
    if (room.scored || !rows) return;
    room.scored = true;
    if (room.continuous) {
      room.nextAt = now + podiumSeconds*1000;
      room.until = room.nextAt + loadingTimeout;
      if (room.circuit) {
        // Millisecond timing, with finishing order breaking an exact tie.
        const laps=room.people[0].laps;
        for(let i=0;i<rows.length/6;i++) {
          const id=rows[6*i], time=rows[6*i+1];
          if(time>=0) room.points[id]+=12-i;
          const lap=laps?.[id];
          if(lap>0 && (!lapMs || lap<lapMs) && (time<0 || lap<=time)) {
            fastest=id;lapMs=lap;
          }
        }
        if(fastest!==-1)room.points[fastest]++;
      }
    }
    for (const q of room.people) {
      if(q.waiting)continue;
      if(q.replay!=null && !q.loaded) {
        q.waiting=true;
        showRoom(room,q);
        continue;
      }
      send(q,{type:"results",seed:room.seed,rows,fastest,lapMs,points:room.circuit?room.points:[],
        seconds:room.continuous?podiumSeconds:0});
    }
  }
  // Join order is stable across rematches. Elect a device, never a seat
  // (a device may own four seats and the race grid keeps disconnected CPUs).
  function role(room, p) {
    return {host:p === room.people[0],hostId:room.people[0].seats[0].id};
  }
  function lobby(room) {
    room.phase = "lobby";
    room.until = Date.now() + lobbyTimeout;
    room.history=null;
    for (const p of room.people) {
      p.waiting = p.back = p.loaded = false;
      showRoom(room,p);
    }
  }
  function showRoom(room,p) {
    const seats=field(room);
    send(p, { type:"lobby", code:room.code, ...role(room,p), ...matchSettings(room),
      ticket:p.ticket, waiting:!!p.waiting, selecting:p.selecting,
      pending:room.people.filter(q=>q.selecting).length, circuit:!!room.circuit,
      devices:room.people.length, drivers:ids(seats), vehicles:seats.map(s=>s.vehicle),
      localIds:ids(p.seats), where:room.where, layout:room.layout, cc:room.cc });
  }
  function finish(room) {
    if (room.people.every(p => p.back || p.waiting)) return lobby(room);
  }
  function connect(p, route) {
    const version = route==="/paintball-web-v9" ? 8 : Number(route.split("-v").pop());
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
        p.series = !!schedules[route] && m.series === true;
        if(p.series)p.ticket=randomBytes(16).toString("hex");
        if (m.type === "create") {
          if (rooms.size >= maxRooms) return reject("Rooms are busy. Try again soon.");
          if (!valid(m.where,venues(route)) || (schedules[route] && !cupOf({route},m.where)) || !Array.isArray(m.layout) || ![0,6].includes(m.layout.length) ||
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
            if(room.version>=12)room.playersOnly=room.mode>=2 || m.playersOnly===true;
          }
          if (version >= 3) room.cc = validClass(m.cc) ? m.cc : 50;
          rooms.set(code,room);
        } else {
          const match = rooms.get(m.code);
          if (!match || match.route !== route) return reject("Check the code and use the same edition.");
          if (match.phase !== "lobby" && !(p.series && match.shared)) return reject("Race underway. Join when it is over.");
          const open = capacity(version)-field(match).length;
          if (m.drivers.length > open) return reject(open ? `Only ${open} open seat${open === 1 ? "" : "s"} in this room. Choose fewer drivers.` : "This room is full.");
          room = match;
        }
        clearTimeout(joinTimer);
        if(room.phase==="race" || room.phase==="loading")return admit(room,p,m);
        selectSeats(room,p,m);
        p.selecting = p.series && m.setup === true;
        room.people.push(p);
        return lobby(room);
      }
      if (room.phase === "lobby") {
        if (m.type === "ready" && p.selecting) {
          if (!Array.isArray(m.drivers) || m.drivers.length!==p.seats.length || !m.drivers.every(id=>valid(id,12)) ||
              !Array.isArray(m.vehicles) || m.vehicles.length!==p.seats.length || !m.vehicles.every(id=>valid(id,25)))
            return reject("Choose a driver and kart for each seat.");
          if (p === room.people[0]) {
            const mode = version>=9 ? m.mode : 0;
            if (!valid(mode,5) || !valid(m.arena,4) || !validClass(m.cc) ||
                !valid(m.where,venues(route)) || !cupOf(room,m.where) ||
                !Array.isArray(m.layout) || ![0,6].includes(m.layout.length) ||
                !m.layout.every(n=>valid(n,3)) || (mode && m.layout.length))
              return reject("Check the game and course.");
            room.circuit = mode===0 && m.circuit===true;
            room.mode=mode; room.arena=m.arena; room.playersOnly=mode>=2 || m.playersOnly===true; room.cc=m.cc; room.layout=m.layout;
            room.where=pickCourse(room,m.where);
          }
          selectSeats(room,p,m);
          p.selecting=false;
          return lobby(room);
        }
        if (p !== room.people[0]) return;
        if (m.type === "course" && valid(m.where,venues(route)) && (!schedules[route] || cupOf(room,m.where))) {
          if (room.version >= 9) {
            if (!valid(m.arena,4)) return;
            room.arena = m.arena;
            if(room.version>=12)room.playersOnly=room.mode>=2 || m.playersOnly===true;
          }
          room.where = pickCourse(room,m.where);
          if (room.version >= 3 && validClass(m.cc)) room.cc = m.cc;
          return lobby(room);
        }
        if (m.type !== "start" || (room.version === 1 && room.people.length < 2)) return;
        if (room.people.some(q=>q.selecting)) return;
        return startRace(room, now);
      }
      if(p.waiting)return;
      if(p.replay!=null && m.type==="loaded" && m.seed===room.seed) {
        p.loaded=true;
        return;
      }
      if (room.phase === "loading") {
        // A slow computer may still report the race that somebody's leaving
        // called off. Editions without the seed can only be believed.
        if (m.type !== "loaded" || (m.seed ?? room.seed) !== room.seed) return;
        p.loaded = true;
        if (room.people.every(q => q.loaded || q.waiting || q.replay!=null)) {
          room.phase = "race";
          room.until = now + 15*60*1000;
          log?.("Paintball race ready",{course:room.where,seats:room.grid.length});
        }
        return;
      }
      // Desktop and WebGL physics can disagree on a marginal hit. The
      // playing host supplies one live board. The relay checks identity,
      // tick order, roster size and team scores before sharing it.
      if (room.shared && room.mode>=2 && m.type==="board") {
        const size=room.grid.length;
        if(p!==room.people[0] || room.scored || m.seed!==room.seed ||
           !valid(m.frame,room.frame+1) || m.frame<=(room.board?.frame??-1) ||
           !valid(m.carrier+1,size+1) || (room.mode!==2 && m.carrier!==-1) ||
           !Array.isArray(m.rows) || m.rows.length!==2*size) return;
        for(let i=0;i<size;i++) {
          const score=m.rows[i*2], hits=m.rows[i*2+1];
          if(!valid(score,room.mode===2?1801:24) || !valid(hits,100000) ||
              (room.mode===4 && i%2 && score!==m.rows[i*2-2]) ||
              (room.board && (score<room.board.rows[i*2] || hits<room.board.rows[i*2+1])))return;
        }
        room.board={type:"board",seed:room.seed,frame:m.frame,carrier:m.carrier,rows:m.rows};
        for(const q of room.people)if(q!==p && !q.waiting && q.replay==null)send(q,room.board);
        return;
      }
      if (room.shared && m.type === "finished" && m.seed === room.seed && !p.report && !room.scored) {
        if (room.mode>=2 && p!==room.people[0]) return;
        if (!validReport(room,m.rows)) return;
        p.laps=Array.isArray(m.laps) && m.laps.length===12 && m.laps.every(t=>valid(t,1000001)) ? m.laps : null;
        p.report=m.rows;
        return publishResults(room,now);
      }
      if (p.back) return;
      if (!room.continuous && m.type === "back") {
        p.back = true;
        for (const seat of p.seats) seat.held = -1;
        return finish(room);
      }
      if (p.report || room.scored) return;
      if (m.type !== "input" || !Array.isArray(m.inputs) || m.inputs.length !== p.seats.length ||
          !m.inputs.every(n => valid(n,room.version >= 2 ? 2**31 : 1<<24))) return;
      p.seats.forEach((seat,i) => {
        const bits = m.inputs[i];
        if(p.replay!=null) {
          seat.resumeInput=bits & ~(edges ^ paint);
          return;
        }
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
      if(p.waiting)return;
      if(room.people.every(q=>q.waiting))return lobby(room);
      if (room.phase === "loading" && room.continuing) return startRace(room,Date.now(),true);
      if (room.phase !== "race") return lobby(room);
      if (room.shared) {
        // The next host must be playing this heat, not queuing for the next.
        if(wasHost && room.people[0].waiting){
          const i=room.people.findIndex(q=>!q.waiting);
          room.people.unshift(...room.people.splice(i,1));
        }
        for(const s of p.seats)delete s.resumeInput;
        room.vacancies.set(p.ticket,p.seats);
        publishResults(room,Date.now());
      }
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
      if (room.nextAt && now >= room.nextAt) {
        room.where = room.next;
        startRace(room,now,true);
        continue;
      }
      if (room.scored) continue;
      const inputs = room.grid.map(s => {
        const n = s.held | s.taps;
        s.taps = 0;
        return n;
      });
      if(room.history) {
        if((room.frame+1)*inputs.length>room.history.length){lobby(room);continue;}
        room.history.set(inputs,room.frame*inputs.length);
      }
      const packet = JSON.stringify({type:"tick",frame:room.frame++,inputs});
      for (const p of room.people) {
        if(p.back || p.report || p.waiting)continue;
        if(p.replay==null)send(p,packet);
        else if(p.loaded)replay(room,p);
      }
    }
  }
  return { connect, tick };
}
