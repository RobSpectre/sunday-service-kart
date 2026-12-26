// Buildings, food stands and farm life for the forest circuit. The front of
// each model faces local -Z and its origin rests on the ground.
import * as T from "three";
import { churchCross, clock, moving } from "./cosmo-parts.js";
import { group, box, bulb, cyl, beam, prop, fans, parasol, luminous, flag, pick, chance, both, tau,
  white, ink, steel, red, gold, blue, mint, pink, orange } from "./gp-craft.js";

const stone = [0x9a9184, 0x8a8278, 0xa99f8d, 0x7f7a73], slate = 0x3b4350, timber = 0x7a4a2c, honey = 0xb87a42;
const cream = 0xfff0cf, glass = 0x35566f, pane = 0xffd98a, geranium = 0xe8415c;
const tricolour = [ink, gold, red];

const prism = a => {
  const shape = new T.Shape([[-.5, 0], [0, 1], [.5, 0]].map(p => new T.Vector2(...p)));
  const g = new T.ExtrudeGeometry(shape, { depth: 1, bevelEnabled: false });
  g.translate(0, 0, -.5);
  const n = g.attributes.position.count;
  g.setIndex(Array.from({ length: n }, (_, i) => i));
  a.add(new T.Mesh(g, new T.MeshLambertMaterial({ color: 0xffffff })));
};
// The unit gable takes any colour and stretch from its instance.
export const gable = (a, tint, x, y, z, w, h, d, turn = 0) => prop(a, "gable", prism, x, y, z, [w, h, d], turn, tint, 8, .14);
function pitched(a, tint, trim, y, w, h, d) {
  gable(a, trim, 0, y, 0, w, h, d);
  const slope = Math.hypot(w / 2 + .8, h * (1 + 1.6 / w)), tilt = Math.atan2(h, w / 2);
  for (const s of both) box(a, tint, s * (w / 4 + .3), y + h / 2 + .02, 0, slope, .42, d + 1.7).rotation.z = -s * tilt;
}
function window(a, x, y, z, w, h, flowers, on) {
  box(a, white, x, y, z, w + .3, h + .3, .2);
  box(a, on ? pane : glass, x, y, z - .06, w, h, .2);
  box(a, white, x, y, z - .14, .1, h, .12);
  box(a, white, x, y + h * .12, z - .14, w, .1, .12);
  if (!flowers) return;
  box(a, timber, x, y - h / 2 - .22, z - .32, w + .5, .3, .5);
  box(a, geranium, x, y - h / 2 + .04, z - .36, w + .4, .34, .5);
}

export function cottage(a, i = 0, w = 10, d = 8) {
  const h = 5.4 + (i % 3) * .9, wall = pick(stone, i);
  box(a, wall, 0, h / 2 - .6, 0, w, h + 1.2, d).userData.surface = "stone";
  for (const s of both) for (const y of [.8, 2.5, 4.2]) box(a, 0xc4b9a4, s * (w / 2 - .32), y, -d / 2 + .1, .8, .7, .5);
  pitched(a, slate, wall, h, w, 3.5 + (i % 2), d);
  box(a, 0x6d655c, w * .24, h + 2.8, d * .2, 1.1, 3.8, 1.1);
  box(a, pick([0x35628a, 0x9b3a33, 0x3d6b45, 0xe5b84a], i), i % 2 ? 1.6 : -1.6, 1.25, -d / 2 - .08, 1.3, 2.5, .22);
  for (const s of both) window(a, s * w * .32, 1.8, -d / 2 - .06, 1.35, 1.6, true, i % 3 === 0 && s > 0);
  for (const x of [-.32, 0, .32]) window(a, x * w, h - 1.3, -d / 2 - .06, 1.1, 1.3, i % 2 === 0, (i + Math.round(x * 3)) % 3 === 0);
  for (const s of both) {
    const wing = group(a, s * w / 2, 0, 0);
    wing.rotation.y = -s * Math.PI / 2;
    for (const x of both) window(wing, x * d * .24, h * .52, -.06, 1.1, 1.4);
  }
}

