import assert from "node:assert/strict";
import { courseCurve, advance } from "../routes.js";
import { cupRoutes } from "../cup-routes.js";
import { circuits, cups, desktopCircuits, desktopCups } from "../catalog.js";
import { channels } from "../east-river.js";
import { relief } from "./unity-relief.js";

// The browser saves numeric venue IDs. Desktop can append a round to each
// championship without renumbering any of the shared tracks.
assert.equal(circuits.length, 12);
assert.equal(desktopCircuits.length, 19);
assert.deepEqual(desktopCircuits.slice(0, 12), circuits);
assert.equal(desktopCups[3].name, "Cosmo");
assert.deepEqual(desktopCups.map((cup) => cup.tracks), [
  ...cups.map((cup, i) => [...cup.tracks, 12 + i]), [15, 16, 17, 18],
]);
for (const { id, cup, round } of desktopCircuits) {
  assert.equal(desktopCups[cup].tracks[round], id);
  if (id >= 4) assert.ok(cupRoutes[id]);
}

// Only the two raised spans cross the channel. The waterfront parks and
// both shortcut corridors must stay on land, including their outer edges.
function checkRiver(id, r) {
  const { bank, crossings } = channels[id];
  const spans = [];
  const bridges = crossings.map(i => r.streets[i]);
  let overWater = false;
  for (let d = 0; d < r.length; d += 2) {
    const { pos, f, side } = r.frame(d);
    const crossing = Math.abs(pos.z) <= bank;
    const bridge = bridges.find((st) => st.start <= d && d <= st.end);
    if (crossing && !overWater) spans.push([bridge?.name, Math.sign(f.z)]);
    if (crossing) assert.ok(pos.y > 0, `Low bridge at ${d} m`);
    if (!bridge) assert.ok(Math.abs(pos.z) - Math.abs(side.z) * 14.4 > bank);
    overWater = crossing;
  }
  const expected = {
    14: [["Brooklyn Bridge", 1], ["Manhattan Bridge", -1]],
    15: [["Tower Bridge", 1], ["Westminster Bridge", -1]],
    16: [["Palace Bridge", -1], ["Trinity Bridge", 1]],
    17: [["Charles Bridge", 1], ["Čech Bridge", -1]],
  };
  assert.deepEqual(spans, expected[id]);
  for (const c of r.cuts)
    for (const p of c.path.getSpacedPoints(128)) assert.ok(Math.abs(p.z) > bank + 4.9);
}

for (const key of Object.keys(cupRoutes)) {
  const id = Number(key);
  const route = courseCurve(id);
  if (channels[id] || id >= 15) relief(route, id);
  if (channels[id]) checkRiver(id, route);
  const { frame, point, length, cuts, walls, landmarks } = route;
  if (id >= 15) {
    assert.ok(landmarks.length >= 12);
    assert.equal(new Set(landmarks.map((m) => m.name)).size, landmarks.length);
    for (const { d, side } of landmarks) {
      assert.ok(0 < d && d < length);
      assert.equal(Math.abs(side), 1);
    }
  }
  assert.ok(point(0).distanceTo(point(length)) < 1e-6);
  assert.equal(cuts.length, 2);
  assert.ok(walls.length >= 4);
  assert.ok(
    frame(-25).f.dot(frame(25).f) > 0.94,
    `Start grid bends on course ${id}`,
  );
  const road = [];
  for (let d = 0; d < length; d += 2) {
    const { pos, f } = frame(d);
    assert.ok(Math.abs(f.y) < 1e-6 && Math.abs(f.length() - 1) < 1e-6);
    assert.ok(f.angleTo(frame(d + 2).f) < 0.15, `Road pinches at ${id}, ${d}`);
    for (const q of road) {
      // Ignore neighbours along the same strip, including across the lap seam.
      const gap = d - q.d;
      if (gap > 75 && length - gap > 75)
        assert.ok(
          pos.distanceToSquared(q.pos) > 24 ** 2,
          `Overlap on ${id} at ${d}, ${q.d}`,
        );
    }
    road.push({ d, pos });
  }
  for (const c of cuts) {
    assert.ok(c.ratio > 1.07 && c.start > 110 && c.end < length - 80);
    for (const d of [c.start, c.end]) {
      const line = frame(d, c.lane),
        branch = frame(d, 0, c);
      assert.ok(line.pos.distanceTo(branch.pos) < 1e-5);
      assert.ok(line.f.dot(branch.f) > 0.99);
    }
    for (const portion of [0.3, 0.4, 0.5, 0.6, 0.7]) {
      const p = c.path.getPointAt(portion);
      assert.ok(
        road.every(({ pos }) => pos.distanceTo(p) > 12),
        `No passing clearance on ${id} at ${c.name}`,
      );
    }
    // Take the branch on laps two and three. Check that physical speed and
    // offsets survive the transition, including overshoot on exit.
    for (const lap of [1, 2]) {
      const r = { d: lap * length + c.start - 1, x: c.lane, cut: null };
      advance(route, r, 2);
      assert.equal(r.cut, c);
      advance(route, r, c.path.getLength() + 1);
      assert.equal(r.cut, null);
      assert.ok(Math.abs(r.d - (lap * length + c.end + 2)) < 1e-6);
      assert.equal(r.x, c.lane);
    }
  }
  for (const w of walls) {
    assert.ok(w.start > 0 && w.end < length);
    assert.ok(cuts.every((c) => w.start >= c.end || w.end <= c.start));
    assert.ok(landmarks.every((l) => l.d < w.start || l.d > w.end));
  }
  console.log(
    id,
    Math.round(length) + " m",
    walls.length + " walls",
    cuts
      .map(
        (c) =>
          c.name + " saves " + Math.round(c.span - c.path.getLength()) + " m",
      )
      .join(", "),
  );
}
