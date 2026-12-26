// The harvest festival between the landmarks. Eleven districts follow the
// sectors of the lap, each with its own planting, attractions and skyline.
// The strip out to 14 m stays low, so blaster stands are easy to reach.
import * as T from "three";
import { group, box, ball, cyl, foliage, luminous } from "./scenery-parts.js";
import { moving } from "./cosmo-parts.js";
import { beam } from "./landmark-parts.js";
import { pine } from "./grove.js";
import { tau, both, kit, put, blades, blade, tuft, reeds, flowers, litter, hill, bunting,
  hayRoll, balloons, mushrooms, tent, stall, helter, castleBounce, flock } from "./trackside.js";

const ink = 0x2d194b, plum = 0x783a8b, lilac = 0xb986ff, grape = 0x583089;
const orange = 0xff8021, ember = 0xec5522, sun = 0xffb73b, honey = 0xffe879;
const cream = 0xffedcc, cocoa = 0x732f35, cedar = 0xbe6942, red = 0xdc325b;
const blush = 0xff7681, mint = 0x41ded1;
const straw = 0xd9a13f, party = [orange, blush, honey, mint, lilac];

const autumn = () => litter("autumn", [0xe0592b, 0xf2a03a, 0xc63a44, 0xf6cb52, 0x9a4a72]);
const marigold = () => flowers("marigold", [0xff9a2a, 0xffc93d, 0xff6b35]);
const aster = () => flowers("aster", [0xc58bff, 0xff8fb4, 0xf3e4ff]);
const poppy = () => flowers("poppy", [0xff5a4d, 0xffd7a0, 0xff8f5a]);
const meadow = () => tuft(0x36553a, 0xb5b858);
const amber = () => tuft(0x5b5134, 0xe0b25a);
const wheat = () => reeds(0x7d5d30, 0xffd06a, 1.45);

function core(a, tint, x, y, z, w, h, d) {
  return box(a, tint, x, y, z, w, h, d);
}

function gourd(a, x, y, z, r, tint = orange) {
  for (let i = 0; i < 5; i++) {
    const t = i * tau / 5;
    ball(a, i % 2 ? tint : 0xffa03c, x + r * .42 * Math.cos(t), y + r * .78, z + r * .42 * Math.sin(t),
      r * .66, r * .78, r * .66);
  }
  box(a, 0x5f7a3a, x, y + r * 1.62, z, r * .22, r * .5, r * .22);
}

const corn = () => kit("corn", a => {
  for (let i = 0; i < 5; i++) for (let j = 0; j < 3; j++) {
    const x = i * 1.35 - 2.7 + .22 * Math.sin(i * 5 + j), z = j * 1.3 - 1.3 + .2 * Math.cos(i * 3);
    const h = 3.3 + .5 * Math.sin(i * 2.7 + j * 4), list = [];
    list.push(blade(0, 0, 1, .1, .1, h, 0x6f8038, 0xe2c25a));
    list.push(blade(0, 0, 2.5, .1, .1, h, 0x6f8038, 0xe2c25a));
    for (let k = 0; k < 6; k++) {
      const t = k * 2.4 + i, y = .5 + k * .42, c = Math.cos(t), s = Math.sin(t);
      list.push([[[-s * .1, y, c * .1], [s * .1, y, -c * .1], [c * .95, y + .55, s * .95]], 0x55793a, 0xc4b550]);
    }
    foliage(a, 0xffffff, blades(list), x, 0, z, 1, 1, 1);
    box(a, 0xffcc4a, x + .16, h * .56, z, .2, .58, .2).rotation.z = -.4;
  }
});

export const sunflower = () => kit("sunflower", a => {
  for (let i = 0; i < 5; i++) {
    const x = (i - 2) * .95, z = .55 * Math.sin(i * 2.6), h = 2.4 + .7 * Math.abs(Math.sin(i * 2.2));
    box(a, 0x4f7f3b, x, h / 2, z, .13, h, .13);
    for (const s of both) ball(a, 0x5f9a45, x + s * .38, h * .5 + s * .2, z, .36, .08, .2);
    const head = group(a, x, h, z - .1);
    head.rotation.x = .26;
    for (let k = 0; k < 9; k++) {
      const petal = group(head);
      petal.rotation.z = k * tau / 9;
      ball(petal, k % 2 ? 0xffb52b : 0xffd545, 0, .56, 0, .17, .31, .06);
    }
    ball(head, 0x6b3524, 0, 0, -.05, .36, .36, .14);
  }
});

const scarecrow = coat => kit("scarecrow" + coat, a => {
  box(a, cocoa, 0, 1.6, .2, .2, 3.2, .2);
  cyl(a, 0x3e5ba0, 0, 1.35, 0, .52, 1.3, "y", .6);
  cyl(a, coat, 0, 2.5, 0, .68, 1.3, "y", .5);
  for (const s of both) {
    cyl(a, coat, s * 1.05, 2.92, 0, .27, 1.5, "x");
    for (let i = -1; i <= 1; i++) box(a, sun, s * 1.98, 2.92 + i * .13, 0, .5, .07, .07).rotation.z = i * .5;
    box(a, sun, s * .3, .62, 0, .36, .34, .3);
    ball(a, ink, s * .24, 3.86, -.62, .09, .13, .05);
  }
  gourd(a, 0, 3.12, 0, .78);
  for (let i = -2; i <= 2; i++) box(a, ink, i * .13, 3.52 + .035 * i * i, -.68, .13, .06, .06);
  cyl(a, 0x8a5a2f, 0, 4.42, 0, 1.08, .1);
  cyl(a, 0x9c6b38, 0, 4.86, 0, .6, .85, "y", .3);
  cyl(a, red, 0, 4.55, 0, .62, .2);
  ball(a, 0x32264d, 1.5, 3.4, 0, .22, .26, .34);
});

