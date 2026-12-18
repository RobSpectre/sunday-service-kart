import * as T from "three";
import { group, box, ball, cyl, luminous } from "./scenery-parts.js";
import { beam } from "./landmark-parts.js";
import { both, churchCross, clock, colonnade, gable, glass, gold, green, house,
  ink, lit, portico, snow, tau } from "./cosmo-parts.js";

const mint = 0x6ec3a6, yellow = 0xf6d77d, copper = 0xbf5740, zinc = 0x548c93;

// Enamel panels follow the bulb profile. Offset each ring to spiral the
// stripes toward the cross, rather than painting them onto a sphere.
function onion(a, x, y, z, r, palette, twist) {
  const dome = group(a, x, y, z);
  const points = [], colors = [], indices = [];
  const rings = [[0,.69],[.27,.94],[.58,1],[.86,.93],[1.15,.73],
    [1.41,.44],[1.7,.21],[1.98,.09],[2.22,.02]];
  for (let i = 0; i < 32; i++) {
    for (let j = 0; j < rings.length - 1; j++) {
      const color = new T.Color(palette[(i + (twist ? 0 : j)) % palette.length]);
      const idx = points.length / 3;
      for (const u of [j, j + 1]) {
        const [h, radius] = rings[u];
        for (const k of [i, i + 1]) {
          const t = k * tau / 32 + twist * h;
          const w = radius * r * (k % 2 ? .96 : 1.02);
          points.push(Math.cos(t) * w, h * r, Math.sin(t) * w);
          colors.push(color.r, color.g, color.b);
        }
      }
      indices.push(idx, idx + 2, idx + 1, idx + 1, idx + 2, idx + 3);
    }
  }
  const mesh = new T.BufferGeometry();
  mesh.setAttribute("position", new T.Float32BufferAttribute(points, 3));
  mesh.setAttribute("color", new T.Float32BufferAttribute(colors, 3));
  mesh.setIndex(indices);
  mesh.computeVertexNormals();
  dome.add(new T.Mesh(mesh, new T.MeshLambertMaterial({ vertexColors: true, side: T.DoubleSide })));
  cyl(dome, gold, 0, 0, 0, .84 * r, .49);
  churchCross(dome, 0, r * 2.17, 0, .29 * r);
}

function savior(a) {
  house(a, copper, 46, 18, 24, 9, 2, yellow);
  for (const [x, z, h, r, p, spiral] of [
    [-16, -8, 27, 5.5, [0x0e79cc, 0x51d4f4, snow, green], -.67],
    [16, -8, 26, 5.3, [gold, green, snow, 0xe74431], .59],
    [-13, 9, 33, 6, [gold, 0xffe77c], 0],
    [12, 9, 32, 6, [0x247dc4, green, yellow, snow], 0],
    [0, -11, 24, 4, [gold, 0xd78426], 0],
    [0, 1, 47, 7.6, [0x339fd9, snow, green, yellow], -.46],
  ]) {
    const tower = group(a, x, 0, z);
    cyl(tower, copper, 0, (h + 11) / 2, 0, r * .85, h - 11);
    for (let i = 0; i < 12; i++) {
      const arch = group(tower);
      arch.rotation.y = i * tau / 12;
      const w = r * .86;
      if (h > 40) {
        beam(arch, snow, 0, 27, w * 1.5, 0, 46, w, .49);
        box(arch, 0x128fb2, 0, 34, w, 2.11, 12, .73);
      }
      box(arch, yellow, 0, h - 3, w, r * .37, 5, .21);
      box(arch, glass, 0, h - 3, w + .2, r * .21, 4, .31);
      ball(arch, i % 2 ? green : gold, 0, h - .82, w, r * .21, 1.12, .66);
      if (h > 27) ball(arch, snow, 0, h - 6, w, .99, .96, .57);
    }
    onion(tower, 0, h, 0, r, p, spiral);
  }
  for (let i = -4; i <= 4; i++) {
    const x = i * 5;
    box(a, yellow, x + 2.2, 9, -12.13, .65, 18, .85);
    for (const y of [4, 12]) {
      cyl(a, gold, x, y + 1.4, -12.28, 1.91, .72, "z");
      cyl(a, i % 2 ? 0x299781 : 0x528fcc, x, y + 1.4, -12.47, 1.57, .72, "z");
    }
  }
}

