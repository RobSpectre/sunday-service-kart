import assert from "node:assert/strict";
import { Color, Group, MeshStandardMaterial, Vector3 } from "three";
import { addCoat, coatAmount, coatDose, coatLayers, coatLife, dryCoat, paintCoats } from "./paint-coat.js";
import { fitKart, kartRig } from "./kart-rig.js";
import { splash, startKart } from "./kart-party.js";
import { markers } from "./paint-markers.js";
import { colors, names, vehicle } from "./models.js";

// Liveries and faces draw on a canvas. Only their materials matter here.
const context = new Proxy({}, { get: (_, key) => key === "measureText" ? () => ({ width: 1 }) :
  () => ({ addColorStop() {} }), set: () => true });
globalThis.document = { createElement: () => ({ style: {}, getContext: () => context }) };
globalThis.Path2D ??= class { lineTo() {} closePath() {} };

const splat = (paint, dose, x = 0, z = -1) => ({ paint, dose, x, y: 0, z });

// Twelve painters share the track. Measure every pair in OKLab.
{
  const eye = colors.map(hex => {
    const { r, g, b } = new Color(hex);
    const l = Math.cbrt(.4122 * r + .5363 * g + .0514 * b), m = Math.cbrt(.2119 * r + .6807 * g + .1074 * b),
      s = Math.cbrt(.0883 * r + .2817 * g + .63 * b);
    return new Vector3(.2105 * l + .7936 * m - .0041 * s, 1.978 * l - 2.4286 * m + .4506 * s, .0259 * l + .7828 * m - .8087 * s);
  });
  for (let i = 0; i < eye.length; i++) for (let j = 0; j < i; j++)
    assert.ok(eye[i].distanceTo(eye[j]) > .14, names[i] + " and " + names[j] + " throw the same colour");
}

// Repeated hits from one shooter build from a splat to a full coat.
{
  const coat = [];
  addCoat(coat, splat(3, coatDose(17)), 10);
  assert.ok(coatAmount(coat, 10) > .25 && coatAmount(coat, 10) < .5);
  for (let i = 1; i < 6; i++) addCoat(coat, splat(3, coatDose(17)), 10 + i * .1);
  assert.equal(coat.length, 1);
  assert.ok(coatAmount(coat, 10.5) > .85);
  // It only ever thins out, and is gone in 10 to 14 seconds.
  let last = 1;
  for (let t = 10.5; t < 30; t += .25) {
    const wet = coatAmount(coat, t);
    assert.ok(wet <= last);
    if (t < 19) assert.ok(wet > .05);
    last = wet;
  }
  assert.equal(dryCoat(coat, 20), 1);
  assert.equal(dryCoat(coat, 24.6), 0);
  assert.ok(coatLife(.3) >= 10 && coatLife(1) <= 14);
}

// The latest colours stay on as patches, newest on top.
{
  const coat = [];
  for (const paint of [2, 5, 2, 11]) addCoat(coat, splat(paint, .5), 60);
  assert.deepEqual(coat.map(l => l.paint), [5, 2, 11]);
  assert.ok(coat[1].amount > .7);
  addCoat(coat, splat(11, .5, 0, 1), 61);
  assert.equal(coat.length, coatLayers);
  addCoat(coat, splat(9, .5), 62);
  assert.equal(coat.length, coatLayers);
  assert.equal(coat.at(-1).paint, 9);
  assert.ok(coat.every(l => l.paint !== 5), "A new colour covers the oldest");
  assert.ok(coat.every(l => Math.abs(Math.hypot(l.x, l.y, l.z) - 1) < 1e-6));
}

for (const m of markers) assert.ok(coatDose(m.driver + m.kart) >= .28 && coatDose(m.driver + m.kart) <= .8);

// Every kart and driver swaps to wet materials and gets its own back. The
// driver keeps the paint on foot while the kart keeps its own.
const route = { height: () => 0, frame: (d, x = 0) => ({
  pos: new Vector3(-x, 0, d), f: new Vector3(0,0,1), side: new Vector3(-1,0,0), yaw: 0, grade: 0 }) };
const paint = new MeshStandardMaterial({ vertexColors: true });
const materials = node => {
  const list = [];
  node.traverse(o => o.isMesh && list.push(o.material));
  return list;
};
const scene = new Group(), rigs = new Map();
const racers = names.map((_, id) => {
  const rig = kartRig(vehicle(id), id, paint, false, true);
  rigs.set(id, rig);
  const base = new Group();
  scene.add(base);
  base.add(rig.m);
  base.position.set(0, 0, id * 8);
  const r = { id, base, d: id * 8, x: 0, v: 0, height: 0, cut: null, ...rig };
  startKart(r);
  return r;
});
const before = racers.map(r => materials(r.m));
const coats = paintCoats(scene, route, racers, rigs);
coats.draw(0, racers);
coats.draw(.02, racers);
assert.deepEqual(racers.map(r => materials(r.m)), before, "Clean karts share their materials");
for (const r of racers) {
  const by = racers[(r.id + 1) % racers.length];
  assert.ok(splash(r, markers[0], 1, by, new Vector3(0, 1.5, r.d - 1.6)));
  assert.equal(r.stains[0].paint, by.id);
}
coats.draw(1, racers);
for (const [i, r] of racers.entries()) {
  assert.ok(materials(r.m).every((m, j) => m !== before[i][j]), "Unpainted part on " + names[i]);
  assert.equal(r.stains.length, 0);
  const [layer] = coats.shells.get(r.id).coat;
  assert.ok(layer.z < -.8, "Paint on the back bumper");
  assert.ok(Number.isInteger(colors[layer.paint]));
}
const [r] = racers;
r.onFoot = true;
r.kart = { ...r.kart, x: 4, d: 0, cut: null };
fitKart(r, rigs.get(r.id), scene, route);
splash(r, markers[0], 2, racers[3], new Vector3(1, 2, 0));
coats.draw(2, racers);
assert.equal(coats.suits.get(r).coat.length, 2);
assert.equal(coats.shells.get(r.id).coat.length, 1, "The parked kart was not hit");
for (let t = 2; t < 17; t += .1) coats.draw(t, racers);
r.onFoot = false;
fitKart(r, rigs.get(r.id), scene, route);
const parts = list => list.flat().map(m => m.uuid).sort();
assert.deepEqual(parts(racers.map(r => materials(r.m))), parts(before), "Everything is clean again");

// A hit without a shooter, or on a protected driver, leaves no mark.
splash(racers[1], markers[0], 20);
racers[2].shield = 30;
splash(racers[2], markers[0], 20, racers[1], new Vector3());
assert.equal(racers[1].stains.length + racers[2].stains.length, 0);
coats.dispose();
assert.equal(scene.children.filter(o => o.isInstancedMesh).length, 0);
console.log(`Paint coats checked on ${names.length} karts and drivers.`);
