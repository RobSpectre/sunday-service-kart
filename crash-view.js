import * as T from "three";
import { alignKart } from "./dynamics.js";
import { chassisOf } from "./costumes.js";
import { drivingFrame } from "./free-drive.js";
import { colors } from "./models.js";
import { spring } from "./motion.js";
import { stream } from "./particles.js";
import { sitDown } from "./trick-moves.js";
import { riding, standing } from "./crash.js";

// Everything seen and heard of a crash. It reads the bodies in crash.js and
// never writes to the race.

const { clamp, damp, smoothstep, lerp } = T.MathUtils;
const { sin, cos, abs, exp, PI, min, max } = Math;
const gap = .085; // Between the road and the tyres, as in motion.js.
const up = new T.Vector3(0, 1, 0);
const q = new T.Quaternion(), old = new T.Quaternion(), tilt = new T.Quaternion();
const arm = new T.Vector3(), axis = new T.Vector3(), size = new T.Vector3(), spin = new T.Vector3();
const shown = {};

const kartScale = r => !r.onFoot && chassisOf(r.kart.id) === 0 ? .84 : 1;

// Rubber for a moment. Landing flattens whichever side is down, and a mallet
// flattens the whole kart until it springs back.
function squash(c, time) {
  size.set(1, 1, 1);
  const { leg } = c;
  if (leg?.mode === "flat") {
    const u = c.t / leg.time, hit = min(1, u * 5);
    size.y = lerp(1, .24 + .07 * sin(u * 20) * (1 - u), hit);
    size.x = size.z = lerp(1, 1.3, hit);
    return true;
  }
  const flung = c.kind === "mallet" && c.at === 1 ? exp(-c.t * 9) : 0;
  if (flung > .01) {
    size.y = 1 + .5 * flung * cos(c.t * 22);
    size.x = size.z = 1 - .2 * flung * cos(c.t * 22);
    return false;
  }
  const age = time - c.hitAt;
  if (age < 0 || age > .3) return false;
  const amount = .024 * min(9, c.hitSpeed) * exp(-age * 11) * cos(age * 26);
  arm.copy(up).applyQuaternion(tilt.copy(q).invert());
  for (const k of ["x", "y", "z"]) size[k] = 1 - amount * (1.45 * arm[k] ** 2 - .45);
  return false;
}

// Put a node where its body is, over the ground it is standing on.
function place(node, c, time, fraction, middle, scale = 1) {
  old.fromArray(c.p);
  q.fromArray(c.q);
  q.slerpQuaternions(old, q, fraction);
  const flat = squash(c, time);
  node.quaternion.copy(q);
  arm.set(0, middle * size.y, 0).applyQuaternion(q);
  node.position.set(0, gap + lerp(c.py, c.y, fraction) - (flat ? middle * (1 - size.y) : 0), 0).sub(arm);
  node.scale.copy(size).multiplyScalar(scale);
}

// The shell of a knocked out kart is out in the scene on its own.
function placeShell(r, rig, route, time, fraction) {
  const { kart } = r, { chassis } = rig, c = kart.crash;
  shown.d = c ? lerp(c.d ?? kart.d, kart.d, fraction) : kart.d;
  shown.x = c ? lerp(c.x ?? kart.x, kart.x, fraction) : kart.x;
  const ground = drivingFrame(route, kart, shown);
  const scale = chassisOf(kart.id) === 0 ? .84 : 1;
  alignKart(chassis, ground, 0);
  if (!c) {
    chassis.position.copy(ground.pos);
    chassis.position.y += gap;
    chassis.scale.setScalar(scale);
    return;
  }
  old.copy(chassis.quaternion);
  const base = rig.under ??= { position: new T.Vector3(), quaternion: new T.Quaternion() };
  base.position.copy(ground.pos);
  base.quaternion.copy(old);
  place(chassis, c, time, fraction, riding, scale);
  chassis.position.applyQuaternion(base.quaternion).add(base.position);
  chassis.quaternion.premultiply(base.quaternion);
  for (const w of rig.wheels) w.rotation.x += .25;
}

// A driver in the seat, or lifted out of it as far as the belt allows.
function seatDriver(r, rig, lift, forward = 0) {
  const { rider, head, arms, legs } = r;
  rider.position.copy(rig.seat);
  rider.position.y += lift;
  rider.rotation.x = forward;
  head.position.y += lift;
  head.position.z += forward * .7;
  for (const a of arms) a.position.y = rider.position.y - .56;
  for (const leg of legs) leg.visible = r.onFoot;
}

