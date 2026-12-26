// Craft shared by the forest and garden circuits. Everything that repeats is
// baked once into a single vertex-coloured prototype, so a wood of a thousand
// trees or a stand of a thousand fans costs one instanced batch per cell.
import * as T from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";
import { group, box, ball, cyl, foliage, luminous } from "./scenery-parts.js";
import { beam } from "./landmark-parts.js";
import { bead, place } from "./gp-kit.js";

// Knobs, lamps and faces do not need the full sphere.
export const bulb = (a, c, x, y, z, r, h = r, d = r) => place(a, c, bead, x, y, z, r, h, d);
export const tau = Math.PI * 2, both = [-1, 1];
export const white = 0xfffaf0, ink = 0x1d2435, steel = 0x8e9cab, bark = 0x59402f;
export const red = 0xe23a35, gold = 0xffc12e, blue = 0x2f6fd0, mint = 0x35bfa0;
export const pink = 0xff8fb5, violet = 0x8b62d6, orange = 0xff8a33, lime = 0x8fcf48;
export const party = [red, gold, blue, white, mint, pink, orange, violet, lime];
export const pick = (list, i) => list[((i % list.length) + list.length) % list.length];
// A repeatable scatter, stable between the browser and the native export.
export const chance = n => {
  const t = Math.sin(n * 127.1 + 311.7) * 43758.5453;
  return t - Math.floor(t);
};

const primitives = new Map();
function primitive(shape, sides) {
  const key = shape + sides;
  if (primitives.has(key)) return primitives.get(key);
  const g = shape === "box" ? new T.BoxGeometry()
    : shape === "ball" ? new T.SphereGeometry(1, sides, Math.max(4, Math.round(sides * .7)))
    : shape === "spire" ? new T.CylinderGeometry(.02, 1, 1, 4, 1, false, Math.PI / 4)
    : new T.CylinderGeometry(+shape.slice(4), 1, 1, sides);
  g.deleteAttribute("uv");
  primitives.set(key, g);
  return g;
}

// Flatten a small model into one mesh. White cloth takes the instance's own
// colour, while the darker poles and trims stay close to their paint.
export function bake(build, sides = 8, shade = .3) {
  const root = group(), parts = [];
  build(root);
  root.updateMatrixWorld(true);
  const paint = new T.Color();
  let low = Infinity, high = -Infinity;
  root.traverse(o => {
    let g;
    const mesh = o.isMesh ? o.geometry : o.userData.prototype;
    if (mesh) {
      g = mesh.clone();
      g.deleteAttribute("uv");
    } else if (o.userData.shape) g = primitive(o.userData.shape, sides).clone();
    else return;
    g.applyMatrix4(o.matrixWorld);
    paint.set(o.isMesh ? o.material.color : o.userData.paint);
    if (!g.attributes.color) {
      const n = g.attributes.position.count, rgb = new Float32Array(n * 3);
      for (let i = 0; i < n; i++) paint.toArray(rgb, i * 3);
      g.setAttribute("color", new T.BufferAttribute(rgb, 3));
    } else if (!o.isMesh) {
      const { color: c } = g.attributes;
      for (let i = 0; i < c.count; i++) c.setXYZ(i, c.getX(i) * paint.r, c.getY(i) * paint.g, c.getZ(i) * paint.b);
    }
    g.computeBoundingBox();
    low = Math.min(low, g.boundingBox.min.y);
    high = Math.max(high, g.boundingBox.max.y);
    parts.push(g);
  });
  const merged = mergeGeometries(parts);
  const { position: p, color: c } = merged.attributes;
  for (let i = 0; i < p.count; i++) {
    const t = 1 - shade * (1 - (p.getY(i) - low) / (high - low || 1));
    c.setXYZ(i, c.getX(i) * t, c.getY(i) * t, c.getZ(i) * t);
  }
  return merged;
}
const stock = new Map();
export function prop(a, name, build, x = 0, y = 0, z = 0, size = 1, turn = 0, tint = 0xffffff, sides, shade) {
  if (!stock.has(name)) stock.set(name, bake(build, sides, shade));
  const [w, h, d] = Array.isArray(size) ? size : [size, size, size];
  const o = foliage(a, tint, stock.get(name), x, y, z, w, h, d);
  o.rotation.y = turn;
  return o;
}

