// Whole props baked into one vertex-coloured prototype. A grandstand bay or
// a tower block is then a single instance in the batch and in the export.
import * as T from "three";
import { mergeVertices } from "three/examples/jsm/utils/BufferGeometryUtils.js";
import { group, box, ball, cyl, foliage } from "./scenery-parts.js";

export const tau = Math.PI * 2, both = [-1, 1];

const shapes = new Map();
function primitive(shape) {
  if (!shapes.has(shape)) {
    const g = ["box", "torso", "card"].includes(shape) ? new T.BoxGeometry()
      : shape === "ball" ? new T.IcosahedronGeometry(1, 1)
      : shape === "rock" ? new T.IcosahedronGeometry(1)
      : shape === "gem" || shape === "face" ? new T.OctahedronGeometry(1)
      : shape === "drum" ? new T.CylinderGeometry(1, 1, 1, 9, 1, true)
      : shape === "spire" ? new T.CylinderGeometry(.02, 1, 1, 4, 1, false, Math.PI / 4)
      : new T.CylinderGeometry(+shape.slice(4), 1, 1, 10, 1);
    // Fans are only ever seen from the road: front, sides and top.
    if (shape === "torso") {
      const quads = [...g.index.array];
      g.setIndex([...quads.slice(0, 18), ...quads.slice(30)]);
    }
    // Upper tiers are only ever seen from the road in front and below.
    if (shape === "card") g.setIndex([...[...g.index.array].slice(12, 18), ...[...g.index.array].slice(30)]);
    if (shape === "face") {
      const p = g.attributes.position, keep = [];
      for (let k = 0; k < p.count; k += 3) if (p.getZ(k) + p.getZ(k + 1) + p.getZ(k + 2) < 0) keep.push(k, k + 1, k + 2);
      g.setIndex(keep);
    }
    if (shape === "ball" || shape === "rock") g.setAttribute("normal", g.attributes.position.clone());
    shapes.set(shape, g);
  }
  return shapes.get(shape);
}
// An eight-triangle bead for heads, flowers and fruit seen by the hundred.
export function gem(a, c, x, y, z, r, h = r, d = r) {
  const part = ball(a, c, x, y, z, r, h, d);
  part.userData.shape = "gem";
  return part;
}

function torso(a, ...args) {
  const part = box(a, ...args);
  part.userData.shape = "torso";
  return part;
}

export function bake(build) {
  const root = group(), xyz = [], normals = [], rgb = [];
  build(root);
  root.updateMatrixWorld(true);
  const v = new T.Vector3(), tint = new T.Color(), m = new T.Matrix3();
  root.traverse(o => {
    const { shape, paint, prototype } = o.userData;
    const g = o.isMesh ? o.geometry : prototype ?? (shape && primitive(shape));
    if (!g) return;
    if (!g.attributes.normal) g.computeVertexNormals();
    const { position: p, normal: n, color: c } = g.attributes;
    tint.set(o.isMesh ? o.material.color : paint);
    m.getNormalMatrix(o.matrixWorld);
    const flip = o.matrixWorld.determinant() < 0;
    const count = g.index?.count ?? p.count;
    for (let k = 0; k < count; k++) {
      const j = flip ? k - k % 3 + 2 - k % 3 : k, i = g.index ? g.index.getX(j) : j;
      xyz.push(...v.fromBufferAttribute(p, i).applyMatrix4(o.matrixWorld));
      normals.push(...v.fromBufferAttribute(n, i).applyMatrix3(m).normalize());
      const [r, y, b] = c ? [c.getX(i), c.getY(i), c.getZ(i)] : [1, 1, 1];
      rgb.push(tint.r * r, tint.g * y, tint.b * b);
    }
  });
  const g = new T.BufferGeometry();
  g.setAttribute("position", new T.Float32BufferAttribute(xyz, 3));
  g.setAttribute("normal", new T.Float32BufferAttribute(normals, 3));
  g.setAttribute("color", new T.Float32BufferAttribute(rgb, 3));
  return mergeVertices(g, 1e-3);
}

export function stamp(a, prototype, x = 0, y = 0, z = 0, w = 1, h = w, d = w, paint = 0xffffff) {
  return foliage(a, paint, prototype, x, y, z, w, h, d);
}