// Arms, legs and head on soft springs. They are thrown out by the spin, float
// up while the kart is falling and slam down with it.
const pitches = ["loose-pitch0", "loose-pitch1"], spreads = ["loose-spread0", "loose-spread1"], kicks = ["loose-kick0", "loose-kick1"];
const joints = [...pitches, ...spreads, ...kicks, "loose-nod", "loose-wag", "loose-tip", "loose-lift"];
function flail(r, rig, c, time, dt, seated) {
  const s = r.springs ??= {};
  for (const k of joints) s[k] ??= { at: 0, rate: 0 };
  const swing = (k, target, stiffness, damping) => spring(r, k, target, stiffness, damping, dt);
  let float = 0, whirl = 0;
  spin.set(0, 0, 0);
  if (c) {
    const { leg } = c;
    float = leg?.mode === "fly" || leg?.mode === "loop" ? 1 : leg?.mode === "slide" ? .35 : 0;
    spin.fromArray(c.w);
    if (leg) for (let i = 0; i < 3; i++) spin.setComponent(i, spin.getComponent(i) + c.fix[i] / leg.time);
    whirl = clamp(spin.length() / 9, 0, 1.15);
    // As the driver feels it.
    spin.applyQuaternion(tilt.copy(q).invert());
    if (c.seen !== c.hits) {
      if (c.seen != null) {
        const hit = min(1.3, c.hitSpeed / 8), way = c.hits % 2 ? 1 : -1;
        s["loose-lift"].rate -= 3.4 * hit;
        s["loose-nod"].rate += 9 * hit;
        s["loose-tip"].rate += 8 * hit * way;
        for (let i = 0; i < 2; i++) {
          s[pitches[i]].rate += (13 + 4 * i * way) * hit;
          s[spreads[i]].rate -= 9 * hit;
          s[kicks[i]].rate += (10 - 5 * i * way) * hit;
        }
      }
      c.seen = c.hits;
    }
  }
  const beat = time * 17 + r.id;
  const lift = clamp(swing("loose-lift", float * (.24 + .26 * whirl), 150, 7), -.1, .6);
  if (!seated) r.rider.rotation.x = 0;
  else seatDriver(r, rig, lift, clamp(-.05 * spin.x, -.35, .35) * float);
  const { arms, legs, head } = r;
  for (const [i, a] of arms.entries()) {
    const side = a.side;
    const pitch = swing(pitches[i], float * (-.5 - .55 * whirl) - .07 * spin.x + .5 * whirl * sin(beat + 2.3 * i), 95, 5);
    const spread = swing(spreads[i], float * (.75 + .6 * whirl) + .06 * side * spin.y + .3 * whirl * cos(beat * .83 + i), 80, 4.5);
    a.rotation.set(clamp(pitch, -2.7, 1.1), side * clamp(spread, -.25, 1.7), side * .3 * whirl * sin(beat * .7 + i), "YXZ");
    a.scale.z = 1 + .8 * clamp(float * .8 + abs(pitch) * .25, 0, 1);
  }
  for (const [i, leg] of legs.entries()) {
    const side = leg.side;
    const kick = swing(kicks[i], float * (.5 * whirl * sin(beat * .9 + i * PI) - .05 * spin.x), 85, 5);
    if (seated) {
      // Knees over the dashboard, and feet in the air above it.
      leg.visible = lift > .09;
      leg.position.y = r.rider.position.y - .93;
      leg.position.z = r.rider.position.z + .1;
      leg.rotation.set(-1.15 - .8 * lift + clamp(kick, -.9, .9), 0, side * (.12 + .5 * whirl * float));
      leg.shin.rotation.x = clamp(.75 - 1.3 * kick, 0, 1.9);
    } else {
      leg.position.y = .78;
      leg.position.z = 0;
      leg.rotation.set(clamp(kick * 1.7 - .25 * float, -1.7, 1.5), 0, side * (.08 + .55 * whirl * float));
      leg.shin.rotation.x = clamp((.55 - 1.5 * kick) * float, 0, 2.1);
    }
  }
  head.rotation.set(
    clamp(swing("loose-nod", -.06 * spin.x + .22 * whirl * sin(beat * .77), 120, 6), -.75, .75),
    clamp(swing("loose-wag", -.09 * spin.y + .2 * whirl * cos(beat * .6), 100, 5), -1, 1),
    clamp(swing("loose-tip", -.07 * spin.z + .16 * whirl * sin(beat * .53), 100, 5), -.7, .7), "YXZ");
}
const resting = r => joints.every(k => {
  const s = r.springs?.[k];
  return !s || abs(s.at) + .1 * abs(s.rate) < .02;
});

