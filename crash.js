import { hang, weight } from "./kart-ratings.js";
import { loseCombo } from "./tricks.js";
import { boost } from "./driving.js";
import { paceScale, way } from "./dynamics.js";
import { advance } from "./routes.js";
import { gridDepth } from "./starting-grid.js";
import { RAMP } from "./block-party.js";

// Karts and drivers thrown through the air. Each one is a small rigid body
// in the frame of the road: across, up and along, with its own spin. The
// ground pushes back at whichever corner arrives first. Everything here runs
// on the fixed tick from the race seed, and crash-view.js draws the result.
//
// Turns are axis times angle. The x axis points left, y up and z forward, as
// in the kart models, so a positive x turn is a forward roll and a positive
// z turn rolls over to the right.

const { PI, abs, sign, sqrt, hypot, min, max, sin, cos } = Math;
const tau = 2 * PI, gravity = 28;
const clamp = (n, low, high) => max(low, min(high, n));

// Thrown off the wheels. Nobody steers a kart in this state.
export const crashing = r => !!r.crash;
// Height of the kart's middle with all four wheels on the road.
export const riding = .95;
export const standing = 1.3;
export const longest = 2.2, protection = 1.5, saveWindow = .25;

// Points that can touch the ground, from the middle of the body. The fourth
// number is a radius. Wheels, bumpers, roof and the driver's head.
const kartShape = [
  [.93,-.95,1.22,0], [-.93,-.95,1.22,0], [.93,-.95,-1.22,0], [-.93,-.95,-1.22,0],
  [.98,-.3,1.8,0], [-.98,-.3,1.8,0], [.98,-.3,-1.8,0], [-.98,-.3,-1.8,0],
  [.62,.62,-.1,0], [-.62,.62,-.1,0], [0,.72,.1,.6],
];
const bodyShape = [[0,.68,.03,.6], [0,-.2,0,.36], [.22,-1.12,.1,.18], [-.22,-1.12,.1,.18]];
const gyration = .9; // Radius of gyration squared, the same about every axis.

// Quaternion and vector helpers. They write into the first argument, so a
// field of twelve tumbling karts allocates nothing per tick.
function product(out, a, b) {
  const ax = a[0], ay = a[1], az = a[2], aw = a[3], bx = b[0], by = b[1], bz = b[2], bw = b[3];
  out[0] = aw*bx + ax*bw + ay*bz - az*by;
  out[1] = aw*by - ax*bz + ay*bw + az*bx;
  out[2] = aw*bz + ax*by - ay*bx + az*bw;
  out[3] = aw*bw - ax*bx - ay*by - az*bz;
  return out;
}
function turned(out, v, amount) {
  return twisted(out, v[0], v[1], v[2], amount);
}
function twisted(out, x, y, z, amount) {
  const angle = hypot(x, y, z) * amount, s = angle ? sin(angle / 2) / (angle / amount) : 0;
  out[0] = x * s; out[1] = y * s; out[2] = z * s; out[3] = cos(angle / 2);
  return out;
}
function rotated(out, q, x, y, z) {
  const a = q[0], b = q[1], c = q[2], w = q[3];
  const tx = 2 * (b*z - c*y), ty = 2 * (c*x - a*z), tz = 2 * (a*y - b*x);
  out[0] = x + w*tx + b*tz - c*ty;
  out[1] = y + w*ty + c*tx - a*tz;
  out[2] = z + w*tz + a*ty - b*tx;
  return out;
}
function copy(out, from) {
  for (let i = 0; i < from.length; i++) out[i] = from[i];
  return out;
}
const spare = [0,0,0,1], step = [0,0,0,1], guess = [0,0,0,1], extra = [0,0,0,1], arrow = [0,0,0], aim = [0,0,0], point = [0,0,0];

// How high the middle sits when the body rests on the ground this way up.
function support(q, shape) {
  let height = 0;
  for (let i = 0; i < shape.length; i++) {
    const p = shape[i];
    height = max(height, p[3] - rotated(point, q, p[0], p[1], p[2])[1]);
  }
  return height;
}
const upright = q => 1 - 2 * (q[0]*q[0] + q[2]*q[2]);

