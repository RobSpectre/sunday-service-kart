// Interlagos: an old bowl between two lakes, with the city stacked on every
// hillside. Anticlockwise, dropping through the S and climbing to the line.
import * as T from "three";
import { group, box, ball, cyl, luminous } from "./scenery-parts.js";
import { moving, tau, both } from "./cosmo-parts.js";
import { beam } from "./landmark-parts.js";
import { spectators } from "./scenery.js";
import { bake, stamp, gem, bead, fans, rake, highrise, survey, ground, shore, rim } from "./gp-forms.js";
import { verge, crown, picnics, tent, broadleaf } from "./gp-verge.js";

const white = 0xfbf8ee, concrete = 0xcfc8b8, shade = 0xaea792, ink = 0x26313a, glass = 0x3b6b83;
const green = 0x139a4b, leaf = 0x3f9d3f, yellow = 0xffd21f, blue = 0x1f57b8, sky = 0x4fb4e8, red = 0xe8483a;
const pink = 0xff7fae, orange = 0xff8a2a, wood = 0x8d5b38, steel = 0x9aa7ad, violet = 0x8a5cd0, mint = 0x59cfa8;
const shirts = [yellow, yellow, green, yellow, green, white, blue, 0xffe36b, 0x2fb765];
const bounds = [-63, 598, -292, 748];
const bay = 12;

// Raw concrete terraces, wide steps, and a deep curved canopy on fins.
function concreteBay(seed, covered) {
  return bake(a => {
    const w = bay + .04, seats = [yellow, green, blue];
    box(a, white, 0, 1, 0, w, 4, .7);
    for (let i = 0; i < 6; i++) box(a, [green, yellow][i % 2], (i - 2.5) * 2, 1.5, -.4, 2, 1.3, .14);
    let [y, z] = rake(a, { width: w, rows: 11, y: 2.6, z: 1.2, step: concrete, seats, shirts: shirts.slice(seed) });
    box(a, concrete, 0, y / 2, z + .7, w, y + 2.4, 1);
    if (!covered) {
      for (const x of both) beam(a, shade, x * 4, y, z + 1, x * 4, -2, z + 6, .7);
      for (let i = -1; i <= 1; i++) {
        cyl(a, steel, i * 4.2, y + 2.2, z + .6, .1, 5);
        box(a, [yellow, green, blue][i + 1], i * 4.2 + 1.1, y + 4, z + .6, 2, 1.3, .1).rotation.y = .3 * i;
      }
      return;
    }
    box(a, shade, 0, y + 1.6, z + 2, w, 3.4, 2);
    [y, z] = rake(a, { width: w, rows: 12, y: y + 3.4, z: z + .8, rise: .84, run: .92, step: concrete, seats: [green, yellow, blue], shirts });
    box(a, concrete, 0, y / 2, z + 1.4, w, y + 3, 1.6);
    const point = t => [31.5 - 3.4 * (1 - t) ** 2 - 5.6 * t ** 3, z + 4 - t * (z + 6)];
    for (const x of [-3, 3]) {
      box(a, concrete, x, y / 2 + 2, z + 3.4, 1.1, y + 8, 3.4);
      for (let i = 0; i < 6; i++) {
        const p = point(i / 6), q = point((i + 1) / 6);
        beam(a, shade, x, p[0] - .9, p[1], x, q[0] - .9, q[1], .9 - i * .08);
      }
    }
    for (let i = 0; i < 9; i++) {
      const p = point(i / 9), q = point((i + 1) / 9);
      const m = beam(a, i === 8 ? yellow : i % 2 ? 0xe9e3d3 : white, 0, p[0], p[1], 0, q[0], q[1], .5);
      m.scale.x = w;
    }
  });
}
const covered = [0, 1, 2].map(i => concreteBay(i, true)), terraces = [0, 1, 2].map(i => concreteBay(i, false));
const pitTones = [green, yellow, blue, red, sky, orange, mint, violet];
const pitBays = pitTones.map((tone, i) => bake(a => {
  const w = bay + .04;
  box(a, white, 0, 4.4, 9, w, 11, 14);
  for (let k = -2; k <= 2; k++) box(a, k % 2 ? tone : glass, k * 2.4, 6, 16.1, 1.8, 4, .3);
  box(a, tone, 0, 2, 16.1, w, 2, .3);
  box(a, ink, 0, 2, 1.8, 9.8, 4.4, .4);
  box(a, tone, 0, 4.6, 1.4, 11.2, .9, .8);
  box(a, white, 0, 5.8, -.4, w, .5, 5);
  box(a, glass, 0, 8, 1.6, w, 3.6, .5);
  for (let k = -2; k <= 2; k++) box(a, white, k * 2.4, 8, 1.2, .24, 3.6, .3);
  box(a, yellow, 0, 6.9, -2.8, w, .3, .24);
  fans(a, 0, 6.05, -2, w - 1, i, shirts);
  // Barrel roofs, one over each garage.
  for (let k = 0; k < 7; k++) {
    const t = (k + .5) / 7 * Math.PI;
    box(a, k % 2 ? 0xf6f1df : white, -5.9 * Math.cos(t), 10 + 2.5 * Math.sin(t), 5, 2.9, .36, 20).rotation.z = Math.atan2(2.5 * Math.cos(t), 5.9 * Math.sin(t));
  }
  for (const k of both) {
    box(a, white, k * 2.8, 1, -1.2, 1.9, .7, 3.6);
    box(a, tone, k * 2.8, 1.5, -.8, 1, .5, 1.8);
    for (const e of both) for (const z of both) cyl(a, 0x20252e, k * 2.8 + e * .95, .6, -1.2 + z * 1.2, .5, .4, "x");
  }
}));
const controlTower = bake(a => {
  box(a, white, 0, 13, 0, 8, 28, 8);
  box(a, green, -3, 13, -4.1, 1.4, 28, .4);
  box(a, yellow, -1.4, 13, -4.1, 1.4, 28, .4);
  for (const y of [21, 26, 31]) {
    cyl(a, glass, 0, y, 0, 8.6, 3.2);
    cyl(a, white, 0, y + 2.2, 0, 9.6, 1);
  }
  cyl(a, steel, 0, 37, 0, .2, 10);
});

