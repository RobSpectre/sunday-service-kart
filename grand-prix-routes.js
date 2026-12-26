// Five Formula 1 circuits at a uniform scale. Corners, heights and landmarks
// are listed at the real circuit's lap distance in metres, then converted.
import * as T from "three";
import { traces } from "./grand-prix-traces.js";
import { monaco, spa, shanghai, suzuka, interlagos, isGrandPrix } from "./catalog.js";

export { monaco, spa, shanghai, suzuka, interlagos, isGrandPrix };

const L = "LEFT", R = "RIGHT";
// start: distance from the survey origin to the start line.
// corners: [apex, name, direction] in driving order. Named straights have no direction.
// heights: [distance, metres above sea level].
// cuts: [from, to, name]. marks: [distance, name, side], +1 on the driver's right.
// hills: [distance, lane, lift, radius] shape only the land beyond the verges.
// water: [distance, lane, radius, level] sinks a lake; sea follows one verge.
export const circuits = {
  [monaco]: {
    trace: "monaco", scale: 1.3, official: 3337, start: 2424, clockwise: true,
    corners: [
      [2424, "Boulevard Albert Ier"], [2645, "Sainte-Dévote", R], [2780, "Beau Rivage"],
      [3165, "Massenet", L], [3337, "Casino Square", R], [235, "Mirabeau", R],
      [368, "Grand Hotel Hairpin", L], [455, "Mirabeau Bas", R], [540, "Portier", R],
      [680, "Tunnel", R], [1192, "Nouvelle Chicane", L], [1228, "Chicane Exit", R], [1480, "Tabac", L],
      [1640, "Louis Chiron", L], [1810, "Piscine", R], [2030, "La Rascasse", R],
      [2110, "Antony Noghès", R],
    ],
    heights: [
      [2424, 7], [2560, 7.4], [2640, 8.5], [2700, 11.5], [2800, 22], [2900, 32], [3000, 38.5],
      [3100, 42], [3180, 43], [3260, 44], [20, 44], [70, 43], [130, 39], [200, 34.5], [250, 32],
      [300, 28.5], [340, 25], [380, 22], [430, 18.5], [480, 14.5], [540, 9.8], [620, 7.5], [700, 6.5],
      [900, 6], [1040, 5.6], [1120, 4.2], [1200, 2.8], [1300, 2.6], [1480, 3], [1700, 3], [2020, 3],
      [2080, 4.2], [2130, 5.6], [2210, 6.5], [2300, 7],
    ],
    marks: [
      [2470, "Pit Straight Grandstand", -1], [2646, "Sainte-Dévote Chapel", -1],
      [2860, "Beau Rivage Terraces", -1], [3110, "Hôtel de Paris", -1],
      [3322, "Casino de Monte-Carlo", 1], [8, "Casino Gardens", -1], [330, "Grand Hotel", 1],
      [600, "Larvotto Seafront", -1], [840, "The Tunnel", 1], [1080, "Harbour Lookout", -1],
      [1370, "Tabac Quay", 1], [1732, "Swimming Pool", 1], [1930, "Port Hercule Yachts", -1],
      [2060, "Rascasse", 1],
    ],
    cuts: [[1190, 1260, "Escape Road"], [2030, 2170, "Gasworks Lane"]],
    hills: [[2800, 190, 52, 230], [3100, -190, 60, 240], [2500, -210, 45, 220], [3330, -230, 66, 250],
      [260, -200, 40, 210]],
    sea: { side: -1, from: 575, to: 2075, level: 0, quay: 17 },
  },
  [spa]: {
    trace: "spa", scale: .82, official: 7004, start: 0, clockwise: true,
    corners: [
      [0, "Start Straight"], [228, "La Source", R], [560, "Descent to Eau Rouge"], [890, "Eau Rouge", L],
      [1015, "Raidillon", R], [1110, "Raidillon Crest", L], [1430, "Kemmel Straight"],
      [2262, "Les Combes", R], [2350, "Les Combes Exit", L], [2500, "Malmedy", R], [2880, "Bruxelles", R],
      [3165, "Speaker's Corner", L], [3660, "Pouhon", L], [3900, "Pouhon Exit", L], [4330, "Les Fagnes", R],
      [4490, "Fagnes Exit", L], [4790, "Stavelot", R], [5020, "Courbe Paul Frère", R],
      [5690, "Blanchimont", L], [6030, "Blanchimont Exit", L], [6600, "Bus Stop", R], [6655, "Bus Stop Exit", L],
    ],
    heights: [
      [0, 415], [120, 419], [225, 420.5], [300, 417.5], [450, 404], [600, 395.5], [750, 390], [860, 388],
      [925, 389], [1000, 398], [1085, 412], [1140, 416.5], [1250, 421], [1500, 433], [1800, 447], [2100, 459],
      [2250, 463.5], [2400, 465], [2500, 462.5], [2650, 455], [2860, 445], [3000, 438], [3130, 430], [3400, 416],
      [3650, 405], [3900, 393], [4150, 383], [4350, 378], [4480, 376], [4650, 373], [4780, 370], [4900, 367],
      [5030, 365.5], [5200, 367], [5400, 371], [5650, 380], [5850, 388], [6050, 395], [6300, 404], [6500, 411],
      [6610, 413], [6800, 413.5], [6920, 414],
    ],
    marks: [
      [90, "Pit Straight Grandstand", -1], [205, "La Source Hotel", -1], [420, "Old Pit Boxes", 1],
      [830, "Eau Rouge Stream", -1], [1070, "Raidillon Grandstand", -1], [1700, "Kemmel Woods", 1],
      [2215, "Les Combes Chalet", -1], [2660, "Malmedy Meadow", -1], [3000, "Rivage Bank", -1],
      [3780, "Pouhon Campsite", 1], [4440, "Fagnes Pines", 1], [5000, "Stavelot Farm", -1],
      [5870, "Blanchimont Forest", 1], [6560, "Bus Stop Shelter", -1],
    ],
    cuts: [[2130, 2380, "Combes Run-off"], [6420, 6710, "Old Bus Stop"]],
    hills: [[900, 190, 34, 260], [1700, -230, 42, 330], [2700, -210, 38, 300], [3600, 260, -14, 280],
      [4300, 230, 32, 280], [5050, -230, 34, 280], [5900, -230, 38, 300], [300, -190, 26, 230]],
  },
  [shanghai]: {
    trace: "shanghai", scale: 1, official: 5451, start: 5260.5, clockwise: true,
    corners: [
      [5260, "Pit Straight"], [190, "Snail One", R], [330, "Snail Two", R], [480, "Snail Three", L],
      [590, "Snail Four", L], [820, "Turn Five"], [1195, "Turn Six", R], [1640, "Turn Seven", L],
      [1980, "Turn Eight", R], [2155, "Turn Nine", L], [2290, "Turn Ten", L], [2740, "Turn Eleven", L],
      [2835, "Turn Twelve", R], [3010, "Turn Thirteen", R], [3300, "Back Straight"],
      [4395, "Long Straight Hairpin", R], [4520, "Turn Fifteen", R], [4810, "Last Corner", L],
    ],
    heights: [
      [0, 4], [100, 4.4], [200, 6.6], [300, 9.7], [400, 11], [470, 9.4], [560, 6.4], [700, 4.6], [950, 4.4],
      [1200, 5.4], [1450, 4.2], [1700, 3.8], [1980, 5.2], [2200, 4.8], [2500, 4], [2800, 4.4], [3050, 5.6],
      [3300, 4.4], [3700, 4], [4250, 4], [4420, 4.8], [4600, 4], [5000, 4],
    ],
    marks: [
      [5290, "Main Grandstand", -1], [5385, "Wing Tower", 1], [260, "Snail Panda", 1], [690, "Red Pagoda", 1],
      [860, "Bamboo Grove", 1], [1130, "Turn Six Gallery", -1], [1640, "Jade Lake", -1], [1760, "Lotus Lake", 1],
      [2060, "Tea House Pond", 1], [2380, "Dragon Gate", -1], [2950, "Dragon Loop", 1], [3500, "Lantern Mile", -1],
      [4330, "Lily Pad Stand", -1], [4700, "Lantern Gate", 1],
    ],
    cuts: [[1860, 2070, "Pagoda Path"], [2860, 3060, "Lantern Way"]],
    hills: [[260, -160, 9, 180], [1200, -170, 11, 190], [3050, -170, 12, 210], [4400, -180, 10, 190]],
    lakes: [[1640, -92, 62, 1], [2080, 105, 54, 1], [900, -120, 56, 1],
      [5306, 150, 52, 2.6], [5224, 154, 54, 2.63], [5143, 153, 52, 2.66]],
  },
  [suzuka]: {
    trace: "suzuka", scale: 1, official: 5807, start: 0, clockwise: null,
    corners: [
      [0, "Pit Straight"], [440, "First Curve", R], [600, "Turn Two", R], [880, "S Curves", L],
      [1000, "S Curves Two", R], [1130, "S Curves Three", L], [1310, "S Curves Four", R], [1580, "Tyre Arch Curve", L],
      [2085, "Degner One", R], [2225, "Degner Two", R], [2328, "Crossover"], [2535, "Turn Ten", R], [2695, "Hairpin", L],
      [3020, "200R", R], [3595, "Spoon", L], [3800, "Spoon Exit", L], [4100, "Back Straight"],
      [4790, "130R", L], [5155, "Chicane", R], [5225, "Chicane Exit", L], [5400, "Last Curve", R],
    ],
    heights: [
      [0, 31], [200, 26], [400, 20.5], [520, 18.5], [620, 18.5], [750, 21], [880, 25], [1000, 29], [1150, 33],
      [1310, 37], [1450, 40.5], [1600, 43], [1800, 44], [1950, 45.2], [2085, 45.5], [2210, 43], [2328, 41.4],
      [2440, 41.8], [2600, 44], [2700, 45], [2850, 47], [3100, 51], [3300, 55], [3500, 57.5], [3620, 58],
      [3800, 55.5], [3950, 51.5], [4150, 47.6], [4300, 46.4], [4440, 47.6], [4580, 50.8], [4660, 52.4],
      [4740, 52.6], [4850, 52], [5000, 50.6], [5150, 48.5], [5250, 47.4], [5400, 43], [5550, 37.6], [5700, 33.4],
    ],
    marks: [
      [5700, "Main Grandstand", -1], [90, "Pit Building", 1], [230, "Fun Park Coaster", -1],
      [500, "First Curve Stand", -1], [1010, "S Curve Terraces", -1], [1660, "Hillside Shrine", -1],
      [1700, "Big Tyre Bank", 1], [2140, "Degner Woods", -1], [2480, "Underpass Tea House", -1],
      [2740, "Hairpin Stand", 1], [3300, "Tea House", -1], [3700, "Spoon Lookout", 1],
      [4900, "130R Stand", 1], [5330, "Ferris Wheel", -1],
    ],
    cuts: [[3520, 3750, "Spoon Lane"], [5040, 5240, "Clock Tower Cut"]],
    hills: [[3650, 190, -8, 230], [1500, 210, 16, 230], [2700, 170, 15, 190], [600, 190, 12, 220],
      [4300, -260, 14, 220]],
    lakes: [[3690, 172, 118, 48.5]],
    deck: { over: 4691.3, under: 2323.2, half: 46, blend: 26 },
  },
  [interlagos]: {
    trace: "interlagos", scale: 1.1, official: 4309, start: 0, clockwise: false,
    corners: [
      [0, "Pit Straight"], [312, "Senna S", L], [400, "Senna S Exit", R], [640, "Curva do Sol", L],
      [850, "Reta Oposta"], [1375, "Descida do Lago", L], [1545, "Lago Exit", L], [1990, "Ferradura", R],
      [2110, "Ferradura Exit", R], [2285, "Laranjinha", R], [2440, "Pinheirinho", L], [2700, "Bico de Pato", R],
      [2920, "Mergulho", L], [3215, "Junção", L], [3420, "Subida dos Boxes"], [3620, "Café", L],
      [3980, "Arquibancadas", L],
    ],
    heights: [
      [0, 787], [150, 786], [250, 783], [330, 778.5], [400, 775.5], [500, 773], [650, 771], [800, 768],
      [1000, 763], [1200, 757.5], [1370, 752], [1480, 748.6], [1600, 747.5], [1750, 750], [1900, 756],
      [2000, 759.5], [2130, 764.5], [2280, 770], [2380, 771], [2450, 768], [2560, 762.6], [2690, 764.6],
      [2790, 764.8], [2880, 760], [2960, 755.5], [3100, 752], [3210, 754.4], [3330, 759], [3450, 766],
      [3600, 775], [3750, 780.5], [3900, 784], [4100, 786.4],
    ],
    marks: [
      [4220, "Main Grandstand", 1], [80, "Pit Building", -1], [330, "Crossed Bridge", 1],
      [560, "Curva do Sol Palms", -1], [1000, "Hillside Homes", 1], [1450, "Capybara Lake", -1],
      [1690, "Samba Stage", 1], [1016, "Football Field", -1], [2300, "Orange Grove", -1],
      [2450, "Pine Hollow", 1], [2720, "Beak Duck", 1], [2920, "Mergulho Stand", 1],
      [3230, "Junção Stand", 1], [3500, "Kite Hill", 1],
    ],
    cuts: [[1370, 1630, "Lakeside Lane"], [1950, 2160, "Horseshoe Dash"]],
    hills: [[1450, 210, 16, 230], [2060, -110, 6, 100], [3300, 190, 20, 220], [700, 190, 14, 220],
      [3800, 200, 14, 210]],
    lakes: [[1450, -108, 60, 748.5], [1790, -100, 56, 748.6]],
  },
};
export const deckSpan = id => circuits[id]?.deck;