export const crates = () => kit("apple crates", a => {
  for (const [x, y, z, fruit] of [[-1, 0, 0, red], [1, 0, .3, 0x8cc04a], [0, 1.05, .1, red]]) {
    box(a, cedar, x, y + .5, z, 1.7, .9, 1.4);
    for (const h of [.25, .8]) box(a, 0xd98a55, x, y + h, z, 1.78, .16, 1.48);
    for (let i = 0; i < 6; i++) ball(a, fruit, x - .55 + (i % 3) * .55, y + 1.03, z - .3 + .6 * (i > 2), .29);
  }
});

export const barrels = () => kit("cider barrels", a => {
  for (const [x, y, z] of [[-1.15, 1, 0], [1.15, 1, 0], [0, 2.9, 0]]) {
    cyl(a, 0xa9683a, x, y, z, 1, 2.4, "z");
    for (const k of [-.8, 0, .8]) cyl(a, 0x4b3560, x, y, z + k, 1.05, .16, "z");
    cyl(a, 0xe4a869, x, y, z - 1.22, .8, .06, "z");
    ball(a, sun, x, y - .5, z - 1.35, .14);
  }
  for (const s of both) box(a, cocoa, s * 1.9, .3, 0, .4, .6, 2.4);
});

export const cart = () => kit("pumpkin cart", a => {
  for (const s of both) {
    cyl(a, cocoa, s * 1.75, 1.05, .4, 1.05, .22, "x");
    cyl(a, sun, s * 1.86, 1.05, .4, .32, .16, "x");
    beam(a, cedar, s * .9, 1.1, -1.6, s * .6, .5, -4.3, .17);
  }
  box(a, cedar, 0, 1.55, .3, 3, .26, 4.2);
  for (const s of both) for (const y of [1.9, 2.35]) box(a, 0xd98a55, s * 1.5, y, .3, .16, .28, 4.3);
  for (const z of [-1.7, 2.35]) box(a, 0xd98a55, 0, 2.1, z, 3, .6, .16);
  for (let i = 0; i < 8; i++) gourd(a, -.8 + (i % 3) * .8, 1.6 + (i > 5 ? .9 : 0), -1.1 + 1.25 * Math.floor(i % 6 / 2), .62, i % 3 ? orange : cream);
});

export const tractor = () => kit("tractor", a => {
  box(a, 0xc93a3a, 0, 2.2, -1.3, 1.7, 1.5, 3.2);
  box(a, cream, 0, 2.2, -2.95, 1.4, 1.2, .16);
  for (const s of both) {
    luminous(ball(a, honey, s * .5, 2.5, -3.05, .24));
    cyl(a, ink, s * 1.35, 1.7, 1.6, 1.7, .8, "x");
    cyl(a, sun, s * 1.78, 1.7, 1.6, .85, .1, "x");
    cyl(a, ink, s * 1.05, .95, -2.2, .95, .5, "x");
    cyl(a, sun, s * 1.33, .95, -2.2, .45, .08, "x");
    box(a, 0xc93a3a, s * 1.35, 3.2, 1.5, .9, .24, 2.8);
    for (const z of [.2, 2.4]) box(a, ink, s * .85, 4, z, .14, 2.6, .14);
  }
  box(a, 0xc93a3a, 0, 2.5, 1.5, 1.7, 1.2, 2.2);
  box(a, cream, 0, 5.35, 1.3, 2.4, .22, 3);
  cyl(a, ink, .5, 3.6, -1.9, .14, 1.7);
});

export const wagon = () => kit("hay wagon", a => {
  for (const s of both) for (const z of [-2.2, 2.2]) {
    cyl(a, ink, s * 1.7, .85, z, .85, .4, "x");
    cyl(a, sun, s * 1.93, .85, z, .36, .1, "x");
  }
  box(a, cedar, 0, 1.7, 0, 3.6, .4, 7);
  for (const s of both) for (let i = -2; i <= 2; i++) {
    box(a, straw, s * .95, 2.4, i * 1.32, 1.4, 1, 1.2);
    box(a, 0xf3c96b, s * .95, 2.93, i * 1.32, 1.42, .1, 1.24);
  }
  for (let i = 0; i < 6; i++) {
    const s = i % 2 ? 1 : -1, z = (i - 2.5) * 1.1, c = party[i % 5];
    cyl(a, c, s * .95, 3.6, z, .42, 1, "y", .32);
    ball(a, [0xfac280, 0x9f5435, 0xfdd2ad][i % 3], s * .95, 4.4, z, .43);
    ball(a, [0x5a3225, c][i % 2], s * .95, 4.62, z + .06, .46, .3, .46);
  }
  for (const s of both) for (let i = 0; i <= 5; i++) {
    box(a, cedar, s * 1.8, 2.6, -3.4 + i * 1.36, .12, 1.7, .12);
    luminous(ball(a, i % 2 ? honey : blush, s * 1.8, 3.55, -3.4 + i * 1.36, .15));
  }
});

