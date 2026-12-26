// Everything between the kerb and the scenery for the circuits that share it:
// mown bands, barriers with boards, tyre walls, and families on the banks.
import { group, box, ball, cyl } from "./scenery-parts.js";
import { beam } from "./landmark-parts.js";
import { bake, stamp, gem, tau, both } from "./gp-forms.js";

const skins = [0xffd3a8, 0xc98850, 0x8a5434, 0xf5c295];
const person = (a, x, z, shirt, skin, seated = true, y = 0) => {
  const h = seated ? 0 : .55;
  if (seated) box(a, 0x31456a, x, y + .22, z - .35, .6, .34, .9);
  else box(a, 0x31456a, x, y + .5, z, .52, 1, .4);
  box(a, shirt, x, y + .74 + h, z, .64, .8, .44);
  gem(a, skin, x, y + 1.5 + h, z, .34, .38, .34);
  gem(a, [0x3a2620, 0x1f1a18, 0xb0713a][Math.round(Math.abs(x * 7)) % 3], x, y + 1.7 + h, z + .06, .36, .26, .36);
};
// Rugs, baskets and parasols. The front of the group looks at the track.
export const picnics = [[0xe8483a, 0xffd21f], [0x2f7fd0, 0xffffff], [0x3aa85a, 0xff9f43]].map(([tone, trim], n) => bake(a => {
  box(a, tone, 0, .05, 0, 5.4, .1, 4);
  for (let i = -2; i <= 2; i++) box(a, trim, i * 1.08, .07, 0, .34, .1, 4);
  for (let i = -1; i <= 1; i++) box(a, trim, 0, .075, i * 1.2, 5.4, .1, .3);
  for (let i = 0; i < 4; i++) person(a, (i - 1.5) * 1.25, .5 + .6 * (i % 2), [trim, tone, 0x8a5cd0, 0xffffff][(i + n) % 4], skins[(i + n) % 4]);
  box(a, 0xa8713e, 1.9, .5, -1.1, .9, .8, .6);
  gem(a, 0x5fae46, -1, .4, -1, .42, .34, .34);
  gem(a, 0xff5a5a, -.3, .3, -1.2, .24);
  cyl(a, 0xe9e4d6, -2.4, 1.6, 1.3, .06, 3.4);
  for (let i = 0; i < 8; i++) {
    const g = group(a, -2.4, 3.2, 1.3);
    g.rotation.y = i * tau / 8;
    gem(g, i % 2 ? tone : trim, 0, 0, 1, .62, .3, 1.2).rotation.x = .3;
  }
}));
export const tent = bake(a => {
  for (const s of both) for (let i = 0; i < 6; i++)
    beam(a, i % 2 ? 0xffffff : 0xff8a3a, s * 2.4, 0, (i - 2.5) * .8, 0, 3, (i - 2.5) * .8, .1).scale.x = .8;
  box(a, 0x2f3b4c, 0, .9, -2.3, 1.2, 1.8, .1);
  person(a, 3.4, -1.2, 0x35a7ff, skins[0], false);
  person(a, -3.2, -1.6, 0xffc52e, skins[2], true);
});
// Three friends at the fence with cameras and flags.
export const watchers = [0, 1].map(n => bake(a => {
  for (let i = 0; i < 4; i++) {
    const x = (i - 1.5) * 1.05, shirt = [0xe8483a, 0xffc52e, 0x35a7ff, 0x47c266, 0xff7ab6][(i + n * 2) % 5];
    person(a, x, .2 * (i % 2), shirt, skins[(i + n) % 4], false);
    for (const s of both) beam(a, shirt, x + s * .3, 1.6, 0, x + s * .55, i % 2 ? 2.5 : 1.9, -.4, .17);
    if (i === 1) { box(a, 0x20262f, x, 2, -.5, .4, .3, .3); cyl(a, 0x20262f, x, 2, -.8, .12, .5, "z"); }
    if (i === 2) { beam(a, 0xf0f0f0, x + .55, 1.9, -.4, x + .7, 3.7, -.4, .06); box(a, [0xffc52e, 0xe8483a][n], x + 1.25, 3.3, -.4, 1.2, .8, .06); }
  }
}));
export const blossom = [[0xffb3cf, 0xff93b8, 0xffd3e0], [0xffffff, 0xffe3ec, 0xffc9da]].map(tones => bake(a => {
  beam(a, 0x6a4a40, 0, -.5, 0, .2, 3.2, .1, .5);
  for (let i = 0; i < 3; i++) beam(a, 0x6a4a40, .2, 2.6, 0, 1.7 * Math.cos(i * 2.1), 4.6, 1.7 * Math.sin(i * 2.1), .24);
  for (let i = 0; i < 6; i++) {
    const r = i ? 1.9 : 0;
    crown(a, tones[i % 3], r * Math.cos(i * 1.26), i ? 4.7 + .4 * (i % 2) : 6, r * Math.sin(i * 1.26), 1.8, 1.35);
  }
  for (let i = 0; i < 9; i++) gem(a, tones[2], 2.8 * Math.cos(i * 2.4) * Math.sqrt(i / 9), .05, 2.8 * Math.sin(i * 2.4) * Math.sqrt(i / 9), .26, .05, .26);
}));
// Twenty faces with rounded normals read as foliage from across the road.
export function crown(a, color, x, y, z, r, h = r) {
  const part = ball(a, color, x, y, z, r, h, r);
  part.userData.shape = "rock";
  return part;
}
export const broadleaf = [0x3f8f3c, 0x5aa844, 0x79b84c].map((tone, n) => bake(a => {
  cyl(a, 0x7d6248, 0, 2, 0, .3, 5);
  for (let i = 0; i < 6; i++) {
    const r = i ? 1.8 : 0;
    crown(a, [0x3f8f3c, 0x5aa844, 0x79b84c, 0x4c9a40][(i + n) % 4], r * Math.cos(i * 1.26 + n), i ? 5.2 + .5 * (i % 2) : 6.9, r * Math.sin(i * 1.26 + n), 2.1, 1.7);
  }
}));