// Quads through a grid of points with one flat colour per cell.
export function skin(point, columns, rows, colorAt, double = false) {
  const xyz = [], rgb = [], index = [], tint = new T.Color();
  for (let j = 0; j < rows; j++)
    for (let i = 0; i < columns; i++) {
      const c = colorAt(i, j);
      if (c === null) continue;
      tint.set(c);
      for (let back = 0; back <= +double; back++) {
        const k = xyz.length / 3;
        xyz.push(...point(i, j), ...point(i + 1, j), ...point(i + 1, j + 1), ...point(i, j + 1));
        for (let n = 0; n < 4; n++) rgb.push(tint.r, tint.g, tint.b);
        if (back) index.push(k, k + 2, k + 1, k, k + 3, k + 2);
        else index.push(k, k + 1, k + 2, k, k + 2, k + 3);
      }
    }
  const g = new T.BufferGeometry();
  g.setAttribute("position", new T.Float32BufferAttribute(xyz, 3));
  g.setAttribute("color", new T.Float32BufferAttribute(rgb, 3));
  g.setIndex(index);
  g.computeVertexNormals();
  return g;
}

const skins = [0xffd3a8, 0xc98850, 0x8a5434, 0xf5c295, 0x6d4129];
export function fans(a, x, y, z, width, row, shirts, lite = false, wave = 5) {
  const part = (kind, ...args) => { kind(a, ...args).userData.shape = lite ? kind === gem ? "face" : "card" : kind === gem ? "gem" : "torso"; };
  const n = Math.round(width / 1.12);
  for (let i = 0; i < n; i++) {
    const seed = i * 7 + row * 5, u = x + (i + .5 - n / 2) * 1.12 + .14 * Math.sin(seed);
    if ((seed * 13 + row) % 17 === 0) continue;
    const up = seed % wave === 0 ? .3 : 0, shirt = shirts[(seed * 3 + (seed >> 2)) % shirts.length];
    part(torso, shirt, u, y + .5 + up / 2, z, .66, .92 + up, .42);
    part(gem, skins[(seed + (i >> 1)) % 5], u, y + 1.16 + up, z, .32, .36, .32);
    if (up) for (const s of both) torso(a, shirt, u + s * .4, y + 1.36, z, .18, .74, .17).rotation.z = -s * .35;
    else if (seed % 11 === 3) torso(a, shirts[(seed + 1) % shirts.length], u + .5, y + 1.75, z - .1, .74, .5, .05);
  }
}

// Raked seating, front row towards -Z. Returns the top of the back row.
export function rake(a, { width, rows, y = 0, z = 0, rise = .62, run = .98, step, seats, shirts, crowd = 1, lite = 4 }) {
  for (let i = 0; i < rows; i++) {
    const h = y + i * rise, w = z + i * run;
    box(a, i % 2 ? step : seats[Math.floor(i / 3) % seats.length], 0, h - .3, w + run * .3, width, .62, run * 1.6);
    if (i / rows < crowd) fans(a, 0, h, w + .15, width - .5, i, shirts, i >= lite);
  }
  return [y + rows * rise, z + rows * run];
}

const round = new T.SphereGeometry(1, 7, 4);
round.setAttribute("color", new T.BufferAttribute(new Float32Array(round.attributes.position.count * 3).fill(1), 3));
export const bead = (a, c, x, y, z, r, h, d) => foliage(a, c, round, x, y, z, r, h ?? r, d ?? r);