const pond = () => kit("lily pond", a => {
  cyl(a, 0x5a7f4c, 0, -.02, 0, 7.6, .16);
  cyl(a, 0x386f9e, 0, .04, 0, 6.9, .16);
  cyl(a, 0x5fa9c4, .5, .07, .4, 5.4, .16);
  for (let i = 0; i < 14; i++) {
    const t = i * tau / 14;
    ball(a, i % 3 ? 0x9d8fa8 : 0xc2aebb, 7.1 * Math.cos(t), .1, 7.1 * Math.sin(t), .8 + .3 * Math.sin(i * 5), .5, .7);
  }
  for (let i = 0; i < 7; i++) {
    const x = 3.9 * Math.cos(i * 2.4), z = 3.7 * Math.sin(i * 2.4);
    cyl(a, 0x5fa552, x, .19, z, .8, .06);
    if (i % 2) for (let k = 0; k < 5; k++)
      ball(a, 0xffb0d0, x + .2 * Math.cos(k * tau / 5), .36, z + .2 * Math.sin(k * tau / 5), .17, .26, .17);
  }
  for (let i = 0; i < 4; i++) {
    const d = group(a, -1.6 + i * 1.25, .2, -1.2 + .5 * i);
    const s = i ? .55 : 1;
    d.scale.setScalar(s);
    ball(d, 0xffd44a, 0, .4, 0, .62, .46, .82);
    ball(d, 0xffd44a, 0, 1.05, -.5, .42);
    box(d, orange, 0, 1, -.98, .34, .13, .32);
    for (const q of both) ball(d, ink, q * .2, 1.15, -.86, .07);
  }
  for (let i = 0; i < 5; i++)
    foliage(a, 0xffffff, reeds(0x4e6b3a, 0xd6b45c, 2.2)[0], 5.7 * Math.cos(i * .5 + 1), 0, 5.7 * Math.sin(i * .5 + 1), 1, 1, 1);
});

const treehouse = () => kit("tree house", a => {
  for (const [x, z, h] of [[0, .5, 12], [-1.6, 1, 9], [1.7, .2, 10]]) cyl(a, 0x6a3a38, x, h / 2, z, .95, h, "y", .6);
  for (const [x, y, z, r, c] of [[0, 15, 1, 5, 0x2b8a70], [-4, 13, 1, 3.8, 0x23735f], [4.2, 13.4, 0, 3.9, 0x3a9c78],
    [0, 13, 4, 4, 0x1f6a5a], [1, 18, 0, 3.4, 0x4cae82]]) ball(a, c, x, y, z, r, r * .86, r);
  cyl(a, cedar, 0, 6, 0, 4.6, .5);
  cyl(a, 0xc98350, 0, 8.2, 0, 2.9, 4);
  cyl(a, plum, 0, 11.6, 0, 3.9, 3.4, "y", .15);
  for (let i = 0; i < 12; i++) {
    const t = i * tau / 12;
    box(a, cream, 4.4 * Math.cos(t), 6.8, 4.4 * Math.sin(t), .18, 1.4, .18);
    luminous(ball(a, party[i % 5], 4.4 * Math.cos(t), 7.65, 4.4 * Math.sin(t), .19));
  }
  cyl(a, cream, 0, 7.4, 0, 4.5, .13);
  for (const x of [-1.2, 1.2]) luminous(cyl(a, honey, x, 8.7, -2.75, .62, .4, "z"));
  box(a, ink, 0, 7.4, -2.8, 1, 2.2, .3);
  for (let i = 0; i < 9; i++) box(a, cream, 0, .5 + i * .68, -4.5, 1.3, .16, .16);
  for (const s of both) box(a, cedar, s * .7, 3, -4.5, .16, 6.2, .16);
});

// Three friends on one float, so their bobbing costs a single draw.
const ghosts = () => kit("friendly ghosts", a => {
  for (const [i, x, y, z, r] of [[0, -2.1, 1.8, .5, 1], [1, .4, 2.6, 0, 1.35], [2, 2.7, 1.5, .7, .82]]) {
    const g = group(a, x, y, z);
    g.scale.setScalar(r);
    ball(g, 0xfff6ee, 0, .75, 0, .92, .95, .8);
    cyl(g, 0xf4e8ff, 0, 0, 0, 1.06, 1.6, "y", .88);
    for (let k = 0; k < 7; k++)
      ball(g, 0xe6d7fb, .85 * Math.cos(k * tau / 7), -.8, .85 * Math.sin(k * tau / 7), .34, .4, .34);
    for (const s of both) {
      ball(g, ink, s * .3, .92, -.76, .12, .19, .06);
      ball(g, blush, s * .55, .62, -.7, .15, .09, .06);
      ball(g, 0xfff6ee, s * 1.05, .3, -.2, .28, .36, .28);
    }
    ball(g, ink, 0, .6, -.82, .1, .13, .05);
    if (i !== 1) cyl(g, i ? mint : orange, 0, 1.85, 0, .5, .9, "y", .04);
    else { cyl(g, grape, 0, 1.6, 0, 1.05, .1); cyl(g, grape, 0, 2.2, 0, .62, 1.3, "y", .05); cyl(g, sun, 0, 1.75, 0, .64, .2); }
  }
});

const skyLanterns = () => kit("sky lanterns", a => {
  for (let i = 0; i < 9; i++) {
    const x = 5.2 * Math.cos(i * 2.4) * (.5 + i / 12), z = 4 * Math.sin(i * 2.4), y = i * 1.6;
    luminous(cyl(a, [0xffc765, 0xff9a5c, 0xffe08c, 0xffa7b5][i % 4], x, y, z, .62, 1.3, "y", .84));
    cyl(a, 0xb14a3d, x, y - .68, z, .64, .12);
    cyl(a, 0xb14a3d, x, y + .68, z, .86, .12);
  }
}, false);

