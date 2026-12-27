import { boost, onGrass } from "./driving.js";
import { integrateArc, launchArc, paceScale } from "./dynamics.js";
import { hang } from "./kart-ratings.js";
import { crashing } from "./crash.js";
import { RAMP, GATES } from "./block-party.js";
import { tricks, flips, grabs, grinds, manual, powerSlide, whole, rolls,
  signature, command, nextFlip } from "./trick-table.js";

// Everything a kart does off its four wheels. A press picks a trick, the
// trick before it decides what that turns into, and all of it runs up one
// combo until the wheels have been back on the road for a moment.
export const linkTime = 0.6;
// A press in the air waits for the release. A short one is a flip. Still
// held on this tick, it is a grab for as long as the button stays down.
export const holdTicks = 8;
const lateAir = 0.35, tickPoints = 6;
const manualMost = 75, slideWindow = 12, slideTicks = 18;
const tiers = [12, 24, 36], tierAir = [0.52, 0.74, 0.96];
const plainAir = 0.84, bigAir = 1.1, railAir = 0.26;
// What a combo pays when the kart did all of it by itself.
export const lazyShare = 0.6;
export const starFull = 6000, starMost = 2000, starAir = 0.55;

export const boostSeconds = points => Math.min(2.4, 0.2 + 0.0135 * Math.sqrt(points));
export const comboScore = combo => Math.floor(combo.sum) * combo.kinds;
const comboText = combo => combo.list.map(({ id }) => tricks[id].name).join(" + ");

// The same trick again gives half its points and nothing on top.
function tally(combo) {
  const { list } = combo;
  combo.sum = combo.kinds = 0;
  for (let i = 0; i < list.length; i++) {
    let again = false;
    for (let j = 0; j < i && !again; j++) again = list[j].id === list[i].id;
    combo.sum += list[i].points * (again ? 0.5 : 1);
    if (!again) combo.kinds++;
  }
}
function credit(r, id, small = false, asked = true) {
  const combo = r.combo ??= { list: [], sum: 0, kinds: 0, gap: 0, paid: 0, base: 0, asked: false };
  combo.asked ||= asked;
  // The same little hop again scores, but cannot keep a combo going for a
  // whole lap of drumming on the button.
  if (!small || !combo.list.some(entry => entry.id === id)) combo.gap = 0;
  const entry = { id, points: tricks[id].points, ticks: 0 };
  combo.list.push(entry);
  tally(combo);
  return entry;
}
// Held tricks go on scoring ten times a second. A hit on the rail takes the
// combo, but the ride to its end stays.
function hold(r, entry, points) {
  if (!r.combo || ++entry.ticks % tickPoints) return;
  entry.points += points;
  tally(r.combo);
}
function strike(r, entry) {
  const { list } = r.combo;
  const i = list.indexOf(entry);
  if (i >= 0) list.splice(i, 1);
  if (list.length) tally(r.combo);
  else r.combo = null;
}

function pay(r, time, points) {
  const { combo } = r, due = boostSeconds(points) * (combo.asked ? 1 : lazyShare) - combo.paid;
  if (due < 0.02) return;
  const root = Math.sqrt(points);
  combo.paid += due;
  boost(r, time, Math.min(58, 42 + 0.22 * root), due, Math.min(2.5, 0.04 * root));
}
// Every ramp pays for what was done above it. So a long line is worth at
// least as much as the same jumps one by one, and its end pays on top.
function payRamp(r, time) {
  const { combo } = r;
  if (combo.base) combo.paid = 0;
  pay(r, time, combo.sum - combo.base);
  combo.base = combo.sum;
}
// The last thing that happened to a combo, for the screen to shout about.
function call(r, kind, combo, times = combo.kinds) {
  r.comboCall = { kind, at: r.comboTime ?? 0, text: comboText(combo),
    sum: Math.floor(combo.sum), times, score: Math.floor(combo.sum) * times };
}
const nothing = { list: [], sum: 0, kinds: 0 };
export function bankCombo(r, time, { paid = true, times, kind = "bank" } = {}) {
  const combo = r.combo ?? (kind === "sketchy" ? nothing : null);
  if (!combo) return;
  const score = Math.floor(combo.sum) * (times ?? combo.kinds);
  if (paid) pay(r, time, score);
  r.combo = null;
  call(r, kind, combo, times);
  if (score > (r.bestCombo?.score ?? 0))
    r.bestCombo = { score, count: combo.list.length, text: comboText(combo) };
  r.star = Math.min(starFull, (r.star ?? 0) + Math.min(score, starMost));
}
// A crash takes the points that were not banked yet.
export function loseCombo(r) {
  if (r.combo) call(r, "bail", r.combo);
  r.combo = null;
  dropTricks(r);
}
export function dropTricks(r) {
  r.stunts = r.grab = r.press = r.release = null;
  r.chain = r.manual = r.spun = 0;
  r.landHold = r.offRamp = r.offRail = r.sprung = r.afterGrab = false;
}

