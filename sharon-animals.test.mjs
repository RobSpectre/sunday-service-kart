import assert from "node:assert/strict";
import * as T from "three";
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
assert.ok(zelda.root.getObjectByName("Zelda's brass tag"));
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
assert.ok(dog.visible && hen.visible && !guinea.visible);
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
// Every viewport gets its own roadside passes even when the drivers
// are far apart. The farm's birds belong to Sharon alone.
for (const id of [1,2,3,4,5,6,7,8,9,10,11,20,21]) {
  const road=courseCurve(id);
  const group=sharonAnimals(scene,road,viewer,[viewer,rival],[viewer,rival],false);
  assert.equal(scene.getObjectByName("Farm hen"), undefined);
  const dog=scene.getObjectByName("Zelda");
  const name=scene.getObjectByName("Zelda name sign");
  for (const r of [viewer,rival]) {
    let seen=0, visible=false;
    for(let t=0;t<road.length/63;t+=.08) {
      r.d=t*63-15;
      group.zelda(t,r);
      if(name.visible&&!visible)seen++;
      visible=name.visible;
      if(visible)assert.ok(dog.visible && dog.position.toArray().every(Number.isFinite));
    }
    assert.ok(seen>=4,"Zelda passes on "+id);
  }
  group.dispose();
}
console.log(
  "Zelda gallop, animal placement, deterministic evasion, time trial and disposal passed.",
);