// Ragged skirts of needles. Alternate points droop below the branch line.
function skirt(rows, sides, spin) {
  const xyz = [], rgb = [], index = [], tint = new T.Color();
  for (const [j, [y, r, color]] of rows.entries())
    for (let i = 0; i < sides; i++) {
      const t = tau * i / sides + spin, rag = i % 2 ? 1.12 : .82;
      xyz.push(Math.cos(t) * r * rag, y - (i % 2 ? r * .13 : -r * .06), Math.sin(t) * r * rag);
      tint.set(color).toArray(rgb, rgb.length);
      if (!j) continue;
      const a = (j - 1) * sides + i, b = (j - 1) * sides + (i + 1) % sides;
      index.push(a, a + sides, b);
      if (r > .05) index.push(b, a + sides, b + sides);
    }
  const g = new T.BufferGeometry();
  g.setAttribute("position", new T.Float32BufferAttribute(xyz, 3));
  g.setAttribute("color", new T.Float32BufferAttribute(rgb, 3));
  g.setIndex(index);
  g.computeVertexNormals();
  return new T.Mesh(g);
}
function conifer(a, x, z, h, r, tiers, sides, dark, light, trunk = true) {
  const g = group(a, x, 0, z);
  if (trunk) box(g, bark, 0, h * .11, 0, r * .17, h * .24, r * .17);
  for (let i = 0; i < tiers; i++) {
    const t = i / tiers, y = h * (.13 + .74 * t), w = r * (1 - .78 * t);
    const tip = [y + h * (i === tiers - 1 ? .17 : .28), .02, light];
    g.add(skirt(trunk ? [[y, w, dark], [y + h * .13, w * .55, light], tip] : [[y, w, dark], tip], sides, i * 1.7 + x));
  }
}
const spruceNear = a => conifer(a, 0, 0, 15, 3.5, 5, 9, 0x12382c, 0x47894c);
const spruceFar = a => {
  for (const [i, [x, z, h]] of [[-4.6, -2, 15], [.4, 2.6, 18], [4.4, -3.4, 16.4], [-1.3, -6, 13.6], [-5.2, 5, 16.2]].entries())
    conifer(a, x, z, h, 3.9, 3, 6, i % 2 ? 0x123229 : 0x173a2b, i % 2 ? 0x34704a : 0x417c4c, false);
};
export const spruce = (a, x, y, z, size, i) => prop(a, "spruce", spruceNear, x, y, z, size, i * 2.4, pick([0xffffff, 0xd8f4e2, 0xe9ffd9], i));
export const spruces = (a, x, y, z, size, i) => prop(a, "spruces", spruceFar, x, y, z, size, i * 1.9, pick([0xffffff, 0xcfeedd, 0xe4f7cf, 0xc5e4e0], i));

