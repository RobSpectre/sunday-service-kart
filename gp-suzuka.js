// The figure of eight beside a seaside fun park. Cherry blossom, tea fields
// and festival stalls line the climb to the bridge and the fast way home.
import { spectators } from "./scenery.js";
import { bead, place } from "./gp-kit.js";
import { rim } from "./gp-forms.js";
import { site, group, box, cyl, beam, luminous, spruces, beech, beeches, cherry, cherries, gardenPine, bamboo, shrub, azalea, stand, fans, flag, parasol, ridges, cutGates,
  prop, pick, chance, both, tau, red, blue, white, gold, mint, pink, violet, orange, ink } from "./gp-craft.js";
import { wheel, coaster, carousel, teacups, dropTower, swingShip, torii, pagoda, teaHouse, carp, stall, lanternString, teaRows,
  clockTower, garage, delta, tyreArch, petals } from "./gp-sakura.js";

const round = (a, c, x, y, z, r, h = r, d = r) => place(a, c, bead, x, y, z, r, h, d);
const shades = [red, white, pink, gold, 0x74c8f2, violet, orange, mint];

// Sails on the bay below Spoon, behind a low sea wall that stops a kart.
function boats(world, route) {
  for (const water of route.waters()) rim(world, route, water, 2.2, (a, long, i) => {
    box(a, 0xefe6d2, 0, .15, 0, long, 1.5, .4);
    box(a, i % 2 ? blue : white, 0, .96, 0, long, .16, .56);
  }, 6);
  for (const { x, z, w, level } of route.waters()) for (let i = 0; i < 7; i++) {
    const t = i * 2.4, r = w * .66 * Math.sqrt((i + .5) / 7), a = group(world, x + r * Math.cos(t), level, z + r * Math.sin(t));
    a.userData.slope = [0, 0];
    a.rotation.y = i * 1.3;
    box(a, pick([white, red, blue], i), 0, .5, 0, 2.2, 1.5, 7);
    box(a, 0xc98a55, 0, 1.3, 0, 1.8, .2, 6);
    beam(a, white, 0, 1, -.6, 0, 10.4, -.6, .18);
    for (const [k, d] of [5.4, 4.2, 3, 1.8, .7].entries()) box(a, pick([white, 0xff9dbd, 0xffd27a, 0x9cc7ff], i), 0, 2.4 + k * 1.6, -.4 + d / 2, .1, 1.6, d);
  }
}

// Paint, parapets and boards for the bridge, seen from both of its roads.
function crossover(world, route, kit, sign, at) {
  const { deck, frame } = route, metres = m => kit.native ? m - 6.16 : m;
  const from = deck.center - deck.half - 10, to = deck.center + deck.half + 10;
  const panels = kit.bands([red, white], 4);
  for (const s of both) {
    const o = metres(15.25) * s, i = metres(14.75) * s, up = metres(14.7) * s;
    kit.sweep(from, to, [[o, -1.4, panels], [o, .95, white], [i, .95, white], [i, -.05]], { step: 2, level: true });
    kit.sweep(from, to, [[i, 1.5, blue], [i, 1.64, blue], [metres(14.86) * s, 1.64, blue], [metres(14.86) * s, 1.5]], { step: 4, level: true });
    kit.sweep(from, to, [[up, .05, blue], [metres(14.42) * s, .05]], { step: 3, level: true });
    const { pos, yaw, side } = frame(deck.center), a = group(world, pos.x + side.x * s * 15.4, pos.y, pos.z + side.z * s * 15.4);
    a.rotation.y = yaw + s * -Math.PI / 2 + Math.PI;
    box(a, s > 0 ? 0xc42a34 : 0x1f5fae, 0, .8, .1, 21, 3.5, .3);
    // The road above looks at the back of the board, over the parapet.
    sign(a, s > 0 ? "SEA THIS WAY" : "FUN PARK", 0, 1.72, .28, 12, 1.2, s > 0 ? "#1f5fae" : "#c42a60", Math.PI);
    sign(a, s > 0 ? "OVER AND UNDER" : "CROSSOVER", 0, .8, -.1, 20, 3, s > 0 ? "#c42a34" : "#1f5fae");
    for (let k = -4; k <= 4; k++) {
      const p = group(a, k * 5, 0, .9);
      cyl(p, white, 0, 2.6, 0, .08, 4.2);
      box(p, pick([red, white, blue, pink, gold], k + 9), .7, 4.2, 0, 1.4, .9, .06);
    }
  }
  // Lamps and painted walls lead through the short tunnel.
  for (const s of both) {
    kit.sweep(deck.under - 25, deck.under + 25, [[metres(17.6) * s, -.4, 0xd7dbe2], [metres(17.6) * s, 1.4, d => Math.floor(d / 3) % 2 ? red : white], [metres(17.6) * s, 2.2, 0xd7dbe2], [metres(17.6) * s, 5.2]], { step: 3, level: true });
    for (let k = -2; k <= 2; k++) luminous(box(at(deck.under + k * 7, metres(17.4) * s), 0xfff0b8, 0, 4.4, 0, .16, .3, 3.4));
  }
}

