import { box, cyl, group, luminous } from "./scenery-parts.js";

const sides = [-1, 1];
const ink = 0x172a42,
  cream = 0xfff0c8,
  amber = 0xffb41c;
const light = (a, ...args) => luminous(box(a, ...args));

// A freight crossing above the Old Town descent. Locomotive and ribbed
// boxcars sit on the rails, with the supports outside the racing surface.
function freight(a, sign) {
  const steel = 0x394c59,
    red = 0xbe3625;
  for (const s of sides) {
    box(a, 0x974332, s * 9, 3.8, 0, 1.9, 8.1, 5.5).userData.surface = "brick";
    for (const h of [0.42, 6.8, 7.62])
      box(a, 0xd2ac85, s * 9, h, 0, 2.24, 0.48, 5.94);
    box(a, ink, s * 8.93, 4.05, -2.92, 0.92, 2.55, 0.46);
    for (let j = 0; j < 3; j++) {
      const lamp = cyl(
        a,
        j === 0 ? amber : 0x3a4750,
        s * 8.93,
        3.25 + j * 0.79,
        -3.17,
        0.31,
        0.13,
        "z",
      );
      if (!j) luminous(lamp);
    }
    box(a, steel, 0, 8.15, s * 1.15, 27, 0.21, 0.16);
    for (const h of [7.05, 7.96]) box(a, ink, 0, h, s * 2.11, 27, 0.18, 0.44);
  }
  box(a, steel, 0, 7.53, 0, 27, 0.93, 4.18);
  for (let j = -12; j <= 12; j++) {
    box(a, ink, j, 7.53, -2.14, 0.1, 0.79, 0.12);
    if (j % 2) light(a, cream, j, 7.5, -2.23, 0.43, 0.12, 0.09);
  }
  for (const car of [-1, 0, 1]) {
    const b = group(a, car * 9, 0, 0);
    // Protect the locomotive, bridge deck and brick piers.
    if (car) b.userData.breakable = "wagon";
    box(b, ink, 0, 9.12, 0, 8.84, 0.41, 3.19);
    for (const x of [-3.37, -2.32, 2.32, 3.37]) {
      cyl(b, ink, x, 8.69, 0, 0.53, 2.88, "z");
      cyl(b, steel, x, 8.69, -1.47, 0.29, 0.12, "z");
    }
    if (car) {
      box(b, car === 1 ? 0x18898a : 0xc15323, 0, 11, 0, 8.52, 3.47, 3.22);
      for (let j = -9; j <= 9; j++)
        box(
          b,
          car === 1 ? 0x12706f : 0x8c391c,
          j * 0.45,
          11,
          -1.65,
          0.09,
          3.41,
          0.12,
        );
      box(b, steel, 0, 12.78, 0, 8.66, 0.19, 3.39);
      continue;
    }
    box(b, red, 0, 10.39, 0, 8.41, 2.25, 3.25);
    box(b, red, -2.31, 11.73, 0, 2.21, 2.03, 3.25);
    box(b, ink, -2.31, 12.78, 0, 2.74, 0.21, 3.48);
    for (const x of [-2.79, -1.83])
      box(b, ink, x, 12.03, -1.64, 0.83, 1.01, 0.11);
    box(b, amber, 0, 9.58, -1.67, 8.41, 0.27, 0.12);
    box(b, steel, 1.63, 11.68, 0, 4.69, 0.37, 2.82);
    for (const x of [0.1, 2.08]) cyl(b, ink, x, 12.21, 0, 0.34, 0.9);
    sign(b, "SANTA FE", 1.25, 10.71, -1.67, 5.32, 1.29, "#a52025");
  }
}

// Paired bowstrings on the river crest. Each chord uses the true distance
// on its side of the bend so the outside rail stays connected.
function bowstrings(route, at) {
  const teal = 0x126672,
    jade = 0x219b97;
  const rise = (n) => 1.2 + 12 * (1 - (n / 10) ** 2);
  for (const s of sides) {
    for (let n = -10; n <= 10; n++) {
      const d = 380 + 4 * n,
        x = s * 8,
        h = rise(n),
        a = at(d, x);
      box(a, teal, 0, 0.63, 0, 0.22, 1.51, 0.22);
      if (n % 2 === 0) {
        box(a, teal, 0, h / 2, 0, 0.15, h, 0.15);
        light(a, 0xffdb8b, 0, h, -0.25, 0.18, 0.26, 0.16);
      }
      if (Math.abs(n) === 10) {
        box(a, 0xebd3ac, 0, 1.05, 0, 1, 2.3, 1);
        box(a, teal, 0, 2.22, 0, 1.23, 0.24, 1.23);
        light(a, cream, 0, 2.71, 0, 0.62, 0.82, 0.62);
      }
      if (n === 10) continue;
      const span = route.frame(d, x).pos.distanceTo(route.frame(d + 4, x).pos);
      const next = rise(n + 1),
        diff = next - h;
      const mid = at(d + 2, x);
      const panel = group(mid);
      panel.userData.breakable = "rail";
      box(panel, teal, 0, 0.44, 0, 0.56, 0.8, span + 0.1);
      box(panel, jade, 0, 1.34, 0, 0.29, 0.18, span + 0.1);
      for (const [offset, color, w] of [
        [0, teal, 0.53],
        [0.42, jade, 0.22],
        [0.63, 0xffd172, 0.1],
      ]) {
        const rib = box(
          mid,
          color,
          0,
          h + diff / 2 + offset,
          0,
          w,
          w,
          Math.hypot(span, diff) + 0.18,
        );
        rib.rotation.x = -Math.atan2(diff, span);
        if (offset === 0.63) luminous(rib);
      }
    }
  }
}