export function church(a) {
  const wall = 0xa1978a;
  box(a, wall, 0, 4, 9, 11, 9.6, 21).userData.surface = "stone";
  const nave = group(a, 0, 0, 9);
  pitched(nave, slate, wall, 8.6, 11, 6, 21);
  for (const s of both) for (const z of [2.6, 7.4, 12.2, 17]) {
    box(a, 0x4e84a8, s * 5.6, 4.6, z, .24, 4, 1.4);
    box(a, 0xc4b9a4, s * 5.7, 4, z + 2.4, .9, 7.6, .8);
  }
  box(a, wall, 0, 10, -2.4, 7, 22, 7).userData.surface = "stone";
  for (const y of [6, 13.4, 20.8]) box(a, 0xc8bfae, 0, y, -2.4, 7.6, .5, 7.6);
  const spire = box(a, slate, 0, 27, -2.4, 5.3, 12.4, 5.3);
  spire.userData.shape = "spire";
  churchCross(a, 0, 33.2, -2.4, 1.2);
  clock(a, 0, 17.4, -6, 1.9);
  box(a, 0x5c3a28, 0, 2, -5.96, 2.4, 4.2, .3);
  for (const s of both) box(a, ink, s * 1.2, 11, -5.95, .8, 2.4, .24);
}

export function hotel(a, sign) {
  const w = 30, d = 13;
  box(a, 0xf3e6cc, 0, 5.4, 0, w, 12, d);
  box(a, pick(stone, 1), 0, 1.2, -.1, w + .4, 3.6, d + .3).userData.surface = "stone";
  for (const y of [3.1, 7.3, 11.4]) box(a, 0xb9a98c, 0, y, 0, w + .7, .4, d + .7);
  const attic = box(a, slate, 0, 13.1, 0, w - .6, 3.4, d - 1);
  attic.userData.surface = "tiles";
  for (const s of both) {
    box(a, slate, 0, 13, s * (d / 2 - .6), w + .2, 3.7, .5).rotation.x = s * -.32;
    box(a, 0xf3e6cc, s * 10.2, 8.4, -1.1, 6, 14.6, d);
    gable(a, 0xf3e6cc, s * 10.2, 15.6, -1.1, 6, 3.2, d);
    for (const t of both) box(a, slate, s * 10.2 + t * 1.8, 17.3, -1.1, 4.8, .4, d + 1.2).rotation.z = -t * .82;
    window(a, s * 10.2, 14, -7.7, 1.7, 2, true, true);
  }
  for (let i = 0; i < 9; i++) {
    const x = (i - 4) * 3.3, z = Math.abs(x) > 7.2 && Math.abs(x) < 13.2 ? -7.66 : -6.6;
    for (const y of [5.3, 9.4]) {
      window(a, x, y, z, 1.5, 2.1, true, (i * 3 + y) % 4 < 1);
      for (const s of both) box(a, 0x3f7a5c, x + s * 1.15, y, z - .02, .6, 2.2, .16);
    }
    if (i === 4) continue;
    window(a, x, 1.5, z - .12, 2, 2, false, i % 2 === 0);
    box(a, i % 2 ? red : white, x, 3.2, z - 1, 3.1, .16, 2.3).rotation.x = .3;
  }
  box(a, 0x5c3a28, 0, 1.4, -6.7, 2.4, 3.2, .3);
  for (const x of [-4.2, 0, 4.2]) {
    box(a, slate, x, 14, -5.6, 1.9, 2.2, 2);
    window(a, x, 13.9, -6.62, 1.1, 1.4, false, true);
    gable(a, slate, x, 15, -5.6, 2.5, 1.2, 2.4);
  }
  sign(a, "HOTEL DES SAPINS", 0, 7.5, -7.1, 13, 1.7, "#7b2331");
  for (const [i, c] of [tricolour, [red, white, blue], [mint, white, orange]].entries()) flag(a, (i - 1) * 5, 14.6, -1, 6.6, c);
  for (let i = 0; i < 6; i++) parasol(a, (i - 2.5) * 4.7, 0, -10.6 - (i % 2) * 1.6, 1.25, pick([red, gold, white], i));
  for (let i = 0; i < 6; i++) cyl(a, white, (i - 2.5) * 4.7, .7, -10.6 - (i % 2) * 1.6, .8, .12);
}