const lollipops = () => kit("lollipops", a => {
  for (const [i, x, z, h, r] of [[0, 0, 0, 7.2, 2.1], [1, -2.8, .8, 5, 1.5], [2, 2.6, 1, 4.4, 1.35]]) {
    cyl(a, cream, x, h / 2, z, .2, h);
    const c = [red, mint, lilac][i];
    cyl(a, c, x, h, z, r, .55, "z");
    cyl(a, cream, x, h, z, r * .76, .62, "z");
    cyl(a, c, x, h, z, r * .52, .69, "z");
    cyl(a, cream, x, h, z, r * .27, .76, "z");
  }
  for (const [x, z, r, c] of [[-1.2, -1.2, .9, orange], [1.4, -1.3, .75, blush], [3.4, -.7, .6, honey], [-3.9, -.5, .6, mint]])
    { ball(a, c, x, .3, z, r, r * 1.15, r); ball(a, 0xffffff, x - r * .3, r * .95, z - r * .5, r * .14); }
});

const canes = () => kit("candy canes", a => {
  for (const s of both) {
    const g = group(a, s * 1.1, 0, 0);
    g.rotation.z = -s * .16;
    for (let i = 0; i < 9; i++) cyl(g, i % 2 ? cream : red, 0, .3 + i * .6, 0, .32, .6);
    for (let i = 0; i <= 6; i++) {
      const t = Math.PI * i / 6;
      ball(g, i % 2 ? red : cream, s * (.95 - .95 * Math.cos(t)), 5.4 + 1.05 * Math.sin(t), 0, .37);
    }
  }
  ball(a, 0x2e9b6a, 0, 3.4, -.2, .9, .4, .3);
  ball(a, red, 0, 3.4, -.45, .32);
});

const candyCorn = () => kit("candy corn", a => {
  for (const [x, z, s, r] of [[0, 0, 1, .1], [-2.2, .6, .66, -.2], [2.1, .4, .74, .26]]) {
    const g = group(a, x, 0, z);
    g.scale.setScalar(s);
    g.rotation.z = r;
    cyl(g, 0xffc737, 0, .8, 0, 1.55, 1.6, "y", 1.3);
    cyl(g, 0xff7e2a, 0, 2.4, 0, 1.3, 1.6, "y", .84);
    cyl(g, 0xfff4e0, 0, 3.8, 0, .84, 1.3, "y", .2);
    for (const q of both) ball(g, ink, q * .42, 2.4, -1.02, .13, .2, .07);
    for (let i = -2; i <= 2; i++) box(g, ink, i * .14, 1.92 + .03 * i * i, -1.13, .14, .07, .08);
  }
});

export const picnic = () => kit("picnic", a => {
  for (let i = -3; i < 3; i++) for (let j = -2; j < 2; j++)
    box(a, (i + j) % 2 ? red : cream, i * .85 + .42, .05, j * .85 + .42, .85, .07, .85);
  cyl(a, straw, -1.2, .5, .2, .6, .8, "y", .72);
  ball(a, red, -.4, .3, -.6, .24);
  gourd(a, 1.3, .08, .3, .5);
  for (const [x, z, c] of [[-2, -1.3, 0x35b0a5], [1.9, -1.4, lilac], [.2, 1.8, sun]]) {
    ball(a, c, x, .7, z, .55, .72, .5);
    ball(a, 0xfac280, x, 1.65, z, .5);
    ball(a, 0x5a3225, x, 1.86, z + .1, .54, .36, .5);
    for (const q of both) ball(a, ink, x + q * .17, 1.66, z - .46, .06);
  }
});

const basket = tint => kit("grounded balloon" + tint, a => {
  box(a, cedar, 0, 1.1, 0, 3, 2.2, 3);
  box(a, sun, 0, 2.2, 0, 3.3, .3, 3.3);
  for (const x of both) for (const z of both) {
    beam(a, cream, x * 1.4, 2.2, z * 1.4, x * 2.3, 6, z * 2.3, .1);
    ball(a, 0xd6a765, x * 1.7, .8, z * 1.7, .4, .55, .4);
  }
  for (let i = 0; i < 10; i++) {
    const g = group(a);
    g.rotation.y = i * tau / 10;
    ball(g, i % 2 ? cream : tint, 0, 11.4, -2.5, 1.75, 5.2, 2.6);
  }
  cyl(a, tint, 0, 6.6, 0, 2.3, 1.6, "y", 3.4);
  luminous(ball(a, honey, 0, 5.2, 0, .5, .8, .5));
});

export const windsock = () => kit("windsock", a => {
  cyl(a, cream, 0, 3.4, 0, .13, 6.8);
  for (let i = 0; i < 5; i++)
    cyl(a, i % 2 ? cream : ember, .5 + i * .72, 6.5 - i * i * .04, 0, .55 - i * .06, .72, "x");
  ball(a, sun, 0, 6.95, 0, .2);
});

const moonGate = () => kit("moon gate", a => {
  for (let i = 0; i < 28; i++) {
    const t = i / 28 * tau, x = 3.6 * Math.sin(t), y = 3.7 - 3.6 * Math.cos(t);
    if (y < .5) continue;
    const g = group(a, x, y, 0);
    g.rotation.z = Math.atan2(y - 3.7, x);
    box(g, i % 2 ? 0x8a5f96 : 0xa97bb0, 0, 0, 0, 1.05, .86, 1.2);
    if (i % 2) ball(a, 0xff8fb4, x * 1.12, 3.7 + (y - 3.7) * 1.12, -.5, .42, .36, .36);
    else ball(a, 0x4d8c58, x * 1.12, 3.7 + (y - 3.7) * 1.12, -.4, .5, .42, .42);
  }
  luminous(ball(a, honey, 0, 6.3, 0, .46, .62, .46));
  box(a, ink, 0, 7, 0, .06, .9, .06);
});

