// Everyday scenery for the browser's Kansas and New York circuits. Desktop
// builds these districts natively, so the art export leaves this layer out.
import * as T from "three";
import { group, box, ball, cyl, foliage, luminous, batch } from "./scenery-parts.js";
import { beam } from "./landmark-parts.js";
import { poplar, pine } from "./grove.js";
import { surface } from "./detail.js";
import { verges } from "./roadside-pickups.js";
import { sunflower, crates, barrels, cart, tractor, wagon, picnic, windsock } from "./pumpkin-park.js";
import { tau, both, kit, put, tuft, reeds, flowers, litter, hill, hayRoll, balloons, mushrooms, flock } from "./trackside.js";

const ink = 0x252139, cream = 0xfff1cc, red = 0xe8443f, gold = 0xffbe19, aqua = 0x16b9b0;
const steel = 0x8a9bad, oak = 0x8b5a35, leaf = 0x4fa046, blue = 0x2f6fd0, stone = 0xb9b2ac;
const shirts = [red, gold, aqua, 0x7a52f1, 0x33af50];
const skins = [0xfac280, 0x9f5435, 0xfdd2ad, 0xd38b58];

const daisies = () => flowers("daisies", [0xffffff, 0xffd84a, 0xfff3c9]);
const prairie = () => flowers("prairie", [0xb765e0, 0xffc53a, 0xff6f91]);
const blanket = () => flowers("blanket", [0xff5a3c, 0xffb02e, 0xffdc6b]);
const parkBed = () => flowers("park", [0xff5f8f, 0xffffff, 0xff4b4b, 0xffc93c]);

// Seated or strolling neighbours keep the pavements lively.
function person(a, i, x, y, z, s = 1, yaw = 0) {
  const b = group(a, x, y, z);
  b.scale.setScalar(s);
  b.rotation.y = yaw;
  box(b, ink, 0, .45, 0, .5, .9, .42);
  ball(b, shirts[i % 5], 0, 1.2, 0, .47, .66, .42);
  ball(b, skins[i % 4], 0, 2.05, 0, .5);
  ball(b, [0x4b2a22, 0xe7b24e, 0x2a1c2c, shirts[(i + 2) % 5]][i % 4], 0, 2.27, .07, .54, .36, .52);
  for (const q of both) {
    ball(b, ink, q * .17, 2.08, -.47, .06);
    ball(b, shirts[i % 5], q * .5, 1.15, 0, .17, .5, .2).rotation.z = q * .3;
  }
}

const mailbox = () => kit("mailbox", a => {
  box(a, oak, 0, .7, 0, .18, 1.4, .18);
  box(a, 0xdfe4ea, 0, 1.55, 0, .5, .44, .95);
  cyl(a, 0xdfe4ea, 0, 1.76, 0, .25, .95, "z");
  box(a, red, .31, 1.95, .1, .06, .5, .12);
  put(a, daisies(), .5, 0, -.3, .7);
  put(a, prairie(), -.5, 0, 0, .7);
});

const windpump = () => kit("windpump tower", a => {
  for (const x of both) for (const z of both) beam(a, steel, x * 1.7, 0, z * 1.7, x * .3, 11, z * .3, .2);
  for (let i = 1; i < 5; i++) {
    const w = 1.7 - i * .27, y = i * 2.2;
    for (const s of both) { box(a, steel, 0, y, s * w, w * 2, .13, .13); box(a, steel, s * w, y, 0, .13, .13, w * 2); }
  }
  box(a, red, 0, 11.6, 2.2, .1, 1.5, 2.2);
  beam(a, steel, 0, 11.4, -.6, 0, 11.4, 2, .16);
  cyl(a, 0xa7b4c0, 3.4, .55, .4, 1.7, 1.1);
  cyl(a, 0x4bb6dd, 3.4, 1.12, .4, 1.55, .06);
});
const pumpWheel = () => kit("windpump wheel", a => {
  for (let i = 0; i < 14; i++) {
    const p = group(a);
    p.rotation.z = i * tau / 14;
    box(p, i % 2 ? cream : 0xc7d3dd, 0, 1.75, 0, .62, 1.7, .09).rotation.y = .5;
  }
  cyl(a, red, 0, 0, -.1, .5, .3, "z");
}, false);

const pumpjack = () => kit("pumpjack", a => {
  box(a, stone, 0, .2, 0, 2.6, .4, 7);
  for (const s of both) { beam(a, gold, s * .9, .4, 1.1, 0, 4.2, 0, .3); beam(a, gold, s * .9, .4, -1.3, 0, 4.2, 0, .3); }
  beam(a, red, 0, 3.6, 3.4, 0, 5, -3, .5);
  box(a, red, 0, 4.7, -3.5, .7, 2, .9);
  box(a, ink, 0, 2.4, -3.7, .08, 4, .08);
  cyl(a, ink, 0, 2, 3, 1.4, .5, "x");
  box(a, 0x4f6f8f, 0, .9, 2.7, 1.4, 1.3, 1.6);
});