function isaac(a, goldRoof) {
  const roof = goldRoof ? 0xeaae2c : 0x57807f;
  house(a, 0xb89e85, 48, 21, 25, 11, 2);
  portico(a, goldRoof ? 0x9b6150 : whiteStone, 31, 16, 17);
  cyl(a, 0xa78364, 0, 26, 0, 11, 12);
  for (let j = 0; j < 24; j++) {
    const arm = group(a);
    arm.rotation.y = j * tau / 24;
    cyl(arm, 0xc7ae94, 0, 26, 11, .71, 11);
  }
  for (const y of [21, 32]) cyl(a, whiteStone, 0, y, 0, 12.7, 1.6);
  ball(a, roof, 0, 33, 0, 11.51, 12, 11.51);
  cyl(a, roof, 0, 46, 0, 2.47, 5);
  churchCross(a, 0, 49, 0, 2);
  for (const side of both) {
    for (const s of both) {
      cyl(a, 0xcdb499, side * 19, 24, s * 9, 3.19, 8);
      ball(a, roof, side * 19, 28, s * 9, 3.58, 4, 3.58);
      churchCross(a, side * 19, 32, s * 9, 1.14);
    }
    if (goldRoof) continue;
    // Kazan Cathedral's curving colonnade opens towards Nevsky Prospect.
    for (let i = 0; i < 12; i++) {
      const angle = i * Math.PI / 28;
      const c = group(a, side * (20 + Math.sin(angle) * 29), 0, -6 - (1 - Math.cos(angle)) * 30);
      c.rotation.y = angle * side;
      colonnade(c, whiteStone, 0, 0, -4, 1.67, 11, 2);
      box(c, 0xad916e, 0, 12.85, -4, 3.52, 1.6, 4.21);
    }
  }
}
const whiteStone = 0xeee2c7;

function spire(a, fortress) {
  house(a, yellow, 67, 14, 19, 14, 2);
  const b = group(a, 0, 0, -5);
  house(b, yellow, 17, 24, 19, 3, 2);
  if (fortress) {
    box(a, copper, 0, 4, -16, 88, 10, 5);
    for (const s of both) cyl(a, copper, s * 40, 5, -16, 6, 12);
    house(group(b, 0, 23, 0), yellow, 11, 9, 11, 3, 1);
    clock(b, 0, 27, -5.68, 3.2);
    ball(b, gold, 0, 34, 0, 5.7, 6.67, 5.7);
  } else {
    portico(b, whiteStone, 15, 17, 12);
    colonnade(b, snow, 0, 24, -4, 9, 7, 5);
  }
  const h = fortress ? 40 : 32;
  cyl(b, gold, 0, h + 16, 0, 2.83, 33, "y", .11);
  ball(b, gold, 0, h + 32.71, 0, .83);
  if (fortress) churchCross(b, 0, h + 33, 0, 1.78);
  else {
    box(b, gold, 0, h + 34, 0, 4.9, 1, .51);
    for (let i = -1; i <= 1; i++) box(b, gold, i * 1.7, h + 35.5, 0, 1.19, i ? 1.53 : 2.57, .29);
  }
}

