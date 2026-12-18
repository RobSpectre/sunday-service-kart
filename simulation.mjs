import { items } from "./pickups.js";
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
const models = Array.from({ length: 6 }, (_, i) => vehicle(i));
for (const model of models)
  model.traverse((obj) => {
    if (obj.isMesh)
      assert.ok(
        obj.geometry.attributes.position.array.every(Number.isFinite),
        obj.geometry.type,
      );
  });
for (let where = 0; where < 4; where++) {
  let result;
  const game = play({
    renderer: { render() {}, setSize() {}, setPixelRatio() {} },
    random,
    // Drive the Sharon rail manually. On the remaining courses the
    // hands-off run needs steering assist to stay in the crate lanes.
    smartSteering: where !== 0,
    who: where,
    where,
    models,
    shade: new Group(),
    beep() {},
    onFinish: (finish) => (result = finish),
  });
  listeners.keydown({ type: "keydown", code: "KeyW" });
  let time = performance.now();
  const events = new Set(),
    loot = new Set();
  const press = (code) =>
    listeners.keydown({ type: "keydown", code, preventDefault() {} });
  for (let j = 0; j < 4000 && !result; j++) {
    // Steer from the left grid slot onto the first rail in Sharon.
    if (!where && j === 22) press("KeyD");
    if (!where && j === 27) listeners.keyup({ type: "keyup", code: "KeyD" });
    listeners.frame((time += 175));
    events.add(labels["#item"].textContent);
    // Finish the rail combo before firing, so its announcement survives.
    if ((where !== 0 || j > 45) && !labels["#item"].disabled) {
      loot.add(labels["#item"].textContent.split(" · ")[0].split(" ×")[0]);
      events.add(labels["#item"].textContent);
      press("KeyF");
    }
    if (/^(Trick|Chain|Launch)/.test(labels["#hop"].textContent)) {
      press("Space");
      listeners.keyup({ type: "keyup", code: "Space", preventDefault() {} });
    }
    events.add(labels["#alert"].textContent);
    if (where === 2) events.add(labels["#speed"].textContent);
  }
  assert.ok(events.has("Rolling…"), "Missing slot reel");
  for (const item of items)
    assert.ok(loot.has(item), item + " not collected in course " + where);
  if (where === 2) assert.ok(events.has("186 mph"), "AMG reaches 186 mph");
  if (!where) assert.ok(events.has("Grinding!") && events.has("Triple boost!"));
  assert.ok(result?.time > 0 && hud.innerHTML.includes("Lap 3/3"));
  console.log(where, result.time, result.order);
  for (const name of names) assert.ok(result.order.includes(name));
  for (let j = 0; j < 10; j++) listeners.frame((time += 100));
  assert.ok(labels["#podium"].innerHTML.includes(result.order[0] + " wins!"));
  game.dispose();
}

// Run the same two-seat room from two different viewpoints and render cadences.
// Both browsers must agree even when one receives several packets per frame.
labels.dialog = { close() {} };
labels[".result"] = { prepend() {} };
let reference;
for (const who of [0, 2]) {
  const net = { grid: [0, 2], seed: 42, queue: [], running: true, send() {} };
  let result;
  const game = play({
    net,
    renderer: { render() {}, setSize() {}, setPixelRatio() {} },
    who,
    where: 2,
    models,
    shade: new Group(),
    beep() {},
    onFinish: (data) => (result = data),
  });
  let now = performance.now(),
    sawDrift = false;
  for (let tick = 0; tick < 15000 && !result; tick++) {
    const item = tick % 90 === 0 ? 64 << 5 : 0;
    // Seat one hops right and holds jump through landing. Seat two taps
    // jump again in mid-air. Both clients must resolve the same actions.
    const hold = tick >= 120 && tick < 152 ? 8 | 16 : 0;
    net.queue.push([
      1 | item | hold | (tick === 120 ? 4 << 5 : 0),
      1 | item | (tick % 120 === 0 || tick % 120 === 3 ? 1 << 5 : 0),
    ]);
    if (tick % (who === 0 ? 5 : 9) === 0) {
      listeners.frame((now += 160));
      sawDrift ||= /drift/i.test(labels["#charge"].textContent);
    }
  }
  assert.equal(
    sawDrift,
    who === 0,
    "Jump hold and trick taps are distinct online",
  );
  assert.ok(result && net.done);
  if (reference) {
    assert.deepEqual(result.order, reference.order);
    assert.equal(result.time, reference.time);
  } else reference = result;
  console.log("Online", who, result.time, result.order);
  game.dispose();
}