const coop = () => kit("farm stand", a => {
  box(a, red, 0, 1.4, 1.4, 5.4, 2.8, 2.2);
  for (const s of both) box(a, 0x5a3a4a, 0, 3.5, 1.4 + s * .85, 6, .22, 2.2).rotation.x = s * .55;
  for (const x of [-1.6, 0, 1.6]) { box(a, cream, x, 1.7, .26, 1.1, 1.1, .1); box(a, ink, x, 1.7, .22, .86, .86, .1); }
  box(a, oak, 0, .9, -1.1, 5.2, .2, 1.3);
  for (const s of both) box(a, oak, s * 2.4, .45, -1.1, .2, .9, 1.1);
  for (let i = 0; i < 10; i++) ball(a, [red, gold, 0x7cc04a, 0xff8a2a][i % 4], -2.1 + i * .47, 1.2, -1.1 + .25 * (i % 2 - .5), .26);
  for (const [x, z, c] of [[-3.6, -.6, cream], [3.4, -1.4, 0xb5622d], [3.9, .4, cream]]) {
    ball(a, c, x, .5, z, .42, .38, .5);
    ball(a, c, x, .98, z - .36, .24);
    ball(a, red, x, 1.24, z - .36, .1, .13, .16);
    box(a, gold, x, .96, z - .64, .12, .1, .2);
  }
});

const cows = () => kit("cattle", a => {
  for (const [x, z, r, hide, s] of [[-2.2, 0, .5, 0x6b3a26, 1.15], [2.3, 1.4, -.7, 0xfff4e2, 1.1], [.6, -2.1, .2, 0x3a2a30, .75]]) {
    const b = group(a, x, 0, z);
    b.scale.setScalar(s);
    b.rotation.y = r;
    ball(b, hide, 0, 1.45, 0, .85, .8, 1.5);
    ball(b, hide === 0xfff4e2 ? 0x3a2a30 : 0xfff4e2, .32, 1.62, .35, .62, .6, .62);
    ball(b, hide, 0, 2, -1.6, .56, .58, .7);
    ball(b, 0xf7a592, 0, 1.78, -2.15, .42, .3, .34);
    for (const q of both) {
      ball(b, ink, q * .32, 2.18, -2.02, .1);
      ball(b, hide, q * .72, 2.3, -1.45, .34, .14, .2);
      for (const u of [-.85, .85]) box(b, hide, q * .45, .5, u, .34, 1, .34);
    }
    ball(b, hide, 0, 1.4, 1.6, .09, .6, .09);
  }
});

const signpost = () => kit("signpost", a => {
  box(a, oak, 0, 1.7, 0, .22, 3.4, .22);
  for (const [y, c, s] of [[3, 0xf3cf7a, 1], [2.45, 0x9fd3c5, -1], [1.9, 0xf0a07a, 1]]) {
    box(a, c, s * .5, y, -.14, 1.9, .42, .12);
    box(a, c, s * 1.5, y, -.14, .3, .3, .12).rotation.z = Math.PI / 4;
  }
});

const cottonwoods = (a, i) => { poplar(a, 0, 0, i, true); poplar(a, 5, 5, i + 3); };

const treeBox = () => kit("street tree", a => {
  box(a, 0x6d6a70, 0, .04, 0, 1.7, .1, 1.7);
  cyl(a, 0x6b4636, 0, 2, 0, .17, 4, "y", .12);
  for (const [x, y, z, r, c] of [[0, 4.9, 0, 1.45, 0x58a84a], [.75, 4.4, .5, 1.05, 0x3f8f45], [-.8, 4.5, -.3, 1.1, 0x49994a], [0, 5.9, .1, 1.05, 0x82c558], [.1, 4.3, -.9, 1, 0x3f8f45]])
    ball(a, c, x, y, z, r, r * .92, r);
  for (const s of both) { box(a, ink, s * .7, .35, 0, .06, .5, 1.4); box(a, ink, 0, .35, s * .7, 1.4, .5, .06); }
  const [bloom] = parkBed();
  foliage(a, 0xffffff, bloom, 0, .06, 0, .6, .75, .6);
});

const planter = () => kit("planter", a => {
  box(a, 0xc8875a, 0, .34, 0, 1.1, .68, 3);
  box(a, 0xe2ab79, 0, .7, 0, 1.24, .14, 3.14);
  for (let i = 0; i < 6; i++) ball(a, i % 2 ? 0x4fa046 : 0x79c35a, 0, .92, -1.2 + i * .48, .45, .36, .4);
  const [bloom] = parkBed();
  for (const z of [-.9, 0, .9]) foliage(a, 0xffffff, bloom, 0, .78, z, .62, .95, .62);
});

const bench = i => kit("bench" + i, a => {
  for (const y of [.62, .98, 1.26]) box(a, oak, y > .7 ? .36 : 0, y, 0, y > .7 ? .1 : .7, y > .7 ? .22 : .12, 2.6);
  for (const z of [-1.1, 1.1]) { box(a, ink, 0, .3, z, .62, .6, .12); box(a, ink, .38, .9, z, .1, .9, .12); }
  person(a, i, -.05, .2, -.55, .82, Math.PI / 2);
  if (i) person(a, i * 2 + 1, -.05, .2, .6, .74, Math.PI / 2);
});

