import { play } from "./race.js";
import { vehicle, names } from "./models.js";
import { cloudCarnival, pumpkinParade, localCups } from "./catalog.js";
import { Group } from "three";
import assert from "node:assert/strict";
// Repeatable rival speeds for the steering and pickup regression.
let seed = 42;
const random = () =>
  (seed = (Math.imul(1664525, seed) + 1013904223) >>> 0) / 4294967296;
const listeners = {},
  hud = {},
  labels = {
    "#hud": hud,
    "#pauseAssist": { append(button) { listeners.assist = button; } },
  };
globalThis.window = { addEventListener: (key, fn) => (listeners[key] = fn) };
globalThis.document = {
  querySelector: (sel) => (labels[sel] ??= { append() {} }),
  querySelectorAll: () => [],
  createElement: type => type === "button" ? { classList: new Set(), setAttribute() {} } : ({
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
// Keep the old seeded race order and try both play styles on the bonus courses.
const tracks = localCups.flatMap(c => c.tracks).sort((a, b) => a - b);
const laps = tracks.flatMap(where => where === cloudCarnival || where === pumpkinParade
  ? [{ where, paint: false }, { where, paint: true }]
  : [{ where, paint: where % 2 === 1 }]);
for (const { where, paint } of laps) {
  let result;
  const switches = [];
  const who = 6 + where % 4;
  const game = play({
    renderer: { render() {}, setSize() {}, setPixelRatio() {} },
    random, who, where, models,
    shade: new Group(),
    beep() {},
    show(title, html, actions) { listeners.resume = actions.Resume; },
    onSteering: (seat, on) => switches.push([seat, on]),
    onFinish: (finish) => (result = finish),
  });
  // Leave the steering and acceleration to the assists. Alternate between
  // hands-off races and holding the paint button from the countdown.
  if (paint) listeners.keydown({ type: "keydown", code: "KeyF", preventDefault() {} });
  let time = performance.now();
  const tryPause = where === cloudCarnival && !paint;
  for (let j = 0; j < 1600 && !result; j++) {
    if (tryPause && (j === 74 || j === 82)) {
      labels["#pause"].onclick();
      listeners.assist.onclick();
      listeners.resume();
    }
    listeners.frame((time += 175));
  }
  if (tryPause) assert.deepEqual(switches, [[0, false], [0, true]]);
  assert.ok(result?.time > 0 && hud.innerHTML.includes("Lap 1/1"));
  assert.equal(new Set(result.ids).size, 6);
  assert.ok(names.slice(6).every(name => result.order.includes(name)));
  assert.equal(result.ids[result.place - 1], who);
  if (!paint) assert.equal(result.tags, 0);
  assert.equal(result.stars, paint ? 6 : 4, "Star count on course " + where);
  assert.equal(result.scores[0].mask, paint ? 0b111111 : 0b101101, "Missed station on course " + where);
  tags += result.tags;
  console.log(where, names[who], result.time.toFixed(2), result.tags, "tags", result.stars, "stars");
  for (let j = 0; j < 10; j++) listeners.frame((time += 100));
  assert.ok(labels["#podium"].innerHTML.includes(result.order[0] + " wins!"));
  game.dispose();
}
assert.ok(tags > 0);
