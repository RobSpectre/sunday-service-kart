import * as T from "three";
import { RoundedBoxGeometry } from "three/examples/jsm/geometries/RoundedBoxGeometry.js";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";

// The biplane and the gyrocopter, the spots they park on and the parachute.
// Like the karts: metres, +Z is the nose, +Y is up, -X is the right-hand side
// and the wheels stand on y = 0. The desktop export reads the same parts.
export const BIPLANE = 0, GYROCOPTER = 1;
export const aircraftNames = ["Biplane", "Gyrocopter"];

const ink = 0x182037, cream = 0xfff8e8, steel = 0xb9c9d6, iron = 0x56657d, rubber = 0x1a2132;
const red = 0xee3322, crimson = 0xb81a26, sun = 0xffc61f, amber = 0xf09a10, navy = 0x1d2f66;
const teal = 0x10b7b4, deep = 0x0a7f8c, orange = 0xff7a1c, wood = 0xb8682c, leather = 0x7b4326;
const glass = [0x17346d, 0x1f68b4, 0x4fb8ec, 0xa5e6ff];
const { sin, cos, PI, abs, sign, max, min, round, sqrt, hypot, atan2 } = Math;
const sides = [-1, 1];

// Parts in this colour take the pilot's paint. Nobody aboard: cream.
const TINT = 0xfef7e6;
const plain = new Map();
function material(color) {
  if (!plain.has(color)) {
    const m = new T.MeshStandardMaterial({ color, roughness: .5 });
    if (color === TINT) m.name = "tint";
    plain.set(color, m);
  }
  return plain.get(color);
}

function joint(parent, name, x = 0, y = 0, z = 0) {
  const g = new T.Group();
  g.name = name;
  g.position.set(x, y, z);
  parent.add(g);
  return g;
}

// Everything is built at one of three levels: 0 close up, 1 for a race on a
// small machine, 2 for a speck above the far side of the course.
function kit(level) {
  const seg = (n, least = 6) => max(least, round(n / [1, 2, 4][level] / 2) * 2);
  function part(g, color, geo, x = 0, y = 0, z = 0) {
    const m = new T.Mesh(geo, material(color));
    m.position.set(x, y, z);
    g.add(m);
    return m;
  }
  const box = (g, c, x, y, z, w, h, d, r = 0) => part(g, c,
    r && level < 2 ? new RoundedBoxGeometry(w, h, d, level || r < .035 ? 1 : 3, r) : new T.BoxGeometry(w, h, d), x, y, z);
  function ball(g, c, x, y, z, w, h = w, d = w) {
    const m = part(g, c, w < .18 ? new T.SphereGeometry(1, seg(16), seg(10, 4)) : new T.SphereGeometry(1, seg(32), seg(20, 4)), x, y, z);
    m.scale.set(w, h, d);
    return m;
  }
  function cyl(g, c, x, y, z, r, h, axis = "y", top = r) {
    const m = part(g, c, new T.CylinderGeometry(top, r, h, seg(r < .09 ? 12 : 32)), x, y, z);
    if (axis === "x") m.rotation.z = PI / 2;
    if (axis === "z") m.rotation.x = PI / 2;
    return m;
  }
  const ring = (g, c, x, y, z, r, t) => part(g, c, new T.TorusGeometry(r, t, seg(8, 4), seg(40, 10)), x, y, z);
  // A straight tube or a streamlined strut from a to b.
  function rod(g, c, a, b, r, wide = r) {
    const from = new T.Vector3(...a), to = new T.Vector3(...b), run = to.clone().sub(from);
    const m = part(g, c, new T.CylinderGeometry(1, 1, run.length(), seg(12)));
    m.position.copy(from).add(to).multiplyScalar(.5);
    m.quaternion.setFromUnitVectors(new T.Vector3(0, 1, 0), run.normalize());
    m.scale.set(r, 1, wide);
    return m;
  }
  const tube = (g, c, r, points, closed = false) => {
    const path = new T.CatmullRomCurve3(points.map(p => new T.Vector3(...p)), closed);
    return part(g, c, new T.TubeGeometry(path, seg(points.length * 6, 4), r, seg(10, 4), closed));
  };
  // A flat outline with a soft edge, in the XY plane, facing both ways.
  function plate(g, c, outline, depth, x = 0, y = 0, z = 0, bevel = .02) {
    const shape = new T.Shape(outline.map(p => new T.Vector2(...p)));
    const geo = new T.ExtrudeGeometry(shape, level < 2
      ? { depth: depth - 2 * bevel, bevelSize: bevel, bevelThickness: bevel, bevelSegments: level ? 1 : 2 }
      : { depth, bevelEnabled: false });
    geo.translate(0, 0, -(level < 2 ? depth / 2 - bevel : depth / 2));
    return part(g, c, geo, x, y, z);
  }
  // A curved sheet of cols x rows cells. Every cell has one flat colour, the
  // normals stay smooth across colours, and a cell without colour is a hole.
  function skin(g, cols, rows, at, paint, { closed = true, inside = false } = {}) {
    const across = cols + 1, p = [], n = Array.from({ length: across * (rows + 1) }, () => new T.Vector3());
    for (let j = 0; j <= rows; j++) for (let i = 0; i <= cols; i++) p.push(new T.Vector3(...at(i / cols, j / rows)));
    const a = new T.Vector3(), b = new T.Vector3();
    const faces = (i, j) => {
      const k = j * across + i;
      return inside ? [[k, k + across, k + 1], [k + 1, k + across, k + across + 1]]
        : [[k, k + 1, k + across], [k + 1, k + across + 1, k + across]];
    };
    for (let j = 0; j < rows; j++) for (let i = 0; i < cols; i++) for (const f of faces(i, j)) {
      a.copy(p[f[1]]).sub(p[f[0]]).cross(b.copy(p[f[2]]).sub(p[f[0]]));
      for (const k of f) n[k].add(a);
    }
    for (let j = 0; j <= rows; j++) {
      const row = j * across;
      if (closed) { n[row].add(n[row + cols]); n[row + cols].copy(n[row]); }
      if (p[row].distanceTo(p[row + 1]) + p[row].distanceTo(p[row + (cols >> 1)]) < 1e-6) {
        for (let i = 1; i <= cols; i++) n[row].add(n[row + i]);
        for (let i = 1; i <= cols; i++) n[row + i].copy(n[row]);
      }
    }
    const inks = new Map();
    for (let j = 0; j < rows; j++) for (let i = 0; i < cols; i++) {
      const c = paint(i, j);
      if (c == null) continue;
      if (!inks.has(c)) inks.set(c, { map: new Map(), pos: [], nor: [], index: [] });
      const m = inks.get(c);
      for (const f of faces(i, j)) {
        if (p[f[0]].distanceToSquared(p[f[1]]) < 1e-9 || p[f[1]].distanceToSquared(p[f[2]]) < 1e-9 ||
          p[f[2]].distanceToSquared(p[f[0]]) < 1e-9) continue;
        for (const k of f) {
          if (!m.map.has(k)) {
            m.map.set(k, m.pos.length / 3);
            m.pos.push(...p[k]);
            m.nor.push(...n[k].normalize());
          }
          m.index.push(m.map.get(k));
        }
      }
    }
    for (const [c, m] of inks) {
      const geo = new T.BufferGeometry();
      geo.setAttribute("position", new T.Float32BufferAttribute(m.pos, 3));
      geo.setAttribute("normal", new T.Float32BufferAttribute(m.nor, 3));
      geo.setIndex(m.index);
      part(g, c, geo);
    }
  }
  return { level, seg, part, box, ball, cyl, ring, rod, tube, plate, skin };
}

// Values along a row of stations, eased without overshooting.
function along(stations, z) {
  let i = 0;
  while (i < stations.length - 2 && z > stations[i + 1][0]) i++;
  const a = stations[i], b = stations[i + 1];
  const t = T.MathUtils.clamp((z - a[0]) / (b[0] - a[0]), 0, 1), s = t * t * (3 - 2 * t);
  const k = .55 * s + .45 * t;
  return a.map((v, j) => v + (b[j] - v) * k);
}
const power = (v, n) => sign(v) * abs(v) ** (2 / n);