const foodCart = (name, tint) => kit("food cart " + name, a => {
  box(a, 0xdfe7ee, 0, 1.15, 0, 1.6, 1.1, 2.9);
  box(a, tint, 0, .8, 0, 1.68, .35, 2.96);
  for (const z of [-.9, .9]) cyl(a, ink, 0, .42, z, .42, 1.76, "x");
  for (let i = 0; i < 4; i++) box(a, [red, gold, 0xffffff, leaf][i], -.85, 1.3, -1 + i * .66, .06, .5, .5);
  cyl(a, steel, .1, 2.8, 0, .07, 2.4);
  for (let i = 0; i < 8; i++) {
    const g = group(a, .1, 4, 0);
    g.rotation.y = i * tau / 8;
    box(g, i % 2 ? cream : tint, 0, -.22, .82, 1.24, .1, 1.68).rotation.x = .3;
  }
  ball(a, tint, .1, 4.22, 0, .17);
  person(a, tint & 3, 1.3, 0, 0, .95, -Math.PI / 2);
  person(a, (tint & 3) + 2, -1.5, 0, .6, .85, Math.PI / 2);
});

const newsstand = () => kit("news boxes", a => {
  for (const [i, c] of [red, blue, gold].entries()) {
    box(a, c, 0, .75, i * .84 - .84, .7, 1.1, .7);
    box(a, 0xcfe9ff, -.37, .95, i * .84 - .84, .05, .5, .5);
    box(a, ink, 0, .12, i * .84 - .84, .5, .3, .5);
  }
});

const hydrant = () => kit("hydrant", a => {
  cyl(a, red, 0, .5, 0, .24, .9);
  ball(a, red, 0, .98, 0, .27, .24, .27);
  cyl(a, gold, 0, .66, 0, .13, .74, "z");
  cyl(a, gold, -.16, .66, 0, .15, .42, "x");
  cyl(a, red, 0, .08, 0, .32, .14);
  ball(a, gold, 0, 1.2, 0, .1);
});

const cafe = () => kit("pavement cafe", a => {
  for (const [z, c, i] of [[-1.7, red, 0], [1.7, aqua, 3]]) {
    cyl(a, cream, 0, 1, z, .62, .09);
    cyl(a, ink, 0, .5, z, .06, 1);
    cyl(a, steel, 0, 1.9, z, .05, 2);
    cyl(a, c, 0, 2.95, z, 1.45, .7, "y", .1);
    for (let k = 0; k < 8; k++) ball(a, k % 2 ? cream : c, 1.32 * Math.cos(k * tau / 8), 2.62, z + 1.32 * Math.sin(k * tau / 8), .2, .24, .2);
    person(a, i, .1, 0, z - 1, .8, Math.PI);
    person(a, i + 2, .1, 0, z + 1, .8);
    ball(a, 0xff9ec0, .15, 1.14, z, .13);
  }
});

const bikes = () => kit("bike rack", a => {
  for (let i = 0; i < 4; i++) {
    const z = i * .72 - 1.1, c = [red, blue, gold, leaf][i];
    for (const x of both) {
      cyl(a, ink, x * .58, .45, z, .45, .07, "z");
      cyl(a, 0xdde5ec, x * .58, .45, z, .32, .09, "z");
    }
    beam(a, c, -.58, .5, z, -.1, .95, z, .09);
    beam(a, c, .58, .5, z, -.1, .95, z, .09);
    beam(a, c, -.52, 1.05, z, .3, .98, z, .09);
    box(a, ink, .32, 1.1, z, .36, .1, .18);
    box(a, ink, -.56, 1.2, z, .1, .1, .5);
  }
  box(a, steel, 0, .5, 0, .1, .1, 3.4);
});

const telescope = () => kit("viewfinder", a => {
  cyl(a, 0x3f6d8a, 0, .7, 0, .16, 1.4);
  ball(a, 0x6fb0cf, 0, 1.6, 0, .4, .36, .56);
  cyl(a, ink, 0, 1.6, -.56, .16, .2, "z");
  person(a, 3, .1, 0, 1, .7);
});

const busker = () => kit("busker", a => {
  person(a, 2, 0, 0, 0, 1);
  ball(a, 0xd98a3a, .1, 1.1, -.5, .42, .36, .14);
  ball(a, 0xd98a3a, .42, 1.3, -.5, .3, .28, .13);
  beam(a, oak, .5, 1.35, -.5, 1.3, 1.9, -.5, .12);
  box(a, ink, 1.4, .5, .3, .8, 1, .6);
  cyl(a, steel, 1.4, .55, -.02, .26, .06, "z");
  for (const [x, z, i] of [[-1.8, -1.2, 0], [-2.2, .2, 4]]) person(a, i, x, 0, z, .7, -1);
  for (const [x, y] of [[-.9, 2.7], [1.1, 3], [.2, 3.4]]) { ball(a, gold, x, y, -.2, .14, .11, .08); box(a, gold, x + .12, y + .26, -.2, .05, .5, .05); }
});

const cones = () => kit("cones", a => {
  for (let i = -1; i <= 1; i++) {
    box(a, 0xff7a24, 0, .06, i * 1.4, .8, .12, .8);
    cyl(a, 0xff7a24, 0, .6, i * 1.4, .32, 1.05, "y", .07);
    cyl(a, cream, 0, .62, i * 1.4, .25, .22, "y", .18);
  }
});