// A crown of soft lobes. The painted light always comes from above.
function lobes(a, list, low, high, sides = 8) {
  const shadow = new T.Color(low), sun = new T.Color(high), tint = new T.Color();
  const top = Math.max(...list.map(([, y, , , h]) => y + h)), base = Math.min(...list.map(([, y, , , h]) => y - h));
  for (const [k, [x, y, z, w, h]] of list.entries()) {
    const g = new T.SphereGeometry(1, sides, Math.max(4, sides - 3)), p = g.attributes.position;
    const rgb = new Float32Array(p.count * 3);
    for (let i = 0; i < p.count; i++) {
      const u = p.getX(i), v = p.getY(i), q = p.getZ(i);
      const lump = 1 + .13 * Math.cos(k * 2 + u * 6 - v * 9 + q * 5);
      p.setXYZ(i, x + u * w * lump, y + v * h * lump, z + q * w * lump);
      tint.copy(shadow).lerp(sun, T.MathUtils.clamp((p.getY(i) - base) / (top - base) * .8 + .2 * v + .12 * (lump - 1) / .13, 0, 1));
      tint.toArray(rgb, i * 3);
    }
    g.setAttribute("color", new T.BufferAttribute(rgb, 3));
    g.computeVertexNormals();
    a.add(new T.Mesh(g));
  }
}
const beechNear = a => {
  cyl(a, 0x77705f, 0, 3, 0, .5, 7, "y", .3);
  for (const s of both) beam(a, 0x77705f, 0, 4, 0, s * 2.3, 7.4, s * .8, .3);
  lobes(a, [[0, 8.4, 0, 3.4, 3], [2.5, 7.4, .9, 2.4, 2.2], [-2.4, 7.7, -.8, 2.5, 2.4], [.4, 7.1, -2.6, 2.3, 2],
    [-.6, 7.3, 2.6, 2.3, 2.1], [.2, 11, .1, 2.5, 2.3]], 0x2f5a2e, 0x9ccb5a, 7);
};
const beechFar = a => {
  for (const [x, z, h] of [[-4, -2, 0], [3.6, 1.7, 1.6], [-.6, 5, -.8]]) {
    box(a, 0x6a6455, x, 3, z, .7, 6, .7);
    const low = [x + 1.6, 6.4 + h, z - 1.8, 2.5, 2.1];
    lobes(a, [[x, 8 + h, z, 3.9, 3.7], ...h > 1 ? [] : [low]], 0x2b5429, 0x86b852, 6);
  }
};
export const beech = (a, x, y, z, size, i) => prop(a, "beech", beechNear, x, y, z, size, i * 2.1, pick([0xffffff, 0xe2f0cf, 0xf6ecb8, 0xcdeec8, 0xffffff], i));
export const beeches = (a, x, y, z, size, i) => prop(a, "beeches", beechFar, x, y, z, size, i * 1.3, pick([0xffffff, 0xd9efcb, 0xf0eabc], i));

const blossom = a => {
  cyl(a, 0x5b3d38, 0, 1.6, 0, .42, 3.6, "y", .28);
  for (const [x, z] of [[2.3, .6], [-2.2, .9], [.3, -2.4], [-.4, 2.3]]) beam(a, 0x5b3d38, 0, 2.7, 0, x, 5.2, z, .24);
  lobes(a, [[0, 6.6, 0, 2.7, 2], [2.8, 5.7, .8, 2.1, 1.5], [-2.7, 5.9, 1, 2.2, 1.6], [.5, 5.8, -2.8, 2.2, 1.5],
    [-.6, 5.5, 2.8, 2.1, 1.4], [3.9, 4.7, -1.2, 1.3, .9], [-3.8, 4.8, -1.1, 1.3, .9]], 0xe07a9d, 0xffeef3, 7);
};
const blossomFar = a => {
  box(a, 0x5b3d38, 0, 2, 0, .8, 4.4, .8);
  lobes(a, [[0, 6.4, 0, 3, 2.1], [2.7, 5.4, .8, 2.3, 1.6], [-2.6, 5.6, 1, 2.4, 1.7], [.2, 5.4, -2.8, 2.3, 1.6]], 0xe07a9d, 0xffeef3, 6);
};
export const cherry = (a, x, y, z, size, i) => prop(a, "cherry", blossom, x, y, z, size, i * 2.2, pick([0xffffff, 0xffe6ee, 0xffd3e0], i));
export const cherries = (a, x, y, z, size, i) => prop(a, "cherries", blossomFar, x, y, z, size, i * 2.2, pick([0xffffff, 0xffe6ee, 0xffd3e0], i));
const pads = a => {
  // Clipped garden pine with flat, layered cushions.
  beam(a, 0x5f4030, 0, 0, 0, .9, 3.4, .2, .5);
  beam(a, 0x5f4030, .9, 3.4, .2, -.4, 6.6, 0, .36);
  lobes(a, [[1.9, 3.5, .4, 2.1, .7], [-1.7, 4.7, -.4, 2, .7], [.9, 5.9, 1.1, 1.7, .62], [-.4, 7.1, 0, 1.6, .74]], 0x1d5138, 0x6fae5a, 9);
};
export const gardenPine = (a, x, y, z, size, i) => prop(a, "gardenPine", pads, x, y, z, size, i * 1.4);
const canes = a => {
  for (let i = 0; i < 10; i++) {
    const r = 2.9 * Math.sqrt(chance(i)), t = i * 2.4, x = r * Math.cos(t), z = r * Math.sin(t);
    const h = 9 + 5 * chance(i + 40), lean = .9 * Math.sin(i * 3);
    beam(a, i % 3 ? 0x7fae4c : 0xa9bf59, x, 0, z, x + lean, h, z + .4, .26);
    for (let k = 0; k < 2; k++) {
      const b = box(a, k ? 0x9fcb58 : 0x74b04a, x + lean * (.75 + k * .1) + .5 * Math.cos(i + k * 2), h * (.72 + .2 * k), z + .5 * Math.sin(i + k * 2), 2.6, .07, .9);
      b.rotation.set(.3 * Math.sin(i), i + k * 2, .5);
    }
  }
};
export const bamboo = (a, x, y, z, size, i) => prop(a, "bamboo", canes, x, y, z, size, i, 0xffffff, 5);
export const shrub = (a, x, y, z, size, i, tint = 0xffffff) => prop(a, "shrub", b =>
  lobes(b, [[0, .55, 0, 1.25, .85], [.9, .4, .5, .8, .6], [-.8, .45, -.4, .9, .65]], 0x2c5a30, 0x9ccb5c, 6), x, y, z, size, i * 2, tint);

