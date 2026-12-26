// Monaco: the boulevard, the climb past the chapel to Casino Square, the
// Grand Hotel hairpin, the seaside tunnel and a harbour full of yachts.
// Distances are metres from the start line of the scaled lap.
import * as T from "three";
import { group, box, cyl, ball, luminous } from "./scenery-parts.js";
import { cap, clock, colonnade, moving } from "./cosmo-parts.js";
import { beam } from "./landmark-parts.js";
import { mold, place, cube, bead, globe, pellet, pipe, cone, clump, crag } from "./gp-kit.js";

const tau = Math.PI * 2, both = [-1, 1];
const white = 0xfffaf0, cream = 0xffedc9, stone = 0xe3d3b4, ink = 0x26344f, silver = 0xc9d4de;
const red = 0xe2293b, gold = 0xffc247, glass = 0x4f8fb5, copper = 0x5fae96, slate = 0x71839a;
const tile = 0xd9744a, leaf = 0x3f9a4b, moss = 0x5fae4c, pink = 0xff86ab, sky = 0x4fb4f2;
const walls = [0xffe3ad, 0xffc58f, 0xf9ada0, 0xffd277, 0xfff2dc, 0xf29b84, 0xd8e8ee, 0xffd9c2];
const lit = (...args) => luminous(box(...args));

// One window with its shutters, and the same with a flowered balcony.
const pane = shutter => mold([[cube, glass, 0, 0, 0, 1.2, 1.9, .2],
  ...both.map(s => [cube, shutter, s * .94, 0, -.09, .6, 2, .1])]);
const balcony = (shutter, blossom) => mold([[cube, glass, 0, 0, 0, 1.2, 2, .2], [cube, white, 0, 0, -.1, .1, 2, .06],
  ...both.map(s => [cube, shutter, s * .94, 0, -.09, .6, 2.1, .1]), [cube, white, 0, -1.2, -.6, 2.8, .2, 1.2],
  [cube, 0xf3f0ea, 0, -.75, -1.14, 2.8, .7, .08], ...blossom.map((c, i) => [pellet, c, (i - 1) * .8, -.33, -1.16, .42, .3, .24])]);
const panes = [0x4f9a80, 0x5a8fc0, 0xb27a55].map(pane);
const balconies = [[0x4f9a80, []], [0x5a8fc0, [pink, 0x5cb04e, pink]], [0xb27a55, []], [0x4f9a80, [0xff5f57, 0x5cb04e, gold]]]
  .map(([c, f]) => balcony(c, f));
const awning = tint => mold(Array.from({ length: 6 }, (_, i) =>
  [cube, i % 2 ? 0xffffff : tint, (i - 2.5) * .54, 0, 0, .54, .12, 1.7]));
const awnings = [red, 0x2f8f7a, 0x3a7fc4, 0xf29b2e].map(awning);

// Sharp bow at -Z, square stern at +Z, sitting in the water at y = 0.
function hull(length, width, high, paint, stripe) {
  const g = new T.BufferGeometry(), xyz = [], rgb = [], tint = new T.Color();
  const ribs = [[-.5, 0, 1.25], [-.36, .52, 1.12], [-.12, .92, 1.02], [.2, 1, 1], [.5, .86, .98]];
  const face = (color, ...points) => {
    tint.set(color);
    for (const i of [0, 1, 2, 0, 2, 3]) { xyz.push(...points[i]); rgb.push(tint.r, tint.g, tint.b); }
  };
  const at = ([z, w, h], s, v) => [s * w * width / 2 * (.68 + .32 * v), -.5 + (h * high + .5) * v, z * length - (1 - v) * z * length * .1];
  for (let i = 1; i < ribs.length; i++) for (const s of both) {
    const a = ribs[i - 1], b = ribs[i];
    face(paint, at(a, s, 0), at(b, s, 0), at(b, s, .66), at(a, s, .66));
    face(stripe, at(a, s, .66), at(b, s, .66), at(b, s, .8), at(a, s, .8));
    face(paint, at(a, s, .8), at(b, s, .8), at(b, s, 1), at(a, s, 1));
    face(0xe2b987, at(a, 0, .97), at(b, 0, .97), at(b, s, .97), at(a, s, .97));
  }
  const b = ribs.at(-1);
  face(paint, at(b, -1, 0), at(b, 1, 0), at(b, 1, 1), at(b, -1, 1));
  g.setAttribute("position", new T.Float32BufferAttribute(xyz, 3));
  g.setAttribute("color", new T.Float32BufferAttribute(rgb, 3));
  g.computeVertexNormals();
  return g;
}
// Join an already coloured hull to a list of plain parts.
function boat(body, parts) {
  const rest = mold(parts), flat = rest.toNonIndexed(), g = new T.BufferGeometry();
  for (const name of ["position", "normal", "color"])
    g.setAttribute(name, new T.Float32BufferAttribute([...body.attributes[name].array, ...flat.attributes[name].array], 3));
  return g;
}
const cruiser = (stripe, trim) => boat(hull(15, 4.6, 1.9, 0xffffff, stripe), [
  [cube, 0xffffff, 0, 2.5, 1.2, 3.4, 1.4, 6.6], [cube, ink, 0, 2.65, 1.1, 3.48, .6, 6.2], [cube, ink, 0, 2.55, -2.3, 3, .9, 1.2],
  [cube, 0xffffff, 0, 3.5, 1.6, 3.7, .2, 6.4], [cube, trim, 0, 4.7, 2.2, 3, .14, 3.4], [pipe, silver, 0, 4.8, .2, .07, 2.6],
  ...both.map(s => [pipe, silver, s * 1.3, 4.1, 2.2, .06, 1.2]), [cube, trim, 0, 2, 5.6, 2.6, .5, 1]]);
const motorYachts = [cruiser(0x2f6fb5, 0x3a8fd0), cruiser(red, 0xff7a5c), cruiser(ink, gold), cruiser(0x2e9b8c, 0x5fd0bd)];
const superYacht = boat(hull(34, 8.4, 3.4, 0xffffff, 0x2a4f86), [
  [cube, 0xffffff, 0, 4.4, 3, 6.8, 2.2, 20], [cube, ink, 0, 4.6, 2.8, 6.9, .9, 18.6], [cube, 0xffffff, 0, 5.7, 3.4, 7.4, .3, 21],
  [cube, 0xffffff, 0, 6.8, 4, 5.4, 2, 13], [cube, ink, 0, 7, 3.7, 5.5, .9, 12.2], [cube, 0xffffff, 0, 8, 4.4, 6, .3, 14],
  [cube, 0xffffff, 0, 8.9, 4.4, 3.6, 1.5, 6], [cube, ink, 0, 9, 4, 3.7, .7, 5.4], [cube, 0xffffff, 0, 9.9, 5, 4.2, .24, 8],
  [pipe, 0xffffff, 0, 11.6, 5, .2, 3.6], [bead, 0xffffff, 0, 11, 5, .9], [pipe, 0x54c4e8, 0, 6, 11.6, 1.7, .12],
  [cube, 0xe2b987, 0, 5.9, 11, 6.6, .08, 5], [pellet, red, 0, 13.7, 5, .4]]);
const sailboat = tint => {
  const sail = new T.BufferGeometry();
  sail.setAttribute("position", new T.Float32BufferAttribute([0, 1.9, .3, 0, 1.9, 3.4, 0, 9.4, .3, 0, 1.9, -.2, 0, 8.4, -.2, 0, 1.7, -3.2]
    .flatMap((n, i, all) => i % 3 ? [] : [all.slice(i, i + 3)]).flatMap((p, i, all) => [p]).flat(), 3));
  sail.setIndex([0, 1, 2, 0, 2, 1, 3, 4, 5, 3, 5, 4]);
  sail.computeVertexNormals();
  return boat(hull(7.4, 2.5, .95, 0xffffff, tint), [[pipe, 0xd7b182, 0, 5.2, 0, .07, 8.8], [cube, 0xd7b182, 0, 1.8, 1.8, .1, .1, 3.4],
    [sail, tint, 0, 0, 0], [cube, 0xffffff, 0, 1.2, .9, 1.2, .5, 1.8], [pellet, red, 0, 9.8, 0, .24]]);
};
const sails = [red, 0xffffff, 0x3a9be0, 0xffb52e].map(sailboat);