const bleachers = () => kit("bleachers", a => {
  for (let r = 0; r < 4; r++) {
    box(a, r % 2 ? plum : grape, 0, .55 + r * .85, r * 1.5, 12, 1.1 + r * 1.7 - r * .85, 1.5);
    for (let i = 0; i < 8; i++) {
      const x = -5.1 + i * 1.46 + .2 * Math.sin(r * 5 + i), y = 1.1 + r * 1.3, z = r * 1.5;
      const c = party[(i * 3 + r) % 5];
      ball(a, c, x, y + .62, z, .46, .66, .42);
      ball(a, [0xfac280, 0x9f5435, 0xfdd2ad, 0xd38b58][(i + r) % 4], x, y + 1.55, z, .46);
      ball(a, (i + r) % 3 ? [0x4b2a22, 0xe7b24e, 0x2a1c2c][i % 3] : c, x, y + 1.78, z + .08, .5, .33, .47);
      if ((i + r) % 3 === 0) for (const s of both) beam(a, c, x + s * .4, y + .9, z, x + s * .75, y + 2.1, z, .2);
    }
  }
  for (const s of both) {
    cyl(a, sun, s * 6.3, 4, 4.4, .14, 8);
    box(a, s > 0 ? orange : mint, s * 6.3 - .95, 7.3, 4.4, 1.9, 1.1, .1);
  }
});

export const farBarn = () => kit("far barn", a => {
  box(a, 0xb8443c, 0, 4, 0, 12, 8, 10);
  for (const s of both) box(a, 0x4b2d55, s * 3.3, 10, 0, 8.4, .5, 11).rotation.z = -s * .72;
  for (let i = 0; i < 5; i++) box(a, 0xb8443c, 0, 8.4 + i * 1, 0, 11.4 - i * 2.3, 1, 9.8);
  luminous(box(a, 0xffd98a, 0, 10, -5.1, 1.8, 1.8, .2));
  box(a, cream, 0, 2.9, -5.1, 5, 5.8, .2);
  box(a, 0x8a3038, 0, 2.9, -5.2, 4.4, 5.3, .2);
  cyl(a, 0xc9b7c8, 9, 7, 2, 2.8, 14);
  ball(a, 0x7a6a8f, 9, 14, 2, 2.8, 2.2, 2.8);
});

function wheel(a, animate) {
  put(a, kit("pumpkin wheel legs", b => {
    box(b, plum, 0, .7, 0, 15, 1.4, 7);
    box(b, sun, 0, 1.5, 0, 14.4, .3, 6.4);
    for (const s of both) for (const z of [-2.3, 2.3]) {
      beam(b, cream, s * 6.4, 1.4, z, 0, 15, z, .7);
      for (let i = 1; i < 7; i++) luminous(ball(b, party[i % 5], s * 6.4 * (1 - i / 7), 1.4 + 13.6 * i / 7, z * 1.17, .2));
    }
  }));
  const spin = group(a, 0, 15, 0);
  put(spin, kit("pumpkin wheel", b => {
    for (let i = 0; i < 24; i++) {
      const t = i * tau / 24, u = t + tau / 24, r = 11.5;
      for (const z of [-1.5, 1.5]) {
        beam(b, i % 2 ? cream : orange, r * Math.sin(t), r * Math.cos(t), z, r * Math.sin(u), r * Math.cos(u), z, .42);
        luminous(ball(b, party[i % 5], r * Math.sin(t), r * Math.cos(t), z * 1.25, .27));
      }
      if (i % 3) continue;
      beam(b, lilac, 0, 0, 0, r * Math.sin(t), r * Math.cos(t), 0, .32);
      gourd(b, r * 1.02 * Math.sin(t), r * 1.02 * Math.cos(t) - 1.7, 0, 1.75, i % 2 ? sun : orange);
    }
    cyl(b, sun, 0, 0, 0, 1.6, 3.8, "z");
    cyl(b, red, 0, 0, 0, .8, 4.2, "z");
  }));
  moving(spin, "wheel");
  animate.push(t => spin.rotation.z = -t * .083);
}

function swings(a, animate) {
  put(a, kit("chair swing mast", b => {
    cyl(b, plum, 0, .5, 0, 6.2, 1);
    cyl(b, sun, 0, 1.05, 0, 6, .2);
    for (let i = 0; i < 6; i++) cyl(b, i % 2 ? cream : ember, 0, 2 + i * 1.8, 0, 1.2, 1.8, "y", 1.1);
  }));
  const ride = group(a, 0, 12, 0);
  put(ride, kit("chair swing", b => {
    cyl(b, ember, 0, .6, 0, 6.8, 1.2, "y", 6.2);
    cyl(b, cream, 0, 2.2, 0, 6.2, 2.2, "y", .3);
    ball(b, sun, 0, 3.8, 0, .6);
    for (let i = 0; i < 12; i++) {
      const p = group(b);
      p.rotation.y = i * tau / 12;
      luminous(ball(p, party[i % 5], 6.8, .3, 0, .3));
      for (const z of [-.4, .4]) beam(p, cream, 6.2, 0, z, 9, -6, z, .08);
      box(p, party[(i + 2) % 5], 9.05, -6.2, 0, .9, .25, 1.2);
      ball(p, party[(i + 1) % 5], 9.05, -5.4, 0, .42, .62, .42);
      ball(p, 0xfac280, 9.05, -4.55, 0, .42);
      ball(p, 0x5a3225, 9.15, -4.36, 0, .46, .3, .46);
    }
  }));
  moving(ride, "carousel");
  animate.push(t => ride.rotation.y = -t * .44);
}