// Mix the race seed, the seat and the count of its crashes. The same race
// always throws the same kart the same way, and no two crashes match.
function dice(seed, seat, count) {
  let key = (seed ^ Math.imul(seat + 1, 0x9e3779b9) ^ Math.imul(count + 7, 0xb5297a4d)) >>> 0;
  return () => {
    key = (key + 0x6d2b79f5) >>> 0;
    let n = Math.imul(key ^ key >>> 15, key | 1);
    n ^= n + Math.imul(n ^ n >>> 7, n | 61);
    return ((n ^ n >>> 14) >>> 0) / 4294967296;
  };
}

// One line per way to go. air is the first arc in seconds. turns are whole
// turns in that arc about the axle, the vertical and the road, before the
// direction of the hit and the dice bend them. shove is sideways speed.
// A level kart whirls flat, so it never comes down on its roof.
// Karts hit from the front go over backwards.
const ways = {
  bump:     { air: .56, turns: [.12, .5, .5], shove: 3.4 },
  spin:     { air: .56, turns: [.1, 1, .16], shove: 3 },
  cube:     { air: .66, turns: [.9, .3, .4], shove: 3, facing: true },
  tumble:   { air: .68, turns: [.12, .2, 1], shove: 4.5 },
  peck:     { air: .92, turns: [1.5, .16, .12], shove: 2, big: true, facing: true },
  bell:     { air: .6, turns: [.2, .85, .3], shove: 1.5 },
  corn:     { air: .64, turns: [.5, .2, .85], shove: 4 },
  twister:  { air: 1.02, turns: [.2, 1.9, .25], shove: 2, big: true, level: true },
  prickle:  { air: .74, turns: [-1, .12, .1], shove: 2 },
  pumpkin:  { air: .86, turns: [.2, .3, 1], shove: 3.5, big: true, spring: .84 },
  mud:      { air: .7, turns: [1, 0, 0], shove: 4, big: true, first: "skate" },
  mallet:   { air: .98, turns: [2, .2, .06], shove: .6, big: true, first: "flat" },
  balloon:  { air: .9, turns: [.15, .3, 1.5], shove: 5.5, big: true },
  barrel:   { air: 1, turns: [1.6, .12, .14], shove: 2.6, big: true },
  pad:      { air: .94, turns: [-.8, .7, .8], shove: 3.5, big: true },
  storm:    { air: 1.16, turns: [.06, 2.9, .1], shove: .8, big: true, level: true },
  peanut:   { air: .4, turns: [.03, .1, .12], shove: 1.5, big: true, first: "loop" },
  shot:     { air: .56, turns: [.1, .35, 1], shove: 5 },
  wreck:    { air: 1.06, turns: [.35, .4, 2], shove: 4, big: true, last: true },
};
// In the order of items in pickups.js. Boosts and shields throw nobody.
export const itemThrow = ["cube", "mud", "tumble", , "peck", , "bell", "corn", "twister", , , "prickle", "pumpkin",
  "mallet", "balloon", "barrel", "pad", "storm"];
const cheers = { mallet: "Boing!", storm: "Helicopter!", twister: "Whirlybird!", peanut: "Loop the loop!" };
const flips = [, , "Double flip!", "Triple flip!"];

// Shown to that player only, over the road or in their own pane.
export function notice(r, message, time) {
  r.kartNote = message;
  r.noteUntil = time + 1.1;
}

// Close to a star hoop a crash would leave too little road to reach it.
export const onApproach = r => r.nextStation?.type === RAMP && r.nextStation.d - r.d < 40;

export function canThrow(r, time) {
  return !(r.crash || r.ejection || r.onFoot || r.exploring || r.air > 0 || r.rail || r.ramp || r.finished != null ||
    r.shield > time || r.safeUntil > time || !r.driverHP || !r.kart?.hp || onApproach(r));
}

function body(shape, time, legs, y) {
  return { start: time, shape, legs, at: -1, t: 0, y, py: y, q: [0,0,0,1], p: [0,0,0,1], from: [0,0,0,1],
    w: [0,0,0], fix: [0,0,0], vx: 0, vy: 0, base: y, done: 0, flips: 0, over: false, hits: 0, hitAt: -1, hitSpeed: 0 };
}

const total = legs => legs.reduce((sum, leg) => sum + leg.time, 0);