// Pastel apartments. Walls run below ground so that they can stand level on
// the climb. Front faces local -Z.
// Coursed stone holds a building level where the hill falls away.
function footing(a, w, deep, down) {
  box(a, 0xcdb58c, 0, -down / 2, 0, w, down, deep);
  for (let y = -.15; y > 1 - down; y -= 3.1) box(a, 0xe6d6b4, 0, y, 0, w + .4, .36, deep + .4);
}
function palazzo(a, seed, { w = 15.4, deep = 11, floors = 5, roof = seed % 3, wall = walls[seed % walls.length], shops = true } = {}) {
  const pitch = 3.15, base = 4.3, h = base + floors * pitch + .4, front = -deep / 2;
  const bays = Math.round(w / 3.7), gap = w / bays, half = Math.floor(deep / 3.6);
  box(a, wall, 0, h / 2 - .4, 0, w, h + .8, deep);
  footing(a, w + 1.2, deep + 1.2, 11);
  box(a, stone, 0, base / 2 - .4, front - .1, w + .1, base + .8, .4);
  for (const y of [base, h - .2]) box(a, white, 0, y, 0, w + .7, .34, deep + .7);
  for (let i = 0; i < bays; i++) {
    const x = (i - (bays - 1) / 2) * gap, door = (i + seed) % 3 === 0;
    if (shops) {
      box(a, door ? 0x8b5a3c : 0x37627f, x, 1.6, front - .25, gap * .66, 3.1, .3);
      if (!door) place(a, white, awnings[(seed + (i >> 1)) % 4], x, 3.45, front - 1.1, gap * .27).rotation.x = -.3;
    } else place(a, white, panes[seed % 3], x, 2.2, front - .2, 1.1);
    for (let j = 0; j < floors; j++)
      place(a, white, balconies[(seed + (i + j) % 2 * 3) % 4], x, base + (j + .5) * pitch + .15, front - .06, gap / 3.5, 1, 1);
  }
  for (const s of both) for (let j = 0; j < floors; j++) for (let k = 0; k < half; k++)
    place(a, white, panes[seed % 3], s * w / 2, base + (j + .5) * pitch, (k - (half - 1) / 2) * 3.5).rotation.y = -s * Math.PI / 2;
  for (let i = 0; i < bays; i++) for (let j = -1; j < floors; j++)
    place(a, white, j < 0 || (i + seed) % 2 ? panes[seed % 3] : balconies[(seed + j) % 4], (i - (bays - 1) / 2) * gap, base + (j + .5) * pitch, deep / 2).rotation.y = Math.PI;
  if (roof === 0) cap(a, tile, 0, h, 0, w + 1.6, 3.4, deep + 1.6);
  else if (roof === 1) {
    box(a, slate, 0, h + 1.1, 0, w - .8, 2.2, deep - .8);
    box(a, 0x5b6c84, 0, h + 2.3, 0, w - 2, .3, deep - 2);
    for (let i = 0; i < bays; i++) {
      const x = (i - (bays - 1) / 2) * gap;
      box(a, white, x, h + 1.2, front + .2, 1.6, 1.7, .5);
      box(a, glass, x, h + 1.15, front - .08, 1, 1.2, .1);
    }
  } else {
    box(a, white, 0, h + .4, front + .2, w + .4, .8, .2);
    box(a, wall, w * .2, h + 1.4, 1, w * .4, 2.8, deep * .5);
    for (const x of [-.36, -.16]) place(a, seed % 2 ? red : gold, cone, x * w, h + 2.5, -1, 1.3, .7, 1.3);
    for (let i = 0; i < 4; i++) place(a, [leaf, moss][i % 2], pellet, (i / 3 - .5) * w * .86, h + .9, front + .8, .8, .7, .6);
  }
  return h;
}
// A white tower with a balcony right round every floor.
function tower(a, seed, w, deep, floors) {
  const h = floors * 3.1, wall = [0xfff5e2, 0xffe6c4, 0xf2f3f0, 0xffdcc6][seed % 4];
  box(a, wall, 0, h / 2, 0, w, h, deep);
  footing(a, w + 4, deep + 4, 18);
  for (let i = 0; i < floors; i++) {
    box(a, i % 5 === seed % 5 ? 0x86b9d0 : 0x5f97b8, 0, i * 3.1 + 1.9, 0, w + .12, 1.5, deep + .12);
    box(a, white, 0, i * 3.1 + .5, 0, w + 1.9, .85, deep + 1.9);
  }
  box(a, wall, w * .1, h + 1.2, 0, w * .5, 2.6, deep * .5);
  place(a, leaf, pellet, -w * .3, h + .7, 0, 2, 1, 2);
}

function arched(a, x, y, z, w, h, paint = glass) {
  box(a, white, x, y + h * .4, z + .06, w + .7, h * .8 + .3, .3);
  cyl(a, white, x, y + h * .8, z + .06, w / 2 + .35, .3, "z");
  box(a, paint, x, y + h * .4, z - .1, w, h * .8, .22);
  cyl(a, paint, x, y + h * .8, z - .1, w / 2, .22, "z");
  box(a, white, x, y + h * .45, z - .24, .16, h * .9, .06);
}

// Twin towers, green domes, a clock and three tall arches under glass.
export function casino(sign) {
  const a = group();
  box(a, stone, 0, -3, -1, 52, 8, 32);
  for (let i = 0; i < 4; i++) box(a, white, 0, .85 - i * .3, -17.4 - i * .8, 26 + i * 1.4, .34, 1.6);
  box(a, 0xf8dfa8, 0, 7.6, 1, 47, 13.4, 22);
  for (const y of [1.4, 8.1, 14.3]) box(a, white, 0, y, 1, 48, .6, 23);
  box(a, 0x7f9c93, 0, 16.4, 1.6, 44, 3.8, 18.6);
  box(a, copper, 0, 18.5, 1.6, 41, .5, 16);
  for (const s of both) {
    for (const x of [15, 20.4]) {
      arched(a, s * x, 2, -10.2, 2.9, 5.4);
      arched(a, s * x, 9, -10.2, 2.5, 4.4);
      cyl(a, white, s * x, 16.7, -8, 1.15, .5, "z");
      cyl(a, glass, s * x, 16.7, -8.2, .8, .5, "z");
    }
    for (const x of [12.3, 17.7, 23]) box(a, white, s * x, 7.6, -10.2, .7, 13.2, .5);
    for (let i = -1; i <= 1; i++) {
      const wall = group(a, s * 23.6, 0, 1 + i * 6.4);
      wall.rotation.y = -s * Math.PI / 2;
      arched(wall, 0, 2, 0, 3, 5.4);
      arched(wall, 0, 9, 0, 2.6, 4.4);
    }
    // Belvedere towers.
    const t = group(a, s * 9.2, 0, -10);
    box(t, 0xfbe7ba, 0, 11, 0, 5.4, 20, 5.4);
    arched(t, 0, 9, -2.8, 2, 4.4);
    for (const y of [14.6, 21.2, 27.2]) box(t, white, 0, y, 0, 6.3, .55, 6.3);
    for (const x of both) for (const z of both) box(t, 0xfbe7ba, x * 2.2, 24, z * 2.2, 1, 5.6, 1);
    box(t, 0x8b6b4a, 0, 23.6, 0, 3, 4.6, 3);
    place(t, copper, globe, 0, 27.4, 0, 2.9, 3.5, 2.9);
    cyl(t, gold, 0, 31.4, 0, .3, 1.6);
    ball(t, gold, 0, 32.4, 0, .5);
    for (const x of both) place(t, gold, bead, x * 2.8, 21.9, -2.8, .42, .7, .42);
  }
  // Entrance pavilion.
  box(a, 0xfce9c0, 0, 9, -11, 13.6, 16, 5);
  for (const x of [-4.2, 0, 4.2]) {
    arched(a, x, 1.4, -13.7, 2.9, 5.6, 0x8a5a34);
    arched(a, x, 8.8, -13.7, 2.7, 4.8, 0x7ec3df);
  }
  for (const x of [-6.4, -2.1, 2.1, 6.4]) cyl(a, white, x, 7.2, -14, .42, 13, "y", .36);
  box(a, 0x9fd8ea, 0, 7.5, -16.4, 15, .22, 5.2);
  for (const z of [-18.9, -14]) box(a, gold, 0, 7.5, z, 15.3, .4, .22);
  for (const x of both) beam(a, gold, x * 6.8, 7.7, -18.6, x * 6.8, 10.6, -13.8, .14);
  for (const y of [14.8, 18.8]) box(a, white, 0, y, -11, 14.6, .7, 6.2);
  cap(a, 0xfce9c0, 0, 19.1, -11, 16, 3.6, 6);
  clock(a, 0, 17, -14, 1.75);
  for (const s of both) {
    place(a, gold, bead, s * 3.4, 20.4, -13.4, .7, 1.3, .7);
    place(a, gold, bead, s * 3.4, 22, -13.4, .42);
    for (const x of [4.7, 8]) lit(a, 0xffe7a0, s * x, 5.6, -14.5, .5, .8, .5);
  }
  place(a, copper, globe, 0, 19, 2, 7.6, 6, 6.6);
  cyl(a, gold, 0, 25.6, 2, .5, 2.4);
  sign(a, "MONTE-CARLO", 0, 8.02, -19.1, 11, 1.05, "#8c1f2d");
  return a;
}