const mod = (x, n) => ((x % n) + n) % n;
const smooth = x => { x = Math.max(0, Math.min(1, x)); return x * x * (3 - 2 * x); };

// Survey distance to lap distance. The eased corners only change the length
// by a metre or two, so spread the difference over the lap.
function lapDistance(spec, d, length) {
  return mod(d - spec.start, spec.official) / spec.official * length;
}

// Monotone cubic through the surveyed heights, then a short running average
// rounds every change of grade enough to keep four wheels on the ground.
function profile(spec, length) {
  const n = Math.round(length / 4), step = length / n;
  const knots = spec.heights.map(([d, y]) => [lapDistance(spec, d, length), y * spec.scale])
    .sort((a, b) => a[0] - b[0]);
  const k = knots.length, at = i => {
    const p = knots[mod(i, k)];
    return [p[0] + length * Math.floor(i / k), p[1]];
  };
  const rate = i => (at(i + 1)[1] - at(i)[1]) / (at(i + 1)[0] - at(i)[0]);
  const slope = i => {
    const a = rate(i - 1), b = rate(i);
    return a * b <= 0 ? 0 : 2 * a * b / (a + b);
  };
  let y = new Float64Array(n);
  for (let i = 0, j = -1; i < n; i++) {
    const d = i * step;
    while (at(j + 1)[0] <= d) j++;
    const [a, p] = at(j), [b, q] = at(j + 1), h = b - a, t = (d - a) / h;
    y[i] = (1 + 2 * t) * (1 - t) ** 2 * p + t * (1 - t) ** 2 * h * slope(j)
      + t * t * (3 - 2 * t) * q + t * t * (t - 1) * h * slope(j + 1);
  }
  for (let pass = 0; pass < 3; pass++) {
    const old = y, reach = 4;
    y = old.map((_, i) => {
      let sum = 0;
      for (let j = -reach; j <= reach; j++) sum += old[mod(i + j, n)];
      return sum / (2 * reach + 1);
    });
  }
  const origin = y[0];
  return {
    origin,
    // Cubic interpolation keeps the grade continuous between samples.
    at(d) {
      const u = mod(d, length) / step, i = Math.floor(u), t = u - i;
      const [a, b, c, e] = [-1, 0, 1, 2].map(j => y[mod(i + j, n)]);
      const p = c - a, q = 2 * a - 5 * b + 4 * c - e, r = 3 * (b - c) + e - a;
      return {
        y: b + .5 * t * (p + t * (q + t * r)) - origin,
        grade: .5 * (p + t * (2 * q + 3 * t * r)) / step,
      };
    },
  };
}