// Choose the arcs, slides and hops up front. Only their spin changes when
// the body meets the ground, so every crash ends on time.
function journey(style, heavy, floaty, roll) {
  const lift = clamp(sqrt(floaty / heavy), .86, 1.14);
  const air = style.air * lift * (.95 + .1 * roll());
  const legs = [];
  if (style.first === "flat") legs.push({ mode: "flat", time: .24 });
  if (style.first === "skate") legs.push({ mode: "skate", time: .36 + .08 * roll() });
  if (style.first === "loop") legs.push({ mode: "loop", time: (.68 + .14 * roll()) * lift,
    radius: (2 + .8 * roll()) * lift, lean: 1.5 * (roll() - .5), twist: 1.2 * (roll() - .5) });
  const pick = style.first === "loop" ? 1 : roll();
  const arc = { mode: "fly", time: air, throw: true, land: "wheels", face: style.big ? 1.2 : .7 };
  legs.push(arc);
  if (style.last) {
    // An empty kart keeps bouncing until it runs out of road.
    if (pick < .4) {
      arc.land = "roof";
      legs.push({ mode: "slide", time: .3 }, { mode: "fly", time: .44, land: "wheels", face: .4 });
    } else {
      arc.land = "corner";
      legs.push({ mode: "fly", time: .48, land: "corner" }, { mode: "fly", time: .26, land: "wheels", face: .4 });
    }
  } else if (!style.big) {
    if (pick < .3) {
      arc.land = "edge";
      arc.time -= .06;
      legs.push({ mode: "slide", time: .2 }, { mode: "slap", time: .15 });
    } else if (pick < .7) {
      arc.land = "corner";
      arc.time -= .04;
      legs.push({ mode: "fly", time: .24 + .05 * roll(), land: "wheels", face: .3 });
    }
  } else if (pick < .24 && !style.first && !style.level) {
    arc.land = "roof";
    legs.push({ mode: "slide", time: .26 + .08 * roll() }, { mode: "fly", time: .45, land: "wheels", face: .35 });
  } else if (pick < .44) {
    arc.land = "edge";
    legs.push({ mode: "slide", time: .3 + .12 * roll() }, { mode: "slap", time: .17 });
  } else if (pick < 1) {
    arc.land = "corner";
    legs.push({ mode: "fly", time: style.spring ? air * style.spring : .38 + .1 * roll(), land: "wheels", face: .35 });
  }
  legs.push({ mode: "rock", time: .15 });
  // A light kart thrown high has the least time to spare.
  arc.time -= max(0, total(legs) - 2.1);
  return legs;
}

// Side is the way the push goes, from -1 left to 1 right. Along is the same
// for forward. K is the body that flies.
export function throwKart(r, time, kind, { side = 0, along = 1, paint, k = r, lift = 0 } = {}) {
  const style = ways[kind] ?? ways.bump, id = r.kart?.id ?? r.id, heavy = weight(id);
  r.crashes = (r.crashes ?? 0) + 1;
  const roll = dice(r.fate ?? 0, r.count ?? r.id ?? 0, r.crashes);
  const c = body(kartShape, time, journey(style, heavy, hang(id), roll), riding + lift);
  const s = abs(side) > .12 ? sign(side) : roll() < .5 ? -1 : 1;
  const turn = style.facing && along < 0 ? -1 : 1, spin = clamp(1 / sqrt(heavy), .88, 1.12);
  const odd = () => .84 + .32 * roll(), stray = () => .34 * (roll() - .5);
  c.kind = kind;
  c.paint = paint;
  c.turns = [
    (turn * style.turns[0] * odd() + stray()) * spin,
    (-s * style.turns[1] * odd() + stray()) * spin,
    (s * style.turns[2] * odd() + stray()) * spin,
  ];
  c.side = s;
  c.dir = way(r);
  c.speed = r.v;
  c.big = !!style.big;
  // A heavy kart carries more of its speed out the other side.
  c.keep = clamp(.47 + .2 * (heavy - 1) + .14 * (roll() - .5) + (style.big ? -.03 : .05), .36, .59);
  c.vx = s * style.shove * (.5 + .5 * min(1, abs(side))) * (.8 + .4 * roll()) / heavy + .3 * (r.lateral || 0);
  c.total = total(c.legs);
  c.passed = kind === "spin" || kind === "bump";
  c.tapAt = c.touch = -Infinity;
  c.early = 0;
  // Start from the way the kart was already pointing.
  twisted(c.q, 0, -((r.heading || 0) + .74 * (r.yaw || 0)), 0, 1);
  copy(c.p, c.q);
  loseCombo(r);
  Object.assign(r, {
    slide: 0, charge: 0, level: 0, load: 0, boost: 0, turboEnd: 0, catchTime: 0, draft: 0, driftLanding: false,
    driftInput: 0, preloadDrift: false, edgeSide: 0, lateral: 0, heading: 0, yaw: 0, turn: 0, acceleration: 0,
    sideForce: 0, bump: 0, braking: false, hopping: false, sideHop: 0,
    jump: time, spill: null, rock: null,
  });
  if (k === r) r.air = c.total;
  k.crash = c;
  return c;
}

