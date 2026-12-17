import * as T from "three";
import { box, cyl, ball, group, luminous } from "./scenery-parts.js";
import { beam, frontage, vault } from "./landmark-parts.js";

const cream = 0xffefd3, blue = 0x265573, bronze = 0x854029, ink = 0x20233b;
const sides = [-1, 1];
const light = (...args) => luminous(box(...args));

function brick(a, paint, ...dimensions) {
  box(a, paint, ...dimensions).userData.surface = "brick";
}

function pitchedRoof(a, tile, x, y, z, w, h, d) {
  const span = Math.hypot(h, d / 2);
  for (const s of sides) {
    const slope = group(a, x, y + h / 2, z + s * d / 4);
    slope.rotation.x = s * Math.atan2(2 * h, d);
    box(slope, tile, 0, 0, 0, w, 0.34, span);
    for (let k = 0; k <= w; k++)
      box(slope, 0xcf6946, k - w / 2, 0.19, 0, 0.14, 0.13, span);
    box(slope, bronze, 0, -0.19, s * (span / 2 - 0.26), w, 0.38, 0.49);
  }
  cyl(a, bronze, x, y + h + 0.11, z, 0.28, w + 0.43, "x");
}

// The Santa Fe depot on Kiowa's Railroad Avenue. White gypsum walls,
// Mission-style curved parapets and a long shade line over the platform.
export function kiowaDepot(a, s, sign) {
  const b = frontage(a, s);
  box(b, 0xa59576, 0, 0.32, 0, 38, 0.92, 16.5);
  box(b, cream, 0, 3.58, 0, 33, 6.14, 11);
  box(b, bronze, 0, 1.07, 0, 33.16, 0.82, 11.17);
  pitchedRoof(b, 0xa94027, 0, 6.04, 0, 32, 2.48, 15);
  for (const side of sides) {
    const wing = group(b);
    wing.rotation.y = side * Math.PI / 2;
    box(wing, cream, 0, 6.55, -16.58, 10.45, 4.04, 0.44);
    cyl(wing, cream, 0, 8.38, -16.58, 2.88, 0.5, "z");
    cyl(wing, bronze, 0, 8.38, -16.6, 1.72, 0.55, "z");
    cyl(wing, cream, 0, 8.38, -16.67, 1.47, 0.52, "z");
    for (let j = 0; j < 12; j++) {
      const dial = group(wing, 0, 8.38, -16.96);
      dial.rotation.z = j * Math.PI / 6;
      box(dial, ink, 0, 1.18, 0, 0.085, 0.31, 0.08);
    }
    beam(wing, ink, 0, 8.38, -17, 0.73, 8.91, -17, 0.14);
    beam(wing, ink, 0, 8.38, -17, -0.69, 9.31, -17, 0.11);
    sign(wing, "KIOWA", 0, 5.3, -16.91, 8.6, 1.82, "#512e27");
    box(wing, bronze, 0, 2.37, -16.89, 3.08, 3.31, 0.17);
  }
  box(b, bronze, 0, 5.21, -7, 33, 0.41, 3.65);
  for (let j = -4; j <= 4; j++) {
    const x = j * 3.61;
    box(b, bronze, x, 2.88, -5.64, 2.43, 3.58, 0.29);
    box(b, j ? blue : 0xa23628, x, 2.86, -5.8, 2.11, 3.31, 0.14);
    box(b, cream, x, 2.93, -5.91, 0.09, 3.26, 0.1);
    box(b, cream, x, 3.21, -5.91, 2.17, 0.09, 0.1);
    if (j % 2) {
      box(b, bronze, x, 2.95, -8.04, 0.37, 4.6, 0.37);
      for (const dir of sides)
        beam(b, bronze, x, 3.8, -8.04, x + dir * 1.66, 5.02, -8.04, 0.21);
    }
  }
  sign(b, "SANTA FE", 0, 5.45, -8.93, 8.24, 1.53, "#9f241d");
}

