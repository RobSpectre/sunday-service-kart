import { championship, points } from "../championship.js";
import { cups, venues } from "../catalog.js";
import { timeTrial } from "../trial.js";
import { play } from "../race.js";
import { vehicle, names } from "../models.js";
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

// A repeatable assist pilot plays all cups with the slowest vehicle. The
// rollout also exercises the hooks that connect the race to the podium.
function drive(where, cup, trial) {
  let result,
    uses = 0;
  const who = 0;
  const game = play({
    renderer: { render() {}, setSize() {}, setPixelRatio() {} },
    who,
    where,
    models,
    shade: new Group(),
    beep() {},
    cup,
    trial,
    random,
    onFinish: (f) => {
      result = f;
      cup?.score(f.ids);
    },
  });
  const press = (code) =>
    listeners.keydown({ type: "keydown", code, preventDefault() {} });
  let now = performance.now(),
    steering = "";
  const events = new Set(),
    warnings = new Set();
  try {
    for (let frame = 0; frame < 3800 && !result; frame++) {
      if (frame === 16) {
        press("KeyG");
        press("KeyH");
      }
      listeners.frame((now += 150));
      if (frame > 40 && !labels["#item"].disabled) {
        uses++;
        press("KeyF");
      }
      if (/^(Trick|Chain|Launch)/.test(labels["#hop"].textContent)) {
        press("Space");
        listeners.keyup({ type: "keyup", code: "Space", preventDefault() {} });
      }
      const road = labels["#road"].textContent;
      const next = road.includes("Shortcut")
        ? road.includes("▶")
          ? "KeyD"
          : "KeyA"
        : "";
      if (next !== steering) {
        if (steering) listeners.keyup({ type: "keyup", code: steering });
        if (next) press(next);
        steering = next;
      }
      events.add(labels["#alert"].textContent);
      warnings.add(labels["#warning"].textContent);
    }
    assert.ok(result?.time > 0 && events.has("Rocket start!"));
    assert.equal(result.order[result.place - 1], names[who]);
    assert.ok(uses > 0);
    if (cup) {
      assert.equal(new Set(result.ids).size, 6);
      assert.ok(warnings.size > 1);
      assert.ok(labels["#podium"].innerHTML.includes(cup.name));
    } else {
      assert.equal(uses, 3);
      assert.ok(trial.frames.length > 1000);
      assert.deepEqual(result.ids, [who]);
    }
    listeners.frame((now += 100));
    console.log(
      venues[where],
      Math.round(result.time) + "s",
      result.place + " / " + result.ids.length,
      result.coins + " coins",
      uses + " items",
      [...warnings].filter(Boolean),
    );
    return result;
  } finally {
    game.dispose();
  }
}
for (let i = 0; i < cups.length; i++) {
  const cup = championship(i);
  for (const where of cup.tracks) {
    drive(where, cup);
    cup.round++;
  }
  assert.ok(cup.complete);
  const total = cup.standings.reduce((sum, row) => sum + row.total, 0);
  assert.equal(total, points.reduce((a, b) => a + b) * cup.tracks.length);
  console.log(
    cup.name,
    cup.standings.map((row) => names[row.id] + " " + row.total).join(", "),
  );
}
const trial = timeTrial(models, null, {});
drive(7, null, trial);
const ghost = timeTrial(models, { who: 0, frames: trial.frames }, {});
drive(7, null, ghost);
