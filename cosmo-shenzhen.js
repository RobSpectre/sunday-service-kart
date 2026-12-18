import { group, box, ball, cyl, luminous } from "./scenery-parts.js";
import { beam, vault } from "./landmark-parts.js";
import { both, cap, gold, glass, house, ink, lit, moving, portal, slate, snow, tau } from "./cosmo-parts.js";

const cyan = 0x02edff, lime = 0x6dff99, pink = 0xff3894, red = 0xed302f,
  blue = 0x2975e7, violet = 0xa273ff, steel = 0xafbdd9;
const lights = [pink, cyan, violet, gold, lime];

// The four faces taper in two stages. Twin ribs at each corner separate
// the glass curtain walls and continue right to the tip.
function finance(a) {
  box(a, glass, 0, 54, 0, 32, 110, 32);
  const profile = [[0, 17], [69, 16], [104, 14], [126, 11], [142, 1]];
  for (let i = 0; i < 4; i++) {
    const side = group(a);
    side.rotation.y = i * tau / 4;
    for (let j = 0; j < profile.length - 1; j++) {
      const [y, w] = profile[j], [h, r] = profile[j + 1];
      for (const s of both) {
        beam(side, steel, s * w, y, -w, s * r, h, -r, 2.5);
        luminous(beam(side, cyan, s * w, y, -w - 1.24, s * r, h, -r - 1.24, .38));
        luminous(beam(side, snow, s * w * .72, y, -w - .6, s * r * .72, h, -r - .6, .55));
      }
      const count = Math.ceil((h - y) / 2);
      for (let k = 0; k < count; k++) {
        const u = (k + .5) / count, v = y + (h - y) * u, radius = w + (r - w) * u;
        box(side, k % 2 ? 0x194577 : 0x21559a, 0, v, -radius, 2 * radius, 2.07, 1);
        if (k % 4 === 1) lit(side, j === 3 ? gold : blue, 0, v, -radius - .67, 2 * radius, .27, .25);
      }
    }
  }
  cap(a, glass, 0, 101, 0, 26, 41);
  luminous(ball(a, red, 0, 142, 0, 1.37));
}

// The driver passes under the sweeping roof between its round yellow
// and square red towers. The crest rises again over the middle plaza.
function civicCenter(a, sign) {
  const wing = x => 26 + 8 * Math.cos(x * Math.PI / 77) + 11 * (x / 107) ** 4;
  for (let i = -27; i < 27; i++) {
    const x = i * 4, y = wing(x), v = wing(x + 4);
    const p = group(a, x + 2, .5 * (y + v), 0);
    p.rotation.z = Math.atan2(v - y, 4);
    box(p, 0x0b4f9b, 0, 0, 0, Math.hypot(4, v - y) + .32, 1.7, 39);
    box(p, 0x338fea, 0, .65, -17, 4.52, 1.54, 6.7);
    lit(p, cyan, 0, .4, -20.48, 4.64, .54, .53);
    lit(p, i % 2 ? snow : blue, 0, -.91, 0, .43, .2, 40);
  }
  cyl(a, 0xffb21d, 34, 14, 0, 11.82, 34);
  box(a, red, -34, 14, 0, 23.6, 34, 23.6);
  for (let j = 0; j < 12; j++) {
    const y = 2.35 * j;
    cyl(a, 0xc76a13, 34, y, 0, 11.92, .26);
    box(a, 0x961d21, -34, y, 0, 23.91, .25, 23.91);
  }
  for (const s of both) {
    const wing = group(a, s * 71, 0, 0);
    box(wing, 0x32608f, 0, 7, 0, 58, 20, 24);
    for (let j = -7; j <= 7; j++) {
      box(wing, steel, 3.8 * j, 9, -12, .52, 18, 2);
      lit(wing, j % 3 ? cyan : snow, 3.8 * j, 8.5, -13, .13, 17, .36);
    }
    for (let y = 1; y < 17; y += 3) lit(wing, blue, 0, y, -13, 57, .23, .44);
    for (let j = 0; j < 5; j++) {
      const x = s * (16 + j * 1.23);
      box(a, steel, x, 15, 7, .6, 35, .6);
      lit(a, snow, x, 14, 6.67, .19, 31, .22);
    }
  }
  box(a, 0x225a98, 0, 18, 9, 44, 7.4, 4);
  sign(a, "SHENZHEN", 0, 18.12, 6.71, 24, 4.71, "#0c2351");
}

