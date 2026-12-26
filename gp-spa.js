// The long lap through the Ardennes: a hairpin beside an old hotel, a stream
// at the foot of the hill, deep woods and a stone village on the way home.
import * as T from "three";
import { surface } from "./detail.js";
import { spectators } from "./scenery.js";
import { bead, place } from "./gp-kit.js";
import { site, group, box, cyl, spruce, spruces, beech, beeches, shrub, rock, stand, fans, flag, parasol, ridges, cutGates, ball, beam, pick, chance, both,
  red, gold, ink, white, blue, mint } from "./gp-craft.js";
import { cottage, church, hotel, pitBay, oldPit, waffleStand, chipStand, chalet, cows, camp, van, floating, busStop, streamBridge, timing } from "./gp-ardennes.js";

const belgium = [ink, gold, red];
const round = (a, c, x, y, z, r, h = r, d = r) => place(a, c, bead, x, y, z, r, h, d);

// The stream meanders out of the woods, under the road and away again.
function stream(world, route, land, d) {
  const { pos, side, f } = route.frame(d), xyz = [], uv = [], index = [];
  const track = u => {
    const bend = 7 * Math.sin(u / 19) * Math.min(1, Math.abs(u) / 30);
    return [pos.x + side.x * u + f.x * bend, pos.z + side.z * u + f.z * bend];
  };
  for (const s of both) {
    const bank = route.frame(d, s * 10.3).pos, level = bank.y;
    for (let i = 0; i <= 40; i++) {
      const u = s * (land.shift + 10.3 + i * 2.6), [x, z] = track(u), wide = 2.5 + .7 * Math.sin(i * .8);
      const y = route.height(x, z) + .02;
      if (y > level + 3.4) break;
      for (const e of both) {
        xyz.push(x + f.x * wide * e, y, z + f.z * wide * e);
        uv.push((x + f.x * wide * e) / 9, (z + f.z * wide * e) / 14);
      }
      if (i) {
        const k = xyz.length / 3;
        index.push(k - 4, k - 3, k - 2, k - 3, k - 1, k - 2);
      }
      if (i % 5 === 2) land.claim(x, z, 6);
      if (i > 3) for (const e of both) if (chance(i * 7 + e + s) > .3) {
        const v = wide + .5 + .5 * chance(i + e), a = group(world, x + f.x * v * e, y - .15, z + f.z * v * e);
        a.userData.slope = [0, 0];
        rock(a, 0, 0, 0, .7 + .7 * chance(i * 3 + e), i, pick([0xffffff, 0xd8dccf, 0xc3b9a7], i));
      }
    }
  }
  const g = new T.BufferGeometry();
  g.setAttribute("position", new T.Float32BufferAttribute(xyz, 3));
  g.setAttribute("uv", new T.Float32BufferAttribute(uv, 2));
  g.setIndex(index);
  g.computeVertexNormals();
  world.add(new T.Mesh(g, new T.MeshBasicMaterial({ map: surface("water"), color: 0x7fc4cf, side: T.DoubleSide })));
}