export const azalea = (a, x, y, z, size, i, tint = 0xffffff) => prop(a, "azalea", b =>
  lobes(b, [[0, .5, 0, 1.2, .75], [.9, .4, .5, .8, .55], [-.8, .42, -.4, .9, .6]], 0xc8496f, 0xffc4d8, 6), x, y, z, size, i * 2, tint);

// Fans are drawn by the thousand, so each keeps only the faces that show.
// The crown of the head carries the hair or hat in its vertex colours.
function slab(xyz, rgb, index, color, x, y, z, w, h, d, lean = 0, sides = true) {
  const from = xyz.length / 3, tint = new T.Color(color);
  for (const [u, v, k, dark] of [[-1, -1, -1, .72], [1, -1, -1, .72], [1, 1, -1, 1], [-1, 1, -1, 1], [-1, -1, 1, .6], [1, -1, 1, .6], [1, 1, 1, .9], [-1, 1, 1, .9]]) {
    xyz.push(x + u * w / 2 + lean * v, y + v * h / 2, z + k * d / 2);
    rgb.push(tint.r * dark, tint.g * dark, tint.b * dark);
  }
  for (const [p, q, r, t] of [[0, 3, 2, 1], [3, 7, 6, 2], ...sides ? [[4, 7, 3, 0], [1, 2, 6, 5]] : []]) index.push(from + p, from + q, from + r, from + p, from + r, from + t);
}
function head(xyz, rgb, index, x, y, z, skin, hair) {
  const from = xyz.length / 3, face = new T.Color(skin), top = new T.Color(hair), r = .33;
  for (const [u, v, k, c] of [[0, -1, 0, face], [-1, 0, 0, face], [0, 0, -1, face], [1, 0, 0, face], [0, 0, 1, top],
    [-1, .12, 0, top], [0, .12, -1, top], [1, .12, 0, top], [0, 1.1, 0, top]]) {
    xyz.push(x + u * r, y + v * r, z + k * r);
    rgb.push(c.r, c.g, c.b);
  }
  for (const t of [[0, 1, 2], [0, 2, 3], [0, 3, 4], [0, 4, 1], [8, 6, 5], [8, 7, 6], [8, 4, 7], [8, 5, 4]]) index.push(...t.map(i => from + i));
}
// Ten cheerful fans along local X. Some stand, some wave and some carry
// flags. The front of the row looks towards local -Z. High rows are only
// ever seen from below and afar, so they keep fronts and tops alone.
function row(kind, far) {
  const xyz = [], rgb = [], index = [];
  for (let i = 0; i < 10; i++) {
    const n = i + kind * 17, x = (i - 4.5) * .92 + .16 * Math.sin(n * 3), up = chance(n) > .5 ? .3 : 0;
    const shirt = pick(party, Math.floor(chance(n + 5) * 31));
    const skin = pick([0xf6c49a, 0xa9683f, 0xfbd8b4, 0xd89a68], Math.floor(chance(n + 9) * 19));
    slab(xyz, rgb, index, shirt, x, .48 + up * .5, 0, far ? .7 : .58, .98 + up, .42, 0, !far);
    head(xyz, rgb, index, x, 1.25 + up, 0, skin, pick([ink, 0x6d442b, red, 0xf4d06a, blue], n));
    if (up && n % 3 && !far) for (const s of both) slab(xyz, rgb, index, n % 2 ? skin : shirt, x + s * .4, 1.25 + up, -.05, .16, .8, .16, s * .1);
    if (n % 7 !== kind) continue;
    slab(xyz, rgb, index, white, x + .46, 1.8, -.1, .06, 1.9, .06, 0, !far);
    slab(xyz, rgb, index, pick(party, n), x + .96, 2.42, -.1, .94, .64, .05, 0, false);
  }
  const g = new T.BufferGeometry();
  g.setAttribute("position", new T.Float32BufferAttribute(xyz, 3));
  g.setAttribute("color", new T.Float32BufferAttribute(rgb, 3));
  g.setIndex(index);
  const flat = g.toNonIndexed();
  flat.computeVertexNormals();
  flat.setIndex(Array.from({ length: flat.attributes.position.count }, (_, i) => i));
  return flat;
}
const rows = [];
export function fans(a, x, y, z, i, w = 1, far = false) {
  const kind = Math.floor(chance(i * 1.7 + x * .13) * 4), k = kind + (far ? 4 : 0);
  return foliage(a, 0xffffff, rows[k] ??= row(kind, far), x + (chance(i + 9) - .5) * .6 * w, y, z, w * .97, 1, 1);
}
export const parasol = (a, x, y, z, size, tint) => prop(a, "parasol", b => {
  cyl(b, steel, 0, 1.2, 0, .05, 2.4);
  cyl(b, white, 0, 2.4, 0, 1.3, .62, "y", .06);
}, x, y, z, size, x, tint, 8, .1);

