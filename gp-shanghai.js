// Shanghai: two great wings over the pit straight, lily-pad canopies at the
// far hairpin and team houses standing in a lotus lake.
import * as T from "three";
import { group, box, ball, cyl, luminous } from "./scenery-parts.js";
import { moving, cap, tau, both } from "./cosmo-parts.js";
import { beam, loft } from "./landmark-parts.js";
import { spectators } from "./scenery.js";
import { bake, stamp, skin, gem, bead, fans, rake, highrise, survey, ground, shore, rim } from "./gp-forms.js";
import { verge, picnics, tent, blossom, broadleaf } from "./gp-verge.js";

const white = 0xf7f8f4, silver = 0xcdd6dc, steel = 0x8796a4, ink = 0x22303f, glass = 0x2b5876;
const red = 0xd9222c, scarlet = 0xf0402f, gold = 0xffc13a, jade = 0x2f9b7d, pink = 0xff9fc0;
const cream = 0xfff0cf, wood = 0x9a5b35, tile = 0x36454f, sky = 0x54b5e6;
const shirts = [red, red, white, gold, 0x2f7fd0, 0xff7f3f, 0xf7f8f4, 0x39a96b, pink];
const bounds = [-326, 902, -112, 958];

// A lens in plan and in section, swept into a shallow bow. Glazed along the
// leading edges, with red ribs under the belly where the drivers look up.
const wingShell = (() => {
  const n = 56, m = 28;
  const point = (i, j) => {
    const u = i / n * 2 - 1, t = j / m * tau, k = Math.max(.004, 1 - Math.abs(u) ** 2.3) ** .72;
    const s = Math.sin(t), c = Math.cos(t);
    const y = (s > 0 ? .13 : .105) * Math.sign(s) * Math.abs(s) ** .8 * k;
    return [u, y + .085 * (1 - u * u) - .05 + .06 * u ** 4, c * .5 * k];
  };
  return skin(point, n, m, (i, j) => {
    const t = (j + .5) / m, low = t > .5, edge = Math.min(Math.abs(t - .5), t, 1 - t);
    if (Math.abs(i - n / 2 + .5) > n * .455) return red;
    if (edge < .04) return i % 4 === 0 ? white : 0x4c93b8;
    if (edge < .08) return red;
    if (!low) return i % 7 === 0 ? 0xdde4e8 : white;
    return i % 4 === 0 ? red : i % 2 ? 0xf3efe8 : 0xe4e3df;
  }, true);
})();

function wing(a, length, chord) {
  stamp(a, wingShell, 0, 0, 0, length / 2, length / 2, chord);
  for (const s of both) for (const z of both)
    beam(a, silver, s * length * .42, -3, z * chord * .1, s * length * .47, 3, z * chord * .06, .9);
}

// A round tower of offices that carries one end of a wing.
const towerCore = bake(a => {
  cyl(a, white, 0, 21, 0, 8.2, 50);
  for (let y = 5; y < 44; y += 3.5) {
    cyl(a, glass, 0, y, 0, 8.6, 2);
    cyl(a, silver, 0, y + 1.3, 0, 9, .5);
  }
  for (let i = 0; i < 6; i++) {
    const g = group(a);
    g.rotation.y = i * tau / 6;
    box(g, i % 2 ? white : red, 0, 22, -9, 1.5, 48, 1.5);
  }
  cyl(a, red, 0, 46.4, 0, 9.4, 1.5);
  cyl(a, white, 0, 48, 0, 6, 2.6);
});

const bay = 12;
function mainBay(seed) {
  return bake(a => {
    const w = bay + .04, seats = [red, scarlet, gold];
    box(a, white, 0, .9, 0, w, 3.8, .7);
    box(a, red, 0, 2.7, -.1, w, .5, .8);
    let [y, z] = rake(a, { width: w, rows: 10, y: 2.4, z: 1.2, step: 0xb9c0c4, seats, shirts: shirts.slice(seed % 3) });
    box(a, silver, 0, y / 2, z + .6, w, y + 2, .8);
    // Two glazed galleries between the tiers.
    box(a, glass, 0, y + 2.6, z + 1.5, w, 4.4, 1);
    for (let i = -2; i <= 2; i++) box(a, white, i * 2.4, y + 2.6, z + .9, .3, 4.5, .4);
    box(a, white, 0, y + .5, z + .7, w, .5, 2.2);
    box(a, white, 0, y + 2.7, z + .75, w, .28, .6);
    box(a, red, 0, y + 5, z + .2, w, 1.4, 2.6);
    [y, z] = rake(a, { width: w, rows: 11, y: y + 5.4, z: z + 1.2, rise: .78, run: .92, step: 0xb9c0c4, seats: [gold, red, scarlet], shirts });
    box(a, white, 0, y / 2 + .4, z + 1.2, w, y + 3, 1);
    // Cantilevered blades hold a pale roof with a red leading edge.
    for (const x of [-3, 3]) {
      box(a, white, x, 16, z + 3.6, .8, 36, 1.7);
      beam(a, white, x, 33, z + 4, x, 30.5, 1, .75);
      beam(a, silver, x, 24, z + 3, x, 31.5, z - 9, .45);
    }
    for (let i = 0; i < 5; i++) box(a, i % 2 ? 0xe3e9ec : white, 0, 33.6 - i * .5, z + 3 - i * 5.6, w, .5, 5.8).rotation.x = -.09;
    box(a, red, 0, 31.2, -.6, w, 1.1, 1.2);
  });
}
const mainBays = [mainBay(0), mainBay(1), mainBay(2)];

function lowBay(seed, seats = [0xf7c535, red, white], rows = 13) {
  return bake(a => {
    box(a, white, 0, .6, 0, bay + .04, 3.4, .6);
    box(a, seed % 2 ? red : gold, 0, 2.2, -.12, bay + .04, .6, .7);
    const [y, z] = rake(a, { width: bay + .04, rows, y: 2, z: 1, step: 0xbcc3c7, seats, shirts: shirts.slice(seed) });
    box(a, 0xd5dade, 0, y / 2, z + .8, bay + .04, y + 2.6, .8);
    for (const x of both) beam(a, steel, x * 4, y, z + 1, x * 4, -1, z + 6, .5);
  });
}
const lowBays = [lowBay(0), lowBay(1), lowBay(2)];