const luggage = () => kit("luggage train", a => {
  box(a, gold, 0, 1, -3.4, 1.7, 1, 2.6);
  box(a, ink, 0, 1.8, -2.9, 1.5, .7, 1.1);
  person(a, 1, 0, 1, -2.9, .7);
  for (const z of [0, 3.2]) {
    box(a, steel, 0, .72, z, 1.8, .2, 2.7);
    for (let i = 0; i < 6; i++) box(a, [red, blue, aqua, 0x8b5a35, 0xb06fd8, gold][i], i % 2 ? .45 : -.42, 1.15 + (i > 3 ? .68 : 0), z - .8 + (i >> 1) % 2 * 1.1, .76, .66, .95);
  }
  for (const z of [-4.2, -2.6, -.8, .8, 2.4, 4]) cyl(a, ink, 0, .36, z, .36, 1.9, "x");
});

const biplane = tint => kit("biplane" + tint, a => {
  ball(a, tint, 0, 1.9, .4, .85, .85, 3.5);
  for (const y of [1.35, 3.5]) { box(a, cream, 0, y, -.9, 10, .2, 1.7); box(a, tint, 0, y + .02, -.9, 3, .22, 1.74); }
  for (const x of [-3.6, 3.6]) for (const z of [-1.5, -.3]) box(a, ink, x, 2.4, z, .1, 2.1, .1);
  box(a, tint, 0, 2.9, 3.3, .18, 1.7, 1.3);
  box(a, cream, 0, 2.2, 3.4, 3.6, .15, 1.1);
  ball(a, gold, 0, 1.9, -3, .46);
  for (let i = 0; i < 2; i++) box(a, ink, 0, 1.9, -3.2, .24, 3.4, .1).rotation.z = i * Math.PI / 2 + .4;
  for (const s of both) { cyl(a, ink, s * 1.1, .5, -1.2, .5, .3, "x"); beam(a, steel, s * 1.1, .5, -1.2, s * .5, 1.5, -.8, .13); }
  person(a, 1, 0, 1.4, .8, .8);
});

const gumballs = () => kit("arcade corner", a => {
  for (const [z, c, d] of [[-1.5, 0xff2f88, 0x5bf3e2], [0, 0x3b7bff, 0xffd84a], [1.5, 0x8a44ff, 0xff8a3a]]) {
    box(a, c, .1, 1.35, z, 1.2, 2.7, 1.2);
    luminous(box(a, d, -.52, 1.85, z, .06, .8, .92));
    luminous(box(a, 0xfff0a0, -.54, 2.5, z, .06, .26, 1));
    box(a, ink, -.66, 1.15, z, .5, .14, 1.05);
    ball(a, red, -.72, 1.32, z - .2, .1);
  }
  cyl(a, red, .1, .6, 2.9, .4, 1.2);
  luminous(ball(a, 0x9ff5ff, .1, 1.65, 2.9, .56));
  cyl(a, red, .1, 2.2, 2.9, .3, .2);
});

const palms = () => kit("mall palms", a => {
  box(a, 0x6c4fa0, 0, .4, 0, 1.3, .8, 2.6);
  luminous(box(a, 0x58f0dc, 0, .82, 0, 1.36, .06, 2.66));
  for (const [z, h] of [[-.6, 3.8], [.7, 3]]) {
    cyl(a, 0x7a5638, 0, .8 + h / 2, z, .13, h, "y", .09);
    for (let i = 0; i < 7; i++) {
      const p = group(a, 0, .8 + h, z);
      p.rotation.y = i * tau / 7;
      ball(p, i % 2 ? 0x2fa87a : 0x53c98f, .75, -.12, 0, .85, .09, .24).rotation.z = -.35;
    }
  }
});

// Flat paint splats for bare walls and hangar doors, one fan each with a few runs.
const neons = [0xff3f8e, 0x35e0d0, 0xffcf33, 0x8f63ff, 0xff7a2c, 0x7be04a];
const walls = [];
function splats(n) {
  if (walls[n]) return walls[n];
  const xyz = [], rgb = [], c = new T.Color();
  const tri = (...points) => points.forEach(p => { xyz.push(...p); rgb.push(c.r, c.g, c.b); });
  const blob = (x, y, z, r, seed, lobes) => {
    const edge = i => {
      const t = i * tau / 42, spike = Math.max(0, Math.sin(t * 7 + seed * 2 + Math.sin(t * 2 + seed)));
      const k = r * (1 + lobes * (.1 * Math.sin(t * 3 + seed) + .5 * spike ** 5 * (.6 + .4 * Math.sin(t * 3 - seed)) - .1));
      return [x + k * Math.cos(t), y + k * Math.sin(t), z];
    };
    const step = lobes ? 1 : 7;
    for (let i = 0; i < 42; i += step) tri([x, y, z], edge(i), edge((i + step) % 42));
  };
  [[-3.7, 1, 1.75], [.2, -.4, 1.45], [3.7, 1.2, 1.65], [-1.3, 2.3, .9], [1.7, 2.6, .75]].forEach(([x, y, r], i) => {
    const seed = n * 4 + i * 2.6, z = i * .012;
    c.set(neons[(n * 2 + i) % neons.length]).multiplyScalar(.8);
    blob(x, y, z, r, seed, 1);
    for (let j = 0; j < 3; j++) {
      const w = .11 + .03 * (j % 2), u = x + r * (j * .56 - .56), v = y - r * (1.1 + .5 * Math.abs(Math.sin(seed + j * 2)));
      tri([u - w, v, z], [u + w, v, z], [u + w, y, z]);
      tri([u - w, v, z], [u + w, y, z], [u - w, y, z]);
      blob(u, v, z, w * 1.35, 0, 0);
      if (j) blob(x + r * 1.7 * Math.cos(seed + j * 1.7), y + r * 1.5 * Math.sin(seed + j * 1.7), z, r * .11, 0, 0);
    }
  });
  const g = new T.BufferGeometry();
  g.setAttribute("position", new T.Float32BufferAttribute(xyz, 3));
  g.setAttribute("normal", new T.Float32BufferAttribute(xyz.map((_, i) => +(i % 3 === 2)), 3));
  g.setAttribute("color", new T.Float32BufferAttribute(rgb, 3));
  g.name = "paint splats " + n;
  g.userData.cell = 171;
  return walls[n] = [null, g];
}