// Hillside homes: bright blocks with roof gardens, blue tanks and washing.
const paints = [0xff8f5a, 0x4fc0c9, 0xffcf4a, 0xf0698f, 0x7ac86b, 0x5a8fe0, 0xd98cd6, 0xffa9a0, 0xf6efe0, 0xe0603e, 0x62c9a4, 0xb58bea];
const homes = paints.map((paint, i) => bake(a => {
  const w = 7 + (i * 3) % 3 * .7, h = i % 3 === 0 ? 7.4 : i % 3 === 1 ? 4.4 : 6.2, d = 7;
  const trim = [white, yellow, blue, white, 0xffe9c0][i % 5], pane = [0x35566b, 0x44758c, 0x2f4d63][i % 3];
  box(a, paint, 0, h / 2 - 3, 0, w, h + 6, d);
  box(a, trim, 0, h, 0, w + .4, .5, d + .4);
  const floors = h > 5 ? 2 : 1;
  for (let f = 0; f < floors; f++) for (const s of both) {
    const y = 1.9 + f * 3.1, door = !f && s > 0;
    box(a, trim, s * w * .24, door ? 1.4 : y, -d / 2, 1.9, door ? 2.9 : 1.9, .24);
    box(a, door ? [green, blue, red, wood][i % 4] : pane, s * w * .24, door ? 1.3 : y, -d / 2 - .1, 1.4, door ? 2.6 : 1.4, .2);
    box(a, trim, s * w / 2, y, 0, .24, 1.8, 2.2);
    box(a, pane, s * (w / 2 + .1), y, 0, .2, 1.4, 1.7);
  }
  if (i % 3 !== 1) {
    cyl(a, 0x3f8fd6, w * .22, h + 1.2, 1.6, 1.1, 1.8);
    cyl(a, 0x2f6fb0, w * .22, h + 2.2, 1.6, 1.2, .3);
  }
  if (i % 2) for (let k = 0; k < 6; k++) gem(a, k % 3 ? leaf : [pink, yellow, orange][k % 2], -w * .36 + k * .7, h + .7, -d * .38, .6, .7, .5);
  if (i % 4 === 0) {
    for (const s of both) box(a, steel, s * w * .4, h + 1.3, -1, .12, 2.4, .12);
    for (let k = 0; k < 5; k++) box(a, [white, red, sky, yellow, green][k], (k - 2) * 1.1, h + 1.8, -1, .8, 1, .08);
  }
  if (i % 4 === 2) {
    cyl(a, 0xdfe5e8, -w * .25, h + 1.2, 1, .9, .16, "z", .4);
    box(a, steel, -w * .25, h + .6, 1.2, .12, 1.2, .12);
  }
  // A narrow balcony with flower pots.
  if (floors > 1 && i % 2 === 0) {
    box(a, trim, 0, 3.5, -d / 2 - .8, w * .9, .24, 1.7);
    box(a, [blue, green, red][i % 3], 0, 4.2, -d / 2 - 1.6, w * .9, .16, .14);
    for (let k = -2; k <= 2; k++) box(a, trim, k * w * .2, 3.9, -d / 2 - 1.6, .12, .8, .12);
  }
}));

const towers = [
  highrise({ w: 17, h: 66, d: 15, wall: 0xf1e4d2, glass: 0x7b8fa0, trim: 0xffffff, style: 2 }),
  highrise({ w: 14, h: 84, d: 14, wall: 0xd8c4ac, glass: 0x718a9e, trim: 0xf5ead8 }),
  highrise({ w: 20, h: 54, d: 16, wall: 0xcfd6d4, glass: 0x6f93a6, trim: 0xf4f0e4, style: 1 }),
  highrise({ w: 12, h: 74, d: 18, wall: 0xe8b99a, glass: 0x7d8a94, trim: 0xfff3df, style: 2 }),
  highrise({ w: 24, h: 44, d: 14, wall: 0xf4efe2, glass: 0x86a0ac, trim: 0x9fb6a8 }),
];
// The wavy apartment block and the stepped tower with a mast.
const wave = bake(a => {
  const n = 26, at = i => [(i - n / 2) * 2.9, 11 * Math.sin(i / n * tau)];
  for (let i = 0; i < n; i++) {
    const [x, z] = at(i), [u, w] = at(i + 1), g = group(a, (x + u) / 2, 0, (z + w) / 2);
    g.rotation.y = -Math.atan2(w - z, u - x);
    box(g, 0x8a9aa0, 0, 24, 0, Math.hypot(u - x, w - z) + .3, 50, 12);
    for (let y = 3; y < 49; y += 3) box(g, y % 2 ? 0xf6efe0 : 0xe7ddca, 0, y, 0, Math.hypot(u - x, w - z) + .5, 1.1, 15);
  }
});
const spire = bake(a => {
  for (let i = 0; i < 6; i++) {
    const w = 26 - i * 3.6, y = 22 + i * 15;
    box(a, 0xf3ead9, 0, y - 8, 0, w, 24, w);
    for (const s of both) for (let k = -2; k <= 2; k++) {
      box(a, 0x8195a2, k * w * .17, y - 8, s * w / 2, w * .07, 20, .4);
      box(a, 0x8195a2, s * w / 2, y - 8, k * w * .17, .4, 20, w * .07);
    }
  }
  cyl(a, 0xf3ead9, 0, 110, 0, 2.6, 28);
  cyl(a, steel, 0, 134, 0, .4, 24);
  box(a, yellow, 3, 144, 0, 6, 3.6, .3);
});
// The cable-stayed bridge: a crossed mast with two fans of yellow stays.
const estaiada = bake(a => {
  for (const s of both) {
    beam(a, 0xd9d4c6, s * 17, -6, 0, -s * 13, 96, 0, 5);
    box(a, 0xb9b4a6, 0, 14 + (s > 0 ? 9 : 0), s * 3, 200, 2.2, 11);
    box(a, white, 0, 15.6 + (s > 0 ? 9 : 0), s * 3 - 5.4, 200, 1, .5);
    for (const e of both) for (let i = 0; i < 15; i++) {
      const y = 48 + i * 3, x = -s * (13 - (96 - y) * .29) * (y > 40 ? 1 : -1);
      beam(a, 0xffc928, x, y, s * 1.5, e * (18 + i * 5.6), 15 + (s > 0 ? 9 : 0), s * 6, .34);
    }
  }
  box(a, 0xd9d4c6, 0, 30, 0, 14, 3, 5);
  for (const x of [-80, -48, 48, 80]) box(a, 0xc7c1b2, x, 6, 0, 3.4, 22, 9);
});