// A hit that is not worth a crash still lifts the near wheels off the road.
function rock(r, time) {
  const { at, side, along, size: amount } = r.rock, age = time - at;
  if (age < 0 || age > .62) return;
  const angle = amount * (age < .4 ? sin(PI * age / .4) : .22 * sin(PI * (age - .4) / .22));
  axis.set(along * .7, 0, side);
  if (axis.lengthSq() < .01) return;
  tilt.setFromAxisAngle(axis.normalize(), angle);
  let low = 0;
  for (const x of [-.93, .93]) for (const z of [-1.22, 1.22]) low = min(low, arm.set(x, 0, z).applyQuaternion(tilt).y);
  r.m.quaternion.premultiply(tilt);
  r.m.position.applyQuaternion(tilt);
  r.m.position.y -= low;
}

// A wheel that got away rolls alongside, takes a last bounce and hops back
// onto its axle.
const awayFor = 1.55;
function releaseWheel(rig, scene, base, side, time) {
  const wheel = rig.wheels.find(w => w.position.x * side > 0 && w.position.z < 0);
  if (!wheel || rig.stray) return;
  const scale = rig.chassis.getWorldScale(new T.Vector3()).z;
  rig.stray = { wheel, base, side, time, home: wheel.position.clone(), radius: wheel.position.y * scale, scale };
  scene.add(wheel);
  wheel.scale.setScalar(scale);
  rollWheel(rig, time);
}
export function mendWheel(rig) {
  if (!rig.stray) return;
  const { wheel, home } = rig.stray;
  rig.chassis.add(wheel);
  wheel.position.copy(home);
  wheel.rotation.set(0, 0, 0);
  wheel.scale.setScalar(1);
  rig.stray = null;
}
function rollWheel(rig, time) {
  const { wheel, base, side, home, radius, scale } = rig.stray, u = (time - rig.stray.time) / awayFor;
  if (!(u >= 0 && u < 1)) return mendWheel(rig);
  const out = sin(PI * min(1, u * 1.08)), roll = u * 23;
  arm.set(side * (1 + 2.1 * out), radius + 1.5 * abs(sin(u * 9.4)) * (1 - u) ** 1.5, home.z * scale + 3.4 * sin(PI * u * 1.3) * (1 - u * .35));
  arm.applyQuaternion(base.quaternion).add(base.position);
  // The last stretch is a hop to wherever the axle is by now.
  const back = smoothstep(u, .74, 1);
  if (back) {
    axis.copy(home).applyMatrix4(rig.chassis.matrixWorld);
    arm.lerp(axis, back);
    arm.y += 1.1 * sin(PI * back) * (1 - back * .5);
  }
  wheel.position.copy(arm);
  wheel.quaternion.copy(base.quaternion);
  wheel.rotateY(side * .5 * sin(u * 7));
  wheel.rotateZ(.4 * side * sin(u * 11) * (1 - back));
  wheel.rotateX(roll);
}

// Called for every racer on every frame, after the driving and running poses.
export function loosePose(r, rig, time, dt, fraction, scene, route) {
  const { kart, m } = r, hanging = !r.onFoot && kart.crash;
  const c = r.crash || hanging, e = r.ejection?.flying && r.ejection;
  if (rig.stray) {
    if (r.onFoot && rig.stray.base === r.base || !r.onFoot && rig.stray.base !== r.base || r.parade != null) mendWheel(rig);
    else rollWheel(rig, time);
  }
  if (r.onFoot && (kart.crash || rig.rolling)) {
    placeShell(r, rig, route, time, fraction);
    rig.rolling = !!kart.crash;
  }
  if (c || e) {
    r.flung = true;
    // A body has its own heading. The ground under it follows the road.
    alignKart(r.base, r.shown.ground, 0);
    place(m, c || e, time, fraction, c ? riding : standing, kartScale(r));
    if (c) for (const w of r.wheels) w.rotation.x += w.position.z > 0 ? .14 : .3;
    flail(r, rig, c || e, time, dt, !!c);
    return;
  }
  if (r.rock && !r.onFoot) rock(r, time);
  if (!r.flung) return;
  m.scale.setScalar(kartScale(r));
  // Back in the seat, still wobbling for a moment, unless the driver is
  // already busy with the next trick.
  if (r.onFoot || r.loose || r.parade != null || resting(r)) {
    r.flung = false;
    if (!r.loose) sitDown(r);
    for (const k of joints) if (r.springs?.[k]) r.springs[k].at = r.springs[k].rate = 0;
    return;
  }
  q.copy(m.quaternion);
  flail(r, rig, null, time, dt, true);
}

