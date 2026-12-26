import assert from "node:assert/strict";
import { gridDepth, gridSize, gridSlot, finishLane, ordinal, rivalPace } from "./starting-grid.js";
import { names, startingGrid } from "./models.js";
import { localCups } from "./catalog.js";
import { courseCurve } from "./routes.js";
import { points } from "./championship.js";

assert.equal(names.length >= gridSize, true, "Everyone on the grid is somebody different");
for (const seats of [[6], [9, 0], [6, 7, 8, 9], startingGrid([3]).reverse()])
  assert.equal(new Set(startingGrid(seats)).size, gridSize);

// Every kart gets its own space on the pavement behind the line, on every
// course. Compare real positions, so a bend on the grid can't pinch a row.
const tracks = localCups.flatMap(cup => cup.tracks);
for (const id of tracks) {
  const { frame, length, cuts } = courseCurve(id);
  const slots = Array.from({ length: gridSize }, (_, i) => gridSlot(i));
  for (const [i, { d, x }] of slots.entries()) {
    assert.ok(d < -2 && d > 3 - gridDepth && Math.abs(x) < 5.4, `Seat ${i} on course ${id}`);
    assert.ok(cuts.every(c => c.end < length - gridDepth), "Shortcut under the grid on course " + id);
    const a = frame(d, x);
    for (const other of slots.slice(0, i)) {
      const gap = frame(other.d, other.x).pos.clone().sub(a.pos);
      assert.ok(Math.abs(gap.dot(a.f)) > 3.9 || Math.abs(gap.dot(a.side)) > 2.9, `Overlap on course ${id}`);
    }
  }
}
assert.ok(gridSlot(0).d < gridSlot(gridSize - 1).d - 25, "The family lines up behind the field");
const lanes = Array.from({ length: gridSize }, (_, i) => finishLane(i));
assert.equal(new Set(lanes).size, gridSize);
assert.ok(lanes.every(x => Math.abs(x) < 6.65), "Finishers stay on the road");

const paces = Array.from({ length: gridSize - 1 }, (_, i) => rivalPace(i + 1, 1, gridSize, .5));
assert.equal(Math.max(...paces), paces[0], "The rival beside a solo driver is the quickest");
assert.ok(paces.slice(2).every((p, i) => p > paces[i + 1]), "Quicker visitors start further ahead");
assert.deepEqual(Array.from({ length: 23 }, (_, i) => i + ordinal(i)).filter((_, i) => i && (i < 5 || i > 9)),
  ["1st", "2nd", "3rd", "4th", "10th", "11th", "12th", "13th", "14th", "15th", "16th", "17th", "18th", "19th", "20th", "21st", "22nd"]);
assert.equal(points.length, gridSize);
assert.ok(points.every((p, i) => !i || p < points[i - 1]));
console.log(`Clear grids of ${gridSize} on ${tracks.length} browser courses, finish lanes, places and points passed.`);
