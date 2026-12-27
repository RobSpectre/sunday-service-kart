import assert from "node:assert/strict";
import { Group, Vector3, MeshStandardMaterial, PerspectiveCamera } from "three";
import { footCamera, pointerAim, aimBits, readAim } from "./foot-aim.js";
import { paintLine, paintPoint, stickLead } from "./paint-aim.js";
import { paintballs } from "./paintballs.js";
import { pickupRows, roadsideView } from "./roadside-pickups.js";
import { markers, markerGeometry } from "./paint-markers.js";
import { recover, resetKart, splash, startKart, stopped, switchKart, walk, runBack, tumble } from "./kart-party.js";
import { paintStatus } from "./paint-hud.js";
import { fitKart, kartRig } from "./kart-rig.js";
import { runningPose } from "./foot-poses.js";
import { loosePose } from "./crash-view.js";
import { gridSize } from "./starting-grid.js";
import { crew, names, startingGrid, vehicle, handling } from "./models.js";

assert.deepEqual(crew.map(id => names[id]), ["Callan", "Gavin", "Brian", "Nolan", "Ada", "Zelda"]);
for (const seats of [[6], [1, 9], [2, 0, 8], [9, 8, 7, 6]]) {
  const grid = startingGrid(seats);
  assert.deepEqual(grid.slice(0, seats.length), seats);
  assert.equal(new Set(grid).size, gridSize);
  assert.ok(crew.slice(0, 4).every(id => grid.includes(id)));
}

const scene = new Group();
const route = { length:3000, height: () => 0, cuts: [], pads: [], stations: [],
  wrap: d => (d + 3000) % 3000, frame: (d, x = 0) => ({
  pos: new Vector3(-x, 0, d), f: new Vector3(0,0,1), side: new Vector3(-1,0,0), yaw: 0,
}) };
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
const [first] = pickupRows(route).blasters;
owner.d = first.d;
owner.x = first.x;
assert.equal(match.pick(owner, 0), false, "Even a kart on the verge cannot pick up a blaster");
owner.marker = markers[0];
match.shoot(owner, 0);
assert.equal(scene.children.length, 0, "A carried marker is stowed in a kart");
owner.marker = null;
owner.onFoot = true;
owner.v = 0;
assert.ok(match.pick(owner, 0));
owner.d = owner.x = 0;
match.shoot(owner, 0);
advance(1);
assert.equal(owner.tags, 0, "A paintball has to reach the other kart first");
assert.ok(scene.children[0].position.z > 0);
match.shoot(owner, 0.1);
advance(25);
assert.equal(owner.tags, 1, "The cooldown prevents duplicate tags");
assert.equal(owner.boost, 0);
assert.deepEqual([other.driverHP, other.kart.hp], [85, 75]);
assert.ok(Math.abs(other.v - 22) < 1 && !other.crash, "A bubble shoves but never stops the other driver");
assert.ok(other.rock.along > .9, "And rocks the kart away from the shot");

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

// Project an actual point on a sloping shot, then aim the mouse at that
// pixel in wide and narrow panes. The rendered ring and fired ball agree.
for (const aspect of [.62, 1.8]) for (const rear of [true, false]) {
  const slope = { ...route, height:(x,z) => -.18*x + .1*z };
  const a = racer(6, 0);
  const game = paintballs(scene, slope, [a], a, assert.fail);
  Object.assign(a, { onFoot:true, marker:markers[0], aim:(rear ? Math.PI : 0) + .35,
    shown:{ground:slope.frame(0),height:0} });
  const camera = new PerspectiveCamera(60, aspect, .08, 200);
  footCamera(camera, a, rear);
  const expected = paintPoint(slope, paintLine(slope, a), 8.8, new Vector3());
  const ndc = expected.clone().project(camera);
  a.aim = pointerAim(camera, a, ndc.x, ndc.y, slope);
  assert.ok(Math.abs(a.aimDepth - 8.8) < .01);
  game.draw(a, 0, camera);
  const ring = scene.getObjectByName("paint-reticle");
  assert.ok(ring.position.distanceTo(expected) < .01);
  game.shoot(a, 0);
  const shot = scene.children.at(-1);
  for (let i=1; i<=8; i++) game.step(i/60, 1/60);
  assert.ok(shot.position.distanceTo(expected) < .01);
  game.dispose();
}

// A resting stick leads a crossing kart. Even the seven-bit heading used
// online should tag the moving kart without steering a shot after release.
{
  const a = racer(6,0), b = racer(7,24), all = [a,b];
  const game = paintballs(scene, route, all, a, () => {});
  Object.assign(a, { onFoot:true, marker:markers[0] });
  Object.assign(b, { v:0, lateral:16 });
  const aim = stickLead(route, a, all, 0, 0);
  assert.ok(aim > .2 && aim < .24);
  assert.equal(stickLead(route, a, all, 0, Math.PI), Math.PI);
  a.aim = readAim(aimBits(aim));
  game.shoot(a, 0);
  a.aim = Math.PI;
  for (let i=1; i<=40; i++) {
    b.x += .9 * b.lateral / 60;
    game.step(i/60, 1/60);
  }
  assert.equal(a.tags,1);
  game.dispose();
}

