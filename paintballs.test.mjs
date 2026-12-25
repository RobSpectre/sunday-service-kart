import assert from "node:assert/strict";
import { Group, Vector3, MeshStandardMaterial } from "three";
import { paintballs, markerRows } from "./paintballs.js";
import { markers, markerGeometry } from "./paint-markers.js";
import { recover, resetKart, splash, startKart, stopped, switchKart, walk } from "./kart-party.js";
import { paintStatus } from "./paint-hud.js";
import { fitKart, kartRig, runningPose } from "./kart-rig.js";
import { crew, names, startingGrid, vehicle, handling } from "./models.js";

assert.deepEqual(crew.map(id => names[id]), ["Callan", "Gavin", "Brian", "Nolan"]);
for (const seats of [[6], [1, 9], [2, 0, 8], [9, 8, 7, 6]]) {
  const grid = startingGrid(seats);
  assert.deepEqual(grid.slice(0, seats.length), seats);
  assert.equal(new Set(grid).size, 6);
  assert.ok(crew.every(id => grid.includes(id)));
}

const scene = new Group();
const route = { length:3000, frame: (d, x) => ({ pos: new Vector3(x, 0, d), yaw: 0 }) };
const racer = (id, d) => ({
  id, d, base: new Group(), v: 22, x: 0, cut: null, height: 0, boost: 0, coins: 5,
});
const owner = racer(6, 0), other = racer(7, 15);
const match = paintballs(scene, route, [owner, other], owner, () => {});
assert.deepEqual([other.driverHP, other.kart.hp], [100, 100]);
let tick = 0;
function advance(frames) {
  for (let i = 0; i < frames; ++i) match.step(++tick / 60, 1 / 60);
}

match.shoot(owner, 0);
assert.equal(owner.marker, null);
assert.equal(scene.children.length, 0, "A driver must collect a marker before firing");
assert.ok(match.pick(owner,18,0));
match.shoot(owner, 0);
advance(1);
assert.equal(owner.tags, 0, "A paintball has to reach the other kart first");
assert.ok(scene.children[0].position.z > 0);
match.shoot(owner, 0.1);
advance(25);
assert.equal(owner.tags, 1, "The cooldown prevents duplicate tags");
assert.ok(owner.boost > tick / 60 && owner.v > 22);
assert.deepEqual([other.driverHP, other.kart.hp], [88, 80]);
assert.equal(other.v, 22, "One splash does not interrupt the other driver");

advance(1);
match.shoot(owner, tick / 60);
advance(60);
assert.equal(owner.tags, 2);
assert.equal(scene.children.length, 0, "Splashes clear after a tag");
for (const changes of [{ cut: 1 }, { cut: null, finished: 2 }]) {
  Object.assign(other, changes);
  match.shoot(owner, tick / 60);
  advance(90);
  assert.equal(owner.tags, 2, "Skip racers on another fork or across the finish");
  assert.equal(scene.children.length, 0, "Missed paintballs expire too");
}
owner.finished = tick / 60;
match.shoot(owner, owner.finished);
assert.equal(scene.children.length, 0);
match.dispose();

// Every sign matches the marker collected in its lane. Co-located players
// each get one, with one draw per camera and no consumption by another seat.
const pads = Array.from({length: 12}, (_,i) => ({ type: "crate", d: 50+i*180 }));
const road = { ...route, pads, cuts: [], wrap: d => (d + 3000) % 3000 };
const rows = markerRows(pads);
assert.deepEqual(rows, markerRows(pads));
assert.equal(new Set(rows.map(row => row.lanes[1].marker)).size, markers.length-1);
assert.deepEqual(markers.map(m => m.id), [0,1,2,3,4,7,12,13,14,15,16,17,18]);
for (const marker of markers) {
  const geo = markerGeometry(marker);
  assert.ok(geo.index.count > 0);
  assert.ok(geo.attributes.position.array.every(Number.isFinite));
  assert.equal(geo.attributes.position.count, geo.attributes.color.count);
  geo.dispose();
}
{
  const a = racer(6, 50), b = racer(7, 50);
  const match = paintballs(scene, road, [a,b], a, () => {});
  for (const row of rows) for (const lane of row.lanes) {
    for (const r of [a,b]) {
      r.x = lane.x;
      assert.ok(match.pick(r, row.d, 1));
      assert.equal(r.marker, lane.marker);
      assert.equal(r.crate.x, lane.x);
      assert.ok(r.boost > 1);
    }
  }
  a.x = 6;
  assert.equal(match.pick(a, 50, 2), false);
  a.x = 0;
  a.air = .1;
  assert.equal(match.pick(a, 50, 2), false);
  a.air = 0;
  match.pick(a, 50, 2);
  match.draw(a, 2);
  const signs = scene.children[0].children;
  assert.equal(signs[4].visible, false);
  match.draw(b, 2);
  assert.equal(signs[4].visible, true);
  match.dispose();
  assert.equal(scene.children.length, 0);
}

// A scatter shot tags each rival at most once. A burst has three actual
// flights, including when no button is held on the two subsequent ticks.
for (const marker of markers) {
  const a = racer(6, 0), b = racer(7, 10);
  const match = paintballs(scene, route, [a,b], a, () => {});
  a.marker = marker;
  match.shoot(a, 0);
  match.shoot(a, .001);
  for (let i=1; i<=60; i++) match.step(i/60, 1/60);
  const n = marker.burst ? 3 : 1;
  assert.equal(a.tags, n, marker.name);
  assert.deepEqual([b.driverHP, b.kart.hp], [100-n*marker.driver, 100-n*marker.kart]);
  match.dispose();
}

