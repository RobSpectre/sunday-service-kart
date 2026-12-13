import assert from "node:assert/strict";
import { Group } from "three";
import { launch, preload, draft, collect, coinsAlong } from "./rewards.js";
import { steerKart } from "./driving.js";
import { crossing } from "./crossings.js";
import { courseCurve } from "./routes.js";

const start = () => ({
  v: 0,
  turn: 0,
  hit: 0,
  x: 0,
  d: 0,
  boost: 0,
  topSpeed: 78,
  coins: 0,
  cut: null,
});
for (const t of [-2.4, -1.01, -1, -0.66, -0.09]) {
  const r = start();
  preload(r, true, t);
  preload(r, true, -0.04);
  assert.equal(launch(r, true, 0.01), t >= -1);
  assert.equal(r.v > 0, t >= -1);
}
const restart = start();
preload(restart, true, -1);
preload(restart, false, -0.1);
assert.equal(launch(restart, false, 0), false);

const lead = { ...start(), v: 58, d: 17 };
const chaser = { ...start(), v: 56 };
for (const noWake of [{ cut: {} }, { v: 0 }, { x: 4 }, { d: 55 }, { d: -1 }]) {
  draft(chaser, [{ ...lead, ...noWake }], 0.1, 0);
  assert.equal(chaser.draft, 0);
}
for (let i = 0; i < 60; i++) draft(chaser, [lead], 1 / 60, i / 60);
assert.ok(chaser.slipEnd > 1.6 && chaser.v > lead.v);
assert.equal(chaser.draft, 0);
const guided = { ...start(), v: 58 };
for (let i = 0; i < 150; i++)
  steerKart(guided, 1 / 60, 1, -0.15, 12, false, true);
assert.ok(guided.x < 6.4 && guided.x > 3.3);

const route = courseCurve(0);
const slots = coinsAlong({ ...route, pads: [] });
const r = start();
for (const slot of slots) {
  r.d = slot.d + 1;
  r.x = slot.x;
  r.cut = slot.cut;
  const old = slot.d - 1;
  assert.ok(collect(r, [slot], route, old, 1));
  assert.equal(collect(r, [slot], route, old, 2), false);
  assert.ok(collect(r, [slot], route, old, 5.1));
}
assert.ok(r.v > 0 && r.coins === 10);
for (let i = 4; i < 12; i++) {
  const obj = crossing(new Group(), i);
  let collisions = 0;
  for (const side of [-1, 1]) {
    obj.move(1.1, 0.57, side, true, (x, y, width) => {
      assert.ok(Math.abs(x) < 5 && Number.isFinite(y) && width >= 1);
      collisions++;
    });
    obj.root.updateMatrixWorld();
    obj.root.traverse((o) =>
      assert.ok(o.matrixWorld.elements.every(Number.isFinite)),
    );
  }
  assert.ok(collisions > 0);
}
console.log(
  "Rocket start, drafting, coins, steering assist and eight crossings passed.",
);
import { padState } from "./gamepad.js";
const pad = {
  axes: [0.55, 0],
  buttons: Array.from({ length: 16 }, (_, i) => ({
    pressed: [0, 2, 5, 6].includes(i),
  })),
};
const raceKeys = padState(pad, true);
assert.ok(
  raceKeys.keys.has("Space") &&
    raceKeys.keys.has("ArrowRight") &&
    raceKeys.keys.has("ArrowUp") &&
    raceKeys.keys.has("KeyF"),
);
assert.ok(!raceKeys.keys.has("KeyX"), "Tricks use the jump button");
assert.ok(raceKeys.pressure > 0 && raceKeys.pressure < 1);
const menu = padState(pad, false);
assert.ok(
  menu.keys.has("Escape") && menu.keys.has("KeyE") && !menu.keys.has("Space"),
);
assert.ok(!menu.keys.has("Enter"), "A goes back in the menus");
pad.buttons[0].pressed = false;
pad.buttons[1].pressed = true;
assert.ok(padState(pad, false).keys.has("Enter"), "B confirms in menus");
