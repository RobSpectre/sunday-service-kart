// Little floating gardens and toys beside the sky deck. Ten districts give
// each side of the heart its own colours. The deck's verge stays clear for
// blaster stands: only flower boxes and slim lamps sit on the rail itself.
import * as T from "three";
import { group, box, ball, cyl, foliage, luminous } from "./scenery-parts.js";
import { moving } from "./cosmo-parts.js";
import { beam } from "./landmark-parts.js";
import { verges } from "./roadside-pickups.js";
import { tau, both, kit, put, tuft, reeds, flowers, bunting, balloons, stall,
  helter, castleBounce, flock } from "./trackside.js";

const navy = 0x22255f, plum = 0x54259b, lilac = 0xa390ff, blue = 0x3872ec, sky = 0x18c5ff;
const gold = 0xffcf29, peach = 0xff833b, lemon = 0xffed8d, mint = 0x2fedc1;
const white = 0xfff8ec, blush = 0xff90bc, rose = 0xf63878, cherry = 0xdd225e, leaf = 0x3fbf6b;
const colors = [rose, peach, gold, mint, sky, lilac];
const skins = [0xfac280, 0x9f5435, 0xfdd2ad, 0xd38b58];

const lawn = () => tuft(0x2f9a63, 0xb7f07a);
export const tulips = () => flowers("tulips", [rose, gold, 0xff6fb0, white], .7);
const bells = () => flowers("bells", [sky, lilac, white, 0x6b8cff], .66);
const citrus = () => flowers("citrus", [peach, gold, lemon, rose], .66);

// A meadow on a tapering rock, cushioned by cloud. Its rim is 6 m out.
export const garden = () => kit("sky garden", a => {
  cyl(a, 0x5fd67a, 0, -.3, 0, 6, .6);
  cyl(a, 0x8cec83, 0, .02, 0, 5.5, .12);
  cyl(a, 0xffe6a6, 0, -.85, 0, 5.9, .6, "y", 6.05);
  cyl(a, 0xb084dd, 0, -2.1, 0, 4.6, 2, "y", 5.8);
  cyl(a, 0x7a58b8, 0, -4.4, 0, 2.2, 2.8, "y", 4.5);
  cyl(a, 0x5b3f9c, 0, -6.8, 0, .4, 2.2, "y", 2.1);
  for (let i = 0; i < 7; i++) {
    const t = i * tau / 7;
    ball(a, i % 2 ? 0xffffff : 0xe2f0ff, 4.7 * Math.cos(t), -3.5 - .5 * (i % 3), 4.7 * Math.sin(t), 2.3, 1.35, 2);
    if (i % 2) ball(a, 0x4fc873, 5.4 * Math.cos(t + .4), .22, 5.4 * Math.sin(t + .4), .85, .6, .85);
  }
});

const falls = () => kit("sky falls", a => {
  put(a, garden());
  cyl(a, 0x49c3f2, 0, .1, .5, 3.6, .1);
  cyl(a, 0xa5ecff, .3, .14, .8, 2.5, .08);
  for (let i = 0; i < 5; i++) {
    const x = (i - 2) * .56;
    box(a, i % 2 ? 0xd9f7ff : 0x7bdcff, x, .1, -4.4, .56, .12, 3.6);
    box(a, i % 2 ? 0x7bdcff : 0xe8fbff, x, -6.6 - .5 * (i % 2), -6.2, .56, 13.2, .3);
  }
  for (let i = 0; i < 7; i++) ball(a, white, (i - 3) * .72, -13.4 + .5 * Math.sin(i * 3), -6.3, .95, .8, .9);
  for (const [x, z, r] of [[-3.6, 1.8, .8], [3.7, .6, 1], [2.4, 3.4, .7]]) ball(a, 0xc9b8ee, x, .2, z, r, r * .7, r);
});

const floss = () => kit("candy floss trees", a => {
  for (const [x, z, h, c, d] of [[-1.5, .4, 5.4, blush, 0xffbfdc], [1.9, .9, 4.2, 0x9fd9ff, 0xcdeeff], [.4, -1.5, 3.1, 0xcdb4ff, 0xe6d8ff]]) {
    for (let i = 0; i < 6; i++) cyl(a, i % 2 ? white : rose, x, h * (i + .5) / 9, z, .27, h / 9);
    for (const [u, v, w, r] of [[0, .72, 0, .34], [-.24, .62, .1, .26], [.25, .64, .06, .27], [0, .62, -.24, .25], [.02, .95, 0, .24]])
      ball(a, w || u ? c : d, x + u * h, h * v, z + w * h, r * h, r * h * .86, r * h);
  }
});