const pitch = 4;
// The land follows the closest stretch of road and relaxes into broad hills.
// Weights fall with the sixth power beyond the verge, so two legs of a hairpin
// each keep their own level and share a single slope between them.
function landField(spec, length, point, road, bounds, cuts) {
  const margin = 420;
  const x0 = bounds.min.x - margin, z0 = bounds.min.z - margin;
  const cols = Math.ceil((bounds.max.x + margin - x0) / pitch) + 3;
  const rows = Math.ceil((bounds.max.z + margin - z0) / pitch) + 3;
  const count = Math.round(length / 5), samples = [];
  const deck = spec.deck && deckRange(spec, length);
  for (let i = 0; i < count; i++) {
    const d = i * length / count, p = point(d), a = point(d - 1), b = point(d + 1);
    const { y, grade } = road.at(d), run = Math.hypot(b.x - a.x, b.z - a.z);
    // The lower road owns the ground beneath a bridge.
    const gap = deck ? Math.abs(mod(d - deck.center + length / 2, length) - length / 2) : Infinity;
    samples.push({ x: p.x, z: p.z, y, d, bridge: gap < deck?.half,
      gx: (b.x - a.x) / run * grade, gz: (b.z - a.z) / run * grade });
  }
  // Broad land, on a coarse grid.
  const coarse = 12, cc = Math.ceil(cols / coarse) + 4, cr = Math.ceil(rows / coarse) + 4;
  const far = new Float32Array(cc * cr);
  const lane = (d, x) => {
    const a = point(d - 1), b = point(d + 1), p = point(d), l = Math.hypot(b.x - a.x, b.z - a.z);
    return { x: p.x - (b.z - a.z) / l * x, z: p.z + (b.x - a.x) / l * x };
  };
  const hills = (spec.hills ?? []).map(([d, x, lift, radius]) =>
    ({ ...lane(lapDistance(spec, d, length), x), lift, radius }));
  for (let j = 0; j < cr; j++) for (let i = 0; i < cc; i++) {
    const x = x0 + (i - 1) * coarse * pitch, z = z0 + (j - 1) * coarse * pitch;
    let sum = 0, total = 0;
    for (let k = 0; k < samples.length; k += 6) {
      const s = samples[k], w = 1 / ((s.x - x) ** 2 + (s.z - z) ** 2 + 900) ** 1.5;
      sum += w * s.y; total += w;
    }
    let y = sum / total;
    for (const h of hills) {
      const q = 1 - ((h.x - x) ** 2 + (h.z - z) ** 2) / h.radius ** 2;
      if (q > 0) y += h.lift * q * q * (3 - 2 * q);
    }
    far[j * cc + i] = y;
  }
  const sum = new Float64Array(cols * rows), total = new Float64Array(cols * rows);
  const reach = 84, closest = new Float32Array(cols * rows).fill(Infinity), nearest = new Int32Array(cols * rows).fill(-1);
  for (const [index, s] of samples.entries()) {
    if (s.bridge) continue;
    const u = (s.x - x0) / pitch, v = (s.z - z0) / pitch, r = reach / pitch;
    for (let j = Math.max(0, Math.ceil(v - r)); j <= Math.min(rows - 1, v + r); j++)
      for (let i = Math.max(0, Math.ceil(u - r)); i <= Math.min(cols - 1, u + r); i++) {
        const d2 = ((i - u) ** 2 + (j - v) ** 2) * pitch * pitch, q = 1 - d2 / (reach * reach);
        if (q <= 0) continue;
        // Level across the road and its shoulders, then a bank or retaining wall.
        const w = q * q / (Math.max(0, Math.sqrt(d2) - 13) ** 2 + 16) ** 3;
        // Carry the local grade to the grid point, so steep hills stay even.
        const near = Math.max(0, 1 - d2 / 1600), k = j * cols + i;
        sum[k] += w * (s.y + near * (s.gx * (i - u) + s.gz * (j - v)) * pitch);
        total[k] += w;
        if (d2 < closest[k]) { closest[k] = d2; nearest[k] = index; }
      }
  }
  const data = new Float32Array(cols * rows), blend = 1 / 62 ** 6 * 6;
  for (let j = 0; j < rows; j++) for (let i = 0; i < cols; i++) {
    const u = i / coarse + 1, v = j / coarse + 1, a = Math.floor(u), b = Math.floor(v);
    let y = 0;
    for (let n = 0; n < 4; n++) {
      const k = (b + n - 1) * cc + a;
      y += [0, 1, 2, 3].reduce((h, m) => h + kernel(u - a, m) * far[k + m - 1], 0) * kernel(v - b, n);
    }
    const k = j * cols + i;
    data[k] = (sum[k] + blend * y) / (total[k] + blend);
  }
  // The bank dips beneath both ends of a bridge. Otherwise the steep drop to
  // the lower road rounds up into a lip of grass across the deck.
  if (deck) {
    const dips = new Map(), r = 17;
    for (const s of samples) if (s.bridge) {
      const gap = Math.abs(mod(s.d - deck.center + length / 2, length) - length / 2), end = smooth((deck.half - gap) / 8);
      for (let j = Math.ceil((s.z - r - z0) / pitch); j <= (s.z + r - z0) / pitch; j++)
        for (let i = Math.ceil((s.x - r - x0) / pitch); i <= (s.x + r - x0) / pitch; i++) {
          const k = j * cols + i, off = Math.hypot(x0 + i * pitch - s.x, z0 + j * pitch - s.z);
          const dip = .7 * end * smooth((r - off) / 4) * smooth((data[k] - s.y + 4) / 3);
          if (dip > (dips.get(k) ?? 0)) dips.set(k, dip);
        }
    }
    for (const [k, dip] of dips) data[k] -= dip;
  }
  // A shortcut gets a level bed of its own between two stretches of road.
  for (const { path, start, span } of cuts) {
    const line = path.getSpacedPoints(Math.ceil(span / 4)).map(({ x, z }, i, all) =>
      ({ x, z, y: road.at(start + span * i / (all.length - 1)).y }));
    const xs = line.map(p => p.x), zs = line.map(p => p.z), r = 20;
    for (let j = Math.floor((Math.min(...zs) - r - z0) / pitch); j <= (Math.max(...zs) + r - z0) / pitch; j++)
      for (let i = Math.floor((Math.min(...xs) - r - x0) / pitch); i <= (Math.max(...xs) + r - x0) / pitch; i++) {
        const x = x0 + i * pitch, z = z0 + j * pitch, k = j * cols + i;
        let sum = 0, total = 0, near = Infinity;
        for (const p of line) {
          const d2 = (p.x - x) ** 2 + (p.z - z) ** 2, w = 1 / (d2 + 9) ** 3;
          sum += w * p.y; total += w; near = Math.min(near, d2);
        }
        data[k] += (sum / total - data[k]) * smooth((r - Math.sqrt(near)) / 12) * smooth((Math.sqrt(closest[k]) - 10) / 9);
        // Keep the shore back from it too.
        closest[k] = Math.min(closest[k], near);
      }
  }
  sinkWater(spec, length, lane, samples, { data, cols, rows, x0, z0, closest, nearest, origin: road.origin });
  return { data, cols, rows, x0, z0 };
}
function kernel(t, m) {
  return .5 * [t * (-1 + t * (2 - t)), 2 + t * t * (3 * t - 5), t * (1 + t * (4 - 3 * t)), t * t * (t - 1)][m];
}