function grandHotel(a, sign, name) {
  const h = palazzo(a, 4, { w: 34, deep: 15, floors: 5, roof: 1, wall: 0xfff6e6 });
  for (const x of [-15.2, 0, 15.2]) {
    box(a, white, x, h / 2, -7.7, 5.4, h + 1, 1.6);
    for (let j = 0; j < 5; j++) arched(a, x, 5 + j * 3.15, -8.6, 2.2, 2.7);
    place(a, slate, globe, x, h + 1.4, -5.6, 3.2, 4.4, 3.2);
    cyl(a, gold, x, h + 6.3, -5.6, .18, 2);
  }
  for (const x of [-7.6, 7.6]) box(a, red, x, 4.4, -9.6, 7, .24, 3.4).rotation.x = -.18;
  sign(a, name, 0, 4.35, -8.8, 8.8, 1.5, "#8c1f2d");
}

// Cream chapel tucked in its ravine, with the old railway arches behind.
export function chapel(sign) {
  const a = group();
  box(a, stone, 0, -2, 0, 17, 5, 15);
  for (let i = 0; i < 4; i++) box(a, white, 0, .4 - i * .3, -8 - i * .7, 9 + i, .3, 1.2);
  box(a, 0xffe6b0, 0, 5, 1, 9.4, 9, 11);
  cap(a, tile, 0, 9.4, 1.4, 12, 4.4, 13);
  box(a, 0xfff0ca, 0, 5.6, -4.8, 10.4, 10.4, 1);
  for (const s of both) {
    beam(a, white, s * 5.5, 10.6, -5, 0, 14.8, -5, .7);
    for (const x of [1.9, 4.6]) cyl(a, white, s * x, 4.4, -5.6, .4, 7.8, "y", .34);
    arched(a, s * 3.3, 2.6, -5.36, 1.2, 3.6, 0x5fa6d6);
  }
  for (let i = 0; i < 6; i++) box(a, 0xfff0ca, 0, 11 + i * .62, -4.8, 9.4 - i * 1.55, .64, .9);
  box(a, white, 0, 8.6, -5.5, 10.8, .5, 1.3);
  arched(a, 0, .6, -5.4, 2.3, 4.6, 0x9a4a35);
  cyl(a, white, 0, 11.5, -5.4, 1.5, .3, "z");
  luminous(cyl(a, 0x7cc4f0, 0, 11.5, -5.6, 1.15, .3, "z"));
  for (let i = 0; i < 4; i++) box(a, white, 0, 11.5, -5.8, .12, 2.3, .1).rotation.z = i * Math.PI / 4;
  const t = group(a, 6.6, 0, 1);
  box(t, 0xffe6b0, 0, 7, 0, 3.6, 14, 3.6);
  for (const y of [9.6, 14.2]) box(t, white, 0, y, 0, 4.2, .4, 4.2);
  for (const z of both) arched(t, 0, 10.3, z * 1.85, 1.3, 2.8, 0x6b4a36);
  cap(t, tile, 0, 14.3, 0, 5.2, 4, 5.2);
  cyl(t, gold, 0, 18.9, 0, .1, 1.7);
  box(t, gold, 0, 19.1, 0, .9, .14, .14);
  // Viaduct.
  box(a, 0xcbb491, 0, 6, 13, 46, 15, 3);
  box(a, white, 0, 13.7, 13, 46.6, .6, 3.8);
  for (let i = -2; i <= 2; i++) {
    box(a, 0x7d8b6a, i * 9, 4, 11.4, 5.6, 11, .3);
    cyl(a, 0x7d8b6a, i * 9, 9.4, 11.4, 2.8, .3, "z");
    for (let k = 0; k < 7; k++) {
      const u = Math.PI * k / 6;
      box(a, stone, i * 9 - 3.1 * Math.cos(u), 9.4 + 3.1 * Math.sin(u), 11.3, .8, .8, .3).rotation.z = -u;
    }
  }
  sign(a, "SAINTE-DÉVOTE", 0, 7.45, -5.98, 7, .95, "#1f5f96");
  return a;
}

// Stepped decks of rooms above the hairpin.
function hairpinHotel(a, sign, kit) {
  const tiers = [[46, 26, 4], [42, 22, 3], [34, 17, 3], [22, 12, 2]];
  let y = 0;
  for (const [i, [w, deep, floors]] of tiers.entries()) {
    const z = i * 1.6;
    box(a, 0xfff2dc, 0, y + floors * 1.65 - (i ? 0 : 6), z, w, floors * 3.3 + (i ? 0 : 12), deep);
    for (let j = 0; j < floors; j++) {
      const h = y + j * 3.3;
      box(a, 0x5b98ba, 0, h + 2, z, w + .14, 1.8, deep + .14);
      box(a, i % 2 ? 0xffd9b8 : white, 0, h + .5, z, w + 2, 1, deep + 2);
      for (let k = 0; k < w / 4.2 - 1; k++) for (const s of both)
        box(a, white, (k - (w / 4.2 - 2) / 2) * 4.2, h + 1.9, z + s * (deep / 2 + .5), .3, 2, 1);
    }
    y += floors * 3.3;
    for (let k = -2; k <= 2; k++) place(a, k % 2 ? leaf : moss, clump, k * w / 5, y + .9, z - deep / 2 + .6, 1.5, .8, .9);
  }
  box(a, 0x59c9ea, 6, y + .25, 5, 8, .5, 5);
  for (const x of [-7, -3]) kit.umbrella(a, x, 4, red, y);
  for (let i = -3; i <= 3; i++) kit.flag(a, i * 6.4, 13.2, -12, [red, white, gold, 0x3a8fd0][(i + 4) % 4], 4.6, 2.4);
  sign(a, "GRAND HOTEL", 0, 11.55, -12.45, 20, 2.3, "#8c1f2d");
}

// Limestone cliffs over green slopes, 300 m long, facing local -Z and +Z.
const chalk = new T.MeshLambertMaterial({ vertexColors: true });
const massif = (() => {
  const xyz = [], rgb = [], tint = new T.Color(), n = 26, rows = [[-78, -12], [-52, 26], [-34, 48], [-27, 86], [-20, 112], [16, 116], [40, 62], [78, -12]];
  const jag = (i, j) => Math.sin(i * 2.7 + j * 1.9) * .5 + Math.sin(i * 1.13 - j * 3.1) * .5;
  const at = (i, j) => {
    const u = i / n * 2 - 1, high = (1 - u ** 4) * (.72 + .2 * Math.sin(i * .55 + 1) + .1 * jag(i, 1)), [z, y] = rows[j];
    return [u * 150 + 4 * jag(i, j), y < 0 ? y : y * high + 4 * jag(i + 3, j), z + 7 * jag(i, j + 5)];
  };
  for (let i = 0; i < n; i++) for (let j = 0; j < rows.length - 1; j++) {
    const a = at(i, j), b = at(i + 1, j), c = at(i + 1, j + 1), d = at(i, j + 1);
    const paint = [[0x5f9a4a, 0x6fa754], [0x6fa754, 0x8fb06a], [0xd9ccb0, 0xc9bb9d], [0xe8dcc2, 0xd4c6a8], [0x86ad5e, 0x78a356], [0xcfc0a2, 0xbdb092], [0x5f9a4a, 0x6fa754]][j];
    for (const [k, t] of [[a, d, c], [a, c, b]].entries()) for (const p of t) {
      xyz.push(...p);
      tint.set(paint[(i + k) % 2]);
      rgb.push(tint.r, tint.g, tint.b);
    }
  }
  const g = new T.BufferGeometry();
  g.setAttribute("position", new T.Float32BufferAttribute(xyz, 3));
  g.setAttribute("color", new T.Float32BufferAttribute(rgb, 3));
  g.computeVertexNormals();
  return g;
})();
// Umbrella pine.
const pineTree = mold([[pipe, 0x8a6040, 0, 2.8, 0, .26, 6], [pipe, 0x8a6040, .7, 5.2, 0, .14, 2.4, .14, -.6],
  ...[[0, 7.2, 0, 3.1], [1.9, 6.7, .6, 2], [-1.7, 6.8, -.7, 2.1], [.2, 6.7, 1.8, 1.9], [0, 6.8, -1.9, 1.8]]
    .map(([x, y, z, r], i) => [clump, [0x3f8f4a, 0x57a552, 0x347f44][i % 3], x, y, z, r, r * .42, r])]);
const lamp = mold([[pipe, 0x2f4a4a, 0, .3, 0, .3, .6], [pipe, 0x35584f, 0, 2.8, 0, .09, 5.4], [cube, 0x35584f, 0, 5.4, 0, 1.9, .12, .12],
  ...both.map(s => [cone, 0x2f4a4a, s * .85, 6.5, 0, .4, .36]), [bead, gold, 0, 5.7, 0, .16]]);