function kite(a, n) {
  const x = 22 * Math.sin(n * 23), y = 14 + 11 * Math.cos(n * 7.9) ** 2;
  const k = group(a, x, y, n * 4.1);
  k.rotation.z = .31 * Math.cos(n);
  for (let i = -3; i < 4; i++) {
    const size = 4.34 - Math.abs(i);
    lit(k, lights[(n + Math.abs(i)) % 5], i, 0, 0, 1.02, size * 1.76, .11);
  }
  for (let i = 0; i < 11; i++)
    lit(k, lights[(n + i) % 5], Math.sin(i), -4.2 - i * .85, 0, .83, .71, .25);
  beam(a, steel, x * .35, 0, 0, x, y, n * 4.1, .072);
  moving(k, "kite");
}

// Radial ribs over the racetrack echo the oculus in Gangxia North station.
function oculus(a) {
  for (let i = 0; i < 60; i++) {
    const rib = group(a);
    rib.rotation.y = i * tau / 60;
    beam(rib, steel, 0, 23, 8, 6, 14, 32, .87);
    luminous(beam(rib, i % 2 ? cyan : snow, 0, 22.5, 8, 6, 13.5, 32, .21));
    for (const r of [8, 16, 24, 32]) {
      const y = 26 - r * .375;
      lit(rib, r === 8 ? gold : blue, 0, y, r, r * .11, .54, 1.05);
    }
  }
  for (const x of both) for (const z of both) {
    cyl(a, steel, x * 22, 6, z * 22, 1.3, 16);
    luminous(cyl(a, cyan, x * 22, 13, z * 22, 1.45, .61));
  }
}