// A paint splat: the badge of both aircraft, in the pilot's colour.
const lobes = [[.05, 1.05], [.78, .8], [1.4, 1.12], [2.2, .84], [2.95, 1.02], [3.7, .78], [4.35, 1.1], [5.05, .86], [5.65, .76]];
const splat = Array.from({ length: 72 }, (_, i) => {
  const a = i * PI / 36;
  let r = .6;
  for (const [at, reach] of lobes) {
    const d = abs(atan2(sin(a - at), cos(a - at)));
    // A round drop at the end of a narrower neck.
    r = max(r, reach * (1 - (d / .3) ** 4));
  }
  return [r * cos(a), r * sin(a)];
});
function badge(k, g, x, y, z, size, pitch = 0, yaw = 0, turn = 0) {
  const spot = new T.Group();
  spot.position.set(x, y, z);
  spot.rotation.set(pitch, yaw, turn, "YXZ");
  g.add(spot);
  k.plate(spot, TINT, splat.filter((_, i) => k.level < 2 || i % 3 === 0).map(([u, v]) => [u * size, v * size]), .034, 0, 0, 0, .008);
  if (k.level < 2)
    for (const [u, v, r] of [[1.22, .42, .12], [-.92, .98, .1], [.5, -1.22, .14]])
      k.cyl(spot, TINT, u * size, v * size, 0, r * size, .034, "z");
}

// The same badge painted onto a curved panel. At takes metres from the middle
// of the badge and returns the point on the panel.
function decal(k, g, size, turn, at, flip = false) {
  const outline = splat.filter((_, i) => k.level < 2 || i % 3 === 0), n = outline.length;
  const place = (u, v) => at(u * cos(turn) - v * sin(turn), u * sin(turn) + v * cos(turn));
  k.skin(g, n, k.level < 2 ? 4 : 1, (u, v) => {
    const [x, y] = outline[round(u * n) % n];
    return place(x * size * v, y * size * v);
  }, () => TINT, { inside: !flip });
  if (k.level < 2) for (const [x, y, r] of [[1.22, .42, .12], [-.92, .98, .1], [.5, -1.22, .14]])
    k.skin(g, 12, 1, (u, v) => place((x + r * v * cos(2 * PI * u)) * size, (y + r * v * sin(2 * PI * u)) * size), () => TINT, { inside: !flip });
}
// The point on the flank of a hull at this height, a hair proud of the paint.
function flank(stations, s, z, y, out = .012) {
  const [, w, h, mid, n] = along(stations, z), v = min(.97, abs(y - mid) / h);
  return [s * (w * (1 - v ** n) ** (1 / n) + out), mid + sign(y - mid) * v * h, z];
}

// ---- Biplane ---------------------------------------------------------------

// z, half width, half height, height of the centre, squareness.
const hull = [
  [-3.62, .05, .16, 2.0, 2], [-3.45, .13, .24, 1.98, 2.1], [-2.6, .36, .41, 1.89, 2.2], [-1.55, .66, .68, 1.78, 2.4],
  [-1.2, .77, .78, 1.74, 2.5], [-.4, .85, .84, 1.72, 2.55], [.45, .87, .86, 1.72, 2.5], [1.2, .87, .87, 1.72, 2.25], [1.72, .87, .87, 1.72, 2],
];
// The hole for the pilot, in whole cells of the hull.
const well = { back: -1.2, front: .33, half: 5 };

// Flat on top in the middle for the badge, a rounded nose and a thin tail.
const profile = [[-.5, 0], [-.2, .62], [.05, .96], [.24, 1], [.4, .78], [.48, .4], [.5, 0],
  [.48, -.32], [.4, -.46], [.1, -.5], [-.2, -.36]];
// Height of the skin at this part of the chord, on top or underneath.
function camber(pz, top) {
  const row = top ? profile.slice(0, 7) : [...profile.slice(6), profile[0]].reverse();
  const i = max(0, min(row.length - 2, row.findIndex(p => p[0] > pz) - 1));
  return row[i][1] + (row[i + 1][1] - row[i][1]) * (pz - row[i][0]) / (row[i + 1][0] - row[i][0]);
}
function wing(k, g, { span, chord, y, z, thick, dihedral = 0 }) {
  const cols = profile.length, reach = span / 2, tip = .62;
  const edges = [0, .015, .05, .12, .24, .4, .7, 1].map(v => -reach + v * tip);
  const marks = [reach * .44, reach * .56].flatMap(v => [-v, v]);
  const rows = [...new Set([...edges, ...edges.map(v => -v), ...marks, -.6, 0, .6])].sort((a, b) => a - b);
  const used = k.level < 2 ? rows : rows.filter((_, i) => i % 2 === 0 || i === rows.length - 1);
  if (used.at(-1) !== rows.at(-1)) used.push(rows.at(-1));
  k.skin(g, cols, used.length - 1, (u, v) => {
    const [pz, py] = profile[round(u * cols) % cols], x = used[round(v * (used.length - 1))];
    const t = max(0, (abs(x) - reach + tip) / tip), round_ = sqrt(max(0, 1 - t * t));
    const lean = .16 * t;
    return [x, y + dihedral * abs(x) + py * thick * round_, z + (pz * (.3 + .7 * round_) - lean) * chord];
  }, (i, j) => {
    const x = abs(used[j] + used[j + 1]) / 2;
    if (x > reach - tip) return red;
    if (i === 4 || i === 5 || i === 6 || i === 7) return red;
    return x > reach * .44 && x < reach * .56 ? cream : sun;
  });
  // Ribs under the fabric, and the badges: one on top, one for people below.
  const top = (x, dz, out) => [x, y + dihedral * abs(x) + thick * camber(dz / chord, true) + out, z + dz];
  const under = (x, dz) => [x, y + dihedral * abs(x) + thick * camber(dz / chord, false) - .012, z + dz];
  if (k.level < 2) for (const s of sides) for (let x = .42; x < reach * .72; x += .46)
    k.tube(g, 0xf4b013, .016, [-.4, -.2, .05, .24, .36].map(v => top(s * x, v * chord, .004)));
  for (const s of sides) {
    const x = s * (reach - 1.12), size = .3 * chord;
    decal(k, g, size, .3 * s, (u, v) => top(x + u, .06 + v, .012), true);
    decal(k, g, size, .3 * s, (u, v) => under(x + u, .06 + v));
  }
}

function propeller(k, hub, blades, radius, wide, colors, hand = 1) {
  const [body, tip] = colors;
  for (let b = 0; b < blades; b++) {
    const blade = new T.Group();
    blade.rotation.z = b * 2 * PI / blades;
    hub.add(blade);
    // A twisted paddle: thick and steep at the root, flat at the tip.
    const rows = k.level < 2 ? [.08, .2, .35, .5, .66, .8, .92, .98, 1] : [.08, .5, .8, 1];
    k.skin(blade, 6, rows.length - 1, (u, v) => {
      const t = rows[round(v * (rows.length - 1))], a = -2 * PI * u;
      const c = wide * (.45 + .75 * sin(min(1, t * 1.25) * PI * .62)) * (t > .9 ? sqrt(max(0, 1 - ((t - .9) / .1) ** 2)) * .9 + .1 : 1);
      const twist = hand * (1.05 - .75 * t), w = c * cos(a) * .5, d = (.085 - .055 * t) * sin(a);
      return [w * cos(twist) - d * sin(twist), t * radius, w * sin(twist) + d * cos(twist)];
    }, (_, j) => rows[j] >= (k.level < 2 ? .8 : .8) ? tip : body);
  }
}

function wheel(k, g, x, y, z, r, w, hub) {
  k.ring(g, rubber, x, y, z, r * .7, r * .3).rotation.y = PI / 2;
  g.children.at(-1).scale.z = w / (r * .6);
  k.cyl(g, hub, x, y, z, r * .6, w * .8, "x");
  if (k.level < 2) for (const s of sides) {
    k.ball(g, cream, x + s * w * .4, y, z, w * .22, r * .3, r * .3);
    for (let i = 0; i < 5; i++) {
      const a = i * .4 * PI;
      k.ball(g, ink, x + s * w * .41, y + r * .44 * cos(a), z + r * .44 * sin(a), .035);
    }
  }
}

