// Long approaches flank each shorter bridge deck. Distances are measured
// from the grid on the main road, clear of rail ends and shortcut merges.
export const bridges = {
  0: { center: 3920, half: 42 },
  1: { center: 290, half: 42 },
  4: { center: 2420, half: 42 },
  5: { center: 525, half: 42 },
};

// Designed arcade relief, in metres. Each tuple stamps a smooth mound or bowl
// centred at a lap distance: [distance along main line, lift, ground radius].
// The footprint is shared in world space by the racing line, forks and scenery.
const contours = [
  // Traffas Farm. Open, shallow grades and a creek on the way home.
  [
    [390, 1.4, 250],
    [843, -1.7, 295],
    [1420, 2.5, 363],
    [1820, 0.6, 177],
    [2300, 1.9, 334],
    [2820, -1.7, 333],
    [3250, 0.8, 190],
    [3570, -0.7, 164],
    [4370, 1.5, 245],
  ],
  // Medicine Lodge. Low banks, then an easy roll through the stockade.
  [
    [690, 1.3, 225],
    [1100, -1.2, 227],
    [1440, 2.3, 305],
    [1860, 0.7, 220],
    [2180, -1.1, 216],
    [2550, 1.5, 243],
    [2930, -0.7, 139],
  ],
  // Old Town. Freight ramps on either side of a raised rail viaduct.
  [
    [143, 8, 139],
    [381, -5, 109],
    [645, 7, 188],
    [951, -5, 110],
    [1178, 12, 184],
    [1570, -9, 183],
    [1810, 6, 99],
    [2090, 9, 158],
    [2365, -5, 115],
  ],
  // East Village. Gentle park paths between two raised avenues.
  [
    [188, 2.6, 165],
    [490, -1, 129],
    [845, 1.1, 223],
    [1250, 5.2, 248],
    [1520, -1.3, 143],
    [1780, 3.8, 167],
    [2160, 0.9, 176],
  ],
  // Kiowa. Flat streets, with a river crossing beside the rail siding.
  [
    [375, 0.6, 195],
    [689, 1.2, 200],
    [1040, -1.3, 249],
    [1360, 0.9, 173],
    [1820, -1.4, 224],
    [2060, 0.7, 135],
    [2870, 1.6, 237],
    [3290, -1.2, 254],
    [3710, 1.9, 267],
  ],
  // Sun City. Cross the river on the way out of town. The road stays
  // low through the red hills while the scenery rises around it.
  [
    [194, 0.9, 150],
    [1020, -1.2, 255],
    [1520, 2.8, 344],
    [1940, -1.1, 198],
    [2320, 1.7, 253],
    [2830, 2.2, 244],
    [3310, -2.2, 294],
  ],
  // Riverwalk. Douglas, the Keeper footbridge and Maple rise from the banks.
  [
    [164, -4, 106],
    [395, 10, 164],
    [800, -7, 141],
    [1120, 4, 106],
    [1360, 14, 213],
    [1690, -5, 122],
    [1945, 6, 111],
    [2290, 12, 209],
    [2740, -6, 145],
    [3030, -3, 94],
    [3300, 9, 141],
  ],
  // Towne West. Parking decks, sunken food court and short service ramps.
  [
    [145, 8, 121],
    [393, 8, 141],
    [638, -6, 119],
    [922, 12, 180],
    [1230, -7, 143],
    [1470, 6, 112],
    [1685, -6, 120],
    [1915, 7, 116],
    [2190, -5, 106],
    [2420, 10, 147],
    [2660, 6, 114],
    [2874, -7, 128],
  ],
  // Boeing. Taxiway humps, broad hangar approaches and a runway plunge.
  [
    [208, 11, 190],
    [515, -8, 174],
    [826, 9, 157],
    [1260, 19, 327],
    [1610, -6, 117],
    [2020, 14, 248],
    [2400, -8, 147],
    [2680, 6, 119],
    [2975, -11, 185],
    [3290, 11, 173],
    [3640, 18, 296],
    [4140, -16, 306],
    [4490, 6, 120],
    [4820, 15, 257],
    [5110, -8, 142],
  ],
  // Battery Park. Stay close to the waterline until the turn up Wall.
  [
    [266, 0.6, 201],
    [638, 0.9, 206],
    [1000, 1.25, 224],
    [1365, 0.7, 156],
    [1895, 5.6, 240],
    [2320, 1.6, 209],
    [2520, 2.8, 203],
    [2940, 4, 216],
    [3220, 1.1, 165],
  ],
  // Times Square. An elevated theater passage and two ramp approaches.
  [
    [165, -1.8, 158],
    [446, 2.6, 174],
    [774, -1.8, 154],
    [1075, 5.6, 235],
    [1445, 2.4, 158],
    [1690, -2.3, 206],
    [2110, 7, 248],
    [2440, -1.2, 126],
    [2640, 1.7, 124],
    [2900, 3.8, 143],
  ],
  // Williamsburg. Level piers before the climb inland toward Bedford.
  [
    [204, 1.45, 187],
    [612, 0.65, 191],
    [1040, 1, 221],
    [1450, 0.75, 206],
    [1960, 4.2, 267],
    [2420, 1.2, 223],
    [2800, 6.2, 333],
    [3160, -0.4, 197],
    [3500, 1.9, 193],
    [3900, 3.7, 210],
    [4170, 0.7, 143],
  ],
  // Gyp Hills. Long exposed ridges alternate with sheltered gullies.
  [
    [220, 6, 164], [503, -8, 181], [816, 14, 245],
    [1160, -12, 223], [1460, 7, 155], [1780, 16, 280],
    [2190, -11, 204], [2480, 15, 249], [2790, -7, 185],
    [3100, 13, 209], [3420, -12, 230], [3780, 10, 224],
    [4140, -7, 167],
  ],
  // Hutchinson. Climb to the campus and dip to the downtown street grid.
  [
    [231, 7, 167], [540, -6, 136], [960, 3, 220],
    [1350, 9, 207], [1690, -7, 163], [2150, 8, 180],
    [2500, -6, 159], [2910, 5, 132], [3240, -8, 187],
    [3610, 7, 165], [4080, -6, 161],
  ],
  // Two Bridges. The spans and abutments are shaped in the native relief
  // pass. These smaller stamps are the approaches through the two boroughs.
  [
    [1480, 3, 141], [1840, -1.4, 119], [2580, 2.8, 135],
    [4230, 4, 182], [4700, 3, 150],
  ],
  // Thames, Neva and Vltava bridge crowns follow their span centres in
  // the desktop exporter. Keep the riverbanks above the waterline.
  [[880, 6, 190], [1290, 2, 185], [3100, 6, 193], [3640, 3, 208],
    [4170, 8, 210], [4610, -4, 144], [4960, 6, 152]],
  [[1090, 4, 162], [1610, 2, 154], [2120, 6, 157], [2640, 3, 153],
    [3770, 4, 145], [4330, 2, 151], [4980, 5, 147]],
  [[871, 3, 158], [1440, 7, 206], [1980, 4, 163], [2620, 3, 165],
    [3470, 15, 275], [3790, 32, 368], [4170, 39, 453],
    [4720, 17, 228], [5070, 15, 202]],
  // Climb above the Futian rooftops, then dive into the central district.
  [[321, -6, 163], [583, 4, 157], [1010, 9, 198], [1390, 21, 303],
    [1760, 33, 355], [2200, 19, 316], [2640, 6, 175], [2990, -4, 128],
    [3490, 11, 230], [3980, -4, 168], [4530, 10, 183], [5110, -8, 201],
    [5290, 8, 184]],
  // Tokyo. Keep the pit straight level and climb back out of the docks.
  [[650, 5, 176], [1000, 9, 208], [1540, 12, 231], [2020, 7, 205],
    [2430, -4, 168], [2870, 5, 205], [3250, -3, 160], [3950, 3, 171],
    [4320, 10, 207], [4690, 15, 244], [4910, 8, 214]],
  // Cloud Carnival. Crest the lobes, dip past the castle and climb
  // gently up the final straight. The start and landing zones stay level.
  [[282, 4, 170], [560, -3, 156], [830, 5, 185], [1090, 7, 190],
    [1360, 3, 166], [1612, -5, 174], [1880, 4, 161], [2150, 8, 190],
    [2450, 4, 175], [2730, -4, 171], [2990, 4, 175]],
  // Pumpkin Parade. The two branches share the hillside by the orchard
  // and the hollow below the grove. Leave the starting grid level.
  [[249, 2.8, 148], [550, -3, 165], [901, 6.5, 216],
    [1180, 1.8, 144], [1428, 5, 176], [1704, -2, 148],
    [1890, 2.5, 136], [2174, -4.5, 170], [2480, 3.2, 176]],
];