export function spaWorld({ world, route, at, sign, clear, kit }) {
  const { lap } = route, { animate } = kit, land = site({ world, route, at, clear, kit });
  const { bays, plot, runoff } = land;
  const spot = (d, lane, r, build, turn) => {
    const a = plot(lap(d), lane, r, turn);
    if (a) build(a);
  };
  const house = (d, lane, r, build, turn) => spot(d, lane, r, a => build(land.level(a, r)), turn);
  const seats = (from, to, s, lane, options) =>
    bays(lap(from), lap(to), s, lane, 17, (options.rows ?? 9) * 1.25 + 2, (a, w, i) => stand(a, { ...options, w, seed: i + from }));

  // Pits and grandstands face each other across the start straight.
  const line = route.length;
  bays(line - 205, line - 6, 1, 23, 16, 15, (a, w, i) => pitBay(a, i, w));
  bays(8, 110, 1, 23, 16, 15, (a, w, i) => pitBay(a, i + 13, w));
  house(150, 34, 7, a => timing(a, sign));
  kit.wall(line - 205, line - 4, 1, { lane: 13.6, tall: 1.05, color: white, cap: red });
  kit.wall(6, 105, 1, { lane: 13.6, tall: 1.05, color: white, cap: red });
  kit.paint(line - 205, line - 1, 14.4, 22.4, 0x6a707c, -.05, 4);
  kit.paint(1, 110, 14.4, 22.4, 0x6a707c, -.05, 4);
  bays(line - 190, line - 12, -1, 17, 17, 16, (a, w, i) => stand(a, { w, rows: 11, tint: i % 2 ? red : gold, roof: 3.4, roofTint: 0xf2f4f6, seed: i }));
  bays(14, 120, -1, 17, 17, 16, (a, w, i) => stand(a, { w, rows: 11, tint: i % 2 ? red : gold, roof: 3.4, roofTint: 0xf2f4f6, seed: i + 20 }));
  kit.grid({ text: "ARDENNES GRAND PRIX", color: "#1f2435", tone: gold });

  // La Source, then downhill past the old pits.
  house(236, -37, 18, a => hotel(a, sign), .15);
  runoff(lap(150), lap(300), -1, [red, 0xf7f3e8, red, 0xf7f3e8], 13);
  seats(330, 560, -1, 16, { rows: 8, tint: red, roof: 3 });
  bays(lap(350), lap(640), 1, 17.5, 11.6, 9, (a, w, i) => oldPit(a, i, sign));
  spot(700, 22, 6, a => waffleStand(a, sign));
  spot(735, -22, 6, a => chipStand(a, sign));

  // Eau Rouge and Raidillon.
  const brook = lap(866);
  stream(world, route, land, brook);
  streamBridge(at(brook), 9.7);
  const flagBands = [gold, red, ink, gold, red, ink, gold, red];
  runoff(lap(905), lap(1150), -1, flagBands, 20);
  runoff(lap(890), lap(985), 1, flagBands.slice(0, 5), 14);
  runoff(lap(1085), lap(1260), 1, flagBands.slice(0, 6), 16);
  seats(975, 1130, -1, 27, { rows: 13, tint: gold, roof: 4, roofTint: 0x2a303c, base: 0x4a505c, seed: 9 });
  seats(1150, 1235, -1, 17, { rows: 8, tint: red });
  seats(930, 1010, 1, 19, { rows: 7, tint: red });

  // Kemmel: clearings between the trees.
  spot(1330, 24, 6, a => waffleStand(a, sign));
  spot(1510, -33, 15, a => camp(a, 2, 28, 16));
  house(1560, 28, 10, a => chalet(a, 0));
  spot(1760, 30, 15, a => camp(a, 5, 26, 14));
  house(1960, -30, 10, a => chalet(a, 1));

  // Les Combes and the ski-lodge hillside.
  runoff(lap(2160), lap(2330), -1, [0x3f7fd2, white, 0x3f7fd2, white, 0x3f7fd2], 17);
  runoff(lap(2310), lap(2440), 1, [red, white, red, white], 13);
  seats(2195, 2330, -1, 22, { rows: 9, tint: blue, roof: 3.4 });
  for (const [d, lane, i] of [[2400, -34, 2], [2440, -58, 0], [2560, -30, 1], [2600, -54, 2]])
    house(d, lane, 9, a => chalet(a, i), .2);
  spot(2690, -30, 11, a => cows(a, 3, 5));
  spot(2740, 34, 12, a => cows(a, 7, 4));

  // The downhill loop: a bank of parasols watches from the outside.
  kit.gravel(lap(2850), lap(3030), -1, 9.4, 19);
  const bank = (from, to, s, lane, rows, seed) => bays(lap(from), lap(to), s, lane, 12, rows * 2.2, (a, w, i) => {
    for (let j = 0; j < rows; j++) {
      box(a, j % 2 ? 0x5d8a3c : 0x6d9a45, 0, j * .8 - .5, j * 2.2 + rows * 1.1 - j * 1.1, w, 1 + .1, (rows - j) * 2.2);
      fans(a, 0, j * .8 + .04, j * 2.2 + .6, seed + i + j, w / 9.4);
      if ((i + j) % 2) parasol(a, w * (chance(i * 5 + j) - .5) * .7, j * .8, j * 2.2 + 1.3, 1.15, pick([red, gold, white, blue, mint], i + j));
    }
  });
  bank(2790, 3040, -1, 21, 6, 1);
  spot(3110, -32, 14, a => camp(a, 11, 26, 15));
  runoff(lap(3110), lap(3235), 1, [red, white, red, white], 13);
  house(3330, -30, 10, a => chalet(a, 2));

  // Pouhon: the whole hillside has come to camp.
  runoff(lap(3560), lap(4030), 1, [0x3f7fd2, white, red, 0x3f7fd2, white, red, 0x3f7fd2], 20);
  bank(3600, 3790, 1, 23, 7, 4);
  bank(3830, 4010, 1, 23, 7, 8);
  for (const [d, lane] of [[3580, 60], [3660, 64], [3745, 62], [3830, 64], [3910, 62], [3990, 58], [4070, 38]])
    spot(d, lane, 14, a => camp(a, d, 27, 15));
  spot(4110, 26, 6, a => chipStand(a, sign));
  spot(3700, -36, 12, a => cows(a, 21, 5));

  // Fagnes, then the village at Stavelot.
  kit.gravel(lap(4270), lap(4400), -1);
  kit.gravel(lap(4440), lap(4590), 1);
  kit.gravel(lap(4730), lap(4870), -1);
  runoff(lap(4930), lap(5130), -1, [red, white, red, white], 13);
  house(4965, -46, 15, a => church(a), .1);
  for (const [d, lane, i] of [[4700, -28, 0], [4745, -44, 1], [4800, -33, 2], [4855, -36, 3], [4900, -31, 4], [4850, -58, 5], [4920, -56, 6],
    [5030, -34, 7], [5075, -31, 1], [5060, -55, 2], [5120, -33, 5], [5165, -29, 3], [5010, -70, 6], [5180, 27, 0], [5225, 28, 4], [4640, -27, 7]])
    house(d, lane, 6.6, a => cottage(a, i), .12 * Math.sin(i));
  spot(5300, -30, 12, a => cows(a, 33, 5));
  spot(4600, 32, 12, a => cows(a, 41, 5));

  // Blanchimont is flat out between tall trees.
  kit.gravel(lap(5640), lap(5860), 1, 9.4, 21);
  kit.gravel(lap(5970), lap(6140), 1, 9.4, 21);
  house(5500, -28, 10, a => chalet(a, 1));
  spot(6230, 34, 15, a => camp(a, 15, 28, 15));

  // Home through the bus stop.
  spot(6560, -27, 13, a => busStop(a, sign));
  seats(6440, 6540, -1, 19, { rows: 8, tint: gold, roof: 3 });
  seats(6650, 6760, 1, 19, { rows: 9, tint: red, roof: 3 });
  runoff(lap(6540), lap(6650), -1, [gold, ink, gold, ink], 12.4);
  spot(6420, 26, 6, a => waffleStand(a, sign));
  house(6500, 62, 9, a => chalet(a, 2));

  // Balloons lift off from every clearing.
  for (const [i, [d, lane, high, size]] of [[60, -58, 24, .95], [420, 64, 16, 1.1], [1010, 60, 22, 1.2], [1480, -62, 12, 1], [2120, 58, 14, 1.15],
    [2820, 52, 18, 1], [3480, -56, 20, 1.2], [3880, 96, 12, 1.3], [4660, 60, 16, 1], [5140, -92, 14, 1.2], [6060, -60, 18, 1], [6700, -52, 14, 1.1]].entries()) {
    const a = at(lap(d), lane);
    delete a.userData.slope;
    floating(a, i, high, size, animate);
  }
  kit.helicopter(lap(300), -70, 44, 40, red);

  // Trackside furniture.
  kit.kerbs([red, white]);
  kit.footbridge(lap(1255), "PEANUT POWER", { color: "#b3222d", tone: gold });
  kit.footbridge(lap(3270), "PAINT CUP", { color: "#1d5a94", tone: red });
  kit.footbridge(lap(5420), "WAFFLE KINGS", { color: "#8b4a1f", tone: gold });
  for (const s of both) land.armco(s);
  for (const d of [205, 940, 1120, 2250, 2890, 3650, 4330, 4790, 5010, 5700, 6590]) kit.marshal(lap(d), chance(d) > .5 ? 1 : -1);
  for (const [i, d] of [40, 180, 300, 820, 1200, 1620, 2100, 2380, 2620, 2960, 3180, 3420, 4060, 4500, 4960, 5240, 5600, 6180, 6480, 6780].entries()) {
    const s = i % 2 ? 1 : -1, row = at(lap(d), s * 14.7);
    if (s < 0) row.rotation.y += Math.PI;
    spectators(row, i, round);
  }
  for (let i = 0; i < 26; i++) {
    const d = (i + .5) * route.length / 26;
    for (const s of both) flag(at(d, s * 14.2), 0, 0, 0, 6, pick([belgium, belgium, [red, white], [gold, ink]], i + s), Math.PI / 2);
  }

  cutGates(route, at, sign, 0x7a4a2c, "#2f5d3a", (a, half, k) => {
    for (const s of both) cyl(a, 0x7a4a2c, s * half, 3.2, 0, .2, 7);
    for (let i = 0; i < 12; i++) {
      const p = t => { const u = t / 6 - 1; return [u * half, 6.4 - 1.3 * (1 - u * u), 0]; };
      beam(a, white, ...p(i), ...p(i + 1), .07);
      box(a, pick(belgium, i + k), p(i + .5)[0], p(i + .5)[1] - .4, 0, .7, .8, .05);
    }
  });

  // Meadows stay open. Everywhere else the woods come down to the fence.
  const open = [[2640, 2780, -1, 62], [2700, 2790, 1, 60], [3640, 3760, -1, 60], [4560, 4650, 1, 58], [5250, 5350, -1, 58], [3300, 3560, 1, 46]]
    .map(([a, b, s, reach]) => [lap(a), lap(b), s, reach]);
  const inner = (d, s) => kit.corners.some(c => c.side === s && d > c.start - 14 && d < c.end + 14);
  const meadow = (d, s, gap) => open.some(o => o[2] === s && d > o[0] && d < o[1] && gap < o[3]);
  const grove = p => Math.sin(p.x / 71) + Math.sin(p.z / 53 + 1) + Math.sin((p.x + p.z) / 118) > .55;
  land.scatter(9.8, 16.5, 36, p => {
    if (inner(p.d, p.s) && p.gap < 27) {
      if (p.r > .5 && land.free(p.x, p.z, 1)) shrub(land.spot(p.x, p.z), 0, 0, 0, 1 + p.q, p.n, 0xbfe0c0);
      return;
    }
    if (meadow(p.d, p.s, p.gap) || land.inView(p.d, p.s, p.gap) || !land.free(p.x, p.z, 2.4) || p.q > .93) return;
    const a = land.spot(p.x, p.z), size = .82 + .55 * p.r;
    (grove(p) ? beech : spruce)(a, 0, 0, 0, size, p.n);
  });
  land.scatter(13.6, 36, 80, p => {
    if (meadow(p.d, p.s, p.gap) || land.inView(p.d, p.s, p.gap) || !land.free(p.x, p.z, 4.5)) return;
    const a = land.spot(p.x, p.z);
    (grove(p) && p.r > .25 ? beeches : spruces)(a, 0, -.4, 0, 1.02 + .4 * p.q, p.n);
  });
  land.scatter(5.2, 14.6, 17.5, p => {
    if (p.r < .55 && !land.paved(p.d, p.s, p.gap) && land.free(p.x, p.z, .5)) shrub(land.spot(p.x, p.z), 0, 0, 0, .55 + .5 * p.q, p.n, pick([0xffffff, 0xcfe8b8, 0xa9d0a8], p.n));
  });
  ridges(world, route, [[95, 34, 0x6f9c86, 0x24523a, 9, 0], [165, 58, 0x9dbdb8, 0x3d6b5c, 9, 2]]);
  kit.finish();
}