// A bay of tiered seating, front edge at local z = 0 and rising along +z.
export function stand(a, { w = 20, rows = 9, tint = blue, roof = 0, roofTint = white, seed = 0, lift = 1.3, full = .94, base = 0x9aa2ab }) {
  const pitch = 1.25, rise = .72, depth = rows * pitch;
  box(a, base, 0, lift / 2 - .6, depth / 2, w, lift + 1.2, depth);
  for (let j = 0; j < rows; j++) {
    const h = lift + j * rise;
    box(a, j % 2 ? tint : base, 0, h - rise / 2, (j + .5) * pitch + (depth - j * pitch) / 2 - pitch / 2, w, rise, depth - j * pitch);
    for (let k = 0, n = Math.round(w / 9.6); k < n; k++)
      if (chance(seed * 7 + j * 13 + k * 3) < full)
        fans(a, (k + .5) * w / n - w / 2, h, (j + .6) * pitch, seed * 31 + j * 7 + k, w / n / 9.4, j > 4);
  }
  for (let k = 0; k <= 2; k++) box(a, white, (k - 1) * (w / 2 - .2), lift + .5, -.05, .12, 1, .12);
  box(a, white, 0, lift + 1, -.05, w, .1, .1);
  box(a, tint, 0, lift * .5, -.12, w, lift * .8, .14);
  if (!roof) return;
  const top = lift + rows * rise + roof;
  for (const s of both) {
    box(a, steel, s * (w / 2 - .5), top / 2, depth + .3, .5, top, .5);
    beam(a, steel, s * (w / 2 - .5), top, depth + .3, s * (w / 2 - .5), top + 1.3, -.8, .34);
  }
  const lid = box(a, roofTint, 0, top + .85, depth / 2 - .4, w + .3, .34, depth + 2.6);
  lid.rotation.x = Math.atan2(1.3, depth + 1);
  box(a, tint, 0, top + 1.42, -1.6, w + .3, .8, .22);
}

export function flag(a, x, y, z, h, colors, turn = 0) {
  const g = group(a, x, y, z);
  g.rotation.y = turn;
  cyl(g, white, 0, h / 2, 0, .09, h);
  bulb(g, gold, 0, h, 0, .18);
  const w = h * .42, t = h * .27;
  for (const [i, c] of colors.entries())
    box(g, c, .1 + w * (i + .5) / colors.length, h - t / 2 - .2, .05 * Math.sin(i * 2), w / colors.length, t, .07);
  return g;
}

