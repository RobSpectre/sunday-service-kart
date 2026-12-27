import assert from "node:assert/strict";
import { courseCurve } from "./routes.js";
import { cloudCarnival, pumpkinParade, isGrandPrix, spa, localCups } from "./catalog.js";
import { bridges } from "./elevation.js";
import { followRoad } from "./dynamics.js";
import { hop, takeoff, flight, perform } from "./driving.js";
import { boostSeconds } from "./tricks.js";

// Probe the approach and departure of every major crest at boost speed.
// An uphill landing must leave enough time to chain two tricks,
// while a downhill launch must not keep the kart airborne for a corner.
function checkFlight(frame, d, short) {
  const r = { v: 102, lateral: 0, boost: 0, chain: 0 };
  followRoad(r, frame(d));
  if (short) hop(r, 0);
  else takeoff(r, 0);
  for (let i = 1; i <= 72; i++) {
    d += (r.v * r.run) / 60;
    followRoad(r, frame(d));
    if (short ? i === 6 : i === 5 || i === 14)
      assert.ok(perform(r, i / 60), "Lost trick input over a change of grade");
    flight(r, i / 60, false);
    if (!r.air) {
      assert.ok(short ? i >= 10 && i <= 26 : i >= 34 && i <= 72);
      assert.ok(Math.abs(r.boost - r.landed - boostSeconds(short ? 100 : 375)) < 1e-6);
      return;
    }
  }
  assert.fail("Jump overstayed its landing");
}

const climb = { 22: 54, 23: 108, 24: 11.7, 25: 50, 26: 66.5 };
for (const id of localCups.flatMap(cup => cup.tracks)) {
  const { frame, point, length, height: ground, cuts, sector, onDeck, roadHeight } = courseCurve(id);
  const bridge = bridges[id];
  const city = id === 3 || (id >= 9 && id <= 11);
  // Terrain lookup is immutable for the lifetime of a course. A rematch
  // can use the cached raster without modifying either set of control points.
  assert.equal(ground, courseCurve(id).height);
  assert.equal(frame(0).pos.y, 0);
  assert.ok(frame(0).pos.distanceTo(frame(length).pos) < 1e-7);
  for (let d = 0; d < length; d += 48) {
    checkFlight(frame, d, true);
    checkFlight(frame, d, false);
  }
  let low = 0,
    high = 0,
    maxGrade = 0,
    climbing = 0,
    descending = 0,
    totalAscent = 0,
    previous = 0;
  for (const cut of [null, ...cuts]) {
    if (cut) {
      for (const d of [cut.start, cut.end]) {
        assert.ok(
          frame(d, 0, cut).pos.distanceTo(frame(d, cut.lane).pos) < 1e-6,
        );
      }
      for (const p of cut.path.getPoints(40)) assert.equal(p.y, 0);
    }
    const end = cut?.end ?? length;
    for (let d = cut?.start ?? 0; d < end; d += 2) {
      // On an overpass the ground belongs to the road below.
      const middle = !cut && onDeck?.(d) && frame(d);
      const height = middle ? (x, z) => roadHeight(d + (x - middle.pos.x) * middle.f.x +
        (z - middle.pos.z) * middle.f.z, x, z) : ground;
      assert.equal(point(d).y, 0);
      const width = cut ? 4 : 8.2;
      for (const x of [-width, 0, width]) {
        const { pos, f, side, grade, cross } = frame(d, x, cut);
        assert.ok(Math.abs(pos.y - height(pos.x, pos.z)) < (middle ? 1e-6 : 1e-12));
        assert.equal(f.y, 0);
        assert.equal(side.y, 0);
        assert.ok(
          Math.abs(f.dot(side)) < 1e-8 && Math.abs(f.length() - 1) < 1e-8,
        );
        assert.ok(
          // Raidillon climbs harder than anything in Kansas.
          Math.hypot(grade, cross) < (id === spa ? 0.195 : 0.161),
          `Excessive slope on ${id} at ${d}`,
        );
        maxGrade = Math.max(maxGrade, Math.abs(grade));
        // Finite differences check both derivatives, including the sign of
        // crossfall on the inside and outside shoulders.
        function derivative(v) {
          const delta = 0.005;
          const dx = v.x * delta,
            dz = v.z * delta;
          return (
            (height(pos.x + dx, pos.z + dz) - height(pos.x - dx, pos.z - dz)) /
            (2 * delta)
          );
        }
        assert.ok(Math.abs(derivative(f) - grade) < 1e-5);
        assert.ok(Math.abs(derivative(side) - cross) < 1e-5);
        // Rural bridge ramps rise briefly above the otherwise shallow grades.
        if (bridge && Math.abs(bridge.center - d) > 104)
          assert.ok(
            Math.hypot(grade, cross) < 0.025,
            `Rural road too steep at ${id}, ${d}`,
          );
        if (city && sector(d).street.water) {
          assert.ok(
            Math.abs(pos.y) < 1.7,
            `Waterfront elevated at ${id}, ${d}`,
          );
          assert.ok(Math.abs(grade) < 0.017);
        }
        if (cut || x) continue;
        low = Math.min(low, pos.y);
        high = Math.max(high, pos.y);
        totalAscent += Math.max(0, pos.y - previous);
        previous = pos.y;
        if (grade > 0.06) climbing += 2;
        if (grade < -0.06) descending += 2;
        if (id === 0 && d < 65) assert.ok(Math.abs(grade) < 0.05);
      }
    }
  }
  if (bridge) {
    const { center, half } = bridge;
    assert.ok(totalAscent < 20 && high - low < 6.5);
    assert.ok(maxGrade >= 0.05 && maxGrade < 0.07);
    assert.ok(frame(center).pos.y > 3 && frame(center).pos.y < 4);
    assert.ok(
      frame(center - half).grade > 0.05 && frame(center + half).grade < -0.05,
    );
    const heading = frame(center).f;
    for (let d = center - half; d <= center + half; d += 2)
      assert.ok(heading.angleTo(frame(d).f) < 0.11);
    for (const section of cuts)
      assert.ok(section.end < center - half || section.start > center + half);
  } else if (id === cloudCarnival || id === pumpkinParade) {
    assert.ok(maxGrade < .08 && high - low > 10);
    assert.ok(totalAscent > 20 && totalAscent < 55);
  } else if (isGrandPrix(id)) {
    // Survey heights have their own checks in grand-prix.test.mjs.
    assert.ok(Math.abs(totalAscent - climb[id]) < climb[id] * .1, `Ascent ${totalAscent} on ${id}`);
  } else if (city) {
    assert.ok(maxGrade > 0.025 && maxGrade < 0.055);
    assert.ok(totalAscent > 10 && totalAscent < 35);
  } else {
    // The Wichita cup keeps its high viaducts, ramps and hangar approaches.
    assert.ok(high - low > 17 && totalAscent > 55);
    assert.ok(Math.min(climbing, descending) > length * 0.15);
    assert.ok(maxGrade > 0.09);
  }
  console.log(
    `Course ${id}: ${Math.round(totalAscent)} m ascent, ${(100 * maxGrade).toFixed(1)}% peak road grade`,
  );
}