// Tower blocks for a skyline. The windows are long strips, which stay calm
// at a distance where separate panes would shimmer.
export function highrise({ w, h, d, wall, glass, trim, style = 0 }) {
  return bake(a => {
    box(a, wall, 0, h / 2 - 3, 0, w, h + 6, d);
    const across = Math.max(2, Math.round(w / 5)), deep = Math.max(2, Math.round(d / 5));
    if (style === 0) {
      for (const s of both) {
        for (let i = 0; i < across; i++)
          box(a, glass, ((i + .5) / across - .5) * w, h / 2, s * d / 2, w / across * .55, h - 5, .5);
        for (let i = 0; i < deep; i++)
          box(a, glass, s * w / 2, h / 2, ((i + .5) / deep - .5) * d, .5, h - 5, d / deep * .55);
      }
      for (let y = 6; y < h - 3; y += 6.5) box(a, trim, 0, y, 0, w + .9, 1.1, d + .9);
    } else if (style === 1) {
      for (let y = 4; y < h - 2; y += 4.4) box(a, glass, 0, y, 0, w + .5, 2.5, d + .5);
      for (const s of both) for (const t of both) box(a, trim, s * w / 2, h / 2, t * d / 2, 1.8, h + 2, 1.8);
    } else {
      for (const s of both) for (let y = 4, i = 0; y < h - 3; y += 4, i++)
        for (let j = 0; j < across; j++) {
          const x = ((j + .5) / across - .5) * w;
          box(a, (i + j) % 4 ? glass : trim, x, y, s * d / 2, w / across * .62, 2.1, .4);
        }
      for (const s of both) for (let y = 4; y < h - 3; y += 4) box(a, glass, s * w / 2, y, 0, .4, 1.8, d * .72);
    }
    box(a, trim, 0, h + .3, 0, w + 1, 1.6, d + 1);
    box(a, wall, 0, h + 3, 0, w * .5, 5, d * .5);
    if (h > 58) box(a, trim, w * .12, h + 11, 0, .7, 14, .7);
  });
}

// The surveyed circuit gives landmarks their true positions. Fit the map to
// the route by its bounds, however the racing line itself has been eased.
export function survey(route, [west, east, south, north]) {
  let a = Infinity, b = -Infinity, c = Infinity, e = -Infinity;
  const line = [];
  for (let d = 0; d < route.length; d += 4) {
    const { x, z } = route.point(d);
    line.push({ d, x, z });
    a = Math.min(a, x); b = Math.max(b, x); c = Math.min(c, z); e = Math.max(e, z);
  }
  const sx = (b - a) / (east - west), sz = (e - c) / (north - south);
  const spot = (x, y) => ({ x: a + (x - west) * sx, z: c + (north - y) * sz });
  function near(x, y) {
    const p = spot(x, y);
    let best = line[0], r = Infinity;
    for (const q of line) {
      const s = (q.x - p.x) ** 2 + (q.z - p.z) ** 2;
      if (s < r) { r = s; best = q; }
    }
    return best.d;
  }
  const gap = (x, z) => Math.sqrt(line.reduce((r, q) => Math.min(r, (q.x - x) ** 2 + (q.z - z) ** 2), Infinity));
  const forks = route.cuts.flatMap(({ path }) => path.getSpacedPoints(60));
  const fork = (x, z) => Math.sqrt(forks.reduce((r, q) => Math.min(r, (q.x - x) ** 2 + (q.z - z) ** 2), Infinity));
  return { spot, near, gap, fork, scale: (sx + sz) / 2 };
}