// The paint knockout. The shell cartwheels on without its driver and comes
// to rest on the road, where the driver runs back to it. Paint can catch a
// kart in the middle of a jump, so it starts from up there.
export function throwShell(r, time, push) {
  const c = throwKart(r, time, "wreck", { ...push, k: r.kart, lift: r.height || 0 });
  c.carry = clamp(c.speed * .24, 4, 13);
  c.keep = 0;
  r.air = 0;
  return c;
}

// Where a driver goes. They come out of the top of a rolling kart, bounce
// on whatever arrives first, slide to a stop and kip back up.
export const hangOn = .14;
export function throwDriver(r, time, side, speed) {
  r.crashes = (r.crashes ?? 0) + 1;
  const roll = dice(~(r.fate ?? 0), r.count ?? r.id ?? 0, r.crashes);
  const e = body(bodyShape, time, [
    { mode: "fly", time: .98 + .08 * roll(), throw: true, land: "lying" },
    { mode: "fly", time: .34 + .06 * roll(), land: "lying" },
    { mode: "slide", time: .1 },
    { mode: "fly", time: .27, land: "wheels", face: .2, kip: true },
  ], standing + (r.height || 0) + (r.onFoot ? 0 : .65));
  e.turns = [-1.6 - .7 * roll(), .5 * (roll() - .5), side * (.3 + .5 * roll())];
  e.side = side;
  e.vx = side * 4.5;
  e.vd = speed;
  return e;
}
export function driverStep(e, time, dt) {
  const event = moveBody(e, time, dt, e.vx, e.vd);
  if (event === "landed") {
    e.vx *= .36;
    e.vd *= .36;
  }
  return event === "done";
}

function begin(c, late, impact) {
  const leg = c.leg = c.legs[++c.at];
  if (!leg) return false;
  c.t = late;
  copy(c.from, c.q);
  c.base = c.y;
  c.fix.fill(0);
  if (leg.throw) {
    for (let i = 0; i < 3; i++) c.w[i] = c.turns[i] * tau / leg.time;
    if (c.kind === "mud") c.w[0] *= c.dir;
  } else if (leg.mode === "fly") {
    if (impact) bounce(c, impact);
    if (leg.kip) c.w.fill(0);
    else if (upright(c.q) < -.3) {
      // Down on its back: one good kick rolls it over the short way.
      c.w[0] = c.w[1] = 0;
      c.w[2] = c.side * PI / leg.time;
    }
    const most = min(12.5, 1.05 * tau / leg.time), now = hypot(...c.w);
    if (now > most) for (let i = 0; i < 3; i++) c.w[i] *= most / now;
  } else if (leg.mode === "skate") {
    c.w[0] = c.w[2] = 0;
    c.w[1] = -c.side * 1.75 / leg.time;
  } else if (leg.mode === "loop") {
    c.w[0] = -c.dir * tau / leg.time;
    c.w[1] = leg.twist / leg.time;
    c.w[2] = leg.lean / leg.time;
  } else if (leg.mode === "slide") {
    // Spinning on its roof, or balanced on two wheels.
    const flat = abs(upright(c.q)) > .8;
    c.w[0] = c.w[2] = 0;
    c.w[1] = flat ? clamp(c.w[1], -6, 6) || c.side * 3 : c.w[1] * .12;
  } else c.w.fill(0);
  if (leg.land || leg.mode === "slap" || leg.mode === "rock") land(c, leg);
  if (leg.mode === "fly") {
    turned(spare, c.w, leg.time);
    product(guess, spare, c.from);
    product(spare, turned(step, c.fix, 1), guess);
    leg.end = support(spare, c.shape);
    c.vy = (leg.end - c.y) / leg.time + gravity * leg.time / 2;
  }
  return true;
}

