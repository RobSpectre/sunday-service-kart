import assert from "node:assert/strict";
import * as T from "three";
import { batch, box, group, thinPlanting } from "./scenery-parts.js";
import { flowers, kit, put, tuft } from "./trackside.js";

// Identical props share one geometry, whichever road they stand beside.
const crate = () => kit("test crate", a => {
  box(a, 0xffaa00, 0, .5, 0, 1, 1, 1);
  box(a, 0xff0000, 0, 1.1, 0, .5, .2, .5);
});
assert.equal(crate()[0], crate()[0]);
assert.equal(tuft(1, 2)[0], tuft(1, 2)[0]);
assert.notEqual(tuft(1, 2)[0], tuft(1, 3)[0]);

const world = group();
for (let i = 0; i < 90; i++) put(world, tuft(), i * .5, 0, 3);
put(world, flowers("test", [0xff0000]), 2, 0, 2);
for (let i = 0; i < 5; i++) put(world, crate(), i, 0, 1);
batch(world, () => null);
const meshes = [];
world.traverse(o => { if (o.isInstancedMesh) meshes.push(o); });
assert.equal(meshes.length, 3);
const grass = meshes.find(m => m.userData.planted === 90);
const crates = meshes.find(m => m.count === 5);

// Lower tiers thin the planting evenly along the verge, never the props.
const matrix = new T.Matrix4(), bounds = grass.boundingSphere.clone();
for (const [tier, share] of [["Performance", .34], ["Balanced", .67], ["Quality", 1]]) {
  thinPlanting(world, tier);
  assert.equal(grass.count, Math.ceil(90 * share));
  assert.equal(crates.count, 5);
  assert.equal(meshes.find(m => m.userData.planted === 1).count, 1);
  const xs = [];
  for (let i = 0; i < grass.count; i++) { grass.getMatrixAt(i, matrix); xs.push(matrix.elements[12]); }
  xs.sort((a, b) => a - b);
  for (let i = 1; i < xs.length; i++) assert.ok(xs[i] - xs[i - 1] <= 1.51);
  assert.ok(grass.boundingSphere.equals(bounds));
}
console.log("Trackside kits share geometry and thin evenly on lower tiers.");
