import { play } from "./race.js";
import { vehicle, names } from "./models.js";
import { Group } from "three";
import assert from "node:assert/strict";
// Repeatable rival speeds for the steering and pickup regression.
let seed = 42;
const random = () =>
  (seed = (Math.imul(1664525, seed) + 1013904223) >>> 0) / 4294967296;
const listeners = {},
  hud = {},
  labels = { "#hud": hud };
globalThis.window = { addEventListener: (key, fn) => (listeners[key] = fn) };
globalThis.document = {
  querySelector: (sel) => (labels[sel] ??= { append() {} }),
  querySelectorAll: () => [],
  createElement: () => ({
    style: {},
    remove() {},
    getContext: () => ({
      clearRect() {},
      stroke() {},
      beginPath() {},
      arc() {},
      fill() {},
    }),
  }),
};
globalThis.Path2D = class {
  lineTo() {}
  closePath() {}
};
Object.assign(globalThis, {
  devicePixelRatio: 1,
  innerWidth: 1000,
  innerHeight: 650,
  cancelAnimationFrame() {},
  requestAnimationFrame: (fn) => (listeners.frame = fn),
});
const models = Array.from({ length: names.length }, (_, i) => vehicle(i));
for (const model of models)
  model.traverse((obj) => {
    if (obj.isMesh)
      assert.ok(
        obj.geometry.attributes.position.array.every(Number.isFinite),
        obj.geometry.type,
      );
  });
assert.deepEqual(names.slice(6), ["Callan", "Gavin", "Brian", "Nolan"]);
let tags = 0;
for (let where = 0; where < 12; where++) {
  let result;
  const who = 6 + where % 4;
  const game = play({
    renderer: { render() {}, setSize() {}, setPixelRatio() {} },
    random, who, where, models,
    shade: new Group(),
    beep() {},
    onFinish: (finish) => (result = finish),
  });
  // Leave the steering and acceleration to the assists. Alternate between
  // hands-off races and holding the paint button from the countdown.
  if (where % 2) listeners.keydown({ type: "keydown", code: "KeyF", preventDefault() {} });
  let time = performance.now();
  for (let j = 0; j < 1600 && !result; j++) listeners.frame((time += 175));
  assert.ok(result?.time > 0 && hud.innerHTML.includes("Lap 1/1"));
  assert.equal(new Set(result.ids).size, 6);
  assert.ok(names.slice(6).every(name => result.order.includes(name)));
  assert.equal(result.ids[result.place - 1], who);
  if (where % 2 === 0) assert.equal(result.tags, 0);
  tags += result.tags;
  console.log(where, names[who], result.time.toFixed(2), result.tags, "tags");
  for (let j = 0; j < 10; j++) listeners.frame((time += 100));
  assert.ok(labels["#podium"].innerHTML.includes(result.order[0] + " wins!"));
  game.dispose();
}
assert.ok(tags > 0);
