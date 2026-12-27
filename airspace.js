// What an aircraft can bump into. The scenery is measured from the parts the
// course is built of, into square columns beside the road. A column knows how
// high the things standing on the ground reach, and the lowest and highest
// point of anything overhead, such as a bridge, a gantry or a tunnel roof.
import * as T from "three";

const cell = 2, side = 16, tile = cell * side, reach = 118;
// Anything lower is grass, kerbs and pavement.
const low = 1.2;
// The room an aircraft needs between two things, wheels to top wing.
export const headroom = 4.6;
const key = (i, k) => (i + 4096) * 8192 + k + 4096;
const all = [-1, 1];

export function airspace(world, route) {
  const { length } = route, tiles = new Map();
  for (let d = 0; d < length; d += 12) {
    const { x, z } = route.point(d);
    for (let i = Math.floor((x - reach) / tile); i <= (x + reach) / tile; i++)
      for (let k = Math.floor((z - reach) / tile); k <= (z + reach) / tile; k++) tiles.set(key(i, k), null);
  }
  // Water lies above the bed that the land follows.
  const waters = route.waters?.() ?? [];
  function land(x, z) {
    let y = route.height(x, z);
    for (const w of waters)
      if (w.level > y && Math.abs(x - w.x) < w.w && Math.abs(z - w.z) < w.h) y = w.level;
    return y;
  }
  let parts = pieces(world);
  survey(parts, route, land, tiles);

  // An aircraft is wider than a column, so look at the ones around it too.
  const wide = new Map(), none = { base: -Infinity, under: Infinity, over: -Infinity };
  function column(x, z) {
    const i = Math.floor(x / cell), k = Math.floor(z / cell), at = key(i, k);
    const known = wide.get(at);
    if (known) return known;
    const c = { ...none };
    for (let a = i - 1; a <= i + 1; a++) for (let b = k - 1; b <= k + 1; b++) {
      const t = tiles.get(key(a >> 4, b >> 4));
      if (!t) continue;
      const n = (a & 15) * side + (b & 15);
      c.base = Math.max(c.base, t.base[n]);
      c.under = Math.min(c.under, t.under[n]);
      c.over = Math.max(c.over, t.over[n]);
    }
    const kept = c.base === -Infinity && c.under === Infinity ? none : c;
    wide.set(at, kept);
    return kept;
  }
  // For paint, which is small enough to fly past a corner.
  function solidAt(x, y, z) {
    const i = Math.floor(x / cell), k = Math.floor(z / cell), t = tiles.get(key(i >> 4, k >> 4));
    if (!t) return false;
    const n = (i & 15) * side + (k & 15);
    return y < t.base[n] || y > t.under[n] && y < t.over[n];
  }
  // How high things stand on this one column, and what hangs over it.
  function exact(x, z) {
    const i = Math.floor(x / cell), k = Math.floor(z / cell), t = tiles.get(key(i >> 4, k >> 4));
    if (!t) return none;
    const n = (i & 15) * side + (k & 15);
    return { base: t.base[n], under: t.under[n], over: t.over[n] };
  }
  // Measure again around a place where something was taken away.
  function refresh(x, z, r) {
    const some = new Map();
    for (let i = Math.floor((x - r) / tile); i <= (x + r) / tile; i++)
      for (let k = Math.floor((z - r) / tile); k <= (z + r) / tile; k++)
        if (tiles.has(key(i, k))) some.set(key(i, k), null);
    parts = parts.filter(({ o }) => {
      while (o.parent && o !== world) o = o.parent;
      return o === world;
    });
    survey(parts, route, land, some);
    for (const [at, t] of some) tiles.set(at, t);
    wide.clear();
  }
  return { column, exact, solidAt, land, refresh, done() { parts = null; } };
}

// The solid parts of the course and the ground each one covers.
function pieces(world) {
  const parts = [], span = new T.Box3();
  world.updateMatrixWorld();
  world.traverse(o => {
    const { shape, prototype } = o.userData;
    let form = null;
    if (shape) span.copy((form = outline(shape, prototype)).box);
    else if (o.isMesh && o.geometry.type === "BufferGeometry" && !o.material.transparent) {
      if (!o.geometry.boundingBox) o.geometry.computeBoundingBox();
      span.copy(o.geometry.boundingBox);
    } else return;
    parts.push({ o, form, span: span.clone().applyMatrix4(o.matrixWorld) });
  });
  return parts;
}