const topiary = () => kit("topiary", a => {
  for (const s of both) {
    cyl(a, white, s * 1.7, .45, 0, .75, .9, "y", .95);
    cyl(a, s > 0 ? rose : sky, s * 1.7, .86, 0, 1, .16);
    for (const [y, r] of [[1.8, 1], [3.2, .76], [4.2, .5]]) ball(a, y > 3 ? 0x5fdc82 : leaf, s * 1.7, y, 0, r);
    for (let i = 0; i < 9; i++) ball(a, colors[(i * 2) % 6], s * 1.7 + Math.cos(i * 2.4), 1.8 + .6 * Math.sin(i * 3), .96 * Math.sin(i * 2.4), .16);
    ball(a, gold, s * 1.7, 4.8, 0, .2);
  }
});

export const presents = () => kit("presents", a => {
  for (const [x, z, w, h, c, d] of [[-1.7, .3, 2.6, 2.2, sky, gold], [1.3, .6, 2.2, 3, rose, white], [.1, -1.6, 1.6, 1.3, mint, plum]]) {
    box(a, c, x, h / 2, z, w, h, w);
    box(a, c, x, h, z, w * 1.1, .36, w * 1.1);
    box(a, d, x, h / 2 + .03, z, w * .22, h * 1.02, w * 1.03);
    box(a, d, x, h / 2 + .03, z, w * 1.03, h * 1.02, w * .22);
    box(a, d, x, h + .02, z, w * .24, .42, w * 1.13);
    box(a, d, x, h + .02, z, w * 1.13, .42, w * .24);
    for (const s of both) ball(a, d, x + s * w * .2, h + .45, z, w * .23, w * .15, w * .1).rotation.z = s * .5;
  }
});

export const cake = () => kit("birthday cake", a => {
  for (const [y, r, h, c] of [[.9, 3.1, 1.8, blush], [2.6, 2.3, 1.6, white], [4.1, 1.5, 1.4, 0xa9e8ff]]) {
    cyl(a, c, 0, y, 0, r, h);
    cyl(a, 0xfffdf8, 0, y + h / 2, 0, r * 1.05, .3);
    for (let i = 0; i < 12; i++) {
      const t = i * tau / 12;
      ball(a, 0xfffdf8, r * Math.cos(t), y + h / 2 - .22, r * Math.sin(t), .3, .42 + .2 * (i % 2), .3);
      if (i % 2) ball(a, cherry, r * .9 * Math.cos(t), y + h / 2 + .3, r * .9 * Math.sin(t), .2);
    }
  }
  for (let i = 0; i < 5; i++) {
    const t = i * tau / 5, x = .85 * Math.cos(t), z = .85 * Math.sin(t);
    cyl(a, colors[i], x, 5.6, z, .13, 1.4);
    luminous(ball(a, 0xffd44f, x, 6.6, z, .17, .32, .17));
  }
});

export const sheep = () => kit("cloud sheep", a => {
  for (const [x, z, s, r] of [[-2, .3, 1.15, .5], [1.5, 1, .95, -.4], [.6, -1.7, .7, .2]]) {
    const g = group(a, x, 0, z);
    g.scale.setScalar(s);
    g.rotation.y = r;
    for (const [u, v, w, q] of [[0, 1.35, 0, 1], [-.7, 1.3, .1, .72], [.7, 1.35, .1, .74], [0, 1.95, .15, .72], [0, 1.3, .7, .74]])
      ball(g, 0xffffff, u, v, w, q, q * .85, q);
    ball(g, 0x4a3b78, 0, 1.5, -1.05, .5, .52, .45);
    ball(g, 0xffffff, 0, 1.98, -.95, .5, .28, .4);
    for (const q of both) {
      box(g, 0x4a3b78, q * .5, .4, -.4, .24, .8, .24);
      box(g, 0x4a3b78, q * .5, .4, .5, .24, .8, .24);
      ball(g, 0x4a3b78, q * .55, 1.6, -1, .3, .13, .16).rotation.z = q * .4;
      ball(g, 0xffffff, q * .19, 1.56, -1.46, .1, .13, .05);
      ball(g, navy, q * .18, 1.54, -1.5, .055, .08, .04);
    }
  }
});

const moon = () => kit("sleepy moon", a => {
  ball(a, 0xffdf68, 0, 3.5, .3, 2.75, 2.75, 1.5);
  for (const [x, y, r] of [[-1.5, 4.7, .42], [1.6, 2.2, .5], [-1.2, 2, .3]]) ball(a, 0xf4c441, x, y, -.72, r, r, .22);
  for (const s of both) {
    for (const t of both) beam(a, navy, s * .85, 3.55, -1.27, s * .85 + t * .4, 3.78, -1.2, .13);
    ball(a, blush, s * 1.35, 2.95, -1.05, .42, .26, .14);
    beam(a, navy, 0, 2.72, -1.3, s * .36, 2.92, -1.28, .13);
  }
  const cap = group(a, .5, 5.7, .3);
  cap.rotation.z = -.34;
  cyl(cap, white, 0, 0, 0, 2.1, .7);
  for (let i = 0; i < 4; i++) cyl(cap, i % 2 ? lilac : plum, 0, .8 + i * .8, 0, 1.75 - i * .42, .82, "y", 1.36 - i * .42);
  ball(cap, gold, 0, 4.1, 0, .5);
  for (const [x, y] of [[-3.4, 1], [3.3, 1.5], [3, 5.2]]) luminous(ball(a, 0xfff0a0, x, y, 0, .3));
});