// Once a tick for every racer, before anyone moves.
export function tendCombo(r, time, dt, down = false) {
  r.comboTime = time;
  if (r.comboCall && time - r.comboCall.at > 2.4) r.comboCall = null;
  if (down || crashing(r)) {
    if (r.combo || r.stunts || r.manual || r.grab) loseCombo(r);
    return;
  }
  // The line and the door both close a combo. Neither pays a boost.
  if (r.onFoot || r.finished != null) {
    if (r.combo || r.manual) {
      bankCombo(r, time, { paid: false });
      r.manual = 0;
    }
    return;
  }
  // Only a slide the driver keeps up counts, and only inside a combo.
  if (r.slide) {
    r.slideAge = (r.slideAge || 0) + 1;
    if (r.combo && r.slideAge === slideTicks) credit(r, powerSlide);
  } else r.slideAge = 0;
  if (!r.combo || r.slide || r.air || r.rail || r.ramp || r.manual) return;
  if ((r.combo.gap += dt) >= linkTime - 1e-9) bankCombo(r, time);
}

export function hop(r, time, side = 0) {
  if (
    time < 0 ||
    r.air > 0 ||
    r.ramp ||
    r.rail ||
    r.hopping ||
    r.slide
  )
    return false;
  r.sideHop = side;
  r.hopFromGrass = onGrass(r);
  r.hopReward = r.v >= 7 && time >= (r.nextHopReward ?? 0);
  r.hopPhase = 0;
  r.driftInput = 0;
  leap(r);
  const roll = side !== 0 && r.boost > time && r.v >= 7;
  launchArc(r, time, true, roll);
  // Held through the landing, this same press carries on into a manual.
  r.landHold = true;
  if (roll) {
    // Use the direction captured on this jump, even while the wheel is
    // unwinding from a turn. The roll scores, but its turbo is not renewed.
    r.hopReward = false;
    r.stunts = [turn(rolls[side < 0 ? 0 : 1])];
    credit(r, rolls[side < 0 ? 0 : 1], true);
    r.combo.paid = Math.max(r.combo.paid, boostSeconds(comboScore(r.combo)));
  }
  return true;
}
function leap(r) {
  dropTricks(r);
  r.leaps = (r.leaps || 0) + 1;
}

