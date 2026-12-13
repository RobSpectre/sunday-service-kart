import assert from "node:assert/strict";
import { circuits } from "./catalog.js";
import { moveRearItem } from "./rear-items.js";
import { advance, courseCurve } from "./routes.js";

const frame = 1 / 60;
const close = (actual, expected) =>
  assert.ok(Math.abs(actual - expected) < 1e-7, `${actual} ≠ ${expected}`);

// Retrace the shooter's actual shortcut on later laps. Only the part of the
// last frame spent on the branch should count at its compressed lap ratio.
for (const { id } of circuits) {
  const route = courseCurve(id);
  for (const cut of route.cuts) {
    for (const [type, speed] of [
      [11, 47],
      [12, 36],
    ]) {
      const start = 2 * route.length + cut.start;
      const item = { type, d: start - 1, x: cut.lane + 0.8, cut: null };
      advance(route, item, 3);
      assert.equal(item.cut, cut);
      moveRearItem(item, [], route, 10, frame);
      close(item.d, start + (2 - speed * frame) * cut.ratio);
      assert.equal(item.cut, cut);
      for (let i = 1; i < 4; i++) moveRearItem(item, [], route, 10, frame);
      close(item.d, start + 2 - 4 * speed * frame);
      close(item.x, cut.lane + 0.8 - (type === 12 ? 4 * 10.8 * frame : 0));
      assert.equal(item.cut, null);
    }
    // Crossing a fork on the main road must never pull an item into it.
    const main = { type: 11, d: cut.end + 0.1, x: cut.lane, cut: null };
    moveRearItem(main, [], route, 10, frame);
    assert.equal(main.cut, null);
    close(main.d, cut.end + 0.1 - 47 * frame);
  }
}

const route = courseCurve(0);
const [cut] = route.cuts;
const kart = (d, x, extra) => ({ d, x, cut: null, ...extra });
const owner = kart(6, 4);
const pear = { type: 11, owner, d: 8, x: 0, cut: null };
const shielded = kart(5, 0.06, { shield: 11 });
const rivals = [
  owner,
  kart(9, 4), // ahead
  shielded,
  kart(4, 4, { finished: 0 }),
  kart(3, 4, { cut }),
  kart(-8, 4),
  kart(route.length - 1, -4), // nearest eligible rival across the lap seam
];
moveRearItem(pear, rivals, route, 10, frame);
close(pear.x, -14 * frame);
moveRearItem(pear, rivals, route, 11, frame);
close(pear.x, 0); // shield expired
moveRearItem(pear, rivals, route, 11, frame);
close(pear.x, shielded.x); // steer without overshooting a close target

// The 165 m sensing radius follows the physical length of the shortcut.
for (const distance of [160, 170]) {
  const item = { type: 11, d: cut.end - 1, x: 0, cut };
  const behind = kart(item.d - distance * cut.ratio, 2, { cut });
  moveRearItem(item, [kart(item.d - 3, -2), behind], route, 10, frame);
  close(item.x, distance < 165 ? 14 * frame : 0);
}

for (const sign of [-1, 1]) {
  for (const [branch, edge] of [
    [null, 6.4],
    [cut, 3.3],
  ]) {
    const item = { type: 12, d: cut.end - 1, x: sign, cut: branch };
    moveRearItem(item, [], route, 10, frame);
    close(item.x, sign * (1 - 10.8 * frame));
    item.x = -sign * (edge - 0.05);
    moveRearItem(item, [], route, 10, frame);
    assert.equal(item.side, sign);
    close(item.x, -sign * (edge - (10.8 * frame - 0.05)));
    // A shoulder launch starts at the edge instead of teleporting inward
    // by the amount the kart was off the road.
    const wide = {
      type: 12,
      d: cut.end - 1,
      x: sign * (edge + 0.6),
      cut: branch,
    };
    moveRearItem(wide, [], route, 10, frame);
    close(wide.x, sign * (edge - 10.8 * frame));
  }
}

// The pumpkin hits the inside rail before leaving the branch halfway through
// this frame. A single tick and two shorter ticks must give the same bounce.
const pumpkin = {
  type: 12,
  d: cut.start + 0.3 * cut.ratio,
  x: -cut.side * 3.28,
  side: -cut.side,
  cut,
};
const split = { ...pumpkin };
moveRearItem(pumpkin, [], route, 10, frame);
moveRearItem(split, [], route, 10, frame / 3);
moveRearItem(split, [], route, 10, (2 * frame) / 3);
assert.equal(pumpkin.side, cut.side);
close(pumpkin.x, split.x);
close(pumpkin.d, split.d);
console.log(
  "Rear item shortcuts, target direction, shields and ricochets passed.",
);