const ipe = bake(a => {
  beam(a, 0x6f5747, 0, -.6, 0, .3, 5, 0, .7);
  for (let i = 0; i < 4; i++) beam(a, 0x6f5747, .2, 4, 0, 2.3 * Math.cos(i * 1.7), 7.4, 2.3 * Math.sin(i * 1.7), .3);
  for (let i = 0; i < 9; i++) {
    const t = i * 2.4, r = 2.8 * Math.sqrt(i / 9), y = 7.6 + 1.7 * (1 - i / 9) + .4 * Math.sin(i * 3);
    crown(a, [0xffd21f, 0xffe04d, 0xf7b90f][i % 3], r * Math.cos(t), y, r * Math.sin(t), 1.9, 1.4);
  }
  for (let i = 0; i < 14; i++) gem(a, i % 2 ? 0xffe04d : 0xfff08a, 4 * Math.cos(i * 2.4) * Math.sqrt(i / 14), .05, 4 * Math.sin(i * 2.4) * Math.sqrt(i / 14), .3, .05, .3);
});
// Parana pine: a bare trunk under a candelabra of upturned arms.
const araucaria = bake(a => {
  cyl(a, 0x6b4b35, 0, 6, 0, .52, 14, "y", .3);
  for (let tier = 0; tier < 3; tier++) {
    const n = 8 - tier, y = 9.4 + tier * 1.7, r = 4.6 - tier * 1.1;
    for (let i = 0; i < n; i++) {
      const t = (i + tier * .4) / n * tau, c = Math.cos(t), s = Math.sin(t);
      if (i % 2) beam(a, 0x5b4632, 0, y - .5, 0, r * c * .9, y + .7, r * s * .9, .2);
      gem(a, tier % 2 ? 0x2d7a45 : 0x22683c, r * c, y + 1, r * s, 1.42, .85, 1.42);
      if (tier < 2) gem(a, 0x3b8c4d, r * c * .55, y + .5, r * s * .55, .8, .5, .8);
    }
  }
  gem(a, 0x2d7a45, 0, 14.6, 0, 1.6, 1, 1.6);
});
const palm = bake(a => {
  for (let i = 0; i < 6; i++) beam(a, i % 2 ? 0xa58a68 : 0x947a5a, .05 * i * i, i * 1.9 - .4, 0, .05 * (i + 1) ** 2, i * 1.9 + 1.5, 0, .5 - i * .03);
  const x = 1.8, y = 11;
  for (let i = 0; i < 10; i++) {
    const t = i / 10 * tau, c = Math.cos(t), s = Math.sin(t), low = i % 2 ? .8 : 0;
    const p = u => [x + 4.4 * u * c, y + 1.4 * u - (2.8 + low) * u * u, 4.4 * u * s];
    for (let k = 0; k < 3; k++) {
      const m = beam(a, [0x2f9446, 0x54ad45, 0x7dc24d][(i + k) % 3], ...p(k / 3), ...p((k + 1) / 3), .16);
      m.scale.x = [1.1, 1.3, .7][k];
    }
  }
  for (let i = 0; i < 4; i++) gem(a, 0x7a5a30, x + .5 * Math.cos(i * 1.6), y - .5, .5 * Math.sin(i * 1.6), .36);
});
const orangeTree = bake(a => {
  cyl(a, 0x6f5140, 0, 1.2, 0, .3, 3.4);
  for (let i = 0; i < 5; i++) ball(a, i % 2 ? 0x3d9440 : 0x2f8038, i ? 1.3 * Math.cos(i * 1.57) : 0, 3.7 + (i ? 0 : .9), i ? 1.3 * Math.sin(i * 1.57) : 0, 1.7, 1.5, 1.7);
  for (let i = 0; i < 16; i++) {
    const t = i * 2.4, y = 2.7 + (i * 7 % 16) / 16 * 2.8, r = 2.7 * Math.sqrt(1 - ((y - 3.9) / 2.4) ** 2);
    gem(a, orange, r * Math.cos(t), y, r * Math.sin(t), .34);
  }
});
const reeds = bake(a => {
  for (let i = 0; i < 16; i++) {
    const x = 1.8 * Math.cos(i * 2.4) * Math.sqrt(i / 16), z = 1.8 * Math.sin(i * 2.4) * Math.sqrt(i / 16), h = 2 + (i * 5 % 7) * .24;
    beam(a, i % 2 ? 0x6fa548 : 0x9ab85a, x, -.6, z, x * 1.2, h, z * 1.2, .1);
    if (i % 3 === 0) cyl(a, 0x7a4a28, x * 1.2, h, z * 1.2, .16, .8);
  }
});
const egret = bake(a => {
  for (const s of both) cyl(a, ink, s * .2, .6, 0, .05, 1.5);
  ball(a, white, 0, 1.7, .2, .5, .5, .95);
  beam(a, white, 0, 1.9, -.5, 0, 2.7, -.8, .2);
  beam(a, white, 0, 2.7, -.8, 0, 3.4, -.5, .17);
  ball(a, white, 0, 3.5, -.6, .22, .2, .3);
  beam(a, yellow, 0, 3.5, -.8, 0, 3.4, -1.4, .1);
});
export function capybara(hat = true) {
  return bake(a => {
    const fur = 0xa8703f, dark = 0x7a4d2b;
    ball(a, fur, 0, 1.35, .3, .92, .86, 1.5);
    ball(a, 0xb67f4b, 0, 1.95, -1.3, .58, .58, .8);
    ball(a, dark, 0, 1.8, -2, .46, .42, .36);
    for (const s of both) {
      for (const z of [-.7, 1.2]) cyl(a, dark, s * .5, .4, z, .24, 1);
      ball(a, dark, s * .42, 2.45, -1, .19, .2, .12);
      gem(a, ink, s * .52, 2.12, -1.62, .11);
      gem(a, 0xffa28f, s * .5, 1.8, -1.72, .14);
    }
    if (hat) {
      ball(a, orange, 0, 2.7, -1.25, .34);
      gem(a, leaf, .1, 3.06, -1.25, .24, .1, .14);
    }
  });
}
const capys = [capybara(true), capybara(false)];
// ground gives the height under each animal, as the banks are steep.
const capyFamily = (a, ground = () => 0) => {
  for (const [i, [x, z, s, yaw]] of [[0, 0, 1.4, .3], [3.6, 1, 1.25, -.4], [-3.4, .8, .8, 1], [1.4, -3, .7, .2], [-1.2, -2.8, .64, -.7]].entries()) {
    const g = group(a, x, ground(x, z), z);
    g.rotation.y = yaw;
    stamp(g, capys[i % 2], 0, 0, 0, s);
  }
};