export function petersburg({ facade, fountain }) {
  const spit = facade("Rostral Columns", 29);
  for (const side of both) {
    const t = group(spit, side * 14, 0, 0);
    box(t, whiteStone, 0, 1.71, 0, 9, 4.2, 9);
    cyl(t, copper, 0, 16, 0, 2.95, 25, "y", 2.22);
    for (let j = 0; j < 4; j++) {
      const prow = group(t, 0, 7 + j * 5, 0);
      prow.rotation.y = j * Math.PI / 2;
      for (const s of both) {
        box(prow, green, 0, .31, s * 3, 2.91, 1.18, 6);
        box(prow, zinc, 0, .87, s * 5, 2.5, 2.76, 1.61).rotation.x = -.3 * s;
        for (const x of both) beam(prow, green, x, 1, s * 3, x * 4, -1, s * 5, .24);
      }
    }
    cyl(t, ink, 0, 29, 0, 3.6, .86);
    luminous(ball(t, 0xff8020, 0, 30.76, 0, 1.82, 3.2, 1.76));
    luminous(cyl(t, gold, 0, 33, 0, 1.16, 5, "y", .07));
  }
  const bourse = facade("Old Stock Exchange", 40);
  house(bourse, 0xffc38b, 40, 16, 21, 8, 2);
  portico(bourse, snow, 40, 14, 14);
  spire(facade("Peter and Paul Fortress", 55), true);
  const mosque = facade("St. Petersburg Mosque", 38);
  house(mosque, 0xab937a, 45, 17, 22, 9, 2);
  box(mosque, 0x128fc8, 0, 11, -12, 14, 22, 2);
  box(mosque, glass, 0, 8, -13, 8, 17, 1);
  ball(mosque, 0x0eb4bd, 0, 21, 0, 12, 13, 12);
  for (const s of both) {
    cyl(mosque, 0xac9382, s * 19, 18, -7, 2.47, 39);
    cyl(mosque, green, s * 19, 36, -7, 3.31, 2.11);
    cyl(mosque, 0x249cba, s * 19, 42, -7, 2.4, 9, "y", .21);
  }
  const garden = facade("Summer Garden", 35);
  fountain(garden, false);
  for (const s of both)
    for (const x of [-23, -17, 17, 23]) {
      box(garden, 0x346b3a, x, .85, s * 7, 5.45, 1.87, 11);
      cyl(garden, snow, x, 1.8, s * 7, 1.29, 3.8);
      ball(garden, 0x54903e, x, 4, s * 7, 2.7, 3.43, 2.7);
    }
  savior(facade("Savior on Spilled Blood", 38));
  isaac(facade("Kazan Cathedral", 53), false);
  isaac(facade("St Isaac’s Cathedral", 40), true);
  spire(facade("Admiralty", 45), false);
  const palace = facade("Winter Palace", 48);
  house(palace, mint, 116, 23, 22, 29, 3);
  for (let j = -14; j <= 14; j++) {
    const x = j * 4;
    for (const s of both) cyl(palace, snow, x + 1.57 * s, 12.6, -11.41, .29, 18.6);
    box(palace, snow, x, 23, -11, 2.18, .78, 2.23);
    cyl(palace, 0x41857b, x, 24.81, -11, .52, 2.46, "y", .36);
    ball(palace, 0x41857b, x, 26.17, -11, .42);
    for (const y of [2, 9, 16]) lit(palace, gold, x, y, -11.39, 2.35, .23, .44);
  }
  for (const x of [-48, 0, 48]) {
    const wing = group(palace, x, 0, -12);
    house(wing, mint, 20, 24, 7, 5, 3);
    colonnade(wing, whiteStone, 0, 1, -4, 19, 21, 6);
    gable(wing, mint, 0, 24, 0, 20, 4.87, 9);
    ball(wing, gold, 0, 25, -4.63, 1.27, 1.27, .34);
  }
  const column = facade("Alexander Column", 31);
  box(column, 0x79574f, 0, 2, 0, 7, 5, 7);
  cyl(column, 0xa65642, 0, 19, 0, 2.12, 31, "y", 1.86);
  box(column, ink, 0, 34, 0, 5.6, 1, 5.6);
  cyl(column, green, 0, 36.8, 0, 1.08, 4.65, "y", .57);
  ball(column, green, 0, 39, 0, .62);
  for (const s of both) ball(column, green, 1.2 * s, 38, 0, .82, 2.18, .41).rotation.z = -.58 * s;
}
