import assert from "node:assert/strict";
import { Group, Scene, Vector3 } from "three";
import { exhaust } from "./driving.js";
import { rewards } from "./rewards.js";

const height = (x, z) => 34 + z * 0.085 - x * 0.028;
const scene = new Scene();
function kart(id, local = true) {
  const base = new Group(),
    m = new Group();
  scene.add(base);
  base.add(m);
  m.position.y = 0.085;
  const r = { id, m, base, x: 0, v: 53, level: 0, slide: 0 };
  const emit = exhaust(r, scene, { height }, local);
  const [light, road] = scene.children.slice(-2);
  let t = 0;
  function step(dt = 1 / 60) {
    t += dt;
    base.position.z += r.v * dt;
    base.position.y = height(0, base.position.z);
    emit(t, dt);
    for (const { geometry: g } of [road, light]) {
      const attr = g.getAttribute("origin");
      assert.ok(g.instanceCount <= attr.count);
      assert.ok(
        attr.data.array
          .subarray(0, g.instanceCount * 16)
          .every(Number.isFinite),
      );
    }
  }
  return { r, light, road, step, emit, now: () => t };
}
function count(mesh, mode) {
  const g = mesh.geometry;
  let result = 0;
  for (let i = 0; i < g.instanceCount; i++)
    if (g.getAttribute("origin").getW(i) === mode) result++;
  return result;
}
const { r, light, road, step, emit, now } = kart(2);
step();
assert.ok(!light.visible && !road.visible);
r.braking = true;
for (let i = 0; i < 15; i++) step();
assert.ok(count(road, 0) > 0 && count(road, 1) > 0);
const pos = road.geometry.getAttribute("origin");
for (let i = 0; i < road.geometry.instanceCount; i++) {
  if (pos.getW(i) !== 0) continue;
  assert.ok(
    Math.abs(pos.getY(i) - height(pos.getX(i), pos.getZ(i)) - 0.078) < 0.001,
  );
}
r.braking = false;
r.air = 1;
const marks = count(road, 0);
for (let i = 0; i < 6; i++) step();
assert.equal(count(road, 0), marks);
r.air = 0;
r.landed = now();
r.impactSpeed = 20;
const dust = count(road, 1);
step();
assert.ok(count(road, 1) > dust);
r.gleam = now();
step();
assert.equal(count(light, 2), 18);
r.slide = 1;
for (let level = 1; level <= 4; level++) {
  r.level = level;
  for (let j = 0; j < 24; j++) step(1 / 120);
  assert.ok(count(light, 3) > 0);
}
r.slide = r.level = 0;
r.surface = "dirt";
step(0.24);
step();
assert.ok(count(road, 1) > 0);
r.surface = "asphalt";
r.boost = now() + 1;
step();
assert.ok(count(light, 4) > 0 && count(light, 5) > 0);
for (let i = 0; i < 165; i++) step();
assert.ok(!light.visible && !road.visible);
emit.dispose();
emit.dispose();
assert.deepEqual(scene.children, [r.base]);

const turning = kart(1);
turning.r.sideForce = 36;
for (let i = 0; i < 12; i++) turning.step();
assert.ok(count(turning.road, 1) > 0, "Hard cornering scrubs both tires");
turning.r.sideForce = 0;
for (let i = 0; i < 90; i++) turning.step();
assert.equal(count(turning.road, 1), 0, "Smoke clears on the straight");
turning.r.v = 9;
turning.r.acceleration = 11;
for (let i = 0; i < 12; i++) turning.step();
assert.ok(count(turning.road, 1) > 0, "Launch smoke");
turning.emit.dispose();

const brock = kart(4, false);
brock.r.boost = 1;
brock.r.m.rotation.z = 0.42;
brock.r.base.rotation.y = -0.4;
brock.step();
const nozzle = new Vector3(0, 0.88, -2.36).applyMatrix4(brock.r.m.matrixWorld);
const glow = brock.light.geometry.getAttribute("origin");
assert.ok(
  new Vector3().fromBufferAttribute(glow, 0).distanceTo(nozzle) < 0.00001,
);
assert.ok(
  count(brock.light, 4) > 0 && count(brock.light, 5) === 0,
  "No remote speed lines",
);
brock.r.base.visible = false;
brock.step();
assert.ok(!brock.light.visible);
brock.emit.dispose();

const coins = rewards(scene, { height, length: 20, cuts: [] }, r, () => {});
r.bellCenter = new Vector3(0, 34, 0);
r.bellTime = 0;
coins.draw(0.4, [r]);
const waves = scene.children.at(-1);
assert.equal(waves.count, 3);
assert.ok(Math.abs(waves.instanceMatrix.getComponent(0, 13) - 34.26) < 0.001);
coins.dispose();
console.log(
  "World-space tyre, drift, dust, glint, boost and remote rocket effects passed.",
);