// Look down the road before a big jump. Take the longest flight that still
// comes down on a stretch no more bent than an ordinary jump would find,
// and that skips nothing an ordinary jump would have left on the road.
const road = [];
const gravityFor = span => 38 * (plainAir / span) ** 0.755;
export function airTime(route, r, extra = 0) {
  const float = hang(r.kart?.id ?? r.id) || 1;
  const full = (bigAir + extra) * float, least = Math.min(full, plainAir);
  if (!route?.frame || full <= least || r.exploring) return full;
  const pace = r.v * paceScale * (r.cut?.ratio ?? 1), step = 0.1, steps = 22;
  const start = route.frame(r.d, 0, r.cut);
  const floor = start.pos.y, tangent = start.grade * r.v * paceScale / Math.hypot(1, start.grade);
  for (let i = 0; i <= steps; i++) {
    const at = i ? route.frame(r.d + pace * step * i, 0, r.cut) : start;
    const spot = road[i] ??= {};
    spot.y = at.pos.y;
    // How far the road has moved from under a straight flight.
    const dx = at.pos.x - start.pos.x, dz = at.pos.z - start.pos.z;
    spot.drift = Math.abs(dx * start.side.x + dz * start.side.z);
    spot.bend = 1 - at.f.dot(start.f);
  }
  // How far off the ground a flight of this length is, t seconds in.
  function clearance(span, t, y) {
    const gravity = gravityFor(span), kick = gravity * span / 2 - 1 / span;
    return 1 + (kick - gravity * t / 2) * t + 0.42 * (floor + tangent * t - y);
  }
  function touchdown(span) {
    for (let i = 1; i < steps; i++) if (clearance(span, i * step, road[i].y) <= 0) return i;
    return steps;
  }
  const near = touchdown(least);
  const from = pace * step * (near - 1), drift = Math.max(5.5, road[near].drift);
  const bend = Math.max(0.12, road[near].bend);
  function clear(span) {
    const i = touchdown(span), to = pace * step * i + 5;
    if (road[i].drift > drift || road[i].bend > bend) return false;
    const skipped = d => {
      const gap = route.wrap(d - r.d);
      return gap >= from && gap < to;
    };
    // Some things only count from low enough down.
    const over = (d, limit) => {
      const gap = route.wrap(d - r.d), t = gap / pace;
      return gap < to && t <= steps * step && clearance(span, t, road[Math.round(t / step)].y) > limit;
    };
    return !route.pads?.some(p => skipped(p.d)) && !route.cuts?.some(c => skipped(c.start)) &&
      !r.stations?.some(s => s.type === GATES && (skipped(s.d) || over(s.d, 5)) ||
        s.type === RAMP && (skipped(s.d) || over(s.end, 6.5))) &&
      !r.pals?.some(p => skipped(p.d) || over(p.d, 3.9));
  }
  for (let span = full; span > least + 0.02; span -= 0.06) if (clear(span)) return span;
  return least;
}

export function takeoff(r, time, route = null) {
  const rail = r.rail, press = r.press ?? rail?.press;
  const extra = rail ? railAir * Math.min(1, Math.max(0, (r.d - rail.start) / (rail.end - rail.start) || 0)) : 0;
  const span = route ? airTime(route, r, extra) : plainAir;
  leap(r);
  launchArc(r, time, false, false, { span, lift: 1, gravity: gravityFor(span) });
  r.rail = null;
  r.ramp = null;
  r.hopping = false;
  r.offRamp = !rail;
  r.offRail = extra >= railAir;
  r.press = press;
}

// Let go of a charged wheelie and the front wheels push off. With nowhere
// to land in front of a sky ramp the wheels just drop.
function spring(r, time, dir) {
  const charged = r.manual;
  r.manual = 0;
  for (let i = tiers.findLastIndex(n => charged >= n); i >= 0; i--) {
    const span = tierAir[i] * (hang(r.kart?.id ?? r.id) || 1), s = r.nextStation;
    const land = r.d + r.v * paceScale * (span + 0.15);
    if (s?.type === RAMP && s.d > r.d && s.d < land) continue;
    leap(r);
    r.hopReward = r.v >= 7 && time >= (r.nextHopReward ?? 0);
    launchArc(r, time, false, false, { span, lift: 0, gravity: 46 });
    r.sprung = true;
    if (dir) {
      r.stunts = [turn(rolls[dir < 0 ? 0 : 1])];
      r.chain = 1;
      r.lastTrick = time;
      credit(r, rolls[dir < 0 ? 0 : 1]);
    }
    return true;
  }
  return false;
}

// All input devices and multiplayer peers resolve jump in the same state.
export function jump(r, time, side = 0, brake = false, route = null) {
  if (time < 0 || crashing(r)) return false;
  if (r.manual && spring(r, time, 0)) return true;
  if (!r.rail && !r.air && !r.ramp) return hop(r, time, side);
  if (r.air && !canPerform(r, time)) {
    // Too late for a trick, but in time to ride out the landing.
    if (r.air <= lateAir) r.landHold = true;
    return false;
  }
  if (r.hopping) return clutch(r, time, grabs[command(side, brake)]);
  if (r.rail) takeoff(r, time, route);
  r.press = { side, brake: !!brake, ticks: 0, let: false };
  if (r.air && r.air <= lateAir) r.press.late = r.landHold = true;
  return true;
}
export function jumpPrompt(r, time) {
  if (r.rail || r.ramp) return "Launch · Space";
  if (r.manual) return "Let go!";
  if (r.slide) return "Release!";
  if (!r.air) return "Hop · Space";
  if (r.grab) return "Let go!";
  if (canPerform(r, time)) return r.chain ? "Chain · Space" : "Trick · Space";
  return r.chain ? "Nice!" : "Landing";
}
// The kart needs a moment for this flip and for every one still turning.
function canPerform(r, time) {
  if (r.hopping) return r.air >= 0.11 && !r.chain && !r.stunts;
  if (r.grab || r.chain && time - r.lastTrick <= 0.105) return false;
  return r.air >= 0.18 + 0.25 * (r.stunts ? r.stunts.length - r.spun : 0);
}