const isleTrees = () => kit("river isle", a => {
  ball(a, 0x6f9445, 0, -.4, 0, 9, 1.4, 6);
  for (let i = 0; i < 7; i++) {
    const x = -5.6 + i * 1.8, z = 2 * Math.sin(i * 2.3), h = 2 + Math.abs(Math.sin(i * 3));
    cyl(a, 0x6b4636, x, 1.6, z, .2, 2.6);
    ball(a, [0x3f8f45, 0x78b04c, 0x559c4f][i % 3], x, 2.7 + h * .5, z, h * .7, h * .8, h * .7);
  }
});

const kites = () => kit("prairie kites", a => {
  for (const [x, y, c, d] of [[0, 0, red, gold], [5, 4, blue, cream], [-5, 2.5, 0x9c5cf0, aqua]]) {
    const g = group(a, x, y, 0);
    box(g, c, 0, 0, 0, 1.9, 1.9, .1).rotation.z = Math.PI / 4;
    box(g, d, 0, 0, -.06, .16, 2.6, .06);
    box(g, d, 0, 0, -.06, 2.6, .16, .06);
    for (let i = 1; i < 5; i++) box(g, i % 2 ? d : c, .28 * Math.sin(i * 1.7), -1.4 - i * .6, 0, .5, .26, .06).rotation.z = i;
  }
}, false);

const themes = {
  farm: { near: ["mailbox", "signpost", "sunflowers", "crates", "barrels"], bloom: [daisies, prairie], grass: [0x3f7a2c, 0xb5d84a],
    mid: ["windpump", "cows", "coop", "sunflowers", "tractor", "rolls", "cottonwoods", "picnic", "cart", "cows", "kites"],
    hills: [0x5d9a5a, 0xa9c65a, [0x3f8a45, 0x6bb04a, 0xd0b03f], [0xd0523e, 0xf0dfc0, 0xb8443c]] },
  gold: { near: ["mailbox", "barrels", "signpost", "crates", "sunflowers"], bloom: [blanket, daisies], grass: [0x8a7a2c, 0xf0cf62],
    mid: ["windpump", "cows", "rolls", "cottonwoods", "tractor", "pumpjack", "coop", "sunflowers", "wagon", "kites"],
    hills: [0x9c8a4a, 0xd9b95c, [0x6f8a3c, 0xa9a044, 0x5d8a4a], [0xc65a3e, 0xe9d2a8, 0xb88a5a]] },
  mesa: { near: ["barrels", "signpost", "mailbox", "crates"], bloom: [blanket, prairie], grass: [0x7a5a2c, 0xe2b35c],
    mid: ["windpump", "cows", "rolls", "pumpjack", "pines", "wagon", "cows", "coop", "kites"],
    hills: [0xa8523a, 0xd98a52, [0x5c7a44, 0x86924a, 0x4a6b45], null] },
  brick: { near: ["tree", "planter", "bench", "cafe", "news", "tree", "bikes", "foodRed", "tree", "busker", "planter"], bloom: [parkBed, daisies], grass: [0x4b8a3c, 0xa9d45a], mid: [] },
  river: { near: ["planter", "bench", "tree", "foodAqua", "bikes", "tree", "busker"], bloom: [parkBed, daisies], grass: [0x3f7f3c, 0xa4d05a],
    mid: ["picnic", "balloons", "cottonwoods", "kites"] },
  field: { near: ["cones", "luggage", "sock"], bloom: [daisies, prairie], grass: [0x4a8a35, 0xb2d65a], mid: ["biplane", "luggage", "biplane2", "balloons", "kites", "rolls"],
    hills: [0x5d9a5a, 0xa9c65a, [0x3f8a45, 0x6bb04a, 0x8ab04a], [0xe6e0d0, 0xd0523e, 0x8fa8c0]] },
  city: { near: ["tree", "foodRed", "hydrant", "tree", "cafe", "news", "planter", "tree", "bikes", "foodAqua", "bench", "tree", "busker"], bloom: [parkBed, daisies], grass: [0x3f7f3c, 0x9ccc58], mid: [] },
  mall: { near: ["palms", "arcade", "palms", "bench", "palms"], bloom: null, mid: [] },
  neon: { near: ["foodRed", "arcade", "news", "foodAqua", "palms", "busker", "bikes"], bloom: null, mid: [] },
};
const themeOf = ["farm", "gold", "brick", "city", "gold", "mesa", "river", "mall", "field", "river", "neon", "city", "mesa", "brick", "city"];
const waterfront = ["planter", "viewer", "bench", "tree", "foodAqua"];

