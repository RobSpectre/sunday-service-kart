import { channels } from "../east-river.js";

// Shaped in world coordinates so the main road, cut-throughs and the scenery
// around them always sample the same ground. The map stays in the XZ plane.
// Entries are [station in metres, lift, radius, lateral offset]. Off-centre
// stamps add banking to turns without twisting the two ends of a shortcut.
const contours = [
  [[565, 1.75, 124, -19], [1315, -1.5, 126, 10], [2160, 1.85, 132, 22], [3100, -1.6, 128, 0]],
  [[460, -1.5, 140, 14], [1250, 1.6, 125, 24], [2380, 2.2, 160, -8]],
  [[230, 3, 115, -36], [804, -5, 158, -23], [1385, 4, 145, 39], [1910, 5, 153, -40]],
  [[305, -3, 131, 30], [678, 5, 136, -36], [1465, -4, 128, 0], [2060, 6, 147, 25]],
  [[490, 1.6, 117, -19], [1555, -1.5, 114, 18], [1960, 1.65, 149, -29], [3150, 1.8, 136, 14]],
  [[1190, -1.7, 120, 23], [1710, 1.6, 157, -41], [2710, 1.6, 128, 23], [3540, 2, 135, -5]],
  [[600, -3.5, 164, 30], [1000, 4, 138, -25], [2060, -5, 127, 30], [2900, 5.5, 155, -35]],
  [[301, -3.2, 101, 20], [775, 3.7, 135, -28], [1350, 3.4, 113, 30], [2560, 4, 117, -35]],
  [[650, 4, 138, -22], [1550, -4, 175, 29], [2840, 6, 156, -38], [3800, -4, 164, -21], [4620, 3, 159, 30]],
  [[330, 2, 117, 0], [1210, -3, 129, -36], [1600, -5, 144, -10], [2220, 4, 140, 41], [2700, -3.5, 145, -15]],
  [[250, -4, 140, 0], [620, 4, 120, -41], [1310, -4, 117, -20], [1880, 4, 121, 35], [2630, -6, 127, -19]],
  [[445, 2, 131, 12], [980, -2, 134, -19], [1710, -5, 160, -26], [2140, 5, 140, 13], [3330, -4, 128, 8], [4000, 5, 164, 25]],
  [[680, 2, 142, -66], [1540, -3, 150, 59], [2710, 2.5, 128, 65], [3650, -2.8, 139, -54]],
  [[310, 3.4, 134, -20], [1220, -4, 171, 22], [2330, 5, 162, -48], [3140, -3, 146, 36]],
  [[1410, 2.8, 135, 34], [1840, 2, 150, 19], [2790, -2, 145, -12], [4430, 3, 138, 46]],
  [[1130, 3, 124, -48], [1640, 2, 126, 32], [3200, -4, 124, 23], [3870, 3, 153, -56], [4730, 5, 147, -41]],
  [[760, 2, 124, -43], [1490, 4, 132, 25], [2200, -3, 119, -34], [3520, 3, 144, -44], [4540, 4, 143, 26]],
  [[690, 3, 131, -10], [1070, -4, 133, 37], [1860, 4, 129, -14], [3740, 5, 145, 40], [4600, -5, 140, 33]],
  [[470, 4, 160, -27], [1140, 5, 126, -33], [1700, -3, 151, 42], [2740, -6, 147, -12], [3670, 7, 171, 16], [4240, -4, 158, 35], [5040, 4, 161, -15]],
  [[530, 2, 144, -38], [1150, 3, 132, -23], [1780, 3, 142, 35], [2290, -2, 150, 36], [3110, 3, 152, -45], [4130, 3, 134, 38]],
  // Bank the upper corners and the turn around the castle inward.
  [[1036, 1.8, 137, -49], [1612, 1.5, 143, 54], [2188, 1.8, 137, -49]],
  // Gently bank both outside corners of Pumpkin Parade.
  [[852, 1.4, 143, -53], [2016, 1.4, 143, -53]],
];