function survey(parts, route, land, tiles) {
  // Spans are gathered per column as pairs and folded together at the end.
  function put(i, k, lo, hi) {
    const at = key(i >> 4, k >> 4);
    let t = tiles.get(at);
    if (t === undefined) return;
    if (!t) tiles.set(at, t = { ground: new Float32Array(side * side).fill(NaN), spans: [] });
    const n = (i & 15) * side + (k & 15);
    if (Number.isNaN(t.ground[n])) t.ground[n] = land((i + .5) * cell, (k + .5) * cell);
    if (hi > t.ground[n] + low) (t.spans[n] ??= []).push(lo, hi);
  }
  function wanted({ min, max }) {
    if (max.x - min.x > 900 || max.z - min.z > 900) return false;
    for (let i = Math.floor(min.x / tile); i <= max.x / tile; i++)
      for (let k = Math.floor(min.z / tile); k <= max.z / tile; k++) if (tiles.has(key(i, k))) return true;
    return false;
  }

  function stamp({ box: b, fill }, matrix, span) {
    const { min, max } = span, e = matrix.elements;
    const cx = (b.min.x + b.max.x) / 2, cy = (b.min.y + b.max.y) / 2, cz = (b.min.z + b.max.z) / 2;
    const hx = (b.max.x - b.min.x) / 2 || 1e-3, hy = (b.max.y - b.min.y) / 2 || 1e-3, hz = (b.max.z - b.min.z) / 2 || 1e-3;
    const ox = e[0] * cx + e[4] * cy + e[8] * cz + e[12], oy = e[1] * cx + e[5] * cy + e[9] * cz + e[13];
    const oz = e[2] * cx + e[6] * cy + e[10] * cz + e[14];
    // A leaning piece is measured by the box around it. Upright ones, nearly
    // everything, use their own outline.
    const upright = Math.abs(e[4]) + Math.abs(e[6]) < .02 * Math.abs(e[5]);
    const a = e[0] * hx, c = e[8] * hz, d = e[2] * hx, f = e[10] * hz, det = a * f - c * d;
    const outline = upright && Math.abs(det) > 1e-6;
    // Anything touching the column counts, not only what covers its middle.
    const wide = 1.15 * Math.hypot(f, c) / Math.abs(det), deep = 1.15 * Math.hypot(a, d) / Math.abs(det);
    const i1 = Math.floor(max.x / cell), k1 = Math.floor(max.z / cell);
    for (let i = Math.floor(min.x / cell); i <= i1; i++) for (let k = Math.floor(min.z / cell); k <= k1; k++) {
      let lo = min.y, hi = max.y;
      if (outline) {
        const px = (i + .5) * cell - ox, pz = (k + .5) * cell - oz;
        let u = (px * f - pz * c) / det, v = (pz * a - px * d) / det;
        u = Math.sign(u) * Math.max(0, Math.abs(u) - wide);
        v = Math.sign(v) * Math.max(0, Math.abs(v) - deep);
        if (Math.abs(u) > 1 || Math.abs(v) > 1) continue;
        const part = fill(u, v);
        if (!part) continue;
        const y = oy + e[1] * hx * u + e[9] * hz * v, s = Math.abs(e[5]) * hy;
        lo = y + part[0] * s;
        hi = y + part[1] * s;
      }
      put(i, k, lo, hi);
    }
  }
  // Sheets such as walls, grandstand roofs and rock are measured by triangle.
  const p = [new T.Vector3(), new T.Vector3(), new T.Vector3()];
  function sheet(o) {
    const { geometry: g } = o, xyz = g.attributes.position, { index } = g;
    for (let n = 0, count = index?.count ?? xyz.count; n < count; n += 3) {
      for (let j = 0; j < 3; j++) p[j].fromBufferAttribute(xyz, index ? index.getX(n + j) : n + j).applyMatrix4(o.matrixWorld);
      triangle(p[0], p[1], p[2], put);
    }
  }
  for (const { o, form, span } of parts) {
    if (!wanted(span)) continue;
    if (form) stamp(form, o.matrixWorld, span);
    else sheet(o);
  }
  // A road on a bridge over another one is a roof for whoever flies below.
  if (route.deck) {
    const { center, reach: half } = route.deck;
    for (let d = center - half; d <= center + half; d++) {
      const { pos, side: s } = route.frame(d);
      if (pos.y > land(pos.x, pos.z) + 2)
        for (let x = -9; x <= 9; x++) put(Math.floor((pos.x + s.x * x) / cell), Math.floor((pos.z + s.z * x) / cell), pos.y - 1.4, pos.y);
    }
  }

  const count = side * side, used = [];
  for (const [at, t] of tiles) {
    if (!t) continue;
    const base = new Float32Array(count).fill(-Infinity), under = new Float32Array(count).fill(Infinity);
    const over = new Float32Array(count).fill(-Infinity);
    for (let n = 0; n < count; n++) {
      const s = t.spans[n];
      if (!s) continue;
      // Stack up whatever leaves too little room to fly below it.
      let floor = t.ground[n], more = true;
      used.length = 0;
      while (more) {
        more = false;
        for (let j = 0; j < s.length; j += 2) if (!used[j] && s[j] < floor + headroom) {
          used[j] = more = true;
          floor = Math.max(floor, s[j + 1]);
        }
      }
      if (floor > t.ground[n] + low) base[n] = floor;
      for (let j = 0; j < s.length; j += 2) if (!used[j]) {
        under[n] = Math.min(under[n], s[j]);
        over[n] = Math.max(over[n], s[j + 1]);
      }
    }
    tiles.set(at, { base, under, over });
  }
}