const tubs = [[pink, white, red], [gold, 0xff8a4a, white]].map(list => mold([[cube, 0xe9dcc4, 0, .4, 0, 3.6, .8, 1], [cube, white, 0, .8, 0, 3.8, .16, 1.2],
  ...[-1.3, -.5, .3, 1.1].flatMap((x, i) => [[clump, i % 2 ? leaf : moss, x, 1, 0, .6, .4, .5], [pellet, list[i % 3], x, 1.36, -.2, .3], [pellet, list[(i + 1) % 3], x + .3, 1.3, .2, .26]])]));
const pine = (a, size = 1) => place(a, white, pineTree, 0, -.2, 0, size);

// The Prince's palace on its headland.
function palaceRock(a, kit) {
  for (let i = -3; i <= 3; i++) for (const z of [-1, 0, 1]) {
    const p = place(a, [0xd8c7a4, 0xc4b290, 0xe6d8ba][(i + z + 9) % 3], crag, i * 17 + z * 4, 6 + 3 * Math.cos(i * 2 + z), z * 15, 15, 27 - Math.abs(i) * 1.7 - Math.abs(z) * 2, 13);
    p.rotation.y = i * 1.7 + z;
    place(a, [leaf, moss][(i + z + 8) % 2], clump, i * 16 + 3 * z, 26 - Math.abs(i) * 1.6, z * 13, 7, 4, 7);
  }
  box(a, 0xcdbd9c, 0, 24, 0, 104, 10, 34);
  const p = group(a, 0, 29, 0);
  box(p, 0xffe0a0, 0, 5, 0, 74, 11, 16);
  for (let i = -8; i <= 8; i++) {
    arched(p, i * 4.1, 1.2, -8.1, 1.7, 3.4);
    box(p, glass, i * 4.1, 7.8, -8.1, 1.4, 1.9, .3);
    box(p, white, i * 4.1, 11, -8, 2, 1.3, .8);
  }
  box(p, white, 0, 5.4, 0, 74.6, .5, 16.6);
  for (const [x, h] of [[-37, 20], [-14, 17], [16, 17], [37, 22]]) {
    box(p, 0xffe7b4, x, h / 2, -2, 8, h, 12);
    for (const s of [-1, 0, 1]) box(p, white, x + s * 3, h + .7, -7.6, 1.6, 1.5, 1);
    arched(p, x, h - 6, -8.2, 1.8, 3.6);
  }
  kit.flag(p, 0, 11, 0, red, 9, 5.4);
  for (let i = -4; i <= 4; i++) kit.cypress(p, i * 11 + 4, 12, 1.5);
}

// Lanes, starting blocks, a diving tower and a curly slide.
function pool(a, sign, kit) {
  box(a, 0xf3dfbd, 0, -1.6, 0, 58, 3.7, 25);
  box(a, white, 0, .34, 0, 46, .3, 15.4);
  lit(a, 0x35c5ee, 0, .5, 0, 44.4, .16, 13.8);
  for (let i = -2; i <= 2; i++) for (let k = 0; k < 15; k++)
    lit(a, k % 2 ? white : i % 2 ? red : 0x2d7fd6, (k - 7) * 2.96, .62, i * 2.4, 2.9, .1, .2);
  for (let i = -2; i < 3; i++) box(a, 0x2d7fd6, -22.8, .9, i * 2.4 + 1.1, 1, .9, 1.2);
  // Swimmers in bright caps.
  for (let i = 0; i < 7; i++) {
    const x = (i * 11.7) % 38 - 19, z = ((i * 3) % 5 - 2) * 2.4 + 1.2;
    place(a, [red, gold, white, pink][i % 4], bead, x, .85, z, .42);
    luminous(place(a, white, pellet, x - 1.1, .62, z, .9, .1, .5));
  }
  for (const [x, h] of [[24.6, 5], [24.6, 9]]) box(a, white, x - 2.4, h, 0, 6.4, .3, 2.4);
  box(a, 0x2d7fd6, 26, 4.8, 0, 1.8, 10, 2.2);
  for (const s of both) box(a, gold, 24, 9.8, s * 1.1, 3.4, .16, .12);
  for (let i = 0; i < 12; i++) {
    const u = i * .52;
    box(a, i % 2 ? 0xff8b2b : gold, -26 + 2.6 * Math.cos(u), 7 - i * .5, 8 + 2.6 * Math.sin(u), 2.3, .5, 1.6).rotation.y = -u;
  }
  cyl(a, 0x2d7fd6, -26, 3.4, 8, .5, 8);
  for (let i = -4; i <= 4; i++) {
    kit.umbrella(a, i * 5.6, 10.6, [red, gold, 0x3a9be0, white][(i + 4) % 4]);
    box(a, i % 2 ? white : 0x8fdcf0, i * 5.6 + 1.9, .7, 10.4, .9, .5, 2.2);
  }
  kit.crowd(a, 0, .3, -10.4, 44, 2);
  sign(a, "SWIM CLUB", 0, 2.7, -12.6, 12, 2, "#1767c7");
  for (const s of both) box(a, silver, s * 5, 1.4, -12.5, .2, 3, .2);
}

function rascasse(a, sign, kit) {
  box(a, 0xffe2b0, 0, 2.6, 1, 17, 8, 10);
  for (const s of both) cyl(a, 0xffe2b0, s * 8.5, 2.6, 1, 5, 8);
  for (let i = -4; i <= 4; i++) {
    box(a, 0x3f7c9c, i * 2, 2, -4.1, 1.5, 2.8, .3);
    box(a, i % 2 ? white : red, i * 2.05, 4.1, -5.4, 2.05, .2, 3.4).rotation.x = -.24;
  }
  box(a, white, 0, 6.7, 1, 18, .5, 11);
  box(a, white, 0, 7.6, -4.2, 18, .16, .16);
  kit.crowd(a, 0, 6.9, -2.6, 14, 1);
  sign(a, "LA RASCASSE", 0, 5.4, -4.26, 11, 1.4, "#c2263f");
  // The little orange scorpion fish that gives the corner its name.
  const f = group(a, 0, 11, 2);
  place(f, 0xff7a33, globe, 0, 0, 0, 3.6, 2.1, 1.3);
  for (const s of both) {
    place(f, 0xffa24a, cone, 4.6, s * .9, 0, .9, 2.6, .4).rotation.z = Math.PI / 2 - s * .6;
    place(f, white, bead, -2.4, .6, s * 1, .62);
    place(f, ink, bead, -2.7, .66, s * 1.36, .3);
    place(f, 0xffd08a, pellet, 0, -.3, s * 1.4, 1.1, .7, .3);
  }
  for (let i = 0; i < 5; i++) place(f, gold, cone, -1.6 + i * .9, 2.3, 0, .32, 1.5, .2);
  cyl(a, white, 0, 8, 2, .3, 3);
}

