import { box, cyl, group, luminous } from "./scenery-parts.js";

const sides = [-1, 1],
  edge = 8.24;
const iron = 0x263646,
  stone = 0xdfcba3,
  cream = 0xffefd0,
  honey = 0xffbd31;
const red = 0xae3021,
  scarlet = 0xe34d25,
  spruce = 0x14665b,
  blue = 0x18487c,
  oak = 0x74412a;

// Long members join survey points on each side of the road so the ends stay
// seated on their supports even where the deck curves and changes grade.
function girder(world, p, q, h1, h2, color, width, height = width) {
  const dx = q.x - p.x,
    dy = q.y + h2 - p.y - h1,
    dz = q.z - p.z;
  const beam = box(
    world,
    color,
    (p.x + q.x) / 2,
    (p.y + q.y + h1 + h2) / 2,
    (p.z + q.z) / 2,
    width,
    height,
    Math.hypot(dx, dy, dz) + 0.065,
  );
  beam.rotation.set(
    -Math.atan2(dy, Math.hypot(dx, dz)),
    Math.atan2(dx, dz),
    0,
    "YXZ",
  );
}

function lamp(a, x, y, color) {
  box(a, color, x, y + 0.08, 0, 0.68, 0.18, 0.68);
  luminous(box(a, 0xffe894, x, y + 0.49, 0, 0.48, 0.68, 0.48));
  for (const s of sides)
    box(a, color, x + s * 0.25, y + 0.49, -0.22, 0.06, 0.71, 0.06);
  box(a, color, x, y + 0.9, 0, 0.75, 0.16, 0.75);
  cyl(a, honey, x, y + 1.08, 0, 0.1, 0.26);
}

// Riveted portal and knee braces on the farm's red through-truss.
function truss(a, n) {
  box(a, red, 0, 9.09, 0, 17, 0.58, 0.49);
  for (const s of sides) {
    box(a, scarlet, s * 6.95, 7.83, 0, 0.34, 3.69, 0.38).rotation.z = s * 0.8;
    box(a, red, s * 7.95, 9.04, -0.29, 1.18, 0.88, 0.14);
    if (n === -5 || n === 5) {
      for (const x of [7.59, 8.31])
        for (const y of [8.82, 9.24])
          cyl(a, iron, s * x, y, -0.38, 0.081, 0.09, "z");
    }
  }
  if (n === -5 || n === 5) {
    box(a, scarlet, 0, 10.61, 0, 16.83, 0.23, 0.24);
    for (let j = -7; j < 8; j++)
      box(a, red, j, 9.86, 0, 0.15, 1.84, 0.19).rotation.z =
        (j % 2 ? 1 : -1) * 0.57;
    box(a, red, 0, 9.86, -0.18, 1.85, 1.85, 0.24).rotation.z = Math.PI / 4;
    box(a, honey, 0, 9.86, -0.35, 1.29, 1.29, 0.15).rotation.z = Math.PI / 4;
  }
}

// The timber gateways have braced corners and a drooping string of pennants.
function ranch(a) {
  box(a, oak, 0, 9.44, 0, 18.58, 0.58, 0.62);
  for (const s of sides) {
    box(a, oak, s * edge, 4.83, 0, 0.64, 9.89, 0.64);
    box(a, oak, s * 6.95, 8.12, 0, 0.4, 3.68, 0.44).rotation.z = s * 0.79;
    for (const y of [6.78, 8.93, 9.73])
      box(a, iron, s * edge, y, 0, 0.75, 0.18, 0.74);
  }
  const sag = (x) => 7.47 + x * x * 0.031;
  for (let j = -7; j <= 7; j++) {
    const rise = sag(j + 0.5) - sag(j - 0.5);
    box(a, iron, j, sag(j), 0, 1.15, 0.058, 0.057).rotation.z = Math.atan(rise);
    const paint = [scarlet, cream, 0x099987, honey][(j + 7) % 4];
    box(a, paint, j, sag(j) - 0.315, 0, 0.55, 0.55, 0.08).rotation.z =
      Math.PI / 4;
  }
}