function yoke(k, g, y, z) {
  const s = new T.Group();
  s.position.set(0, y, z);
  s.rotation.x = -.5;
  g.add(s);
  k.tube(s, ink, .05, [[-.4, .16, 0], [-.41, -.02, 0], [-.24, -.13, 0], [0, -.1, 0], [.24, -.13, 0], [.41, -.02, 0], [.4, .16, 0]]);
  k.cyl(s, sun, 0, -.1, .03, .1, .07, "z");
  k.rod(g, iron, [0, y - .1, z + .03], [0, y - .5, z + .28], .05);
}

function seatBack(k, g, x, y, z, w, h) {
  k.box(g, leather, x, y + h / 2, z, w, h, .17, .07).rotation.x = -.12;
  k.box(g, 0x97552f, x, y + h / 2 + .01, z + .07, w * .72, h * .78, .1, .045).rotation.x = -.12;
  k.box(g, leather, x, y - .04, z + .42, w, .16, .78, .06);
  k.box(g, 0x97552f, x, y + .03, z + .43, w * .78, .1, .62, .045);
}

// The toy blasters: a fat barrel in the pilot's colour under a hopper of balls.
function blaster(k, g, x, y, z, length, fat = 1) {
  k.box(g, ink, x, y, z, .24 * fat, .25 * fat, .56 * fat, .05);
  k.cyl(g, steel, x, y + .01, z + length * .5, .075 * fat, length, "z");
  k.cyl(g, TINT, x, y + .01, z + .28 * fat + (length - .4) * .5, .118 * fat, length - .42 * fat, "z");
  k.cyl(g, sun, x, y + .01, z + length - .07 * fat, .13 * fat, .13 * fat, "z", .15 * fat);
  k.cyl(g, ink, x, y + .01, z + length, .085 * fat, .02, "z");
  k.ball(g, glass[2], x, y + .24 * fat, z - .06 * fat, .17 * fat, .15 * fat, .2 * fat);
  k.cyl(g, TINT, x, y + .36 * fat, z - .06 * fat, .1 * fat, .07 * fat);
}