// A spin follows the wheel, and whatever grows out of it goes on that way.
function turn(id, before, wheel = 0) {
  const { turn: [x, , z] } = tricks[id];
  return { id, sign: before?.sign ?? (!x && !z && wheel > 0 ? -1 : 1) };
}
const wild = (r, press) => r.star >= starFull && press > 2 && r.air >= starAir;

// `press` is one of the six commands. A full star meter turns the next one
// with the brake into the driver's own move.
export function perform(r, time, press = 0, route = null, asked = true) {
  if (r.rail) takeoff(r, time, route);
  if (!canPerform(r, time)) return false;
  if (r.hopping) return clutch(r, time, grabs[press]);
  if (!r.chain) {
    r.stunts = [];
    r.spun = 0;
  }
  const before = r.stunts?.at(-1);
  const own = wild(r, press);
  const id = own ? signature(r.id) : nextFlip(r.afterGrab ? 0 : before?.id, press);
  if (own) r.star = 0;
  r.afterGrab = false;
  start(r, time, own ? { id, own } : turn(id, before, r.turn), asked);
  return true;
}
function start(r, time, stunt, asked) {
  r.stunts ??= [];
  r.stunts.push(stunt);
  r.chain++;
  r.lastTrick = time;
  credit(r, stunt.id, false, asked);
}
// A hop is over too soon for a flip. The driver grabs and lets go at once.
function clutch(r, time, id) {
  r.chain = 1;
  r.lastTrick = time;
  r.release = { id, since: time, end: time + 0.1 };
  r.landHold = true;
  if (r.hopReward) credit(r, id, true);
  return true;
}
function reach(r, time, id) {
  r.chain++;
  r.lastTrick = time;
  r.grab = { id, since: time, end: Infinity, entry: credit(r, id) };
  r.release = null;
}
export function letGo(r, time) {
  if (!r.grab) return;
  r.release = r.grab;
  r.release.end = time;
  r.grab = null;
  r.afterGrab = true;
}

// The way the wheel points when the rail catches the kart picks the grind.
export function startGrind(r, start, p, dir, brake) {
  const id = grinds[command(dir, brake)];
  r.rail = { start, end: start + p.size, x: p.x, id, dir, brake: !!brake, side: dir || (r.x > p.x ? -1 : 1),
    changed: false, press: r.press, entry: null };
  r.ramp = null;
  r.press = null;
  r.rail.entry = credit(r, id, false, !!(dir || brake));
}