// Bico de Pato is the duck's beak, so its duck sits inside the hairpin.
export function duck() {
  const a = group();
  ball(a, yellow, 0, 4.6, 1.2, 5.6, 4.5, 7);
  ball(a, 0xffe050, 0, 10.6, -3, 3.9, 3.8, 3.8);
  ball(a, yellow, 0, 7.4, 7.6, 2, 1.7, 2.8).rotation.x = .6;
  ball(a, orange, 0, 10.2, -6.9, 2.5, .62, 2.1);
  ball(a, 0xf06a1a, 0, 9.5, -6.5, 2.1, .5, 1.7);
  for (const s of both) {
    ball(a, 0xffe050, s * 5, 5.2, 1.8, 1.4, 2.9, 4.6).rotation.x = .22;
    ball(a, white, s * 1.75, 11.9, -5.9, .9, 1.05, .5);
    ball(a, ink, s * 1.7, 11.9, -6.3, .5, .66, .3);
    ball(a, white, s * 1.5, 12.2, -6.6, .2);
    ball(a, 0xff9c8a, s * 3, 10, -5.2, .7, .5, .5);
  }
  cyl(a, green, 0, 7.7, -2.2, 3.7, 1, "y", 3.4);
  ball(a, blue, 0, 7.4, -5.8, .9);
  cyl(a, green, 0, 14.2, -2.8, 2.7, .7);
  cyl(a, green, 0, 14.4, -5, 2.4, .3);
  ball(a, green, 0, 14.5, -2.8, 2.6, 1.7, 2.6);
  ball(a, yellow, 0, 16.2, -2.8, .5);
  cyl(a, 0x5fc7e8, 0, .5, .6, 8.6, 1);
  cyl(a, white, 0, .2, .6, 9.2, .9);
  return a;
}
export function toucan() {
  const a = group();
  ball(a, ink, 0, 0, 0, 4.4, 5.6, 4);
  ball(a, white, 0, 2, -2.2, 3, 3, 2.4);
  ball(a, ink, 0, 6.2, -.6, 3.2, 3, 3);
  for (const s of both) {
    ball(a, 0x47b7f0, s * 2, 6.7, -2.4, 1.1, 1.1, .7);
    ball(a, ink, s * 2.05, 6.7, -3, .55, .6, .3);
    ball(a, white, s * 1.95, 6.95, -3.25, .2);
    ball(a, 0x35414c, s * 4.3, -.4, .6, 1, 3.8, 2.6).rotation.z = s * .24;
    ball(a, 0x47b7f0, s * 1.5, -5.4, -1.2, .8, .6, 1.4);
  }
  for (let i = 0; i < 7; i++) {
    const t = i / 6;
    ball(a, [yellow, yellow, orange, orange, orange, red, ink][i], 0, 5.8 - 2.6 * t * t, -3.4 - 5.6 * t, 1.1 - .45 * t, 1.6 - .9 * t, 1.3);
  }
  for (let i = -1; i <= 1; i++) ball(a, i ? ink : red, i * 1.3, -5.6, 3.6, .9, .6, 3.4).rotation.x = -.5;
  return a;
}

// Samba: drummers in a row and dancers under big feathered headdresses.
const drummer = i => bake(a => {
  const tone = [green, yellow, blue][i % 3];
  box(a, white, 0, .5, 0, .6, 1, .4);
  box(a, tone, 0, 1.4, 0, .74, .9, .5);
  ball(a, [0x8a5434, 0xc98850, 0x5f3a26][i % 3], 0, 2.2, 0, .36);
  cyl(a, white, 0, 2.52, 0, .5, .14);
  cyl(a, tone, 0, 2.66, 0, .34, .3);
  cyl(a, [red, sky, yellow][i % 3], 0, 1.1, -.72, .62, .8);
  for (const y of [.72, 1.5]) cyl(a, white, 0, y, -.72, .66, .12);
  for (const s of both) beam(a, 0x8a5434, s * .42, 1.7, 0, s * .3, 1.7, -.72, .16);
});
const dancer = i => bake(a => {
  const [tone, trim] = [[pink, yellow], [sky, green], [orange, violet], [yellow, blue]][i % 4];
  const skin = [0x8a5434, 0xc98850, 0x5f3a26, 0xf0b888][i % 4];
  for (let k = 0; k < 13; k++) {
    const g = group(a, 0, 2, .3);
    g.rotation.z = (k - 6) * .26;
    gem(g, k % 2 ? tone : trim, 0, 1.7, 0, .26, 1.3, .1);
    gem(g, white, 0, 2.9, 0, .15, .24, .1);
  }
  for (const s of both) box(a, skin, s * .2, .5, 0, .24, 1.1, .26);
  cyl(a, tone, 0, 1.12, 0, .8, .5, "y", .36);
  box(a, trim, 0, 1.55, 0, .6, .7, .4);
  ball(a, skin, 0, 2.2, -.05, .34);
  gem(a, trim, 0, 2.62, -.2, .3, .4, .16);
  beam(a, skin, .3, 1.8, 0, 1, 2.6, -.2, .16);
  beam(a, skin, -.3, 1.8, 0, -1, 1.4, -.2, .16);
});
const drummers = [0, 1, 2].map(drummer), dancers = [0, 1, 2, 3].map(dancer);
function samba(a, sign, animate) {
  box(a, blue, 0, .9, 0, 22, 2.8, 12);
  box(a, yellow, 0, 2.3, -6.1, 22.4, .6, .4);
  box(a, 0x1b6c3f, 0, 7.6, 5.6, 22, 11, .8);
  for (let i = 0; i < 11; i++) {
    const t = i / 10 * Math.PI;
    ball(a, [green, yellow, blue][i % 3], -9 * Math.cos(t), 4 + 8.6 * Math.sin(t), 5, 1.5, 1.5, .6);
  }
  cyl(a, yellow, 0, 7, 5, 3.8, .5, "z");
  for (let i = 0; i < 12; i++) {
    const g = group(a, 0, 7, 4.7);
    g.rotation.z = i * tau / 12;
    box(g, orange, 0, 4.9, 0, .7, 1.8, .3);
  }
  for (const s of both) {
    cyl(a, white, s * 10.6, 7.6, -5, .36, 12);
    box(a, ink, s * 12.4, 4.4, -4, 2.6, 7, 2.6);
    for (const y of [2.6, 5, 7]) cyl(a, 0x51606b, s * 12.4, y, -5.4, .85, .3, "z");
  }
  for (let i = 0; i < 11; i++) box(a, i % 2 ? yellow : green, (i - 5) * 2.1, 13.7, -.2, 2.1, .4, 12.6);
  sign(a, "SAMBA", 0, 12.2, -5.6, 13, 2.6, "#0f7a3d");
  for (let i = -3; i <= 3; i++) stamp(a, drummers[(i + 3) % 3], i * 2.5, 2.3, 2.4, 1.3);
  for (let i = -1; i <= 1; i += 1) {
    const g = group(a, i * 5.6, 2.3, -2.6);
    stamp(g, dancers[i + 1], 0, 0, 0, 1.5);
    moving(g, "balloon");
    animate.push(t => g.position.y = 2.5 + .3 * Math.abs(Math.sin(t * 5 + i)));
  }
}