function biplane(k) {
  const root = new T.Group();
  const cols = k.level < 2 ? 28 : 12;
  // Rows of the hull follow the seams between colours and the cockpit.
  const rows = k.level < 2
    ? [-3.62, -3.56, -3.45, -3.2, -2.9, -2.6, -2.3, -2.0, -1.78, -1.5, well.back, -.8, -.4, 0, well.front, .7, 1.05, 1.4, 1.72]
    : [-3.62, -3.45, -2.6, -1.55, well.back, well.front, 1.72];
  const half = k.level < 2 ? well.half : 2;
  const top = cols / 4;
  const shell = (z, a, grow = 0) => {
    const [, w, h, y, n] = along(hull, z);
    return [(w + grow) * power(cos(a), n), y + (h + grow) * power(sin(a), n), z];
  };
  k.skin(root, cols, rows.length - 1, (u, v) => shell(rows[round(v * (rows.length - 1))], 2 * PI * u), (i, j) => {
    const z = rows[j], up = min(abs(i + .5 - top), cols - abs(i + .5 - top));
    if (z >= well.back && z < well.front && up < half) return null;
    const level = sin(2 * PI * (i + .5) / cols);
    if (z >= 1.4) return navy;
    // A cream flash along both flanks and a cream belly line.
    if (k.level < 2 ? level > -.28 && level < .12 && z < 1.05 : level > -.4 && level < .2) return cream;
    return level < -.72 ? crimson : red;
  });
  if (k.level < 2) {
    // The inside of the cockpit, down to the pilot's hips.
    k.skin(root, cols, 6, (u, v) => shell(well.back - .04 + (well.front - well.back + .08) * v, 2 * PI * u, -.05),
      i => min(abs(i + .5 - top), cols - abs(i + .5 - top)) < half ? null : 0x33405e, { inside: true });
    const bulkhead = (z, color, face) => {
      const [, w, h, y] = along(hull, z);
      const m = k.cyl(root, color, 0, y - .04, z, 1, .03, "z");
      m.scale.set(w - .07, 1, h - .07);
      m.rotation.x = PI / 2;
      return face;
    };
    bulkhead(well.back - .03, 0x27324c);
    bulkhead(well.front + .05, 0x27324c);
    seatBack(k, root, 0, 1.72, -1.02, 1.0, .82);
  }
  // Padded edge around the hole.
  const rim = [], lip = [];
  const a0 = 2 * PI * (top - half) / cols, a1 = 2 * PI * (top + half) / cols;
  const n = k.level < 2 ? 5 : 2;
  for (let i = 0; i <= n; i++) rim.push(shell(well.front, a0 + (a1 - a0) * i / n, .015));
  for (let i = 1; i < n; i++) rim.push(shell(well.front + (well.back - well.front) * i / n, a1, .015));
  for (let i = 0; i <= n; i++) rim.push(shell(well.back, a1 + (a0 - a1) * i / n, .015));
  for (let i = 1; i < n; i++) rim.push(shell(well.back + (well.front - well.back) * i / n, a0, .015));
  k.tube(root, leather, .075, rim, true);

  // Headrest fairing behind the pilot.
  k.skin(root, k.seg(16), k.level < 2 ? 8 : 3, (u, v) => {
    const a = PI * 2 * u, z = -1.3 - 1.5 * v, r = .34 * sqrt(max(0, 1 - (v * 1.0) ** 2)) + .0;
    const [, , h, y] = along(hull, z);
    return [r * cos(a), y + h - .1 + (r * .95 + .06 * (1 - v)) * sin(a), z];
  }, () => red);
  k.ball(root, red, 0, 2.47, -1.3, .345, .33, .12);
  k.ball(root, leather, 0, 2.55, -1.22, .25, .2, .13);

  // Dash and a low windscreen that leaves the pilot's face free.
  if (k.level < 2) {
    k.box(root, ink, 0, 2.3, .34, 1.05, .36, .1, .05);
    for (const [x, c] of [[-.3, cream], [0, sun], [.3, cream]]) {
      k.cyl(root, steel, x, 2.34, .285, .115, .03, "z");
      k.cyl(root, c, x, 2.34, .268, .092, .02, "z");
      k.box(root, ink, x, 2.37, .255, .02, .08, .012);
    }
    yoke(k, root, 2.4, .13);
  }
  const screen = new T.Group();
  screen.position.set(0, 2.56, .5);
  screen.rotation.x = -.5;
  root.add(screen);
  const bow = (r, y = 0) => Array.from({ length: 9 }, (_, i) => {
    const a = i * PI / 8;
    return [r * cos(a), y + r * .62 * sin(a), .14 * sin(a) - .14];
  });
  k.skin(screen, k.level < 2 ? 8 : 4, 2, (u, v) => {
    const a = PI * u, r = .53 * v;
    return [r * cos(a), r * .62 * sin(a), .14 * sin(a) * v - .14 * v];
  }, (i, j) => j ? glass[3] : glass[2], { closed: false });
  k.skin(screen, k.level < 2 ? 8 : 4, 2, (u, v) => {
    const a = PI * u, r = .53 * v;
    return [r * cos(a), r * .62 * sin(a), .14 * sin(a) * v - .14 * v - .02];
  }, () => glass[3], { closed: false, inside: true });
  k.tube(screen, cream, .035, bow(.54));

  // Radial engine in a checkered cowl.
  const cowl = [[1.6, .885], [1.7, .97], [1.9, 1.0], [2.12, .985], [2.26, .93], [2.33, .84], [2.3, .76], [2.1, .72]];
  const around = k.level < 2 ? 32 : 12;
  k.skin(root, around, cowl.length - 1, (u, v) => {
    const [z, r] = cowl[round(v * (cowl.length - 1))];
    return [r * cos(2 * PI * u), 1.72 + r * sin(2 * PI * u), z];
  }, (i, j) => j > 4 ? ink : j === 3 || j === 4 ? sun : j === 0 ? navy :
    k.level < 2 ? ((i >> 1) + j) % 2 ? cream : navy : i % 2 ? cream : navy);
  k.cyl(root, 0x222b41, 0, 1.72, 2.06, .78, .06, "z");
  if (k.level < 2) for (let i = 0; i < 7; i++) {
    const c = new T.Group();
    c.position.set(0, 1.72, 2.13);
    c.rotation.z = i * 2 * PI / 7;
    root.add(c);
    k.cyl(c, steel, 0, .5, 0, .13, .42);
    for (let j = 0; j < 4; j++) k.cyl(c, iron, 0, .36 + j * .095, 0, .165, .035);
    k.rod(c, 0xd98c3a, [.15, .18, .06], [.15, .66, .06], .022);
  }
  k.ball(root, iron, 0, 1.72, 2.12, .28, .28, .22);

  // Exhaust stubs under the cowl. The coloured smoke starts here.
  for (const s of sides) {
    k.rod(root, 0xd98c3a, [s * .68, 1.05, 1.6], [s * .8, .92, 1.02], .085);
    k.cyl(root, ink, s * .805, .915, 1.0, .06, .06, "z");
  }

  wing(k, root, { span: 8.2, chord: 1.56, y: 3.86, z: 1.08, thick: .2, dihedral: .02 });
  wing(k, root, { span: 7.0, chord: 1.4, y: 1.24, z: .72, thick: .19, dihedral: .055 });
  for (const s of sides) {
    // N struts out at the tips and shorter ones over the nose.
    const x = s * 2.75, low = 1.39 + .02, high = 3.88;
    k.rod(root, cream, [x, low, .36], [x * 1.03, high, .7], .045, .085);
    k.rod(root, cream, [x, low, 1.1], [x * 1.03, high, 1.48], .045, .085);
    k.rod(root, cream, [x, low, 1.1], [x * 1.03, high, .7], .035, .05);
    k.rod(root, cream, [s * .6, 2.4, .62], [s * .78, 3.84, .68], .045, .08);
    k.rod(root, cream, [s * .6, 2.42, 1.3], [s * .78, 3.84, 1.5], .045, .08);
    if (k.level < 2) {
      for (const z of [.55, 1.25]) {
        k.rod(root, steel, [s * .8, 1.62, z], [s * 2.8, 3.84, z + .2], .014);
        k.rod(root, steel, [s * .8, 3.8, z + .2], [s * 2.72, 1.42, z - .1], .014);
      }
    }
    decal(k, root, .42, s * .5, (u, v) => flank(hull, s, -1.92 + u, 1.78 + v), s > 0);

    // Landing gear with fat tyres.
    k.rod(root, navy, [s * .56, 1.1, 1.3], [s * 1.02, .5, 1.02], .055, .1);
    k.rod(root, navy, [s * .56, 1.02, .5], [s * 1.02, .5, .98], .055, .1);
    k.skin(root, k.seg(16), k.level < 2 ? 8 : 4, (u, v) => {
      const a = PI * v, b = 2 * PI * u;
      return [s * 1.12 + .235 * sin(a) * cos(b), .68 + .33 * sin(a) * sin(b) + .05 * cos(a), 1.0 - .62 * cos(a)];
    }, (i, j) => sin(2 * PI * (i + .5) / k.seg(16)) < -.55 ? null : j < (k.level < 2 ? 2 : 1) ? cream : red);
  }
  k.rod(root, navy, [-1.1, .46, 1], [1.1, .46, 1], .05);

  // Tail plane, fin and tail wheel.
  const stab = Array.from({ length: 15 }, (_, i) => { const a = i * PI / 14; return [1.46 * cos(a), .62 * sin(a) ** .8]; });
  const tail = k.plate(root, sun, stab, .1, 0, 2.06, -3.42, .03);
  tail.rotation.x = PI / 2;
  const fin = [[0, .1], [.0, 1.12], [-.02, 1.2], [.1, 1.2], [.3, 1.02], [.52, .6], [.95, .18], [1.0, .1]];
  k.plate(root, red, fin, .11, 0, 2.03, -3.42, .03).rotation.y = -PI / 2;
  k.rod(root, navy, [0, 1.72, -3.12], [0, 1.02, -3.36], .05, .08);
  k.ring(root, rubber, 0, .9, -3.38, .11, .055).rotation.y = PI / 2;
  k.cyl(root, sun, 0, .9, -3.38, .08, .1, "x");
  for (const s of sides) if (k.level < 2) k.rod(root, steel, [s * 1.0, 2.06, -3.3], [0, 2.9, -3.44], .012);

  // Moving parts. Hinges run along X or Y through the joint.
  const rudder = joint(root, "rudder", 0, 2.03, -3.45);
  k.plate(rudder, sun, [[0, -.3], [0, 1.18], [-.1, 1.24], [-.32, 1.18], [-.5, .9], [-.56, .5], [-.5, .1], [-.24, -.2]], .1, 0, 0, 0, .03).rotation.y = -PI / 2;
  badge(k, rudder, .04, .56, -.27, .2, 0, PI / 2);
  badge(k, rudder, -.04, .56, -.27, .2, 0, -PI / 2);
  const elevator = joint(root, "elevator", 0, 2.06, -3.45);
  for (const s of sides) {
    const flap = Array.from({ length: 10 }, (_, i) => { const a = i * PI / 18; return [s * (.12 + 1.32 * cos(a)), -.5 * sin(a) ** .8]; });
    k.plate(elevator, red, [[s * .12, 0], ...(s > 0 ? flap : flap)].slice(), .09, 0, 0, 0, .025).rotation.x = PI / 2;
  }
  for (const s of sides) {
    const a = joint(root, s < 0 ? "aileronR" : "aileronL", s * 2.62, 1.24 + .055 * 2.62 + .03, .72 - .5 * 1.4 + .27);
    k.box(a, red, 0, 0, -.16, 1.3, .075, .34, .03);
    if (k.level < 2) k.box(a, cream, 0, .042, -.17, 1.1, .02, .05, .008);
  }
  const wheels = joint(root, "wheels", 0, .46, 1);
  for (const s of sides) wheel(k, wheels, s * 1.12, 0, 0, .46, .27, sun);

  for (const s of sides) blaster(k, root, s * .36, 2.82, 1.15, 1.22);

  // The next paint balloon hangs under the belly.
  k.box(root, iron, 0, .86, .1, .2, .1, .5, .03);
  const balloon = joint(root, "balloon", 0, .57, .1);
  k.ball(balloon, TINT, 0, 0, 0, .27, .29, .27);
  k.cyl(balloon, TINT, 0, .3, 0, .07, .07, "y", .03);

  const prop = joint(root, "prop", 0, 1.72, 2.5);
  propeller(k, prop, 2, 1.36, .36, [wood, sun]);
  k.skin(prop, k.seg(24), k.level < 2 ? 7 : 3, (u, v) => {
    const a = v * PI / 2, r = .27 * cos(a);
    return [r * cos(2 * PI * u), r * sin(2 * PI * u), -.12 + .5 * sin(a)];
  }, (_, j) => j < (k.level < 2 ? 3 : 1) ? sun : red);
  k.cyl(prop, sun, 0, 0, -.13, .27, .03, "z");
  return root;
}

// ---- Gyrocopter ------------------------------------------------------------

const pod = [
  [-1.0, .1, .1, 1.3, 2], [-.94, .42, .42, 1.3, 2.2], [-.7, .68, .66, 1.3, 2.4], [-.1, .82, .74, 1.27, 2.4], [.55, .88, .8, 1.28, 2.3],
  [1.1, .87, .84, 1.36, 2.1], [1.5, .74, .74, 1.4, 2], [1.78, .5, .52, 1.4, 2], [1.92, .24, .26, 1.39, 2], [1.96, .02, .02, 1.38, 2],
];
const nook = { back: -.7, front: .82, half: 5 };