export function aviationMuseum(a, s, sign) {
  const b = frontage(a, s);
  const buff = 0xeac18b, fascia = 0xc79468, teal = 0x338584;
  brick(b, buff, 0, 4.42, 0, 43, 9.32, 14);
  brick(b, buff, 0, 10.61, 1.44, 27, 3.39, 10);
  for (let j = -7; j <= 7; j++) {
    const x = j * 2.75;
    for (let k = 0; k < 3; k++) {
      if (k === 2 && Math.abs(j) > 4) continue;
      const z = k === 2 ? -3.66 : -7.08, y = 2.65 + k * 3.97;
      box(b, blue, x, y, z, 1.42, 2.23, 0.16);
      box(b, 0x84acc5, x, y, z - 0.12, 0.064, 2.26, 0.11);
      for (const h of [-0.45, 0.45]) box(b, 0x84acc5, x, y + h, z - 0.12, 1.4, 0.08, 0.11);
      box(b, fascia, x, y - 1.21, z, 1.79, 0.23, 0.64);
    }
  }
  for (const end of sides) {
    const wing = group(b);
    wing.rotation.y = end * Math.PI / 2;
    for (const x of [-4.53, 4.53]) {
      box(wing, fascia, x, 4.59, -21.58, 2.42, 8.81, 0.28);
      for (let i = -1; i <= 1; i++)
        box(wing, blue, x + i * 0.61, 5.19, -21.73, 0.36, 5.79, 0.24);
    }
    for (let j = 0; j < 4; j++)
      box(wing, teal, 0, 6.2 - j * 0.49, -21.69, 5.91 - j, 0.29, 0.34);
    cyl(wing, fascia, 0, 5.53, -22.01, 1.51, 0.28, "z");
    cyl(wing, blue, 0, 5.53, -22.24, 1.24, 0.31, "z");
    for (let j = 0; j < 3; j++) {
      const prop = group(wing, 0, 5.53, -22.45);
      prop.rotation.z = Math.PI * j * 2 / 3;
      ball(prop, cream, 0, 0.54, 0, 0.15, 0.57, 0.11);
    }
  }
  // A curved entrance bay, stepped wings and the offset glass control cab.
  cyl(b, buff, 0, 6.6, -4.45, 6.57, 13.7).userData.surface = "brick";
  for (const y of [4.37, 13.38]) cyl(b, fascia, 0, y, -4.45, 6.72, 0.29);
  for (let i = -3; i <= 3; i++) {
    const panel = group(b, 0, 0, -4.45);
    panel.rotation.y = i * 0.317;
    for (const y of [2.33, 6.48, 10.46]) {
      box(panel, blue, 0, y, -6.57, 1.23, 2.53, 0.21);
      for (let j = -1; j <= 1; j++)
        box(panel, 0x8cb8ce, 0, y + j * 0.61, -6.71, 1.24, 0.065, 0.11);
    }
  }
  const cab = group(b, 14.3, 0, 0);
  brick(cab, buff, 0, 8.5, 0, 6.3, 17, 8.2);
  for (let i = -1; i <= 1; i++)
    for (const y of [10.8, 14.4]) box(cab, blue, i * 1.8, y, -4.16, 1.05, 2.24, 0.2);
  box(cab, bronze, 0, 17, 0, 8.61, 0.44, 10);
  for (let i = 0; i < 4; i++) {
    const wall = group(cab);
    wall.rotation.y = Math.PI * i / 2;
    box(wall, blue, 0, 18.79, -3.53, 7.09, 3.36, 0.26).rotation.x = -0.19;
    for (let j = -2; j <= 2; j++)
      beam(wall, cream, j * 1.6, 17.2, -3.27, j * 1.92, 20.31, -3.9, 0.11);
  }
  box(cab, teal, 0, 20.46, 0, 8.62, 0.41, 8.62);
  cyl(cab, ink, 0, 22.48, 0, 0.12, 4);
  luminous(ball(cab, 0xff352f, 0, 24.56, 0, 0.24));
  box(b, fascia, 0, 4.95, -10.14, 17, 2, 2.5);
  sign(b, "KANSAS AVIATION MUSEUM", 0, 4.97, -11.43, 16.74, 1.89, "#21455d");
}

