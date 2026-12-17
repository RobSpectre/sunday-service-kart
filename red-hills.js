import * as T from "three";
import { group, cyl, box } from "./scenery-parts.js";
import { loft, beam, frontage } from "./landmark-parts.js";
import { pine } from "./grove.js";
import { hitchingRail } from "./kansas-landmarks.js";

const sides = [-1, 1],
  timber = 0x72422d,
  chalk = 0xffefbf,
  oxide = 0xaa4631;
const cliffs = new Map();
const stone = new T.MeshLambertMaterial({ vertexColors: true });

// A cap of pale gypsum protects softer layers from erosion. Cut channels
// down the slopes and preserve a different scalloped outline on each ledge.
function outcrop(variant, small = false) {
  const key = variant + (small ? 6 : 0);
  if (cliffs.has(key)) return cliffs.get(key);
  const pot = variant === 4,
    peak = variant === 5;
  const rings = [
    [-0.4, 0.91, 0x974328],
    [0.02, 1, 0x905932],
    [0.09, 0.96, 0xcb8240],
    [0.29, 0.76, 0xab4828],
    [0.31, 0.79, 0xe28c55],
    [0.33, 0.79, 0xbd5e32],
    [0.42, 0.67, 0x802e21],
    [0.5, 0.64, 0x9d3825],
    [0.52, 0.66, 0xdd8752],
    [0.54, 0.66, 0xffb570],
    [0.55, 0.59, 0x82312c],
    [0.7, 0.56, 0xbd5331],
    [0.74, 0.51, 0xa2402d],
    [0.76, 0.52, 0xe9b685],
    [0.8, 0.53, 0xffddae],
    [0.81, 0.45, 0xa83524],
    [0.91, 0.44, 0xd1592a],
    [0.93, 0.46, 0xed883a],
    [0.94, 0.51, 0x783728],
    [0.97, 0.53, 0xffdaa5],
    [0.985, 0.52, 0xfcce87],
    [1, 0.49, 0xa7a636],
    [1, 0.001, 0x939c41],
  ];
  const count = small ? 16 : 48;
  const profile = small ? rings.filter((_, j) => j % 2 === 0) : rings;
  const g = loft(
    profile.map(([y, r, color]) => [y, 0, 0, r, r, color]),
    count,
  );
  const p = g.attributes.position,
    c = g.attributes.color;
  for (let j = 0; j < p.count; j++) {
    const row = Math.floor(j / count),
      angle = ((j % count) * Math.PI * 2) / count;
    const h = p.getY(j);
    const ridge =
      Math.sin(5 * angle + variant) + 0.68 * Math.sin(9 * angle + variant * 0.34) + 0.49 * Math.sin(17 * angle);
    const step = h < 0.42 ? 0 : h < 0.74 ? 1 : h < 0.94 ? 2 : 3;
    let r = 1 + 0.109 * ridge + 0.054 * Math.cos(step + angle * 7);
    if (pot && h > 0.45) r *= h < 0.81 ? 0.69 : h < 0.94 ? 1.41 : 1.57;
    if (peak) r *= 1 - 0.82 * Math.max(0, h);
    const shade = 0.93 + 0.052 * ridge + 0.038 * Math.cos(11 * angle);
    p.setXYZ(
      j,
      p.getX(j) * r + 0.108 * h,
      h + 0.009 * ridge + 0.011 * Math.sin(angle * 2 + row * 0.11),
      p.getZ(j) * r,
    );
    c.setXYZ(j, shade * c.getX(j), shade * c.getY(j), shade * c.getZ(j));
  }
  g.computeVertexNormals();
  cliffs.set(key, g);
  return g;
}

export function mesa(a, i, width, h, variant = i % 4) {
  const rock = new T.Mesh(outcrop(variant), stone);
  rock.rotation.y = i * 2.4;
  rock.scale.set(width, h, width * (variant < 4 ? 1.26 : 1));
  a.add(rock);
  // Collision follows the dense core. The eroded talus outside it remains
  // a soft verge. The wider footing is sunk into the hillside.
  cyl(a, 0x9f4028, 0, 0.28 * h, 0, 0.61 * width, h, "y", width * (variant === 5 ? 0.06 : 0.23));
  for (let j = 0; j < 3; j++) {
    const yaw = 2.2 * j + i,
      x = Math.sin(yaw),
      z = Math.cos(yaw);
    const toe = new T.Mesh(outcrop((i + j) % 4, true), stone);
    toe.position.set(0.69 * width * x, -0.06 * h, 0.77 * width * z);
    toe.rotation.y = yaw;
    toe.scale.set(0.44 * width, h * (0.18 + 0.08 * j), 0.39 * width);
    a.add(toe);
    if (j === 0) pine(a, width * 0.96 * x, width * 0.93 * z, i + j);
  }
}