// Hold, let go and lean, in the air, on a rail or on the back wheels.
// `held` is the jump button, which nobody presses for a computer kart.
export function ride(r, time, held, dir = 0, brake = false, route = null) {
  if (r.ramp) {
    if (r.press && !held) r.press.let = true;
    return;
  }
  if (r.rail) {
    const { rail } = r;
    if (rail.press && !held) rail.press.let = true;
    hold(r, rail.entry, 15);
    // A new push changes it once. What was already held does not count.
    const push = dir && dir !== rail.dir || brake && !rail.brake;
    rail.dir = dir;
    rail.brake = !!brake;
    const id = grinds[command(dir, brake)];
    if (!push || rail.changed || id === rail.id) return;
    rail.changed = true;
    rail.id = id;
    if (dir) rail.side = dir;
    rail.entry = credit(r, id);
    return;
  }
  if (r.air) return aloft(r, time, held, dir, brake, route);
  if (r.manual) {
    if (r.slide || r.v < 7 || r.reverse || r.braking && !r.v) r.manual = 0;
    else if (held && dir && r.manual <= slideWindow) {
      // Leaning over right away means the driver wanted a slide.
      r.manual = 0;
      r.slide = dir;
    } else if (!held || r.manual >= manualMost) spring(r, time, dir);
    // It only counts once the front wheels have been up for a moment, so
    // drumming on the button is no trick.
    else if (++r.manual === slideWindow) r.manualEntry = credit(r, manual);
    else if (r.manual > slideWindow) hold(r, r.manualEntry, 10);
    return;
  }
  if (r.touchdown && held && r.landHold && !dir && !r.slide && !r.reverse && r.v >= 7) {
    r.manual = 1;
  }
  r.touchdown = r.landHold = false;
}
function aloft(r, time, held, dir, brake, route) {
  if (!held) r.landHold = false;
  const { press, grab } = r;
  if (press) {
    if (press.let || !held) {
      r.press = null;
      perform(r, time, command(press.side, press.brake), route);
    } else if (!press.late && ++press.ticks >= holdTicks) {
      r.press = null;
      // A direction pushed just after the button still counts.
      reach(r, time, grabs[command(press.side || dir, press.brake || brake)]);
    } else if (r.star >= starFull && wild(r, command(press.side, press.brake))) {
      r.press = null;
      perform(r, time, command(press.side, press.brake), route);
    }
  } else if (grab) {
    if (!held) letGo(r, time);
    else hold(r, grab.entry, 20);
  } else if ((r.offRamp || r.offRail) && !r.chain && time - r.jump >= 0.12 - 1e-9 && canPerform(r, time)) {
    // Nothing pressed off a ramp. The kart does a different flip each time.
    if (r.star >= starFull) perform(r, time, 3, null, false);
    else start(r, time, turn(r.offRail ? whole : flips[dice(r, 1) % 6], null, r.turn), false);
  }
}
// A fixed shuffle of driver and jump number, the same on every machine.
function dice(r, n) {
  let h = Math.imul(r.id + 3, 374761393) + Math.imul((r.leaps || 0) + 1, 668265263) + Math.imul(n, 2147483647);
  h = Math.imul(h ^ h >>> 13, 1274126177);
  return (h ^ h >>> 16) >>> 0;
}

// What a computer driver holds this tick. A few flips or one long grab per
// jump, a grind of their own and now and then a short manual.
export function showOff(r, time, seat) {
  if (r.air && (r.offRamp || r.offRail)) {
    const most = 1 + seat % 3;
    if (r.grab) return r.air > 0.24;
    if (!r.chain && time - r.jump > 0.09 && r.air > 0.6 && dice(r, 2) % 3 === 0 && !(r.star >= starFull)) {
      reach(r, time, grabs[dice(r, 3) % 6]);
      return true;
    }
    if (r.chain && r.chain < most && time - r.lastTrick > 0.24) perform(r, time, dice(r, 4 + r.chain) % 6);
    return false;
  }
  if (r.manual) return r.manual < 24 + dice(r, 9) % 30;
  return r.landHold = !!r.touchdown && dice(r, 8) % 4 === 0;
}
export const grindPick = r => [[0, false], [-1, false], [1, false], [0, true]][dice(r, 7) % 4];

export function flight(r, time) {
  const dt = time - (r.flown > r.jump ? r.flown : r.jump);
  r.flown = time;
  integrateArc(r, time);
  if (r.stunts && r.spun < r.stunts.length) {
    // Speed up when the ground is close, so the wheels always come first.
    const { id } = r.stunts[Math.floor(r.spun)], left = r.stunts.length - r.spun;
    r.spun = Math.min(r.stunts.length, r.spun + dt * Math.max(1 / tricks[id].time, left / Math.max(dt, r.air - 0.04)));
  }
  if (r.air > 0) return;
  const small = r.hopping || r.sprung;
  if (r.grab && r.combo) {
    // Still holding on. The grab is worth nothing, but nobody falls.
    strike(r, r.grab.entry);
    bankCombo(r, time, { paid: false, times: 1, kind: "sketchy" });
    r.landHold = false;
  } else if (r.chain && r.combo && (!small || r.hopReward)) {
    if (small) {
      r.nextHopReward = time + 1;
      pay(r, time, r.combo.sum - r.combo.base);
    } else payRamp(r, time);
  }
  if (r.chain && !r.hopping) r.cheer = time;
  r.touchdown = r.driftLanding = true;
  r.sideHop = 0;
  r.landed = time;
  letGo(r, time);
  r.stunts = r.press = null;
  r.chain = r.air = r.height = r.spun = 0;
  r.hopping = r.sprung = r.offRamp = r.offRail = r.afterGrab = false;
}