// Which part of its box a shape fills. u and v run from -1 to 1 across it.
const outlines = new Map(), kits = new WeakMap();
const round = top => (u, v) => {
  const r = Math.hypot(u, v);
  return r <= 1 && [-1, r <= top ? 1 : 1 - 2 * (r - top) / (1 - top)];
};
const boxOf = (r, h) => new T.Box3(new T.Vector3(-r, -h, -r), new T.Vector3(r, h, r));
function outline(shape, prototype) {
  if (prototype) {
    if (!kits.has(prototype)) {
      if (!prototype.boundingBox) prototype.computeBoundingBox();
      kits.set(prototype, { box: prototype.boundingBox, fill: relief(prototype) });
    }
    return kits.get(prototype);
  }
  if (!outlines.has(shape)) outlines.set(shape,
    shape === "box" ? { box: boxOf(.5, .5), fill: () => all }
      : shape === "ball" ? { box: boxOf(1, 1), fill(u, v) { const h = Math.sqrt(Math.max(0, 1 - u * u - v * v)); return h > 0 && [-h, h]; } }
        : { box: boxOf(shape === "spire" ? 1 : Math.max(1, +shape.slice(4)), .5), fill: round(shape === "spire" ? .02 : Math.min(1, +shape.slice(4))) });
  return outlines.get(shape);
}

// Low and high of a shared shape on a small grid across its box.
function relief(geometry) {
  const { min, max } = geometry.boundingBox, n = 8;
  const lo = new Float32Array(n * n).fill(2), hi = new Float32Array(n * n).fill(-2);
  const xyz = geometry.attributes.position, { index } = geometry;
  const unit = [0, 1, 2].map(() => new T.Vector3());
  const place = (v, axis) => 2 * (v - min[axis]) / (max[axis] - min[axis] || 1) - 1;
  const put = (i, k, a, b) => {
    const at = Math.min(n - 1, Math.max(0, i)) * n + Math.min(n - 1, Math.max(0, k));
    lo[at] = Math.min(lo[at], a);
    hi[at] = Math.max(hi[at], b);
  };
  for (let t = 0, count = index?.count ?? xyz.count; t < count; t += 3) {
    for (let j = 0; j < 3; j++) {
      const v = index ? index.getX(t + j) : t + j;
      // Scaled so that one square of the grid is a column to triangle().
      unit[j].set((place(xyz.getX(v), "x") + 1) * n / 2 * cell, place(xyz.getY(v), "y"), (place(xyz.getZ(v), "z") + 1) * n / 2 * cell);
    }
    triangle(...unit, put);
  }
  return (u, v) => {
    const at = Math.min(n - 1, Math.floor((u + 1) * n / 2)) * n + Math.min(n - 1, Math.floor((v + 1) * n / 2));
    return hi[at] >= lo[at] && [lo[at], hi[at]];
  };
}

function triangle(a, b, c, put) {
  // Walk every edge, which is all there is to an upright face.
  edge(a, b, put);
  edge(b, c, put);
  edge(c, a, put);
  const area = (b.x - a.x) * (c.z - a.z) - (c.x - a.x) * (b.z - a.z);
  const x0 = Math.min(a.x, b.x, c.x), x1 = Math.max(a.x, b.x, c.x), z0 = Math.min(a.z, b.z, c.z), z1 = Math.max(a.z, b.z, c.z);
  if (Math.abs(area) < .02 * (x1 - x0 + z1 - z0)) {
    // Upright: everything between its lowest and highest edge is wall.
    const low = Math.min(a.y, b.y, c.y), high = Math.max(a.y, b.y, c.y);
    const steps = Math.ceil(Math.hypot(x1 - x0, z1 - z0) / (cell * .7)) || 1;
    let p = a, q = b;
    for (const [s, t] of [[b, c], [c, a]])
      if (Math.hypot(t.x - s.x, t.z - s.z) > Math.hypot(q.x - p.x, q.z - p.z)) p = s, q = t;
    for (let i = 0; i <= steps; i++) {
      const u = i / steps;
      put(Math.floor((p.x + (q.x - p.x) * u) / cell), Math.floor((p.z + (q.z - p.z) * u) / cell), low, high);
    }
    return;
  }
  for (let i = Math.floor(x0 / cell); i <= x1 / cell; i++) for (let k = Math.floor(z0 / cell); k <= z1 / cell; k++) {
    const x = (i + .5) * cell, z = (k + .5) * cell;
    const u = ((x - a.x) * (c.z - a.z) - (c.x - a.x) * (z - a.z)) / area;
    const v = ((b.x - a.x) * (z - a.z) - (x - a.x) * (b.z - a.z)) / area;
    if (u < 0 || v < 0 || u + v > 1) continue;
    const y = a.y + u * (b.y - a.y) + v * (c.y - a.y);
    put(i, k, y, y);
  }
}
function edge(p, q, put) {
  const steps = Math.ceil(Math.hypot(q.x - p.x, q.z - p.z) / (cell * .7)) || 1;
  for (let i = 0; i <= steps; i++) {
    const u = i / steps, y = p.y + (q.y - p.y) * u;
    put(Math.floor((p.x + (q.x - p.x) * u) / cell), Math.floor((p.z + (q.z - p.z) * u) / cell), y, y);
  }
}