function ranch(a, s, sign) {
  const b = frontage(a, s);
  box(b, oxide, 0, 5.5, 0, 25, 11.5, 14).userData.surface = "boards";
  box(b, 0x91391b, 0, 12, 0, 19, 4, 11);
  for (const side of sides) {
    for (let i = 0; i < 2; i++) {
      const beam = box(b, 0x41535d, side * (i ? 4.65 : 11.16), i ? 15.6 : 12.22, 0, i ? 10.37 : 6.69, 0.39, 16);
      beam.rotation.z = -side * (i ? 0.26 : 0.85);
    }
    const door = group(b, side * 3.3, 0, -7.26);
    box(door, 0x693225, 0, 4.28, 0, 6.51, 8.39, 0.35);
    for (const end of sides) {
      box(door, chalk, end * 3.07, 4.36, -0.23, 0.31, 8.41, 0.27);
      beam(door, chalk, -3, 4.4 + 3.95 * end, -0.23, 3, 4.4 - 3.95 * end, -0.23, 0.32);
    }
    for (const y of [0.31, 8.42]) box(door, chalk, 0, y, -0.23, 6.36, 0.27, 0.31);
    const wing = group(b, side * 12.61, 0, 0);
    wing.rotation.y = (-side * Math.PI) / 2;
    for (let j = -1; j <= 1; j++) {
      box(wing, chalk, j * 4, 5, 0, 3.08, 3.7, 0.39);
      box(wing, 0x364965, j * 4, 5, -0.14, 2.56, 3.19, 0.26);
      box(wing, chalk, j * 4, 5, -0.34, 0.2, 3.16, 0.17);
      box(wing, chalk, j * 4, 5, -0.34, 2.72, 0.18, 0.17);
    }
  }
  for (const x of [-2, 2]) box(b, timber, x, 11.65, -6, 0.31, 6.31, 0.33);
  sign(b, "GYP HILLS RANCH", 0, 12.54, -6.32, 17.7, 2.74, "#6c3021");
  hitchingRail(a, s);
}

function overlook(a) {
  const deep = 0x542c26;
  for (const s of sides) {
    for (const t of sides) box(a, deep, s * 4.1, 6.12, t * 4.1, 0.51, 12.77, 0.51);
    for (let k = 0; k < 2; k++)
      for (const t of sides) beam(a, timber, 4 * s, 1 + 5 * k, 4 * t, 4 * s, 6 + 5 * k, -4 * t, 0.34);
    box(a, timber, 4 * s, 12.67, 0, 0.29, 0.31, 8);
    box(a, 0x43564e, s * 2.93, 15.64, 0, 6.91, 0.54, 12).rotation.z = -s * 0.47;
  }
  for (const y of [1, 6, 11.41]) box(a, timber, 0, y, 0, 9.2, 0.52, 9.2);
  for (let i = 0; i < 24; i++) box(a, timber, 0, 0.47 * i, 3.5 - (i % 12) * 0.63, 1.85, 0.23, 0.81);
}

export function gypHills(route, at, sign, windmill, cattle) {
  for (const { d, side: s, name } of route.landmarks) {
    if (name === "Gypsum Hills Scenic Byway") {
      const a = at(d, s * 12.6);
      a.rotation.y = -0.65 + a.rotation.y;
      for (const x of [-5, 5]) box(a, timber, x, 2.5, 0, 0.46, 6, 0.46);
      sign(a, "GYPSUM HILLS", 0, 5.35, -0.28, 15.32, 3.14, "#953e23");
      sign(a, "SCENIC BYWAY", 0, 2.74, -0.28, 13.59, 1.82, "#235e43");
      windmill(at(d + 22, 28));
    }
    if (name === "Gyp Hills Ranch") {
      ranch(at(d, s * 26), s, sign);
      windmill(at(d + 21, s * 31));
      for (let i = 0; i < 4; i++) cattle(at(d - 26 - i * 7, s * (16 + (i % 3))), i);
    }
    if (name === "Flower Pot Mound") mesa(at(d, s * 46), 5, 31, 38, 4);
    if (name === "Twin Peaks") {
      mesa(at(d - 14, s * 45), 2, 27, 35, 5);
      mesa(at(d + 22, s * 51), 3, 32, 45, 5);
    }
    if (name === "Red Hills lookout") overlook(at(d, s * 17));
    if (name === "Gypsum Hills Scenic Byway" || name === "Gyp Hills Ranch") continue;
    const board = at(d - 22, s * 12.5);
    board.rotation.y -= s * 0.57;
    for (const x of [-3, 3]) box(board, timber, x, 1.86, 0, 0.27, 4.2, 0.29);
    sign(board, name.toUpperCase(), 0, 3.48, -0.16, 11.8, 2.21, "#7b3924");
  }
}
