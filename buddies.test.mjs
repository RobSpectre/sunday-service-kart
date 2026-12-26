import assert from "node:assert/strict";
import { Group, Matrix4, MeshStandardMaterial, PerspectiveCamera, Vector3 } from "three";
import { buddyNames, createBuddy } from "./buddies.js";
import { stationModel } from "./station-art.js";
import { colors, crew, names, regulars, vehicle } from "./models.js";
import { chassisOf, costume, liveries } from "./costumes.js";
import { kartRig } from "./kart-rig.js";
import { pose } from "./motion.js";
import { sampleVictory } from "./victory.js";
import sheet from "./UnityClient/Assets/Resources/VictoryMoves.json" with { type: "json" };

// The two renderers share the named joints. No canvas is required to check
// that a full split race can use independent models, clocks and reactions.
assert.equal(createBuddy({}, -1), null);
assert.equal(createBuddy({}, buddyNames.length), null);
assert.deepEqual(buddyNames, ["Pip", "Twinkle", "Sprout", "Zip"]);

const racers = buddyNames.map((_, count) => ({ base: new Group(), count, v: 0, height: 0, air: 0 }));
const friends = racers.map((r, id) => createBuddy(r, id));
const cameras = racers.map((_,id) => {
  const camera = new PerspectiveCamera(62, id % 2 ? 16 / 9 : 9 / 16, .08, 210);
  camera.position.set(0, 4.4, id % 2 ? -7.45 : -9);
  camera.lookAt(0, .81, 6.7);
  camera.updateMatrixWorld();
  return camera;
});
const checkMesh = o => {
  if (!o.isMesh) return;
  for (const a of Object.values(o.geometry.attributes)) assert(a.array.every(Number.isFinite));
  assert(o.matrixWorld.elements.every(Number.isFinite));
};
for (const [i, pet] of friends.entries()) {
  const r = racers[i], camera = cameras[i];
  const part = name => pet.model.getObjectByName(name);
  pet.update(-3, 0, camera);
  const resting = part("wingL").rotation.z;
  r.v = 44;
  pet.update(.3, 0, camera);
  assert.notEqual(part("wingL").rotation.z, resting);
  assert.equal(part("glints").visible, false);
  assert.equal(part("eyes").visible, true);
  pet.update(.4, 1, camera);
  pet.update(.82, 1, camera);
  assert(part("glints").visible && part("happy").visible && !part("eyes").visible);
  const pose = pet.model.position.clone();
  const wing = part("wingR").rotation.z;
  pet.update(.82, 1, camera);
  assert(pose.equals(pet.model.position), "A paused race holds its pose");
  assert.equal(part("wingR").rotation.z, wing);
  pet.update(2, 1, camera);
  assert(!part("glints").visible && !part("happy").visible && part("eyes").visible);
  const before = pet.model.quaternion.clone();
  r.air = .5;
  r.height = .7;
  pet.update(2.1, 1, camera);
  pet.update(2.44, 1, camera);
  assert(pet.model.quaternion.angleTo(before) > 2.4, "Hop triggers a roll");
  assert(pet.model.position.y > 2.4);
  r.air = r.height = 0;
  r.base.rotation.y = .71;
  pet.update(3.5, 1, camera);
  r.base.updateMatrixWorld();
  r.base.traverse(checkMesh);
  assert(pet.model.visible);
  const position = pet.model.getWorldPosition(new Vector3());
  assert(Math.abs(position.x) > 1.7, "Leave the driver's silhouette clear");
  const projected = position.project(camera);
  assert(Math.abs(projected.x) < .84 && Math.abs(projected.y) < .84);
  for (const name of ["wingL","wingR","eyes","happy","glints","tail"])
    assert(part(name)?.children[0].isMesh);
  const station = stationModel(i);
  station.updateMatrixWorld();
  station.traverse(checkMesh);

  // A very narrow portrait layout needs room for entire outstretched
  // wings and glints, even when a jump and a star happen together.
  camera.aspect = .44;
  camera.position.set(0, 4.4, -9);
  camera.lookAt(0, .81, 6.7);
  camera.updateProjectionMatrix();
  camera.updateMatrixWorld();
  const vp = new Matrix4().multiplyMatrices(camera.projectionMatrix, camera.matrixWorldInverse);
  const transform = new Matrix4(), p = new Vector3();
  r.air = .5;
  for (const t of [3.6, 3.81, 3.98, 4.09]) {
    pet.update(t, 2, camera);
    assert(pet.model.visible && pet.model.scale.x < .53);
    r.base.updateMatrixWorld();
    let edge = 0;
    pet.model.traverseVisible(o => {
      if (!o.isMesh) return;
      transform.multiplyMatrices(vp, o.matrixWorld);
      const pts = o.geometry.attributes.position;
      for (let j = 0; j < pts.count; ++j)
        edge = Math.max(edge, Math.abs(p.fromBufferAttribute(pts, j).applyMatrix4(transform).x));
    });
    assert(edge < 1, `${buddyNames[i]} clipped the edge of the screen`);
  }
}

