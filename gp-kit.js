// Trackside kit for the Grand Prix courses.
//
//   const kit = trackKit({ world, route, at, sign, clear, colors });
//   ... build the world ...  kit.finish();  // builds the strips, sets world.userData.animate
//
// Push extra animation steps to kit.animate as t => {} and isolate the moving
// part with moving(group, "balloon" | "spinner" | "carousel" | "kite" | "sail"),
// matching the rates used below so that both games move alike.
// Distances run along the lap. Lanes are browser metres across the road:
// 7.21 is the kerb, 8.24 the verge, + is the driver's right (s = 1), - the
// left (s = -1). kit.across(lane) turns them into metres on either road width.
// Strips (cheap, follow the ground):  paint, kerb, kerbs, stripes, gravel,
//   barrier, fence, wall, sweep(d0, d1, [[lane, lift, color], ...], {lit, level, step}).
// Along the lap: grid(), gantry(d, text), footbridge(d, text), pits(d0, d1, s, names),
//   tyres(d0, d1, s, lane), banner(d, s, text, color), boards(d, s), marshal(d, s), avenue(d0, d1, s, lane, build).
// One spot, checked against the road and other plots (null when it won't fit):
//   plot(d, lane, r, turn, width), near(d, lane, r, turn, reach, width), stand(d, s, {length, rows, roof, lane}), screen, tower,
//   crane, cart(d, s, kind), balloon(d, lane, height, color), blimp, helicopter, gulls.
// Parts for a parent group, front facing local -Z: crowd, flag, bunting, palm,
//   plane, cypress, umbrella. kit.corners lists {d, start, end, side, radius}.
import * as T from "three";
import { group, box, cyl, ball, foliage, luminous } from "./scenery-parts.js";
import { moving } from "./cosmo-parts.js";
import { beam } from "./landmark-parts.js";

const tau = Math.PI * 2, both = [-1, 1];
const ink = 0x1f2a44, white = 0xfffaf0, steel = 0x93a4b8, silver = 0xc9d4de;
const red = 0xe5303c, sun = 0xffc52e, sky = 0x35a7ff, leaf = 0x3f9a45;
const skins = [0xffd2ab, 0xc98556, 0x8a5536, 0xf3bb8c, 0x6b4029];
const hats = [red, 0x3a2620, sun, 0x20262f, white, 0x7a4a24, sky];
const party = [red, sun, sky, 0x47c266, 0xff7ab6, white];

// Merge plain shapes into one coloured prototype. Thousands of copies then
// cost one draw per cell, in the browser and in the desktop art.
export function mold(parts) {
  const xyz = [], normal = [], rgb = [], index = [], tint = new T.Color();
  for (const [shape, color, x, y, z, w = 1, h = w, d = w, tilt = 0, turn = 0] of parts) {
    const g = shape.clone().scale(w, h, d).rotateZ(tilt).rotateY(turn).translate(x, y, z);
    const from = xyz.length / 3, p = g.attributes.position;
    tint.set(color);
    for (let i = 0; i < p.count; i++) rgb.push(tint.r, tint.g, tint.b);
    xyz.push(...p.array);
    normal.push(...g.attributes.normal.array);
    if (g.index) for (const i of g.index.array) index.push(from + i);
    else for (let i = 0; i < p.count; i++) index.push(from + i);
    g.dispose();
  }
  const g = new T.BufferGeometry();
  g.setAttribute("position", new T.Float32BufferAttribute(xyz, 3));
  g.setAttribute("normal", new T.Float32BufferAttribute(normal, 3));
  g.setAttribute("color", new T.Float32BufferAttribute(rgb, 3));
  g.setIndex(index);
  return g;
}
// Plain shapes carry neutral vertex colors, so place() can tint them too.
function neutral(g) {
  g.setAttribute("color", new T.BufferAttribute(new Float32Array(g.attributes.position.count * 3).fill(1), 3));
  return g;
}
// crag has flat facets for rock; globe is a finer ball than bead.
export const cube = neutral(new T.BoxGeometry());
export const bead = neutral(new T.SphereGeometry(1, 7, 5));
export const globe = neutral(new T.SphereGeometry(1, 12, 8));
export const pellet = neutral(new T.OctahedronGeometry(1));
export const pipe = neutral(new T.CylinderGeometry(1, 1, 1, 8));
export const cone = neutral(new T.ConeGeometry(1, 1, 7));
export const clump = neutral(new T.IcosahedronGeometry(1, 1));
export const place = (a, color, shape, x, y, z, w = 1, h = w, d = w) =>
  foliage(a, color, shape, x, y, z, w, h, d);

// A cloth rippling away from its pole, both faces, one metre square.
function cloth(rows, paint) {
  const xyz = [], rgb = [], index = [], tint = new T.Color();
  for (const back of [0, 1]) for (let i = 0; i <= 6; i++) for (let j = 0; j <= rows; j++) {
    const u = i / 6, v = j / rows;
    xyz.push(u, -v - .07 * u, .12 * u * Math.sin(u * 6.6));
    tint.set(paint(u, v));
    rgb.push(tint.r, tint.g, tint.b);
    if (!i || !j) continue;
    const k = back * 7 * (rows + 1) + i * (rows + 1) + j, l = k - rows - 1;
    if (back) index.push(l - 1, k, l, l - 1, k - 1, k);
    else index.push(l - 1, l, k, l - 1, k, k - 1);
  }
  const g = new T.BufferGeometry();
  g.setAttribute("position", new T.Float32BufferAttribute(xyz, 3));
  g.setAttribute("color", new T.Float32BufferAttribute(rgb, 3));
  g.setIndex(index);
  g.computeVertexNormals();
  return g;
}
const plain = cloth(2, () => 0xffffff);
const checker = cloth(4, (u, v) => (Math.floor(u * 5.99) + Math.floor(v * 3.99)) % 2 ? 0xffffff : 0x1b2030);