const bears = () => kit("teddy bears", a => {
  for (const [x, z, s, fur, scarf] of [[-1.7, .4, 1.25, 0xb9773f, rose], [1.7, .7, 1, 0xf2c892, sky], [.3, -1.6, .66, 0x8a5636, gold]]) {
    const g = group(a, x, 0, z);
    g.scale.setScalar(s);
    ball(g, fur, 0, 1.2, 0, 1.05, 1.15, .95);
    ball(g, 0xffe6c4, 0, 1.1, -.5, .68, .76, .5);
    ball(g, fur, 0, 2.85, -.05, .92);
    ball(g, 0xffe6c4, 0, 2.62, -.76, .42, .33, .3);
    ball(g, navy, 0, 2.76, -1.04, .15, .11, .08);
    cyl(g, scarf, 0, 2.08, 0, .76, .3);
    box(g, scarf, .4, 1.7, -.72, .28, .9, .12).rotation.z = -.2;
    for (const q of both) {
      ball(g, fur, q * .68, 3.55, 0, .37, .37, .24);
      ball(g, 0xffb8a0, q * .68, 3.55, -.16, .21, .21, .13);
      ball(g, navy, q * .34, 2.98, -.84, .1, .13, .06);
      ball(g, fur, q * 1.05, 1.6, -.25, .33, .72, .36).rotation.z = q * .7;
      ball(g, fur, q * .62, .38, -.72, .42, .4, .72);
      ball(g, 0xffe6c4, q * .62, .4, -1.36, .28, .28, .1);
    }
  }
});

const blocks = () => kit("alphabet blocks", a => {
  for (const [x, y, z, s, c, r] of [[-1.5, 0, .4, 2.3, rose, .2], [1.2, 0, .6, 2.3, sky, -.15], [-.1, 2.3, .5, 2.1, gold, .4], [2.6, 0, -1.4, 1.5, mint, .6]]) {
    const g = group(a, x, y + s / 2, z);
    g.rotation.y = r;
    box(g, c, 0, 0, 0, s, s, s);
    for (const [w, h, d] of [[1.02, .78, .78], [.78, 1.02, .78], [.78, .78, 1.02]]) box(g, white, 0, 0, 0, s * w, s * h, s * d);
    for (const [w, h, d] of [[1.04, .5, .5], [.5, .5, 1.04]]) box(g, c, 0, 0, 0, s * w, s * h, s * d);
  }
});

const crayons = () => kit("crayons", a => {
  for (let i = 0; i < 6; i++) {
    const x = (i - 2.5) * .95, h = 3.2 + .7 * Math.sin(i * 2.3), z = .3 * Math.cos(i * 2);
    cyl(a, colors[i], x, h / 2, z, .44, h);
    for (const t of [.24, .8]) cyl(a, white, x, h * t, z, .46, .16);
    cyl(a, colors[i], x, h + .45, z, .4, .9, "y", .1);
  }
});

const rocking = () => kit("rocking horse", a => {
  for (let i = -4; i <= 4; i++) for (const s of both)
    box(a, rose, s * .75, .25 + .055 * i * i, i * .48, .26, .26, .56).rotation.x = -i * .11;
  ball(a, white, 0, 2.2, .1, .8, .82, 1.5);
  ball(a, white, 0, 3.4, -1.45, .5, .95, .6).rotation.x = .5;
  ball(a, white, 0, 4.1, -2, .43, .45, .82);
  box(a, sky, 0, 2.98, .2, 1.1, .3, 1.1);
  for (let i = 0; i < 6; i++) ball(a, i % 2 ? gold : peach, 0, 4.7 - i * .42, -1.35 + i * .13, .22, .32, .3);
  ball(a, gold, 0, 2.4, 1.75, .25, .7, .4).rotation.x = -.6;
  for (const s of both) {
    ball(a, navy, s * .36, 4.25, -2.15, .1, .12, .1);
    for (const z of [-.8, .95]) beam(a, white, s * .5, 2, z, s * .75, .45, z * 1.35, .34);
  }
});

const tower = () => kit("toy turret", a => {
  for (const [x, z, h, r, c] of [[0, .4, 6.4, 1.5, rose], [-2.6, .8, 4.2, 1.15, sky], [2.6, .6, 4.9, 1.2, lilac]]) {
    cyl(a, white, x, h / 2, z, r, h);
    for (let i = 0; i < 8; i++) box(a, white, x + r * 1.05 * Math.cos(i * tau / 8), h + .3, z + r * 1.05 * Math.sin(i * tau / 8), .5, .8, .5);
    cyl(a, c, x, h - .4, z, r * 1.12, .5);
    cyl(a, c, x, h + r * 1.3, z, r * 1.1, r * 2.4, "y", .08);
    ball(a, gold, x, h + r * 2.6, z, .25);
    box(a, navy, x, h * .55, z - r, .6, 1.1, .2);
  }
  box(a, white, 0, 1.4, -.4, 5.6, 2.8, 1);
  box(a, navy, 0, 1, -1.5, 1.3, 2, .5);
});