// Towne West's phantom parking level, with gaps in the roof letting
// moonlight through and a broken run of fluorescent fixtures.
function garage(at, sign) {
  const concrete = 0x594e68,
    dark = 0x312741,
    pink = 0xff47c0,
    mint = 0x36ffe0;
  for (let j = -3; j <= 3; j++) {
    const a = at(2420 + j * 10);
    box(a, concrete, 0, 8.38, 0, 19, 1.2, 1.14);
    if (j === -3) box(a, dark, 0, 9.27, 2.7, 19.5, 0.72, 5.4);
    else if (j !== 1 && j !== -2) box(a, dark, 0, 9.27, 0, 19.5, 0.72, 10.9);
    for (const s of sides) {
      box(a, concrete, 8.46 * s, 4.1, 0, 1.25, 8.2, 1.74);
      box(a, dark, 8.46 * s, 1.74, 0, 1.35, 3.56, 1.81);
      for (const z of [-2.825, 2.825]) {
        const panel = group(a, 8.37 * s, 0, z);
        panel.userData.breakable = "rail";
        box(panel, concrete, 0, 0.47, 0, 0.85, 0.98, 5.65);
        light(panel, j % 2 ? mint : pink, -0.49 * s, 0.84, 0, 0.11, 0.09, 5.65);
      }
      for (let k = 0; k < 3; k++)
        light(
          a,
          j % 2 ? mint : pink,
          8.46 * s,
          1.6 + k * 0.68,
          -0.948,
          1,
          0.23,
          0.09,
        ).rotation.z = s * 0.41;
      box(a, dark, 4.44 * s, 7.72, 0, 4.24, 0.29, 0.92);
      if (j * s !== 2)
        light(a, j % 2 ? 0xd4ffff : mint, 4.44 * s, 7.52, 0, 3.96, 0.12, 0.58);
    }
    if (j === -3) {
      box(a, dark, 0, 8.9, -0.68, 18.98, 3.25, 0.55);
      sign(a, "LEVEL 13", 0, 8.88, -1, 9.67, 2.61, "#ab126d");
      for (const s of sides) {
        light(a, mint, 6.66 * s, 8.42, -1, 0.28, 1.41, 0.15);
        for (const t of sides)
          light(
            a,
            mint,
            6.66 * s + 0.32 * t,
            8.1,
            -1,
            0.23,
            0.99,
            0.12,
          ).rotation.z = -t * 0.78;
        for (const h of [7.47, 10.32])
          light(a, pink, 5.06 * s, h, -1, 8.41, 0.12, 0.12);
      }
    }
  }
}

// A full-size nacelle hanging from the assembly gantry above the descent.
function assembly(a, sign) {
  const metal = 0xa6bacb,
    cobalt = 0x154da0;
  for (const z of [-3, 3]) {
    box(a, amber, 0, 14.23, z, 19.1, 1.44, 0.73);
    for (const y of [13.49, 15.01]) box(a, ink, 0, y, z, 19.1, 0.18, 0.92);
  }
  for (const s of sides) {
    for (const z of [-3, 3]) {
      box(a, amber, s * 8.96, 7.3, z, 0.87, 14.91, 0.86);
      box(a, ink, s * 8.96, 1.22, z, 1.39, 2.47, 1.43);
      for (let k = 0; k < 4; k++)
        box(
          a,
          amber,
          s * 8.96,
          0.42 + 0.52 * k,
          z - 0.76,
          1.04,
          0.22,
          0.09,
        ).rotation.z = -s * 0.41;
    }
    for (let j = 0; j < 3; j++)
      box(a, amber, s * 8.96, 3.22 + 4 * j, 0, 0.42, 0.39, 7.29).rotation.x =
        (j % 2 ? 1 : -1) * 0.58;
    box(a, ink, s * 8.96, 13.44, 0, 1.1, 0.43, 8.1);
    for (let j = 0; j < 3; j++)
      light(a, 0x4ce3ff, s * 8.48, 4.29 + j * 2.43, -3.42, 0.23, 1.12, 0.19);
    for (const z of [-1.57, 1.57])
      box(a, ink, s * 1.42, 12.92, z, 0.11, 2.8, 0.11);
    box(a, ink, s * 1.42, 14.25, 0, 0.54, 1.02, 6.41);
  }
  sign(a, "FINAL ASSEMBLY", 0, 14.21, -3.47, 9, 1.18, "#183d78");
  const fan = group(a, 0, 10.17, 0);
  cyl(fan, cobalt, 0, 0, 0, 2.7, 4.6, "z", 2.18);
  cyl(fan, metal, 0, 0, -2.36, 2.73, 0.29, "z");
  cyl(fan, ink, 0, 0, -2.56, 2.45, 0.19, "z");
  for (let j = 0; j < 22; j++) {
    const b = group(fan);
    b.rotation.z = (Math.PI * j) / 11;
    box(b, 0x53697b, 0, 1.39, -2.72, 0.29, 1.9, 0.18).rotation.z = 0.25;
  }
  cyl(fan, metal, 0, 0, -2.87, 0.55, 0.61, "z", 0.71);
  cyl(fan, cobalt, 0, 0, -3.23, 0.22, 0.19, "z", 0.55);
}

export function airWorks({ id, route, at, sign }) {
  if (id === 2) freight(at(1340), sign);
  if (id === 6) bowstrings(route, at);
  if (id === 7) garage(at, sign);
  if (id === 8) assembly(at(1385), sign);
}