// Push back through the lowest corner. The push up lifts and tips the body,
// and the road dragging at that corner pitches it the way it was going.
function bounce(c, { down, across, along }) {
  let low = Infinity, x = 0, y = 0, z = 0;
  for (const [px,py,pz,radius] of c.shape) {
    rotated(point, c.q, px, py, pz);
    if (point[1] - radius < low) { low = point[1] - radius; [x,y,z] = point; y -= radius; }
  }
  const [wx,wy,wz] = c.w;
  const vx = -across + wy*z - wz*y, vy = down + wz*x - wx*z, vz = along + wx*y - wy*x;
  const lift = -1.4 * min(0, vy) / (1 + (x*x + z*z) / gyration);
  const slip = hypot(vx, vz), drag = min(.3 * lift, slip / (1 + (x*x + y*y + z*z) / gyration));
  const jx = slip ? -vx / slip * drag : 0, jz = slip ? -vz / slip * drag : 0;
  // Half the old spin survives the scrape.
  c.w[0] = .55 * wx + (y*jz - z*lift) / gyration;
  c.w[1] = .55 * wy + (z*jx - x*jz) / gyration;
  c.w[2] = .55 * wz + (x*lift - y*jx) / gyration;
}

// The way up a landing wants, for a body that would arrive like this.
function wanted(c, want, q) {
  rotated(arrow, q, 0, 1, 0);
  aim[0] = 0; aim[1] = want === "roof" ? -1 : 1; aim[2] = 0;
  if (want === "edge") {
    // Up on two wheels, on whichever side is already lower. Those are the
    // left or right wheels of the kart, whichever way it is facing.
    rotated(point, q, 0, 0, 1);
    const flat = hypot(point[0], point[2]) || 1, x = point[2] / flat, z = -point[0] / flat;
    const lean = arrow[0] * x + arrow[2] * z, s = (abs(lean) > .15 ? sign(lean) : -c.side) * sin(.92);
    aim[0] = s * x; aim[1] = cos(.92); aim[2] = s * z;
  } else if (want === "lying") {
    const flat = hypot(arrow[0], arrow[2]);
    aim[0] = flat ? arrow[0] / flat : 0; aim[1] = 0; aim[2] = flat ? arrow[2] / flat : 1;
  }
}

// The smallest extra turn that brings the body down as planned from there.
// It goes into step, and its size comes back.
function correct(c, want, face, q) {
  wanted(c, want, q);
  let angle = Math.acos(clamp(arrow[0]*aim[0] + arrow[1]*aim[1] + arrow[2]*aim[2], -1, 1));
  // A corner landing keeps some of its tilt, so one corner digs in first.
  if (want === "corner") angle = max(0, angle - .85);
  let x = arrow[1]*aim[2] - arrow[2]*aim[1], y = arrow[2]*aim[0] - arrow[0]*aim[2], z = arrow[0]*aim[1] - arrow[1]*aim[0];
  const size = hypot(x, y, z);
  if (size < 1e-6) { x = angle > 1 ? 1 : 0; y = z = 0; } else { x /= size; y /= size; z /= size; }
  twisted(step, x * angle, y * angle, z * angle, 1);
  if (face != null) {
    // Bring the nose back towards the road, a little on each landing.
    product(spare, step, q);
    rotated(point, spare, 0, 0, 1);
    const off = Math.atan2(point[0], point[2]);
    product(extra, twisted(spare, 0, clamp(off, -face, face) - off, 0, 1), step);
    copy(step, extra);
  }
  if (step[3] < 0) for (let i = 0; i < 4; i++) step[i] *= -1;
  return 2 * Math.acos(min(1, step[3]));
}