// Sixteen metres of the new pits. Neighbouring bays share one long roof wave.
const wave = u => 10.6 + 2.3 * Math.sin(u * 1.15) + 1.1 * Math.sin(u * .46);
export function pitBay(a, i, w = 16) {
  box(a, 0xe9eef2, 0, 2.6, 7.5, w, 7.6, 14);
  box(a, 0x26323f, 0, 2.3, .4, w - .4, 4.2, .4);
  for (const x of [-1, 0, 1]) {
    const tint = pick([red, gold, mint, blue, orange, 0xffffff], i * 3 + x + 1);
    box(a, tint, x * w / 3, 4.7, .1, w / 3 - .3, .7, .5);
    for (const s of both) box(a, 0xdfe6ec, x * w / 3 + s * (w / 6 - .16), 2.3, .1, .32, 4.4, .6);
    box(a, 0xf7f3e8, x * w / 3 - 1, .7, 1, 1.5, 1, 1);
    box(a, tint, x * w / 3 + 1, 1, .9, 1.1, 1.7, .7);
    box(a, pane, x * w / 3, 3.7, .16, w / 3 - 1, .14, .1).userData.lit = true;
  }
  box(a, white, 0, 5.4, -1.2, w, .4, 3.4);
  box(a, glass, 0, 7.6, 2.4, w, 3.9, .3);
  for (let k = 0; k <= 6; k++) box(a, white, (k / 6 - .5) * w, 7.6, 2.2, .16, 4, .22);
  box(a, white, 0, 6.5, -2.8, w, .12, .12);
  for (let k = 0; k <= 8; k++) box(a, white, (k / 8 - .5) * w, 6, -2.8, .08, 1, .08);
  fans(a, -w / 4, 5.6, -1.2, i, .8);
  fans(a, w / 4, 5.6, -1.6, i + 1, .8);
  for (let k = 0; k < 4; k++) {
    const u = i + k / 4, y = wave(u), v = wave(u + .25), x = (k - 1.5) * w / 4;
    const tilt = Math.atan2(v - y, w / 4), mid = (y + v) / 2;
    box(a, white, x, mid, 4.8, w / 4 / Math.cos(tilt) + .06, .46, 21).rotation.z = tilt;
    box(a, red, x, mid - .06, -5.8, w / 4 / Math.cos(tilt) + .06, .7, .3).rotation.z = tilt;
    beam(a, 0xc7d2da, x, 5.6, 1.4, x, mid - .2, -3.6, .24);
  }
}
export function oldPit(a, i, sign) {
  box(a, 0xf3efe2, 0, 1.9, 3.4, 11.6, 5, 6.6);
  box(a, 0x27303d, 0, 1.7, .06, 10.8, 3.1, .3);
  for (let k = -1; k <= 1; k++) {
    box(a, pick([0x3f7a5c, 0xb23b34, 0x2d5f94], i + k + 1), k * 3.7, 2.9, -.08, 3.3, .8, .3);
    box(a, 0xf3efe2, k * 3.7 + 1.85, 1.7, -.1, .4, 3.4, .5);
  }
  box(a, 0xd8d1bd, 0, 4.5, 2.4, 12, .4, 9.4);
  box(a, i % 2 ? red : gold, 0, 4.9, -2.2, 12, .7, .2);
  fans(a, 0, 4.7, .6, i, 1.1);
  if (i % 3 === 1) sign(a, "OLD PITS", 0, 6.1, -2, 6, 1.4, "#22405f");
}