function fanRow(colors, seed, count = 8) {
  const parts = [];
  for (let i = 0; i < count; i++) {
    const k = i * 7 + seed * 5, x = (i - (count - 1) / 2) * .82 + .1 * Math.sin(k * 2.3);
    const y = .1 * Math.sin(k * 1.7), z = .1 * Math.cos(k * 3.1), shirt = colors[k % colors.length];
    const skin = skins[(k + seed) % skins.length], up = k % 3 !== 0;
    parts.push([cube, shirt, x, y + .56, z, .56, .8, .38], [bead, skin, x, y + 1.24, z, .27, .29, .27],
      [bead, hats[(k * 3 + seed) % hats.length], x, y + 1.38, z + .04, .29, .2, .3]);
    for (const s of both) {
      const lift = up ? 1.19 : .74;
      parts.push([cube, up ? skin : shirt, x + s * (up ? .38 : .34), y + lift, z - .1, .14, .68, .15, s * (up ? -.35 : .28)]);
    }
  }
  return mold(parts);
}

// A palm with a ringed trunk and drooping fronds in two tiers.
const palmTree = (() => {
  const parts = [];
  for (let i = 0; i < 7; i++)
    parts.push([pipe, i % 2 ? 0x9a7350 : 0x84603f, .012 * i * i, .6 + i * 1.12, 0, .33 - i * .018, 1.16]);
  for (let i = 0; i < 15; i++) {
    const a = i * tau / 15, low = i % 2, r = low ? 1 : .8;
    for (const [out, drop, len, wide] of [[.95, .24, 1.75, .56], [2.3, -.36 - low * .3, 1.55, .5], [3.3, -1.35 - low * .5, 1.2, .3]])
      parts.push([pellet, [0x2f8f45, 0x57ad3f, 0x7cc04a][(i + Math.round(out)) % 3], .59 + Math.cos(a) * out * r, 8.35 + drop - low * .3,
        -Math.sin(a) * out * r, len * .62, .13, wide, -.1 - out * .25, a]);
  }
  for (let i = 0; i < 5; i++) parts.push([bead, 0xd98a2b, .6 + .4 * Math.cos(i * 1.26), 7.9, .4 * Math.sin(i * 1.26), .22]);
  return mold(parts);
})();
const planeTree = mold([
  [pipe, 0xb7a88a, 0, 1.9, 0, .3, 4], [pipe, 0x98876a, .1, 1.1, .05, .31, .8], [pipe, 0xa39373, .5, 4, 0, .16, 2, .16, -.5],
  [pipe, 0xa39373, -.5, 4, .1, .16, 2, .16, .5],
  ...[[0, 6.7, 0, 2.4, 1.9], [1.7, 5.7, .4, 1.8, 1.5], [-1.7, 5.8, -.3, 1.9, 1.5], [.2, 5.7, 1.7, 1.8, 1.4], [-.2, 5.6, -1.7, 1.8, 1.4], [.5, 8, .2, 1.5, 1.2]]
    .map(([x, y, z, r, h], i) => [clump, [0x4f9a3d, 0x66ad45, 0x3f8a3b, 0x78b84f][i % 4], x, y, z, r, h, r])]);
const cypressTree = mold([[pipe, 0x6d5138, 0, .5, 0, .2, 1.2], [bead, 0x23643b, 0, 3.2, 0, .95, 2.6, .95], [bead, 0x2f7a45, .1, 4.6, 0, .68, 2.6, .68]]);
const roundTree = mold([[pipe, 0x7a5638, 0, 1.4, 0, .28, 3],
  ...[[0, 4.5, 0, 2.2], [1.3, 3.7, .5, 1.5], [-1.2, 3.8, -.5, 1.6], [.1, 3.6, -1.4, 1.4], [0, 5.7, .2, 1.4]]
    .map(([x, y, z, r], i) => [clump, [0x3f9145, 0x5aa844, 0x2f7d40][i % 3], x, y, z, r, r * .9, r])]);
const firTree = mold([[pipe, 0x6a4a34, 0, 1, 0, .3, 2.2],
  ...[0, 1, 2, 3, 4].map(i => [cone, [0x1f5f3c, 0x2a7346, 0x357f4b][i % 3], 0, 2.9 + i * 1.75, 0, 2.6 - i * .46, 3.1, 2.6 - i * .46])]);
const tyreStack = mold([0, 1, 2].flatMap(i => [[pipe, i === 1 ? 0xffffff : 0x3b3f4b, 0, .22 + i * .42, 0, .55, .4],
  [pipe, 0x14161d, 0, .23 + i * .42, 0, .3, .43]]));
const cushion = mold([[cube, 0xffffff, 0, .62, 0, 1.92, 1.24, .9], [cube, 0x2b3346, 0, .3, -.03, 1.95, .1, .9], [cube, 0x2b3346, 0, .92, -.03, 1.95, .1, .9]]);
// Flat facets, for rock faces.
export const crag = (() => {
  const g = new T.IcosahedronGeometry(1, 1), p = g.attributes.position;
  for (let i = 0; i < p.count; i++) {
    const [x, y, z] = [p.getX(i), p.getY(i), p.getZ(i)], k = 1 + .17 * Math.sin(x * 9 + y * 5) * Math.cos(z * 7 - y * 4);
    p.setXYZ(i, x * k, y * (1 + .1 * Math.sin(x * 8 + z * 6)), z * k);
  }
  g.computeVertexNormals();
  return neutral(g);
})();
const gull = mold([[bead, 0xffffff, 0, 0, 0, .2, .17, .52], [cone, sun, 0, 0, .62, .07, .09, .2],
  ...both.flatMap(s => [[cube, 0xf4f7fb, s * .52, .1, 0, .8, .05, .36, s * .26], [cube, 0x8f9bab, s * 1.17, .16, -.05, .6, .045, .26, -s * .2]])]);