// Ease the camera out and up so the whole somersault fits. It follows the
// height slowly and never turns with the kart. Players who asked for less
// motion get a steadier view.
const calm = globalThis.matchMedia?.("(prefers-reduced-motion: reduce)");
export function crashPull(state, r, dt) {
  const goal = r.crash ? calm?.matches ? .45 : 1 : 0;
  state.pull = damp(state.pull ?? 0, goal, goal ? 6 : 2.8, dt);
  return state.pull;
}
export function followHeight(rise, r, dt) {
  // Look up a little for a driver who floats above the kart in a trick.
  if (!r.crash) return damp(rise, (r.shown?.height ?? r.height) + (r.headroom || 0), 10, dt);
  return damp(rise, r.shown.height * (calm?.matches ? .3 : .8), 5, dt);
}

const dustTone = { gravel: 0xd9cdb8, dirt: 0xebbc7e, blend: 0xebbc7e };
const lowest = new T.Vector3(), world = new T.Vector3(), turn = new T.Quaternion(), across = new T.Vector3();
const corners = [[.93,-.95,1.22],[-.93,-.95,1.22],[.93,-.95,-1.22],[-.93,-.95,-1.22],[.62,.72,.5],[-.62,.72,.5],[.62,.72,-.7],[-.62,.72,-.7]];