const stallNames = [["AÇAÍ", violet, "#5b2f96"], ["PÃO DE QUEIJO", yellow, "#b06a00"], ["COCONUT", green, "#0f7a3d"], ["GUARANÁ", red, "#b3261e"], ["PASTEL", sky, "#1c6ea8"]];
function stall(a, sign, i) {
  const [name, tone, ink2] = stallNames[i % 5];
  box(a, white, 0, 1.2, 0, 9, 2.8, 4.4);
  box(a, tone, 0, 2.7, -.3, 9.4, .4, 5);
  box(a, 0x6d4a34, 0, 4.2, 2, 9, 3, .4);
  for (const s of both) cyl(a, white, s * 4.3, 4, -2.4, .16, 5);
  for (let k = -4; k <= 4; k++) box(a, k % 2 ? white : tone, k * 1.1, 6.6, -.3, 1.12, .3, 7).rotation.x = -.16;
  sign(a, name, 0, 1.25, -2.3, 8.2, 1.9, ink2);
  for (let k = -3; k <= 3; k++) {
    if (i % 5 === 2) { ball(a, 0x6fae48, k * 1.15, 3.3, -1.5, .5); beam(a, red, k * 1.15, 3.5, -1.5, k * 1.15 + .2, 4.3, -1.6, .09); }
    else if (i % 5 === 1) gem(a, 0xf0b95a, k * 1.15, 3.2, -1.5, .45, .36, .45);
    else { cyl(a, white, k * 1.15, 3.2, -1.5, .36, .6, "y", .46); gem(a, tone, k * 1.15, 3.6, -1.5, .42, .34, .42); }
  }
  for (const s of both) {
    const g = group(a, s * 6.6, 0, -2.6);
    cyl(g, wood, 0, 1.2, 0, .8, .2);
    cyl(g, steel, 0, 1.6, 0, .08, 3.4);
    cyl(g, s > 0 ? yellow : green, 0, 3.6, 0, 1.9, .9, "y", .15);
  }
}

function pitch(a, animate) {
  const w = 58, d = 36;
  for (let i = 0; i < 10; i++) box(a, i % 2 ? 0x53ab46 : 0x47993d, (i - 4.5) * w / 10, 0, 0, w / 10, .5, d);
  const line = (x, z, u, v) => box(a, white, x, .28, z, u, .06, v);
  for (const s of both) {
    line(0, s * (d / 2 - 1), w - 2, .3); line(s * (w / 2 - 1), 0, .3, d - 2);
    line(s * (w / 2 - 7), 0, .3, 17); for (const t of both) line(s * (w / 2 - 4), t * 8.5, 6, .3);
    for (const t of both) cyl(a, white, s * (w / 2 - 1), 1.6, t * 3.4, .14, 3);
    box(a, white, s * (w / 2 - 1), 3, 0, .26, .26, 7);
    for (let k = -3; k <= 3; k++) box(a, 0xe6edf0, s * (w / 2 + .6), 1.6, k, .06, 2.8, .06);
    for (let k = 0; k < 3; k++) box(a, 0xe6edf0, s * (w / 2 + .6), .8 + k, 0, .06, .06, 7);
    for (let k = -5; k <= 5; k++) box(a, k % 2 ? yellow : green, k * 5.2, .9, s * (d / 2 + 2), 5.2, 1.4, .4);
  }
  line(0, 0, .3, d - 2);
  for (let i = 0; i < 20; i++) { const g = group(a); g.rotation.y = i * tau / 20; box(g, white, 5, .28, 0, .3, .06, 1.6); }
  for (let i = 0; i < 12; i++) {
    const g = group(a, 22 * Math.cos(i * 2.4) * Math.sqrt(i / 12), .3, 13 * Math.sin(i * 2.4) * Math.sqrt(i / 12)), team = i % 2 ? yellow : sky;
    g.rotation.y = i;
    box(g, white, 0, .5, 0, .5, .8, .36); box(g, team, 0, 1.2, 0, .66, .8, .44);
    ball(g, [0x8a5434, 0xc98850, 0xf0b888][i % 3], 0, 1.95, 0, .36);
    for (const s of both) beam(g, team, s * .3, 1.5, 0, s * .8, 1.1 + .7 * (i % 3), -.2, .16);
  }
  const b = group(a, 2, 1, 1);
  ball(b, white, 0, 0, 0, .6);
  for (const s of both) { ball(b, ink, s * .4, .2, -.3, .22); ball(b, ink, 0, s * .45, .2, .22); }
  moving(b, "balloon");
  animate.push(t => b.position.y = 2 + 1.4 * Math.sin(t * 3));
}