export function prairieBridge({ id, route, at, world, bridge }) {
  const { center, half } = bridge,
    d = (n) => center + (n * half) / 6;
  const timber = id === 5,
    paint = { 0: red, 1: spruce, 4: blue, 5: oak }[id];
  const water = route.frame(center).pos.y - 4.3;
  const arch = (n) => 1.1 + 10.8 * (1 - (n / 6) ** 2);
  const pony = (n) => 1.3 + 2.26 * Math.sin((Math.PI * (Math.abs(n) % 6)) / 6);

  for (let n = -6; n <= 6; n++) {
    const a = at(d(n)),
      end = Math.abs(n) === 6;
    box(a, paint, 0, -0.61, 0, 17.25, 0.49, 0.45);
    if (n % 3 === 0) {
      const h = route.frame(d(n)).pos.y - water + 0.48;
      for (const s of sides) {
        if (timber) {
          for (const x of [3, 7.46])
            cyl(a, oak, s * x, -h / 2 - 0.48, 0, 0.33, h);
          box(
            a,
            oak,
            5.28 * s,
            -h / 2,
            0,
            0.36,
            0.38,
            Math.hypot(h - 1, 4.46),
          ).rotation.set(-Math.atan2(h - 1, 4.46), (s * Math.PI) / 2, 0, "YXZ");
        } else {
          box(a, stone, s * 6.9, -h / 2 - 0.48, 0, 1.48, h, 1.31);
          box(a, stone, s * 6.9, -1.05, 0, 2.43, 0.67, 1.94);
        }
      }
    }
    if (id === 0 && n % 2) truss(a, n);
    if (id === 4 && Math.abs(n) <= 2 && n % 2 === 0) {
      box(a, blue, 0, arch(n) - 0.21, 0, 16.67, 0.39, 0.41);
      for (const s of sides) {
        box(a, blue, edge * s, arch(n) - 1.18, 0, 0.27, 2.46, 0.31);
        box(
          a,
          honey,
          s * 6.89,
          arch(n) - 1.16,
          0,
          0.23,
          3.29,
          0.27,
        ).rotation.z = s * 0.92;
      }
    }
    if (timber && end) ranch(a);
    for (const s of sides) {
      const x = s * edge;
      if (end && !timber) {
        box(a, stone, x, 1.1, 0, 1.13, 2.32, 1.18);
        box(a, paint, x, 2.29, 0, 1.26, 0.21, 1.28);
        lamp(a, x, 2.36, paint);
      }
      box(a, paint, x, 0.74, 0, 0.36, 1.55, 0.37);
      if (id === 0 && !end) {
        box(a, red, x, 4.6, 0, 0.44, 9.22, 0.4);
        for (const y of [1.41, 8.85])
          box(a, scarlet, x, y, 0, 0.72, 0.72, 0.61);
      }
      if (id === 1 && !end) {
        const h = n % 3 === 0 ? 4.25 : pony(n);
        box(a, spruce, x, h / 2, 0, 0.26, h, 0.34);
        if (n % 3 === 0) {
          box(a, stone, x, h / 2, 0, 0.85, h, 0.87);
          box(a, spruce, x, 3.63, 0, 1, 0.42, 1);
          lamp(a, x, h, spruce);
        }
      }
      if (id === 4 && !end)
        box(a, cream, x, arch(n) / 2, 0, 0.093, arch(n), 0.093);
      if (timber && !end) {
        box(a, stone, x, 1.55, 0, 0.42, 0.15, 0.43);
        if (n % 3 === 0) lamp(a, x, 1.59, iron);
      }
      if (n === 6) continue;
      // In a track frame local +X points against the route's side vector.
      const p = route.frame(d(n), -x).pos,
        q = route.frame(d(n + 1), -x).pos;
      const join = (h1, h2, color, w, h) =>
        girder(world, p, q, h1, h2, color, w, h);
      join(-0.43, -0.43, paint, 0.54, 0.76);
      const panel = group(world);
      panel.userData.breakable = timber ? "wood" : "rail";
      panel.userData.girders = true;
      girder(panel, p, q, 0.45, 0.45, paint, 0.21);
      girder(panel, p, q, 1.26, 1.26, timber ? 0xc18149 : paint, 0.27, 0.21);
      if (id === 0) {
        const low = Math.abs(n) === 6 ? 1.45 : 9.09,
          high = n === 5 ? 1.45 : 9.09;
        join(low, high, scarlet, 0.42);
        if (n !== -6 && n !== 5)
          join(n < 0 ? 9 : 1.38, n < 0 ? 1.38 : 9, red, 0.25);
      }
      if (id === 1) {
        join(pony(n), pony(n + 1), spruce, 0.29);
        join(pony(n) - 0.19, pony(n + 1) - 0.19, honey, 0.19, 0.085);
        join(n % 2 ? pony(n) : 1.18, n % 2 ? 1.18 : pony(n + 1), spruce, 0.18);
      }
      if (id === 4) {
        join(arch(n), arch(n + 1), blue, 0.5);
        join(arch(n) + 0.39, arch(n + 1) + 0.39, honey, 0.38, 0.25);
      }
      if (timber) girder(panel, p, q, n % 2 ? 0.18 : 1.35, n % 2 ? 1.35 : 0.18, oak, 0.19);
    }
  }
}