function gyrocopter(k) {
  const root = new T.Group();
  const cols = k.level < 2 ? 28 : 12, top = cols / 4;
  const rows = k.level < 2
    ? [-1, -.94, -.85, nook.back, -.4, -.1, .2, .5, nook.front, 1.1, 1.3, 1.5, 1.65, 1.78, 1.87, 1.92, 1.96]
    : [-1, -.94, nook.back, nook.front, 1.5, 1.8, 1.96];
  const half = k.level < 2 ? nook.half : 2;
  const shell = (z, a, grow = 0) => {
    const [, w, h, y, n] = along(pod, z);
    const lift = y + (h + grow) * power(sin(a), n);
    // Flat under the bubble, so the glass has a clean edge.
    return [(w + grow) * power(cos(a), n), z > nook.front + .01 ? min(lift, 1.6) : lift, z];
  };
  const up = i => min(abs(i + .5 - top), cols - abs(i + .5 - top));
  k.skin(root, cols, rows.length - 1, (u, v) => shell(rows[round(v * (rows.length - 1))], 2 * PI * u), (i, j) => {
    const z = rows[j];
    if (z >= nook.back && z < nook.front && up(i) < half) return null;
    const level = sin(2 * PI * (i + .5) / cols);
    if (level < -.55) return deep;
    if (k.level < 2 ? level < -.2 : level < 0) return cream;
    return teal;
  });
  if (k.level < 2) {
    k.skin(root, cols, 6, (u, v) => shell(nook.back - .04 + (nook.front - nook.back + .08) * v, 2 * PI * u, -.05),
      i => up(i) < half ? null : 0x33405e, { inside: true });
    for (const z of [nook.back - .03, nook.front + .05]) {
      const [, w, h, y] = along(pod, z);
      k.cyl(root, 0x27324c, 0, y - .03, z, 1, .03, "z").scale.set(w - .07, 1, h - .07);
    }
    seatBack(k, root, 0, 1.4, -.56, 1.0, 1.0);
    yoke(k, root, 2.02, .66);
  }
  const rim = [], a0 = 2 * PI * (top - half) / cols, a1 = 2 * PI * (top + half) / cols, n = k.level < 2 ? 5 : 2;
  for (let i = 1; i < n; i++) rim.push(shell(nook.front + (nook.back - nook.front) * i / n, a1, .015));
  for (let i = 0; i <= n; i++) rim.push(shell(nook.back, a1 + (a0 - a1) * i / n, .015));
  for (let i = 1; i < n; i++) rim.push(shell(nook.back + (nook.front - nook.back) * i / n, a0, .015));
  k.tube(root, orange, .07, [shell(nook.front, a1, .015), ...rim, shell(nook.front, a0, .015)]);

  // The bubble: one round pane in a cream frame, bright at the top.
  const pane = k.level < 2 ? 12 : 5, wide = k.level < 2 ? 24 : 8;
  const bubble = (a, b, grow = 0) => [(.88 + grow) * cos(b) * cos(a), 1.6 + (.84 + grow) * sin(b), .8 + (1.1 + grow) * cos(b) * sin(a)];
  k.skin(root, wide, pane, (u, v) => bubble(PI * (1 - u), PI * .5 * v), (i, j) => {
    const v = (j + .5) / pane;
    return glass[v < .14 ? 0 : v < .34 ? 1 : v < .66 ? 2 : 3];
  }, { closed: false, inside: true });
  k.skin(root, wide, pane, (u, v) => bubble(PI * (1 - u), PI * .5 * v, -.03), () => glass[2], { closed: false });
  const arch = b => Array.from({ length: 9 }, (_, i) => bubble(b, i * PI / 16, .01));
  k.tube(root, cream, .035, arch(PI / 2));
  k.tube(root, cream, .055, Array.from({ length: 13 }, (_, i) => bubble(i * PI / 12, 0, .0)));
  k.tube(root, cream, .05, [...Array.from({ length: 9 }, (_, i) => bubble(0, i * PI / 16, .01)),
    ...Array.from({ length: 8 }, (_, i) => bubble(PI, (7 - i) * PI / 16, .01))]);
  if (k.level < 2) for (const [a, b, w] of [[1.15, .72, .2], [1.0, .95, .1]]) {
    const p = bubble(PI - a, b, .012);
    const shine = k.ball(root, cream, ...p, w, .05, .03);
    shine.rotation.set(-.7, .35, .4);
  }
  k.ball(root, sun, 0, 1.32, 1.9, .15, .15, .12);
  k.ball(root, cream, 0, 1.32, 1.96, .11, .11, .1);
  for (const s of sides) decal(k, root, .42, s * .3, (u, v) => flank(pod, s, .1 + u, 1.36 + v), s > 0);

  // Frame: mast, keel and the tubes that hold the engine.
  const mast = [0, 4.42, -.86];
  for (const s of sides) {
    k.rod(root, cream, [s * .42, 1.2, -.86], [s * .1, mast[1], mast[2]], .065, .085);
    k.rod(root, cream, [s * .4, 1.45, -1.75], [s * .08, 3.9, -.92], .045);
    k.rod(root, orange, [s * .28, .82, -.8], [s * .5, 1.42, -3.5], .055);
    k.rod(root, orange, [s * .28, .82, -.8], [s * .46, 1.45, -1.78], .05);
  }
  k.rod(root, cream, [-.3, 2.62, -.86], [.3, 2.62, -.86], .045);
  k.cyl(root, ink, 0, mast[1] - .02, mast[2], .16, .34);
  k.cyl(root, sun, 0, mast[1] - .16, mast[2], .2, .08);

  // Flat-four engine with a pusher propeller.
  k.box(root, iron, 0, 1.75, -1.4, .56, .5, .6, .08);
  k.box(root, orange, 0, 2.04, -1.4, .44, .12, .5, .05);
  for (const s of sides) for (const z of [-1.55, -1.25]) {
    k.cyl(root, steel, s * .42, 1.77, z, .115, .36, "x");
    if (k.level < 2) for (let i = 0; i < 4; i++) k.cyl(root, iron, s * (.32 + i * .075), 1.77, z, .145, .03, "x");
    if (k.level < 2) k.rod(root, 0xd98c3a, [s * .5, 1.66, z], [s * .5, 1.3, z - .3], .05);
  }
  k.cyl(root, ink, 0, 1.75, -1.78, .1, .22, "z");
  k.cyl(root, sun, 0, 2.18, -1.4, .16, .2);

  // Tail: a wide plane, two outer fins and the big rudder in the middle.
  const y = 1.44, z = -3.55;
  k.box(root, cream, 0, y, z, 2.5, .09, .72, .035);
  k.box(root, orange, 0, y, z + .33, 2.5, .095, .12, .03);
  for (const s of sides) {
    k.plate(root, teal, [[-.42, -.34], [.3, -.34], [.44, -.1], [.36, .34], [.12, .66], [-.3, .74], [-.46, .5]], .1, s * 1.26, y, z, .03).rotation.y = -PI / 2;
    badge(k, root, s * 1.315, y + .14, z, .24, 0, s * PI / 2);
  }
  const rudder = joint(root, "rudder", 0, y, z - .12);
  k.plate(rudder, orange, [[.1, .06], [.12, .98], [-.04, 1.12], [-.4, 1.06], [-.56, .7], [-.54, .06]], .1, 0, 0, 0, .03).rotation.y = -PI / 2;
  for (const s of sides) badge(k, rudder, s * .055, .56, -.22, .22, 0, s * PI / 2);
  const elevator = joint(root, "elevator", 0, y, z - .36);
  for (const s of sides) k.box(elevator, teal, s * .68, 0, -.14, 1.0, .075, .3, .03);

  // Three wheels on springy legs, in round spats.
  const wheels = joint(root, "wheels", 0, .36, -.72);
  for (const s of sides) {
    wheel(k, wheels, s * 1.2, 0, 0, .36, .22, orange);
    k.rod(root, cream, [s * .5, 1.02, -.5], [s * 1.18, .42, -.72], .055, .1);
    k.skin(root, k.seg(16), k.level < 2 ? 8 : 4, (u, v) => {
      const a = PI * v, b = 2 * PI * u;
      return [s * 1.2 + .19 * sin(a) * cos(b), .54 + .26 * sin(a) * sin(b), -.74 - .5 * cos(a)];
    }, i => sin(2 * PI * (i + .5) / k.seg(16)) < -.55 ? null : teal);
  }
  const nose = joint(root, "nosewheel", 0, .3, .72);
  wheel(k, nose, 0, 0, 0, .3, .2, orange);
  for (const s of sides) k.rod(root, cream, [s * .16, .7, .82], [s * .15, .3, .72], .035);

  // The chin blaster turns and tips with the pilot's aim.
  k.cyl(root, ink, 0, .72, 1.42, .2, .16);
  const gun = joint(root, "gun", 0, .58, 1.42);
  k.ball(gun, orange, 0, 0, 0, .25);
  blaster(k, gun, 0, 0, .24, 1.0, 1.35);

  k.box(root, iron, 0, .72, -.95, .18, .1, .4, .03);
  const balloon = joint(root, "balloon", 0, .42, -1.0);
  k.ball(balloon, TINT, 0, 0, 0, .24, .26, .24);
  k.cyl(balloon, TINT, 0, .27, 0, .06, .06, "y", .03);

  const prop = joint(root, "prop", 0, 1.75, -1.94);
  propeller(k, prop, 3, .92, .27, [cream, orange], -1);
  k.ball(prop, sun, 0, 0, -.02, .15, .15, .2);

  const rotor = joint(root, "rotor", 0, 4.62, mast[2]);
  k.cyl(rotor, sun, 0, .05, 0, .2, .16, "y", .13);
  k.ball(rotor, orange, 0, .15, 0, .14);
  for (let b = 0; b < 3; b++) {
    const arm = new T.Group();
    arm.rotation.y = b * 2 * PI / 3;
    rotor.add(arm);
    k.rod(arm, iron, [0, .02, .1], [0, .04, .62], .05);
    // Blades droop a little toward coloured tips.
    const bands = k.level < 2 ? [.55, 1.2, 1.9, 2.6, 2.9, 3.2, 3.5, 3.72, 3.8] : [.55, 2.6, 2.9, 3.2, 3.5, 3.8];
    k.skin(arm, 6, bands.length - 1, (u, v) => {
      const r = bands[round(v * (bands.length - 1))], a = 2 * PI * u, end = r > 3.7 ? .6 : 1;
      return [.2 * end * cos(a), .06 - .008 * r * r + .035 * sin(a) + .02 * cos(a), r];
    }, (_, j) => bands[j] < 2.6 ? cream : bands[j] < 2.9 || bands[j] >= 3.2 ? orange : cream);
    k.ball(arm, orange, 0, .06 - .008 * 14.4, 3.8, .12, .035, .05);
  }
  return root;
}