export function verge({ kit, map, route, on, sign, texts, tones, grass, runoffs = [], stands = [] }) {
  const { length } = route, lane = 13, wide = kit.across(lane);
  const forked = (d, s) => route.cuts.some(c => Math.sign(c.side) === s && d > c.start - 30 && d < c.end + 30);
  const within = (list, d, s) => list.some(([a, b, side]) => side === s && (a < b ? d > a && d < b : d > a || d < b));
  // Alternate mower passes, darker and lighter, out to the barrier.
  const step = 7;
  for (const s of both) {
    const clear = [];
    for (let d = 0; d < length; d += step) {
      const p = on.place(d + step / 2, s * wide), tight = map.gap(p.x, p.z) < wide - 1.2;
      clear.push(!tight && !forked(d + step / 2, s) && !within(runoffs, d + step / 2, s));
    }
    for (let i = 0; i < clear.length;) {
      let j = i;
      while (j < clear.length && clear[j] === clear[i]) j++;
      const a = i * step, b = Math.min(length, j * step);
      if (clear[i] && b - a > 20) {
        kit.sweep(a, b, [[s * 8.3, .035, d => grass[Math.floor(d / (step * 2)) % 2]], [s * lane, .035]], { step });
        kit.barrier(a, b, s, { lane, cap: tones[0], every: 8 });
      }
      i = j;
    }
    // Boards sit on the rail along the faster stretches, midway between
    // the blaster stands and prize boxes, which wait every 32 m from 57.
    for (let d = 41, i = 0; d < length - 20; d += 64, i++) {
      const k = Math.floor(d / step);
      if (![-1, 0, 1].every(n => clear[k + n])) continue;
      const g = on.face(d, s * (wide - .5));
      const tone = tones[i % tones.length];
      box(g, tone, 0, .95, 0, 12, 1.5, .24);
      box(g, 0xffffff, 0, 1.76, 0, 12.2, .16, .34);
      if (i % 4 === 1) sign(g, texts[(i >> 1) % texts.length], 0, .95, -.2, 9, 1.16, "#" + tone.toString(16).padStart(6, "0"));
      else for (let n = -4; n <= 4; n++) box(g, n % 2 ? 0xffffff : tones[(i + 1) % tones.length], n * 1.24, .95, -.12, .7, .8, .1).rotation.z = .5;
    }
  }
  for (const [from, to, s, far] of runoffs) {
    if (far === undefined) continue;
    const span = to > from ? to - from : to - from + length;
    on.along(from, to, s * (far + 1.2), 2.4, (g, k) => {
      if (map.gap(g.position.x, g.position.z) < far - 2) return g.removeFromParent();
      const tone = Math.floor(k / 3) % 2 ? 0xffffff : tones[0];
      for (const x of [-.6, .6]) stamp(g, tyres, x, 0, 0, 1, 1, 1, tone);
      if (span > 60 && k % 7 === 3) stamp(g, watchers[k % 2], 0, 0, 3.4);
    });
  }
}
// Stacked tyres. Only the top one shows its hole.
const tyres = bake(a => {
  for (let i = 0; i < 3; i++) {
    const part = cyl(a, i === 1 ? 0x3b3f4b : 0xffffff, 0, .24 + i * .46, 0, .58, .44);
    if (i < 2) part.userData.shape = "drum";
  }
  gem(a, 0x14161d, 0, 1.36, 0, .36, .06, .36);
});