// A wooden kiosk crowned with its own giant snack.
function kiosk(a, sign, name, tint, board) {
  box(a, honey, 0, 1.3, 0, 7.6, 3, 4.6);
  for (let k = -3; k <= 3; k++) box(a, timber, k * 1.1, 1.3, -2.34, .12, 2.8, .1);
  box(a, cream, 0, 2.02, -2.5, 8, .2, .7);
  box(a, ink, 0, 3.1, -.6, 7.2, 2, 3.2);
  for (const s of both) box(a, timber, s * 3.7, 3.2, -2.3, .26, 3.2, .26);
  for (let k = -4; k <= 4; k++) box(a, k % 2 ? tint : white, k * .96, 4.8, -.7, .97, .2, 6).rotation.x = -.2;
  sign(a, name, 0, 1, -2.42, 6.8, 1.6, board);
  luminous(box(a, 0xffe9a8, 0, 4, -2.5, 6.6, .2, .2));
}
export function waffleStand(a, sign) {
  kiosk(a, sign, "WAFFLES", gold, "#8b4a1f");
  const w = group(a, 0, 8.4, -.2);
  w.rotation.set(-.12, .2, .08);
  prop(w, "waffle", b => {
    box(b, 0xc67a2c, 0, 0, 0, 6.2, 6.2, .8);
    for (let i = -3; i <= 3; i++) for (const s of both) {
      box(b, 0xf0b24c, i, 0, s * .42, .34, 6.4, .46);
      box(b, 0xf0b24c, 0, i, s * .42, 6.4, .34, .46);
    }
    bulb(b, 0xfffcf2, -.6, 1, -.9, 1.5, 1.1, .8);
    bulb(b, 0xfffcf2, .7, .5, -.9, 1.2, .9, .7);
    bulb(b, 0xfffcf2, .1, 1.7, -1, .8, .8, .6);
    for (const [x, y] of [[-1.3, .3], [.4, 1.5], [1.3, -.1]]) {
      bulb(b, 0xe5233f, x, y, -1.6, .55, .66, .5);
      box(b, 0x4b9b3c, x, y + .6, -1.6, .6, .16, .5);
    }
  }, 0, 0, 0, 1, 0, 0xffffff, 10, .08);
}
export function chipStand(a, sign) {
  kiosk(a, sign, "CHIPS", red, "#a3252d");
  prop(a, "chips", b => {
    cyl(b, white, 0, 2, 0, .7, 4, "y", 2.3);
    for (let i = 0; i < 6; i++) {
      const g = group(b);
      g.rotation.y = i * tau / 6;
      box(g, red, 0, 2.1, -1.52, .7, 3.7, .12).rotation.x = -.4;
    }
    for (let i = 0; i < 22; i++) {
      const r = 1.9 * Math.sqrt(chance(i + 3)), t = i * 2.4;
      const s = box(b, i % 3 ? 0xffd34d : 0xf4b52e, r * Math.cos(t), 5 + chance(i) * .9, r * Math.sin(t), .5, 3.4, .5);
      s.rotation.set(.22 * Math.sin(t), t, -.22 * Math.cos(t));
    }
    bulb(b, 0xfff6cf, .4, 5.4, -1.5, 1.1, .8, .7);
  }, 0, 5.3, 0, .92, .3, 0xffffff, 12, .1);
}