// Anchors measured in true metres from the centre of the road. The desktop
// verge is wider, so grand structures must not depend on its lane mapping.
export function ground(world, route) {
  const free = p => p && Object.assign(group(world, p.x, p.y, p.z), {});
  function place(d, lane) {
    const { pos, side, f } = route.frame(d);
    const x = pos.x + side.x * lane, z = pos.z + side.z * lane;
    return { x, z, y: route.height(x, z), side, f, road: pos.y };
  }
  // Local -Z faces the road and local X runs along it.
  function face(d, lane) {
    const p = place(d, lane), a = free(p), s = -Math.sign(lane || 1);
    a.rotation.y = Math.atan2(-s * p.side.x, -s * p.side.z);
    a.userData.road = p.road;
    return a;
  }
  // Equal steps along a line parallel to the road, for stands and walls.
  function along(from, to, lane, width, build) {
    const span = to > from ? to - from : to - from + route.length;
    const point = t => place(from + span * t, lane);
    const n = Math.ceil(span / 3), length = [0];
    let last = point(0);
    for (let i = 1; i <= n; i++) {
      const p = point(i / n);
      length.push(length[i - 1] + Math.hypot(p.x - last.x, p.z - last.z));
      last = p;
    }
    const count = Math.max(1, Math.round(length[n] / width));
    const s = -Math.sign(lane);
    for (let k = 0, i = 1; k < count; k++) {
      const goal = (k + .5) * length[n] / count;
      while (length[i] < goal) i++;
      const t = (i - 1 + (goal - length[i - 1]) / (length[i] - length[i - 1])) / n;
      const p = point(t), a = free(p);
      a.rotation.y = Math.atan2(-s * p.side.x, -s * p.side.z);
      a.userData.road = p.road;
      build(a, k, length[n] / count / width, count, from + span * t);
    }
  }
  function stand(x, z, yaw = 0) {
    const a = group(world, x, route.height(x, z), z);
    a.rotation.y = yaw;
    return a;
  }
  // A flat plinth for anything broad that has to stand level on a slope.
  function terrace(x, z, w, d, yaw, color) {
    const c = Math.cos(yaw), s = Math.sin(yaw);
    let low = Infinity, high = -Infinity;
    for (let u = -4; u <= 4; u++) for (let v = -4; v <= 4; v++) {
      const p = u * w / 8, q = v * d / 8, y = route.height(x + p * c + q * s, z - p * s + q * c);
      low = Math.min(low, y); high = Math.max(high, y);
    }
    const a = group(world, x, high + .15, z);
    a.rotation.y = yaw;
    if (color !== undefined) box(a, color, 0, (low - high) / 2 - .6, 0, w, high - low + 1.2, d);
    return a;
  }
  // Paint for runoff and plazas, draped a hand's breadth over the terrain.
  function apron(from, to, near, far, colorAt, { cell = 3, lift = .05, strips = 8 } = {}) {
    const span = to > from ? to - from : to - from + route.length;
    const step = 90;
    for (let u = 0; u < span; u += step) {
      const length = Math.min(step, span - u), rows = Math.max(1, Math.ceil(length / cell));
      const cache = new Map();
      const point = (i, j) => {
        const key = i * 1000 + j;
        if (!cache.has(key)) {
          const p = place(from + u + length * j / rows, near + (far - near) * i / strips);
          cache.set(key, [p.x, p.y + lift, p.z]);
        }
        return cache.get(key);
      };
      const g = skin(point, strips, rows, (i, j) => colorAt((i + .5) / strips, u + length * (j + .5) / rows, i));
      if (far * 1 > near) {
        const { array } = g.index;
        for (let i = 0; i < array.length; i += 3) [array[i + 1], array[i + 2]] = [array[i + 2], array[i + 1]];
        g.computeVertexNormals();
      }
      world.add(new T.Mesh(g, new T.MeshLambertMaterial({ vertexColors: true, side: T.DoubleSide })));
    }
  }
  return { place, face, along, stand, terrace, apron };
}

// Where the bank leaves the water in one direction from the middle of a lake.
export function shore(route, w, angle, out = 0) {
  const c = Math.cos(angle), s = Math.sin(angle), dry = r => route.height(w.x + r * c, w.z + r * s) > w.level + .12;
  let r = w.w * .5;
  while (r < w.w + 14 && !dry(r)) r += .8;
  return [w.x + (r + out) * c, w.z + (r + out) * s];
}

// A closed rail round a lake, following the real waterline. Its wall has to
// be 1.2 m tall and .35 m thick to stop a kart, so sink the foot of it.
export function rim(world, route, w, out, build, step = 4.6) {
  const n = Math.ceil(tau * w.w / step);
  let [x, z] = shore(route, w, 0, out);
  for (let i = 1; i <= n; i++) {
    const [u, v] = shore(route, w, i / n * tau, out), mx = (x + u) / 2, mz = (z + v) / 2;
    const ends = [route.height(x, z), route.height(u, v)], y = Math.min(...ends, route.height(mx, mz));
    // Neighbouring lakes join up. Drop the pieces standing wholly in water,
    // but let the last one on each side reach in and close the corner.
    if (Math.max(...ends) > w.level - .3) {
      const a = group(world, mx, Math.max(y, w.level - .3), mz);
      a.rotation.y = -Math.atan2(v - z, u - x);
      build(a, Math.max(2.8, Math.hypot(u - x, v - z) + .24), i);
    }
    x = u; z = v;
  }
}
