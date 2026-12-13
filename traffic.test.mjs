import assert from "node:assert/strict";
import { Group } from "three";
import { courseCurve } from "./routes.js";
import { roadside } from "./roadside.js";
import { streetTraffic, trafficPose } from "./traffic.js";

const noop = () => {};
const initial = { period: 4.9, start: 300, speed: 21, offset: 0, side: -1 };
const pose = (t) => trafficPose({ ...initial }, t);
assert.equal(pose(0).signal, -1);
assert.equal(pose(1.1).x, pose(0).x, "The signal precedes the swerve");
assert.ok(pose(1.53).braking && pose(1.53).lateral < 0);
assert.ok(pose(2.7).x < 0 && !pose(2.7).signal);
assert.equal(pose(5).signal, 1);
for (let i = 0; i < 600; i++) {
  const t = i / 60,
    now = pose(t);
  const measured = (pose(t + 0.001).d - pose(t - 0.001).d) / 0.002;
  assert.ok(Math.abs(measured - now.v) < 0.001 && now.v > 0);
  assert.ok(Math.abs(now.x) < 3.3);
  assert.ok(!now.lateral || now.signal === Math.sign(now.lateral));
}

for (const id of [0, 1, 4, 5])
  assert.equal(
    streetTraffic(new Group(), id, courseCurve(id), [], {}, noop),
    undefined,
  );

for (const id of [2, 3, 6, 7, 8, 9, 10, 11]) {
  const scene = new Group(),
    route = courseCurve(id);
  const viewer = { d: 0, x: 0 };
  const actors = streetTraffic(scene, id, route, [], viewer, noop);
  const fleet = scene.getObjectByName("Street traffic");
  assert.ok(fleet.children.length >= 5);
  if (id === 7) assert.ok(fleet.children.every((o) => o.name === "janitor"));
  actors.tick(-1);
  assert.equal(fleet.visible, false);
  for (let n = 0; n < 12; n++) {
    viewer.d = (route.length * n) / 12;
    actors.tick(21 + n);
    for (const o of fleet.children) {
      if (!o.visible) continue;
      o.updateMatrixWorld(true);
      o.traverse((mesh) =>
        assert.ok(mesh.matrixWorld.elements.every(Number.isFinite)),
      );
    }
  }
  actors.dispose();
  assert.equal(scene.children.length, 0);
}

// Test a full-speed hit across the lap seam from two network viewpoints.
// The vehicle isn't visible to the second observer. It must still collide.
function collide(remote, extra = {}) {
  const route = courseCurve(10),
    scene = new Group();
  const count = Math.round(route.length / 250);
  const cab = trafficPose(
    { ...initial, start: (0.51 * route.length) / count },
    1.53,
  );
  const driver = {
    d: route.length + cab.d - 1,
    x: cab.x,
    v: 83,
    height: 0,
    ...extra,
  };
  const viewer = remote ? { d: cab.d + 600, x: 0 } : driver;
  let calls = 0;
  const actors = streetTraffic(
    scene,
    10,
    route,
    [driver],
    viewer,
    () => calls++,
  );
  actors.tick(1.53);
  const speed = driver.v;
  actors.tick(1.54);
  assert.equal(driver.v, speed, "A single contact must cost speed only once");
  assert.equal(calls, remote || speed === 83 ? 0 : 1);
  actors.dispose();
  return driver;
}
assert.ok(collide(false).v < 83);
assert.deepEqual(collide(false), collide(true));
for (const immune of [
  { shield: 3 },
  { height: 2 },
  { rail: {} },
  { wall: {} },
  { cut: {} },
  { finished: 1 },
])
  assert.equal(collide(false, immune).v, 83);

const warning = {};
globalThis.document = { querySelector: () => warning };
const route = courseCurve(7),
  viewer = { d: 0, x: 0 };
const mall = roadside(new Group(), 7, route, [], noop, null, viewer);
let ghosts = 0,
  last;
for (let d = 0; d < route.length; d += 4) {
  viewer.d = d;
  mall.tick(5);
  if (warning.textContent === "Mall ghosts" && last !== warning.textContent)
    ghosts++;
  last = warning.textContent;
}
assert.equal(ghosts, 3);
mall.dispose();
console.log(
  "Traffic on 8 courses, advance signals, collision immunity, multiplayer and 3 mall crossings passed.",
);