const drums = () => kit("toy drums", a => {
  for (const [x, z, r, h, c] of [[-1.6, .4, 1.7, 2.1, rose], [1.8, .7, 1.35, 1.7, blue], [.4, -1.7, .95, 1.1, peach]]) {
    cyl(a, c, x, h / 2, z, r, h);
    cyl(a, white, x, h, z, r * .97, .18);
    for (const y of [.12, h - .1]) cyl(a, gold, x, y, z, r * 1.06, .22);
    for (let i = 0; i < 10; i++) {
      const t = i * tau / 10, u = t + tau / 20;
      beam(a, lemon, x + r * 1.03 * Math.cos(t), .15, z + r * 1.03 * Math.sin(t), x + r * 1.03 * Math.cos(u), h - .1, z + r * 1.03 * Math.sin(u), .08);
    }
  }
  for (const s of both) {
    beam(a, 0xe8b070, -1.6 + s * .5, 2.4, .4, -1.6 + s * 1.7, 3.6, -.2, .14);
    ball(a, white, -1.6 + s * .5, 2.4, .4, .22);
  }
});

const teacups = () => kit("teacups", a => {
  cyl(a, plum, 0, .25, 0, 5.3, .5);
  cyl(a, lilac, 0, .52, 0, 5, .12);
  for (let i = 0; i < 5; i++) {
    const t = i * tau / 5, x = 3.2 * Math.cos(t), z = 3.2 * Math.sin(t), c = colors[i];
    cyl(a, white, x, .7, z, 1.5, .2);
    cyl(a, c, x, 1.4, z, .8, 1.3, "y", 1.3);
    cyl(a, white, x, 2.06, z, 1.34, .16);
    ball(a, colors[(i + 2) % 6], x, 2.3, z, .5, .7, .42);
    ball(a, skins[i % 4], x, 3.2, z, .46);
    ball(a, [0x4b2a22, 0xe7b24e, 0x2a1c2c][i % 3], x, 3.42, z + .1, .5, .32, .47);
  }
  cyl(a, white, 0, 1.4, 0, .8, 1.8, "y", 1.1);
  ball(a, rose, 0, 2.9, 0, 1.2, .9, 1.2);
  ball(a, gold, 0, 3.9, 0, .3);
});

const icecream = () => kit("ice creams", a => {
  for (const [x, z, s, c] of [[0, .3, 1.2, [blush, white, mint]], [-2.7, .8, .85, [lemon, peach, white]], [2.6, .9, .9, [0xa9e8ff, lilac, blush]]]) {
    const g = group(a, x, 0, z);
    g.scale.setScalar(s);
    cyl(g, 0xe9a857, 0, 1.6, 0, .35, 3.2, "y", 1.25);
    for (const y of [.7, 1.6, 2.5]) cyl(g, 0xc47f39, 0, y, 0, .52 + y * .27, .12, "y", .56 + y * .27);
    ball(g, c[0], 0, 3.7, 0, 1.4, 1.15, 1.4);
    ball(g, c[1], 0, 5, 0, 1.1, 1, 1.1);
    ball(g, c[2], 0, 6.1, 0, .78);
    ball(g, cherry, 0, 6.95, 0, .28);
    for (let i = 0; i < 9; i++) box(g, colors[i % 6], 1.15 * Math.cos(i * 2.4), 4 + .16 * i, 1.15 * Math.sin(i * 2.4), .1, .34, .1);
  }
});

const lollies = () => kit("sky lollipops", a => {
  for (const [i, x, z, h, r] of [[0, 0, 0, 6.2, 1.9], [1, -2.6, .7, 4.4, 1.35], [2, 2.5, .9, 3.8, 1.2]]) {
    cyl(a, white, x, h / 2, z, .18, h);
    const c = [rose, sky, peach][i];
    for (const [q, d, t] of [[1, .5, c], [.76, .57, white], [.52, .64, c], [.27, .7, white]]) cyl(a, t, x, h, z, r * q, d, "z");
  }
  for (let i = 0; i < 7; i++) ball(a, colors[i % 6], -3 + i, .35, -1.5 + .4 * Math.sin(i * 2), .46, .34, .36);
});