export function relief(route, id) {
  // The Grand Prix circuits already have their surveyed heights.
  if (id >= 22) return route;
  const base = route.height, sample = route.frame;
  const scale = id === 12 ? 1 : id === 3 || (id >= 9 && id <= 11) ? 2.05 : 1.28;
  const shapes = contours[id].map(([d, lift, radius, lane]) => {
    const { x, z } = sample(d, lane).pos;
    return { x, z, lift, inv: 1 / (radius * radius) };
  });
  const channel = channels[id];
  if (channel)
    for (const [bank, i] of channel.crossings.entries()) {
      const { x } = route.streets[i].p;
      shapes.push({ x, z: 0, lift: channel.crest[bank], inv: 1 / (channel.radius ** 2) });
    }
  let zero = 0;
  function height(x, z, frame) {
    let y = base(x, z, frame) * scale - zero;
    if (frame) {
      frame.grade *= scale;
      frame.cross *= scale;
    }
    for (const h of shapes) {
      const dx = x - h.x, dz = z - h.z;
      const q = 1 - (dx * dx + dz * dz) * h.inv;
      if (q <= 0) continue;
      const rise = h.lift * q * q;
      y += rise * q;
      if (!frame) continue;
      const slope = -6 * rise * h.inv;
      frame.grade += slope * (frame.f.x * dx + frame.f.z * dz);
      frame.cross += slope * (frame.side.x * dx + frame.side.z * dz);
    }
    return y;
  }
  const origin = route.point(0);
  zero = height(origin.x, origin.z);
  route.height = height;
  route.frame = (d, lane, cut) => {
    const f = sample(d, lane, cut);
    f.pos.y = height(f.pos.x, f.pos.z, f);
    return f;
  };
  return route;
}