// Help it down the right way up. Spin a little faster or slower where that
// is enough, then add the rest as one steady extra turn.
function land(c, leg) {
  const want = leg.land ?? "wheels", flying = leg.mode === "fly";
  const face = leg.face ?? (flying ? null : leg.mode === "slap" ? .5 : 0);
  let scale = 0;
  if (flying) {
    let best = Infinity;
    const spin = hypot(...c.w) * leg.time;
    // The first arc has to look like the hit. Later hops may give up spin.
    for (let s = leg.throw ? .75 : .1; s < (leg.throw ? 1.31 : 1.01); s += .1) {
      const cost = correct(c, want, face, product(guess, turned(spare, c.w, leg.time * s), c.from)) + .45 * spin * abs(s - 1);
      if (cost < best) { best = cost; scale = s; }
    }
    for (let i = 0; i < 3; i++) c.w[i] *= scale;
  }
  const angle = correct(c, want, face, product(guess, turned(spare, c.w, leg.time), c.from));
  const s = sin(angle / 2);
  for (let i = 0; i < 3; i++) c.fix[i] = s > 1e-7 ? step[i] * angle / s : 0;
}

// One tick of the body. Returns "landed" on the tick it meets the ground
// after an arc, and "done" once it has come to rest.
function moveBody(c, time, dt, across = 0, along = 0) {
  copy(c.p, c.q);
  c.py = c.y;
  if (c.at < 0) begin(c, 0);
  c.t += dt;
  let event;
  const { leg } = c, u = min(1, c.t / leg.time), t = u * leg.time;
  const ease = leg.mode === "slap" ? u * u : leg.mode === "rock" ? 1 - (1 - u) ** 2 : u;
  turned(spare, c.w, t);
  product(guess, spare, c.from);
  product(c.q, turned(step, c.fix, ease), guess);
  const size = sqrt(c.q[0] ** 2 + c.q[1] ** 2 + c.q[2] ** 2 + c.q[3] ** 2);
  for (let i = 0; i < 4; i++) c.q[i] /= size;
  const floor = support(c.q, c.shape);
  if (leg.mode === "fly") c.y = max(floor, c.base + (c.vy - gravity * t / 2) * t);
  else if (leg.mode === "loop") c.y = max(floor, c.base + leg.radius * (1 - cos(tau * u)));
  else c.y = floor;
  const up = upright(c.q);
  if (!c.over && up < -.35) c.over = true;
  else if (c.over && up > .35) { c.over = false; c.flips++; }
  if (u < 1) return;
  let impact;
  if (leg.mode === "fly" || leg.mode === "slap" || leg.mode === "loop") {
    impact = { down: leg.mode === "fly" ? c.vy - gravity * leg.time : -4, across, along };
    // The spin it arrives with is the plan plus the help it had.
    rotated(arrow, turned(spare, c.fix, 1), c.w[0], c.w[1], c.w[2]);
    for (let i = 0; i < 3; i++) c.w[i] = arrow[i] + c.fix[i] / leg.time;
    c.hits++;
    c.hitAt = time;
    c.hitSpeed = -impact.down;
    event = "landed";
  }
  return begin(c, c.t - leg.time, impact) ? event : "done";
}

// Carry a kart along the road it was on. It never leaves the pavement for
// good, takes a fork in the air or passes the finish.
function carry(route, b, forward, sideways) {
  if (b.exploring) {
    // Out in a field a kart only ever goes up and down.
    return;
  }
  b.x += sideways;
  const edge = b.cut ? 2.6 : 5.5, over = abs(b.x) - edge;
  if (over > 0) b.x -= sign(b.x) * min(over, .1);
  if (forward >= 0) advance(route, b, forward, false);
  else b.d = max(b.cut ? b.cut.start : -gridDepth, b.d + forward * (b.cut?.ratio ?? 1));
  if (!b.cut && b.d > route.length - .05) b.d = route.length - .05;
}

// Aim one leg at open road: inside the lane, short of the finish and the
// run-up to a hoop, and beside any ramp or rail it could come down on.
function aimLeg(route, r, b, c) {
  const { leg } = c, left = c.total - c.done, edge = b.cut ? 2.3 : 5.1;
  let goal = clamp(b.x + c.vx * leg.time * paceScale, -edge, edge);
  let room = Infinity;
  if (!b.cut) room = route.length - .6 - b.d;
  // An empty kart stays on the branch its driver has to run back along.
  else if (c.carry != null) room = b.cut.end - .3 - route.wrap(b.d);
  const s = r.nextStation;
  if (s?.type === RAMP && s.d > b.d) room = min(room, max(0, s.d - 16 - b.d));
  // Lose the speed over the crash, most of it on the first landing.
  const early = clamp(1 - c.done / c.total, 0, 1);
  const pace = c.carry != null ? c.carry * early : c.speed * (c.keep + (.84 - c.keep) * early * early);
  const run = (r.run ?? 1) * paceScale;
  c.along = c.dir > 0 ? min(pace, max(0, room) / max(.05, left * run * (b.cut?.ratio ?? 1))) : pace;
  if (!b.cut && c.dir > 0) {
    const from = route.wrap(b.d), at = from + c.along * left * run;
    for (const p of route.pads ?? []) {
      if (p.type === "crate" || at < p.d - 1 || from > p.d + (p.type === "rail" ? p.size : 7) || abs(goal - p.x) > 3.2) continue;
      const side = goal > p.x ? 1 : -1;
      goal = abs(p.x + side * 3.3) <= 5.5 ? p.x + side * 3.3 : p.x - side * 3.3;
    }
  }
  c.vx = clamp((goal - b.x) / (leg.time * paceScale), -13, 13);
}

