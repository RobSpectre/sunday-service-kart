import assert from "node:assert/strict";
import { courseCurve } from "./routes.js";
import { localCups } from "./catalog.js";
import { spreadBadges, localPin, rivalPin } from "./minimap.js";
import { gridSize } from "./starting-grid.js";

const pin = (r, u, v) => ({ r, u, v });
function check(pins) {
  spreadBadges(pins, 1 / 60);
  const [player] = pins;
  assert.equal(player.x, player.u);
  assert.equal(player.y, player.v);
  for (const [i, p] of pins.entries()) {
    assert.ok(p.x >= p.r && p.x <= 224 - p.r && p.y >= p.r && p.y <= 224 - p.r);
    for (let j = 0; j < i; j++) {
      const other = pins[j];
      assert.ok(
        Math.hypot(p.x - other.x, p.y - other.y) >= p.r + other.r - 3,
        "Badge faces should stay clear",
      );
    }
  }
}
// Worst case on the grid: twelve drivers practically sharing a point. Follow
// a pack alongside the map edges, through turns, and into alternate routes.
const courses = localCups.flatMap(cup => cup.tracks);
for (const id of courses) {
  const { length, point, cuts, map } = courseCurve(id);
  const pins = Array.from({ length: gridSize }, (_, i) => pin(i ? rivalPin : localPin, 112, 112));
  function place(pos) {
    const [x, y] = map(pos);
    for (const p of pins) {
      p.u = 112 + 0.66 * x;
      p.v = 112 + 0.66 * y;
    }
    check(pins);
  }
  for (let d = 0; d < length; d += 6) place(point(d));
  for (const cut of cuts) for (const pos of cut.path.getPoints(60)) place(pos);
}
const split = [pin(17, 70, 100), pin(13, 70, 100)];
check(split);
split[1].u = 140;
for (let i = 0; i < 60; i++) check(split);
assert.ok(
  Math.hypot(split[1].dx, split[1].dy) < 0.01,
  "Clear badges return to the true position",
);
console.log(
  `All ${courses.length} map layouts, dense groups, edge constraints and shortcuts passed.`,
);
