import assert from "node:assert/strict";
import { advance, courseCurve } from "./routes.js";
import { grandPrix, racePads, suzuka } from "./catalog.js";
import { drivingFrame, explore, leaveRoad } from "./free-drive.js";
import { firstTag, paintHeight } from "./paint-aim.js";

// Published lap length, the scale chosen for a kart race, every corner in
// order, and the survey's climb with the stations of its summit and lowest
// point. Stations are a share of the lap from the start line.
const circuits = {
  22: { name: "Monaco", official: 3337, scale: 1.3, corners: "RLRRLRRRLRLLRRR", range: 53.8, high: .27, low: .66, cw: true },
  23: { name: "Spa-Francorchamps", official: 7004, scale: .82, corners: "RLRLRLRRLLLRLRRLLRL", range: 81.5, high: .34, low: .72, cw: true },
  24: { name: "Shanghai", official: 5451, scale: 1, corners: "RRLLRLRLLLRRRRL", range: 7.1, high: .09, low: .33, cw: true },
  25: { name: "Suzuka", official: 5807, scale: 1, corners: "RRLRLRLRRRLRLLLRLR", range: 39.5, high: .62, low: .10, cw: true },
  26: { name: "Interlagos", official: 4309, scale: 1.1, corners: "LRLLLRRRLRLLLL", range: 43.4, high: 0, low: .37, cw: false },
};
const near = (a, b) => Math.abs(((a - b + 1.5) % 1) - .5);

for (const id of grandPrix.tracks) {
  const spec = circuits[id], { name } = spec;
  const route = courseCurve(id), { length, frame } = route;
  assert.equal(grandPrix.tracks.length, 5);
  assert.equal(route.scale, spec.scale);
  assert.ok(Math.abs(length / (spec.official * spec.scale) - 1) < .03, `${name} is ${length} m`);

  // North is up and nothing is mirrored: the enclosed area gives the
  // direction of travel. Suzuka's two loops cancel, so weigh the turns.
  let area = 0, turned = 0, high = { y: -Infinity }, low = { y: Infinity };
  for (let d = 0; d < length; d += 2) {
    const a = frame(d), b = frame(d + 2);
    area += a.pos.x * b.pos.z - b.pos.x * a.pos.z;
    turned += Math.asin(a.f.z * -b.f.x + a.f.x * b.f.z);
    if (a.pos.y > high.y) high = { y: a.pos.y, d };
    if (a.pos.y < low.y) low = { y: a.pos.y, d };
  }
  if (id === suzuka) assert.ok(Math.abs(turned) < .1, "Suzuka is no longer a figure of eight");
  else {
    assert.ok(Math.abs(Math.abs(turned) - 2 * Math.PI) < .1, name + " crosses itself");
    assert.equal(turned > 0, spec.cw, name + " runs backwards");
    assert.equal(area > 0, spec.cw, name + " is mirrored");
  }
  const corners = route.streets.filter(s => s.turn);
  assert.equal(corners.map(s => s.sign[0]).join(""), spec.corners, name + " corners");
  assert.ok(corners.every(s => s.sign === s.turn), name + " bend and sign disagree");
  assert.ok(Math.abs(high.y - low.y - spec.range) < 1.5, `${name} rises ${high.y - low.y} m`);
  assert.ok(near(high.d / length, spec.high) < .03, `${name} summit at ${high.d / length}`);
  assert.ok(near(low.d / length, spec.low) < .03, `${name} low point at ${low.d / length}`);

  assert.equal(route.cuts.length, 2);
  const launches = racePads(id, route).filter(p => p.type !== "crate");
  assert.ok(launches.length >= 3 && launches.every((p, i) => !i || p.d - launches[i - 1].d >= 300), name);

  // Three laps in small steps never lose or gain a stretch of road, on the
  // main line or through either shortcut.
  for (const lane of [0, ...route.cuts.map(c => c.lane)]) {
    const r = { d: 0, x: lane, cut: null };
    let last = frame(0, lane).pos, laps = 0;
    while (r.d < 3 * length) {
      const before = Math.floor(r.d / length);
      advance(route, r, 1);
      laps += Math.floor(r.d / length) - before;
      const { pos } = frame(r.d, r.x, r.cut);
      assert.ok(pos.distanceTo(last) < 2.2, `${name} jumps at ${r.d}`);
      last = pos;
    }
    assert.equal(laps, 3);
  }
}

// Suzuka's back straight passes over the run out of the Degners.
{
  const route = courseCurve(suzuka), { frame, deck, length } = route;
  const over = frame(deck.center), under = frame(deck.under);
  assert.ok(Math.hypot(over.pos.x - under.pos.x, over.pos.z - under.pos.z) < 1.5);
  assert.ok(over.pos.y - under.pos.y > 8, "Not enough headroom at the crossing");
  assert.ok(Math.abs(over.f.dot(under.f)) < .75);
  assert.ok(deck.center > length * .75 && deck.under < length * .45);

  // The upper road stays above the whole width of the lower one, and each
  // road keeps its own height while the other passes.
  for (let d = deck.under - 24; d <= deck.under + 24; d += 2)
    for (const x of [-9, 0, 9]) assert.ok(frame(d, x).pos.y < over.pos.y - 7);
  for (let d = deck.center - 40; d <= deck.center + 40; d += 2)
    for (const x of [-9, 0, 9]) assert.ok(frame(d, x).pos.y > under.pos.y + 7);

  // Paint keeps to the road it was fired from.
  const { x, z } = over.pos, up = over.pos.y + 1.4, down = under.pos.y + 1.4;
  assert.ok(Math.abs(paintHeight(route, x, z, 0, 60, up) - up) < .3);
  assert.ok(Math.abs(paintHeight(route, x, z, 0, 60, down) - down) < .3);
  const owner = { d: deck.under - 20, x: 0, cut: null };
  const from = frame(owner.d).pos, dir = over.pos.clone().sub(from).setY(0).normalize();
  from.y += 1.4;
  const shot = { owner, cut: null, line: { origin: from, dir } };
  const target = d => ({ d, x: 0, cut: null, shield: 0, safeUntil: 0, height: 0, driverHP: 100, kart: { hp: 100 } });
  assert.equal(firstTag(route, [target(deck.center)], shot, 0, 0, 60), undefined, "Tagged through the bridge");
  const level = target(deck.under);
  assert.equal(firstTag(route, [level], shot, 0, 0, 60)?.target, level, "Missed under the bridge");

  // Nobody steers off the deck, and driving free beneath it can only
  // rejoin the road on the ground.
  const edge = { assisted: false, d: deck.center, x: 9.5, cut: null, v: 30 };
  assert.equal(leaveRoad(route, edge), false);
  assert.ok(Math.abs(edge.x) <= 8.2 && !edge.exploring);
  const r = { ...target(deck.under), v: 6, run: 1, turn: 0, heading: 0, travel: 0, lateral: 0, boost: 0, air: 0 };
  r.exploring = { x: under.pos.x, z: under.pos.z, yaw: over.yaw };
  assert.ok(Math.abs(drivingFrame(route, r).pos.y - under.pos.y) < .5);
  for (let i = 0; i < 90; i++) {
    if (!r.exploring) break;
    explore(route, r, i / 60, 1 / 60, 0, false, [64, 30, 1, 40, 30], Infinity, true);
    assert.ok(!route.onDeck(r.d), "Climbed onto the bridge from below");
  }
}
console.log("Grand Prix circuits keep their shape, climbs and corners.");