// Where things are, in the frame of the model. Seat is the driver's origin,
// the same point as "rider" in a kart. Park tips the biplane on its tail
// wheel. Pivot is the height to roll and loop around.
export const aircraftPoints = [
  { seat: [0, 2.96, -.56], muzzles: [[-.36, 2.83, 2.4], [.36, 2.83, 2.4]], drop: [0, .5, .1],
    smoke: [[-.8, .92, .95], [.8, .92, .95]], scarf: 1.75, pivot: 1.9, wheel: [.46, 1], tail: [.735, -3.38], radius: 3.4, span: 8.2, height: 4.1, length: 7 },
  { seat: [0, 2.6, 0], muzzles: [[0, .58, 2.7]], gun: [0, .58, 1.42], drop: [0, .36, -1],
    smoke: [[-.5, 1.3, -1.8], [.5, 1.3, -1.8]], scarf: 1.05, pivot: 1.7, radius: 3, span: 7.6, height: 4.8, length: 7.2 },
];
export const aircraftPark = aircraftPoints.map(({ wheel, tail }) => {
  if (!wheel) return { pitch: 0, y: 0 };
  const pitch = -atan2(tail[0], wheel[1] - tail[1]);
  return { pitch, y: wheel[0] - (wheel[0] * cos(pitch) - wheel[1] * sin(pitch)) };
});

// The separate parts, named, as the desktop exporter wants them.
export function aircraftModel(kind, level = 0) {
  const root = (kind === GYROCOPTER ? gyrocopter : biplane)(kit(level));
  joint(root, "seat", ...aircraftPoints[kind].seat);
  return root;
}

// ---- Airfields and the parachute -------------------------------------------

export const fieldSize = [[9.6, 22], [10, 10]];

function airstrip(k) {
  const root = new T.Group(), [w, l] = fieldSize[0];
  const across = 8, down = k.level < 2 ? 22 : 11;
  const slab = (x, z, y = .07) => [x * w / 2, y, z * l / 2];
  // Mown in stripes, with a skirt that hides the gap on uneven ground.
  k.skin(root, across, down, (u, v) => slab(2 * u - 1, 1 - 2 * v), (i, j) =>
    (j >> (k.level < 2 ? 1 : 0)) % 2 ? 0x6fcf3e : 0x4fae34, { closed: false });
  for (const s of sides) {
    k.skin(root, 1, down, (u, v) => [s * (w / 2 + .35 * u), .07 - .6 * u, l / 2 - l * v], () => 0x3c8c2f, { closed: false, inside: s < 0 });
    k.skin(root, across, 1, (u, v) => [w * (u - .5), .07 - .6 * v, s * (l / 2 + .35 * v)], () => 0x3c8c2f, { closed: false, inside: s > 0 });
  }
  const mark = (x, z, a, b, c = cream) => k.box(root, c, x, .075, z, a, .03, b);
  for (let i = -4; i <= 4; i++) mark(0, i * 2.4 + .3, .22, 1.2);
  for (const s of sides) {
    for (let i = -3; i <= 3; i++) mark(s * (w / 2 - .5), i * 3, .2, 1.9);
    for (let i = 0; i < 4; i++) mark(s * (.8 + i * .85), -l / 2 + 1.5, .42, 1.7);
  }
  for (const s of sides) for (let i = 0; i < 4; i++) {
    // Corner flags in party colours.
    const z = -l / 2 + .5 + i * (l - 1) / 3, x = s * (w / 2 - .05);
    k.cyl(root, cream, x, .75, z, .045, 1.5);
    if (k.level < 2) k.ball(root, sun, x, 1.52, z, .08);
    k.plate(root, [red, sun, teal, orange][(i + (s > 0 ? 2 : 0)) % 4], [[0, .02], [.74, -.22], [0, -.48]], .045, x, 1.44, z, .01).rotation.y = PI / 2 + s * .25;
  }
  const px = -w / 2 + .5, pz = -l / 2 + 3.4;
  k.cyl(root, cream, px, 2.3, pz, .085, 4.6, "y", .055);
  for (let i = 0; i < 3; i++) k.cyl(root, red, px, .75 + i * 1.3, pz, .1, .42);
  k.cyl(root, iron, px, .12, pz, .3, .16);
  k.ball(root, sun, px, 4.66, pz, .12);
  const sock = joint(root, "sock", px, 4.36, pz);
  k.ring(sock, iron, 0, 0, .16, .34, .035);
  const bands = k.level < 2 ? 10 : 5;
  k.skin(sock, k.seg(18), bands, (u, v) => {
    const r = .35 - .17 * v, a = 2 * PI * u;
    return [r * cos(a), r * sin(a) - .35 * v * v, .16 + 2.2 * v];
  }, (_, j) => (k.level < 2 ? j >> 1 : j) % 2 ? cream : orange);
  k.skin(sock, k.seg(18), 2, (u, v) => {
    const r = .33 - .17 * v, a = 2 * PI * u;
    return [r * cos(a), r * sin(a) - .35 * v * v, .16 + 2.2 * v];
  }, () => 0xb94a10, { inside: true });
  return root;
}

const lamp = new T.MeshBasicMaterial({ color: 0xffe27a });
function helipad(k) {
  const root = new T.Group(), n = k.level < 2 ? 48 : 20;
  const rings = [[4.75, -.45], [4.72, .1], [4.62, .14], [4.1, .14], [3.75, .14], [2.55, .14], [2.3, .14], [0, .14]];
  k.skin(root, n, rings.length - 1, (u, v) => {
    const [r, y] = rings[round(v * (rings.length - 1))], a = -2 * PI * u;
    return [r * cos(a), y, r * sin(a)];
  }, (i, j) => [ink, cream, orange, cream, deep, cream, navy][j] === cream && j === 1 ? (i >> 1) % 2 ? cream : orange : [ink, cream, orange, cream, deep, cream, navy][j]);
  // A three-blade rotor painted in the middle.
  for (let i = 0; i < 3; i++) {
    const g = new T.Group();
    g.rotation.y = i * 2 * PI / 3;
    root.add(g);
    k.box(g, sun, 0, .147, 1.12, .46, .02, 1.7);
  }
  k.cyl(root, sun, 0, .147, 0, .46, .02);
  const bulbs = k.level < 2 ? 12 : 6;
  for (let i = 0; i < bulbs; i++) {
    const a = (i + .5) * 2 * PI / bulbs, x = 4.36 * cos(a), z = 4.36 * sin(a);
    k.cyl(root, ink, x, .17, z, .15, .08);
    const bulb = k.ball(root, sun, x, .24, z, .12, .13, .12);
    bulb.material = lamp;
  }
  for (const s of sides) {
    // Two little flags mark the way in from the road.
    k.cyl(root, cream, s * 1.7, .85, -4.4, .045, 1.5);
    k.plate(root, s < 0 ? orange : teal, [[0, .02], [.74, -.22], [0, -.48]], .045, s * 1.7, 1.56, -4.4, .01).rotation.y = PI / 2 + s * .25;
  }
  return root;
}
export const airfieldModel = (kind, level = 0) => (kind === GYROCOPTER ? helipad : airstrip)(kit(level));

