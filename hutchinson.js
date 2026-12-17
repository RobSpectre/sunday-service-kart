import * as T from "three";
import { box, group, cyl, ball, luminous } from "./scenery-parts.js";
import { beam, frontage } from "./landmark-parts.js";

const ink = 0x172538,
  steel = 0x7895b7,
  glass = 0x274669,
  porcelain = 0xecf6ff;
const copper = 0xb76042,
  blue = 0x163e81,
  aqua = 0x5dfbff,
  gold = 0xffce46;
const sides = [-1, 1],
  light = (...args) => luminous(box(...args));
const lamp = (...args) => luminous(ball(...args));

function orbit(a, x, y, z, scale) {
  const b = group(a, x, y, z);
  b.scale.setScalar(scale);
  lamp(b, 0xff902d, 0, 0, 0, 1.8);
  const ring = new T.TorusGeometry(3.42, 0.108, 8, 62);
  for (let i = 0; i < 2; i++) {
    const ellipse = new T.Mesh(ring, new T.MeshBasicMaterial({ color: i ? porcelain : aqua }));
    ellipse.rotation.set(0.64, -0.13, i ? 0.74 : -0.74, "ZXY");
    ellipse.scale.x = 1.51;
    b.add(ellipse);
  }
  lamp(b, aqua, 3.63, 2.84, 0, 0.34);
}

// Tall museum exhibits flank the sloping blue entrance canopy. The bright
// sections of checkerboard livery catch the light above the glass lobby.
function exhibit(a, x, z, tall, sign) {
  const b = group(a, x, 0, z);
  b.rotation.y = -0.51;
  b.scale.setScalar(tall ? 1 : 0.73);
  cyl(b, steel, 0, 0.22, 0, 3.75, 1.51);
  cyl(b, porcelain, 0, 15, 0, 2.13, 28);
  for (const y of [1.35, 4.3, 25.7, 28.8]) cyl(b, ink, 0, y, 0, 2.19, 0.55);
  for (let j = 0; j < 20; j++) {
    const patch = group(b);
    patch.rotation.y = (j * Math.PI) / 10;
    box(patch, ink, 0, 26.55 + (j % 2) * 1.44, -2.11, 0.69, 1.44, 0.13);
    if (j % 5 === 0) {
      box(patch, ink, 0, 4, -2.13, 1.02, 5.4, 0.19);
      box(patch, 0xcc3525, 0, 2.88, -2.71, 0.21, 3.62, 1.44).rotation.x = 0.22;
    }
  }
  cyl(b, ink, 0, 30.36, 0, 2.08, 2.51, "y", 1.01);
  cyl(b, steel, 0, 32.31, 0, 1.09, 1.53, "y", 0.67);
  cyl(b, 0xfd5339, 0, 33.35, 0, 0.65, 0.66, "y", 0.25);
  sign(b, "UNITED STATES", 0, 15.23, -2.18, 15.89, 1.15, "#153062");
  if (b.children.at(-1).isMesh) b.children.at(-1).rotation.z = Math.PI / 2;
}

