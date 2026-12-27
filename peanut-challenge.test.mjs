import assert from "node:assert/strict";
import { Group, Vector3 } from "three";
import { courseCurve } from "./routes.js";
import { racePads } from "./catalog.js";
import { firstBuild, placeStations } from "./block-party.js";
import { peanutChallenge, peanutSite, shout, windup } from "./peanut-challenge.js";
import { crashStep } from "./crash.js";
import { peanutView } from "./peanut-view.js";

const courses = [0, 10, 21];
for (let i = 0; i < 22; i++) {
  assert.equal(!!peanutSite(i), courses.includes(i));
  assert.equal(peanutChallenge(i, {}, assert.fail), null);
  assert.equal(peanutChallenge(i, { peanutEnabled: false }, assert.fail), null);
}
const racer = (d, x = 0) => ({
  id: 4, d, x, v: 80, driverHP: 74, kart: { id: 4, hp: 53 }, height: 0,
});

for (const where of courses) {
  const route = courseCurve(where);
  route.pads = racePads(where, route);
  const stations = placeStations(route, firstBuild);
  const site = peanutSite(where);
  assert.ok(site.x > 8.2 && site.x < 10);
  assert.ok(Math.abs(site.d / route.length - .5) < .08);
  assert.ok(route.frame(site.d).f.dot(route.frame(site.d - 60).f) > .93);
  for (const p of site.targets) {
    assert.ok(route.cuts.every(c => p.d < c.start || p.d > c.end));
    assert.ok(route.pads.every(a => p.d < a.d - 10 || p.d > a.d + (a.size ?? 0) + 10));
    assert.ok(stations.every(a => Math.abs(p.d - a.d) > 65));
  }
  // A human arriving later still sees their own complete volley. The
  // physical kart keeps its single attempt even if its driver changes.
  let calls = 0;
  const challenge = peanutChallenge(where, null, () => calls++);
  const a = racer(site.d - 140), b = racer(a.d), cpu = racer(a.d);
  challenge.step(cpu, cpu.d-1, 0, 1, false);
  assert.equal(calls, 0);
  challenge.step(a, a.d-1, 0, 3, true);
  assert.equal(a.kartNote, shout);
  challenge.step(b, b.d-1, 0, 6, true);
  assert.equal(calls, 1);
  assert.equal(challenge.attempt(a).release, 3 + windup);
  assert.equal(challenge.attempt(b).release, 6 + windup);
  a.d = site.targets[0].d + 3;
  challenge.step(a, a.d-6, 0, 5, true);
  assert.equal(a.crash?.kind, "peanut", "Sweep catches a fast pass");
  assert.deepEqual([a.driverHP, a.kart.hp], [74, 53]);
  // Right round the loop and back on the wheels.
  let peak = 0;
  for (let i = 1; a.crash && i < 140; i++) {
    crashStep(route, a, 5 + i / 60, 1 / 60);
    peak = Math.max(peak, a.height);
  }
  assert.ok(!a.crash && peak > 3 && a.height === 0);
  assert.ok(a.v >= 80 * .35 && a.v <= 80 * .6, "Keeps " + a.v);
  const replacement = { ...a, d: site.targets[1].d, x: -2.55, v: 61 };
  challenge.step(replacement, replacement.d-1, replacement.x, 8, true);
  assert.ok(!replacement.crash, "No repeat after a swap");
  b.d = site.targets[0].d;
  challenge.step(b, b.d-1, 0, 6.9, true);
  assert.ok(!b.crash, "Nothing to hit during flight");

  for (const change of [{ x: 2.6 }, { x: 5.5 }, { onFoot: true }, { air: .1 },
      { rail: {} }, { ramp: {} }, { cut: {} }, { finished: 7 }, { driverHP: 0 },
      { shield: 20 }, { safeUntil: 20 }]) {
    const r = racer(site.d-140);
    challenge.step(r, r.d-1, 0, 8, false);
    Object.assign(r, change);
    for (const p of site.targets) {
      r.d = p.d;
      challenge.step(r, r.d-1, r.x, 10, false);
    }
    assert.ok(!r.crash && r.v === 80, JSON.stringify(change));
  }
  const late = racer(route.length - 1);
  challenge.step(late, late.d-1, 0, 40, true);
  assert.equal(challenge.attempt(late), undefined);
  assert.equal(calls, 1);

  // Sampling the actual meshes in alternating split views cannot mutate
  // the contact result. The ring and the final nut must share a centre.
  const scene = new Group();
  const view = peanutView(scene, route, challenge);
  const [group] = scene.children;
  const [root, ring, nut] = group.children;
  view.draw(b, 6.4);
  assert.ok(root.getObjectByName("Peanut").visible);
  assert.ok(ring.visible && !nut.visible);
  view.draw(b, 6.85);
  const start = root.getObjectByName("Peanut").getWorldPosition(new Vector3());
  assert.ok(nut.position.distanceTo(start) < .001);
  view.draw(b, 7.12);
  assert.ok(nut.visible && nut.position.y > start.y);
  view.draw(a, 7.12);
  assert.ok(!nut.visible && !ring.visible);
  view.draw(b, 7.6);
  assert.ok(nut.visible && ring.visible);
  assert.ok(nut.position.distanceTo(ring.position) < .3);
  view.dispose();
  assert.equal(scene.children.length, 0);
}

// The same 60 Hz input trace hits once on the server-compatible path,
// offline and with a remote observer. Only local sound and captions differ.
function trace(network, local, x) {
  let calls = 0, hits = 0;
  const course = courseCurve(10);
  const c = peanutChallenge(10, network, () => calls++);
  const r = racer(c.site.d - 190, x);
  for (let tick = 0; tick < 300; ++tick) {
    if (r.crash) {
      crashStep(course, r, tick / 60, 1 / 60);
      continue;
    }
    const old = r.d;
    r.d += r.v * .9 / 60;
    c.step(r, old, r.x, tick / 60, local);
    if (r.crash) hits++;
  }
  assert.equal(calls, Number(local));
  assert.equal(hits, x <= 0 ? 1 : 0);
  return [r.d, r.x, r.v, c.attempt(r).hit];
}
for (const x of [-5.2, -2.55, 0, 2.85, 5.2]) {
  assert.deepEqual(trace(null, true, x), trace({ peanutEnabled: true }, false, x));
}
console.log("Toasty course sites, warnings, arcs, split views, loops and deterministic dodges passed.");