const parasol = () => kit("duck picnic", a => {
  cyl(a, white, 0, 2, 0, .11, 4);
  for (let i = 0; i < 8; i++) {
    const g = group(a, 0, 4, 0);
    g.rotation.y = i * tau / 8;
    box(g, i % 2 ? white : peach, 0, -.35, 1.15, 1.7, .1, 2.2).rotation.x = .34;
  }
  ball(a, gold, 0, 4.2, 0, .22);
  cyl(a, sky, 0, .06, 0, 2.6, .1);
  for (const [x, z, s, r] of [[-1.8, -.6, 1, .4], [1.4, -1.2, .7, -.3], [2.2, .2, .62, -.7], [.1, -1.9, .56, .1]]) {
    const g = group(a, x, 0, z);
    g.scale.setScalar(s);
    g.rotation.y = r;
    ball(g, gold, 0, .8, .2, .95, .76, 1.2);
    ball(g, gold, 0, 1.95, -.5, .76);
    box(g, peach, 0, 1.85, -1.3, .66, .22, .5);
    for (const q of both) {
      ball(g, navy, q * .3, 2.12, -1.13, .1, .14, .07);
      ball(g, 0xffb31e, q * .86, .9, .2, .26, .45, .76);
    }
  }
});

const pool = () => kit("sky pond", a => {
  cyl(a, 0xffe6a6, 0, .06, 0, 5, .12);
  cyl(a, 0x35aee8, 0, .1, 0, 4.6, .12);
  cyl(a, 0x7fe0ff, .4, .14, .3, 3.5, .1);
  for (let i = 0; i < 6; i++) {
    const x = 3 * Math.cos(i * 2.4), z = 3 * Math.sin(i * 2.4);
    cyl(a, 0x3fbf6b, x, .22, z, .62, .06);
    if (i % 2) for (let k = 0; k < 5; k++) ball(a, blush, x + .18 * Math.cos(k * tau / 5), .36, z + .18 * Math.sin(k * tau / 5), .15, .24, .15);
  }
  for (const [x, z, s] of [[0, -.6, 1], [1.3, .4, .5], [2, 1.2, .5], [-1.3, .5, .5]]) {
    const g = group(a, x, .1, z);
    g.scale.setScalar(s);
    ball(g, gold, 0, .6, .2, 1, .7, 1.25);
    ball(g, gold, 0, 1.75, -.5, .74);
    box(g, peach, 0, 1.65, -1.28, .62, .2, .5);
    for (const q of both) ball(g, navy, q * .3, 1.92, -1.1, .1, .14, .07);
  }
  for (let i = 0; i < 4; i++)
    foliage(a, 0xffffff, reeds(0x2f9a63, 0xd9ef8a, 2)[0], 4.4 * Math.cos(i * .5 + .8), 0, 4.4 * Math.sin(i * .5 + .8), 1, 1, 1);
});

const arc = () => kit("side rainbow", a => {
  for (let band = 0; band < 6; band++) for (let i = 0; i < 20; i++) {
    const r = 13 - band * .85, t = Math.PI * i / 20, u = Math.PI * (i + 1) / 20;
    beam(a, colors[band], r * Math.cos(t), r * Math.sin(t), 0, r * Math.cos(u), r * Math.sin(u), 0, .88);
  }
  for (const s of both) for (let i = 0; i < 5; i++)
    ball(a, i % 2 ? 0xe2f0ff : 0xffffff, s * 11 + 2.6 * Math.cos(i * 1.3), -.4 + .5 * (i % 3), 1.7 * Math.sin(i * 1.3), 2.5, 1.7, 2.1);
});

const whale = () => kit("cloud whale", a => {
  ball(a, 0x6fb2ff, 0, 0, 0, 4, 3.4, 7);
  ball(a, 0xf3fbff, 0, -1.1, -.6, 3.6, 2.6, 6.2);
  for (let i = -3; i <= 3; i++) box(a, 0xc3ddfb, i * .8, -2.75 + .13 * i * i, -3.2, .13, .3, 4.4);
  ball(a, 0x6fb2ff, 0, .9, 7.4, 1.4, 1.2, 3);
  for (const s of both) {
    ball(a, 0x5398ee, s * 2, 2, 10, 2.1, .42, 1.2).rotation.z = s * .4;
    ball(a, 0x5398ee, s * 4.3, -1.5, -.6, 2.3, .4, 1.2).rotation.z = -s * .5;
    ball(a, navy, s * 3.05, .35, -4.4, .34, .5, .38);
    ball(a, 0xffffff, s * 3.2, .55, -4.66, .13);
    ball(a, blush, s * 3.1, -.55, -4.7, .4, .24, .4);
  }
  for (let i = 0; i < 5; i++) ball(a, 0xffffff, .9 * Math.sin(i * 2.4), 4 + i * .65, -1.4 + .8 * Math.cos(i * 2.4), .55 + .12 * i);
});

const planes = () => kit("toy planes", a => {
  for (let i = 0; i < 3; i++) {
    const g = group(a);
    g.rotation.y = i * .5;
    const p = group(g, 17, i * 2.2, 0), c = [rose, sky, gold][i];
    p.rotation.z = -.3;
    ball(p, c, 0, 0, 0, .9, .95, 2.6);
    box(p, white, 0, .3, -.5, 7.6, .22, 1.6);
    box(p, c, 0, .32, -.5, 2.2, .26, 1.7);
    box(p, white, 0, .4, 2.3, 2.7, .16, .8);
    box(p, c, 0, 1, 2.4, .2, 1.3, .8);
    ball(p, 0xfff0a0, 0, 0, -2.6, .34);
    box(p, 0xfff8ec, 0, 0, -2.8, .2, 2.5, .1).rotation.z = i;
    ball(p, skins[i], 0, 1.05, -.1, .46);
    ball(p, navy, 0, 1.2, 0, .49, .4, .49);
    for (let k = 1; k < 5; k++) ball(p, 0xffffff, .12 * k * k, 0, 2.6 + k * 1.7, .3 + .12 * k);
  }
}, false);