function kiteBunch(a, seed, count) {
  for (let i = 0; i < count; i++) {
    const t = i * 2.4 + seed, r = 4 + i * 3.4, x = r * Math.cos(t), z = r * Math.sin(t), y = 15 + i * 3 + 2 * Math.sin(i + seed);
    const g = group(a, x, y, z), c = [yellow, pink, green, sky, orange, violet][(i + seed) % 6];
    g.rotation.z = Math.PI / 4 + .3 * Math.sin(i);
    box(g, c, 0, 0, 0, 1.9, 1.9, .1); box(g, white, 0, 0, -.06, .8, .8, .1);
    for (let k = 1; k < 5; k++) box(g, k % 2 ? white : c, -1.2 - k * .55, -1.2 - k * .55 + .2 * Math.sin(k * 2), 0, .4, .4, .07);
    beam(a, 0xf3f3f3, x, y, z, x * .1, 0, z * .1, .04);
  }
}

// One tall cumulonimbus, bright on the crown and slate under its anvil.
function storm(a) {
  for (let i = 0; i < 46; i++) {
    const t = i / 45, y = 8 + 122 * t, k = t > .8 ? 1.5 : 1 - .42 * t, r = (30 + 10 * Math.sin(i * 2.1)) * k;
    const x = 44 * Math.cos(i * 2.4) * k * (.5 + .5 * ((i * 5) % 7) / 7), z = 34 * Math.sin(i * 2.4) * k;
    const c = new T.Color(0x8c9cb8).lerp(new T.Color(0xfff1dc), Math.min(1, t * 1.35 + .1 * Math.sin(i)));
    ball(a, c.getHex(), x, y, z, r, r * (t > .8 ? .42 : .78), r);
  }
}

export const models = { covered, terraces, pitBays, controlTower, homes, towers, wave, spire, estaiada, ipe, araucaria, palm,
  orangeTree, reeds, egret, capyFamily, samba, stall, pitch, kiteBunch, storm };

