import assert from "node:assert/strict";
import { mkdtempSync, readFileSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import * as T from "three";
import { exportAda, exportZelda } from "./tools/unity-zelda.mjs";
import { courseCurve } from "./routes.js";
import { makeZelda, sharonAnimals } from "./sharon-animals.js";

const scene = new T.Group();
const zelda = makeZelda();
scene.add(zelda.root);
function pose(root) {
  const out = [];
  root.updateMatrixWorld(true);
  root.traverseVisible((o) => {
    assert.ok(o.matrixWorld.elements.every(Number.isFinite), o.name);
    out.push(...o.matrixWorld.elements);
  });
  return out;
}
const feet = [];
zelda.root.traverse((m) => {
  if (m.name.endsWith("paw")) feet.push(m);
  if (m.isMesh)
    assert.ok(m.geometry.attributes.position.array.every(Number.isFinite));
});
assert.equal(feet.length, 4);
const coat = zelda.root.getObjectByName("Chest").geometry.attributes.color;
const gold = new T.Color().fromBufferAttribute(coat, 0);
assert.equal(gold.getHex(), 0xf3bf65, "Zelda has a golden coat");
assert.ok(zelda.root.getObjectByName("Teal collar"));
assert.equal(zelda.root.getObjectByName("Zelda's brass tag"), undefined);

// Read the exact desktop record layout. A leftover sign mesh between the
// last body part and the joint samples would shift every animation frame.
const folder = mkdtempSync(join(tmpdir(), "zelda-test-"));
try {
  const file = join(folder, "Zelda.bytes");
  const adaFile = join(folder, "Ada.bytes");
  exportAda(adaFile);
  assert.ok(readFileSync(adaFile).readFloatLE(0) > 16);
  exportZelda(file);
  const bytes = readFileSync(file);
  let offset = 0;
  function next() {
    const value = bytes.readFloatLE(offset);
    offset += 4;
    return value;
  }
  const parts = [];
  zelda.root.traverse(o => { if (o.isMesh) parts.push(o); });
  assert.equal(next(), parts.length);
  const frames = next();
  assert.ok(frames > 0 && next() > 0 && next() > 0 && next() > 0);
  for (const part of parts) {
    const { attributes, index } = part.geometry;
    assert.equal(next(), parts.indexOf(part.parent));
    assert.equal(next(), attributes.position.count);
    assert.equal(next(), index.count);
    offset += 4 * (9 * attributes.position.count + index.count);
  }
  assert.equal(bytes.length - offset, frames * parts.length * 10 * 4);
} finally {
  rmSync(folder, { recursive: true });
}
const start = pose(zelda.root);
let high = 0,
  contacts = 0;
for (let frame = 0; frame < 120; frame++) {
  zelda.animate(frame / 120);
  pose(zelda.root);
  for (const paw of feet) {
    const y = paw.getWorldPosition(new T.Vector3()).y;
    assert.ok(y >= 0.12);
    if (y < 0.13) contacts++;
    high = Math.max(y, high);
  }
}
assert.ok(high > 0.4 && contacts > 100);
assert.notDeepEqual(pose(zelda.root), start);
zelda.animate(0);
assert.deepEqual(pose(zelda.root), start);
zelda.dispose();
assert.equal(scene.children.length, 0);

const route = courseCurve(0);
const viewer = { d: -15, x: 0, height: 0 };
const rival = { d: -12, x: 2, height: 0 };
const actors = sharonAnimals(scene, route, viewer, [viewer, rival]);
const dog = scene.getObjectByName("Zelda");
const hen = scene.getObjectByName("Farm hen");
const guinea = scene.getObjectByName("Helmeted guinea fowl");
actors.tick(0);
assert.ok(!dog.visible && hen.visible && !guinea.visible);
const intro = pose(scene);
for (let i = 0; i < 480; i++) {
  const time = i / 2;
  viewer.d = time * 75;
  rival.d = time * 74;
  const snapshot = JSON.stringify([viewer, rival]);
  actors.tick(time);
  assert.equal(JSON.stringify([viewer, rival]), snapshot);
  pose(scene);
}
viewer.d = -15;
rival.d = -12;
actors.tick(0);
assert.deepEqual(pose(scene), intro);
for (const [bird, d, time] of [
  [hen, 27, 0.98],
  [guinea, 438, 6.62],
]) {
  viewer.d = d - 38;
  actors.tick(time);
  const y = bird.position.y;
  assert.ok(bird.visible);
  const ground = pose(scene);
  rival.d = d;
  rival.x = 0;
  actors.tick(time);
  assert.ok(bird.position.y - y > 4.5, "Flying clearance for nearby racers");
  rival.d = -12;
  rival.x = 2;
  actors.tick(time);
  assert.deepEqual(pose(scene), ground);
}
actors.dispose();
assert.equal(scene.children.length, 0);
const trial = sharonAnimals(scene, route, viewer);
trial.tick(6.62);
pose(scene);
trial.dispose();
assert.equal(scene.children.length, 0);
// One physical dog, hidden at the start and visible only on the approach.
// Rendering another seat at the same time must not move or duplicate her.
for (const id of [0,1,2,3,4,5,6,7,8,9,10,11,20,21]) {
  const road = courseCurve(id);
  const players = [viewer, rival];
  const group = sharonAnimals(scene, road, viewer, players, players, id === 0);
  if (id !== 0) assert.equal(scene.getObjectByName("Farm hen"), undefined);
  assert.equal(scene.getObjectByName("Zelda name sign"), undefined);
  const dogs = scene.getObjectsByProperty("name", "Zelda");
  assert.equal(dogs.length, 1);
  const [dog] = dogs;
  assert.ok(!dog.visible);
  viewer.d = road.length - 50;
  for (viewer.lap = 1; viewer.lap < 3; viewer.lap++) {
    group.zelda(30, viewer);
    assert.ok(!dog.visible);
  }
  rival.lap = 3;
  let seen = 0;
  for (let d = -15; d <= road.length; d += 5) {
    viewer.d = d;
    const visible = dog.visible;
    group.zelda((d + 15) / 63, viewer);
    assert.equal(dog.visible, road.length - d <= 125);
    if (dog.visible && !visible) seen++;
  }
  assert.equal(seen, 1);
  viewer.d = road.length - 40;
  rival.d = road.length - 60;
  group.zelda(30, viewer);
  const first = pose(dog);
  group.zelda(30, rival);
  assert.deepEqual(pose(dog), first);
  rival.d = -15;
  group.zelda(30, rival);
  assert.ok(!dog.visible);
  group.zelda(30, viewer);
  assert.deepEqual(pose(dog), first);
  viewer.cut = {};
  group.zelda(30, viewer);
  assert.ok(!dog.visible);
  viewer.cut = null;
  viewer.d = road.length + 1;
  group.zelda(30, viewer);
  assert.ok(!dog.visible);
  group.dispose();
  assert.equal(scene.children.length, 0);
}

// Track a whole loop on a straight. Check clearance from the arch posts,
// direction of travel, and continuous movement through both turns.
const straight = {
  length: 1000,
  wrap: d => (d % 1000 + 1000) % 1000,
  frame: (d, x) => ({ pos: new T.Vector3(-x, 0, d), yaw: 0 }),
};
viewer.d = 970;
const finish = sharonAnimals(scene, straight, viewer, [viewer,rival], [viewer], false);
const runner = scene.getObjectByName("Zelda");
let forward = false, backward = false;
for (let tick = 0; tick <= 300; tick++) {
  const previous = runner.position.clone();
  finish.tick(30 + tick / 60);
  const { x, z } = runner.position;
  assert.ok(runner.visible && x <= -6.5 && x >= -9.1 && z >= 981 && z <= 996);
  if (!tick) continue;
  const step = runner.position.clone().sub(previous);
  assert.ok(step.length() > .1 && step.length() < .11);
  assert.ok(step.normalize().dot(runner.getWorldDirection(new T.Vector3())) > .99);
  forward ||= step.z > .9;
  backward ||= step.z < -.9;
}
assert.ok(forward && backward);
rival.d = runner.position.z;
rival.x = 7.5;
finish.tick(35);
assert.ok(-runner.position.x > rival.x + 2.5);
finish.dispose();
assert.equal(scene.children.length, 0);
console.log("Zelda finish loop, shared views, desktop export, birds and disposal passed.");

// Every New York route has one Ada, even when cameras visit in reverse
// order. Her pose is independent of the number of local players.
for (let course=0; course<22; course++) {
  const ny=[3,9,10,11,14].includes(course);
  const camera={d:0,x:0}, far={d:156,x:0};
  const group=sharonAnimals(scene,straight,camera,[camera,far],[far,camera],false,course);
  const ada=scene.getObjectByName("Ada");
  assert.equal(!!ada,ny,"Ada course "+course);
  if(ny) {
    assert.ok(ada.getObjectByName("Pink bone tag") && ada.getObjectByName("Plume"));
    assert.equal(ada.getObjectByName("Tongue"),undefined);
    assert.ok(zelda.root.getObjectByName("Tongue"));
    group.zelda(0,camera);
    assert.ok(ada.visible && ada.position.z>=3 && ada.position.z<=17);
    const first=pose(ada);
    group.zelda(.8,camera);
    assert.notDeepEqual(pose(ada),first);
    group.zelda(.8,far);
    assert.ok(!ada.visible);
    group.zelda(0,camera);
    assert.deepEqual(pose(ada),first);
    assert.ok(!scene.getObjectByName("Zelda").visible);
  }
  group.dispose();
  assert.equal(scene.children.length,0);
}
console.log("Ada appears at each New York start and shares one pose across views.");