// Every sign matches the marker collected in its lane. Co-located players
// each get one, with one draw per camera and no consumption by another seat.
const pads = Array.from({length: 12}, (_,i) => ({ type: "crate", d: 50+i*180 }));
const road = { ...route, pads };
const rows = pickupRows(road).blasters;
assert.deepEqual(rows, pickupRows({ ...road }).blasters);
assert.ok(rows.every(row => Math.abs(row.x) > 8.2));
assert.equal(new Set(rows.map(row => row.marker)).size, markers.length);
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
  for (const r of [a,b]) switchKart(r, [a,b], 0);
  for (const row of rows) {
    for (const r of [a,b]) {
      r.d = row.d;
      r.x = 0;
      for (let i = 0; i < Math.round(Math.abs(row.x) / .15); i++)
        walk(r, road, 1/60, Math.sign(row.x), 0);
      assert.ok(match.pick(r, 1), "Approach from the side without crossing a crate");
      assert.equal(match.pick(r, 1), false, "Standing still cannot reset a burst");
      assert.equal(r.marker, row.marker);
      assert.equal(r.crate, undefined);
      assert.equal(r.boost, 0);
    }
  }
  a.d = b.d = rows[0].d;
  a.x = 0;
  assert.equal(match.pick(a, 2), false);
  a.x = rows[0].x;
  a.air = .1;
  assert.equal(match.pick(a, 2), false);
  a.air = 0;
  match.pick(a, 2);
  const view = roadsideView(scene, road);
  a.base.position.copy(rows[0].pos);
  b.base.position.copy(rows[0].pos);
  b.stand = null;
  const shown = r => {
    view.draw(r, 2);
    const batches = scene.children.find(o => o.name === "Roadside pickups").children;
    assert.ok(batches.length < 20 && batches.every(m => m.instanceMatrix.array.every(Number.isFinite)));
    return batches.reduce((sum, m) => sum + m.count, 0);
  };
  assert.equal(shown(b) - shown(a), 1, "The blaster in your hands leaves the stand");
  view.dispose();
  match.dispose();
  assert.equal(scene.children.length, 0);
}

// A scatter shot tags each rival at most once. A burst has three actual
// flights, including when no button is held on the two subsequent ticks.
for (const marker of markers) {
  const a = racer(6, 0), b = racer(7, 10);
  const match = paintballs(scene, route, [a,b], a, () => {});
  a.marker = marker;
  a.onFoot = true;
  match.shoot(a, 0);
  match.shoot(a, .001);
  for (let i=1; i<=60; i++) match.step(i/60, 1/60);
  const n = marker.burst ? 3 : 1;
  assert.equal(a.tags, n, marker.name);
  assert.deepEqual([b.driverHP, b.kart.hp], [100-n*marker.driver, 100-n*marker.kart]);
  match.dispose();
}

// Test cross-track and backward hits. Moving and turning after the shot
// must not pull it back toward the forward kart. Reboarding cuts off bursts.
for (const angle of [Math.PI / 2, -Math.PI / 2, Math.PI]) {
  const a = racer(6, 30), b = racer(7, 30 + 10 * Math.cos(angle)), c = racer(8, 40);
  b.x = 10 * Math.sin(angle);
  const all = [a, b, c];
  const match = paintballs(scene, road, all, a, () => {});
  switchKart(a, all, 0);
  Object.assign(a, {x: 0, aim: angle, marker: markers.find(m => m.burst)});
  match.shoot(a, 0);
  a.aim = 0;
  switchKart(a, all, .01);
  match.shoot(a, 1);
  for (let i = 1; i <= 90; i++) match.step(i / 60, 1/60);
  assert.equal(a.tags, 1);
  assert.equal(b.driverHP, 100 - a.marker.driver);
  assert.equal(c.driverHP, 100);
  match.dispose();
}

// An exit from manual free driving uses world coordinates. The kart stays
// where it was parked while the driver walks onto the off-road stand.
{
  const a = racer(6, 12);
  const match = paintballs(scene, road, [a], a, () => {});
  const parkedX = -rows[0].x + 6;
  a.exploring = {x: parkedX, z: rows[0].d, yaw: 0, meters: 10};
  switchKart(a, [a], 1);
  for (let i = 0; i < 20; i++) walk(a, road, 1/60, 1, 0);
  assert.equal(a.kart.exploring.x, parkedX);
  assert.ok(match.pick(a, 2));
  switchKart(a, [a], 2);
  assert.equal(a.exploring.x, parkedX);
  match.dispose();
}