export function monacoWorld({ route, at, sign, kit }) {
  const { across, native } = kit, { length } = route;
  const hedge = (d0, d1, lane) => kit.sweep(d0, d1, [[lane, -.2, leaf], [lane, 1.1, moss], [lane + Math.sign(lane) * 1.1, 1.1, leaf], [lane + Math.sign(lane) * 1.1, -.2]], { step: 4 });
  const facing = (d, lane, r, width = 0, turn = "road") => kit.upright(kit.near(d, lane, r, turn, 40, width));

  // Whether a part of a wide layout stays behind the barriers.
  const track = Array.from({ length: Math.ceil(length / 4) }, (_, i) => route.frame(i * 4).pos);
  const away = (a, x, z) => {
    const { x: px, z: pz } = new T.Vector3(x * a.scale.x, 0, z * a.scale.z).applyEuler(a.rotation).add(a.position);
    return track.every(p => Math.hypot(p.x - px, p.z - pz) > across(14.6));
  };

  // Pale paving from the kerb to the house fronts, in place of verges.
  const slab = kit.bands([0xd8c9b2, 0xcdbda5], 6), tarmac = kit.bands([0x9aa0a8, 0x949aa3], 12);
  // The desktop's stony shoulder is cut into longer pieces, so lie above it.
  const lift = native ? .1 : 0;
  for (const s of both) {
    kit.sweep(0, length, [[s * 7.45, lift ? .05 : -.02, tarmac], ...(native ? [[s * 7.65, .004 + lift, slab]] : []), [s * 9.4, .004 + lift, slab], [s * 13.6, .004 + lift, slab], [s * 17.2, -.02 + lift]], { step: 3 });
    kit.sweep(0, length, [[s * (native ? 7.63 : 9.3), .02 + lift, white], [s * (native ? 7.66 : 9.42), .02 + lift]], { step: native ? 3 : 6 });
  }
  // No kerbs across the mouths of the shortcuts.
  const mouth = route.cuts.flatMap(c => [[c.start, c.side], [c.end, c.side]]);
  kit.kerbs([red, white], (d, s) => mouth.some(([m, side]) => Math.sign(side) === s && Math.abs(d - m) < 34));

  const ground = (d, lane) => route.frame(d, across(lane)).pos.y - route.frame(d).pos.y;
  // The tunnel comes first. Nothing on the hill may reach inside it.
  for (let d = 1940; d < 2440; d += 9) for (const lane of [-7, 7]) kit.reserve(d, lane, 14);

  // So does the restaurant inside the last corner, on a narrow plot.
  let diner = null;
  for (let d = 3760; d > 3640 && !diner; d -= 4) for (const lane of [17, 19, 21, 23, 26, 29]) for (const size of [1, .82, .66]) {
    diner ??= kit.upright(kit.plot(d, lane, 6.8 * size, "road", 20 * size));
    if (!diner) continue;
    // Level with the higher side of its sloping plot.
    for (const x of [-5, 5]) diner.position.y = Math.max(diner.position.y, route.frame(d, across(lane + x)).pos.y);
    diner.scale.setScalar(size);
    footing(diner, 21, 12, 6);
    break;
  }

  // Everything keeps a gap for the harbour chicane's escape road.
  const skip = route.cuts.map(c => [c.start - 14, c.end + 14, Math.sign(c.side)]);
  const rail = (d0, d1, s, options = {}) => {
    // Broken ground needs no rail. A cliff has its own wall.
    const steep = (a, b) => [0, .25, .5, .75, 1].map(t => ground(a + (b - a) * t, s * 12.9)).some(y => y > .9 || y < -1.6);
    if (steep(d0, d1)) {
      if (d1 - d0 > 10) for (let d = d0; d < d1; d += 10) rail(d, Math.min(d + 10, d1), s, options);
      return;
    }
    let from = d0;
    for (const [a, b, side] of skip) if (side === s && a < d1 && b > d0) {
      if (a > from) kit.barrier(from, a, s, options);
      from = Math.max(from, b);
    }
    if (d1 > from) kit.barrier(from, d1, s, options);
  };
  for (const s of both) for (let d = 0; d < length; d += 90)
    if (s > 0 || d + 90 < 1900 || d > 2430) rail(d, Math.min(length, d + 90), s, { cap: [red, white, 0x3a7fc4][(d / 90) % 3] });

  // Boulevard Albert Ier.
  kit.grid({ text: "PAINT CUP" });
  kit.pits(-96, 184, 1, ["PEANUT", "TURBO PUPS", "SPLASH", "ZOOMERS", "PAINT CUP", "HONEY BEES", "ROCKETS"], { lane: 24.5, tone: red });
  for (const [d, n] of [[-128, 1], [-58, 2], [14, 3], [86, 4], [158, 5]])
    kit.stand(d, -1, { length: 40, rows: 7, seed: n, lane: 19.4, tone: n % 2 ? red : 0x2f6fb5, seats: n % 2 ? 0x3a8fd0 : red, reach: 8 });
  for (let i = 0; i < 9; i++) {
    const a = kit.plot(-94 + i * 36, -15.2, 1.4);
    if (a) kit.plane(a, 0, 0, .92);
  }
  const strung = native ? across(13.4) / 1.7476 : 13.4;
  for (const d of [52, 118, 190]) {
    const a = at(d);
    for (const s of both) box(a, silver, s * strung, 5.6, 0, .16, 11.2, .16);
    kit.bunting(a, -strung, 11, 0, strung, 11, 0, 1.5);
  }

  // Terraces of apartments up the hillside, tallest at the back.
  function terrace(d0, d1, s, lane, step, options = {}) {
    for (let d = d0, i = Math.abs(Math.round(d0)); d < d1; d += step, i++) {
      const a = kit.upright(kit.plot(d, s * lane, 8.4));
      if (a) palazzo(a, i % 97, { floors: 4 + (i * 7) % 3, ...options });
    }
  }
  function towers(d0, d1, s, lane, step, low, high) {
    for (let d = d0, i = Math.abs(Math.round(d0 / 3)); d < d1; d += step, i++) {
      const a = kit.upright(kit.plot(d, s * (lane + (i % 3) * 3), 10.5));
      if (a) tower(a, i, 14 + (i % 3) * 2, 12, low + (i * 5) % (high - low + 1));
    }
  }
  for (const [d, lane, turn, size] of [[-60, -190, .1, 1.15], [330, -205, -.5, 1], [640, -215, .1, 1.1], [1290, -215, 0, 1.05], [3880, -190, 0, 1.1]]) {
    const a = kit.upright(at(d, lane));
    a.rotation.y += Math.PI / 2 + turn;
    a.scale.setScalar(size);
    a.add(new T.Mesh(massif, chalk));
  }
  terrace(-300, 236, -1, 37, 17);
  towers(-290, 250, -1, 62, 26, 9, 14);
  towers(-280, 250, -1, 92, 30, 13, 18);

  // Sainte-Dévote. The chapel closes the view at the end of the boulevard.
  const saint = facing(286, -31, 12, 0, 62);
  if (saint) saint.add(chapel(sign));
  kit.tyres(262, 298, -1, 12.4, [red, white], true);
  kit.stand(236, 1, { length: 22, rows: 5, seed: 6, lane: 20, tone: 0x2f6fb5 });

  // Beau Rivage: a stone wall above the harbour and houses against the hill.
  kit.sweep(330, 880, [[-14.2, -.3, 0xd2bd98], [-14.2, 1.9, stone], [-14.4, 2.2, stone], [-15.6, 2.2]], { step: 4 });
  hedge(332, 880, -15.2);
  terrace(338, 880, -1, 26, 17.4);
  towers(340, 900, -1, 50, 25, 7, 12);
  towers(350, 900, -1, 79, 27, 10, 17);
  towers(350, 900, -1, 110, 34, 13, 18);
  kit.avenue(350, 880, 1, 15, (a, i) => i % 3 ? kit.palm(a, 0, 0, .95) : kit.oak(a, 0, 0, .8), { gap: 21, r: 1.2 });
  // The desktop's harbour gallery needs the first plots.
  terrace(native ? 744 : 690, 900, 1, 27, 18, { floors: 3 });
  // Where the harbour side drops away, a balustrade stands level with the road.
  for (let d = 330; d < 880; d += 12) {
    const drop = Math.min(ground(d, 13.3), ground(d + 12, 13.3));
    if (drop > -.9) continue;
    kit.sweep(d, d + 12, [[13.3, x => ground(x, 13.3) - .4, 0xd2bd98], [13.3, .3, white], [13.2, .4, white], [13.8, .4, white], [13.7, .3, 0xd2bd98], [13.7, x => ground(x, 13.7) - .4]], { step: 4, level: true });
    for (let x = 1; x < 12; x += 2) {
      const a = kit.upright(at(d + x, 13.5));
      a.position.y = route.frame(d + x).pos.y;
      place(a, white, bead, 0, .7, 0, .22, .4, .22);
    }
    kit.sweep(d, d + 12, [[13.2, 1, white], [13.2, 1.2, white], [13.8, 1.2, white], [13.8, 1]], { step: 4, level: true });
  }

  // Massenet and Casino Square.
  const grand = facing(985, -28, 8.6, 34);
  if (grand) grandHotel(grand, sign, "HÔTEL DE PARIS");
  const opera = facing(1000, 30, 8, 30);
  if (opera) {
    palazzo(opera, 3, { w: 30, deep: 14, floors: 3, roof: 1, wall: 0xf8dfa8 });
    place(opera, copper, globe, 0, 14, 0, 9, 7, 7);
    cyl(opera, gold, 0, 21.6, 0, .4, 2.6);
  }
  const square = facing(1146, 46, 20, 52, 74);
  if (square) {
    square.add(casino(sign));
    for (const s of both) for (const x of [11, 17, 23]) if (away(square, s * x, -23)) kit.palm(square, s * x, -23, 1.15);
  }
  const park = kit.near(1172, -34, 15);
  if (park) {
    for (const r of [13.4, 9.6]) place(park, r > 10 ? 0xf0dfc0 : moss, pipe, 0, r > 10 ? -.1 : .02, 0, r, .5, r);
    for (let i = 0; i < 12; i++) {
      const u = i * tau / 12;
      place(park, [pink, red, gold, white][i % 4], pellet, 8.2 * Math.cos(u), .5, 8.2 * Math.sin(u), 1.5, .6, 1.5);
      if (i % 3 === 0) kit.palm(park, 11.6 * Math.cos(u), 11.6 * Math.sin(u), 1.05);
    }
    cyl(park, white, 0, .5, 0, 4.6, 1.2);
    luminous(cyl(park, 0x6fd8f5, 0, 1.12, 0, 4.1, .16));
    cyl(park, white, 0, 2, 0, .5, 3);
    cyl(park, white, 0, 3.3, 0, .6, .5, "y", 2.2);
    for (let i = 0; i < 8; i++) for (let j = 0; j < 4; j++) {
      const u = i * tau / 8, r = .5 + j * .85;
      luminous(place(park, 0xc9f3ff, pellet, r * Math.cos(u), 5.3 - j * j * .4, r * Math.sin(u), .24));
    }
  }
  const cafe = facing(1252, -26, 7.5, 21);
  if (cafe) {
    palazzo(cafe, 9, { w: 20, deep: 11, floors: 2, roof: 1, wall: 0xffd9a0 });
    for (let i = -3; i <= 3; i++) kit.umbrella(cafe, i * 2.9, -8.6, i % 2 ? white : red);
    sign(cafe, "CAFÉ DE PARIS", 0, 4.4, -6.1, 11, 1.4, "#8c1f2d");
    kit.crowd(cafe, 0, 0, -7.4, 14, 3);
  }
  kit.stand(1090, -1, { length: 26, rows: 6, seed: 2, tone: gold, seats: red });
  terrace(1284, 1470, -1, 27, 17.4);
  towers(1260, 1480, -1, 54, 25, 7, 12);
  towers(1240, 1500, -1, 84, 28, 11, 16);
  kit.avenue(1270, 1440, 1, 15.4, a => kit.palm(a, 0, 0, 1), { gap: 17, r: 1.4 });
  terrace(1290, 1420, 1, 29, 18, { floors: 3 });

  // The hill above the square, thick with towers, villas and pines.
  terrace(900, 1240, -1, 29, 18, { floors: 4 });
  towers(890, 1250, -1, 56, 24, 7, 11);
  towers(880, 1260, -1, 84, 25, 9, 15);
  towers(870, 1270, -1, 114, 28, 12, 18);
  terrace(1010, 1250, 1, 78, 17, { floors: 3 });
  towers(1240, 1400, 1, 58, 26, 6, 9);
  for (let i = 0; i < 130; i++) {
    const a = kit.upright(kit.plot(880 + (i * 61.8) % 600, (i % 2 ? 1 : -1) * (22 + (i * 23.7) % 84), 2.4));
    if (a) i % 3 ? pine(a, .9 + (i % 5) * .14) : kit.cypress(a, 0, 0, 1.4);
  }

  // Mirabeau, the hairpin under its hotel, and down to Portier.
  terrace(1482, 1540, -1, 30, 17);
  towers(1470, 1560, -1, 56, 25, 8, 12);
  const hotel = kit.upright(kit.near(1985, 52, 14, "road", 40, 48));
  if (hotel) {
    hotel.rotation.y += Math.PI;
    hairpinHotel(hotel, sign, kit);
  }
  kit.avenue(1560, 1700, 1, 15.6, (a, i) => i % 2 ? kit.palm(a, 0, 0, .9) : kit.cypress(a, 0, 0, 1.2), { gap: 13, r: 1.2 });
  terrace(1720, 1820, -1, 28, 18);
  towers(1700, 1800, -1, 54, 25, 8, 13);
  kit.avenue(1850, 1925, -1, 15.4, a => kit.palm(a, 0, 0, 1.05), { gap: 15, r: 1.4 });

  tunnel(1945, 2432);

  // The bright quay after the tunnel, chicane and Tabac.
  kit.avenue(2470, 2690, 1, 15.6, (a, i) => ground(2470 + i * 18, 15.6) > 1.6 ? null : i % 2 ? kit.palm(a, 0, 0, 1) : kit.oak(a, 0, 0, .9), { gap: 18, r: 1.4 });
  terrace(2450, native ? 2560 : 2700, 1, 28, 18.4, { floors: 4 });
  kit.stand(2820, 1, { length: 24, rows: 5, seed: 1, lane: 18.5, roof: false, tone: 0x2f6fb5 });
  kit.stripes(2690, 2786, 1, [0x3a7fc4, white, red], 8.3, 12.2);
  kit.tyres(2694, 2716, -1, 12.6, [red, white], true);
  kit.tyres(3046, 3084, 1, 12.6, [0x2f6fb5, white], true);

  // Port Hercule. Yachts moor stern-to along the whole harbour wall.
  const sea = route.waters()[0].level;
  const float = (d, lane) => {
    const a = at(d, lane);
    delete a.userData.slope;
    a.position.y = sea;
    return a;
  };
  const moor = (d, lane, shape, size = 1, turn = 0) => {
    if (!kit.clear(d, lane, 11 * size)) return;
    const a = float(d, lane);
    a.rotation.y += Math.sign(lane) * Math.PI / 2 + turn;
    place(a, white, shape, 0, 0, 0, size);
    return a;
  };
  for (let d = 2478, i = 0; d < 3690; d += 8.4, i++) {
    if (i % 9 === 8) continue;
    moor(d, -36 - (i % 3) * .8, motorYachts[i % 4], .92 + (i % 4) * .07);
  }
  for (let d = 2500, i = 0; d < 3680; d += 58, i++) {
    const a = moor(d, -74 - (i % 2) * 9, superYacht, 1 + (i % 3) * .12);
    if (!a) continue;
    kit.bunting(a, 0, 5, -14, 0, 12.6, 5, 1.2);
    kit.crowd(a, 0, 5.9, -5.6, 5, i);
  }
  for (let d = 1900, i = 0; d < 3660; d += 47, i++) {
    const base = float(d, -112 - (i % 4) * 14), a = group(base);
    if (!kit.clear(d, -112 - (i % 4) * 14, 12)) continue;
    base.rotation.y += i * 1.3;
    place(a, white, sails[i % 4], 0, 0, 0, 1.25);
    if (i % 3 === 0) {
      moving(a, "sail");
      kit.animate.push(t => { a.position.z = 18 * Math.sin(t * .11 + i); a.position.y = .23 * Math.sin(t * 1.73 + i); });
    }
  }
  // Sun glints.
  for (let i = 0; i < 420; i++) {
    const d = 1900 + (i * 137.5) % 1790, lane = -24 - (i * 61.8) % 130;
    if (!kit.clear(d, lane, 4)) continue;
    const g = luminous(place(float(d, lane), i % 4 ? 0xe9fbff : 0xfff3b8, pellet, 0, .08, 0, .5 + (i % 3) * .3, .03, .16));
    g.rotation.y = i;
  }
  for (const d of [2560, 2900, 3180, 3420, 3620]) kit.gulls(d, -40, 13 + d % 5, 11);

  // A stone arcade holds up the climb above the harbour road. Its top
  // follows the hillside, with terraced gardens and bougainvillea above.
  const inner = d => {
    let lane = 14.8;
    for (const x of [-6, 0, 6]) while (lane < 40 && !kit.clear(d + x, lane, native ? 9.6 : 8.2)) lane += .6;
    // Stand in front of any cliff that starts sooner. The desktop's wider
    // verge leaves less room for the slope up to the next road.
    for (const x of [-6, 0, 6]) for (let near = native ? 9.4 : 13.4; near < lane; near += .3)
      if (ground(d + x, near) > 1.2 && kit.clear(d + x, near, native ? 5.4 : 5)) { lane = near; break; }
    return lane;
  };
  const coursed = kit.bands([0xe0cda6, 0xd3be95], 5);
  const niche = (d, lane, y, wide, h) => {
    const a = kit.upright(at(d, lane - .1));
    a.rotation.y -= Math.PI / 2;
    a.position.y = route.frame(d).pos.y + y;
    box(a, 0x8a7a66, 0, h / 2, 0, wide, h, .26);
    cyl(a, 0x8a7a66, 0, h, 0, wide / 2, .26, "z");
    return a;
  };
  // Twelve metres of masonry from foot to y. A high face is broken by ledges
  // with arched niches between them, and flowers spill along the top.
  function masonry(d, low, foot, y, deep, tint, seed) {
    const face = [], ledges = Math.max(1, Math.round((y(d + 6) - foot(d + 6)) / 4.4));
    for (let j = 0; j < ledges; j++) {
      const up = f => x => foot(x) - .5 + (y(x) - foot(x) + .5) * f;
      face.push([low, up(j / ledges), j % 2 ? 0xdcc9a0 : 0xe4d3ae], [low, up((j + .9) / ledges), white], [x => low(x) - .35, up((j + .9) / ledges), white], [x => low(x) - .35, up((j + 1) / ledges), white]);
      if (ledges > 1) for (const x of [3, 9]) {
        const a = niche(d + x, low(d + x), up(j / ledges)(d + x) + .3, 2.6, (y(d + x) - foot(d + x)) / ledges * .52);
        if ((j + seed) % 3 === 0) place(a, [0xff5fa8, leaf, 0xffc247][(j + x) % 3], clump, 0, .3, -.3, 1.5, .7, .6);
      }
    }
    kit.sweep(d, d + 12, [...face, [low, x => y(x) + .1, 0xf0e2c2], [x => low(x) + .5, x => y(x) + .1, tint], [x => low(x) + deep, x => y(x) + .02]], { step: 4, level: true });
    for (const x of [2, 6, 10]) {
      if ((seed * 5 + x) % 3 === 0 || !kit.clear(d + x, low(d + x) + 1.6, 6)) continue;
      const a = kit.upright(at(d + x, low(d + x) + 1.6));
      a.position.y = route.frame(d + x).pos.y + y(d + x);
      place(a, [0xff5fa8, moss, 0xffc247, leaf, 0xb06ad8][(seed + x) % 5], clump, 0, .3, 0, 1.5, .85, 1.2);
    }
  }
  // Tall arches along the pavement, or stacked galleries under a cliff.
  for (let d = 2448, i = 0; d < 3132; d += 12, i++) {
    const foot = x => Math.max(-.3, Math.min(1.6, ground(x, inner(x)))), top = x => Math.max(foot(x) + 1.4, ground(x, inner(x) + 4.6));
    const high = top(d + 6) - foot(d + 6);
    // A plain core behind the face keeps walkers and stands out of the wall.
    for (const x of [2, 6, 10]) {
      const a = kit.upright(at(d + x, Math.max(inner(d + x - 2), inner(d + x), inner(d + x + 2)) + .5)), h = Math.min(3.4, high) + .3;
      a.position.y = route.frame(d + x).pos.y + foot(d + x) - .5;
      box(a, 0xe0cda6, 0, h / 2, 0, .8, h, 4.2);
    }
    // The desktop's hillside is coarser than the paving, so pave up to the wall.
    if (native) kit.sweep(d, d + 12, [[9.4, .1, slab], [x => 9.4 + (inner(x) - 9.4) * .4, .24, slab], [x => 9.4 + (inner(x) - 9.4) * .7, .3, slab], [inner, .34]], { step: 3 });
    if (high > 9) { masonry(d, inner, foot, top, 4.8, leaf, i); continue; }
    const over = y => x => top(x) + y, edge = (out, y) => [x => inner(x) + out, y];
    kit.sweep(d, d + 12, [[...edge(0, x => foot(x) - .6), coursed], [...edge(0, x => (foot(x) + top(x)) / 2), 0xeadab8], [...edge(0, top), white], [...edge(-.2, over(.35)), white], [...edge(.8, over(.35)), leaf], [...edge(1.2, over(.9)), moss], [...edge(2.6, over(.7)), leaf], edge(4.8, over(0))], { step: 4, level: true });
    if (high < 4) continue;
    for (const x of [2, 8]) {
      const a = niche(d + x, inner(d + x), foot(d + x), 4.4, (top(d + x) - foot(d + x)) * .6);
      if ((i + x) % 3 === 0) box(a, 0x9a4a35, 0, 1.5, -.1, 2.6, 3, .3);
    }
  }
  // Drystone terraces step up from there to the road above.
  for (let k = 0; k < 7; k++) for (let d = 2448; d < 3132; d += 12) {
    const rise = 4.4, low = x => inner(x) + 4.6 + k * rise, foot = x => ground(x, low(x)), y = x => ground(x, low(x) + rise);
    if ([0, 6, 12].every(x => kit.clear(d + x, low(d + x), 11) && kit.clear(d + x, low(d + x) + rise, 11)) && y(d + 6) - foot(d + 6) > .7)
      masonry(d, low, foot, y, rise + .2, [leaf, 0x6fae4d, 0x9fbf5a, moss][(k + d / 12) % 4], k + d / 12);
  }
  if (!native) for (let i = 0; i < 90; i++) {
    const d = 2440 + (i * 97.3) % 600, lane = 18 + (i * 5.7) % 24, a = kit.upright(kit.plot(d, lane, 1.4));
    if (!a) continue;
    if (i % 4 === 1) kit.cypress(a, 0, 0, 1.1);
    else place(a, [0xff5fa8, leaf, 0xffc247, 0xf0457f, moss][i % 5], clump, 0, .5, 0, 1.7, 1.2, 1.5);
  }

  // Swimming pool between the pits and the harbour.
  const swim = kit.near(3376, 27, 13.4, "road", 40, 58);
  if (swim) pool(swim, sign, kit);
  kit.stripes(3452, 3512, -1, [0x35c5ee, white, 0x35c5ee], 8.3, 12.4);
  kit.stripes(3262, 3300, 1, [0x35c5ee, white, 0x35c5ee], 8.3, 12.4);
  kit.stand(3590, 1, { length: 34, rows: 7, seed: 3, tone: red, seats: 0x3a8fd0 });
  kit.footbridge(3150, "PEANUT POWER");
  kit.avenue(3100, 3700, -1, 14.6, a => kit.palm(a, 0, 0, .9), { gap: 27, r: 1 });

  // Paddock behind the pits: transporters, awnings and a row of trees.
  for (let d = -80, i = 0; d < 190; d += 20, i++) {
    const a = kit.upright(kit.plot(d, 40, 4, "road", 16));
    if (!a) continue;
    const tint = [red, 0x2f6fb5, gold, 0x2e9b8c, white][i % 5];
    box(a, tint, 0, 2.6, 0, 13, 3.6, 3);
    box(a, white, 0, 3, 0, 13.1, .5, 3.1);
    box(a, tint, 8, 2, 0, 2.6, 2.6, 2.8);
    box(a, glass, 9.2, 2.5, 0, .4, 1, 2.4);
    for (const x of [-5, -3.4, 4.6, 8]) for (const z of both) cyl(a, ink, x, .6, z * 1.2, .6, .5, "z");
  }
  for (const [d0, d1, lane] of [[3100, 3300, 17], [3420, 3560, 18], [3640, 3700, 17], [3960, 4240, 17], [262, 292, 19]])
    kit.avenue(d0, d1, 1, lane, (a, i) => {
      if (i % 3 === 0) return kit.palm(kit.upright(a), 0, 0, 1.05);
      if (i % 3 === 1) return kit.plane(kit.upright(a), 0, 0, .8);
      for (const x of [-1.6, 0, 1.6]) place(a, [pink, red, gold, white][(i + x + 2 | 0) % 4], clump, x, .4, 0, 1.2, .8, 1.2);
    }, { gap: 11, r: 1.8 });
  for (let i = 0; i < 70; i++) {
    const a = kit.upright(kit.plot(3060 + (i * 71.7) % 1000, 20 + (i * 8.3) % 34, 2.2));
    if (a) i % 4 ? place(a, [leaf, moss, 0xff7fb0, 0x4fa552, gold][i % 5], clump, 0, .5, 0, 2, 1.3, 1.8) : kit.oak(a, 0, 0, .8);
  }

  // La Rascasse, with the old town on its rock across the water.
  if (diner) rascasse(diner, sign, kit);
  const cliff = kit.upright(kit.near(3772, -92, 46, "road", 60));
  if (cliff) palaceRock(cliff, kit);
  terrace(3862, 3990, -1, 29, 17.4);
  towers(3850, 4000, -1, 56, 26, 8, 13);
  towers(3850, 4000, -1, 86, 30, 12, 16);
  kit.tyres(3716, 3770, -1, 12.6, [red, white], true);
  kit.gantry(3700, "PAINT CUP", { tone: 0x2f6fb5, color: "#1c4f8f" });

  // Gardens fill whatever ground is left between the houses.
  garden(1250, 1480, -1, 17, 110, 60);
  garden(1470, 1560, -1, 17, 90, 40);
  garden(1010, 1270, 1, 17, 90, 90);
  parterre(1016, 1090, 1);
  parterre(1262, 1300, 1);
  parterre(1440, 1480, -1);
  parterre(1600, 1700, 1);
  parterre(1790, 1930, -1);
  garden(1000, 1120, 1, 18, 62, 70);
  garden(1560, 1900, -1, 17, 90, 90);
  garden(1560, 1930, 1, 17, 60, 60);
  garden(230, 330, -1, 17, 90, 40);
  garden(3030, 3130, 1, 17, 60, 46);
  garden(2600, 2840, 1, 17, 60, 60);
  garden(3780, 4000, -1, 17, 70, 40);
  // Clipped hedges in long waves with flowers between, like the casino lawns.
  function parterre(d0, d1, s) {
    for (let row = 0; row < 5; row++) for (let d = d0; d < d1; d += 8) {
      const lane = s * (17.5 + row * 4.4), wave = x => lane + 1.1 * Math.sin(x * .16 + row);
      if (![0, 4, 8].every(x => kit.clear(d + x, lane, 5.5))) continue;
      const tint = [leaf, 0xff7fb0, moss, 0xffc247, 0xf6f0e4][row];
      kit.sweep(d, d + 8, [[x => wave(x) - .9, -.1, tint], [x => wave(x) - .7, .7, tint], [x => wave(x) + .7, .7, tint], [x => wave(x) + .9, -.1]], { step: 2 });
    }
  }
  function garden(d0, d1, s, near, far, count) {
    for (let i = 0; i < count; i++) {
      const lane = near + (i * 23.7 + 3) % (far - near), a = kit.upright(kit.plot(d0 + (i * 61.8) % (d1 - d0), s * lane, i % 3 ? 1.9 : 2.8));
      if (!a) continue;
      const size = .85 + (i % 5) * .1;
      if (i % 3 === 0) (i % 2 ? pine : kit.oak)(a, i % 2 ? size : 0, 0, size);
      else if (i % 3 === 1 && i % 2) kit.cypress(a, 0, 0, 1.2 * size);
      else for (const x of [-1.2, .3, 1.5]) place(a, [leaf, 0xff7fb0, moss, gold, 0x4fa552, white][(i + (x > 0 ? 1 : 0)) % 6], clump, x, .3, x * .5, 1.5, 1, 1.4);
    }
  }

  // Street lamps, flower tubs and boards along the pavements.
  for (let d = 6, i = 0; d < length; d += 26, i++) for (const s of both) {
    if (d > 1930 && d < 2446 || !kit.clear(d, s * 14, 4.6) || (s < 0 && d < 240) || ground(d, s * 13.9) > 1.4) continue;
    const a = kit.upright(at(d, s * 13.9));
    place(a, white, lamp, 0, 0, 0);
    for (const x of both) luminous(place(a, 0xfff2c4, bead, x * .85, 5.9, 0, .36, .46, .36));
    if (i % 2 && ground(d + 13, s * 14) < 1.4) place(at(d + 13, s * 14), white, tubs[(i + s + 1) % 2], 0, 0, 0).rotation.y = Math.PI / 2;
  }
  for (const [d, s, k] of [[330, -1, 0], [400, 1, 1], [520, -1, 2], [640, 1, 3], [760, -1, 0], [850, 1, 1], [1060, 1, 2], [1290, -1, 3], [1400, 1, 0], [1500, -1, 1],
    [1590, 1, 2], [1740, -1, 3], [1836, -1, 0], [2500, 1, 1], [2590, 1, 2], [2660, -1, 3], [2880, 1, 0], [2960, 1, 1], [3070, 1, 2], [3200, 1, 3], [3340, -1, 0], [3430, 1, 1], [3560, 1, 2], [3650, -1, 3], [3870, -1, 0], [3950, -1, 1], [4060, 1, 2]])
    if (kit.clear(d, s * 12.6, 4) && ground(d, s * 12.6) < 1.4) kit.banner(d, s, ["PAINT CUP", "PEANUT POWER", "TURBO PUPS", "SPLASH"][k], ["#1767c7", "#c2263f", "#1f8a5f", "#e07b12"][k]);

  for (const [d, s] of [[250, -1], [420, 1], [820, 1], [1215, -1], [1520, 1], [1635, -1], [1880, 1], [2640, 1], [3030, -1], [3315, 1], [3530, -1], [3800, -1], [3960, 1]])
    kit.marshal(d, s, d % 4 ? gold : 0x35b06a);
  for (const [d, s] of [[256, -1], [1478, -1], [2694, 1], [3040, 1], [3720, -1]]) kit.boards(d, s, red);
  kit.screen(212, -1, "GO GO GO", { lane: 20 });
  kit.screen(1190, 1, "MONACO", { lane: 24 });
  kit.crane(290, 1);
  kit.crane(1660, -1);
  kit.crane(3080, -1);
  kit.cart(300, 1, "medic");
  kit.cart(2745, 1, "tow");
  kit.cart(3110, 1, "car");
  kit.helicopter(3240, -60, 34, 46, red);
  kit.blimp(3000, -120, 46, red);
  kit.balloon(640, 60, 26, [red, white]);
  kit.balloon(1330, 62, 20, [gold, white, red]);

  function tunnel(d0, d1) {
    const w = 13.6, shade = kit.bands([0xf6e6c4, 0xeddab4], 6);
    // Unlit paint keeps the inside bright. Inland wall, vault, seaside beam.
    kit.sweep(d0, d1, [[w, -1.5, 0xc9b48e], [w, .9, 0x3a7fc4], [w, 1.5, white], [w, 2.1, shade], [w, 6.4, 0xe6d2aa],
      [w - 1.9, 9.2, 0xd9c49b], [w - 6, 11, 0xcdb68c], [0, 11.6, 0xcdb68c], [6 - w, 11, 0xd9c49b], [1.9 - w, 9.2, 0xe6d2aa], [-w, 7.4]],
    { step: 6, level: true, lit: true });
    // Outside: beam, planted roof and the retaining wall on the hill side.
    kit.sweep(d0, d1, [[-w, 7.4, stone], [-w - .9, 7.4, white], [-w - .9, 9.4, 0xf2e2c2], [-w - .3, 12.6, moss], [0, 13.4, leaf], [w + 2, 13.4, stone], [w + 2, -2]], { step: 6, level: true });
    kit.sweep(d0, d1, [[-w + .5, -.4, white], [-w + .5, 1, red], [-w, 1.16, white], [-w - .3, -4]], { step: 6, level: true });
    for (let d = d0 + 4; d < d1; d += 9) {
      const a = kit.upright(at(d, -w));
      a.position.y = route.frame(d).pos.y;
      box(a, 0xf6e6c4, 0, 2.6, 0, .8, 10, 1.2);
      box(a, white, 0, 7, 0, 1.2, .5, 1.9);
      box(a, white, 0, 1.2, 0, 1.2, .5, 1.9);
    }
    for (let d = d0 + 3; d < d1; d += 7) {
      const a = at(d);
      for (const s of both) lit(a, 0xfff6cf, s * 3.1, 10.85, 0, .8, .2, 3.4);
      if (Math.round((d - d0) / 7) % 2) continue;
      const lamp = at(d, w - .3);
      lit(lamp, 0xffe08a, 0, 4.6, 0, .3, .8, 1.5);
    }
    // Chevrons lead round the bend.
    for (let d = d0 + 30; d < d1 - 20; d += 24) {
      const a = at(d, w - .16);
      for (const e of both) for (const k of [0, 1.4]) lit(a, red, 0, 3.2 + e * .5, k, .12, 1.36, .5).rotation.x = e * .72;
    }
    for (const [d, dir] of [[d0, -1], [d1, 1]]) {
      const a = at(d), half = across(w) / (native ? 1.7476 : 1);
      for (const s of both) {
        box(a, stone, s * (half + 1.3), 6.6, dir * -.4, 2.6, 17, 2.4);
        box(a, white, s * (half + 1.3), 15.3, dir * -.4, 3.1, .6, 2.9);
        for (let y = 0; y < 7; y++) box(a, y % 2 ? white : stone, s * (half + .9), y * 2 + .6, dir * .9, 1.9, 1, .3);
      }
      const arc = [[-half, 7.6], [1.9 - half, 9.2], [6 - half, 11], [0, 11.6], [half - 6, 11], [half - 1.9, 9.2], [half, 7.6]];
      for (let i = 1; i < arc.length; i++) {
        const [x0, y0] = arc[i - 1], [x1, y1] = arc[i], low = (y0 + y1) / 2;
        box(a, 0xf2e2c2, (x0 + x1) / 2, (low + 15) / 2, 0, x1 - x0 + .05, 15 - low, 1.6);
        beam(a, white, x0, y0, dir * .86, x1, y1, dir * .86, .7);
      }
      box(a, white, 0, 15.3, 0, half * 2 + .4, .6, 2.4);
      if (dir < 0) sign(a, "TUNNEL", 0, 13.3, -.95, 12, 2.1, "#1c4f8f");
      for (let i = -3; i <= 3; i++) kit.flag(a, i * half / 3.4, 15.5, 0, [red, white, gold][(i + 3) % 3], 3, 1.8);
    }
    for (let d = d0 + 12, i = 0; d < d1 - 8; d += 13, i++) {
      const a = at(d, i % 2 ? -7 : 5);
      delete a.userData.slope;
      a.position.y = route.frame(d).pos.y + 13.2;
      if (i % 3) kit.palm(a, 0, 0, .8); else place(a, [pink, moss, gold][i % 3], clump, 0, .4, 0, 2, 1.2, 2);
    }
  }
}
