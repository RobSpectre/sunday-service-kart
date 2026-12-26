import assert from "node:assert/strict";
import { courseCurve, advance } from "../routes.js";
import { cupRoutes } from "../cup-routes.js";
import {
  circuits, cups, desktopCircuits, desktopCups, padLength, racePads, cloudCarnival, pumpkinParade,
  grandPrix, isGrandPrix,
  localVenues, localCircuits, localCups, localDesktopCircuits, localDesktopCups,
} from "../catalog.js";
import { channels } from "../east-river.js";
import { relief, roadSections } from "./unity-relief.js";
import { palettes } from "../lighting-presets.js";

// The browser saves numeric venue IDs. Desktop can append a round to each
// championship without renumbering any of the shared tracks.
assert.equal(circuits.length, 12);
assert.equal(desktopCircuits.length, 20);
assert.deepEqual(desktopCircuits.slice(0, 12), circuits);
assert.equal(desktopCups[3].name, "Cosmo");
assert.deepEqual(desktopCups.map((cup) => cup.tracks), [
  ...cups.map((cup, i) => [...cup.tracks, 12 + i]), [15, 16, 17, 18, 19],
]);
for (const { id, cup, round } of desktopCircuits) {
  assert.equal(desktopCups[cup].tracks[round], id);
  if (id >= 4) assert.ok(cupRoutes[id]);
}

// The bonus tracks use stable IDs on both builds. IDs 12–19 stay desktop only.
assert.equal(cloudCarnival, 20);
assert.equal(localVenues[cloudCarnival], "Cloud Carnival");
assert.equal(pumpkinParade, 21);
assert.equal(localVenues[pumpkinParade], "Pumpkin Parade");
assert.deepEqual(localCups.at(-2).tracks, [cloudCarnival, pumpkinParade]);
assert.deepEqual(grandPrix.tracks, [22, 23, 24, 25, 26]);
assert.equal(localCups.at(-1), grandPrix);
assert.equal(localDesktopCups.at(-1), grandPrix);
assert.deepEqual(localDesktopCups[0].tracks, [...desktopCups[0].tracks, pumpkinParade]);
assert.deepEqual(localDesktopCups[1].tracks, [...desktopCups[1].tracks, cloudCarnival]);
assert.deepEqual(localDesktopCups.slice(2, -1), desktopCups.slice(2));
assert.deepEqual(localDesktopCircuits.slice(0, 20), desktopCircuits);
for (const [groups, lookup, existing] of [
  [localCups, localCircuits, circuits], [localDesktopCups, localDesktopCircuits, desktopCircuits],
]) {
  const ids = groups.flatMap(g => g.tracks);
  assert.equal(new Set(ids).size, ids.length);
  assert.deepEqual(ids.slice().sort((a,b) => a - b), [...existing.map(c => c.id), cloudCarnival, pumpkinParade, ...grandPrix.tracks]);
  for (const id of ids) {
    const { cup, round, name } = lookup[id];
    assert.equal(groups[cup].tracks[round], id);
    assert.equal(localVenues[id], name);
  }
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

for (const id of [...Object.keys(cupRoutes).map(Number), ...grandPrix.tracks]) {
  const route = courseCurve(id);
  if (channels[id] || id >= 15) relief(route, id);
  if (channels[id]) checkRiver(id, route);
  const { frame, point, length, cuts, landmarks } = route;
  if (id >= 15) {
    assert.ok(landmarks.length >= 12);
    assert.equal(new Set(landmarks.map((m) => m.name)).size, landmarks.length);
    for (const { d, side } of landmarks) {
      assert.ok(0 < d && d < length);
      assert.equal(Math.abs(side), 1);
    }
  }
  if (id === 19) {
    // The finale needs usable drift bends in both directions, even when
    // drivers use both shortcuts. Ignore turns with jump or grind launches.
    assert.equal(desktopCircuits[id].name, "Tokyo");
    assert.ok(palettes[id].night);
    const turns = route.streets.filter(({ start }, i) =>
      i > 0 && !padLength(start, false, cuts, id, i - 1) &&
      cuts.every(c => start < c.start - 80 || start > c.end + 80) &&
      frame(start - 80).f.angleTo(frame(start + 80).f) > Math.PI / 3);
    for (const direction of ["LEFT", "RIGHT"])
      assert.ok(turns.filter(s => s.sign === direction).length >= 2, "Lost Tokyo drift opportunities");
  }
  if (id === cloudCarnival || id === pumpkinParade) {
    assert.equal(landmarks.length, 14);
    assert.equal(palettes[id].night, id === pumpkinParade);
    assert.deepEqual(new Set(racePads(id, route).map(p => p.type)), new Set(["rail", "crate", "jump"]));
    assert.ok(roadSections(id, route).length >= 3);
    for (let d = 0; d < length; d += 3)
      assert.ok(Math.abs(frame(d).grade) < .12, "Steep approach at " + d);
  }
  if (id === pumpkinParade) {
    assert.ok(length >= 2500 && length <= 3000);
    assert.deepEqual(cuts.map(c => c.name), ["Cider Press", "Lantern Loft"]);
    assert.ok(cuts.every(c => c.span - c.path.getLength() > 40));
    for (const c of [null, ...cuts])
      for (let d = c?.start ?? 0; d < (c?.end ?? length); d += 3)
        assert.ok(Math.abs(frame(d, 0, c).grade) < .08, "Steep parade route at " + d);
  }
  if (isGrandPrix(id)) {
    assert.equal(landmarks.length, 14);
    assert.ok(roadSections(id, route).length >= 3);
  }
  assert.ok(point(0).distanceTo(point(length)) < 1e-6);
  assert.equal(cuts.length, 2);
  assert.equal(route.walls, undefined);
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
      if (route.onDeck?.(d) || route.onDeck?.(q.d)) continue;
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
  console.log(
    id,
    Math.round(length) + " m",
    cuts
      .map(
        (c) =>
          c.name + " saves " + Math.round(c.span - c.path.getLength()) + " m",
      )
      .join(", "),
  );
}