// Either meter launches the rider. Reset, early boarding, elapsed time,
// another player and a switch to CPU control cannot recall the parked kart.
for (const cpu of [false, true]) for (const driver of [false, true]) {
  const r = racer(8, 30), other = racer(6, 30);
  startKart(r);
  startKart(other);
  r.travel = 0;
  if (driver) r.driverHP = 10;
  else r.kart.hp = 10;
  splash(r, { driver: driver ? 10 : 0, kart: driver ? 0 : 10 }, 1);
  assert.deepEqual([r.driverHP, r.kart.hp, r.v], driver ? [0,100,0] : [100,0,0]);
  assert.ok(stopped(r) && !r.onFoot);
  assert.match(paintStatus(r, 1), /Whoa/);
  let peak = 0, bounce = false, rest = 30, rolling = 0;
  for (let i = 1; i <= 180; i++) {
    const time = 1 + i/60;
    recover(r, time, cpu);
    tumble(r, road, time, 1/60);
    peak = Math.max(peak, r.height);
    bounce ||= r.ejection?.hits > 1;
    resetKart(r, time);
    switchKart(r, [r,other], time);
    if (r.kart.crash) rolling = i;
    // The empty kart rolls on for a few metres, then stays put.
    if (i <= rolling + 1) rest = r.kart.d;
    assert.equal(r.kart.d, rest);
  }
  assert.ok(rolling > 90 && rolling < 132, "Rolled for " + rolling);
  assert.ok(rest > 31 && rest < 40, "Rolled to " + rest);
  assert.ok(peak > 3 && bounce && r.onFoot && r.returning && !stopped(r));
  assert.equal(r.height, 0);
  assert.deepEqual([r.driverHP, r.kart.hp], [100, 100]);
  assert.ok(Math.hypot(r.d - rest, r.x - r.kart.x) > 7);
  for (let i = 0; i < 150 && r.onFoot; i++) {
    if (cpu) runBack(r, road, [r, other], 4 + i/60, 1/60);
    else {
      walk(r, road, 1/60, r.kart.x - r.x, r.kart.d - r.d);
      switchKart(r, [r,other], 4 + i/60);
    }
  }
  assert.ok(!r.onFoot && !r.returning);
  assert.deepEqual([r.d, r.kart.id], [r.kart.d, 8]);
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
  splash(kid, { driver: 100, kart: 20 }, 6);
  for (let i = 0; i < 60; i++) {
    tumble(kid, road, 6 + i / 60, 1 / 60);
    fitKart(kid, rigs[0], scene, road);
    kid.shown = { ...kid, ground: road.frame(kid.d, kid.x) };
    loosePose(kid, rigs[0], 6 + i / 60, 1 / 60, 1, scene, road);
  }
  assert.equal(rigs[0].chassis.parent, scene);
  assert.ok(kid.legs.every(leg => leg.visible));
  assert.ok(kid.height > 1 && 2 * Math.acos(Math.abs(kid.m.quaternion.w)) > .5);
  assert.notEqual(kid.arms[0].rotation.x, kid.arms[1].rotation.x);
  kid.base.updateMatrixWorld();
  kid.base.traverse(o => assert.ok(o.matrixWorld.elements.every(Number.isFinite)));
  rigs[0].chassis.traverse(o => o.geometry?.dispose());
  rigs[0].chassis.removeFromParent();
  for (const r of all) r.m.traverse(o => o.geometry?.dispose());
  paint.dispose();
}
console.log("Paint pickup art, marker flight, HP, repairs, running and kart swaps passed.");

// Measure against the actual centerlines, independently of the candidate
// spacing. A verge can overlap another bend or the mouth of a shortcut.
{
  const {courseCurve}=await import("./routes.js");
  const {localDesktopCircuits,racePads}=await import("./catalog.js");
  const {placeStations,POP}=await import("./block-party.js");
  let count=0;
  for(const {id,name} of localDesktopCircuits) {
    const course=courseCurve(id);
    course.pads=racePads(id,course);
    course.stations=placeStations(course,Array(6).fill(POP));
    const {blasters:stands,boxes}=pickupRows(course);
    const points=[...stands,...boxes];
    const clear=(at,radius,cut)=>points.every(({pos:p,cut:own})=>
      (p.x-at.x)**2+(p.z-at.z)**2>(cut && own===cut ? 5.2 : radius)**2);
    for(const station of course.stations)
      assert.ok(stands.some(row=>row.d<station.d && row.d>=station.d-60),name+" balloon stand");
    for(let d=0;d<course.length;d+=.5)
      assert.ok(clear(course.point(d),10),name+" road stand");
    for(const cut of course.cuts) {
      const samples=Math.ceil(cut.path.getLength()*2);
      for(let i=0;i<=samples;i++)
        assert.ok(clear(cut.path.getPointAt(i/samples),6,cut),name+" shortcut stand");
    }
    count+=points.length;
  }
  console.log("Checked "+count+" browser pickups against every road and shortcut.");
}