// The canopy of a lily pad, dished like an open parasol.
const pad = (() => {
  const n = 28, rings = 5;
  const point = lift => (i, j) => {
    const t = i / n * tau, r = j / rings;
    return [r * Math.cos(t), lift + .2 * r * r + .015 * r * Math.cos(t * n / 2), r * Math.sin(t)];
  };
  return bake(a => {
    // Sunlight comes through the fabric, so both faces take light from above.
    // Lean it a little. Desktop thins out shapes lit from straight above as grass.
    const add = (g, c) => {
      for (let n = g.attributes.normal, i = 0; i < n.count; i++) n.setXYZ(i, .17, .985, 0);
      a.add(new T.Mesh(g, new T.MeshBasicMaterial({ color: c })));
    };
    add(skin(point(0), n, rings, (i, j) => j === rings - 1 ? red : i % 4 < 2 ? white : 0xe9eef0, true), 0xffffff);
    add(skin(point(-.02), n, rings, (i, j) => j > 2 ? 0xffffff : i % 2 ? 0xf6f1e6 : 0xffffff, true), 0xffffff);
  });
})();
function parasol(a, x, y, z, r) {
  stamp(a, pad, x, y, z, r, r * 1.05, r);
  cyl(a, white, x, y / 2 - 1, z, .62, y + 3, "y", .34);
  for (let i = 0; i < 6; i++) {
    const t = i * tau / 6;
    beam(a, silver, x, y - 4.6, z, x + r * .62 * Math.cos(t), y + r * .08, z + r * .62 * Math.sin(t), .2);
  }
}

const lantern = bake(a => {
  ball(a, scarlet, 0, 0, 0, .92, .74, .92);
  for (const s of both) cyl(a, gold, 0, s * .68, 0, .46, .24);
  box(a, gold, 0, -1.2, 0, .12, .9, .12);
  gem(a, scarlet, 0, -1.7, 0, .2, .36, .2);
});
function lanternRope(a, width, height, count, sag = 1.6, size = 1) {
  const p = t => [(t - .5) * width, height - sag * 4 * t * (1 - t), 0];
  for (let i = 0; i < count; i++) {
    beam(a, ink, ...p(i / count), ...p((i + 1) / count), .08);
    const [x, y, z] = p((i + .5) / count);
    stamp(a, lantern, x, y - .9 * size, z, size);
  }
}
const lanternPost = bake(a => {
  cyl(a, red, 0, 3, 0, .2, 6);
  box(a, gold, 0, .3, 0, .8, .7, .8);
  for (const s of both) {
    beam(a, red, 0, 5.6, 0, s * 1.6, 6.3, 0, .18);
    a.add(new T.Mesh(lantern, new T.MeshBasicMaterial({ color: 0xffffff }))).children.at(-1).position.set(s * 1.5, 5, 0);
  }
});

// Upturned tiled eaves: one tier of roof, narrow at the ridge.
const eave = (() => {
  const n = 32, rows = 5;
  const point = lift => (i, j) => {
    const t = i / n * tau, v = j / rows, c = Math.cos(t), s = Math.sin(t), k = 1 / Math.max(Math.abs(c), Math.abs(s));
    const r = .3 + .7 * v ** 1.25, corner = Math.max(0, (k - 1) / .4142);
    return [c * k * r, lift + (1 - v) ** 1.6 + .34 * corner ** 3 * v ** 3, s * k * r];
  };
  return bake(a => {
    const add = g => a.add(new T.Mesh(g, new T.MeshBasicMaterial({ color: 0xffffff })));
    add(skin(point(0), n, rows, (i, j) => j === rows - 1 ? 0xe8b13c : i % 2 ? 0x3f515c : 0x2e3d47, true));
    add(skin(point(-.09), n, rows, () => 0xb2452f, true));
  });
})();
const pagoda = bake(a => {
  box(a, 0xd8d2c4, 0, .6, 0, 15, 3.2, 15);
  for (let i = 0; i < 7; i++) {
    const w = 5.6 - i * .5, y = 2 + i * 5;
    box(a, i % 2 ? 0xb93226 : 0xc94331, 0, y + 1.9, 0, w * 2 - 2, 4.4, w * 2 - 2);
    for (const s of both) for (const t of both) cyl(a, 0x8e241d, s * (w - .7), y + 1.8, t * (w - .7), .28, 4);
    for (let k = 0; k < 4; k++) {
      const g = group(a, 0, y + 1.7, 0);
      g.rotation.y = k * tau / 4;
      box(g, gold, 0, 0, -w + .92, 1.7, 2.5, .2);
      box(g, 0x6d2318, 0, 0, -w + .8, 1.2, 2, .2);
      box(g, cream, 0, -1.3, -w + .3, w * 1.6, .7, .16);
    }
    stamp(a, eave, 0, y + 4, 0, w + 1.7, 2.1, w + 1.7);
  }
  for (let i = 0; i < 5; i++) ball(a, gold, 0, 39 + i * 1.3, 0, 1.1 - i * .17, .6, 1.1 - i * .17);
  cyl(a, gold, 0, 45, 0, .16, 5);
});