// A suited moonwalker in the plaza, with a gold mirrored visor, fabric
// bellows on the joints, a chest panel, boots and a raised glove.
function moonwalker(a) {
  const white = 0xfffaf4,
    trim = 0xbacadd;
  a.rotation.y = -0.59;
  a.scale.setScalar(1.53);
  box(a, trim, 0, 3.59, 1.14, 2.24, 2.85, 0.98);
  ball(a, white, 0, 3.33, 0, 1.33, 1.74, 1.07);
  cyl(a, steel, 0, 4.58, 0, 1.09, 0.22);
  ball(a, white, 0, 5.65, 0, 1.39, 1.44, 1.36);
  ball(a, ink, 0, 5.68, -0.65, 1.22, 1.16, 0.99);
  ball(a, 0xef8e1b, 0, 5.69, -0.81, 1.16, 1.07, 0.94);
  lamp(a, 0xffdf98, 0.32, 6.12, -1.59, 0.48, 0.11, 0.082);
  box(a, trim, 0, 3.62, -0.97, 1.47, 0.92, 0.42);
  box(a, blue, 0, 3.62, -1.23, 1.26, 0.68, 0.11);
  for (let j = -2; j <= 2; j++) lamp(a, j % 2 ? gold : aqua, j * 0.21, 3.52, -1.31, 0.069);
  for (const side of sides) {
    const boot = group(a, side * 0.68, 0, 0);
    ball(boot, white, 0, 1.41, 0, 0.62, 1.38, 0.65);
    for (let i = 0; i < 4; i++) cyl(boot, i === 3 ? 0xdb392a : trim, 0, 1.21 + i * 0.14, 0, 0.67, 0.1);
    ball(boot, trim, 0, 0.42, -0.24, 0.68, 0.52, 0.98);
    const arm = group(a, side * 1.05, 4.25, 0);
    arm.rotation.z = side > 0 ? 2.42 : -0.49;
    ball(arm, white, 0, -1.02, 0, 0.54, 1.3, 0.54);
    for (let i = 0; i < 3; i++) cyl(arm, i === 2 ? 0xd63525 : trim, 0, -0.87 - i * 0.13, 0, 0.57, 0.09);
    cyl(arm, steel, 0, -1.92, 0, 0.48, 0.23);
    ball(arm, white, 0, -2.41, -0.03, 0.48, 0.6, 0.51);
    ball(arm, white, -0.32, -2.29, -0.32, 0.24, 0.33, 0.27);
  }
}

function cosmosphere(a, s, sign) {
  const b = frontage(a, s);
  box(b, 0x91a5ba, 0, -0.68, -3, 81, 2.48, 43);
  box(b, copper, 0, 6.47, 0, 63, 13.33, 22).userData.surface = "brick";
  box(b, porcelain, 0, 11.57, -11.13, 64, 4.91, 1.24);
  for (let j = -12; j <= 12; j++) {
    const x = j * 2.49;
    for (let k = 0; k < 3; k++) {
      const y = 2.04 + 2.83 * k;
      box(b, k % 2 ? 0x20436a : 0x326293, x, y, -11.19, 2.38, 2.74, 0.41);
      if ((j + k) % 4 === 1) light(b, 0x88cff1, x, y + 1.09, -11.44, 2.28, 0.13, 0.11);
    }
    box(b, steel, x - 1.22, 4.89, -11.47, 0.13, 8.97, 0.34);
  }
  // Panorama dome behind the angled entrance wing.
  const dome = group(b, -16, 0, 1);
  cyl(dome, glass, 0, 8, 0, 13.93, 15.86);
  const cap = new T.SphereGeometry(13.74, 54, 28, 0, Math.PI * 2, 0, Math.PI / 2);
  const m = new T.Mesh(cap, new T.MeshStandardMaterial({ color: 0xcbdbea, roughness: 0.37, metalness: 0.46 }));
  m.position.y = 15.83;
  dome.add(m);
  for (let j = 0; j < 16; j++) {
    const rib = group(dome);
    rib.rotation.y = (j * Math.PI) / 8;
    for (let k = 0; k < 16; k++) {
      const p = (k * Math.PI) / 32,
        q = ((k + 1) * Math.PI) / 32;
      beam(
        rib,
        steel,
        0,
        15.83 + 13.76 * Math.sin(p),
        13.76 * Math.cos(p),
        0,
        15.83 + 13.76 * Math.sin(q),
        13.76 * Math.cos(q),
        0.14,
      );
    }
  }
  luminous(cyl(dome, aqua, 0, 15.67, 0, 14.03, 0.31));
  const wing = group(b, 9, 11.2, -14.5);
  wing.rotation.z = -0.16;
  wing.rotation.x = -0.31;
  box(wing, blue, 0, 0, 0, 46, 1.27, 12);
  for (let i = -14; i <= 14; i++) box(wing, steel, i * 1.53, 0.65, 0, 0.14, 0.26, 11.98);
  light(wing, aqua, 0, -0.42, -6.07, 46, 0.24, 0.14);
  for (const x of [4, 11, 18]) {
    box(b, steel, x, 4, -15, 6.87, 7.71, 7.6);
    for (const j of [-2.39, 0, 2.39]) box(b, glass, x + j, 3.64, -18.89, 2.12, 5.74, 0.32);
    for (const j of [-1, 1]) box(b, porcelain, x + j * 3.4, 4.92, -19.04, 0.29, 9.71, 0.42);
  }
  sign(b, "1100   ENTRANCE", 11, 7.21, -19.28, 19.7, 1.73, "#18396a");
  light(b, porcelain, -9, 13.27, -21.67, 33, 5.06, 0.72);
  sign(b, "COSMOSPHERE", -9, 13.26, -22.11, 32.53, 4.58, "#113e91");
  orbit(b, -28.47, 14.51, -22.62, 1.11);
  for (const x of [-22, 3]) box(b, steel, x, 7.68, -21.65, 0.39, 14.85, 0.37);
  exhibit(b, 24, -15, true, sign);
  exhibit(b, -31, -14, false, sign);
  const pylon = group(b, 33, 0, -15);
  pylon.rotation.y = -0.97;
  box(pylon, blue, 0, 6.67, 0, 4.1, 13.9, 1.28);
  light(pylon, aqua, 0, 9.5, 0, 5.12, 1.02, 1.54);
  orbit(pylon, 0, 14, 0, 0.84);
  box(pylon, blue, 0, 7.95, 0, 15.3, 3.01, 1.39);
  sign(pylon, "COSMOSPHERE", 0, 7.95, -0.72, 15.11, 2.78, "#0a43a2");
  moonwalker(group(b, 17, 0.56, -22));
}