// A whole village on a distant island, with its own waterfall.
const isle = () => kit("far isle", a => {
  cyl(a, 0x74d98c, 0, -.6, 0, 20, 1.6);
  cyl(a, 0xffe6a6, 0, -1.8, 0, 19.4, 1, "y", 20);
  cyl(a, 0x9d7fd6, 0, -6, 0, 13, 7.6, "y", 19);
  cyl(a, 0x6b4db0, 0, -14, 0, 3, 8.6, "y", 12.6);
  ball(a, 0x5fcb7d, -6, .6, 5, 9, 6, 8);
  ball(a, 0x86e59a, 6, .2, 6, 8, 4, 7);
  for (let i = 0; i < 7; i++) {
    const x = -13 + i * 4.3, z = -7 + 3 * Math.sin(i * 2), h = 3 + 1.2 * (i % 3);
    box(a, [white, 0xffd9e6, 0xd9efff][i % 3], x, h / 2, z, 3.2, h, 3.2);
    cyl(a, colors[i % 6], x, h + 1.3, z, 2.7, 2.7, "y", .1);
    box(a, navy, x, h * .55, z - 1.65, .8, 1, .1);
  }
  for (let i = 0; i < 9; i++) ball(a, i % 2 ? 0x3fbf6b : 0xff9fc6, 15 * Math.cos(i * 2.4), 2, 13 * Math.sin(i * 2.4) + 2, 1.8, 2.3, 1.8);
  for (let i = 0; i < 4; i++) box(a, i % 2 ? 0xe8fbff : 0x8fe2ff, 3 + i * 1.1, -15, -19.6, 1.1, 30, .6);
  for (let i = 0; i < 9; i++) ball(a, i % 2 ? 0xffffff : 0xdcecff, 16 * Math.cos(i * tau / 9), -7 - 2 * (i % 2), 15 * Math.sin(i * tau / 9), 7, 4, 6);
});

const fleet = () => kit("balloon fleet", a => {
  for (const [i, x, y, z, s] of [[0, 0, 0, 0, 1], [1, -14, 7, 6, .8], [2, 13, 10, 9, .7], [3, 4, 19, 12, .55]]) {
    const g = group(a, x, y, z);
    g.scale.setScalar(s);
    for (let k = 0; k < 8; k++) {
      const p = group(g);
      p.rotation.y = k * tau / 8;
      ball(p, k % 2 ? white : colors[(i * 2) % 6], 0, 0, -2, 2.4, 6, 3.3);
    }
    cyl(g, colors[(i * 2 + 1) % 6], 0, -5.6, 0, 1.4, 1.8, "y", 3);
    for (const u of both) for (const v of both) beam(g, navy, u * 1.2, -6.2, v * 1.2, u, -8.6, v, .12);
    box(g, peach, 0, -9.3, 0, 2.3, 1.6, 2.3);
  }
}, false);

const railBox = c => kit("rail garden" + c, a => {
  box(a, white, 0, .15, 0, .5, .32, 3.1);
  box(a, c, 0, .27, 0, .58, .12, 3.2);
  for (let i = 0; i < 6; i++) ball(a, i % 2 ? 0x37b765 : 0x68dd7c, 0, .38, -1.25 + i * .5, .23, .17, .3);
  const [bloom] = c === rose || c === gold ? bells() : c === sky || c === lilac ? citrus() : tulips();
  for (let i = -1; i <= 1; i++) foliage(a, 0xffffff, bloom, 0, .32, i, .5, .82, .58);
}, false);

const lampPost = () => kit("star lamp", a => {
  for (let i = 0; i < 6; i++) cyl(a, i % 2 ? white : rose, 0, .3 + i * .5, 0, .11, .5);
  ball(a, gold, 0, 3.5, 0, .3, .3, .22);
  for (const s of both) luminous(ball(a, 0xfff2a8, 0, 3.5, s * .19, .17, .17, .07));
  cyl(a, gold, 0, 3.05, 0, .26, .14);
  for (let i = 0; i < 5; i++) {
    const g = group(a, 0, 3.5, 0);
    g.rotation.z = i * tau / 5;
    cyl(g, gold, 0, .44, 0, .2, .5, "y", .02);
  }
}, false);