// Team houses on stilts, white walls and long grey roofs from the old
// water towns, joined by plank walks.
function house(tint) {
  return bake(a => {
    for (const x of [-7, 0, 7]) for (const z of [-4.6, 4.6]) cyl(a, 0x6f4a33, x, -1, z, .36, 5);
    box(a, wood, 0, 1.2, 0, 17.6, .5, 12);
    for (let i = -8; i <= 8; i += 2) box(a, 0x6f4a33, i, 2, -5.8, .16, 1.3, .16);
    box(a, tint, 0, 2.6, -5.8, 17, .22, .24);
    box(a, white, 0, 4.4, .8, 14, 6, 7.6);
    for (let i = -2; i <= 2; i++) {
      box(a, 0x3e7b95, i * 2.7, 4, -3.1, 2, 4, .3);
      box(a, 0x7b4630, i * 2.7, 4, -3.3, .16, 4, .16);
    }
    for (const x of [-7.4, -2.4, 2.4, 7.4]) cyl(a, tint, x, 4.4, -4.6, .3, 6);
    box(a, tint, 0, 7, -4.7, 16, .7, .5);
    const roof = stamp(a, eave, 0, 7.4, 0, 10, 3.6, 7);
    roof.userData.paint = 0xffffff;
    box(a, tile, 0, 11, 0, 6.4, .8, .7);
    for (const s of both) {
      box(a, tile, s * 3.4, 11.5, 0, .7, 1, .7);
      box(a, 0x3e7b95, s * 7.05, 4.4, 1, .3, 2.6, 4);
      gem(a, scarlet, s * 5, 5.6, -5.3, .6, .75, .6);
    }
  });
}
const houses = [house(red), house(0x2f7fd0), house(0xf29b2c), house(jade), house(0x7a57c2)];
const lotus = bake(a => {
  for (let i = 0; i < 7; i++) {
    const t = i * 2.4, r = 1.1 * Math.sqrt(i), s = .8 + .35 * Math.sin(i * 3);
    cyl(a, i % 2 ? 0x4e9f4b : 0x6bb558, r * Math.cos(t), .06 + .02 * (i % 3), r * Math.sin(t), s, .08);
  }
  for (const [x, z, s] of [[.4, .5, 1], [-1.6, 1, .75], [1.7, -1.2, .85]]) {
    beam(a, 0x4e9f4b, x, 0, z, x, .8 * s, z, .1);
    for (let i = 0; i < 6; i++) {
      const g = group(a, x, .85 * s, z);
      g.rotation.y = i * tau / 6;
      gem(g, i % 2 ? pink : 0xffd3e2, 0, .1, -.3 * s, .17 * s, .36 * s, .15 * s).rotation.x = -.6;
    }
    gem(a, gold, x, .95 * s, z, .14);
  }
});
// Stone moon bridge, half a circle that closes in its reflection.
const moonBridge = bake(a => {
  const r = 5.2, n = 12, half = 11;
  for (let i = 0; i < n; i++) {
    const t = i / n * Math.PI, u = (i + 1) / n * Math.PI;
    beam(a, i % 2 ? 0xe9e6dc : 0xd6d3c8, r * Math.cos(t), r * Math.sin(t) - .4, 0, r * Math.cos(u), r * Math.sin(u) - .4, 0, 1).scale.x = 3.6;
  }
  const deck = x => 6 * Math.cos(x / half * Math.PI / 2) ** 1.3;
  for (let x = -half; x < half; x++) {
    beam(a, 0xe4e0d5, x, deck(x), 0, x + 1, deck(x + 1), 0, .5).scale.x = 3.7;
    for (const s of both) {
      beam(a, 0xf4f1e8, x, deck(x) + 1.2, s * 1.8, x + 1, deck(x + 1) + 1.2, s * 1.8, .24);
      if (x % 2 === 0) box(a, 0xf4f1e8, x, deck(x) + .6, s * 1.8, .3, 1.5, .3);
    }
  }
});

const willow = bake(a => {
  beam(a, 0x77583d, 0, -.5, 0, .5, 4.4, .2, .8);
  for (let i = 0; i < 5; i++) ball(a, i % 2 ? 0x86b84e : 0x6fa644, 1.7 * Math.cos(i * 1.26) + .4, 6 + .5 * (i % 2), 1.7 * Math.sin(i * 1.26), 2.1, 1.5, 2.1);
  for (let i = 0; i < 22; i++) {
    const t = i * 2.4, r = 2.2 + 1.7 * ((i * 7) % 10) / 10, h = 3 + 1.8 * ((i * 3) % 7) / 7;
    gem(a, [0x9ccb5b, 0x86b84e, 0x74a946][i % 3], r * Math.cos(t) + .4, 6 - h / 2, r * Math.sin(t), .42, h * .62, .42);
  }
});
const bamboo = bake(a => {
  for (let i = 0; i < 9; i++) {
    const r = 1.8 * Math.sqrt(i / 9), x = r * Math.cos(i * 2.4), z = r * Math.sin(i * 2.4), h = 7.5 + (i * 5) % 4 * .8;
    const lean = t => [x * (1 + .5 * t * t), h * t - .3, z * (1 + .5 * t * t)];
    beam(a, i % 2 ? 0x7fa845 : 0x9dbf57, ...lean(0), ...lean(1), .17);
    for (let j = 0; j < 5; j++) {
      const [u, y, w] = lean(.5 + j * .12), t = j * 2.4 + i;
      const leaf = gem(a, [0x5c9c40, 0x7dba4e, 0x93c95d][(i + j) % 3], u + .5 * Math.cos(t), y, w + .5 * Math.sin(t), .95 - j * .1, .16, .3);
      leaf.rotation.set(0, -t, -.45);
    }
  }
});
// Clipped flower beds in rings, a favourite of every Chinese ring road.
const flowerBed = bake(a => {
  const hues = [scarlet, gold, 0xff72a7, white, 0xb05cd6];
  cyl(a, 0x4b9647, 0, .1, 0, 5, .6);
  for (let j = 0; j < 5; j++) for (let i = 0; i < 6 + j * 6; i++) {
    const t = i / (6 + j * 6) * tau;
    gem(a, hues[j], (j + .5) * .95 * Math.cos(t), .55, (j + .5) * .95 * Math.sin(t), .36);
  }
});

export function panda(waves = true) {
  const a = group();
  ball(a, white, 0, 6.2, 0, 6.6, 6.6, 5.8);
  ball(a, white, 0, 14.4, -.7, 5.1, 4.6, 4.5);
  for (const s of both) {
    ball(a, ink, s * 4.1, 18, -.2, 1.8, 1.8, 1.1);
    ball(a, ink, s * 1.9, 14.9, -4.6, 1.15, 1.5, .7).rotation.z = s * .45;
    ball(a, white, s * 1.75, 15.2, -5.2, .46, .5, .3);
    ball(a, ink, s * 1.7, 15.2, -5.45, .24, .28, .15);
    ball(a, ink, s * 4.6, 2.4, -4.6, 2.5, 2.7, 2.7);
    ball(a, 0xffb9b0, s * 4.6, 2.5, -7, 1.3, 1.4, .5);
    ball(a, 0xffb9c4, s * 3.4, 13.2, -4.2, .9, .6, .5);
  }
  ball(a, ink, 0, 13.6, -5.1, .72, .5, .5);
  for (const s of both) beam(a, ink, 0, 12.35, -5.05, s * 1.05, 12.95, -4.9, .24);
  ball(a, ink, -5.9, 7.4, -2.6, 1.9, 4, 2).rotation.z = -.5;
  if (waves) {
    ball(a, ink, 6.6, 11.4, -1.6, 1.8, 3.9, 1.8).rotation.z = -.75;
    beam(a, 0x7fb04a, -5.6, 3, -5, -4.4, 14, -5.6, .6);
    for (let i = 0; i < 4; i++) ball(a, i % 2 ? 0x5a9c3f : 0x8ac64e, -4.6 + (i % 2) * 1.5 - .6, 11 + i * 1.2, -5.7, 1.5, .4, .6).rotation.z = i % 2 ? .5 : -.5;
  } else ball(a, ink, 5.9, 7.4, -2.6, 1.9, 4, 2).rotation.z = .5;
  // A red festival scarf and a drum to sit on.
  cyl(a, scarlet, 0, 10.7, -.3, 5, 1.2, "y", 4.6);
  ball(a, gold, 0, 10.2, -5, .8);
  cyl(a, scarlet, 0, -.8, 0, 8.6, 2.6);
  for (const y of [.4, -2]) cyl(a, gold, 0, y, 0, 8.9, .5);
  return a;
}