// Catmull-Rom reconstruction shares the slope at adjacent cell edges.
// The derivatives below are per grid cell and are converted to metres once.
function cubic(t, a, b, c, d) {
  return (
    b +
    0.5 *
      t *
      (c - a + t * (2 * a - 5 * b + 4 * c - d + t * (3 * (b - c) + d - a)))
  );
}
function slope(t, a, b, c, d) {
  return (
    0.5 *
    (c -
      a +
      t * (2 * (2 * a - 5 * b + 4 * c - d) + 3 * t * (3 * (b - c) + d - a)))
  );
}
const pitch = 6,
  fields = new Map();

export function elevation(id, point, bounds) {
  if (fields.has(id)) return fields.get(id);
  const bridge = bridges[id];
  // A 3.7 m arch on a 104 m radius gives roughly 6% peak approach grades.
  const hills = bridge
    ? [...contours[id], [bridge.center, 3.7, 104]]
    : contours[id];
  const margin = Math.max(...hills.map((h) => h[2])) + pitch * 5;
  const x0 = bounds.min.x - margin,
    z0 = bounds.min.z - margin;
  const cols = Math.ceil((bounds.max.x + margin - x0) / pitch);
  const rows = Math.ceil((bounds.max.z + margin - z0) / pitch);
  const data = new Float32Array(cols * rows);
  for (const [d, lift, radius] of hills) {
    const p = point(d),
      u = (p.x - x0) / pitch,
      v = (p.z - z0) / pitch,
      r = radius / pitch;
    for (let j = Math.ceil(v - r); j <= v + r; j++) {
      for (let i = Math.ceil(u - r); i <= u + r; i++) {
        const q = 1 - ((i - u) ** 2 + (j - v) ** 2) / (r * r);
        if (q > 0) data[j * cols + i] += lift * q * q * q;
      }
    }
  }
  function row(t, i) {
    return cubic(t, data[i - 1], data[i], data[i + 1], data[i + 2]);
  }
  function derivative(t, i) {
    return slope(t, data[i - 1], data[i], data[i + 1], data[i + 2]);
  }
  // No allocations in the vertex-baking path. When a frame is supplied the
  // same lookup projects the analytic gradient along its horizontal axes.
  let origin = 0;
  function height(x, z, frame) {
    const u = (x - x0) / pitch,
      v = (z - z0) / pitch;
    const i = Math.floor(u),
      j = Math.floor(v);
    if (i < 1 || j < 1 || i >= cols - 2 || j >= rows - 2) return -origin;
    const t = u - i,
      s = v - j,
      k = j * cols + i;
    const a = row(t, k - cols),
      b = row(t, k),
      c = row(t, k + cols),
      d = row(t, k + 2 * cols);
    if (frame) {
      const dx =
        cubic(
          s,
          derivative(t, k - cols),
          derivative(t, k),
          derivative(t, k + cols),
          derivative(t, k + 2 * cols),
        ) / pitch;
      const dz = slope(s, a, b, c, d) / pitch;
      frame.grade = dx * frame.f.x + dz * frame.f.z;
      frame.cross = dx * frame.side.x + dz * frame.side.z;
    }
    return cubic(s, a, b, c, d) - origin;
  }
  const gate = point(0);
  origin = height(gate.x, gate.z);
  fields.set(id, height);
  return height;
}
