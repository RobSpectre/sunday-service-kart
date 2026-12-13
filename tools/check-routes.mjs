import assert from "node:assert/strict";
import { courseCurve, advance } from "../routes.js";
import { cupRoutes } from "../cup-routes.js";

for (const key of Object.keys(cupRoutes)) {
  const id = Number(key);
  const route = courseCurve(id);
  const { frame, point, length, cuts, walls, landmarks } = route;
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