export function chalet(a, i = 0) {
  box(a, 0xf1e6d0, 0, 1.2, 0, 11, 4, 9);
  box(a, honey, 0, 5, 0, 11.4, 4, 9.4).userData.surface = "boards";
  pitched(a, pick([0x7d3b2c, 0x4b4038, 0x5e6b45], i), honey, 6.9, 12.6, 4, 11.6);
  for (const s of both) {
    window(a, s * 3.4, 1.5, -4.56, 1.8, 1.7, true, i % 2 === 0);
    window(a, s * 3.2, 5.2, -4.76, 1.8, 1.7, false, true);
    window(a, s * 1.1, 8.4, -5.86, 1, 1.1, false, s > 0);
    beam(a, timber, s * 6.4, 6.6, -6.7, 0, 11.4, -6.7, .4);
  }
  box(a, 0x7a3329, 0, 1.4, -4.6, 1.5, 2.8, .3);
  box(a, timber, 0, 3.3, -5.6, 11.8, .3, 2.2);
  for (let k = 0; k <= 12; k++) box(a, timber, (k / 12 - .5) * 11.6, 3.9, -6.6, .14, 1.1, .14);
  box(a, timber, 0, 4.4, -6.6, 11.8, .2, .24);
  box(a, geranium, 0, 4.1, -6.8, 11, .5, .4);
  box(a, 0x3d7a3c, 0, 3.7, -6.8, 11.2, .3, .44);
  for (let k = 0; k < 4; k++) box(a, k % 2 ? 0x8a5a35 : 0xa06b41, 6.6, .5 + k * .42, .6, 1.4, .42, 4.4);
}

const cow = a => {
  bulb(a, white, 0, 1.5, 0, .82, .86, 1.45);
  for (const [x, y, z, r] of [[.62, 1.8, .4, .42], [-.6, 1.7, -.5, .46], [-.5, 2, .7, .36], [.55, 1.4, -.8, .34]]) bulb(a, ink, x, y, z, r * .6, r, r * 1.2);
  for (const s of both) for (const z of [-.95, .95]) {
    box(a, white, s * .48, .52, z, .28, 1.1, .3);
    box(a, ink, s * .48, .1, z, .32, .2, .34);
  }
  bulb(a, white, 0, 2.05, -1.6, .5, .58, .62);
  bulb(a, 0xffb0a8, 0, 1.85, -2.12, .42, .34, .3);
  for (const s of both) {
    bulb(a, ink, s * .34, 2.25, -2.02, .1, .14, .08);
    bulb(a, ink, s * .66, 2.3, -1.5, .34, .16, .2);
    beam(a, cream, s * .26, 2.5, -1.5, s * .44, 2.9, -1.6, .13);
  }
  bulb(a, gold, 0, 1.42, -1.62, .22, .26, .22);
  beam(a, ink, 0, 2, 1.4, .2, 1, 1.75, .12);
};
export const cows = (a, i, n = 4) => {
  for (let k = 0; k < n; k++)
    prop(a, "cow", cow, (k - (n - 1) / 2) * 5 + 2 * chance(i + k), 0, 5 * chance(i * 3 + k) - 2.5, 1.15, i + k * 1.7, k % 3 === 2 ? 0xe0a273 : 0xffffff, 9, .16);
};

const tent = a => {
  const hull = new T.SphereGeometry(1, 10, 6, 0, tau, 0, Math.PI / 2);
  a.add(new T.Mesh(hull, new T.MeshLambertMaterial({ color: 0xffffff })));
  a.children.at(-1).scale.set(2.1, 1.7, 2.1);
  box(a, 0x4a4a55, 0, .62, -1.78, 1, 1.2, .5).rotation.x = -.3;
  for (const s of both) beam(a, 0xdddddd, s * 2, .05, 0, 0, 1.75, 0, .08);
};
const ridgeTent = a => {
  prism(a);
  a.children[0].scale.set(3.4, 2.3, 4.4);
  box(a, 0x3e3f4c, 0, .7, -2.12, .9, 1.4, .24);
};
const camper = a => {
  box(a, 0xffffff, 0, 1.1, 0, 2.1, 1, 5);
  box(a, 0xfff7e6, 0, 2.05, .1, 2, 1, 4.6);
  box(a, 0x2c4056, 0, 2.05, -.1, 2.06, .62, 4);
  box(a, 0xfff7e6, 0, 2.05, .4, 2.1, .7, .2);
  box(a, 0x2c4056, 0, 2.05, -2.2, 1.7, .66, .1);
  box(a, 0xfff7e6, 0, 2.7, .4, 1.9, .34, 3.6);
  for (const s of both) {
    bulb(a, 0xfff2b0, s * .66, 1.2, -2.5, .2, .2, .1);
    for (const z of [-1.6, 1.6]) cyl(a, 0x20232c, s * .95, .5, z, .5, .34, "x");
  }
  box(a, 0xcfd3d8, 0, .74, -2.52, 2, .2, .2);
};
export const tents = (a, x, z, i) => prop(a, i % 3 ? "tent" : "ridgeTent", i % 3 ? tent : ridgeTent, x, 0, z, 1 + .25 * chance(i), i * 1.1, pick([red, gold, blue, mint, orange, 0x9acb4b, pink], i), 8, .3);
export const van = (a, x, z, i, turn = i) => prop(a, "camper", camper, x, 0, z, 1.05, turn, pick([0xffffff, 0xffa24d, 0x74c6e6, 0xff8f8a, 0xb5da6c], i), 9, .22);