// A balloon dragon, looping along with a pearl ahead of its nose.
export function dragon() {
  const a = group();
  const spine = t => [(t - .5) * 58, 6 * Math.sin(t * 12) * (1 - .35 * t) + 5 * t, 6 * Math.cos(t * 9.4)];
  const n = 34;
  for (let i = 0; i < n; i++) {
    const t = i / (n - 1), [x, y, z] = spine(t), r = .9 + 2 * Math.sin(Math.PI * Math.min(1, .12 + t * .8)) ** .8;
    ball(a, i % 2 ? scarlet : red, x, y, z, r * 1.06, r, r);
    ball(a, gold, x, y - r * .32, z, r * .95, r * .75, r * .84);
    const f = cap(a, i % 2 ? gold : 0xff8a2a, x, y + r * .8, z, 1.5, 2, .7);
    f.rotation.x = 0;
    if (i === 8 || i === 21) for (const s of both) {
      beam(a, red, x, y - r * .4, z + s * r * .7, x + 1.6, y - r - 2, z + s * (r + 1.2), 1);
      for (const k of [-1, 0, 1]) gem(a, gold, x + 2.2 + (k ? 0 : .4), y - r - 2.4, z + s * (r + 1.2) + k * .6, .8, .3, .3);
    }
  }
  const h = group(a, ...spine(1));
  h.position.x += 3.4;
  h.scale.setScalar(1.25);
  ball(h, scarlet, 0, 0, 0, 3, 2.5, 2.6);
  ball(h, scarlet, 2.8, -.5, 0, 2.4, 1.4, 1.9);
  ball(h, gold, 2.6, -1.7, 0, 2, .7, 1.6);
  for (const s of both) {
    ball(h, white, 1.3, 1.7, s * 1.5, 1.05);
    ball(h, ink, 2.1, 1.85, s * 1.55, .5);
    ball(h, scarlet, 4.6, .3, s * .85, .55);
    beam(h, gold, -.8, 2, s * 1, -3, 5.4, s * 2.1, .5);
    beam(h, gold, -2, 3.9, s * 1.6, -.9, 5.6, s * 2.6, .4);
    beam(h, gold, 4.4, -.4, s * 1.4, 7.4, 1.2, s * 3.4, .22);
    ball(h, 0xff8a2a, -2.2, .2, s * 2.4, 1.5, 1.2, .6);
    for (let k = 0; k < 4; k++) gem(h, white, 2 + k * .8, -1.25, s * 1.6, .24, .4, .2);
  }
  luminous(ball(a, 0xfff2ae, 41, 5, 2, 1.7));
  return a;
}

export function kite(kind, tone, trim) {
  return bake(a => {
    if (kind === 0) {
      for (const s of both) for (const t of both) beam(a, s === t ? tone : trim, 0, t * .2, 0, s * .9, t * .7, 0, 1.6).scale.x = .12;
      const d = box(a, tone, 0, 0, 0, 2.6, 2.6, .14);
      d.rotation.z = Math.PI / 4;
      box(a, trim, 0, 0, -.08, 1.3, 1.3, .1).rotation.z = Math.PI / 4;
      for (let i = 0; i < 5; i++) gem(a, i % 2 ? tone : trim, .3 * Math.sin(i * 1.9), -2.6 - i * .8, 0, .42, .24, .1);
    } else if (kind === 1) {
      for (const s of both) {
        gem(a, tone, s * 1.7, .8, 0, 1.7, 1.2, .1).rotation.z = s * .4;
        gem(a, trim, s * 1.2, -.9, 0, 1.1, .9, .1).rotation.z = -s * .4;
        gem(a, white, s * 1.8, .9, -.1, .6, .5, .1);
        beam(a, ink, 0, 1, 0, s * .7, 2.2, 0, .1);
      }
      ball(a, ink, 0, 0, 0, .3, 1.3, .2);
    } else {
      gem(a, tone, 0, 0, 0, 1, 2, .2);
      for (const s of both) {
        gem(a, trim, s * 2, .5, 0, 2.2, .6, .1).rotation.z = s * .25;
        gem(a, tone, s * .7, -2.4, 0, .4, 1.4, .1).rotation.z = s * .4;
      }
      ball(a, trim, 0, 1.6, -.1, .6);
      for (const s of both) gem(a, ink, s * .25, 1.7, -.7, .14);
    }
  });
}
const kites = [kite(0, scarlet, gold), kite(1, sky, pink), kite(2, 0x7a57c2, gold), kite(1, gold, scarlet), kite(0, jade, white)];
function flight(a, seed, count = 5) {
  for (let i = 0; i < count; i++) {
    const t = i * 2.4 + seed, r = 5 + 3.4 * i, y = 17 + 3.4 * i + 3 * Math.sin(seed + i * 2);
    const x = r * Math.cos(t), z = r * Math.sin(t);
    stamp(a, kites[(i + seed) % 5], x, y, z, 1.6).rotation.z = .4 * Math.sin(i * 2 + seed);
    beam(a, 0xf2f2f2, x, y, z, x * .15, 1.4, z * .15, .045);
  }
}
const child = bake(a => {
  for (let i = 0; i < 4; i++) {
    const g = group(a, 1.5 * Math.cos(i * 1.7), 0, 1.5 * Math.sin(i * 1.7));
    box(g, ink, 0, .4, 0, .44, .8, .34);
    box(g, [scarlet, gold, sky, jade][i], 0, 1.05, 0, .58, .7, .42);
    ball(g, 0xffd0a4, 0, 1.72, 0, .36);
    ball(g, 0x2a2323, 0, 1.86, .05, .38, .28, .38);
    beam(g, 0xffd0a4, .3, 1.3, 0, .5, 2.1, -.2, .15);
  }
});