// Driver timeout and repairs run independently. Reset cannot skip either
// clock. Paint never damages a parked kart when it tags a runner.
{
  const r = racer(8, 30);
  startKart(r);
  for (let i=0; i<5; i++) splash(r, markers[0], i);
  assert.deepEqual([r.driverHP, r.kart.hp, r.v], [40, 0, 0]);
  assert.ok(stopped(r));
  assert.match(paintStatus(r, 4), /Repair/);
  resetKart(r, 4);
  assert.equal(r.kart.hp, 0);
  recover(r, 5.25);
  assert.deepEqual([r.driverHP, r.kart.hp], [40, 100]);
  assert.equal(splash(r, markers[0], 6), false, "Short protection after repair");
  switchKart(r, [r], 7);
  assert.ok(r.onFoot);
  for (let i=0; i<4; i++) splash(r, markers[0], 8+i);
  assert.ok(stopped(r));
  assert.match(paintStatus(r, 11), /break/);
  resetKart(r, 11);
  assert.deepEqual([r.driverHP, r.kart.hp], [0, 100]);
  recover(r, 12.49);
  assert.ok(stopped(r));
  recover(r, 12.5);
  assert.deepEqual([r.driverHP, r.kart.hp], [100, 100]);
  assert.ok(r.onFoot);
  switchKart(r, [r], 13);
  assert.ok(!r.onFoot);
}

function swapRun() {
  const a = racer(6, 100), b = racer(0, 104), c = racer(8, 106);
  const all = [a,b,c];
  all.forEach(startKart);
  a.travel = 0;
  a.driverHP = 46;
  b.kart.hp = 63;
  b.x = 2.5;
  b.driverHP = 81;
  a.tags = 8;
  a.air = .1;
  switchKart(a, all, 1);
  assert.ok(!a.onFoot, "Land before getting out");
  a.air = 0;
  switchKart(a, all, 1.2);
  assert.ok(a.onFoot);
  for (let i=0;i<24;i++) walk(a, road, 1/60, 0, 1);
  assert.equal(a.kart.d, 100, "Parked chassis stays put");
  assert.ok(a.d > 103);
  switchKart(a, all, 2);
  assert.deepEqual([a.kart.id, a.kart.hp, a.topSpeed], [0, 63, handling[0][0]]);
  assert.deepEqual([a.id, a.tags, a.driverHP, a.v], [6, 8, 46, 22]);
  assert.deepEqual([b.onFoot, b.driverHP, b.kart.id], [true, 81, 6]);
  switchKart(b, all, 2);
  assert.ok(b.onFoot, "No instant take-back");
  recover(b, 3.5, true);
  assert.ok(!b.onFoot);
  assert.equal(new Set(all.map(r => r.kart)).size, 3);
  return all;
}
assert.deepEqual(swapRun().map(r => [r.driverHP, r.kart]), swapRun().map(r => [r.driverHP, r.kart]));

{
  const a = racer(6, 16), b = racer(7, 20), all = [a,b];
  all.forEach(startKart);
  for (const r of all) switchKart(r, all, 0);
  a.d = 20;
  a.x = 0;
  b.kart.cut = {};
  switchKart(a, all, 1);
  assert.equal(a.kart.id, 6, "Cannot grab through a fork");
  switchKart(a, all, 2);
  b.kart.cut = null;
  a.x = b.kart.x;
  a.d = b.kart.d;
  a.kart.d = 16;
  switchKart(a, all, 3);
  assert.equal(a.kart.id, 7, "Can enter another player's empty kart");
  assert.ok(b.onFoot);
  b.d = 400;
  resetKart(b, 5);
  assert.equal(b.d, 400);
  assert.ok(!b.onFoot);
}

// The seated rider, moving arms and head stay on the original camera node
// when a chassis passes from one player to another.
{
  globalThis.document = { createElement: () => ({ getContext: () => ({}) }) };
  const paint = new MeshStandardMaterial({ vertexColors: true });
  const rigs = [0,6].map(id => kartRig(vehicle(id), id, paint, true, true));
  const all = [0,6].map((id, i) => {
    const r = { ...racer(id, 0), ...rigs[i], travel: 2 };
    r.base.add(r.m);
    startKart(r);
    fitKart(r, rigs[i], scene, road);
    return r;
  });
  const [farmer, kid] = all;
  const head = kid.head;
  switchKart(kid, all, 1);
  fitKart(kid, rigs[1], scene, road);
  runningPose(kid, kid);
  assert.equal(rigs[1].chassis.parent, scene);
  assert.ok(kid.legs.every(leg => leg.visible));
  assert.equal(kid.wheels.length, 0);
  kid.x = farmer.x;
  kid.d = farmer.d = 4;
  switchKart(kid, all, 2);
  fitKart(kid, rigs[0], scene, road);
  fitKart(farmer, rigs[1], scene, road);
  assert.equal(kid.m.scale.x, .84);
  assert.equal(kid.head, head);
  assert.equal(kid.head.parent, kid.m);
  assert.equal(rigs[0].chassis.parent, kid.m);
  assert.ok(kid.legs.every(leg => !leg.visible));
  assert.equal(kid.wheels, rigs[0].wheels);
  assert.ok(kid.rider.position.equals(rigs[0].seat));
  assert.equal(rigs[1].chassis.parent, scene);
  recover(farmer, 3.5, true);
  fitKart(farmer, rigs[1], scene, road);
  assert.equal(rigs[1].chassis.parent, farmer.m);
  assert.equal(scene.children.length, 0);
  for (const r of all) r.m.traverse(o => o.geometry?.dispose());
  paint.dispose();
}
console.log("Paint pickup art, marker flight, HP, repairs, running and kart swaps passed.");