// Dust, sparks, skid marks and loose bolts for the whole field in three draw
// calls, and none at all while everyone is on their wheels.
export function crashEffects(scene, route, racers, players, rigs, beep = () => {}) {
  const light = stream(scene, true, 420), road = stream(scene, false, 420);
  const pool = Array.from({ length: 420 }, () => ({ p: new T.Vector3(), v: new T.Vector3(), end: -Infinity }));
  const bolts = new T.InstancedMesh(new T.CylinderGeometry(.13, .13, .1, 6), new T.MeshLambertMaterial({ color: 0xffffff }), 40);
  bolts.name = "Loose bolts";
  bolts.frustumCulled = false;
  bolts.visible = false;
  const loose = Array.from({ length: bolts.count }, () => ({ p: new T.Vector3(), v: new T.Vector3(), spin: new T.Vector3(), end: -Infinity }));
  const metals = [0xffc93c, 0xc6d3e2, 0xff7a3d].map(c => new T.Color(c));
  for (let i = 0; i < bolts.count; i++) bolts.setColorAt(i, metals[i % 3]);
  scene.add(bolts);
  const pen = new T.Object3D(), seen = new Map(racers.map(r => [r, {}]));
  let next = 0, nextBolt = 0, frames = 0, seed = 7, busy = -Infinity, rolling = -Infinity;
  const rand = () => (seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0) / 4294967296;
  const spread = n => (rand() - .5) * 2 * n;

  function put(mode, p, life, width, color, alpha, time) {
    const a = pool[next];
    next = (next + 1) % pool.length;
    Object.assign(a, { mode, life, width, color, alpha, end: time + life, angle: rand() * 6.28 });
    a.p.copy(p);
    a.v.set(0, 0, 0);
    busy = max(busy, a.end);
    return a;
  }
  // Where the body touches the road, in the world.
  function touching(base, c) {
    turn.fromArray(c.q).premultiply(base.quaternion);
    lowest.y = Infinity;
    for (const [x, y, z] of corners) {
      world.set(x, y, z).applyQuaternion(turn);
      if (world.y < lowest.y) lowest.copy(world);
    }
    world.set(0, c.y + .02, 0).applyQuaternion(base.quaternion);
    return lowest.add(world).add(base.position);
  }
  function thump(r, base, c, time, tone) {
    const hit = clamp(c.hitSpeed / 11, .3, 1.2), p = touching(base, c);
    p.y = max(p.y, base.position.y + .12);
    for (let i = 0; i < 7 + 9 * hit; i++)
      put(1, p, .4 + .4 * rand(), .5 + .5 * hit, tone, .42, time).v.set(spread(6 * hit), .8 + 2.4 * rand(), spread(6 * hit));
    for (let i = 0; i < 8 + 9 * hit; i++)
      put(3, p, .22 + .3 * rand(), .05, i % 4 ? 0xffb42e : 0xfff6d5, 1, time).v.set(spread(10), 2 + 9 * rand() * hit, spread(10));
    if (c.paint != null) for (let i = 0; i < 9; i++)
      put(1, p, .5 + .3 * rand(), .3 + .3 * rand(), colors[c.paint] ?? 0xffffff, .95, time).v.set(spread(7), 3 + 5 * rand(), spread(7));
    if (c.shape.length > 6 && c.hits <= 2) for (let i = 0; i < (c.big ? 5 : 2); i++) {
      const b = loose[nextBolt];
      nextBolt = (nextBolt + 1) % loose.length;
      b.p.copy(p);
      b.v.set(spread(5), 5 + 5 * rand(), spread(5));
      b.spin.set(spread(14), spread(14), spread(14));
      b.floor = base.position.y + .13;
      b.start = time;
      rolling = max(rolling, b.end = time + 1.3 + .5 * rand());
    }
  }
  function drag(base, c, time, tone, s) {
    const { leg } = c, roof = 1 - 2 * (c.q[0] ** 2 + c.q[2] ** 2) < -.5;
    turn.fromArray(c.q).premultiply(base.quaternion);
    world.set(0, c.y, 0).applyQuaternion(base.quaternion).add(base.position);
    const prints = s.prints ??= [0, 1, 2, 3].map(() => new T.Vector3());
    for (let i = 0; i < 4; i++) {
      const [x, y, z] = corners[i + (roof ? 4 : 0)];
      lowest.set(x, y, z).applyQuaternion(turn).add(world);
      const down = lowest.y - base.position.y < .3 + abs(across.set(x, 0, z).applyQuaternion(base.quaternion).y);
      if (down && s.printed === frames - 1) {
        axis.subVectors(lowest, prints[i]);
        if (axis.lengthSq() < 9) {
          across.lerpVectors(lowest, prints[i], .5);
          across.y = base.position.y + .08;
          put(0, across, 2.4, roof ? .08 : .15, roof ? 0x55432f : 0x191420, .5, time).v.copy(axis).multiplyScalar(.52);
        }
        if (roof || leg.mode === "slap") put(3, lowest, .25, .045, 0xffb42e, 1, time).v.set(spread(7), 2 + 5 * rand(), spread(7));
        else if (rand() < .4) put(1, lowest, .45, .55, tone, .34, time).v.set(spread(2), 1.4, spread(2));
      }
      prints[i].copy(lowest);
    }
    s.printed = frames;
  }

  // Low knocks for the crash, a rising pair for a landing that was caught.
  function sounds(r, c, s) {
    if (c && c !== s.heard) {
      s.heard = c;
      s.count = c.hits;
      beep(c.big ? 150 : 215, c.big ? .34 : .2);
    } else if (c && c.hits !== s.count) {
      s.count = c.hits;
      beep(92 + 34 * c.hits, .12);
    }
    if (c && c.flips !== s.flips) {
      if (c.flips > 1) beep(520 + 130 * c.flips, .1);
      s.flips = c.flips;
    }
    const saved = r.crash?.saved || r.spill?.saved;
    if (saved && !s.saved) beep(988, .24);
    s.saved = saved;
  }

  function watch(r, time, dt) {
    const s = seen.get(r), shell = r.kart.crash, c = r.crash || shell;
    const e = r.ejection?.flying && r.ejection;
    if (players.includes(r)) sounds(r, c || e, s);
    const tone = dustTone[r.surface] ?? 0xe3e8f3;
    if (c) {
      const rig = rigs.get(r.kart.id), base = shell && r.onFoot ? rig.under ?? r.base : r.base;
      if (s.crash !== c) {
        s.crash = c;
        s.hits = c.hits;
      }
      if (s.hits !== c.hits) {
        s.hits = c.hits;
        thump(r, base, c, time, tone);
        // Now and then a wheel goes for a run of its own.
        if (c.big && c.hits === 1 && (r.crashes + r.id) % 2 && !shell) releaseWheel(rig, scene, r.base, c.side, time);
      }
      // Nothing scrapes along while the race is paused.
      if (dt > 0 && c.leg && ["slide", "skate", "slap"].includes(c.leg.mode)) drag(base, c, time, tone, s);
    } else s.crash = null;
    if (e) {
      if (s.body !== e) {
        s.body = e;
        s.bumps = e.hits;
      }
      if (s.bumps !== e.hits) {
        s.bumps = e.hits;
        world.copy(r.base.position);
        for (let i = 0; i < 9; i++) put(1, world, .45, .5, tone, .4, time).v.set(spread(4), 1 + 2 * rand(), spread(4));
      }
    }
    // Stars round the head after a hard one, and a shower for a good save.
    const { spill } = r;
    if (spill && spill !== s.spill) {
      s.spill = spill;
      s.dizzy = spill.saved || !(s.count > 1) ? -Infinity : time + .85;
    }
    if (spill?.saved && s.sparkled !== spill) {
      s.sparkled = spill;
      for (let i = 0; i < 20; i++) {
        world.set(cos(i) * 1.3, .4 + rand(), sin(i) * 1.7).applyQuaternion(r.base.quaternion).add(r.base.position);
        put(2, world, .4 + .3 * rand(), .3 + .2 * rand(), i % 3 ? 0xffd23c : 0x7dfbe6, 1, time).v.set(cos(i) * 5, 3 + 4 * rand(), sin(i) * 5);
      }
    }
    if (s.dizzy > time && !r.onFoot) for (let i = 0; i < 4; i++) {
      const a = i * PI / 2 + time * 7;
      world.copy(r.neck);
      world.y += 1.15 + .08 * sin(a * 2);
      world.x += .72 * cos(a);
      world.z += .72 * sin(a);
      world.applyMatrix4(r.m.matrixWorld);
      const fade = min(1, (s.dizzy - time) * 4);
      light.put(2, world, null, .34 * fade, .34 * fade, i % 2 ? 0xffd23c : 0xffffff, fade, a);
    }
  }

  function draw(time, dt) {
    frames++;
    for (const r of racers) watch(r, time, dt);
    if (time < busy) for (const a of pool) {
      if (a.end <= time) continue;
      const fade = (a.end - time) / a.life, age = a.life * (1 - fade);
      world.copy(a.p).addScaledVector(a.v, a.mode === 0 ? 0 : age);
      if (a.mode === 0) road.put(0, a.p, a.v, a.width, 0, a.color, a.alpha * min(1, fade * 2));
      else if (a.mode === 1) {
        const wide = a.width * (.55 + min(1.7, age * 3.2));
        world.y -= a.v.y > 2.9 ? 9 * age * age : 0;
        road.put(1, world, null, wide, wide * .8, a.color, a.alpha * fade, a.angle + age);
      } else {
        world.y -= (a.mode === 2 ? 6 : 15) * age * age;
        axis.copy(a.v);
        axis.y -= 30 * age;
        const wide = a.width * Math.sqrt(fade);
        light.put(a.mode, world, a.mode === 3 ? axis : null, wide, wide, a.color, a.alpha * Math.sqrt(fade), a.angle + age * 4, a.mode === 3 ? .022 * fade : 0);
      }
    }
    bolts.visible = time < rolling;
    if (bolts.visible) {
      for (const [i, b] of loose.entries()) {
        const live = b.end > time;
        pen.scale.setScalar(live ? min(1, (b.end - time) * 5) : 0);
        if (live) {
          b.v.y -= 26 * dt;
          b.p.addScaledVector(b.v, dt);
          if (b.p.y < b.floor) {
            b.p.y = b.floor;
            b.v.y = abs(b.v.y) * .5;
            b.v.x *= .7;
            b.v.z *= .7;
          }
          pen.position.copy(b.p);
          const age = time - b.start;
          pen.rotation.set(b.spin.x * age, b.spin.y * age, b.spin.z * age);
        }
        pen.updateMatrix();
        bolts.setMatrixAt(i, pen.matrix);
      }
      bolts.instanceMatrix.needsUpdate = true;
    }
    light.commit();
    road.commit();
  }
  return {
    draw,
    dispose() {
      for (const rig of rigs.values()) mendWheel(rig);
      light.dispose();
      road.dispose();
      bolts.removeFromParent();
      bolts.geometry.dispose();
      bolts.material.dispose();
      bolts.dispose();
    },
  };
}