export function suzukaWorld({ world, route, at, sign, clear, kit }) {
  const { lap } = route, { animate } = kit, land = site({ world, route, at, clear, kit });
  const { bays, plot, runoff } = land, line = route.length;
  const spot = (d, lane, r, build, turn) => {
    const a = plot(lap(d), lane, r, turn);
    if (a) build(a);
    return a;
  };
  const house = (d, lane, r, build, turn) => spot(d, lane, r, a => build(land.level(a, r)), turn);
  const ride = (d, lane, r, back, build) => spot(d, lane, r, a => build(land.face(land.level(a, r), lap(d), back)));
  const seats = (from, to, s, lane, options) =>
    bays(lap(from), lap(to), s, lane, 17, (options.rows ?? 9) * 1.25 + 2, (a, w, i) => stand(a, { ...options, w, seed: i + from }));
  // Grass terraces, each row in the shade of its own parasols.
  const bank = (from, to, s, lane, rows, seed) => bays(lap(from), lap(to), s, lane, 12, rows * 2.2, (a, w, i) => {
    for (let j = 0; j < rows; j++) {
      box(a, j % 2 ? 0x67a046 : 0x7ab353, 0, j * .85 - .5, rows * 1.1 + j * 1.1, w, 1.1, (rows - j) * 2.2);
      fans(a, 0, j * .85 + .05, j * 2.2 + .6, seed + i + j, w / 9.4);
      for (let k = 0; k < 2; k++) if (chance(seed + i * 5 + j * 3 + k) > .35)
        parasol(a, w * (k - .5) * .5 + 1.5 * chance(i + j + k), j * .85, j * 2.2 + 1.3, 1.25, pick(shades, i * 3 + j + k * 5));
    }
  });

  // Pit straight, with the fun park over the shoulder of the grandstand.
  const tints = [red, 0xf2f4f6, blue];
  bays(line - 300, line - 6, -1, 17, 17, 21, (a, w, i) => stand(a, { w, rows: 15, tint: pick(tints, i), roof: 4, roofTint: 0xf2f4f6, seed: i }));
  bays(14, 84, -1, 17, 17, 21, (a, w, i) => stand(a, { w, rows: 15, tint: pick(tints, i + 1), roof: 4, roofTint: 0xf2f4f6, seed: i + 30 }));
  bays(line - 240, line - 6, 1, 23, 14, 15, (a, w, i) => garage(a, i, w));
  bays(8, 130, 1, 23, 14, 15, (a, w, i) => garage(a, i + 17, w));
  house(165, 34, 8, a => delta(a, sign));
  for (const [a, b] of [[line - 240, line - 4], [6, 130]]) {
    kit.wall(a, b, 1, { lane: 14.2, tall: 1.05, color: white, cap: blue });
    kit.paint(a, b, 15, 22.4, 0x6f7680, -.05, 4);
  }
  kit.grid({ text: "CHERRY BLOSSOM GRAND PRIX", color: "#c42a60", tone: pink });
  ride(196, -72, 50, 170, a => coaster(a, sign, animate));
  ride(118, -34, 11, 60, a => carousel(a, animate));
  ride(300, -32, 10, 60, a => teacups(a, animate));
  ride(5330, -62, 34, 170, a => wheel(a, sign, animate));
  ride(5440, -40, 6, 90, a => dropTower(a, sign, animate));
  ride(5490, -34, 9, 60, a => swingShip(a, animate));
  boats(world, route);

  // First curves, then terraces on alternate sides through the S.
  runoff(lap(410), lap(560), -1, [0x3a9a63, white, 0x3a9a63, white], 13);
  kit.gravel(lap(560), lap(720), -1, 9.4, 14);
  seats(400, 540, -1, 21, { rows: 9, tint: blue, roof: 3 });
  bank(570, 720, -1, 21, 6, 3);
  for (const [a, b, s, r, seed] of [[830, 925, 1, 6, 1], [950, 1055, -1, 7, 5], [1085, 1185, 1, 6, 2], [1215, 1395, -1, 7, 7]]) {
    kit.gravel(lap(a), lap(b), s, 9.2, 15);
    bank(a, b, s, 17.5, r, seed);
  }
  for (const [i, [d, lane]] of [[770, -26], [790, -40], [1075, -30], [1200, 28], [1220, 44]].entries())
    spot(d, lane, 5, a => stall(a, i, sign));

  // The long left under the great tyre, blossom on the hill and a shrine in the trees.
  tyreArch(at(lap(1545)), sign);
  kit.gravel(lap(1580), lap(1780), 1, 9.4, 18);
  bank(1440, 1520, 1, 20, 5, 9);
  house(1690, -52, 12, a => pagoda(a, 3), .2);
  spot(1660, -26, 7, a => torii(a, 1.05), .3);
  bank(1790, 1900, 1, 21, 6, 11);

  // Degner, bamboo and the bridge.
  kit.gravel(lap(2060), lap(2170), -1, 9.4, 19);
  kit.gravel(lap(2205), lap(2290), -1, 9.4, 17);
  crossover(world, route, kit, sign, at);
  house(2480, -34, 11, a => teaHouse(a, 1));
  spot(2425, 27, 6, a => torii(a, .9));

  // The hairpin is a natural theatre.
  bank(2590, 2690, 1, 19, 9, 13);
  bank(2700, 2810, 1, 19, 9, 17);
  runoff(lap(2620), lap(2720), 1, [red, white, blue, white], 13);
  for (const [i, [d, lane]] of [[2560, -25], [2790, -26], [2860, 26], [2885, 27]].entries()) spot(d, lane, 5, a => stall(a, i + 2, sign));
  house(3300, -36, 11, a => teaHouse(a, 2));

  // Spoon: low grass, open sky and a row of carp above the fence.
  kit.gravel(lap(3540), lap(3700), 1, 9.4, 21);
  kit.gravel(lap(3730), lap(3900), 1, 9.4, 21);
  bank(3590, 3660, 1, 25, 4, 21);
  for (let i = 0; i < 5; i++) spot(3740 + i * 32, 27, 2.6, a => carp(a, animate, i), .9);
  spot(3500, -26, 2.6, a => carp(a, animate, 6), -.6);

  // Blossom avenue, then flat out over the bridge.
  for (const [i, d] of [3985, 4110, 4235, 4360, 4485].entries()) lanternString(at(lap(d)), 8.2, 9.4, i);
  kit.gravel(lap(4770), lap(4960), 1, 9.4, 22);
  seats(4840, 4960, 1, 27, { rows: 8, tint: red });

  // The chicane under the clock.
  seats(5020, 5140, -1, 18, { rows: 10, tint: blue, roof: 3.4 });
  runoff(lap(5130), lap(5195), -1, [blue, white, blue, white], 12.4);
  house(5215, 25, 6, a => land.face(clockTower(a, sign) ?? a, lap(5215), 80));
  seats(5250, 5330, 1, 19, { rows: 8, tint: red, roof: 3 });
  for (const [i, [d, lane]] of [[5000, 26], [5040, 27], [5225, -26], [5250, -28], [5560, -26]].entries()) spot(d, lane, 5, a => stall(a, i + 1, sign));
  seats(5395, 5530, -1, 15.5, { rows: 5, tint: pink });

  // Trackside furniture.
  const blues = d => [[lap(5100), lap(5280)], [lap(840), lap(1420)], [lap(2620), lap(2780)]].some(([a, b]) => d > a && d < b);
  kit.kerbs([red, white], blues);
  for (const c of kit.corners) if (blues(c.d)) for (const s of [c.side, -c.side]) for (const [a, b] of land.open(c.start - 6, c.end + 10, s)) kit.kerb(a, b, s, [blue, white]);
  kit.footbridge(lap(3180), "TEA TIME", { color: "#2f7a4c", tone: 0x8fd8a4 });
  kit.footbridge(lap(1960), "PAINT CUP", { color: "#1f5fae", tone: red });
  for (const s of both) land.armco(s);
  for (const d of [430, 700, 1010, 1320, 1600, 2090, 2230, 2660, 3040, 3600, 3860, 4790, 5150, 5420]) kit.marshal(lap(d), chance(d) > .5 ? 1 : -1);
  for (const [i, d] of [30, 170, 340, 760, 880, 1180, 1420, 1700, 1980, 2440, 2560, 2900, 3150, 3480, 3950, 4300, 4560, 5010, 5320, 5600].entries()) {
    const s = i % 2 ? 1 : -1, row = at(lap(d), s * 14.7);
    if (s < 0) row.rotation.y += Math.PI;
    spectators(row, i, round);
  }
  for (let i = 0; i < 30; i++) {
    const d = (i + .5) * line / 30;
    if (Math.abs(d - route.deck.center) < 60) continue;
    for (const s of both) flag(at(d, s * 14.2), 0, 0, 0, 6, pick([[white, red, white], [pink, white], [blue, white], [red, gold]], i + s), Math.PI / 2);
  }
  for (const [i, d] of [60, 620, 1340, 1500, 1640, 2500, 3990, 4170, 4300, 4430, 5480].entries()) petals(at(lap(d), (i % 2 ? 1 : -1) * 15), animate, i, 5);
  kit.helicopter(lap(1250), -80, 46, 42, red);
  kit.balloon(lap(900), 80, 26, [pink, white, 0xffd2de], 1.5);
  kit.balloon(lap(3420), 70, 24, [0x74c8f2, white], 1.4);
  kit.balloon(lap(4620), -80, 22, [red, white], 1.4);

  // Blossom by the park and along the back straight, bamboo at Degner,
  // and tea on every open slope.
  const between = (d, a, b) => d > lap(a) && d < lap(b);
  const inner = (d, s) => kit.corners.some(c => c.side === s && d > c.start - 14 && d < c.end + 14);
  const tea = p => (between(p.d, 2840, 3560) || between(p.d, 3930, 4560)) && p.gap > 24;
  const pinkness = d => between(d, 1960, 2560) ? .1 : between(d, 3560, 3900) ? .12 : between(d, 3920, 4600) ? .85 : between(d, 2600, 3560) ? .3 : .55;
  const wet = ({ x, z }) => route.waters().some(w => Math.hypot(w.x - x, w.z - z) < w.w + 8 && route.height(x, z) < w.level + .8);
  land.scatter(20, 27, 78, p => {
    if (wet(p) || !tea(p) || land.inView(p.d, p.s, p.gap) || !land.free(p.x, p.z, 9)) return;
    land.claim(p.x, p.z, 8.5);
    teaRows(land.spot(p.x, p.z, true), 18, 6, p.n);
  });
  land.scatter(9.6, 16.8, 36, p => {
    const low = inner(p.d, p.s) && p.gap < 28;
    if (wet(p) || (between(p.d, 3560, 3880) && p.s > 0 && p.q > .06) || land.inView(p.d, p.s, p.gap) || !land.free(p.x, p.z, low ? 1 : 2.6)) return;
    const a = land.spot(p.x, p.z), size = .85 + .4 * p.r;
    if (low) {
      if (p.q > .45) (p.n % 3 ? azalea : shrub)(a, 0, 0, 0, 1 + p.r, p.n, p.n % 2 ? 0xffffff : 0xffe3ee);
    } else if (p.q < pinkness(p.d)) {
      (p.gap < 38 ? cherry : cherries)(a, 0, 0, 0, size * 1.15, p.n);
      const patch = p.gap < 27 && land.spot(p.x, p.z, true);
      if (patch && Math.hypot(...patch.userData.slope) < .22) {
        cyl(patch, p.n % 2 ? 0xffc4d6 : 0xffb0c8, 0, .17, 0, 3.4 * size, .06);
      }
    } else if (between(p.d, 1960, 2600)) bamboo(a, 0, 0, 0, size, p.n);
    else if (p.r > .62) gardenPine(a, 0, 0, 0, size * 1.1, p.n);
    else beech(a, 0, 0, 0, size * .82, p.n);
  });
  land.scatter(14, 36, 80, p => {
    if ((between(p.d, 3560, 3900) && p.s > 0) || wet(p) || land.inView(p.d, p.s, p.gap) || !land.free(p.x, p.z, 5)) return;
    const a = land.spot(p.x, p.z);
    if (p.q < pinkness(p.d) * .4) cherries(a, 0, 0, 0, 1.3, p.n);
    else (p.r > .35 ? beeches : spruces)(a, 0, -.4, 0, .9 + .3 * p.q, p.n);
  });
  land.scatter(5, 14.8, 17.4, p => {
    if (p.r < .5 && !land.paved(p.d, p.s, p.gap) && land.free(p.x, p.z, .5))
      (p.n % 2 ? azalea : shrub)(land.spot(p.x, p.z), 0, 0, 0, .5 + .4 * p.q, p.n);
  });
  cutGates(route, at, sign, 0xe2472f, "#9c2f4a", (a, half, k) => lanternString(a, half, 7, k));
  const { f } = route.frame(lap(200)), sea = Math.atan2(f.z, f.x) / tau;
  ridges(world, route, [[95, 30, 0x86b58a, 0x47814a, 5, 0, sea + .12, sea + .88], [170, 62, 0xb4d2e6, 0x5f8fb8, 3, 2, sea + .11, sea + .89]]);
  kit.finish();
}