// Placement on the plan. The native road and verge are wider, so ask the
// route how far its own shoulder reaches instead of assuming a width.
export function site({ world, route, at, clear, kit }) {
  const wide = route.frame(0).pos.distanceTo(route.frame(0, 8.24).pos);
  const shift = wide - 8.24, kerb = shift > 1 ? 9.93 : 7.6;
  const line = [], plots = [], views = [], cells = new Map(), size = 40;
  const push = (p, d, side) => {
    line.push([p.x, p.z, d]);
    const key = Math.floor(p.x / size) + "/" + Math.floor(p.z / size);
    if (!cells.has(key)) cells.set(key, []);
    cells.get(key).push([p.x, p.z, d, side?.x ?? 0, side?.z ?? 0]);
  };
  for (let d = 0; d < route.length; d += 4) {
    const { pos, side } = route.frame(d);
    push(pos, d, side);
  }
  for (const c of route.cuts) for (const p of c.path.getPoints(60)) push(p, -1);
  // Distance to the nearest road, looking no further than two cells away.
  function reach(x, z) {
    const i = Math.floor(x / size), k = Math.floor(z / size);
    let best = 1e9, near = [0, 0, 0, 0, 0];
    for (let u = i - 3; u <= i + 3; u++) for (let v = k - 3; v <= k + 3; v++)
      for (const c of cells.get(u + "/" + v) ?? []) {
        const q = (c[0] - x) ** 2 + (c[1] - z) ** 2;
        if (q < best) { best = q; near = c; }
      }
    return [Math.sqrt(best), near[2], Math.sign((x - near[0]) * near[3] + (z - near[1]) * near[4]) || 1];
  }
  const free = (x, z, r) => !plots.some(p => (p.x - x) ** 2 + (p.z - z) ** 2 < (p.r + r) ** 2);
  const claim = (x, z, r) => plots.push({ x, z, r });
  // Keep the trees out of the sightline between the road and a landmark.
  const view = (from, to, s, reach) => views.push([from, to, s, reach]);
  const inView = (d, s, gap) => views.some(([from, to, side, far]) => side === s && gap < far &&
    ((d > from && d < to) || d - route.length > from || d + route.length < to));
  // Face the road from either verge, with local X running along it.
  function verge(d, lane, turn = 0) {
    const a = at(d, lane);
    a.rotation.y += -Math.sign(lane) * Math.PI / 2 + turn;
    return a;
  }
  // Claim a free spot near the wanted one, or give up quietly.
  // Stone and timber stay plumb on a hillside. Settle the floor near the
  // downhill edge so that nothing floats.
  function level(a, r) {
    delete a.userData.slope;
    const { x, z } = a.position, h = [];
    for (let i = 0; i < 8; i++) h.push(route.height(x + r * .7 * Math.cos(i * tau / 8), z + r * .7 * Math.sin(i * tau / 8)));
    a.position.y = a.position.y * .35 + Math.min(...h) * .65 - .1;
    return a;
  }
  function plot(d, lane, r, turn = 0, search = [0, 9, -9, 18, -18, 30, -30]) {
    for (const move of search) for (const out of [0, 5, 11]) {
      const t = lane + Math.sign(lane) * out, { x, z } = route.frame(d + move, t).pos;
      if (reach(x, z)[0] < r + kerb + 5 || !free(x, z, r)) continue;
      claim(x, z, r);
      view(d + move - r - 16, d + move + r * .5, Math.sign(lane), Math.abs(t));
      return verge(d + move, t, turn);
    }
    return null;
  }
  // Two rails that swing out around the run-off and stop at every shortcut.
  const bulges = [];
  function runoff(from, to, s, colors, outer) {
    kit.stripes(from, to, s, colors, 8.4, outer);
    bulges.push([from, to, s, outer + 1]);
  }
  // Stretches of a verge that no shortcut crosses.
  function open(from, to, s) {
    const free = [];
    let start = from;
    for (let d = from; d <= to; d += 2) {
      const { x, z } = route.frame(d, s * 9).pos;
      if (!line.some(p => p[2] < 0 && (p[0] - x) ** 2 + (p[1] - z) ** 2 < 70)) continue;
      if (d - start > 4) free.push([start, d]);
      start = d + 2;
    }
    if (to - start > 4) free.push([start, to]);
    return free;
  }
  function armco(s, color = 0xc9d4de, base = 13) {
    const ease = t => { t = Math.max(0, Math.min(1, t)); return t * t * (3 - 2 * t); };
    const lane = d => s * bulges.reduce((x, [from, to, side, out]) => side === s
      ? Math.max(x, base + (out - base) * Math.min(ease((d - from + 24) / 24), ease((to + 24 - d) / 24))) : x, base);
    const blocked = d => {
      const { x, z } = route.frame(d, lane(d)).pos;
      return line.some(p => p[2] < 0 && (p[0] - x) ** 2 + (p[1] - z) ** 2 < 64);
    };
    const rail = 0x7d8da0, flat = d => route.deck && Math.abs(d - route.deck.center) < route.deck.reach;
    let from = 0;
    const run = to => {
      if (to - from < 6) return;
      for (const y of [.28, .72])
        kit.sweep(from, to, [[d => lane(d) + s * .07, y, rail], [d => lane(d) - s * .03, y + .1, color], [d => lane(d) - s * .07, y + .2, color],
          [d => lane(d) - s * .03, y + .3, color], [d => lane(d) + s * .07, y + .36]], { step: 4 });
      for (let d = from; d <= to; d += 8) box(at(d, lane(d)), rail, s * .16, .5, 0, .12, 1.3, .16);
    };
    for (let d = 0; d < route.length; d += 4) if (blocked(d) || flat(d)) {
      run(d - 2);
      from = d + 4;
    }
    run(route.length);
  }
  function spot(x, z, tilt = false) {
    const a = group(world, x, route.height(x, z) - .16, z), h = (u, v) => route.height(x + u, z + v);
    a.userData.slope = tilt ? [(h(3, 0) - h(-3, 0)) / 6, (h(0, 3) - h(0, -3)) / 6] : [0, 0];
    return a;
  }
  const paved = (d, s, gap) => bulges.some(([from, to, side, out]) => side === s && d > from - 20 && d < to + 20 && gap < out + 1.5);
  // Turn a landmark towards a driver that many metres before it.
  function face(a, d, back) {
    const eye = route.frame(d - back).pos;
    a.rotation.y = Math.atan2(a.position.x - eye.x, a.position.z - eye.z);
    return a;
  }
  // Fill the land beside the road from a jittered grid. No tree can stand
  // in another tree, a plot, or the road where the circuit folds back.
  function scatter(pitch, near, far, visit) {
    let n = 0;
    const seen = new Set();
    for (const [px, pz] of line) {
      const span = Math.ceil(far / pitch), ci = Math.round(px / pitch), ck = Math.round(pz / pitch);
      for (let i = ci - span; i <= ci + span; i++) for (let k = ck - span; k <= ck + span; k++) {
        const key = i * 100003 + k;
        if (seen.has(key)) continue;
        seen.add(key);
        const r = chance(i * 17.3 + k * 91.7), q = chance(i * 51.9 - k * 23.1);
        const x = (i + .7 * (r - .5)) * pitch, z = (k + .7 * (q - .5)) * pitch;
        const [gap, d, s] = reach(x, z);
        if (gap < near + shift || gap > far + shift) continue;
        visit({ x, z, gap: gap - shift, d, s, r, q, n: n++ });
      }
    }
  }
  // Consecutive bays that bend with the road, such as a long grandstand.
  function bays(d0, d1, side, lane, w, depth, build) {
    const n = Math.max(1, Math.round((d1 - d0) / w)), made = [];
    for (let i = 0; i < n; i++) {
      const d = d0 + (i + .5) * (d1 - d0) / n, mid = side * (lane + depth / 2);
      const { x, z } = route.frame(d, mid).pos, u = route.frame(d - w / 2, side * lane).pos, v = route.frame(d + w / 2, side * lane).pos;
      if (reach(x, z)[0] < depth / 2 + kerb + 2.5 || !free(x, z, depth * .4)) continue;
      made.push([d, x, z, Math.hypot(u.x - v.x, u.z - v.z) + .1, i]);
    }
    if (made.length) view(made[0][0] - w - 8, made.at(-1)[0] + w * .7, side, lane + depth);
    for (const [d, x, z, width, i] of made) {
      claim(x, z, Math.max(w, depth) / 2 + 1.5);
      build(verge(d, side * lane), width, i, d);
    }
  }
  return { level, paved, face, open, wide, shift, kerb, reach, free, claim, view, inView, plot, verge, spot, scatter, bays, runoff, armco, plots, line };
}