// A lively field of tents, vans, picnic tables and flags.
export function camp(a, i, w = 30, d = 16) {
  let n = 0;
  for (let x = -w / 2 + 2; x < w / 2; x += 6) for (let z = -d / 2 + 2; z < d / 2; z += 5.6, n++) {
    const u = x + 2 * chance(i * 9 + n), v = z + 1.6 * chance(i * 5 + n * 3);
    const kind = Math.floor(chance(i * 31 + n * 7) * 9);
    if (kind < 5) tents(a, u, v, i + n);
    else if (kind < 7) van(a, u, v, i + n, chance(n) * 6);
    else if (kind === 7) {
      box(a, honey, u, .8, v, 2.4, .16, 1);
      for (const s of both) box(a, honey, u, .45, v + s * .9, 2.4, .14, .4);
      parasol(a, u, .4, v, 1.4, pick([red, white, gold, blue], n));
    } else flag(a, u, 0, v, 7 + 3 * chance(n), pick([tricolour, [red, white, blue], [mint, white, red], [orange, white], [ink, red, gold]], n), i);
  }
  for (let k = 0; k * 9.4 < w; k++) fans(a, (k + .5) * 9.4 - w / 2, 0, -d / 2 - 1.2, i + k);
}

export function balloonRide(a, i, sign) {
  const tints = pick([[red, gold], [blue, white], [orange, white], [mint, gold], [ink, gold, red], [pink, white]], i);
  const name = "balloon" + (i % 6);
  prop(a, name, b => {
    box(b, 0x9b6536, 0, 1.2, 0, 2.6, 2.2, 2.6);
    box(b, 0x6c4426, 0, 2.3, 0, 2.9, .3, 2.9);
    for (const x of both) for (const z of both) beam(b, ink, x * 1.2, 2.3, z * 1.2, x * 1.9, 7.4, z * 1.9, .1);
    for (let k = 0; k < 12; k++) {
      const g = new T.SphereGeometry(1, 3, 12, k * tau / 12, tau / 12), p = g.attributes.position;
      for (let v = 0; v < p.count; v++) {
        const y = p.getY(v), pull = y < 0 ? 1 - .42 * y * y : 1;
        p.setXYZ(v, p.getX(v) * 7.4 * pull, 16 + y * (y < 0 ? 9.4 : 7.6), p.getZ(v) * 7.4 * pull);
      }
      g.computeVertexNormals();
      b.add(new T.Mesh(g, new T.MeshLambertMaterial({ color: tints[k % tints.length] })));
    }
  }, 0, 0, 0, 1, 0, 0xffffff, 10, .2);
}
export function floating(a, i, height, size, animate) {
  const b = group(a, 0, height, 0);
  b.scale.setScalar(size);
  balloonRide(b, i);
  moving(b, "balloon");
  animate.push(t => b.position.y = height + 1.44 * Math.sin(.93 * t + i));
}