export function dressStreets({ route, id, at, world, stations, reserved, onBridge }) {
  const theme = themes[themeOf[id]];
  if (!theme) return;
  const { length, frame, cuts, streets, landmarks } = route;
  const roads = [];
  for (let d = 0; d < length; d += 4) roads.push(route.point(d));
  for (const cut of cuts) roads.push(...cut.path.getPoints(60));
  const clear = (d, x, r) => {
    const { x: px, z: pz } = frame(d, x).pos;
    return !roads.some(q => (q.x - px) ** 2 + (q.z - pz) ** 2 < r * r);
  };
  // Leave a pocket around every blaster stand, and every labelled landmark.
  const stands = verges({ ...route, stations });
  const gap = (a, b) => Math.abs((a - b + length * 1.5) % length - length / 2);
  const pocket = (d, x, r) => stands.some(s => gap(s.d, d) < r + 3.9 && Math.abs(s.x - x) < r + 3.9);
  const marked = (d, s, r) => landmarks.some(m => m.side === s && gap(m.d, d) < r);
  const cutAt = (d, s) => cuts.some(c => d > c.start - 16 && d < c.end + 16 && s === c.side);
  // Everything already standing here keeps its place.
  const taken = new Map(), pad = 4, box3 = new T.Vector3();
  world.updateMatrixWorld();
  world.traverse(o => {
    const { shape } = o.userData;
    if (!shape) return;
    box3.setFromMatrixPosition(o.matrixWorld);
    const e = o.matrixWorld.elements;
    const w = Math.max(Math.hypot(e[0], e[2]), Math.hypot(e[8], e[10])) * (shape === "box" ? .5 : 1);
    const h = Math.hypot(e[4], e[5], e[6]);
    const flat = h < .3 && w > 2;
    const n = Math.ceil(w / pad);
    for (let i = -n; i <= n; i++) for (let j = -n; j <= n; j++) {
      const key = Math.floor(box3.x / pad) + i + "/" + (Math.floor(box3.z / pad) + j);
      if (!taken.has(key)) taken.set(key, []);
      taken.get(key).push([box3.x, box3.z, w, Math.hypot(e[8], e[10]) * .5, shape === "box" ? e : null, flat]);
    }
  });
  const used = [];
  function free(d, x, r, soil = false) {
    const { x: px, z: pz } = frame(d, x).pos;
    if (used.some(p => (p.x - px) ** 2 + (p.z - pz) ** 2 < (p.r + r) ** 2)) return false;
    const n = Math.ceil(r / pad);
    for (let i = -n; i <= n; i++) for (let j = -n; j <= n; j++) {
      const list = taken.get(Math.floor(px / pad) + i + "/" + (Math.floor(pz / pad) + j));
      if (list?.some(([qx, qz, w, , e, flat]) => {
        if (flat && !soil) return false;
        const dx = px - qx, dz = pz - qz;
        if (!e) return dx * dx + dz * dz < (w + r) ** 2;
        // Test the turned footprint, not a circle round a long shopfront.
        const a = Math.hypot(e[0], e[2]) || 1, b = Math.hypot(e[8], e[10]) || 1;
        const u = Math.max(0, Math.abs(dx * e[0] + dz * e[2]) / a - a / 2);
        const v = Math.max(0, Math.abs(dx * e[8] + dz * e[10]) / b - b / 2);
        return u * u + v * v < r * r;
      })) return false;
    }
    return true;
  }
  // A pavement slab marks the town blocks on a farm circuit.
  function paving(d, x) {
    const { x: px, z: pz } = frame(d, x).pos;
    return !!taken.get(Math.floor(px / pad) + "/" + Math.floor(pz / pad))?.some(([qx, qz, , , e, flat]) => {
      if (!flat || !e) return false;
      const dx = px - qx, dz = pz - qz, a = Math.hypot(e[0], e[2]), b = Math.hypot(e[8], e[10]);
      return Math.abs(dx * e[0] + dz * e[2]) < a * a / 2 && Math.abs(dx * e[8] + dz * e[10]) < b * b / 2;
    });
  }
  function plot(d, x, r, face) {
    if (!clear(d, x, r + (Math.abs(x) < 14.5 ? 7.6 : 13.4)) || pocket(d, x, r) || !free(d, x, r)) return null;
    const { pos } = frame(d, x);
    used.push({ x: pos.x, z: pos.z, r });
    const a = at(d, x);
    if (face !== undefined) {
      const eye = frame(d - face).pos;
      a.rotation.y = Math.atan2(pos.x - eye.x, pos.z - eye.z);
    } else if (x > 0) a.rotation.y += Math.PI;
    return a;
  }
  const spinners = [];
  const spin = (a, made, x, y, z, rate, sway) => {
    const g = group();
    put(g, made);
    batch(g, surface);
    a.updateMatrixWorld(true);
    g.position.set(x, y, z).applyMatrix4(a.matrixWorld);
    g.rotation.y = a.rotation.y;
    world.add(g);
    const base = g.position.clone();
    spinners.push((t, eye) => {
      g.visible = eye.distanceToSquared(base) < 200 ** 2;
      if (!g.visible) return;
      if (sway) {
        g.position.y = base.y + .8 * Math.sin(t * .9 + base.x);
        g.rotation.z = .16 * Math.sin(t * 1.7 + base.z);
      } else if (rate > 0) g.rotation.z = t * rate;
      else g.rotation.y = t * rate;
    });
  };
  const P = {
    mailbox: [.8, a => put(a, mailbox())], signpost: [1, a => put(a, signpost())],
    sunflowers: [2.8, a => put(a, sunflower(), 0, 0, 0, .95)],
    crates: [1.8, a => put(a, crates(), 0, 0, 0, .85)], barrels: [2, a => put(a, barrels(), 0, 0, 0, .8)],
    windpump: [3.4, a => { put(a, windpump()); spin(a, pumpWheel(), 0, 11.4, -.7, .95); }],
    pumpjack: [3.6, a => put(a, pumpjack())], coop: [4, a => put(a, coop())], cows: [3.8, a => put(a, cows())],
    tractor: [3.4, a => put(a, tractor(), 0, 0, 0, .85, .7)], wagon: [4, a => put(a, wagon(), 0, 0, 0, .9, .9)],
    rolls: [3.2, a => { put(a, hayRoll(), -1.5, 0, 0, .95, .3); put(a, hayRoll(), 1.7, 0, .6, .95, -.5); put(a, hayRoll(), 0, 2.2, .3, .8, .2); }],
    cart: [3.2, a => put(a, cart(), 0, 0, 0, 1, .6)], picnic: [3, a => put(a, picnic())],
    cottonwoods: [4.5, cottonwoods], pines: [4, (a, i) => { pine(a, 0, 0, i); pine(a, 3.6, 2.6, i + 3); }],
    kites: [2.2, a => { person(a, 1, -.6, 0, 0, .8); person(a, 3, .8, 0, .5, .7); spin(a, kites(), 0, 13, 4, 0, true); }],
    balloons: [1.8, a => put(a, balloons("town", [red, gold, aqua, blue, 0xff7ab8]))],
    tree: [1, a => put(a, treeBox())], planter: [1.6, a => put(a, planter())], bench: [1.4, (a, i) => put(a, bench(i % 4))],
    cafe: [3, a => put(a, cafe())], news: [1.3, a => put(a, newsstand())], bikes: [1.8, a => put(a, bikes())],
    foodRed: [1.9, a => put(a, foodCart("red", red))], foodAqua: [1.9, a => put(a, foodCart("aqua", aqua))],
    busker: [1.8, a => { const b = group(a); b.rotation.y = Math.PI / 2; put(b, busker()); }],
    hydrant: [.6, a => put(a, hydrant(), 0, 0, 0, 1.1)], viewer: [1.1, a => { const b = group(a); b.rotation.y = Math.PI; put(b, telescope(), 0, 0, 0, 1, Math.PI / 2); }],
    cones: [1.8, a => put(a, cones())], luggage: [4.4, a => put(a, luggage())], sock: [1.2, a => put(a, windsock())],
    biplane: [4.6, a => put(a, biplane(red), 0, 0, 0, .95, .5)], biplane2: [4.6, a => put(a, biplane(blue), 0, 0, 0, .95, -.4)],
    palms: [1.5, a => put(a, palms())], arcade: [2.2, a => put(a, gumballs())],
  };
  const waterAt = d => streets.find(s => d >= s.start && d < s.end)?.water;
  const rural = !!theme.hills;
  let n = 0;
  // Golden steps visit the whole kit before a prop comes round again.
  const pick = k => (k * .618034) % 1;
  for (let d = 14; d < length - 8; d += rural ? 17 : 9.5) for (const side of both) {
    n++;
    if (onBridge(d) || reserved?.(d, side) || marked(d, side, 22) || cutAt(d, side)) continue;
    const wet = waterAt(d) === side;
    const town = rural && paving(d, side * 11.5);
    const list = wet ? waterfront : town ? themes.brick.near : theme.near, name = list[pick(n) * list.length | 0];
    if (!P[name]) continue;
    const [r, build] = P[name];
    // Pavement furniture lines up against the shopfronts. Farm props sit
    // over the fence. Waterfront props have only the narrow promenade.
    const lanes = wet ? [8.9 + r] : rural && !town ? [14.6 + r, 17 + r, 21 + r] : [14 - r, 12.9 - r, 9.2 + r, 15.2, 18];
    for (const lane of lanes) {
      const a = plot(d, side * lane, r * .92, rural && !town && r > 2 ? 9 : undefined);
      if (a) { build(a, n); break; }
    }
  }
  if (theme.mid.length) for (let d = 20; d < length - 8; d += 24) for (const side of both) {
    n++;
    if (onBridge(d) || reserved?.(d, side) || marked(d, side, 34) || waterAt(d) === side) continue;
    const name = theme.mid[pick(n) * theme.mid.length | 0], [r, build] = P[name];
    for (const lane of [21 + r, 27 + r, 34 + r, 42 + r]) {
      const a = plot(d + 4 * Math.sin(n), side * lane, r, 16);
      if (a) { build(a, n); break; }
    }
  }

  // Grass and flowers soften every unpaved verge, thickest behind the fence.
  if (theme.bloom) {
    const turf = tuft(...theme.grass), [one, two] = theme.bloom, stalks = reeds(0x8a6a2c, 0xf6d267, 1.25);
    const paved = (d, x) => !rural && Math.abs(x) < 15.5;
    for (let d = 2, i = 0; d < length; d += 3.4, i++) for (const side of both) {
      if (onBridge(d) || reserved?.(d, side) || waterAt(d) === side) continue;
      const j = i * 2 + (side > 0), wave = Math.sin(i * .17 + side) + Math.sin(i * .061 + side * 2);
      for (const lane of rural ? [9.1, 13, 17.5, 24, 33] : [17.5, 24]) {
        const x = side * (lane + (lane < 10 ? .3 : 1.7) * Math.sin(j * 2.7 + lane));
        if (paved(d, x) || !clear(d, x, lane < 10 ? 8.4 : 9)) continue;
        const pick = Math.sin(j * 1.9 + lane * 3), plant = wave + pick * .5 > .75 ? (pick > .1 ? one() : two()) : pick < -.8 && rural ? stalks : turf;
        const scale = lane < 10 ? .72 : 1 + lane * .017;
        if (!free(d, x, .2, true)) continue;
        put(at(d, x), plant, 0, -.12, 0, scale, j + lane);
      }
    }
  }
  if (rural) for (let d = 0, i = 0; d < length; d += 52, i++) for (const side of both) {
    if (waterAt(d) === side) continue;
    const x = side * (104 + 12 * Math.sin(i * 2 + side)), [low, high, trees, homes] = theme.hills;
    if (!clear(d, x, 46)) continue;
    const a = at(d, x);
    delete a.userData.slope;
    const town = homes && (i + (side > 0)) % 3 === 0;
    put(a, hill(themeOf[id] + !!town, low, high, trees, town ? homes : null), 0, -2.4, 0, 1.15, Math.PI / 2 + .4 * Math.sin(i));
  }
  if (themeOf[id] === "river") for (let d = 60; d < length; d += 160) {
    const side = waterAt(d);
    if (side && clear(d, side * 62, 26)) put(at(d, side * 62), isleTrees(), 0, 0, 0, 1.3, d);
  }
  if (!["mall", "neon"].includes(themeOf[id])) for (let d = 120, i = 0; d < length; d += 410, i++) {
    const a = at(d, (i % 2 ? 1 : -1) * 34);
    spin(a, flock(rural ? "larks" : "pigeons", rural ? 0x4a3d52 : 0xe6eaf2, 8, 12, .62), 0, rural ? 19 : 27, 0, -.4);
  }
  if (["mall", "field"].includes(themeOf[id])) paintWalls(world, roads);
  const before = world.userData.animate;
  world.userData.animate = (t, eye) => {
    before?.(t, eye);
    for (const step of spinners) step(t, eye);
  };
}