// Wooded or hazy hills all the way round the horizon. Teeth along the crest
// read as treetops, and each layer sinks into the mist at its foot.
export function ridges(world, route, layers) {
  const { center, r } = (() => {
    const pts = [];
    for (let d = 0; d < route.length; d += 10) pts.push(route.point(d));
    const box3 = new T.Box3().setFromPoints(pts), center = box3.getCenter(new T.Vector3()), bins = 72, far = new Float32Array(bins);
    for (const p of pts) {
      const k = Math.floor((Math.atan2(p.z - center.z, p.x - center.x) / tau + 1) * bins) % bins;
      far[k] = Math.max(far[k], Math.hypot(p.x - center.x, p.z - center.z));
    }
    const wide = far.map((_, k) => Math.max(...[-3, -2, -1, 0, 1, 2, 3].map(j => far[(k + j + bins) % bins])));
    return { center, r: t => {
      const u = ((t / tau + 1) % 1) * bins, i = Math.floor(u), q = u - i;
      return wide[i] * (1 - q) + wide[(i + 1) % bins] * q;
    } };
  })();
  for (const [out, tall, foot, crest, teeth, seed, from = 0, to = 1] of layers) {
    const n = 360, xyz = [], rgb = [], index = [], low = new T.Color(foot), high = new T.Color(crest), tint = new T.Color();
    for (let i = 0; i <= n; i++) {
      const t = tau * (from + (to - from) * i / n), a = t + seed;
      const rise = tall * (.62 + .2 * Math.sin(5 * a) + .13 * Math.sin(11 * a + 1) + .08 * Math.sin(23 * a));
      for (const [k, v] of [0, .45, .8, 1].entries()) {
        const dist = r(t) + out + v * tall * 1.1, x = center.x + Math.cos(t) * dist, z = center.z + Math.sin(t) * dist;
        const ground = route.height(x, z);
        xyz.push(x, ground - 7 + v * rise + (k === 3 ? teeth * (chance(i * 3 + seed) - .3) : 0), z);
        tint.copy(low).lerp(high, v ** .7).multiplyScalar(.93 + .14 * chance(i * 5 + k)).toArray(rgb, rgb.length);
        if (i && k) {
          const p = (i - 1) * 4 + k, q = i * 4 + k;
          index.push(p - 1, p, q, p - 1, q, q - 1);
        }
      }
    }
    const g = new T.BufferGeometry();
    g.setAttribute("position", new T.Float32BufferAttribute(xyz, 3));
    g.setAttribute("color", new T.Float32BufferAttribute(rgb, 3));
    g.setIndex(index);
    g.computeVertexNormals();
    world.add(new T.Mesh(g, new T.MeshLambertMaterial({ vertexColors: true, side: T.DoubleSide })));
  }
}

export const rock = (a, x, y, z, size, i, tint = 0xffffff) => prop(a, "rock", b => {
  for (const [u, v, w, r] of [[0, .3, 0, .9], [.8, .2, .4, .6], [-.6, .15, .6, .5]]) {
    const o = ball(b, 0x8d8b84, u, v, w, r, r * .62, r * .8);
    o.rotation.set(u, v * 7, w);
  }
}, x, y, z, size, i * 1.9, tint, 5, .35);
export { group, box, ball, cyl, beam, foliage, luminous };

// A named gate at the mouth of each shortcut, then pennants along it.
export function cutGates(route, at, sign, tint, color, build) {
  for (const cut of route.cuts) for (const [k, t] of [.3, .5, .7].entries()) {
    const a = at(cut.start + t * cut.span, 0, cut);
    if (k !== 0) { build(a, 7.4, k); continue; }
    for (const s of both) {
      box(a, tint, s * 7.4, 3.6, 0, .6, 7.6, .6);
      bulb(a, gold, s * 7.4, 7.7, 0, .5);
    }
    box(a, tint, 0, 6.6, 0, 15.2, .5, .5);
    sign(a, cut.name.toUpperCase(), 0, 5.4, -.3, 9.6, 1.7, color);
  }
}