for (const [i,pet] of friends.entries()) {
  for (const [j,cam] of cameras.entries())
    assert.equal(cam.layers.test(pet.model.layers), i === j, "Buddies stay in their own split view");
  racers[i].finished = 4;
  racers[i].parade = .3;
  pet.update(4.3, 1);
  assert(pet.model.layers.isEnabled(0) && pet.model.getObjectByName("glints").visible);
  pet.dispose();
  assert.equal(racers[i].base.children.length, 0);
}

// Run the actual costume pivots through two repeats. The canvas fallback
// omits face paint and number plates but preserves all the geometry.
globalThis.document = { createElement: () => ({ getContext: () => ({}) }) };
const paint = new MeshStandardMaterial({ vertexColors: true });
assert.equal(sampleVictory(5, 2), null);
assert.equal(sheet.moves.length, crew.length);

// Pickers, results and the minimap tell all of the drivers apart by name and
// colour. A shared chassis needs its own paint for the same reason.
assert.equal(names.length, regulars.length + crew.length);
assert.equal(new Set(names).size, names.length);
assert.equal(new Set(colors).size, names.length);
assert.equal(new Set(crew.map(chassisOf)).size, crew.length);
assert(crew.every(id => regulars.includes(chassisOf(id))));
assert(liveries.every(id => costume(id).paint !== colors[chassisOf(id)]));
for (const id of crew) {
  let triangles = 0;
  vehicle(id).traverse(({ geometry: g }) => {
    if (g) triangles += (g.index ?? g.attributes.position).count / 3;
  });
  assert(triangles < 112000, `${names[id]} has ${triangles} triangles`);
}

for (const [i, clip] of sheet.moves.entries()) {
  const id = i + 6;
  const car = vehicle(id);
  const grip = car.children.find(o => o.name === "arm").children[1].position;
  const r = { ...kartRig(car, id, paint), id, base: new Group(), v: 27,
    travel: 0, turn: .12, yaw: 0, winner: true };
  r.base.add(r.m);
  const buddy = createBuddy(r, i % 4);
  const axles = r.wheels.map(w => w.position.clone());
  const shoulders = r.arms.map(a => a.position.clone());
  const point = new Vector3();
  let raised = 0, bank = 0;
  for (let frame = 0; frame <= Math.ceil(clip.duration * 60); ++frame) {
    r.parade = frame / 30;
    r.travel += .9;
    pose(r, 50 + r.parade, 1 / 30, 0);
    buddy.update(50 + r.parade, 2);
    assert.equal(buddy.model.getObjectByName("happy").visible, r.victory.pet[4] > 62);
    assert(buddy.model.position.x > 1.5);
    bank = Math.max(bank, Math.abs(r.m.rotation.z));
    for (const [j, wheel] of r.wheels.entries()) {
      point.copy(wheel.position).applyQuaternion(r.m.quaternion).add(r.m.position);
      point.y -= .085;
      assert(point.distanceTo(axles[j]) < 1e-6, "Suspension must leave all four hubs planted");
    }
    for (const [j, arm] of r.arms.entries()) {
      assert(arm.position.equals(shoulders[j]) && arm.scale.z === 1);
      raised = Math.max(raised, -arm.rotation.x);
      point.copy(grip);
      point.x = -Math.sign(arm.position.x) * Math.abs(point.x);
      point.applyQuaternion(arm.quaternion).add(arm.position);
      assert(point.distanceTo(r.head.position) > .95, "Keep gloves outside the face");
    }
  }
  assert(raised > .5 && bank > .01 && bank < .06);
  assert.deepEqual(sampleVictory(id, 0), sampleVictory(id, clip.duration));
  buddy.dispose();
}
delete globalThis.document;
console.log("All four companions passed idle, race, star, pause, jump, framing, split and victory checks.");