// Lakes have a flat bed. The sea starts at the quay on one side of the road
// and never cuts behind another stretch of the circuit.
function sinkWater(spec, length, lane, samples, { data, cols, rows, x0, z0, closest, nearest, origin }) {
  const lakes = (spec.lakes ?? []).map(([d, x, radius, level]) =>
    ({ ...lane(lapDistance(spec, d, length), x), radius, level: level * spec.scale - origin }));
  for (const lake of lakes) {
    const r = lake.radius + 26;
    for (let j = Math.ceil((lake.z - r - z0) / pitch); j <= (lake.z + r - z0) / pitch; j++)
      for (let i = Math.ceil((lake.x - r - x0) / pitch); i <= (lake.x + r - x0) / pitch; i++) {
        const x = x0 + i * pitch, z = z0 + j * pitch, a = Math.atan2(z - lake.z, x - lake.x);
        const edge = lake.radius * (.86 + .1 * Math.sin(3 * a + lake.x) + .05 * Math.sin(5 * a)) - Math.hypot(x - lake.x, z - lake.z);
        const k = j * cols + i, t = smooth((edge + 15) / 19) * smooth((Math.sqrt(closest[k]) - 17) / 12);
        data[k] += (lake.level - 2.2 - data[k]) * t;
      }
  }
  const { sea } = spec;
  if (!sea) return;
  const level = sea.level * spec.scale - origin;
  const from = lapDistance(spec, sea.from, length), to = lapDistance(spec, sea.to, length);
  const cell = 12, guesses = new Map();
  for (let j = 0; j < rows; j++) for (let i = 0; i < cols; i++) {
    const x = x0 + i * pitch, z = z0 + j * pitch, index = j * cols + i;
    let best = closest[index], near = samples[nearest[index]];
    if (!near) {
      // Beyond the stamped corridor one search serves a whole patch of sea.
      const key = Math.floor(i / cell) + Math.floor(j / cell) * cols;
      if (!guesses.has(key)) {
        const cx = x0 + (Math.floor(i / cell) + .5) * cell * pitch, cz = z0 + (Math.floor(j / cell) + .5) * cell * pitch;
        guesses.set(key, samples.reduce((a, b) =>
          (a.x - cx) ** 2 + (a.z - cz) ** 2 < (b.x - cx) ** 2 + (b.z - cz) ** 2 ? a : b));
      }
      near = guesses.get(key);
      best = (near.x - x) ** 2 + (near.z - z) ** 2;
    }
    if (near.d < from || near.d > to) continue;
    const a = lane(near.d, 0), b = lane(near.d, 1);
    const side = Math.sign((x - a.x) * (b.x - a.x) + (z - a.z) * (b.z - a.z));
    if (side !== sea.side) continue;
    const end = Math.min(near.d - from, to - near.d);
    const t = smooth((Math.sqrt(best) - sea.quay) / 9) * smooth(end / 24);
    const k = j * cols + i;
    data[k] += (level - 3 - data[k]) * t;
  }
}