export function interlagosWorld({ world, route, at, sign, clear, kit }) {
  const { animate } = kit, map = survey(route, bounds), on = ground(world, route);
  const km = (x, y) => map.near(x, y);
  const used = [];
  const open = (x, z, r) => map.gap(x, z) > r + 11 && map.fork(x, z) > r + 7 && !used.some(p => (p.x - x) ** 2 + (p.z - z) ** 2 < (p.r + r) ** 2);
  const keep = (x, z, r) => used.push({ x, z, r });
  const waters = route.waters();
  const wet = (x, z, r) => waters.some(w => w.lake && Math.hypot(x - w.x, z - w.z) < w.w + r);
  const spot = (x, y, r, yaw = 0) => {
    const p = map.spot(x, y);
    if (!open(p.x, p.z, r)) return null;
    keep(p.x, p.z, r);
    return on.stand(p.x, p.z, yaw);
  };
  const facing = (x, y, u, v) => { const p = map.spot(x, y), q = map.spot(u, v); return Math.atan2(p.x - q.x, p.z - q.z); };
  const lane = (from, to, x, build) => on.along(from, to, x, bay, (a, k, w, n, d) => {
    if (map.gap(a.position.x, a.position.z) < Math.abs(x) - 6) return a.removeFromParent();
    build(a, k, w, n, d);
    keep(a.position.x, a.position.z, 13);
  });

  // The climb to the line: open terraces, then the big concrete stand.
  const terrace = (from, to, x) => lane(from, to, x, (a, k, w) => {
    stamp(a, terraces[k % 3], 0, 0, 0, w, 1, 1);
    box(a, concrete, 0, 3.4, 9, bay * w, 9, 7);
  });
  terrace(km(-14, 545), km(-60, 330), 33);
  lane(km(-62, 312), km(44, -170), 33, (a, k, w) => {
    stamp(a, covered[k % 3], 0, 0, 0, w, 1, 1);
    box(a, concrete, 0, 5, 14, bay * w, 13, 5);
    box(a, concrete, 0, 12, 25.5, bay * w, 27, 3);
  });
  terrace(km(48, -188), km(84, -286), 42);
  terrace(km(250, -276), km(420, -215), 34);
  terrace(km(222, 505), km(300, 535), 33);
  terrace(km(388, 640), km(350, 720), 34);
  terrace(km(24, 440), km(20, 520), 36);
  lane(km(-38, 175), km(46, -180), -37, (a, k, w) => {
    stamp(a, pitBays[k % 8], 0, 0, 0, w, 1, 1);
    box(a, white, 0, 5, 9, bay * w - .3, 10, 13);
    // The paddock falls away behind, so the garages stand on a plinth.
    box(a, concrete, 0, -6.5, 9, bay * w, 13, 14.4);
    for (const x of both) box(a, shade, x * 3, -5.5, 16.5, 1.2, 11, 1);
    if (k % 2) sign(a, ["PAINT CUP", "CAPYBARAS", "TOUCANS", "SPLASH", "SUNSHINE"][(k >> 1) % 5], 0, 4.62, .95, 7.6, .84, k % 4 === 1 ? "#0f7a3d" : "#1b4a9c");
  });
  const tower = on.face(km(50, -196), -44);
  if (open(tower.position.x, tower.position.z, 7)) { stamp(tower, controlTower); box(tower, white, 0, 13, 0, 7.6, 27, 7.6); keep(tower.position.x, tower.position.z, 9); }
  sign(on.face(km(-22, 90), 32.3), "INTERLAGOS", 0, 26.1, -3.4, 34, 3.8, "#0f7a3d");

  // Vistas: the crossed bridge beyond the S, towers above the climb.
  const eb = map.spot(176, -445);
  keep(eb.x, eb.z, 30);
  stamp(on.stand(eb.x, eb.z, .32), estaiada, 0, 0, 0, .9);
  for (const [x, y, p, r, yaw] of [[-205, 560, wave, 34, .5], [-190, 90, spire, 18, 0], [330, 900, spire, 18, .3], [760, 330, wave, 34, 1.4]]) {
    const a = spot(x, y, r, yaw);
    if (a) stamp(a, p);
  }
  // Near enough that the haze leaves its shape, clear of the roofs, and
  // small enough that a driver sees its bright crown.
  const cloud = map.spot(-14, -362);
  const sc = on.stand(cloud.x, cloud.z);
  sc.position.y += 52;
  sc.scale.setScalar(.58);
  storm(sc);

  // Friends: a duck in the beak, capybaras by the lake, a band in the bowl.
  const dk = spot(88, 512, 12, facing(88, 512, 60, 470) + .2) ?? spot(92, 500, 9, 0);
  if (dk) dk.add(duck());
  // Both face passing drivers: the band on the run down from the lakes, the
  // football beside the long straight.
  const show = on.place(km(268, 400), 31), look = route.point(km(268, 400) - 26);
  keep(show.x, show.z, 15);
  samba(on.terrace(show.x, show.z, 24, 14, Math.atan2(show.x - look.x, show.z - look.z), 0x2a7f4c), sign, animate);
  const match = on.place(km(470, 20), -49), end = route.point(km(470, 20) + 6), from = route.point(km(470, 20) - 6);
  keep(match.x, match.z, 37);
  pitch(on.terrace(match.x, match.z, 66, 44, -Math.atan2(end.z - from.z, end.x - from.x), 0x8a9a55), animate);
  for (const [x, y, high] of [[330, 45, 25], [40, 760, 30], [480, 610, 24]]) {
    const p = map.spot(x, y), a = on.stand(p.x, p.z, facing(x, y, x + 60, y + 120)), g = group(a, 0, high, 0);
    g.add(x === 330 ? toucan() : duck());
    g.scale.setScalar(x === 330 ? 1.2 : .8);
    moving(g, "balloon");
    animate.push(t => g.position.y = high + 1.44 * Math.sin(.93 * t + x));
    beam(a, white, 0, 0, 0, 0, high - 5, 0, .1);
  }

  // Lakes: reeds and egrets round the rim, capybaras on the grass.
  for (const o of world.children) if (o.geometry?.type === "CircleGeometry") o.material.color.set(0x7ba39a);
  for (const w of waters) {
    if (!w.lake) continue;
    rim(world, route, w, 2.2, (a, long, i) => {
      box(a, 0x8a5f3c, 0, .26, 0, long, 1.24, .4);
      box(a, 0xb98a58, 0, .98, 0, long, .24, .5);
      box(a, 0x6f4a2e, -long / 2, .62, 0, .44, 1.7, .6);
      box(a, i % 2 ? green : yellow, -long / 2, 1.5, 0, .5, .16, .66);
    });
    for (let i = 0; i < 40; i++) {
      const t = i / 40 * tau, a = Math.atan2(Math.sin(t), Math.cos(t));
      const [x, z] = shore(route, w, a, .4);
      if (map.gap(x, z) < 15) continue;
      if (i % 4 !== 3) stamp(on.stand(x, z, i), reeds, 0, 0, 0, 1.1 + .3 * Math.sin(i));
      if (i % 5 === 2) stamp(group(world, x - 3 * Math.cos(a), w.level - .5, z - 3 * Math.sin(a)), egret, 0, 0, 0, 1.3);
      if (i % 10 === 4) {
        const [u, v] = shore(route, w, a, 8);
        if (map.gap(u, v) > 16 && map.fork(u, v) > 15) {
          const c = Math.cos(i), n = Math.sin(i), y = route.height(u, v);
          capyFamily(on.stand(u, v, i), (x, z) => route.height(u + x * c + z * n, v - x * n + z * c) - y);
          keep(u, v, 5);
        }
      }
    }
  }

  // Hillsides of homes. Each row stands on the roof line of the one below.
  function hillside(from, to, side, near, rows) {
    const span = to > from ? to - from : to - from + route.length;
    for (let r = 0; r < rows; r++) {
      const lane = side * (near + r * 8.6);
      on.along(from, to, lane, 8.4, (a, k) => {
        const { x, z } = a.position;
        if (map.gap(x, z) < near - 5 || !open(x, z, 2.6) || wet(x, z, 4) || (k * 7 + r * 5) % 13 === 0) {
          if (map.gap(x, z) > near && (k * 7 + r * 5) % 13 === 0 && open(x, z, 3)) stamp(a, k % 2 ? ipe : palm, 0, r * 3.1, 0, .8);
          else a.removeFromParent();
          return;
        }
        a.position.y = Math.max(a.position.y, a.userData.road - 1) + r * 3.1 * Math.min(1, r / 2);
        a.rotation.y += .12 * Math.sin(k * 3 + r);
        stamp(a, homes[(k * 5 + r * 7) % 12]);
        if (r === 0) box(a, 0xf0e6d2, 0, 2, 0, 6.4, 5, 6.4);
        box(a, [0xc9b79c, 0xb9a88f][k % 2], 0, -5, 0, 7.4, 6, 7.4);
      });
    }
    for (let i = 0; i < span / 90; i++) {
      const p = on.place(from + 45 + i * 90, side * (near + rows * 4));
      const a = on.stand(p.x, p.z), g = group(a, 0, rows * 2.6, 0);
      kiteBunch(g, i, 5);
      moving(g, "balloon");
      const y = rows * 2.6;
      animate.push(t => g.position.y = y + .9 * Math.sin(.93 * t + i));
    }
  }
  hillside(km(455, -110), km(590, 385), 1, 40, 6);
  hillside(km(300, 740), km(5, 600), 1, 42, 6);
  hillside(km(570, 465), km(420, 480), 1, 48, 4);
  hillside(km(-45, 420), km(-10, 40), 1, 76, 5);

  function inside(x, z) {
    let odd = false;
    for (let d = 0, a = route.point(0); d < route.length; d += 12) {
      const b = route.point(d + 12);
      if ((a.z > z) !== (b.z > z) && x < a.x + (z - a.z) * (b.x - a.x) / (b.z - a.z)) odd = !odd;
      a = b;
    }
    return odd;
  }
  for (let d = 0, i = 0; d < route.length; d += 15, i++) for (const s of both)
    for (const [base, r] of [[122, 11], [168, 12], [220, 13]]) {
      const q = on.place(d, s * (base + 16 * Math.sin(i * 2.1 + base)));
      if ((i + base) % 4 === 0 || map.gap(q.x, q.z) < base - 26 || !open(q.x, q.z, r) || inside(q.x, q.z)) continue;
      keep(q.x, q.z, r + 2);
      stamp(on.stand(q.x, q.z, i * .7), towers[(i * 3 + base) % 5], 0, 0, 0, 1, .8 + .5 * ((i * 7) % 10) / 10, 1);
    }

  for (const [i, [x, y, side]] of [[300, -290, 1], [520, 130, -1], [545, 470, 1], [350, 415, 1], [90, 158, -1], [15, 330, -1], [60, 470, 1], [150, 500, 1], [290, 745, 1], [330, 600, -1]].entries()) {
    const a = on.face(km(x, y), side * 24);
    if (!open(a.position.x, a.position.z, 5) || wet(a.position.x, a.position.z, 5)) { a.removeFromParent(); continue; }
    keep(a.position.x, a.position.z, 7);
    stall(a, sign, i);
  }

  for (let d = 34, i = 0; d < route.length; d += 41, i++) {
    const g = on.face(d, (i % 2 ? 1 : -1) * 23.4);
    if (!open(g.position.x, g.position.z, 3.6) || wet(g.position.x, g.position.z, 3)) { g.removeFromParent(); continue; }
    keep(g.position.x, g.position.z, 3.6);
    stamp(g, i % 6 === 4 ? tent : picnics[i % 3]);
  }

  // Trees by corner: palms at the sun curve, oranges at Laranjinha and
  // Parana pines at Pinheirinho. Yellow ipe marks every straight.
  const near = (d, x, y, reach) => { const p = map.spot(x, y), q = route.point(d); return Math.hypot(p.x - q.x, p.z - q.z) < reach; };
  for (let d = 5, i = 0; d < route.length; d += 9.5, i++) for (const s of both) {
    const bend = kit.corners.some(c => d > c.start - 30 && d < c.end + 8 && s === c.side && c.radius < 90);
    for (const [x, r] of [[24.5 + 2 * (i % 2), 3.4], [40 + 9 * Math.sin(i * 1.9 + s), 4], [60 + 12 * Math.sin(i * 1.3 - s), 4.4]]) {
      if (x < 30 ? bend || !clear(d, s * 19, 3.4) : (i + (x | 0)) % 2) continue;
      const q = on.place(d, s * x);
      if (!open(q.x, q.z, r) || wet(q.x, q.z, 3)) continue;
      const kind = near(d, 370, -250, 130) ? palm : near(d, 10, 330, 85) ? orangeTree : near(d, 110, 400, 110) || near(d, 250, 510, 90) ? araucaria
        : i % 5 === 0 ? ipe : i % 5 === 2 ? palm : i % 5 === 3 ? araucaria : null;
      const a = on.stand(q.x, q.z, i);
      if (kind) stamp(a, kind, 0, 0, 0, kind === orangeTree ? 1.2 : 1.05 + .2 * Math.sin(i));
      else stamp(a, broadleaf[i % 3], 0, 0, 0, 1.2);
      keep(q.x, q.z, r * .8);
    }
  }

  // Gravel on the outside of the slow bends, tyres behind it. Mergulho has
  // none, as the hill comes right down to the kerb.
  const far = kit.across(20) + .8, runoffs = [
    [km(48, -190), km(100, -297), 1], [km(150, -270), km(222, -252), -1], [km(300, -290), km(400, -240), 1],
    [km(578, 340), km(560, 474), 1], [km(160, 190), km(20, 210), -1], [km(0, 330), km(30, 352), -1],
    [km(130, 335), km(135, 395), 1], [km(380, 670), km(368, 710), 1],
  ].filter(([from, to]) => to > from && to - from < 400).map(r => [...r, far]);
  for (const [from, to, s] of runoffs) kit.gravel(from, to, s, 8.6, 20);
  kit.kerbs([green, yellow]);
  verge({ kit, map, route, on, sign, runoffs, tones: [0x15904a, 0xe0b100, 0x1f57b8, 0xd8452f], grass: [0x5b9f3f, 0x6cb04a],
    texts: ["PAINT CUP", "PEANUT POWER", "CAPY CLUB", "TOUCAN TEAM", "SAMBA SPLASH", "BOA SORTE!"] });
  kit.grid({ text: "GRANDE PRÊMIO", color: "#0f7a3d", tone: green });
  for (const c of kit.corners) {
    if (c.radius > 60) continue;
    kit.boards(c.start, -c.side, green);
    kit.marshal(c.d, -c.side, yellow);
  }
  for (let i = 0, d = 22; d < route.length; d += 118, i++) {
    const s = i % 2 ? 1 : -1;
    if (runoffs.some(([a, b, side]) => side === s && d > a - 6 && d < b + 6) || route.cuts.some(c => d > c.start - 20 && d < c.end + 20)) continue;
    const row = at(d, s * 14.2);
    if (s < 0) row.rotation.y += Math.PI;
    spectators(row, i, bead);
  }
  // Low hedges of flowers brighten the lawns down to Junção and across the infield.
  for (const [from, to] of [[2130, 2270], [2560, 2660], [2935, 3205]]) for (const s of both) for (let d = from, i = 0; d < to; d += 10, i++) {
    const lane = s * 16.8, bloom = [yellow, 0xff7fb0, 0xffffff, 0xff8a3a][(i >> 1) % 4];
    const lie = (x, u) => route.frame(d + x, kit.across(u)).pos.y;
    // Not on the steep bank at Mergulho, which the desktop's wide verge meets.
    if (i % 6 === 5 || kit.native && s < 0 && d > 2900 && d < 3020 || ![0, 5, 10].every(x => clear(d + x, lane, 5.5) && Math.abs(lie(x, lane - 1.5) - lie(x, lane + 1.5)) < .8) || runoffs.some(([a, b, side]) => side === s && d > a - 16 && d < b + 6)) continue;
    kit.sweep(d, d + 10, [[lane - s * .9, -.1, leaf], [lane - s * .8, .55, bloom], [lane + s * .5, .75, leaf], [lane + s * .9, -.1]], { step: 5 });
  }
  kit.finish();
}