const shade = mold([[pipe, 0xe8e2d4, 0, 1.2, 0, .05, 2.4], ...Array.from({ length: 8 }, (_, i) => {
  const a = i * tau / 8 + .39;
  return [pellet, i % 2 ? 0xffffff : 0xffa0a0, .72 * Math.cos(a), 2.33, .72 * Math.sin(a), .82, .26, .56, 0, -a];
}), [pipe, 0xfff8ec, 0, .74, 0, .55, .07]]);

export function trackKit({ world, route, at, sign, clear, colors = [red, white, sun, sky] }) {
  const animate = [], plots = [], cells = new Map(), { length, frame, height, wrap } = route;
  // The desktop adapter shifts everything beyond the verge outwards.
  const verge = frame(0).pos.distanceTo(frame(0, 8.24).pos), native = verge > 10;
  const across = lane => {
    const s = Math.sign(lane), x = Math.abs(lane);
    if (!native) return lane;
    if (x <= 7.21) return s * x * 9 / 7.21;
    return s * (x < 8.24 ? 9 + (x - 7.21) * (verge - 9) / 1.03 : x + verge - 8.24);
  };
  const crowds = [0, 1, 2].map(i => fanRow(colors, i));
  const material = new T.MeshLambertMaterial({ vertexColors: true, side: T.DoubleSide });
  const tint = new T.Color();

  // Strips are gathered into 96 m cells, one mesh each. Vertices are kept
  // relative to the cell so that distant ones can be culled.
  function cell(x, z, lit) {
    const u = Math.floor(x / 96), v = Math.floor(z / 96), key = u + "/" + v + "/" + lit;
    if (!cells.has(key)) cells.set(key, { x: (u + .5) * 96, z: (v + .5) * 96, lit, xyz: [], rgb: [], index: [] });
    return cells.get(key);
  }
  function quad(points, color, lit = false) {
    const c = cell(points[0][0], points[0][2], lit), from = c.xyz.length / 3;
    tint.set(color);
    for (const [x, y, z] of points) {
      c.xyz.push(x - c.x, y, z - c.z);
      c.rgb.push(tint.r, tint.g, tint.b);
    }
    c.index.push(from, from + 1, from + 2, from, from + 2, from + 3);
  }
  // Extrude [lane, lift, color] points along the road. A color belongs to the
  // face that starts there and can be a function of the distance and step.
  // lit strips keep their colors in shade; level ones ignore the cross slope.
  // raw profiles are in metres from the centre line instead of lanes.
  function sweep(start, end, profile, { step = 2, level = false, lit = false, raw = false } = {}) {
    const rows = Math.max(1, Math.ceil((end - start) / step));
    let last;
    for (let i = 0; i <= rows; i++) {
      const d = start + (end - start) * i / rows, { pos, side } = frame(d), deck = route.onDeck?.(d);
      const row = profile.map(([lane, lift]) => {
        const v = typeof lane === "function" ? lane(d) : lane, u = raw ? v : across(v);
        const x = pos.x + side.x * u, z = pos.z + side.z * u;
        return [x, (level ? pos.y : route.roadHeight ? route.roadHeight(d, x, z) : height(x, z)) + (typeof lift === "function" ? lift(d) : lift), z];
      });
      if (i) for (let j = 0; j < row.length - 1; j++) {
        const paint = profile[j][2];
        if (paint == null) continue;
        quad([last[j], row[j], row[j + 1], last[j + 1]], typeof paint === "function" ? paint(d, i) : paint, lit);
      }
      last = row;
    }
  }
  const paint = (d0, d1, from, to, color, lift = .03, step = 2) =>
    sweep(d0, d1, [[from, lift, color], [to, lift]], { step });
  const bands = (list, metres) => d => list[Math.floor(d / metres + .01) % list.length];

  // Bends found from the heading over 24 m. side is the inside of the turn.
  const corners = [];
  for (let d = 0, open = null; d < length + 60; d += 4) {
    const a = frame(d - 12).f, b = frame(d + 12).f;
    const turn = Math.asin(T.MathUtils.clamp(b.x * a.z - b.z * a.x, -1, 1)), bend = Math.abs(turn) / 24, side = -Math.sign(turn);
    if (open && (bend < 1 / 150 || side !== open.side || d > length)) {
      if (open.end - open.start > 14) corners.push(open);
      open = null;
    }
    if (d < length && bend > 1 / 110) {
      open ??= { start: d, end: d, d, side, radius: 1e9 };
      open.end = d;
      if (1 / bend < open.radius) Object.assign(open, { radius: 1 / bend, d });
    }
  }

  // Covers the course's own edge stripes and runs a little further out.
  const rim = native ? 8.96 : 6.86;
  function kerb(d0, d1, s, [a, b] = [red, white], width = 1.5, rise = 0) {
    const color = bands([a, b], 2.2);
    sweep(d0, d1, [[s * rim, .06 + rise, color], [s * (rim + .5), .12 + rise, color], [s * (rim + width), .09, color], [s * (rim + width + .06), -.14]], { step: rise ? 1.1 : 2.2, raw: true });
  }
  function kerbs(pair, skip = () => false) {
    const laid = [];
    const lay = (d0, d1, s, rise = 0) => {
      // Two corners can share a stretch of kerb. Whoever comes first keeps it.
      for (const [a, b, side] of laid) if (side === s && a < d1 && b > d0) {
        if (a > d0 + 4) lay(d0, a, s, rise);
        d0 = b;
      }
      if (d1 - d0 < 4) return;
      laid.push([d0, d1, s]);
      kerb(d0, d1, s, pair, 1.5, rise);
    };
    for (const c of corners) if (!skip(c.d, c.side)) lay(c.start - 4, c.end + 4, c.side, c.radius < 60 ? .09 : 0);
    for (const c of corners) {
      if (!skip(c.end, -c.side)) lay(c.end - 6, c.end + Math.min(26, 10 + 500 / c.radius), -c.side);
      if (c.radius < 90 && !skip(c.start, -c.side)) lay(c.start - 24, c.start + 5, -c.side);
    }
  }
  // Painted run-off: broad bands parallel to the road, 8 to 14 lanes out.
  function stripes(d0, d1, s, list = colors, from = 8.4, to = 13) {
    const w = (to - from) / list.length;
    sweep(d0, d1, [...list.map((c, i) => [s * (from + i * w), .01, c]), [s * to, .01, list.at(-1)], [s * (to + .1), -.22]], { step: 3 });
  }
  function gravel(d0, d1, s, from = 9, to = 20, color = 0xd9c08c) {
    const lip = t => Math.sin(Math.PI * T.MathUtils.clamp((t - d0) / (d1 - d0), 0, 1)) ** .5;
    const edge = u => d => s * (from + (to - from) * u * lip(d)), dark = new T.Color(color).multiplyScalar(.9).getHex();
    sweep(d0, d1, [[edge(0), -.06, dark], [edge(.06), .02, color], [edge(.35), .05, (d, i) => i % 2 ? dark : color],
      [edge(.65), .05, color], [edge(.94), .02, dark], [edge(1), -.2]], { step: 3 });
  }
  // Two-rail Armco. Thin, so the desktop solids stay open to little drivers.
  function barrier(d0, d1, s, { lane = 12.9, color = silver, cap, every = 4 } = {}) {
    const x = s * lane, o = s * .07, dark = 0x7d8da0;
    for (const y of [.28, .72])
      sweep(d0, d1, [[x + o, y, dark], [x - o * .4, y + .1, color], [x - o, y + .2, color], [x - o * .4, y + .3, cap ?? color], [x + o, y + .36]], { step: 4 });
    for (let d = d0; d <= d1; d += every) box(at(d, x), dark, -s * -.16, .5, 0, .12, 1.3, .16);
  }
  // Catch fence: a real mesh would shimmer, so string a few taut wires.
  function fence(d0, d1, s, { lane = 13.2, tall = 3.4, color = steel } = {}) {
    for (let y = 1.2; y < tall; y += .52) sweep(d0, d1, [[s * lane, y, color], [s * lane, y + .045]], { step: 6 });
    for (let d = d0; d <= d1; d += 6) {
      const a = at(d, s * lane);
      box(a, color, 0, tall / 2, 0, .1, tall, .1);
      beam(a, color, 0, tall, 0, s * .8, tall + .7, 0, .09);
    }
  }
  function wall(d0, d1, s, { lane = 13, tall = 1.1, thick = .5, color = white, cap = red, step = 3 } = {}) {
    const x = s * lane, o = s * thick;
    sweep(d0, d1, [[x, -.3, color], [x, tall - .22, cap], [x - s * .04, tall, cap], [x + o, tall, color], [x + o, -.3]], { step });
  }

  // Keep clear of every road and of each other. turn faces the road ("road"),
  // or an approaching driver that many metres back.
  // width makes a long plot parallel to the road from a row of circles.
  const roads = [];
  for (let d = 0; d < length; d += 5) roads.push(route.point(d));
  for (const c of route.cuts) roads.push(...c.path.getPoints(56));
  function plot(d, lane, r, turn = "road", width = 0) {
    const { pos: { x, z }, f } = frame(d, lane), n = Math.ceil(width / r / 1.6), spots = [];
    for (let i = 0; i <= n; i++) {
      const t = n ? (i / n - .5) * Math.max(0, width - 2 * r) : 0;
      spots.push({ x: x + f.x * t, z: z + f.z * t, r });
    }
    const near = (q, p, gap) => (q.x - p.x) ** 2 + (q.z - p.z) ** 2 < gap ** 2, edge = native ? 11.6 : 8.3;
    // A long plot is a rectangle, 2 r deep. Its corners have to clear too,
    // and leave the verge free for item caches.
    const blocks = q => {
      const u = Math.abs((q.x - x) * f.x + (q.z - z) * f.z), v = Math.abs((q.z - z) * f.x - (q.x - x) * f.z);
      return Math.hypot(Math.max(0, u - width / 2), Math.max(0, v - r)) < (native ? 18.9 : 12.7);
    };
    if (roads.some(width ? blocks : q => near(q, { x, z }, r + edge)) || spots.some(p => plots.some(q => near(q, p, r + q.r)))) return null;
    plots.push(...spots);
    const a = at(d, lane);
    if (turn === "road") a.rotation.y -= Math.sign(lane) * Math.PI / 2;
    else {
      const eye = frame(d - turn).pos;
      a.rotation.y = Math.atan2(x - eye.x, z - eye.z);
    }
    return a;
  }
  function near(d, lane, r, turn, reach = 40, width = 0) {
    for (let k = 0; k <= reach; k += 8) for (const s of k ? both : [1]) {
      const a = plot(d + s * k, lane, r, turn, width);
      if (a) return a;
    }
    return null;
  }
  const reserve = (d, lane, r) => { const { x, z } = frame(d, lane).pos; plots.push({ x, z, r }); };
  // A level platform for wide, straight buildings on a slope.
  const upright = a => { if (a) delete a.userData.slope; return a; };

  function crowd(a, x, y, z, width, seed = 0) {
    const n = Math.max(1, Math.round(width / 6.6));
    for (let i = 0; i < n; i++) place(a, 0xffffff, crowds[(i + seed) % 3], x + (i - (n - 1) / 2) * width / n, y, z);
  }
  function flag(a, x, y, z, color = colors[0], tall = 3, w = 1.7) {
    box(a, silver, x, y + tall / 2, z, .09, tall, .09);
    if (color === "checker") place(a, white, checker, x, y + tall, z, w, w * .7, w);
    else place(a, color, plain, x, y + tall, z, w, w * .64, w);
  }
  function waving(a, x, y, z, color, tall = 2.1, w = 1.4) {
    const g = group(a, x, y, z);
    flag(g, 0, 0, 0, color, tall, w);
    moving(g, "kite");
    animate.push(t => g.rotation.z = .2 * Math.sin(t * 1.9 + x) + .07 * Math.sin(t * 4));
  }
  function bunting(a, x0, y0, z0, x1, y1, z1, sag = 1, list = party) {
    const span = Math.hypot(x1 - x0, y1 - y0, z1 - z0), n = Math.max(3, Math.round(span / 1.1));
    const p = t => [x0 + (x1 - x0) * t, y0 + (y1 - y0) * t - sag * 4 * t * (1 - t), z0 + (z1 - z0) * t];
    const yaw = -Math.atan2(z1 - z0, x1 - x0);
    for (let i = 0; i < n; i++) {
      beam(a, white, ...p(i / n), ...p((i + 1) / n), .04);
      const [x, y, z] = p((i + .5) / n);
      const tag = place(a, list[i % list.length], pellet, x, y - .3, z, .3, .38, .05);
      tag.rotation.y = yaw;
    }
  }

  // Covered grandstand. The seats climb away from the road in local +Z.
  function stand(d, s, { length: w = 28, rows = 6, roof = true, lane = 21, tone = colors[0], seats = colors[1], seed = 0, reach = 32 } = {}) {
    const deep = rows * 1.05 + 2;
    const a = near(d, s * (lane + deep / 2 - 3), deep / 2 + .4, "road", reach, w);
    if (!a) return null;
    const front = -deep / 2, top = 1.5 + rows * .72;
    box(a, ink, 0, .7, front + .2, w + .5, 1.9, .4);
    for (let i = 0; i < 6; i++) box(a, i % 2 ? white : tone, (i - 2.5) * w / 6, .85, front - .04, w / 6, 1.1, .12);
    for (let i = 0; i < rows; i++) {
      const y = 1 + i * .72, z = front + 1 + i * 1.05;
      box(a, i % 2 ? seats : silver, 0, y / 2 + .1, z, w, y, 1.05);
      crowd(a, 0, y + .2, z, w - 1.6, i + seed);
    }
    for (const x of both) box(a, tone, x * (w / 2 + .16), top / 2, .4, .36, top + .4, deep - 1.2);
    box(a, white, 0, top * .62, deep / 2 - .2, w + .5, top * 1.24 + 1, .3);
    if (!roof) {
      for (let i = 0; i < 5; i++) flag(a, (i - 2) * w / 4.4, top, deep / 2, colors[(i + seed) % colors.length], 3.4);
      return a;
    }
    const high = top + 3.5;
    for (let i = 0; i <= 4; i++) {
      const x = (i / 4 - .5) * (w - .6);
      box(a, silver, x, high / 2 + .4, deep / 2, .3, high + .6, .3);
      beam(a, silver, x, high + .9, deep / 2, x, high + 1.3, front + .4, .2);
    }
    for (let i = 0; i < 7; i++)
      box(a, i % 2 ? white : tone, (i - 3) * (w + 2) / 7, high + 1.1, 0, (w + 2) / 7, .28, deep + 2.4).rotation.x = .07;
    for (let i = 0; i < 5; i++) flag(a, (i - 2) * w / 4.2, high + 1.1, front + .3, colors[(i + seed) % colors.length], 2.5);
    return a;
  }

  // Five columns of start lights over the line, plus painted boxes behind it.
  function gantry(d, text = "GRAND PRIX", { color = "#d3213a", tone = colors[0], lights = false, tall = 8.6 } = {}) {
    const a = at(d);
    for (const s of both) {
      box(a, ink, s * 8.1, .4, 0, .9, 1.2, 1.7);
      for (const z of [-.45, .45]) box(a, silver, s * 8.1, tall / 2, z, .2, tall, .2);
      for (let y = 1; y < tall; y += 1.2) beam(a, silver, s * 8.1, y, y % 2 ? -.45 : .45, s * 8.1, y + 1.2, y % 2 ? .45 : -.45, .1);
    }
    box(a, tone, 0, tall + .4, 0, 17.2, 2.1, 1.15);
    for (const y of [-.7, 1.5]) box(a, white, 0, tall + y, 0, 17.4, .16, 1.3);
    sign(a, text, 0, tall + .42, -.62, 11.4, 1.7, color);
    if (!lights) return a;
    for (let i = -2; i <= 2; i++) {
      box(a, 0x11141d, i * 1.24, tall - 1.7, -.2, 1.02, 1.9, .5);
      for (const y of [-.42, .42]) {
        const b = luminous(place(a, i < 2 ? 0xff2b2b : 0x47e36a, bead, i * 1.24, tall - 1.7 + y, -.5, .33, .33, .15));
        b.scale.x = native ? .33 / 1.7476 : .33;
      }
    }
    return a;
  }
  function grid({ slots = 6, gap = 8, text = "GRAND PRIX", ahead = 30, ...options } = {}) {
    for (let i = 0; i < slots * 2; i++) {
      const d = -3 - i * gap / 2, s = i % 2 ? 1 : -1, x = s * 3.4;
      paint(d - .22, d, x - 1.5, x + 1.5, white, .035, 1);
      for (const e of both) paint(d - 2.1, d, x + e * 1.5 - .09, x + e * 1.5 + .09, white, .035, 2.1);
    }
    for (let i = 0; i < 12; i++) for (const j of [0, 1])
      paint(j * .8 - .8, j * .8, -7.2 + i * 1.2, -6 + i * 1.2, (i + j) % 2 ? white : 0x1c2130, .034, .8);
    // The course's own arch stands on the line, so hang the lights beyond it.
    return gantry(ahead, text, { lights: true, tall: 7.6, ...options });
  }

  function footbridge(d, text = "PAINT CUP", { color = "#1767c7", tone = colors[2] ?? sun, tall = 7.4 } = {}) {
    const a = at(d);
    for (const s of both) {
      for (const z of [-1.6, 1.6]) box(a, silver, s * 8.15, tall / 2, z, .34, tall, .34);
      for (let i = 0; i < 9; i++) box(a, steel, s * (8.7 + .06 * i), tall * (1 - i / 9) - .3, 2.2 + i * .62, .9, .16, .66);
    }
    box(a, ink, 0, tall, 0, 18, .4, 3.8);
    for (const z of [-1.9, 1.9]) {
      box(a, tone, 0, tall + .75, z, 18, 1.3, .16);
      box(a, white, 0, tall + 1.5, z, 18.1, .14, .24);
    }
    for (let i = 0; i < 9; i++) box(a, tone, (i - 4) * 2.1, tall + 3.7, 0, 2, .18, 4.2).rotation.z = i % 2 ? .1 : -.1;
    for (const s of both) for (const x of [2.8, 8.6]) box(a, silver, s * x, tall + 2.4, 1.7, .14, 2.6, .14);
    crowd(a, 0, tall + .2, -.6, 14, 1);
    sign(a, text, 0, tall + .75, -2.02, 12, 1.24, color);
    return a;
  }

  // Garages, a glazed balcony of guests and flags. Everything is scenery.
  function pits(d0, d1, s, names = ["PIT 1"], { lane = 26, tone = colors[0], shade: glassy = 0x3d86a8 } = {}) {
    const n = Math.max(1, Math.floor((d1 - d0) / 13));
    for (let i = 0; i < n; i++) {
      const a = at(d0 + (i + .5) * 13, s * lane);
      if (!clear(d0 + (i + .5) * 13, s * lane, 7)) continue;
      reserve(d0 + (i + .5) * 13, s * lane, 7);
      a.rotation.y -= s * Math.PI / 2;
      const color = colors[i % colors.length];
      box(a, 0xe9eef2, 0, 4.7, 2.2, 13.05, 9.6, 8.6);
      box(a, 0x232c3e, 0, 1.9, -2.2, 11.4, 3.9, .4);
      box(a, color, 0, 4.05, -2.35, 11.6, .5, .5);
      for (const x of both) {
        box(a, white, x * 5.95, 2, -2.35, .7, 4.2, .5);
        box(a, silver, x * 2.6, .75, -2.7, 1.7, 1.5, .8);
        place(a, color, tyreStack, x * 4.3, 0, -3.3);
      }
      box(a, glassy, 0, 6.6, -2.15, 12.2, 2.5, .3);
      for (let k = -3; k <= 3; k++) box(a, white, k * 2, 6.6, -2.34, .16, 2.6, .2);
      box(a, 0xf7fafc, 0, 5.1, -3.6, 13.05, .3, 3);
      box(a, color, 0, 5.75, -5, 13.05, .9, .14);
      crowd(a, 0, 5.2, -4.1, 11.4, i);
      box(a, tone, 0, 9.7, 1.4, 13.05, .45, 11);
      // The paddock side has its own doors, offices and awnings.
      box(a, color, 0, 4.4, 6.55, 13.05, .6, .16);
      box(a, 0x5b6c84, -2.6, 1.6, 6.55, 4.6, 3.3, .16);
      box(a, white, 3.4, 1.4, 6.55, 1.5, 2.8, .16);
      for (const y of [6.1, 8.2]) box(a, glassy, 0, y, 6.55, 11.8, 1.1, .16);
      box(a, tone, 3.4, 3.3, 7.3, 3.4, .16, 1.7);
      sign(a, names[i % names.length], 0, 4.05, -2.66, 6.6, 1.05, "#" + new T.Color(color === white ? ink : color).multiplyScalar(.8).getHexString());
      if (i % 2) flag(a, 0, 9.9, -3, color, 3.4, 2.1);
    }
    // Pit wall with little monitor perches between the lane and the track.
    wall(d0, d1, s, { lane: 13.6, tall: 1.05, thick: .4, color: white, cap: tone });
    paint(d0, d1, s * 14.6, s * (lane - 4.6), 0x777d88, -.04, 4);
    for (let d = d0 + 12; d < d1 - 6; d += 26) {
      const a = at(d, s * 14.7);
      box(a, ink, 0, 1.5, 0, 1.1, .2, 3.6);
      box(a, tone, 0, 3, 0, 1.7, .16, 4);
      for (const z of [-1.7, 1.7]) box(a, silver, s * .6, 1.5, z, .1, 3, .1);
      for (const z of [-1, 0, 1]) luminous(box(a, 0x7fe3ff, -s * .4, 1.95, z, .08, .55, .8));
    }
  }

  function tyres(d0, d1, s, lane = 13, list = [colors[0], white], soft = false) {
    for (let d = d0, i = 0; d < d1; d += soft ? 2 : 1.16, i++) {
      const a = at(d, s * lane);
      // A hillside has its own wall here.
      if (Math.abs(a.position.y - route.frame(d).pos.y) > 1.3) continue;
      place(a, list[(soft ? i : i >> 1) % list.length], soft ? cushion : tyreStack, 0, 0, 0).rotation.y = Math.PI / 2;
    }
  }
  // A painted board leaning on the barrier, lettered on the road side.
  function banner(d, s, text = "PAINT CUP", color = "#1767c7", { lane = 12.6, long = 9 } = {}) {
    const a = at(d, s * lane);
    a.rotation.y -= s * Math.PI / 2;
    box(a, white, 0, .72, .1, long + .3, 1.34, .16);
    sign(a, text, 0, .74, -.02, long, 1.12, color);
    return a;
  }
  // Friendly countdown to a corner: 100 with two arrows, then 50 with one.
  function boards(d, s, tone = colors[0]) {
    for (const [back, text] of [[100, "100"], [50, "50"]]) {
      const a = at(d - back, s * 9.6);
      a.rotation.y += s * .16;
      for (const x of both) box(a, silver, x * .7, 1.1, .1, .12, 2.4, .12);
      box(a, white, 0, 2.7, .04, 2.3, 2.5, .14);
      box(a, tone, 0, 3.86, -.02, 2.3, .24, .18);
      sign(a, text, 0, 3.1, -.08, 1.9, 1.05, "#173a78");
      const n = back / 50;
      for (let k = 0; k < n; k++) for (const e of both)
        box(a, sun, (k - (n - 1) / 2) * .85, 2.02 + e * .2, -.08, .16, .56, .06).rotation.z = e * -s * -.75;
    }
  }
  function marshal(d, s, color = sun, lane = 14.6) {
    const a = plot(d, s * lane, 1.6);
    if (!a) return null;
    box(a, 0xff7a1f, 0, .9, .3, 2.5, 1.8, 1.7);
    box(a, white, 0, 1.2, -.58, 2.52, .3, .1);
    for (const x of both) box(a, silver, x * 1.15, 2.6, -.4, .1, 1.8, .1);
    box(a, 0xff7a1f, 0, 3.5, .2, 2.9, .16, 2.3);
    const m = group(a, -1.9, 0, -.5);
    box(m, 0xff7a1f, 0, .95, 0, .66, 1.3, .44);
    box(m, white, 0, 1, -.02, .7, .14, .46);
    place(m, 0xffd2ab, bead, 0, 1.92, 0, .36);
    place(m, 0xff7a1f, bead, 0, 2.07, .03, .39, .27, .39);
    beam(m, 0xffd2ab, -.3, 1.4, 0, -.75, 1.8, -.25, .17);
    waving(m, -.8, 1.5, -.3, color);
    return a;
  }

  function screen(d, s, text = "GO GO GO", { lane = 24, turn = 34 } = {}) {
    const a = near(d, s * lane, 5, turn);
    if (!a) return null;
    for (const x of both) {
      box(a, steel, x * 3.4, 3.2, .4, .4, 6.4, .4);
      beam(a, steel, x * 3.4, 5, .5, x * 3.4, 0, 3.4, .22);
    }
    box(a, ink, 0, 7.9, 0, 10.6, 6.2, .8);
    luminous(box(a, 0x2f8dd8, 0, 7.9, -.42, 9.8, 5.4, .08));
    luminous(box(a, 0x59c26a, 0, 6.2, -.47, 9.8, 2, .06));
    luminous(box(a, 0x6a7080, 0, 6, -.5, 5, 1.6, .06));
    for (const [x, c] of [[-1.3, red], [.4, sun], [1.7, sky]]) {
      luminous(box(a, c, x, 6.4, -.56, 1, .42, .08));
      luminous(place(a, white, bead, x, 6.78, -.56, .24, .24, .08));
    }
    sign(a, text, 0, 9.5, -.5, 8, 1.6, "#c2263f");
    for (const x of both) flag(a, x * 5, 11, 0, colors[x > 0 ? 0 : 2 % colors.length], 2.4);
    return a;
  }
  function tower(d, s, { lane = 23, tall = 19 } = {}) {
    const a = near(d, s * lane, 2.2, "road", 16);
    if (!a) return null;
    cyl(a, silver, 0, tall / 2, 0, .4, tall, "y", .22);
    cyl(a, white, 0, .4, 0, .9, .9);
    box(a, ink, 0, tall, -.2, 4.8, 2.6, .4).rotation.x = -.3;
    for (let i = -2; i <= 2; i++) for (const y of [-.6, .6])
      luminous(place(a, 0xfff7d2, bead, i * .9, tall + y, -.5 + y * .15, .36, .4, .14));
    return a;
  }
  function crane(d, s, { lane = 16.6 } = {}) {
    const a = near(d, s * lane, 2.6, "road", 16);
    if (!a) return null;
    box(a, sun, 0, .8, 0, 2.6, 1, 3.4);
    for (const x of both) for (const z of both) cyl(a, ink, x * 1.25, .5, z * 1.1, .5, .4, "x");
    cyl(a, ink, 0, 1.9, 0, .4, 1.4);
    const boom = group(a, 0, 2.6, 0);
    beam(boom, silver, 0, -.8, 3, 0, 3.4, -5.4, .26);
    box(boom, ink, 0, -.9, 3.2, 1, 1, 1);
    box(boom, 0x343c50, 0, 3.1, -5.8, .8, .8, 1.3);
    cyl(boom, sky, 0, 3.1, -6.6, .28, .4, "z");
    moving(boom, "kite");
    animate.push(t => boom.rotation.z = .1 * Math.sin(t * 1.9));
    return a;
  }

  // Parked vehicles. car, medic, tow or van, nose towards local -Z.
  function cart(d, s, kind = "car", { lane = 16.4, turn = 0 } = {}) {
    const a = near(d, s * lane, 2.6, "road", 16);
    if (!a) return null;
    a.rotation.y += s * Math.PI / 2 + turn;
    const body = { car: 0xf2f5f8, medic: white, tow: sun, van: sky }[kind], tall = kind === "van" || kind === "medic";
    box(a, body, 0, .82, 0, 1.95, .8, 4.3);
    box(a, tall ? body : 0x35506e, 0, tall ? 1.75 : 1.5, tall ? .5 : .2, 1.8, tall ? 1.5 : .75, tall ? 3.2 : 2);
    box(a, 0x35506e, 0, 1.6, tall ? -1.12 : -.4, 1.65, .7, .3);
    box(a, colors[0], 0, .86, 0, 1.99, .24, 4.34);
    for (const x of both) for (const z of [-1.3, 1.3]) cyl(a, 0x1b1f29, x * .92, .44, z, .44, .3, "x");
    for (const x of both) luminous(box(a, 0xfff2b8, x * .66, .85, -2.17, .34, .24, .06));
    const roof = tall ? 2.56 : 1.93;
    luminous(box(a, kind === "medic" ? 0x4ab4ff : 0xffa62b, 0, roof, .2, 1.3, .18, .36));
    if (kind === "medic") for (const x of both) {
      box(a, red, x * .92, 1.85, .5, .06, .8, .25);
      box(a, red, x * .92, 1.85, .5, .06, .25, .8);
    }
    if (kind === "tow") beam(a, ink, 0, 1.2, 1.2, 0, 3, 3, .2);
    return a;
  }

  // Hot-air balloon with gores in the course colours and a basket of friends.
  function balloon(d, lane, high, list = colors, size = 1) {
    const base = at(d, lane), a = group(base, 0, high, 0);
    delete base.userData.slope;
    a.scale.setScalar(size);
    for (let i = 0; i < 12; i++) {
      const g = group(a);
      g.rotation.y = i * tau / 12;
      place(g, list[i % list.length], bead, 0, 8.4, 2.2, 1.75, 5.5, 3.2);
    }
    cyl(a, list[0], 0, 2.9, 0, 1.4, 1.2, "y", 2.2);
    for (const x of both) for (const z of both) beam(a, white, x * .8, .9, z * .8, x * 1.2, 2.6, z * 1.2, .06);
    box(a, 0xa86d3e, 0, .3, 0, 1.9, 1.3, 1.9);
    box(a, 0x7f4f2b, 0, .95, 0, 2.1, .2, 2.1);
    for (const x of both) place(a, skins[x > 0 ? 0 : 1], bead, x * .45, 1.3, -.2, .34);
    moving(a, "balloon");
    animate.push(t => a.position.y = high + 1.44 * Math.sin(.93 * t + d));
    return a;
  }
  function circling(d, lane, high, radius, build, speed = .44) {
    const base = at(d, lane), a = group(base, 0, high, 0);
    delete base.userData.slope;
    build(a, radius);
    moving(a, "carousel");
    animate.push(t => a.rotation.y = -t * speed);
    return a;
  }
  function blimp(d, lane, high = 42, tone = colors[0]) {
    const base = at(d, lane), a = group(base, 0, high, 0);
    delete base.userData.slope;
    const f = frame(d - 90).pos;
    base.rotation.y = Math.atan2(base.position.x - f.x, base.position.z - f.z) + 1.1;
    ball(a, white, 0, 0, 0, 4, 4, 11);
    ball(a, tone, 0, 0, 0, 4.06, 1.3, 11.05);
    box(a, 0x35506e, 0, -4.2, -1, 1.8, 1.3, 4.4);
    for (let i = 0; i < 4; i++) {
      const fin = group(a, 0, 0, 8.6);
      fin.rotation.z = i * tau / 4 + tau / 8;
      box(fin, colors[2 % colors.length], 0, 3, .6, .35, 3.4, 3.4);
    }
    moving(a, "sail");
    animate.push(t => a.position.z = 18 * Math.sin(t * .11 + d));
    return a;
  }
  const helicopter = (d, lane, high = 30, radius = 34, tone = colors[0]) => circling(d, lane, high, radius, (a, r) => {
    const h = group(a, r, 0, 0);
    h.rotation.z = .2;
    ball(h, tone, 0, 0, 0, 1.6, 1.5, 2.4);
    ball(h, 0x35506e, 0, .2, 1, 1.35, 1.1, 1.7);
    beam(h, white, 0, .3, -1.6, 0, .8, -7, .5);
    box(h, tone, 0, 1.7, -6.9, .2, 1.9, 1.2);
    cyl(h, ink, 0, 1.9, 0, .12, .9);
    cyl(h, 0xc7d6e4, 0, 2.3, 0, 4.6, .05);
    for (const s of both) beam(h, ink, s, -1.9, -1.8, s, -1.9, 2, .16);
  });
  const gulls = (d, lane, high = 14, radius = 12, count = 5) => circling(d, lane, high, radius, (a, r) => {
    for (let i = 0; i < count; i++) {
      const g = group(a);
      g.rotation.y = i * tau / count + Math.sin(i * 3) * .4;
      const b = place(g, white, gull, r * (.7 + .3 * Math.cos(i * 2)), 1.7 * Math.sin(i * 2.6), 0, 1.25);
      b.rotation.set(0, 0, .3);
    }
  });

  const tree = shape => (a, x = 0, z = 0, size = 1, color = white, y = -.1) => {
    const t = place(a, color, shape, x, y, z, size);
    t.rotation.y = (x * 3.7 + z * 1.3 + a.position.x + a.position.z) % tau;
    return t;
  };
  const palm = tree(palmTree), plane = tree(planeTree), cypress = tree(cypressTree);
  const oak = tree(roundTree), fir = tree(firTree);
  const umbrella = (a, x, z, color = white, y = 0) => place(a, color, shade, x, y, z, 1.15);
  // build(anchor, index) at every free spot along one side.
  function avenue(d0, d1, s, lane, build, { gap = 14, r = 2 } = {}) {
    for (let d = d0, i = 0; d <= d1; d += gap, i++) {
      const a = plot(d, s * lane, r);
      if (a) build(upright(a), i);
    }
  }

  function finish() {
    const glow = new T.MeshBasicMaterial({ vertexColors: true, side: T.DoubleSide });
    for (const { x, z, lit, xyz, rgb, index } of cells.values()) {
      const g = new T.BufferGeometry();
      g.setAttribute("position", new T.Float32BufferAttribute(xyz, 3));
      g.setAttribute("color", new T.Float32BufferAttribute(rgb, 3));
      g.setIndex(index);
      g.computeVertexNormals();
      const mesh = new T.Mesh(g, lit ? glow : material);
      mesh.position.set(x, 0, z);
      world.add(mesh);
    }
    cells.clear();
    world.userData.animate = (t, eye) => { if (eye.isVector3) for (const step of animate) step(t); };
  }

  return { native, verge, clear, across, corners, colors, animate, finish, quad, sweep, paint, bands, kerb, kerbs, stripes, gravel,
    barrier, fence, wall, plot, near, reserve, upright, crowd, flag, waving, bunting, stand, gantry, grid, footbridge, pits,
    tyres, banner, boards, marshal, screen, tower, crane, cart, balloon, circling, blimp, helicopter, gulls,
    palm, plane, cypress, oak, fir, umbrella, avenue };
}