// Hangs from the pilot's shoulders. The origin is the pilot's own origin.
export function parachuteModel(level = 0) {
  const k = kit(level), root = new T.Group();
  const canopy = joint(root, "canopy", 0, .1, 0);
  const gores = 12, per = level < 2 ? 4 : 1, down = level < 2 ? 9 : 4;
  const dome = (u, v, grow = 0) => {
    const a = 2 * PI * u, b = PI * .5 * (.06 + .94 * v);
    // The cloth bellies out between the lines.
    const belly = 1 + .055 * v * abs(sin(a * gores / 2)), r = (2.35 + grow) * sin(b) * belly;
    return [r * cos(a), 2.7 + (1.5 + grow) * cos(b) - .12 * v * v * abs(sin(a * gores / 2)), r * sin(a)];
  };
  for (const inside of [false, true])
    k.skin(canopy, gores * per, down, (u, v) => dome(u, v, inside ? -.03 : 0),
      (i, j) => Math.floor(i / per) % 2 ? cream : TINT, { inside: !inside });
  for (let i = 0; i < gores; i++) {
    const p = dome(i / gores, 1);
    k.rod(canopy, cream, [p[0], p[1], p[2]], [.6 * sign(p[0]) || .6, -.42, 0], level < 2 ? .016 : .03);
  }
  for (const s of sides) k.box(canopy, ink, s * .58, -.5, 0, .1, .2, .3, .03);
  return root;
}

// ---- Baked for the race ----------------------------------------------------

const enamel = new T.MeshStandardMaterial({ vertexColors: true, roughness: .5 });

// One mesh per joint. Vertices in the pilot's colour are remembered, so a new
// pilot only rewrites part of the colour buffer.
function bake(source, only = null) {
  const root = new T.Group(), parts = {}, tints = [];
  source.updateMatrixWorld(true);
  const bins = new Map([[root, []]]);
  (function visit(o, node, base) {
    if (o.name && o !== source && (!only || only.includes(o.name))) {
      node = joint(root, o.name);
      node.position.setFromMatrixPosition(o.matrixWorld);
      parts[o.name] = node;
      bins.set(node, []);
      base = node.position;
    }
    if (o.isMesh && o.visible) {
      const geo = o.geometry.index ? o.geometry.clone() : o.geometry.clone().setIndex(Array.from({ length: o.geometry.attributes.position.count }, (_, i) => i));
      geo.applyMatrix4(o.matrixWorld).translate(-base.x, -base.y, -base.z);
      geo.deleteAttribute("uv");
      geo.clearGroups();
      const n = geo.attributes.position.count, colors = new Float32Array(n * 3), { r, g, b } = o.material.color;
      for (let i = 0; i < n; i++) colors.set([r, g, b], i * 3);
      geo.setAttribute("color", new T.BufferAttribute(colors, 3));
      bins.get(node).push({ geo, tint: o.material.name === "tint", lit: !only && o.material === lamp });
    }
    for (const c of o.children) visit(c, node, base);
  })(source, root, new T.Vector3());
  for (const [node, list] of bins) for (const lit of [false, true]) {
    const chosen = list.filter(p => p.lit === lit);
    if (!chosen.length) continue;
    // Tinted pieces last, as one run of vertices.
    chosen.sort((a, b) => a.tint - b.tint);
    const mesh = new T.Mesh(mergeGeometries(chosen.map(p => p.geo)), lit ? lamp : enamel);
    let first = 0;
    for (const p of chosen) if (!p.tint) first += p.geo.attributes.position.count;
    if (first < mesh.geometry.attributes.position.count) tints.push([mesh.geometry.attributes.color, first]);
    node.add(mesh);
  }
  const shade = new T.Color();
  return { root, parts, tint(color = TINT) {
    shade.setHex(color);
    for (const [colors, first] of tints) {
      for (let i = first; i < colors.count; i++) colors.setXYZ(i, shade.r, shade.g, shade.b);
      colors.needsUpdate = true;
    }
  } };
}

const far = 60, near = 52;
// A soft disc for the turning propeller: clear in the middle, a bright edge.
function blur(radius, flat, edge) {
  const geo = new T.RingGeometry(radius * .12, radius, 40, 8);
  if (flat) geo.rotateX(-PI / 2);
  const p = geo.attributes.position, colors = new Float32Array(p.count * 4), rim = new T.Color(edge), body = new T.Color(cream), c = new T.Color();
  for (let i = 0; i < p.count; i++) {
    const r = hypot(p.getX(i), p.getY(i), p.getZ(i)) / radius;
    c.copy(r > .85 ? rim : body);
    colors.set([c.r, c.g, c.b, r > .85 ? .3 : .08 + .1 * r], i * 4);
  }
  geo.setAttribute("color", new T.BufferAttribute(colors, 4));
  geo.deleteAttribute("uv");
  // A material each, because every aircraft turns at its own pace.
  const m = new T.Mesh(geo, new T.MeshBasicMaterial({ vertexColors: true, transparent: true, depthWrite: false, side: T.DoubleSide }));
  m.visible = false;
  m.renderOrder = 2;
  return m;
}

// The race model. Put a kart's rider, head, arms and legs in "seat" with
// seatPilot, then call pose every frame. show picks the detail level from the
// distance to the closest camera and costs two draws beyond sixty metres.
export function aircraftRig(kind, light = false) {
  const root = new T.Group();
  root.name = aircraftNames[kind];
  const close = bake(aircraftModel(kind, light ? 1 : 0)), away = bake(aircraftModel(kind, 2), ["rotor"]);
  const points = aircraftPoints[kind], { parts } = close, { seat } = parts;
  root.add(close.root, away.root, seat);
  away.root.visible = false;
  const discs = kind === BIPLANE ? [[parts.prop, blur(1.38, false, sun)]]
    : [[parts.prop, blur(.94, false, orange)], [parts.rotor, blur(3.82, true, orange)]];
  for (const [node, disc] of discs) {
    disc.position.copy(node.position);
    if (node === parts.rotor) disc.position.y += .02;
    root.add(disc);
  }
  let shown = false, turning = 0;
  // Far away the blades alone are enough.
  const smear = () => {
    for (const [, disc] of discs) {
      disc.visible = turning > .25 && !shown;
      disc.material.opacity = min(1, turning * 1.2);
    }
  };
  return {
    // Everything that can catch paint, for aircraftCoat.
    skins: [...close.root.children, ...away.root.children],
    root, kind, seat, parts, points, park: aircraftPark[kind],
    muzzles: points.muzzles.map(p => new T.Vector3(...p)),
    drop: new T.Vector3(...points.drop), smoke: points.smoke.map(p => new T.Vector3(...p)),
    tint(color) { close.tint(color); away.tint(color); },
    show(distance) {
      shown = distance > (shown ? near : far);
      close.root.visible = !shown;
      away.root.visible = shown;
      smear();
    },
    get distant() { return shown; },
    // Spin and roll are angles in radians. Pace runs from 0 (blades you can
    // count) to 1 (a blur). Stick x is right, y is climb, both -1 to 1.
    pose({ spin = 0, rotor = spin * .45, roll = 0, pace = 0, x = 0, y = 0, yaw = 0, pitch = 0, loaded = true } = {}) {
      parts.prop.rotation.z = spin;
      if (parts.rotor) {
        parts.rotor.rotation.set(-.05 * y - .03 * pace, rotor, .05 * x, "ZXY");
        away.parts.rotor.rotation.copy(parts.rotor.rotation);
        discs[1][1].rotation.set(-.05 * y - .03 * pace, 0, .05 * x);
      }
      parts.wheels.rotation.x = roll;
      if (parts.nosewheel) parts.nosewheel.rotation.x = roll * 1.2;
      parts.rudder.rotation.y = .42 * x;
      parts.elevator.rotation.x = .38 * y;
      if (parts.aileronL) {
        parts.aileronL.rotation.x = -.42 * x;
        parts.aileronR.rotation.x = .42 * x;
      }
      if (parts.gun) parts.gun.rotation.set(-pitch, -yaw, 0, "YXZ");
      parts.balloon.visible = loaded;
      turning = pace;
      smear();
    },
    // Where a shot leaves the turning chin blaster, in the model's frame.
    muzzle(i, out = new T.Vector3()) {
      const m = points.muzzles[i % points.muzzles.length];
      if (!parts.gun) return out.fromArray(m);
      out.set(m[0] - points.gun[0], m[1] - points.gun[1], m[2] - points.gun[2]);
      return out.applyEuler(parts.gun.rotation).add(parts.gun.position);
    },
    dispose() {
      root.traverse(o => { if (o.isMesh && o.geometry) o.geometry.dispose(); });
      for (const [, disc] of discs) disc.material.dispose();
    },
  };
}