function travel(route, r, b, c, dt) {
  let along = c.along;
  const { leg } = c;
  // Round the loop: up, over the top and back to where it started, on top
  // of a steady drift down the road.
  if (leg.mode === "loop") along = .55 * along + leg.radius / (paceScale * dt) *
    (sin(tau * min(1, (c.t + dt) / leg.time)) - sin(tau * c.t / leg.time));
  carry(route, b, c.dir * along * paceScale * (r.run ?? 1) * dt, c.vx * paceScale * dt);
  return along;
}

// One fixed tick of a crashing kart. The caller skips everything else that
// moves or steers it.
export function crashStep(route, r, time, dt) {
  const c = r.crash;
  if (c.at < 0) begin(c, 0);
  if (c.aimed !== c.at) { aimLeg(route, r, r, c); c.aimed = c.at; }
  const { leg } = c;
  const along = travel(route, r, r, c, dt);
  r.travel = (r.travel || 0) + c.dir * along * dt * paceScale;
  r.v = clamp(along, 0, c.speed);
  const event = moveBody(c, time, dt, c.vx, c.dir * along);
  c.done = min(c.total, c.done + dt);
  r.height = max(0, c.y - riding);
  r.air = max(dt, c.total - c.done);
  if (event === "landed") {
    c.vx *= .5;
    // Right way up and the jump button just in time: stick the landing.
    if (upright(c.q) > .45 && leg.land !== "edge" || c.leg.mode === "rock") {
      c.touch = time;
      if (time - c.tapAt <= saveWindow + 1e-9) stick(r, time);
      // Caught just after an earlier bounce. This is the last one.
      else if (c.saved) settle(c);
    }
  }
  if (event === "done" || time - c.start >= longest - 1e-9) finish(r, c, time);
}

// The same for the empty shell of a knocked out kart.
export function shellStep(route, r, time, dt) {
  const b = r.kart, c = b.crash;
  if (c.at < 0) begin(c, 0);
  if (c.aimed !== c.at) { aimLeg(route, r, b, c); c.aimed = c.at; }
  c.d = b.d;
  c.x = b.x;
  const along = travel(route, r, b, c, dt);
  const event = moveBody(c, time, dt, c.vx, c.dir * along);
  c.done = min(c.total, c.done + dt);
  if (event === "landed") c.vx *= .5;
  if (event === "done") {
    b.crash = null;
    b.landed = time;
  }
}

function finish(r, c, time) {
  const keep = c.saved ? .75 : c.keep;
  Object.assign(r, { crash: null, air: 0, height: 0, v: c.speed * keep, lateral: c.vx * .3,
    landed: time, impactSpeed: clamp(c.hitSpeed * .8, 4, 11), safeUntil: max(r.safeUntil || 0, time + protection),
    spill: { at: max(c.touch, c.start), speed: c.speed, saved: !!c.saved, early: c.early } });
  if (c.saved) return kick(r, time);
  const cheer = c.flips > 3 ? "Mega flip!" : flips[c.flips] ?? cheers[c.kind];
  if (cheer) notice(r, cheer, time);
}

// Stick the landing: the kart snaps onto its wheels, whatever was to come.
function settle(c) {
  c.legs.splice(c.at--, c.legs.length, { mode: "rock", time: .1 });
  begin(c, 0);
  c.total = c.done + .1;
}
function praise(r, time) {
  r.cheer = time;
  notice(r, "Nice save!", time);
}
function stick(r, time) {
  r.crash.saved = true;
  settle(r.crash);
  praise(r, time);
}