function pinwheels(a, animate) {
  for (const [x, z, h, r] of [[-1.8, .4, 4.8, 1.9], [1.9, .9, 3.6, 1.5]]) {
    cyl(a, white, x, h / 2, z + .4, .16, h);
    const g = group(a, x, h, z);
    put(g, kit("pinwheel", b => {
      for (let i = 0; i < 6; i++) {
        const s = group(b);
        s.rotation.z = i * tau / 6;
        box(s, colors[i], .2, .55, 0, .46, .9, .1).rotation.z = -.4;
      }
      ball(b, gold, 0, 0, -.12, .2);
    }, false), 0, 0, 0, r);
    moving(g, "spinner");
    animate.push(t => g.rotation.z = t * .85);
  }
}

function spinCups(a, animate) {
  const g = group(a, 0, .1, 0);
  put(g, teacups());
  moving(g, "carousel");
  animate.push(t => g.rotation.y = -t * .44);
}

export function dressSky({ route, at, clear, animate, plots }) {
  const { streets, length } = route;
  const zoneAt = d => {
    let k = 0;
    while (k + 1 < streets.length && streets[k + 1].start <= d) k++;
    return k;
  };
  function plot(d, lane, r, look = 8) {
    if (!clear(d, lane, r + 5)) return null;
    const { x, z } = route.frame(d, lane).pos;
    if (plots.some(p => (p.x - x) ** 2 + (p.z - z) ** 2 < (p.r + r) ** 2)) return null;
    plots.push({ x, z, r });
    const a = at(d, lane), eye = route.frame(d - look).pos;
    delete a.userData.slope;
    a.rotation.y = Math.atan2(x - eye.x, z - eye.z);
    return a;
  }
  // Each garden carries one toy and a ring of flowers chosen for its street.
  const toys = {
    presents, cake, sheep, moon, bears, blocks, crayons, rocking, tower, drums, icecream, lollies,
    floss, topiary, parasol, pool,
    balloons: () => balloons("sky", colors),
    sweets: () => stall("sky", rose, [mint, gold, white, sky]),
    ices: () => stall("ices", 0x25b9e8, [blush, lemon, white, mint]),
    pinwheels, cups: spinCups, falls: null,
  };
  const deal = [
    ["presents", "balloons", "cake", "floss", "sweets", "falls"],
    ["sheep", "moon", "falls", "bells", "sheep", "floss"],
    ["sweets", "balloons", "falls", "topiary", "drums", "pinwheels"],
    ["pinwheels", "topiary", "falls", "bells", "pinwheels", "parasol"],
    ["tower", "topiary", "falls", "rocking", "floss", "tower"],
    ["bears", "blocks", "crayons", "rocking", "falls", "presents"],
    ["drums", "balloons", "blocks", "falls", "bears", "sweets"],
    ["cups", "ices", "falls", "balloons", "floss", "icecream"],
    ["pool", "parasol", "falls", "topiary", "pool", "balloons"],
    ["lollies", "icecream", "floss", "falls", "ices", "lollies"],
  ];
  const beds = [[tulips, citrus], [bells, tulips], [citrus, tulips], [tulips, bells], [tulips, citrus],
    [citrus, bells], [citrus, tulips], [bells, citrus], [bells, tulips], [tulips, bells]];
  function island(d, lane, size, name, zone, k) {
    const a = plot(d, lane, 6.2 * size, 8);
    if (!a) return;
    const drop = -1.6 - .9 * Math.sin(k * 2.3), b = group(a, 0, drop, 0);
    b.scale.setScalar(size);
    put(b, name === "falls" ? falls() : garden(), 0, 0, 0, 1, .3 * Math.sin(k));
    const [one, two] = beds[zone];
    for (let i = 0; i < 11; i++) {
      const t = i * tau / 11 + k, r = 4.2 + .7 * Math.sin(i * 2.7 + k);
      if (name === "falls" && Math.sin(t) < -.6) continue;
      put(b, i % 3 ? lawn() : one(), r * Math.cos(t), .04, r * Math.sin(t), .95 + .2 * Math.sin(i), i);
      if (i % 2) put(b, two(), (r - 1.1) * Math.cos(t + .3), .04, (r - 1.1) * Math.sin(t + .3), .9, i * 2);
    }
    if (name === "bells") {
      put(b, floss(), 0, 0, .6);
      for (let i = 0; i < 9; i++) put(b, bells(), 2.5 * Math.cos(i * 2.4), .04, 2.2 * Math.sin(i * 2.4), 1.2, i);
    } else if (name !== "falls") {
      const make = toys[name], top = group(b, 0, .05, 0);
      if (make.length > 1) make(top, animate);
      else put(top, make());
    } else put(b, floss(), 2.4, 0, 2.2, .7);
  }
  // Showpieces first, then a string of smaller gardens down both sides.
  for (const [d, side, lane, size, name] of [[150, -1, 33, 2, "helter"], [292, 1, 34, 1.9, "bounce"], [520, 1, 33, 1.7, "arc"],
    [700, -1, 34, 2, "helter"], [1100, 1, 33, 1.6, "arc"], [1300, 1, 34, 1.9, "bounce"], [1500, 1, 33, 1.8, "helter"], [1735, -1, 33, 1.6, "arc"],
    [2010, 1, 34, 2, "bounce"], [2250, -1, 34, 2, "helter"], [2330, -1, 33, 1.9, "bounce"], [2560, 1, 33, 1.6, "arc"],
    [2720, 1, 34, 2, "helter"], [2950, 1, 33, 1.8, "arc"], [3190, -1, 34, 1.9, "bounce"]]) {
    for (const shift of [0, 14, -14, 28]) {
      const a = plot(d + shift, side * lane, name === "arc" ? 14 : 6.2 * size, 34);
      if (!a) continue;
      const b = group(a, 0, -1.8, 0);
      if (name === "arc") { put(b, arc(), 0, 0, 0, 1.1); break; }
      put(b, garden(), 0, 0, 0, size);
      put(b, name === "helter" ? helter("sky", [rose, sky, gold]) : castleBounce("sky", [sky, rose, gold, lilac]), 0, 0, 1);
      for (let i = 0; i < 18; i++) {
        const t = i * tau / 18, r = 5.1 * size;
        put(b, i % 2 ? lawn() : tulips(), r * Math.cos(t), .05, r * Math.sin(t), 1.35, i);
      }
      for (const s of both) put(b, balloons("sky", colors), s * 4.4 * size, .05, -1.6 * size, .8, s);
      break;
    }
  }
  let n = 0;
  for (let d = 10; d < length; d += 22) for (const side of both) {
    const zone = zoneAt(d), list = deal[zone], name = list[n++ % list.length];
    const size = 1 + .3 * Math.abs(Math.sin(n * 1.9));
    island(d + 6 * Math.sin(n * 2.4), side * (15.4 + 6.2 * size + 3 * Math.abs(Math.sin(n * 1.3))), size, name, zone, n);
    if (n % 3 === 0) island(d + 9, side * (47 + 8 * Math.sin(n)), 1.7, list[(n + 2) % list.length], zone, n + 5);
  }

  // Boxes of flowers and slim star lamps follow the top of the guard rail.
  const rail = 8.36, stands = verges(route);
  for (let i = 0, d = 4; d < length; d += 5.5, i++) for (const side of both) {
    if (!clear(d, side * 9.6, .8)) continue;
    if (i % 4 === 3) {
      const post = at(d, side * rail);
      put(post, lampPost(), 0, .98, 0, .92);
    } else if ((i + (side > 0)) % 2 && !stands.some(s => Math.abs(s.d - d) < 5 && s.x * side > 0))
      put(at(d, side * rail), railBox(colors[(zoneAt(d) + i) % 6]), 0, 1, 0);
  }
  const straight = d => route.frame(d).f.dot(route.frame(d + 22).f) > .998;
  for (let i = 0, d = 20.5; d < length; d += 22, i++) {
    if (!straight(d)) continue;
    for (const side of both) {
      const ends = [d, d + 22].every(q => clear(q, side * 9.6, .8));
      if (ends && (i + (side > 0)) % 2) put(at(d, side * rail), bunting("sky", colors, 22, .95), 0, 4.05, 0);
    }
  }

  // Villages, balloon fleets and tall thunderheads fill the far sky.
  for (let d = 30, i = 0; d < length; d += 118, i++) for (const side of both) {
    const j = i * 2 + (side > 0), lane = side * (122 + 26 * Math.sin(j * 1.9));
    if (!clear(d, lane, 34) || plots.some(p => {
      const { x, z } = route.frame(d, lane).pos;
      return (p.x - x) ** 2 + (p.z - z) ** 2 < (p.r + 24) ** 2;
    })) continue;
    const a = at(d, lane), eye = route.frame(d - 60).pos;
    delete a.userData.slope;
    a.rotation.y = Math.atan2(a.position.x - eye.x, a.position.z - eye.z);
    if (j % 3 === 2) put(a, fleet(), 0, 22 + 6 * Math.sin(j), 0, 1.1);
    else put(a, isle(), 0, 5 + 9 * Math.sin(j * 1.3), 0, .95 + .3 * Math.sin(j * 2.1));
  }
  const drift = (d, lane, high, make, size) => {
    const a = at(d, lane), g = group(a, 0, high, 0);
    delete a.userData.slope;
    make(g, size);
    moving(g, "carousel");
    animate.push(t => g.rotation.y = -t * .44);
  };
  for (const [d, lane] of [[300, -58], [900, 62], [1420, 62], [2090, 58], [2700, -64], [3230, 60]])
    drift(d, lane, 15, g => {
      put(g, whale(), 24, 0, 0, .8, 0);
      put(g, whale(), -20, -3, 8, .42, 2.8);
    });
  for (const [d, lane] of [[480, 44], [1240, 40], [1960, 46], [2990, -46]]) drift(d, lane, 19, g => put(g, planes()));
  for (const [d, lane] of [[110, 50], [820, -44], [1700, -48], [2560, -46], [3110, 54]])
    drift(d, lane, 17, g => put(g, flock("doves", 0xffffff, 9, 11, .8)));
}