// Painted gateway across the road: four red posts, three tiled roofs.
function paifang(a, sign, name, half = 17.6) {
  for (const s of both) {
    for (const [x, h] of [[half, 13], [half + 7, 9.5]]) {
      cyl(a, red, s * x, h / 2 - .5, 0, .85, h + 1);
      box(a, 0xded8ca, s * x, .8, 0, 2.6, 2.6, 3.4);
      box(a, gold, s * x, h - 1, 0, 2.1, .6, 2.1);
    }
    box(a, jade, s * (half + 3.5), 8.6, 0, 8, 1.4, .9);
    stamp(a, eave, s * (half + 3.5), 9.8, 0, 5.7, 2, 2.6);
  }
  box(a, 0x2c6f9e, 0, 11.6, 0, half * 2, 1.4, 1);
  box(a, red, 0, 13.2, 0, half * 2 + 1, 1.2, 1.2);
  for (let i = -8; i <= 8; i++) box(a, i % 2 ? gold : jade, i * half / 9, 12.4, -.7, 1.5, .55, .3);
  stamp(a, eave, 0, 14, 0, half + 2, 3.2, 3.4);
  for (const s of both) ball(a, gold, s * half * .3, 17.4, 0, .9, 1.1, .7);
  sign(a, name, 0, 14.9, -3, 11, 2.3, "#9c1c20");
  for (let i = -4; i <= 4; i++) stamp(a, lantern, i * 3.6, 9.8 - .06 * i * i, 0, 1.1);
}

const stallTones = [[red, "DUMPLINGS"], [jade, "NOODLES"], [0xf29b2c, "PEANUT TEA"], [0x2f7fd0, "BAO BUNS"]];
function stall(a, sign, i) {
  const [tone, name] = stallTones[i % 4];
  box(a, wood, 0, 1.2, 0, 8.6, 2.6, 4);
  box(a, cream, 0, 2.6, -.4, 9, .3, 4.8);
  for (const s of both) for (const z of both) cyl(a, tone, s * 4.1, 3.3, z * 1.9, .2, 5);
  stamp(a, eave, 0, 5.8, 0, 6, 2, 4);
  sign(a, name, 0, 1.4, -2.06, 7.6, 1.8, "#" + new T.Color(tone).multiplyScalar(.72).getHexString());
  for (let k = -3; k <= 3; k++) {
    cyl(a, i % 2 ? white : 0xd8a25a, k * 1.1, 3, -1.4, .42, .5);
    gem(a, white, k * 1.1, 3.4, -1.4, .3, .26, .3);
    if (k % 2) stamp(a, lantern, k * 1.35, 4.9, -3, .6);
  }
}

// Pit building: garages, a glazed gallery with guests and slender red masts.
const pitTones = [red, 0x2f7fd0, gold, jade, 0xff7f3f, 0x7a57c2, sky, pink];
const pitBays = pitTones.map((tone, i) => bake(a => {
  const w = bay + .04;
  box(a, 0xe6ebee, 0, 4.8, 9, w, 12, 15);
  box(a, 0x27313d, 0, 2, 1.4, 9.6, 4.6, .4);
  box(a, tone, 0, 4.7, 1, 10.4, .9, .9);
  box(a, 0xf7f8f4, 0, 5.8, -.6, w, .5, 5);
  box(a, 0x3c6f8e, 0, 8.2, 1.2, w, 4, .5);
  for (let k = -2; k <= 2; k++) box(a, white, k * 2.4, 8.2, .8, .2, 4, .3);
  box(a, white, 0, 6.9, -3, w, .24, .2);
  fans(a, 0, 6.05, -2.2, w - 1, i, shirts);
  box(a, white, 0, 11, 3.6, w, .7, 17);
  box(a, red, 0, 11, -5, w, 1, .6);
  for (const x of both) beam(a, red, x * 5, 5.8, -2.8, x * 5, 11, -4.6, .3);
  box(a, 0x3c6f8e, 0, 14, 8, w, 5, 8);
  box(a, white, 0, 17, 8, w, .8, 10.6);
  for (let k = -1; k <= 1; k += 2) {
    box(a, 0xeef2f4, k * 2.7, 1, -1.4, 1.9, .7, 3.6);
    box(a, tone, k * 2.7, 1.5, -1, 1, .5, 1.8);
    for (const e of both) for (const z of both) cyl(a, 0x20252e, k * 2.7 + e * .95, .6, -1.4 + z * 1.2, .5, .4, "x");
  }
}));

const towers = [
  highrise({ w: 21, h: 74, d: 16, wall: 0xf0dfc4, glass: 0x7fa3b8, trim: 0xe0c49a }),
  highrise({ w: 17, h: 58, d: 17, wall: 0xe9c9a4, glass: 0x7a9bb0, trim: 0xfff2dc, style: 2 }),
  highrise({ w: 24, h: 88, d: 18, wall: 0xb7cfd9, glass: 0x6e9ab4, trim: 0xf2ead8, style: 1 }),
  highrise({ w: 30, h: 46, d: 15, wall: 0xf3e6cf, glass: 0x86a6b6, trim: 0xd89e79, style: 2 }),
];
// Pudong on the horizon: the pearl tower, a bottle opener, a twist and a
// stepped spire, all in one pale gold.
const pudong = [
  bake(a => {
    for (let i = 0; i < 3; i++) beam(a, 0xe3b9a6, 14 * Math.cos(i * tau / 3), -4, 14 * Math.sin(i * tau / 3), 0, 34, 0, 3);
    for (let i = 0; i < 3; i++) cyl(a, 0xe8c6b2, 3.4 * Math.cos(i * tau / 3), 50, 3.4 * Math.sin(i * tau / 3), 2, 84);
    ball(a, 0xd98a93, 0, 30, 0, 12);
    ball(a, 0xd98a93, 0, 92, 0, 9);
    for (let i = 0; i < 5; i++) ball(a, 0xe5a3a3, 0, 46 + i * 9, 0, 3.6);
    ball(a, 0xd98a93, 0, 113, 0, 3.4);
    cyl(a, 0xe8c6b2, 0, 127, 0, 1.2, 38, "y", .3);
  }),
  bake(a => {
    for (let i = 0; i < 26; i++) box(a, i % 2 ? 0xa9c4d0 : 0xc4d6db, 0, i * 5, 0, 24 - i * .28, 5, 24 - i * .74);
    for (const s of both) box(a, 0xb7cdd6, s * 6.4, 139, 0, 4, 20, 6);
    box(a, 0xc4d6db, 0, 149, 0, 17, 5, 6);
  }),
  bake(a => {
    for (let i = 0; i < 34; i++) {
      const g = group(a, 0, i * 5, 0), r = 13 - i * .22;
      g.rotation.y = i * .075;
      cyl(g, i % 3 ? 0xbfd6dc : 0xdde7e4, 0, 0, 0, r, 5.1);
      box(g, 0xa8c5d0, r * .8, 0, 0, 5, 5.1, 3);
    }
  }),
  bake(a => {
    for (let i = 0; i < 9; i++) {
      box(a, 0xcdbfa6, 0, i * 11, 0, 22 - i * 1.7, 11, 22 - i * 1.7);
      box(a, 0xe8dcc2, 0, i * 11 + 5.6, 0, 23.4 - i * 1.7, 1.6, 23.4 - i * 1.7);
    }
    cap(a, 0xe8dcc2, 0, 100, 0, 9, 26);
  }),
];