function pinwheels(a, animate) {
  for (const [x, z, h, r] of [[-2.6, 0, 7, 2.6], [2.8, 1.5, 5.4, 2]]) {
    box(a, cream, x, h / 2, z + .5, .32, h, .32);
    const g = group(a, x, h, z);
    put(g, kit("tin windmill", b => {
      for (let i = 0; i < 8; i++) {
        const s = group(b);
        s.rotation.z = i * tau / 8;
        box(s, i % 2 ? cream : ember, .16, .62, 0, .42, .86, .1).rotation.y = .5;
      }
      ball(b, sun, 0, 0, -.1, .22);
    }), 0, 0, 0, r);
    moving(g, "spinner");
    animate.push(t => g.rotation.z = t * .85);
  }
}

export function dressParade({ route, at, plot, clear, animate, nearBypass }) {
  const { streets, length } = route;
  const zoneAt = d => {
    let k = 0;
    while (k + 1 < streets.length && streets[k + 1].start <= d) k++;
    return k;
  };
  const firm = (k, tint, w, h, d, y = h / 2) => a => {
    core(a, tint, 0, y, 0, w, h, d);
    put(a, k());
  };
  const bob = (k, height, size = 1) => a => {
    const g = group(a, 0, height, 0);
    put(g, k(), 0, 0, 0, size);
    moving(g, "balloon");
    animate.push(t => g.position.y = height + 1.44 * Math.sin(t * .93 + a.position.x));
  };
  const several = (k, spots) => a => {
    for (const [x, z, s = 1, yaw = 0] of spots) put(a, k(), x, 0, z, s, yaw);
  };
  const sweets = [red, honey, mint, blush, 0xffffff];
  const S = {
    crow: a => {
      put(a, scarecrow(0xd1493e), 0, 0, 0, 1.15);
      for (const s of both) put(a, marigold(), s * 1.4, 0, -.6);
      put(a, hayRoll(), -3.4, 0, 1.4, .9, .6);
    },
    crow2: a => {
      put(a, scarecrow(0x3f8f8a), 0, 0, 0, 1.15);
      put(a, crates(), 3.2, 0, .8, .9, -.4);
      put(a, autumn(), 0, 0, -.8, 1.4);
    },
    rolls: several(hayRoll, [[-1.8, 0, 1, .3], [1.8, .7, 1, -.5], [0, 2.6, 1.1, 1.4]]),
    cart: a => { put(a, cart(), 0, 0, 0, 1.15, .7); put(a, marigold(), -3, 0, -1); },
    barrels: a => { core(a, 0xa9683a, 0, 1.3, .2, 3.6, 2.1, 2.5); put(a, barrels()); put(a, crates(), 3.6, 0, 0, 1, .5); },
    corn: a => {
      for (const x of [-3.4, 3.4]) for (const z of [0, 4]) put(a, corn(), x, 0, z);
      put(a, scarecrow(0xd1493e), 0, .9, -2.6, 1.05);
    },
    sunflowers: several(sunflower, [[-2.6, 0], [2.6, .4], [0, 2.4, 1.15], [-5, 2, .9], [5, 2.6, 1.05]]),
    mill: a => pinwheels(a, animate),
    tentPlum: firm(() => tent("plum", plum), plum, 6.4, 4, 6.4),
    tentMint: firm(() => tent("mint", 0x2aa79c), 0x2aa79c, 6.4, 4, 6.4),
    tentRed: firm(() => tent("red", red), red, 6.4, 4, 6.4),
    sweets: a => { core(a, 0x5b3360, 0, 1.6, .4, 5.8, 2.4, 2); put(a, stall("sweets", red, sweets)); },
    toys: a => { core(a, 0x5b3360, 0, 1.6, .4, 5.8, 2.4, 2); put(a, stall("toys", 0x2aa79c, [orange, lilac, honey, blush])); },
    helter: firm(() => helter("harvest", [ember, sun, plum]), 0xffedcc, 4.6, 9, 4.6),
    bounce: firm(() => castleBounce("harvest", [plum, sun, ember, mint]), plum, 9.6, 2.1, 7.6),
    swings: a => { core(a, plum, 0, 2, 0, 2.2, 4, 2.2); swings(a, animate); },
    wheel: a => { core(a, plum, 0, 1.1, 0, 13, 2.2, 5); wheel(a, animate); },
    balloons: a => { put(a, balloons("harvest", party), -1.5, 0, 0); put(a, balloons("harvest", party), 1.6, 0, 1.4, .84, 1); },
    ghosts: bob(ghosts, .7, 1.15),
    lanterns: bob(skyLanterns, 9, 1.2),
    glowcaps: a => { put(a, mushrooms(0x46d9c4, 1), 0, 0, 0, 1.5); put(a, mushrooms(0xff8ab2, 1), 3.4, 0, .8, .95, 1); put(a, mushrooms(0xb98cff, 1), -3.2, 0, 1, 1.1, 2); },
    toadstools: a => { put(a, mushrooms(), 0, 0, 0, 1.6); put(a, mushrooms(), 3.6, 0, 1, .9, 1); },
    pond: a => put(a, pond()),
    house: a => { core(a, 0x6a3a38, 0, 2.5, .5, 2.1, 5, 2.1); put(a, treehouse()); },
    pines: a => { for (const [x, z, i] of [[-3.4, 0, 1], [3, 1.6, 4], [0, 4.2, 2]]) pine(a, x, z, i); },
    moon: a => { put(a, moonGate(), 0, 0, 0, 1.15); put(a, aster(), 3, 0, -1); put(a, aster(), -3, 0, -1.2); },
    lollipops: a => put(a, lollipops(), 0, 0, 0, 1.15),
    canes: several(canes, [[0, 0, 1.2]]),
    candy: a => put(a, candyCorn(), 0, 0, 0, 1.2),
    picnic: a => put(a, picnic(), 0, 0, 0, 1.15),
    basket: a => { core(a, cedar, 0, 1.1, 0, 3, 2.2, 3); put(a, basket(ember)); },
    basket2: a => { core(a, cedar, 0, 1.1, 0, 3, 2.2, 3); put(a, basket(0x2aa79c)); },
    sock: a => { put(a, windsock()); put(a, poppy(), .4, 0, -.4); },
    stands: a => { core(a, grape, 0, 1.6, 2.6, 11.4, 3.2, 4.6); put(a, bleachers()); },
    ride: a => {
      core(a, cedar, 0, 1.6, 5.4, 3, 2.2, 6.6);
      core(a, 0xc93a3a, 0, 2.2, -2.4, 1.9, 2.2, 5);
      put(a, tractor(), 0, 0, -3); put(a, wagon(), 0, 0, 5.4);
    },
  };

  // [distance, side, lane, radius, prop]. Large attractions lead each bend.
  const heroes = [
    [330, -1, 33, 9, "stands"], [470, -1, 34, 9, "stands"], [505, 1, 31, 8, "tentPlum"],
    [622, 1, 34, 9, "mill"], [742, -1, 33, 8, "corn"], [770, -1, 45, 9, "corn"],
    [838, 1, 34, 9, "ride"], [958, -1, 33, 8, "corn"], [1030, -1, 32, 9, "ride"],
    [1124, 1, 31, 9, "pond"], [1170, 1, 28, 6, "moon"], [1290, -1, 34, 9, "pond"],
    [1352, -1, 36, 11, "helter"], [1392, -1, 40, 12, "bounce"], [1448, -1, 42, 13, "wheel"],
    [1492, 1, 40, 12, "swings"], [1500, -1, 33, 8, "tentRed"], [1534, -1, 34, 8, "tentMint"],
    [1730, 1, 30, 7, "candy"], [1782, -1, 32, 8, "corn"], [1846, -1, 32, 9, "ride"],
    [1990, -1, 34, 8, "corn"], [2110, -1, 36, 9, "house"], [2036, 1, 35, 9, "pond"],
    [2198, 1, 33, 9, "house"], [2246, -1, 34, 9, "pond"], [2312, 1, 34, 8, "basket"],
    [2380, 1, 40, 8, "basket2"], [2430, -1, 36, 8, "basket"], [2482, 1, 40, 12, "swings"],
    [2520, -1, 36, 11, "helter"], [2570, 1, 34, 8, "tentPlum"], [2600, -1, 34, 8, "tentRed"],
  ];
  for (const [d, side, lane, r, name] of heroes) {
    for (const shift of [0, 9, -9, 17]) {
      const a = plot(d + shift, side * lane, r, name === "pond" ? 0 : 34);
      if (!a) continue;
      if (name === "ride") a.rotation.y += Math.PI / 2 - side * .4;
      S[name](a);
      break;
    }
  }
  // Small attractions for each district, dealt out along both verges once
  // the cottages and lantern trees have taken their plots.
  const fill = () => {
  const deal = [
    ["crow", "candy", "balloons", "lollipops", "cart"],
    ["sweets", "balloons", "tentMint", "toys", "canes", "balloons"],
    ["sunflowers", "mill", "rolls", "sunflowers", "crow2", "cart"],
    ["rolls", "barrels", "corn", "crow", "cart", "sunflowers"],
    ["lanterns", "moon", "glowcaps", "lanterns", "picnic", "toadstools"],
    ["sweets", "balloons", "toys", "lollipops", "canes", "balloons"],
    ["ghosts", "candy", "crow", "ghosts", "lanterns", "canes"],
    ["cart", "crow2", "rolls", "corn", "barrels", "crow", "sunflowers"],
    ["glowcaps", "pines", "lanterns", "glowcaps", "ghosts", "pines"],
    ["sock", "picnic", "balloons", "basket2", "mill", "sweets"],
    ["lollipops", "canes", "candy", "sweets", "balloons"],
  ];
  const size = { tentMint: 6, corn: 6, basket2: 4, lanterns: 4, sunflowers: 5, mill: 4.5, pines: 5 };
  let n = 0;
  for (let d = 16; d < length; d += 14.5) for (const side of both) {
    const zone = zoneAt(d), list = deal[zone];
    const name = list[n++ % list.length], r = size[name] ?? 3.6;
    const a = plot(d + 5 * Math.sin(n * 2.1), side * (18.6 + r + 3 * Math.abs(Math.sin(n * 1.7))), r, 7);
    if (a) S[name](a);
    const far = list[(n + 2) % list.length], q = size[far] ?? 3.6;
    const b = n % 2 && plot(d, side * (37 + q + 5 * Math.sin(n)), q, 12);
    if (b) S[far](b);
  }
  };

  // Planting keeps to the ground beside the kerb and grows past the fence.
  const beds = [
    [meadow, marigold, autumn], [meadow, poppy, autumn], [amber, poppy, wheat], [amber, marigold, wheat],
    [meadow, aster, autumn], [meadow, aster, poppy], [meadow, marigold, aster], [amber, marigold, autumn],
    [meadow, aster, autumn], [meadow, poppy, aster], [meadow, aster, poppy],
  ];
  for (let d = 0, i = 0; d < length; d += 3.1, i++) for (const side of both) {
    const j = i * 2 + (side > 0), zone = zoneAt(d);
    const [ground, bloom, extra] = beds[zone];
    const wave = Math.sin(i * .19 + side * 2) + Math.sin(i * .071);
    const paved = d < 475 || (d > 1262 && d < 1736) || d > 2530;
    const near = nearBypass(d, side);
    if (!paved && clear(d, side * 11, 1.6)) {
      const a = at(d, side * 11);
      put(a, ground(), side * .3 + 1.9 * Math.sin(j * 1.9), -.13, Math.cos(j), 1 + .3 * Math.sin(j * 3), j);
      put(a, ground(), side * .3 - 1.6 + Math.sin(j * 2.7), -.13, 1.2 * Math.sin(j * 5), .9, j * 2);
      if (wave > -.2) put(a, bloom(), side * .4 + 1.9 * Math.sin(j * 4.1), -.13, 1.3 * Math.cos(j * 3), .95 + .2 * Math.sin(j), j);
      else if (j % 2) put(a, autumn(), 1.6 * Math.sin(j * 2.3), -.12, 0, 1.1, j);
    } else if (paved && j % 3 === 0 && clear(d, side * 12, 2)) put(at(d, side * 12.6), autumn(), 0, -.02, 0, 1, j);
    // The islands inside each shortcut only have room for wild flowers.
    if (near) {
      for (const lane of [16, 22, 28, 35, 43]) {
        const x = side * (lane + 2 * Math.sin(j * 3 + lane));
        if (!clear(d, x, 1.4)) continue;
        const a = at(d, x), k = Math.sin(j * 1.7 + lane);
        put(a, k > .3 ? bloom() : k < -.6 ? extra() : ground(), 0, -.13, Math.cos(j), 1.3, j + lane);
      }
      continue;
    }
    if (clear(d, side * 17, 7)) {
      const a = at(d, side * 17);
      put(a, ground(), 1.4 * Math.sin(j * 1.3), -.13, Math.cos(j * 2.2), 1.35, j);
      put(a, wave > .1 ? bloom() : ground(), 1.2 * Math.cos(j * 2.9) - .5, -.13, 1.2 * Math.sin(j), 1.2, j * 3);
      if (j % 3 === 0) put(a, extra(), .6, -.12, .8, 1.25, j);
    }
    if (clear(d, side * 27, 12)) {
      const a = at(d, side * 27);
      put(a, ground(), 6 * Math.sin(j * 1.7), -.14, Math.cos(j * 2), 1.7, j);
      put(a, j % 4 ? ground() : bloom(), 6 * Math.sin(j * 2.9 + 1), -.14, Math.sin(j * 3), 1.6, j);
      if (zone === 2 || zone === 3) for (const k of both) put(a, wheat(), 2.6 * k + Math.sin(j), -.14, k, 1.5, j + k);
    }
    if (i % 3 === 0 && clear(d, side * 43, 24)) {
      const a = at(d, side * 43);
      put(a, ground(), 7 * Math.sin(j * 1.1), -.14, 0, 2.1, j);
      put(a, j % 3 ? ground() : bloom(), 7 * Math.sin(j * 2.3 + 2), -.14, 2, 2, j);
    }
  }

  // Pennants run between the fence tops through the parade and the fairground.
  for (let d = 290; d < 1545; d += 8.4) {
    if (d > 590 && d < 1320) continue;
    for (const side of both) {
      if (!clear(d, side * 15.2, 5) || nearBypass(d, side)) continue;
      const a = at(d, side * 15.2);
      box(a, plum, 0, 1.9, 0, .15, 3.8, .15);
      luminous(ball(a, honey, 0, 3.9, 0, .2));
      put(a, bunting("harvest", party, 8.4), 0, 3.7, 0);
    }
  }

  // Rolling farmland, villages and barns sit in the haze behind it all.
  for (let d = 0, i = 0; d < length; d += 41, i++) for (const side of both) {
    const j = i + (side > 0 ? 5 : 0);
    for (const [lane, r, s] of [[88, 32, .92], [118, 47, 1.45]]) {
      const x = side * (lane + 9 * Math.sin(j * 2.1 + lane));
      if (!clear(d + (lane > 100 ? 20 : 0), x, r * s)) continue;
      const a = at(d + (lane > 100 ? 20 : 0), x);
      delete a.userData.slope;
      const homes = (j + (lane > 100)) % 3 === 0;
      put(a, homes ? hill("village", 0x54406f, 0x9c7a5c, [0xc65a3e, 0xe39a3f, 0x8b4a6e], [0xd98a63, 0xb56a8a, 0x7f8fb4])
        : hill("wood", 0x4c3f66, 0x8f8450, [0xd96a35, 0xeba23c, 0xb8455a, 0x7a5a86]), 0, -2.2, 0, s, Math.PI / 2 + .4 * Math.sin(j));
      break;
    }
    if (i % 5 === 2) {
      const a = plot(d, side * 66, 13, 30);
      if (a) { core(a, 0xb8443c, 0, 3, 0, 11, 6, 9); put(a, farBarn()); }
    }
  }
  // Swallows over the farms, bats over the grove.
  for (const [d, side, lane, high, bat] of [[150, 1, 40, 25], [420, -1, 46, 27], [700, 1, 42, 22], [930, 1, 40, 24],
    [1240, -1, 38, 24, 1], [1500, 1, 50, 30], [1760, -1, 38, 21, 1], [2090, 1, 36, 20, 1], [2230, -1, 40, 22, 1], [2460, -1, 46, 28]]) {
    const a = at(d, side * lane), g = group(a, 0, high, 0);
    delete a.userData.slope;
    put(g, flock(bat ? "bats" : "swallows", bat ? 0x3a2357 : 0xfff0dc, 9, bat ? 9 : 13, bat ? .8 : .9));
    moving(g, "carousel");
    animate.push(t => g.rotation.y = -t * .44);
  }
  return fill;
}