// Material changes are tied to each venue's specific route sectors.
// [start, end, texture, paint, tyre grip]. Gaps use the original surface.
export function roadSections(id, r) {
  const stone = [ "stone", 0x97959d, .94 ];
  const brick = [ "brick", 0xba6550, .90 ];
  const deck = [ "boards", 0xb78050, .86 ];
  const gravel = [ "road", 0xb9a589, .94 ];
  const earth = [ "road", 0xbb7747, .83 ];
  const asphalt = [ "road", 0x4d5361, 1 ];
  const fresh = [ "road", 0x5c6370, 1 ];
  const slab = [ "runway", 0x95949a, .98 ];
  const glow = [ "neon", 0x613b81, .95 ];
  const { streets: st, cuts } = r;
  switch (id) {
    // Sharon has its own hand-painted roadway. Match the tyres to the art.
    case 0: return [[0, cuts[0].end+26, ...earth], [cuts[0].end+26, st[3].start, ...gravel],
      [st[9].start-50, cuts[1].end+26, ...gravel],
      [cuts[1].end+26, r.length, ...earth]];
    case 1: return [[75, 241, ...brick], [980, 1370, ...stone], [2085, 2400, ...earth]];
    case 2: return [[335, 548, ...stone], [1000, 1280, ...slab], [2223, 2420, ...brick]];
    case 3: return [[450, 670, ...brick], [815, 1045, ...stone], [1775, 1990, ...glow]];
    case 4: return [[843, 1150, ...brick], [1630, 1955, ...earth], [2660, 2930, ...slab], [3460, 3745, ...stone]];
    case 5: return [[765, 1160, ...earth], [1960, 2260, ...stone], [2920, 3120, ...deck], [3415, 3690, ...brick]];
    case 6: return [[339, 490, ...deck], [1165, 1490, ...slab], [1720, 1970, ...brick], [2775, 3080, ...stone]];
    case 7: return [[210, 641, ...asphalt], [930, 1200, ...slab], [1480, 1820, ...glow], [2450, 2850, ...stone]];
    case 8: return [[520, 918, ...asphalt], [1680, 1940, ...stone], [2440, 2760, ...asphalt], [3540, 4120, ...asphalt], [4820, 5050, ...stone]];
    case 9: return [[195, 515, ...deck], [960, 1325, ...asphalt], [1785, 2150, ...brick], [2690, 3040, ...slab]];
    case 10: return [[439, 743, ...asphalt], [1395, 1667, ...stone], [2150, 2425, ...glow], [2825, 3180, ...brick]];
    case 11: return [[235, 615, ...brick], [895, 1210, ...deck], [1720, 2190, ...slab], [2890, 3170, ...stone], [3900, 4160, ...asphalt]];
    case 12: return [[0, st[1].start, ...asphalt], [st[1].start, st[3].start, ...gravel],
      [st[3].start, st[6].start, ...earth], [st[6].start, st[8].start, ...gravel],
      [st[8].start, st[10].start, ...earth]];
    case 13: return [[st[1].start, st[2].end, ...glow], [st[4].start, st[5].end, ...slab],
      [st[7].start, st[8].end, ...stone], [st[9].start, st[9].end, ...brick]];
    case 14: return [[120, st[0].end - 145, ...deck], [st[3].start, st[4].end, ...brick],
      [st[5].start, st[5].end, ...deck], [st[8].start + 119, st[8].end - 129, ...slab],
      [st[10].start, st[12].end, ...stone]];
    case 15: return [[st[2].start, st[2].end, ...brick], [st[3].start, st[4].end, ...stone],
      [st[5].start, st[5].end, ...slab], [st[8].start, st[8].end, ...stone],
      [st[12].start, st[13].end, ...asphalt]];
    case 16: return [[140, 440, ...slab], [st[1].start, st[2].end, ...stone],
      [st[4].start, st[5].end, ...brick], [st[7].start, st[7].end, ...slab],
      [st[8].start, st[8].end, ...gravel], [st[12].start, st[13].end, ...stone]];
    case 17: return [[0, st[2].end, ...stone], [st[3].start, st[3].end, ...brick],
      [st[7].start, st[7].end, ...slab], [st[8].start, st[9].end, ...gravel],
      [st[10].start, st[10].end, ...stone], [st[11].start, st[12].end, ...brick]];
    case 18: return [[110, st[0].end, ...glow], [st[2].start, st[4].end, ...gravel],
      [st[5].start, st[6].end, ...slab], [st[8].start, st[9].end, ...glow],
      [st[11].start, st[12].end, ...asphalt], [st[13].start, st[14].end, ...glow]];
    case 19: return [[125, st[0].end, ...glow], [st[2].start, st[4].end, ...asphalt],
      [st[5].start, st[6].end, ...glow], [st[9].start, st[10].end, ...slab],
      [st[12].start, st[14].end, ...asphalt]];
    case 20: return [[st[1].start, st[1].end, "tiles", 0x287dbc, 1],
      [st[4].start, st[5].end, "tiles", 0x8757bc, 1],
      [st[8].start, st[8].end, "tiles", 0x287dbc, 1]];
    case 21: return [[st[1].start, st[1].end, "brick", 0xaf6751, .97],
      [st[5].start, st[5].end, "stone", 0x786a83, .98],
      [st[9].start, st[9].end, "brick", 0xaf6751, .97]];
    // Newer asphalt on parts of each Grand Prix circuit. Grip stays even.
    case 22: return [[r.lap(3190), r.lap(130), ...fresh], [r.lap(660), r.lap(1050), ...asphalt], [r.lap(1520), r.lap(1960), ...fresh]];
    case 23: return [[r.lap(780), r.lap(1300), ...asphalt], [r.lap(2700), r.lap(3300), ...fresh], [r.lap(4600), r.lap(5300), ...asphalt]];
    case 24: return [[r.lap(120), r.lap(700), ...fresh], [r.lap(1900), r.lap(2330), ...asphalt], [r.lap(4250), r.lap(4760), ...fresh]];
    case 25: return [[r.lap(820), r.lap(1420), ...fresh], [r.lap(2640), r.lap(2860), ...asphalt], [r.lap(4500), r.lap(4980), ...fresh]];
    case 26: return [[r.lap(230), r.lap(720), ...fresh], [r.lap(1900), r.lap(2520), ...asphalt], [r.lap(3150), r.lap(3650), ...fresh]];
  }
}