export function towneWest(a, s, sign) {
  // A fictional after-hours version of the shopping centre's roadside sign.
  const b = frontage(a, s);
  b.rotation.y += s * 0.91;
  box(b, 0x4b315d, 0, 0.6, 0, 15, 1.2, 4.54);
  for (const side of sides) {
    box(b, 0x3a2944, side * 5.32, 8, 0, 1.18, 16, 1.7);
    light(b, 0x51ffcc, side * 5.32, 6.55, -0.91, 0.21, 11, 0.16);
  }
  box(b, 0x553756, 0, 14.8, 0, 16, 5.34, 1.7);
  cyl(b, 0x653763, 0, 16.37, 0, 4.67, 1.57, "z");
  for (let i = 0; i < 7; i++) {
    const r = 4.13 - i * 0.25;
    const h = (i + 1) * 0.43;
    light(b, i > 3 ? 0xffbc58 : 0xff598f, 0, 17 + h, -0.85, r * 2, 0.27, 0.21);
  }
  sign(b, "Towne West Square", 0, 14.73, -0.92, 15.6, 4.84, "#563350");
  for (const [i, text] of ["CINEMA", "FOOD COURT", "ARCADE"].entries()) {
    box(b, 0x30283e, 0, 10.61 - i * 2.34, 0, 10, 2.18, 0.84);
    sign(b, text, 0, 10.61 - i * 2.34, -0.45, 9.24, 1.81, i === 1 ? "#2d2342" : "#177478");
  }
}

export function explorationPlace(a, s, sign) {
  const b = frontage(a, s);
  const concrete = 0xb3bdc8;
  // Two curved exhibit halls and a narrow glass link over the reflecting pool.
  box(b, 0x4899c8, 0, 0, 0, 45, 0.6, 21).userData.surface = "water";
  box(b, 0x7a828e, 0, 0.31, -10.5, 45, 0.23, 0.64);
  const pavilion = group(b, 9, 0, 0);
  box(pavilion, 0x34637a, 0, 3.18, 0, 20, 6.34, 14);
  for (let i = 0; i < 10; i++) {
    const u = (i + 0.5) / 10, top = 6.29 + 7.24 * u * u;
    const x = 20 * u - 10;
    box(pavilion, i % 3 ? 0xf3bc74 : 0x6298a3, x, top / 2, -7.13, 1.89, top, 0.23);
    box(pavilion, 0x3f5660, x - 1, top / 2, -7.32, 0.11, top, 0.18);
    box(pavilion, concrete, x, top / 2, 0.43, 2.01, top + 0.51, 13.27);
  }
  vault(pavilion, 20, 14.48, 6.26, 4.33, 7.28, 0xbde0ee, 14);
  // The end of the glazed wing is the first view of the science museum.
  const entry = group(pavilion, 10.08, 0, 0);
  entry.rotation.y = -Math.PI / 2;
  box(entry, 0x305574, 0, 7.41, 0, 13.84, 11.45, 0.16);
  for (let i = -4; i <= 4; i++)
    box(entry, concrete, i * 1.61, 7.41, -0.17, 0.085, 11.45, 0.13);
  for (let j = 0; j < 3; j++)
    box(entry, concrete, 0, 4.62 + j * 2.76, -0.17, 13.84, 0.087, 0.13);
  const ring = new T.TorusGeometry(3.74, 0.12, 6, 44);
  for (let i = 0; i < 3; i++) {
    const orbit = new T.Mesh(ring, new T.MeshBasicMaterial({color: [0x6aeeff, 0xffaa54, 0xfff6c3][i]}));
    orbit.position.set(0, 8.17, -0.74 - 0.11 * i);
    orbit.scale.y = 0.38;
    orbit.rotation.z = i * Math.PI / 3;
    entry.add(orbit);
  }
  luminous(ball(entry, 0xff7f2c, 0, 8.17, -1.36, 0.88));
  sign(entry, "EXPLORATION PLACE", 0, 2.99, -0.34, 12.66, 1.97, "#16334a");
  const hall = group(b, -12, 0, 0);
  cyl(hall, concrete, 0, 4.7, 0, 8.2, 9.53).userData.surface = "stone";
  for (let i = 0; i < 7; i++)
    cyl(hall, 0x7c8e9e, 0, 0.64 + i * 1.33, 0, 8.28, 0.099);
  ball(hall, 0x8096b5, 0, 9.29, 0, 8.39, 4.88, 8.39);
  box(b, blue, -5, 3.34, -6.3, 14, 4.03, 3.04);
  box(b, concrete, -5, 5.47, -6.3, 14.35, 0.45, 3.65);
  for (let x = -10; x <= 1; x++)
    light(b, 0xffc272, x, 3.29, -7.86, 0.89, 3.53, 0.11);
  box(b, 0x16334a, 4, 4, -8.21, 18, 2.77, 0.78);
  sign(b, "EXPLORATION PLACE", 4, 4, -8.62, 17.5, 2.54, "#16334a");
}