function fox(a, s, sign) {
  const b = frontage(a, s);
  const red = 0xd72836,
    creme = 0xffcf83;
  box(b, 0xbb7041, 0, 9, 0, 29, 18, 16).userData.surface = "brick";
  for (let j = -3; j <= 3; j++) {
    box(b, ink, j * 3.8, 3.17, -8.2, 3.5, 6.23, 0.41);
    box(b, 0x396299, j * 3.8, 2.66, -8.44, 3.02, 4.73, 0.22);
    box(b, creme, j * 3.8, 2.66, -8.6, 0.12, 4.85, 0.15);
    box(b, ink, j * 3.8, 12.38, -8.24, 2.68, 6.22, 0.53);
    for (const v of sides) box(b, creme, j * 3.8 + v * 1.46, 12.48, -8.47, 0.21, 6.99, 0.51);
    light(b, gold, j * 3.8, 15.94, -8.63, 3.26, 0.19, 0.16);
  }
  box(b, red, 0, 7.41, -11, 22, 3.61, 7.3);
  sign(b, "FOX THEATRE", 0, 7.53, -14.74, 20.41, 2.93, "#872226");
  for (const y of [5.72, 9.14])
    for (let j = -17; j <= 17; j++) lamp(b, j % 2 ? gold : porcelain, j * 0.62, y, -14.72, 0.21);
  const blade = group(b, -0.5, 0, -12);
  blade.rotation.y = s * 1.27;
  box(blade, ink, 0, 16.2, 0, 5.21, 17, 1.21);
  for (const side of sides)
    for (let j = 0; j < 3; j++)
      light(blade, j % 2 ? aqua : 0xff4940, side * (2.7 + 0.32 * j), 15.3, 0, 0.19, 20 - j * 2, 0.86);
  // Neon letters facing the arrival lane. A line of bulbs on the marquee
  // carries the light around the corner of the stage.
  const tube = (x, y, u, v) => luminous(beam(blade, 0xffde87, x, y, -0.72, u, v, -0.72, 0.45));
  tube(-1.26, 19.71, -1.26, 23.41);
  tube(-1.26, 23.41, 1.26, 23.41);
  tube(-1.26, 21.91, 0.81, 21.91);
  for (let j = 0; j < 16; j++) {
    const p = (j * Math.PI) / 8,
      q = p + Math.PI / 8;
    tube(1.39 * Math.cos(p), 16.6 + 1.85 * Math.sin(p), 1.39 * Math.cos(q), 16.6 + 1.85 * Math.sin(q));
  }
  for (const t of sides) {
    tube(1.34 * t, 13.52, -1.34 * t, 9.79);
    for (let j = 0; j < 9; j++) lamp(b, gold, -11.02, 7.43 + t * 1.65, -14.2 + 0.62 * j, 0.21);
  }
}