export function airfieldRig(kind, light = false, ground = null) {
  const root = new T.Group();
  const close = bake(airfieldModel(kind, light ? 1 : 0)), away = bake(airfieldModel(kind, 2), []);
  // Lay the grass or the pad on the real ground. Ground takes the local x and
  // z and returns the height above the middle of the spot.
  if (ground) for (const set of [close, away]) set.root.traverse(o => {
    if (!o.isMesh) return;
    const p = o.geometry.attributes.position, at = o.parent === set.root ? { x: 0, z: 0 } : o.parent.position;
    if (o.parent.name === "sock") return;
    for (let i = 0; i < p.count; i++) p.setY(i, p.getY(i) + ground(p.getX(i) + at.x, p.getZ(i) + at.z));
    o.geometry.computeBoundingSphere();
  });
  const { sock } = close.parts;
  if (ground && sock) sock.position.y += ground(sock.position.x, sock.position.z);
  root.add(close.root, away.root);
  away.root.visible = false;
  let shown = false;
  return {
    root,
    show(distance) {
      shown = distance > (shown ? near : far);
      close.root.visible = !shown;
      away.root.visible = shown;
    },
    // A light breeze. Heading turns the sock with the wind, in the local frame.
    pose(time, heading = .5) {
      if (sock) sock.rotation.set(.16 + .06 * sin(time * 2.1), heading + .16 * sin(time * .9), 0, "YXZ");
    },
    dispose() { root.traverse(o => { if (o.isMesh) o.geometry.dispose(); }); },
  };
}

export function parachuteRig(light = false) {
  const { root, parts, tint } = bake(parachuteModel(light ? 1 : 0));
  return {
    root, tint,
    // Open runs from 0 (in the pack) to 1. Sway tilts the whole canopy.
    pose(open, swayX = 0, swayZ = 0) {
      const pop = open < 1 ? sin(open * PI * .5) * (1 + .22 * sin(open * PI)) : 1;
      root.visible = open > .01;
      parts.canopy.scale.set(.12 + .88 * pop, min(1.12, .3 + .8 * open - .1 * open * open), .12 + .88 * pop);
      parts.canopy.rotation.set(swayX, 0, swayZ);
    },
    dispose() { root.traverse(o => { if (o.isMesh) o.geometry.dispose(); }); },
  };
}

// A scarf in the pilot's colour: a ring round the neck and one ribbon that
// streams behind. Belongs in the seat, moves with wave.
export function scarfRig(light = false, length = 1.75) {
  const root = new T.Group(), paint = new T.MeshStandardMaterial({ roughness: .7, side: T.DoubleSide });
  const loop = new T.Mesh(new T.TorusGeometry(.36, .115, light ? 6 : 10, light ? 16 : 28), paint);
  loop.rotation.x = PI / 2 + .16;
  loop.position.set(0, -.41, .03);
  loop.scale.z = 1.25;
  const rows = light ? 8 : 14, geo = new T.PlaneGeometry(1, 1, 2, rows), tail = new T.Mesh(geo, paint);
  tail.frustumCulled = false;
  root.add(loop, tail);
  const p = geo.attributes.position;
  return {
    root,
    tint(color) { paint.color.setHex(color); },
    // Speed 0 hangs down the back, 1 stands straight out behind.
    wave(time, speed = 1, lean = 0) {
      // In flight it lifts over the headrest before it streams back.
      const droop = (1 - speed) * 1.25 - .1 * speed;
      let y = -.3 + .06 * speed, z = -.34, x = .1;
      for (let j = 0; j <= rows; j++) {
        const t = j / rows, flap = t * (.16 + .1 * speed);
        const a = time * (5 + 9 * speed) - t * 7;
        for (let i = 0; i < 3; i++) {
          const k = j * 3 + i, side = i - 1;
          p.setXYZ(k, x + side * (.15 + .05 * t) + flap * sin(a * .7 + .5), y + flap * sin(a) + side * .05 * sin(a * .7), z + .03 * side);
        }
        const step = length / rows, sag = droop * (1 - .25 * t) - .55 * speed * max(0, 1 - t * 3);
        y -= step * sin(sag);
        z -= step * cos(sag);
        x += step * lean;
      }
      p.needsUpdate = true;
      geo.computeVertexNormals();
    },
    dispose() { loop.geometry.dispose(); geo.dispose(); paint.dispose(); },
  };
}

// Sit a kart driver in the seat. Rider, head, arms and legs keep the offsets
// they have in a kart, so hands land on the yoke.
export function seatPilot(rig, { rider, head, arms, legs = [], neckOffset }) {
  const { seat } = rig;
  seat.add(rider, head, ...arms);
  rider.position.set(0, 0, 0);
  rider.rotation.set(0, 0, 0);
  head.position.copy(neckOffset);
  for (const arm of arms) {
    arm.position.y = -.56;
    arm.position.z = .02;
    arm.scale.z = 1;
    arm.rotation.set(0, 0, 0);
  }
  for (const leg of legs) leg.visible = false;
}

// And back into the driver's own group, before fitKart puts them in a kart or
// on their feet. A racer needs r.fitted = null for that.
export function unseatPilot(m, { rider, head, arms, legs = [] }) {
  m.add(rider, head, ...arms, ...legs);
  for (const arm of arms) arm.rotation.order = "XYZ";
}

// Hands follow the yoke and the head looks into the turn. X is right, y is
// climb, cheer from 0 to 1 throws one arm up.
export function pilotPose({ head, arms, neckOffset }, time, x = 0, y = 0, cheer = 0) {
  for (const arm of arms) {
    const s = arm.side, up = s > 0 ? cheer : 0;
    arm.rotation.set(.2 * s * x + .1 * y - 1.25 * up, .25 * up * sin(time * 9), 0, "XYZ");
    arm.scale.z = 1 + .3 * up;
  }
  head.position.copy(neckOffset);
  head.position.y += .02 * sin(time * 7) + .06 * cheer;
  head.rotation.set(-.24 * y - .12 * cheer + .03 * sin(time * 5), -.45 * x + .06 * sin(time * 1.7), .16 * x);
}

// Under the parachute: both hands on the lines, legs dangling. The parts keep
// their places on foot, the parachute goes where the rider is.
export function hangPose({ head, arms, legs }, time) {
  for (const arm of arms) {
    const s = arm.side;
    arm.scale.z = 1.15;
    arm.rotation.set(-1.32 + .07 * sin(time * 2.3 + s), s * .3, 0, "YXZ");
  }
  for (const leg of legs) {
    leg.visible = true;
    leg.rotation.set(-.42 + .3 * sin(time * 3.1 + leg.side * 1.4), 0, 0);
    leg.shin.rotation.x = .3 + .3 * sin(time * 2.7 + leg.side);
  }
  head.rotation.set(.2 + .06 * sin(time * 2), .25 * sin(time * .8), 0);
}