const deckRange = (spec, length) => ({
  center: lapDistance(spec, spec.deck.over, length),
  under: lapDistance(spec, spec.deck.under, length),
  half: spec.deck.half, blend: spec.deck.blend,
});

const cached = new Map();
export function grandPrixCurve(id) {
  if (cached.has(id)) return { ...cached.get(id) };
  const spec = circuits[id], trace = traces[spec.trace];
  const V = T.Vector3, knots = [];
  for (let i = 0; i < trace.length; i += 2) knots.push(new V(trace[i] / 100, 0, trace[i + 1] / 100));
  const curve = new T.CatmullRomCurve3(knots, true);
  curve.arcLengthDivisions = knots.length * 10;
  const length = curve.getLength();
  const wrap = d => mod(d, length);
  const point = d => curve.getPointAt(wrap(d) / length);
  const lap = d => lapDistance(spec, d, length);
  const streets = spec.corners.map(([d, name, turn], i) => ({
    p: point(i ? lap(d) : 0), name, turn, cross: [], start: i ? lap(d) : 0,
  }));
  for (const [i, st] of streets.entries()) {
    st.next = streets[(i + 1) % streets.length];
    st.end = st.next.start || length;
    const a = point(st.start - 30), b = point(st.start), c = point(st.start + 30);
    st.sign = b.clone().sub(a).cross(c.sub(b)).y < 0 ? R : L;
  }
  const bounds = new T.Box3().setFromPoints(curve.getPoints(1000)), center = bounds.getCenter(new V());
  const size = bounds.getSize(new V()), ratio = 252 / Math.max(size.x, size.z);
  const map = p => [(p.x - center.x) * ratio, (p.z - center.z) * ratio];
  const road = profile(spec, length);
  let field, origin = 0;
  function height(x, z, frame) {
    if (!field) {
      field = landField(spec, length, point, road, bounds, cuts);
      const gate = point(0);
      origin = height(gate.x, gate.z);
    }
    const { data, cols, rows, x0, z0 } = field;
    const u = Math.max(1, Math.min(cols - 3, (x - x0) / pitch)), v = Math.max(1, Math.min(rows - 3, (z - z0) / pitch));
    const i = Math.floor(u), j = Math.floor(v), t = u - i, s = v - j;
    let y = 0, dx = 0, dz = 0;
    for (let n = -1; n <= 2; n++) {
      const k = (j + n) * cols + i, a = data[k - 1], b = data[k], c = data[k + 1], e = data[k + 2];
      const p = c - a, q = 2 * a - 5 * b + 4 * c - e, r = 3 * (b - c) + e - a;
      const h = b + .5 * t * (p + t * (q + t * r)), w = kernel(s, n + 1);
      y += w * h;
      if (!frame) continue;
      dx += w * .5 * (p + t * (2 * q + 3 * t * r));
      dz += h * .5 * [-1 + s * (4 - 3 * s), s * (9 * s - 10), 1 + s * (8 - 9 * s), s * (3 * s - 2)][n + 1];
    }
    if (frame) {
      frame.grade = (dx * frame.f.x + dz * frame.f.z) / pitch;
      frame.cross = (dx * frame.side.x + dz * frame.side.z) / pitch;
    }
    return y - origin;
  }
  // A bridge keeps the height of its own road. Both ends fade into the
  // embankment, where the land already sits at the same level.
  const deck = spec.deck && deckRange(spec, length);
  if (deck) deck.reach = deck.half + deck.blend;
  const deckGap = d => mod(d - deck.center + length / 2, length) - length / 2;
  const onDeck = d => !!deck && Math.abs(deckGap(d)) < deck.reach;
  function roadHeight(d, x, z, frame) {
    const y = height(x, z, frame);
    if (!onDeck(d)) return y;
    const gap = deckGap(d), u = (deck.reach - Math.abs(gap)) / deck.blend, w = smooth(u);
    const { y: top, grade } = road.at(d), level = top - origin;
    if (frame) {
      const rate = u < 1 ? -Math.sign(gap) * 6 * u * (1 - u) / deck.blend : 0;
      frame.grade += (grade - frame.grade) * w + rate * (level - y);
      frame.cross *= 1 - w;
    }
    return y + (level - y) * w;
  }
  // Height for something already travelling at this level, so paint can't
  // drop through the bridge or climb onto it from the road below.
  let planks;
  function surface(x, z, level) {
    if (!deck) return height(x, z);
    planks ??= Array.from({ length: Math.ceil(deck.reach) + 1 }, (_, i) => {
      const d = deck.center - deck.reach + i * 2, { x, z } = point(d);
      return { d, x, z };
    });
    let near = 15 ** 2, plank;
    for (const p of planks) {
      const gap = (p.x - x) ** 2 + (p.z - z) ** 2;
      if (gap < near) { near = gap; plank = p; }
    }
    if (!plank) return height(x, z);
    const y = roadHeight(plank.d, x, z);
    return level > y - 5 ? y : height(x, z);
  }
  function frame(d, x = 0, cut = null) {
    const sample = cut
      ? t => cut.path.getPointAt(T.MathUtils.clamp((wrap(t) - cut.start) / cut.span, 0, 1))
      : point;
    const pos = sample(d), f = sample(d + .9).sub(sample(d - .9)).normalize();
    const side = new V(-f.z, 0, f.x);
    const result = { pos: pos.addScaledVector(side, x), grade: 0, cross: 0, f, side, yaw: Math.atan2(f.x, f.z) };
    pos.y = cut ? height(pos.x, pos.z, result) : roadHeight(d, pos.x, pos.z, result);
    return result;
  }
  const flat = (d, x) => {
    const a = point(d - .9), f = point(d + .9).sub(a).normalize();
    return { p: point(d).add(new V(-f.z * x, 0, f.x * x)), f };
  };
  const cuts = spec.cuts.map(([from, to, name]) => {
    const start = lap(from), end = lap(to);
    const a = flat(start, 0), side = Math.sign(-a.f.z * (point(end).x - a.p.x) + a.f.x * (point(end).z - a.p.z)) || 1;
    const lane = side * 4.4, p = flat(start, lane), q = flat(end, lane);
    const handle = Math.min(36, p.p.distanceTo(q.p) * .28);
    const path = new T.CubicBezierCurve3(p.p, p.p.clone().addScaledVector(p.f, handle),
      q.p.clone().addScaledVector(q.f, -handle), q.p);
    return { name, start, end, side, lane, path, span: end - start, ratio: (end - start) / path.getLength() };
  });
  const landmarks = spec.marks.map(([d, name, side]) => ({ name, side, d: lap(d) }));
  function sector(distance) {
    const d = wrap(distance), street = streets.find(st => st.end > d) || streets.at(-1);
    return { street, left: street.end - d };
  }
  const route = {
    length, point, height, streets, map, sector, frame, cuts, landmarks, wrap,
    scale: spec.scale, lap, roadHeight, surface, deck, onDeck, bounds,
    // Water surfaces in world metres: [x, z, half width, half depth, level].
    waters() {
      height(0, 0);
      const { x0, z0, cols, rows } = field, w = (cols - 3) * pitch / 2, h = (rows - 3) * pitch / 2;
      const base = spec.scale, lift = road.origin + origin;
      const lakes = (spec.lakes ?? []).map(([d, x, radius, level]) => {
        const { p } = flat(lap(d), x);
        return { x: p.x, z: p.z, w: radius + 6, h: radius + 6, level: level * base - lift, lake: true };
      });
      if (spec.sea) lakes.push({ x: x0 + pitch + w, z: z0 + pitch + h, w, h, level: spec.sea.level * base - lift });
      return lakes;
    },
  };
  cached.set(id, route);
  return { ...route };
}