export function shenzhen({ route, world, mark, facade, sign }) {
  civicCenter(portal(world, route, mark("Civic Center").d), sign);
  finance(facade("Ping An Finance Center", 47));
  const palace = facade("Children’s Palace", 39);
  house(palace, 0x516cb5, 41, 15, 17, 9, 3, steel);
  ball(palace, 0x7cb2cf, 0, 16, 0, 16);
  for (let j = -5; j <= 5; j++)
    luminous(cyl(palace, cyan, 0, 16 + j * 2, 0, Math.sqrt(16 ** 2 - (2 * j) ** 2) + .27, .15));
  const books = facade("Shenzhen Book City", 39);
  house(books, glass, 60, 14, 19, 14, 2);
  for (let i = -9; i <= 9; i++) {
    const h = 8 + Math.floor(4 + 4 * Math.cos(i * 3));
    lit(books, lights[(i + 10) % 5], 2.7 * i, h / 2, -10, 2.1, h, 1.42);
  }
  sign(books, "BOOK CITY", 0, 11, -11, 19, 3.36, "#3c2d86");
  const hill = facade("Lianhuashan Park", 39);
  for (let i = 0; i < 5; i++) kite(hill, i);
  const lawn = facade("Kite Square", 29);
  for (let i = 0; i < 4; i++) kite(lawn, i + 5);
  for (const [name, paint] of [["Concert Hall", gold], ["Shenzhen Library", cyan]]) {
    const a = facade(name, 42);
    house(a, slate, 42, 20, 21, 7, 3);
    for (let i = -8; i <= 8; i++) {
      const p = group(a, 2.5 * i, 0, -11 - 1.84 * Math.cos(i * .88));
      p.rotation.y = Math.sin(i * .88) * .63;
      const height = 23 + 5 * Math.sin(.34 * i);
      box(p, paint === gold ? 0xdc8b37 : 0x376fa8, 0, height / 2, 0, 3.45, height, 1.38);
      for (const s of both)
        luminous(beam(p, paint, 1.5 * s, .3, -1, -1.5 * s, height, -1, .29));
      lit(p, paint, 0, height, 0, 3.56, .5, 1.98);
    }
  }
  const station = facade("Futian Station", 43);
  house(station, 0x37456b, 56, 9, 21, 14, 1);
  vault(station, 58, 25, 9, 5, 1, 0x598ccb, 20);
  sign(station, "FUTIAN", 0, 8, -12.5, 18, 3.17, "#183679");
  const expo = facade("Convention Center", 42);
  house(expo, glass, 99, 12, 32, 18, 2);
  vault(expo, 102, 36, 12, 11, 0, 0x698ac1, 26);
  for (let j = -5; j <= 5; j++) {
    const x = j * 9;
    beam(expo, steel, x, 2, -18, x, 25, -12, 1.04);
    luminous(beam(expo, cyan, x, 25, -12, x, 15, 19, .34));
  }
  oculus(portal(world, route, mark("Gangxia North").d));
  const park = facade("COCO Park", 39);
  house(park, violet, 44, 15, 17, 10, 2, 0x8343b8);
  for (let i = 0; i <= 10; i++)
    lit(park, i % 2 ? pink : gold, 0, 2 + i * 1.3, -9.12, 44, .27, .18);
  sign(park, "COCO PARK", 0, 12, -9.5, 26, 4.5, "#b90e76");
  for (const name of ["Civic promenade", "Futian skyline"]) {
    const d = mark(name).d;
    for (let j = -4; j <= 4; j++) {
      const ring = portal(world, route, d + j * 12);
      const paint = lights[(j + 5) % 5];
      for (const s of both) {
        luminous(beam(ring, paint, s * 16, -.5, 0, s * 16, 11, 0, .53));
        luminous(beam(ring, paint, s * 16, 11, 0, s * 12, 15, 0, .53));
      }
      lit(ring, paint, 0, 15, 0, 24, .53, .53);
    }
  }
}

export function skyline(a, seed, far) {
  const color = lights[seed % lights.length];
  const w = far ? 29 : 18, h = (far ? 58 : 18) + seed * 17 % (far ? 57 : 19);
  const paint = [0x132949, 0x23578b, 0x533a73, 0x303875][seed % 4];
  box(a, paint, 0, h / 2 - 2, 0, w, h + 4, w * .8);
  for (const s of both) {
    lit(a, color, s * (w / 2 - .4), h / 2, -w * .4, .65, h, .86);
    for (let y = 4; y < h - 2; y += 4.42)
      lit(a, y % 4 > 2 ? blue : color, s * w / 2, y, 0, .23, .41, w * .77);
  }
  for (let i = 0; i < h / 3.5; i++) {
    const width = .73 + .23 * Math.cos(seed * .82 + .74 * i);
    lit(a, i % 5 ? color : blue, 0, 2 + 3.44 * i, -w * .4, w * width, .41, .27);
    // Warm apartments break up the moving bands of cool facade light.
    const y = 3.61 + 3.44 * i;
    if (y + 1 >= h) continue;
    for (let j = -2; j <= 2; j++) {
      const warm = Math.sin(seed + 5.918 * i + 3.2 * j) > .37;
      const pane = warm ? 0xffc971 : 0x477db1;
      box(a, pane, j * w * .161, y, -w * .4, .11 * w, 1.48, .19);
      for (const s of both)
        box(a, s === 1 && warm ? 0x95dbf6 : pane, s * w / 2, y, j * w * .141, .19, 1.48, .09 * w);
    }
  }
  box(a, ink, 0, h, 0, w * .83, h * .14, w * .63);
  lit(a, color, 0, h + .07 * h, 0, w * .85, .76, w * .66);
}