export function busStop(a, sign) {
  const g = group(a, -7, 0, 0);
  g.rotation.y = Math.PI / 2;
  prop(g, "bus", b => {
    box(b, 0xffc72e, 0, 1.7, 0, 2.7, 1.9, 11);
    box(b, 0xfff3d2, 0, 3, 0, 2.6, 1, 10.8);
    box(b, 0x2c4056, 0, 2.95, .1, 2.68, .74, 10);
    for (let k = -4; k <= 4; k++) box(b, 0xfff3d2, 0, 2.95, k * 1.15, 2.74, .8, .16);
    box(b, 0x2c4056, 0, 2.85, -5.44, 2.2, 1, .1);
    box(b, 0xfff3d2, 0, 3.6, 0, 2.4, .3, 10.4);
    box(b, red, 0, 1.5, 0, 2.76, .24, 11.05);
    for (const s of both) {
      bulb(b, 0xfffbd0, s * .9, 1.4, -5.5, .28, .28, .14);
      for (const z of [-3.4, 3.2]) cyl(b, 0x20232c, s * 1.2, .66, z, .66, .4, "x");
    }
  }, 0, 0, 0, 1.1, 0, 0xffffff, 12, .18);
  const s = group(a, 5.5, 0, 0);
  for (const x of both) cyl(s, 0x35628a, x * 3, 1.7, 0, .12, 3.4);
  box(s, 0x35628a, 0, 3.4, .4, 7.4, .24, 3.2);
  box(s, 0x9fc7da, 0, 1.8, 1.7, 6.6, 2.6, .12);
  box(s, honey, 0, .7, 1.1, 5.6, .18, .8);
  fans(s, 0, .1, .2, 2, .6);
  sign(s, "BUS STOP", 0, 4.3, -.9, 5, 1.4, "#1d5a94");
}

export function streamBridge(a, half) {
  for (const s of both) for (let k = -3; k <= 3; k++) {
    const x = s * half;
    box(a, pick(stone, k + 3), x, .45, k * 3.9, .7, 1.1, 3.86).userData.surface = "stone";
    box(a, 0xc4b9a4, x, 1.06, k * 3.9, .95, .2, 3.9);
    if (Math.abs(k) === 3) box(a, pick(stone, 2), x, .62, k * 4.3, 1.05, 1.16, 1.05);
  }
}

// The entry gate at the head of the camp and the podium for the pits.
export function timing(a, sign) {
  box(a, 0xe9eef2, 0, 6, 0, 8, 14, 8);
  for (const y of [4.4, 8.2]) box(a, glass, 0, y, 0, 8.3, 1.8, 8.3);
  box(a, glass, 0, 14.4, 0, 10.4, 3.4, 10.4);
  box(a, white, 0, 16.6, 0, 11.6, .7, 11.6);
  box(a, white, 0, 12.6, 0, 11, .5, 11);
  box(a, red, 0, 16.2, 0, 11.8, .3, 11.8);
  cyl(a, steel, 0, 20, 0, .16, 7);
  luminous(bulb(a, red, 0, 23.5, 0, .4));
  sign(a, "RACE CONTROL", 0, 10.6, -4.2, 7.4, 1.5, "#22405f");
}

export const gallery = {
  hotel: (a, sign) => hotel(a, sign),
  church: a => church(a),
  cottages: a => { for (let i = 0; i < 4; i++) cottage(group(a, i * 13, 0, 0), i); },
  pits: a => { for (let i = 0; i < 5; i++) pitBay(group(a, i * 16, 0, 0), i); },
  oldPits: (a, sign) => { for (let i = 0; i < 4; i++) oldPit(group(a, i * 11.6, -i * .7, 0), i, sign); },
  snacks: (a, sign) => { waffleStand(a, sign); chipStand(group(a, 13, 0, 0), sign); },
  chalets: a => { chalet(a, 0); chalet(group(a, 17, 0, 3), 1); },
  camp: a => { camp(a, 1); cows(group(a, 0, 0, -16), 2); },
  balloons: a => { for (let i = 0; i < 6; i++) balloonRide(group(a, i * 17, 0, 0), i); },
  bus: (a, sign) => busStop(a, sign),
  tower: (a, sign) => timing(a, sign),
  parapet: a => streamBridge(a, 9),
};