function kick(r, time) {
  r.v = max(r.v, .75 * r.spill.speed);
  // Barely moving, there is nothing to boost.
  if (r.v > 4) boost(r, time, 45, .7);
}

// Jump within a quarter of a second of touchdown, on either side of it. One
// press too early is forgiven. After that there is no saving this one, so
// hammering the button gets nobody anywhere.
export function catchLanding(r, time) {
  const c = r.crash;
  if (c) {
    if (c.saved) return true;
    const down = time - c.touch <= saveWindow + 1e-9;
    if (!down && untilWheels(c) > saveWindow + 1e-9) c.early++;
    else if (c.early > 1) return true;
    else if (!down) c.tapAt = time;
    else if (c.leg.mode === "rock") stick(r, time);
    else {
      // Already on the way up again. Finish this hop, then no more.
      c.saved = true;
      praise(r, time);
    }
    return true;
  }
  const s = r.spill;
  if (!s || s.saved || s.early > 1 || time - s.at > saveWindow + 1e-9 || r.air || r.finished != null) return false;
  s.saved = true;
  kick(r, time);
  praise(r, time);
  return true;
}
// Seconds until the wheels next meet the road. A landing on the roof or up on
// two wheels does not count, the drop that follows it does.
function untilWheels(c) {
  let left = -c.t;
  for (let i = max(0, c.at); i < c.legs.length; i++) {
    const { mode, land, time } = c.legs[i];
    left += time;
    if (mode === "slap" || mode === "loop" || mode === "fly" && land !== "roof" && land !== "edge") return left;
  }
  return Infinity;
}
// When to call for it. A child needs a moment longer than the window.
export function landingSoon(r) {
  const c = r.crash;
  return !!c && !c.saved && c.early < 2 && untilWheels(c) < .42;
}
export const crashPrompt = r => landingSoon(r) ? "Save it! · Space" : "Whoa!";

// The size of a hit from paint. Everything shoves and rocks the kart. A big
// one from the right side sends it over.
export function jolt(r, marker, time, { side = 0, along = 0, paint } = {}) {
  const push = (marker.push ?? 2) / weight(r.kart.id);
  if (marker.pop && push > 5.5 && canThrow(r, time)) {
    throwKart(r, time, "shot", { side, along, paint });
    return;
  }
  if (r.crash) return;
  if (!r.exploring && !r.rail && !r.ramp) r.lateral = (r.lateral || 0) + side * push * .8;
  // From behind it helps a little, from the front it slows a little.
  const speed = r.v + way(r) * along * push * .3;
  if (r.v > 1) r.v = clamp(speed, 0, max(r.v, r.topSpeed ?? speed));
  r.rock = { at: time, side, along, size: clamp(push * .13, .08, .62) };
}

// A heavy kart that runs into a much lighter one at speed. Never at 50cc.
const reach = (a, b) => abs(a.d - b.d) / (a.cut?.ratio ?? 1);
const nudge = other => other.count % 2 ? "spin" : "bump";
export function ram(a, b, time, wa = weight(a.kart.id), wb = weight(b.kart.id)) {
  const [heavy, light, ratio] = wa > wb ? [a, b, wa / wb] : [b, a, wb / wa];
  if (!(heavy.cc >= 100) || ratio < 1.3 || reach(a, b) > 3 || abs(a.x - b.x) > 1.9) return false;
  const ahead = sign(light.d - heavy.d), speed = ahead * way(heavy) * heavy.v;
  if (speed < 20 || speed - ahead * way(light) * light.v < 8 || heavy.crash || !canThrow(light, time)) return false;
  throwKart(light, time, nudge(light), { side: clamp(light.x - heavy.x, -1, 1), along: ahead });
  return true;
}

// A kart coming down on another passes on one small pop, and that is all.
export function passOn(r, racers, time) {
  const c = r.crash;
  if (!c || c.passed || r.height > 1.5) return;
  for (const other of racers) {
    if (other === r || other.cut !== r.cut || reach(r, other) > 3.1 || abs(r.x - other.x) > 2 || !canThrow(other, time)) continue;
    c.passed = true;
    throwKart(other, time, nudge(other), { side: clamp(other.x - r.x, -1, 1), along: sign(other.d - r.d) || 1 });
    return other;
  }
}