export const models = { wing, towerCore, mainBays, lowBays, parasol, pagoda, houses, moonBridge, willow, bamboo, lotus,
  flowerBed, paifang, stall, pitBays, towers, pudong, kites, flight, lantern, lanternRope, lanternPost };

export function shanghaiWorld({ world, route, at, sign, clear, kit }) {
  const { animate } = kit, map = survey(route, bounds), on = ground(world, route);
  const km = (x, y) => map.near(x, y);
  const free = (x, z, r) => map.gap(x, z) > r + 11;
  const used = [];
  const open = (x, z, r) => free(x, z, r) && map.fork(x, z) > r + 7 && !used.some(p => (p.x - x) ** 2 + (p.z - z) ** 2 < (p.r + r) ** 2);
  const keep = (x, z, r) => used.push({ x, z, r });
  // Every scenic object below is in map metres, so its neighbours are those
  // of the real place whatever the racing line does in between.
  function spot(x, y, r, yaw = 0) {
    const p = map.spot(x, y);
    if (!open(p.x, p.z, r)) return null;
    keep(p.x, p.z, r);
    return on.stand(p.x, p.z, yaw);
  }
  function hover(a, y, sway = 1.44, seed = 0) {
    const g = group(a, 0, y, 0);
    for (const c of [...a.children]) if (c !== g) g.add(c);
    moving(g, "balloon");
    animate.push(t => g.position.y = y + sway * Math.sin(.93 * t + seed));
  }

  // The pit straight. Both wings run from the stand to the pit tower.
  const west = km(20, 5), east = km(352, 83);
  const s0 = km(400, 94), s1 = km(-20, -5);
  on.along(s0, s1, -33, bay, (a, k, w) => {
    stamp(a, mainBays[k % 3], 0, 0, 0, w, 1, 1);
    box(a, white, 0, 6, 16, bay * w, 14, 4);
    box(a, white, 0, 14, 27, bay * w, 30, 2);
    keep(a.position.x, a.position.z, 15);
  });
  on.along(east, west, 37, bay, (a, k, w, n, d) => {
    stamp(a, pitBays[k % 8], 0, 0, 0, w, 1, 1);
    box(a, 0xe6ebee, 0, 5, 9, bay * w - .3, 11, 14);
    if (k % 2) sign(a, ["PAINT CUP", "PEANUTS", "LUCKY 8", "PANDAS", "SPLASH", "WAGS"][(k >> 1) % 6], 0, 4.75, .5, 7.6, .84, k % 4 === 1 ? "#a3191f" : "#1f5b95");
    keep(a.position.x, a.position.z + 0, 14);
  });
  for (const d of [km(78, 19), km(292, 69)]) {
    const p = on.face(d, 1);
    // Local X runs along the road here, so turn the wing across it.
    const a = group(p, 0, 45, 0);
    a.rotation.y = Math.PI / 2;
    wing(a, 176, 42);
    for (const lane of [-70, 66]) {
      const t = on.face(d, lane);
      stamp(t, towerCore);
      cyl(t, white, 0, 20, 0, 7.6, 44);
      keep(t.position.x, t.position.z, 11);
    }
  }
  const banner = on.face(km(186, 44), 1);
  sign(on.face(km(186, 44), -32.2), "SHANGHAI", 0, 28.4, -1.3, 34, 4.6, "#b3161d");
  banner.removeFromParent();

  // Team houses over the lotus lake behind the paddock, on a crooked walk
  // of planks and moon bridges. The tea house has the pond inside turn nine.
  const waters = route.waters(), lotusLake = waters.slice(3), pond = waters[1];
  const float = (x, z, y, yaw) => { const g = group(world, x, y, z); g.rotation.y = yaw; return g; };
  {
    const [a, b] = [lotusLake[0], lotusLake.at(-1)], length = Math.hypot(b.x - a.x, b.z - a.z);
    const u = [(b.x - a.x) / length, (b.z - a.z) / length], yaw = -Math.atan2(u[1], u[0]);
    const local = (x, z) => [(a.x + b.x) / 2 + u[0] * x - u[1] * z, (a.z + b.z) / 2 + u[1] * x + u[0] * z];
    for (let i = 0; i < 9; i++) {
      const x = (i - 4) * 28, side = i % 2 ? 1 : -1, h = float(...local(x, side * 9), a.level + 1.6, yaw + (side < 0 ? Math.PI : 0));
      stamp(h, houses[i % 5]);
      if (i === 8) continue;
      const link = float(...local(x + 14, 0), a.level + .9, yaw);
      if (i % 3 === 1) stamp(link, moonBridge, 0, 0, 0, .7);
      else for (let k = -6; k <= 6; k++)
        box(link, k % 2 ? wood : 0x86502f, k * 1.2, 1.7, -side * 2.4 * Math.sign(k) * (Math.abs(k) > 2 ? 1 : .4), 1.16, .24, 3);
    }
    const tea = float(pond.x - 9, pond.z + 4, pond.level + 1.7, .5);
    stamp(tea, houses[0], 0, 0, 0, 1.3);
    stamp(float(pond.x + 18, pond.z, pond.level + .3, .1), moonBridge, 0, 0, 0, 1.15);
    const isle = group(world, pond.x + 34, pond.level, pond.z - 2);
    ball(isle, 0x6aa84c, 0, -.6, 0, 8, 1.8, 7);
    stamp(isle, willow, 0, .9, 0, 1.2);
  }
  for (const [n, w] of waters.entries()) {
    const wet = (x, z) => waters.some(o => o !== w && Math.hypot(o.x - x, o.z - z) < o.w - 12);
    for (let i = 0; i < 26; i++) {
      const t = i * 2.4, r = (w.w - 16) * (.3 + .66 * ((i * 37) % 100) / 100);
      stamp(float(w.x + r * Math.cos(t), w.z + r * Math.sin(t), w.level + .05, i), lotus, 0, 0, 0, 1.3 + .5 * Math.sin(i * 3));
    }
    for (let i = 0; i < 26; i++) {
      const [x, z] = shore(route, w, i / 26 * tau, i % 3 ? 3 : 1.2);
      if (!free(x, z, 3) || wet(x, z)) continue;
      const g = on.stand(x, z, i);
      if (i % 3 === 0) stamp(g, lanternPost);
      else stamp(g, i % 4 ? willow : bamboo, 0, 0, 0, 1.25);
      keep(x, z, 2.4);
    }
    keep(w.x, w.z, w.w - 8);
    rim(world, route, w, 2.1, (a, long) => {
      box(a, 0xd8d2c4, 0, .28, 0, long, 1.3, .42);
      box(a, red, 0, 1.22, 0, long, .16, .24);
      box(a, 0xf3efe6, -long / 2, .6, 0, .5, 1.7, .56);
      gem(a, gold, -long / 2, 1.6, 0, .3);
    });
  }

  // The snail. A panda beats time on a drum inside turns one and two.
  const centre = map.spot(-150, 58);
  keep(centre.x, centre.z, 15);
  const p = on.stand(centre.x, centre.z, Math.atan2(centre.x - map.spot(40, 8).x, centre.z - map.spot(40, 8).z));
  p.add(panda());
  p.children.at(-1).position.y = 1.4;
  cyl(p, red, 0, 0, 0, 9, 5);
  for (let i = 0; i < 10; i++) {
    const t = i * tau / 10, x = centre.x + 21 * Math.cos(t), z = centre.z + 17 * Math.sin(t);
    if (free(x, z, 5)) stamp(on.stand(x, z), flowerBed, 0, 0, 0, i % 2 ? .8 : 1);
  }
  const t4 = map.spot(-82, 84);
  if (free(t4.x, t4.z, 8)) stamp(on.stand(t4.x, t4.z), flowerBed, 0, .1, 0, 1.5);

  // Pale, wide run-off with sweeping bands of colour.
  const swoosh = (u, d, tones) => {
    const v = u + .16 * Math.sin(d / 26);
    if (u < .05) return 0xe9ecee;
    if (v > .3 && v < .46) return tones[0];
    if (v > .54 && v < .66) return tones[1];
    if (v > .74 && v < .84 && Math.floor(d / 6) % 2) return tones[2];
    return Math.floor(d / 9) % 2 ? 0xc2c6ca : 0xbabfc4;
  };
  const edge = kit.verge + .15;
  const runoffs = [
    [km(-50, -13), km(-205, 66), -1, 33, [0x2f7fd0, red, white]],
    [km(-205, 80), km(-150, 138), -1, 27, [0x2f7fd0, red, white]],
    [km(-312, 520), km(-268, 583), -1, 30, [red, gold, white]],
    [km(868, -40), km(858, -104), -1, 32, [red, 0x2f7fd0, white]],
    [km(676, 128), km(596, 141), 1, 27, [jade, gold, white]],
    [km(170, 838), km(110, 803), -1, 25, [red, gold, white]],
  ].filter(([from, to]) => to > from);
  for (const [from, to, s, far, tones] of runoffs)
    on.apron(from, to, s * edge, s * far, (u, d) => swoosh(u, d, tones), { strips: 14, cell: 3 });

  // Lily-pad canopies over the stands round turns 13 and 14.
  function lilyStand(from, to, lane, start = 0) {
    on.along(from, to, lane, bay, (g, k, w) => {
      if (!free(g.position.x, g.position.z, 3)) return g.removeFromParent();
      stamp(g, lowBays[(k + start) % 3], 0, 0, 0, w, 1, 1);
      box(g, 0xd5dade, 0, 5, 12, bay * w, 9, 6);
      keep(g.position.x, g.position.z, 12);
      parasol(g, 0, k % 2 ? 23 : 19.6, k % 2 ? 9 : 14, k % 2 ? 9.6 : 8.6);
    });
  }
  lilyStand(km(816, 50), km(880, -72), -42);
  lilyStand(km(48, 866), km(178, 954), -36, 1);
  lilyStand(km(-318, 556), km(-292, 603), -38, 2);
  lilyStand(km(800, -60), km(716, 74), -40, 1);
  on.along(km(-90, -23), km(-198, 20), -46, bay, (g, k, w) => {
    stamp(g, lowBays[k % 3], 0, 0, 0, w, 1, 1);
    box(g, 0xd5dade, 0, 5, 12, bay * w, 9, 6);
    keep(g.position.x, g.position.z, 12);
  });

  // Friends in the sky and on the lawns.
  const loop = map.spot(140, 890);
  keep(loop.x, loop.z, 20);
  const dr = on.stand(loop.x, loop.z, .5);
  dr.add(dragon());
  hover(dr, 23);
  for (const [x, y, n] of [[108, 898, 1], [168, 884, 3], [128, 918, 2], [-60, 415, 4], [-215, 445, 2], [60, 420, 0], [560, 300, 3], [330, 270, 1], [520, 210, 2]]) {
    const q = map.spot(x, y);
    if (!free(q.x, q.z, 6)) continue;
    const g = on.stand(q.x, q.z);
    stamp(g, child);
    const sky = group(g);
    flight(sky, n, 5);
    moving(sky, "balloon");
    animate.push(t => sky.position.y = .8 * Math.sin(.93 * t + n));
  }
  const pg = spot(-30, 205, 13, .3) ?? spot(0, 190, 13, .3);
  if (pg) { stamp(pg, pagoda, 0, 0, 0, 1.15); box(pg, 0xc94331, 0, 16, 0, 9, 32, 9); }
  const small = spot(-215, 395, 12, .5);
  if (small) small.add(panda(false));
  const pd = spot(560, 250, 14, -.8);
  if (pd) { stamp(pd, pagoda, 0, 0, 0, .8); box(pd, 0xc94331, 0, 11, 0, 7, 22, 7); }

  for (const [x, y, name] of [[-250, 380, "LUCKY RIVER"], [355, 548, "DRAGON GATE"], [430, 620, "HAPPY RACING"], [700, 92, "LANTERN GATE"]])
    paifang(on.face(km(x, y), 1), sign, name);
  // Turn each gateway to straddle the road.
  for (const g of world.children.slice(-4)) g.rotation.y += Math.PI / 2;

  return finish();

  function finish() {
    // Lantern ropes over the straights, with their posts beyond the verge.
    for (const [x, y, n] of [[-120, 212, 4], [300, 638, 5], [262, 880, 5], [500, 516, 5], [636, 312, 4]]) {
      const from = km(x, y);
      for (let i = 0; i < n; i++) {
        const g = on.face(from + i * 22, 1);
        g.rotation.y += Math.PI / 2;
        for (const s of both) cyl(g, red, s * 16.6, 5.4, 0, .3, 12.8);
        lanternRope(g, 33, 11.4, 11, 1.1, 1.15);
      }
    }
    for (const [i, [x, y, side]] of [[-270, 430, -1], [-160, 420, 1], [240, 740, 1], [330, 760, -1], [470, 556, -1], [590, 372, -1], [700, 205, -1], [380, 500, 1]].entries()) {
      const g = on.face(km(x, y), side * 24);
      if (!open(g.position.x, g.position.z, 5)) { g.removeFromParent(); continue; }
      keep(g.position.x, g.position.z, 6);
      stall(g, sign, i);
    }
    // City blocks behind the trees all the way round, nearest first.
    for (let d = 0, i = 0; d < route.length; d += 21, i++) for (const s of both) {
      for (const [lane, r] of [[158 + 20 * Math.sin(i * 1.7 + s), 15], [222 + 22 * Math.cos(i), 16]]) {
        if ((i * 5 + lane | 0) % 3 === 0) continue;
        const q = on.place(d, s * lane);
        if (map.gap(q.x, q.z) < lane - 12 || !open(q.x, q.z, r)) continue;
        // Keep the infield open; the city stands outside the circuit.
        if (inside(q.x, q.z)) continue;
        keep(q.x, q.z, r + 3);
        const g = on.stand(q.x, q.z, Math.atan2(q.side.x, q.side.z) + (i % 2) * .2);
        stamp(g, towers[(i * 3 + (lane | 0)) % 4], 0, 0, 0, 1, .74 + .5 * ((i * 7) % 10) / 10, 1);
      }
    }
    for (const [i, [x, y]] of [[-330, -90], [-372, -20], [-346, -168], [-410, -110]].entries()) {
      const q = map.spot(x, y);
      stamp(on.stand(q.x, q.z, i), pudong[i], 0, 0, 0, .95);
    }

    for (let d = 30, i = 0; d < route.length; d += 47, i++) {
      const g = on.face(d, (i % 2 ? 1 : -1) * 23.4);
      if (!open(g.position.x, g.position.z, 3.6)) { g.removeFromParent(); continue; }
      keep(g.position.x, g.position.z, 3.6);
      stamp(g, i % 6 === 4 ? tent : picnics[i % 3]);
    }
    // Plane trees and willows in clean rows, flower beds between.
    for (let d = 6, i = 0; d < route.length; d += 11, i++) for (const s of both) {
      const q = on.place(d, s * (25.5 + 2 * (i % 2)));
      const bend = kit.corners.some(c => d > c.start - 30 && d < c.end + 8 && s === c.side && c.radius < 90);
      if (!bend && open(q.x, q.z, 4.2) && clear(d, s * 20, 4)) {
        const g = on.stand(q.x, q.z, i);
        if (i % 9 === 4) stamp(g, flowerBed, 0, 0, 0, .85);
        else if (i % 9 === 7) stamp(g, bamboo, 0, 0, 0, 1.1);
        else if (i % 4 === 1) stamp(g, willow, 0, 0, 0, 1.1);
        else stamp(g, i % 5 === 2 ? blossom[(i >> 2) % 2] : broadleaf[i % 3], 0, 0, 0, 1.15);
        keep(q.x, q.z, 3.6);
      }
      if (i % 2) continue;
      const t = on.place(d, s * (44 + 11 * Math.sin(i * 1.9 + s)));
      if (open(t.x, t.z, 5)) {
        const g = on.stand(t.x, t.z, i);
        if (i % 3) stamp(g, i % 7 === 3 ? blossom[0] : broadleaf[i % 3], 0, 0, 0, 1.5);
        else stamp(g, bamboo, 0, 0, 0, 1.7);
        keep(t.x, t.z, 4.4);
      }
    }
    trackside();
    kit.finish();
  }

  function inside(x, z) {
    let odd = false;
    for (let d = 0, a = route.point(0); d < route.length; d += 12) {
      const b = route.point(d + 12);
      if ((a.z > z) !== (b.z > z) && x < a.x + (z - a.z) * (b.x - a.x) / (b.z - a.z)) odd = !odd;
      a = b;
    }
    return odd;
  }

  function trackside() {
    kit.kerbs([red, white]);
    verge({ kit, map, route, on, sign, runoffs, tones: [red, 0x2768b4, 0x23856a, 0xd9822b], grass: [0x7fae52, 0x8fbd5e],
      texts: ["PAINT CUP", "PEANUT POWER", "LUCKY LANTERN", "PANDA CLUB", "NOODLE TIME", "SPLAT!"] });
    kit.grid({ text: "GRAND PRIX", tone: red });
    for (const c of kit.corners) {
      if (c.radius > 60) continue;
      kit.boards(c.start, -c.side, red);
      kit.marshal(c.d, -c.side, gold);
    }
    for (let i = 0, d = 26; d < route.length; d += 131, i++) {
      const s = i % 2 ? 1 : -1;
      if (runoffs.some(([a, b, side]) => side === s && d > a - 6 && d < b + 6) || route.cuts.some(c => d > c.start - 20 && d < c.end + 20)) continue;
      const row = at(d, s * 14.2);
      if (s < 0) row.rotation.y += Math.PI;
      spectators(row, i, bead);
    }
  }
}