// Splash the big walls and shutters that face the traffic.
function paintWalls(world, roads) {
  const faces = [], at = new T.Vector3(), out = new T.Vector3();
  world.updateMatrixWorld();
  world.traverse(o => {
    const { scale, position } = o;
    if (o.userData.shape !== "box" || position.y + scale.y / 2 < 6 || scale.y < 5) return;
    for (const [nx, nz] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
      const width = nx ? scale.z : scale.x;
      if (width < 9 || width > 60) continue;
      at.set(nx / 2, 0, nz / 2).applyMatrix4(o.matrixWorld);
      out.set(nx, 0, nz).transformDirection(o.matrixWorld);
      const toward = q => {
        const x = q.x - at.x, z = q.z - at.z;
        return (x * out.x + z * out.z) / Math.hypot(x, z);
      };
      let near = 1600, index = -1;
      roads.forEach((q, i) => {
        const far = (q.x - at.x) ** 2 + (q.z - at.z) ** 2;
        if (far < near) { near = far; index = i; }
      });
      // Either beside the road, or an end wall the traffic drives towards.
      if (index >= 0 && Math.max(toward(roads[index]), toward(roads[Math.max(0, index - 8)])) > .75) faces.push({ o, nx, nz, width, near, x: at.x, z: at.z });
    }
  });
  faces.sort((a, b) => a.near - b.near);
  const done = [];
  for (const { o, nx, nz, width, x, z } of faces) {
    if (done.some(p => (p.x - x) ** 2 + (p.z - z) ** 2 < 11 ** 2)) continue;
    done.push({ x, z });
    const wall = group(o.parent), top = o.position.y + o.scale.y / 2;
    wall.position.set(o.position.x, 0, o.position.z);
    wall.rotation.copy(o.rotation);
    const size = Math.min(1.15, (top - 1) / 6.2, width / 11), count = width > 28 ? 2 : 1;
    for (let i = 0; i < count; i++) {
      const along = (i - (count - 1) / 2) * width / count;
      put(wall, splats((done.length + i) % 3), nx * (o.scale.x / 2 + .4) + (nz ? along : 0), 1 + 2.9 * size,
        nz * (o.scale.z / 2 + .4) + (nx ? along : 0), size, Math.atan2(nx, nz));
    }
  }
}