export function centuryII(a, s, sign) {
  const b = frontage(a, s);
  cyl(b, 0xb89567, 0, 4.14, 0, 12.4, 8.71);
  cyl(b, 0x315571, 0, 4.45, 0, 12.56, 7.1);
  for (let i = 0; i < 40; i++) {
    const stanchion = group(b);
    stanchion.rotation.y = i * Math.PI / 20;
    box(stanchion, 0xe1c59b, 0, 4.49, -12.89, 0.69, 9.35, 1.28);
    box(stanchion, 0xf3dbac, 0, 8.79, -12.89, 1.4, 0.88, 1.38);
    if (i % 4 === 2) light(stanchion, 0xffae53, 0, 4.16, -13.56, 0.16, 7, 0.11);
  }
  cyl(b, 0x986344, 0, 9.64, 0, 13.81, 1.14);
  ball(b, 0x2c99e6, 0, 10.19, 0, 13.77, 3.12, 13.77);
  cyl(b, cream, 0, 10.21, 0, 13.92, 0.22);
  box(b, 0x976345, 0, 5.85, -13.16, 11, 2, 2.95);
  sign(b, "CENTURY II", 0, 5.85, -14.67, 10.68, 1.84, "#976345");
}

// Buster's porch and hitching rail on Sun City's Main Street.
export function hitchingRail(a, side) {
  const fence = group(a, 6.11 * side, 0, -11.79);
  for (const x of [-3.12, 0, 3.12]) cyl(fence, bronze, x, 0.85, 0, 0.14, 1.75);
  cyl(fence, 0xa06836, 0, 1.41, 0, 0.13, 6.74, "x");
  for (const s of sides) {
    const horse = group(fence, s * 1.52, 0, -2.56);
    horse.scale.setScalar(s < 0 ? 1.18 : 1.32);
    horse.rotation.y = s * -0.35;
    const coat = s < 0 ? 0xb95d32 : 0xe9d3a3;
    const mane = s < 0 ? 0x481f22 : 0x8c451c;
    ball(horse, coat, 0, 1.37, -0.03, 0.47, 0.54, 1.03);
    ball(horse, coat, 0, 1.49, -0.73, 0.46, 0.49, 0.51);
    ball(horse, coat, 0, 1.83, 0.84, 0.32, 0.78, 0.39).rotation.x = 0.49;
    ball(horse, mane, 0, 1.97, 0.64, 0.17, 0.64, 0.26).rotation.x = 0.51;
    ball(horse, coat, 0, 2.28, 1.37, 0.26, 0.31, 0.56).rotation.x = 0.55;
    ball(horse, mane, 0, 2.06, 1.74, 0.24, 0.21, 0.19);
    ball(horse, mane, 0, 1.16, -1.31, 0.14, 0.78, 0.21).rotation.x = 0.29;
    ball(horse, 0x394e79, 0, 1.74, -0.11, 0.51, 0.28, 0.51);
    ball(horse, bronze, 0, 1.95, -0.12, 0.45, 0.18, 0.46);
    for (const leg of sides) {
      const x = leg * 0.26;
      ball(horse, ink, x * 0.9, 2.39, 1.43, 0.045);
      cyl(horse, coat, x * 0.58, 2.62, 1.09, 0.096, 0.39, "y", 0.01).rotation.z = -leg * 0.23;
      for (const end of sides) {
        const hip = end * 0.66, knee = hip - (end < 0 ? 0.18 : -0.04);
        const ankle = hip + leg * 0.1;
        beam(horse, coat, x, 1.45, hip, x, 0.61, knee, 0.23);
        beam(horse, coat, x, 0.65, knee, x, 0.17, ankle, 0.14);
        cyl(horse, ink, x, 0.109, ankle + 0.03, 0.146, 0.22, "y", 0.11);
      }
    }
  }
}