function stadium(a, s, sign) {
  const b = frontage(a, s);
  box(b, 0x359657, 0, -0.1, 0, 71, 0.51, 40);
  for (let j = -7; j <= 7; j++) box(b, porcelain, j * 4.6, 0.19, 0, 0.14, 0.11, 40);
  for (let j = 0; j < 14; j++) {
    box(b, 0x688198, 0, 0.63 * j, 10 + j * 0.91, 68, 0.59, 1);
    box(b, j % 2 ? blue : 0xd14331, 0, 0.63 * j + 0.32, 10 + j * 0.91, 68, 0.16, 1);
  }
  box(b, porcelain, 0, 10.28, 20, 32, 4, 6);
  box(b, ink, 0, 10.71, 16.89, 30, 2.24, 0.47);
  for (const x of [-29, 29]) {
    const post = group(b, x, 0, 0);
    cyl(post, gold, 0, 2.64, 0, 0.21, 5.27);
    cyl(post, gold, 0, 5.27, 0, 0.19, 9, "z");
    for (const v of [-4.5, 4.5]) cyl(post, gold, 0, 9.26, v, 0.19, 8);
    cyl(post, steel, 0, 10, 19, 0.32, 22);
    box(post, steel, 0, 20, 18.8, 7, 3.63, 0.53);
    for (let i = -2; i <= 2; i++)
      for (let j = 0; j < 2; j++) lamp(post, porcelain, i * 1.23, 19.4 + 1.2 * j, 18.27, 0.56);
  }
  sign(b, "GOWANS STADIUM", 0, 13.55, 16.44, 29.94, 3.75, "#0e4394");
}

export function hutchinson({ route, at, sign, mill }) {
  for (const { name, d, side: s } of route.landmarks) {
    if (name === "Cosmosphere") cosmosphere(at(d, s * 36), s, sign);
    if (name === "Gowans Stadium") stadium(at(d, s * 41), s, sign);
    if (name === "Fox Theatre") fox(at(d, s * 25), s, sign);
    if (name === "Salt City") {
      const a = at(d, s * 28);
      mill(a);
      sign(a, "SALT CITY", 0, 25, -11.79, 15.52, 2.73, "#1b5173");
      for (let i = -1; i <= 1; i++) cyl(a, porcelain, i * 8, 2.32, 17, 5.97, 5.22, "y", 0.27);
    }
    if (name === "Hutchinson Community College") {
      const a = at(d, s * 29);
      const face = frontage(a, s);
      box(face, copper, 0, 5.06, 0, 54, 11.2, 13).userData.surface = "brick";
      box(face, porcelain, 0, 10.69, 0, 54.9, 0.73, 13.92);
      for (let i = -9; i <= 9; i++) {
        for (const y of [2.42, 5.76, 9.01]) {
          box(face, porcelain, i * 2.8, y, -6.67, 2.14, 2.81, 0.46);
          box(face, glass, i * 2.8, y, -6.88, 1.88, 2.54, 0.22);
        }
      }
      for (let i = -3; i <= 3; i++) {
        cyl(face, porcelain, i * 2.81, 5.57, -10, 0.52, 11.4);
        for (const y of [0.51, 10.52]) box(face, porcelain, i * 2.81, y, -10, 1.35, 0.74, 1.35);
      }
      box(face, porcelain, 0, 11.26, -9, 21, 1.19, 5.43);
      sign(face, "HUTCHINSON CC", 0, 11.54, -11.88, 18, 2.31, "#0a398f");
    }
    if (name === "Main Street") {
      const a = at(d, s * 16);
      box(a, blue, 0, 4.65, 0, 1.67, 10, 2.71);
      sign(a, "MAIN STREET", 0, 8.86, -1.49, 11.54, 2.23, "#166643");
    }
  }
  // Orbit markers lead from Plum around the museum loop.
  for (let d = 787; d < 1170; d += 48) {
    const a = at(d, 11);
    cyl(a, ink, 0, 3.8, 0, 0.21, 7.7);
    orbit(a, 0, 8.72, 0, 0.61);
  }
}
