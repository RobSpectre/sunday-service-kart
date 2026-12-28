import { pierA, radioCity, refinery } from "./new-york-landmarks.js";
import { aviationMuseum, centuryII, explorationPlace, hitchingRail, kiowaDepot, towneWest } from "./kansas-landmarks.js";
import { poplar, pine } from "./grove.js";
import { beam } from "./landmark-parts.js";
import { keeper, keeperBridge } from "./keeper.js";
import { eastRiverBridges, bridgeParks } from "./two-bridges.js";
import { gypHills, mesa } from "./red-hills.js";
import { cosmo } from "./cosmo.js";
import { cloudCarnival, pumpkinParade, isGrandPrix } from "./catalog.js";
import { grandPrixWorld } from "./grand-prix.js";
import { carnivalWorld } from "./cloud-carnival.js";
import { pumpkinWorld } from "./pumpkin-parade.js";
import { hutchinson } from "./hutchinson.js";
import { ribbon } from "./terrain.js";
import * as T from "three";
import { group, box, ball, cyl, luminous, batch } from "./scenery-parts.js";
import { spectators, cattle, market, taxi } from "./scenery.js";
import { surface } from "./detail.js";

const chalk = 0xfff4de,
  night = 0x192037,
  black = 0x131829,
  red = 0xeb4034,
  gold = 0xffbd1b,
  mint = 0x37fbd4,
  pink = 0xff3384,
  blue = 0x255cc0,
  steel = 0x7b92a7,
  timber = 0x744834;
const sides = [-1, 1];
function light(...args) {
  return luminous(box(...args));
}
function lamp(a, x, y, z, tint, r) {
  return luminous(ball(a, tint, x, y, z, r));
}
function stripe(a, c, x, y, z, w, h, d, style) {
  const b = box(a, c, x, y, z, w, h, d);
  b.userData.surface = style;
  return b;
}
function streetlight(a, id) {
  const lampColor = id === 10 ? 0x8ffcff : 0xfff7bb;
  cyl(a, night, 0, 3, 0, 0.1, 6);
  cyl(a, night, 0, 0.72, 0, 0.25, 1.44);
  cyl(a, night, 0, 5.7, 0, 0.54, 0.2);
  luminous(cyl(a, lampColor, 0, 6.21, 0, 0.33, 1, "y", 0.49));
  cyl(a, night, 0, 6.92, 0, 0.71, 0.44, "y", 0.15);
  lamp(a, 0, 7.2, 0, gold, 0.13);
}
function roundedFence(a, ink, posts, l = 16) {
  for (const z of [-0.5, -0.25, 0, 0.25]) {
    const panel = group(a, 0, 0, (z + 0.125) * l);
    panel.userData.breakable = posts === timber ? "wood" : "rail";
    box(panel, posts, 0, 0.77, -l / 8, 0.22, 1.56, 0.23);
    for (const h of [0.42, 1.24]) box(panel, ink, 0, h, 0, 0.12, 0.15, l / 4 + 0.04);
  }
}
function archedTruss(a, color, w, h) {
  for (let z of [-3.8, 3.8]) {
    for (let y of [h, h + 2.8]) box(a, color, 0, y, z, 2 * w, 0.4, 0.42);
    for (let i = 0; i < 10; i++) {
      const x = (i * 0.2 - 1) * w;
      beam(
        a,
        color,
        x,
        h + (i % 2) * 2.8,
        z,
        x + w * 0.2,
        h + ((i + 1) % 2) * 2.8,
        z,
        0.28,
      );
    }
    for (let x of [-w, w]) box(a, color, x, h / 2, z, 0.94, h, 0.94);
  }
  box(a, night, 0, h + 0.04, 0, w * 2, 0.42, 8);
  for (let x = -w; x < w; x += 4)
    light(a, 0xffde74, x, h - 0.2, 0, 2, 0.2, 0.68);
}
function tanker(a, i) {
  // Rail siding beside Kiowa's elevators.
  const body = i % 2 ? 0xb13628 : 0x235d60;
  for (const x of [-1.22, 1.22]) box(a, 0xbcb5a1, x, 0.18, 0, 0.2, 0.25, 16.5);
  // The rails stay in the ground when a boxcar breaks up.
  a = group(a);
  a.userData.breakable = "boxcar";
  for (const x of [-1.22, 1.22]) {
    for (const z of [-5, -3, 3, 5]) cyl(a, night, x, 0.82, z, 0.72, 0.55, "x");
  }
  box(a, 0x34344a, 0, 1.43, 0, 4.16, 0.58, 15.9);
  box(a, body, 0, 3.76, 0, 4.09, 4.2, 15.7);
  box(a, 0xd0c9ac, 0, 5.96, 0, 4.23, 0.22, 15.8);
  for (const s of sides) {
    for (let z = -7.6; z < 7.8; z += 0.92)
      box(a, body, s * 2.08, 3.74, z, 0.17, 4.3, 0.19);
    box(a, 0xf8d982, s * 2.18, 3.25, 0, 0.08, 0.33, 15.51);
    box(a, night, s * 2.18, 3.76, 0, 0.18, 4.15, 3.78);
    box(a, steel, s * 2.28, 3.76, 0, 0.12, 3.87, 3.51);
  }
}
function mill(a) {
  for (const x of [-4, 4])
    for (const z of [-7, 0, 7]) {
      cyl(a, 0xe7d6b8, x, 12, z, 3.69, 24);
      cyl(a, 0x6d8091, x, 25.26, z, 3.85, 2.63, "y", 0.1);
      for (const y of [2, 18, 23]) cyl(a, 0xa8a490, x, y, z, 3.73, 0.18);
    }
  box(a, 0xffefd0, 0, 17, -9, 7.5, 34, 5);
  box(a, steel, 0, 34, -9, 8.4, 0.78, 6);
  for (const y of [4, 9, 14, 19, 24, 29, 32])
    box(a, 0x313b4d, 0, y, -11.58, 5, 0.91, 0.15);
  for (const s of sides) beam(a, steel, 0, 32, -9, 4 * s, 24, 7, 0.62);
}
function waterTower(a, sign) {
  for (const x of [-2.6, 2.6])
    for (const z of [-2.6, 2.6]) {
      cyl(a, steel, x, 9, z, 0.25, 18);
      for (const y of [1, 9]) {
        beam(a, steel, x, y, z, -x, y + 8, z, 0.11);
        beam(a, steel, x, y, z, x, y + 8, -z, 0.11);
      }
    }
  cyl(a, red, 0, 18, 0, 5, 0.73);
  ball(a, chalk, 0, 20.72, 0, 4.76, 4, 4.76);
  cyl(a, chalk, 0, 21.2, 0, 4.83, 4.89);
  cyl(a, red, 0, 25.07, 0, 5.31, 3, "y", 0.17);
  sign(a, "KIOWA", 0, 21, -4.9, 8, 2, "#b92e27");
}
function diner(a, s, sign) {
  hitchingRail(a, s);
  stripe(a, 0x975127, 0, 3.6, 0, 12, 7.2, 20, "boards");
  box(a, 0x793225, 0, 7.25, 0, 13, 0.53, 21);
  box(a, 0xa4492b, 6 * s, 8.31, 0, 0.53, 3.52, 13);
  for (const y of [6.9, 10.03]) box(a, 0xf8d194, 6.47 * s, y, 0, 0.4, 0.32, 13);
  for (const z of [-8, -4, 0, 4, 8]) {
    box(a, timber, s * 8.56, 2.13, z, 0.28, 4.26, 0.28);
    box(a, 0xeab86d, s * 6.1, 1.8, z, 0.36, 3.6, 3);
    box(a, z ? 0xffd46a : night, s * 6.36, 1.77, z, 0.18, 3.23, 2.69);
    for (const dz of [-1, 0, 1])
      box(a, timber, s * 6.53, 1.73, z + dz, 0.09, 3.4, 0.13);
  }
  box(a, 0xcb6538, s * 7.62, 4.45, 0, 4, 0.48, 21).rotation.z = -s * 0.16;
  sign(
    a,
    "BUSTER’S DINER",
    s * 6.76,
    8.47,
    0,
    12.37,
    2.46,
    "#8f2c23",
    -s * 1.57,
  );
  sign(a, "BUSTER’S", 0, 5, -10.08, 10, 2.73, "#8f2c23");
}
function butte(a, i) {
  a.rotation.y += Math.sin(i) * 0.5;
  const len = 0.78 + 0.4 * Math.sin(i * 3.3);
  a.scale.y = len;
  for (let j = 0; j < 6; j++) {
    const tone = [0x903e2f, 0xb3512d, 0xd2723d, 0xa34b33, 0xe6a35d, 0x7d853d][
      j
    ];
    const b = cyl(
      a,
      tone,
      0,
      j * 4 + 1.8,
      0,
      16 - j * 1.42,
      j === 5 ? 1.3 : 4.8,
      "y",
      14.8 - j * 1.33,
    );
    b.scale.z *= 1.33;
  }
}
function windmill(a) {
  for (const s of sides) beam(a, night, s * 1.6, 0, 0, s * 0.2, 13, 0, 0.18);
  for (let y = 2; y < 13; y += 1.5)
    box(a, steel, 0, y, 0, 3.4 - 0.22 * y, 0.13, 0.15);
  for (let j = 0; j < 12; j++) {
    const blade = group(a, 0, 13, -0.26);
    blade.rotation.z = (Math.PI * j) / 6;
    box(blade, steel, 0, 2, 0, 0.13, 4, 0.16);
    box(blade, j % 2 ? 0xef6d53 : chalk, 0, 3, 0, 1.09, 2, 0.14).rotation.y =
      0.48;
  }
  cyl(a, red, 0, 13, -0.51, 0.53, 0.47, "z");
}
function fountain(a, haunted) {
  const c = haunted ? 0x1efddd : 0x94efff;
  cyl(a, 0xe2ba77, 0, 0.7, 0, 5.65, 1.4);
  cyl(a, 0x3fb6cc, 0, 1.4, 0, 5.29, 0.15);
  for (const y of [2.6, 5.4]) {
    cyl(a, 0xe2ba77, 0, y, 0, 0.59, 3);
    cyl(a, 0x967674, 0, y + 1.53, 0, 0.76, 0.95, "y", 4 - y * 0.44);
    cyl(a, c, 0, y + 2.08, 0, 3.8 - y * 0.44, 0.23);
  }
  for (let i = 0; i < 8; i++)
    for (let j = 0; j < 9; j++) {
      const r = 0.62 * j;
      lamp(
        a,
        r * Math.cos(i * 0.7854),
        7.7 + j * 1.1 - j * j * 0.23,
        r * Math.sin(i * 0.7854),
        c,
        0.167,
      );
    }
}
function mall(a, s, i, sign) {
  const trim = [0x735775, 0x452f5e, 0x54577c][i % 3],
    accent = [0xef49ae, mint, 0xc28afd, 0x65b4ff][i % 4];
  box(a, trim, 0, 6.7, 0, 9, 13.4, 20.1);
  box(a, 0x141228, s * 4.56, 3.1, 0, 0.16, 6.2, 17.5);
  for (let z = -8; z <= 8; z += 1.6)
    box(a, 0x716585, s * 4.8, 2.95, z, 0.34, 5.96, 0.13);
  for (let j = 0; j < 10; j++)
    box(a, 0x453d59, s * 4.91, 5.6 - j * 0.58, 0, 0.13, 0.14, 16);
  for (let y of [6.2, 10.6]) {
    box(a, 0x95828a, s * 5.11, y, 0, 1.53, 0.58, 20);
    if (((i + y) | 0) % 4) light(a, accent, s * 5.91, y, 0, 0.15, 0.11, 20);
  }
  for (let z of [-9, 9]) {
    cyl(a, 0xa89293, s * 5.64, 5.86, z, 0.54, 11.72);
    cyl(a, trim, s * 5.64, 1, z, 0.83, 2);
  }
  for (let j = -1; j <= 1; j++)
    if (i % 3 === 1)
      box(
        a,
        0x936551,
        s * 5.1,
        2.16 + j * 0.59,
        j * 2.3,
        0.18,
        0.6,
        5.3,
      ).rotation.x = j * 0.62;
  if (i % 2 === 0)
    sign(
      a,
      ["LAST SALE", "CLOSED", "COMICS", "ARCADE", "VACANT"][(i / 2) % 5],
      s * 4.91,
      8.42,
      0,
      12,
      2.34,
      "#45254f",
      -s * 1.57,
    );
}
function marquee(c, text) {
  const racing = text === "PIT STOP";
  c.fillStyle = racing ? "#140e1a" : "#32155b";
  c.fillRect(0, 0, 512, 128);
  c.textAlign = "center";
  c.textBaseline = "middle";
  c.lineJoin = "round";
  if (racing) {
    // Two staggered checker strips and a torn red stripe behind the type.
    for (let i = 0; i < 32; i++)
      for (let j = 0; j < 2; j++) {
        c.fillStyle = (i + j) % 2 ? "#15101b" : "#ff204c";
        c.fillRect(i * 16, j * 10, 16, 10);
        c.fillRect(i * 16, 118 - j * 10, 16, 10);
      }
    c.fillStyle = "#da0b39";
    c.fill(
      new Path2D(
        "M2 60L342 35L295 44L512 31L487 52L499 78L166 99L201 88L0 102L24 83Z",
      ),
    );
    c.translate(256, 64);
    c.rotate(-0.048);
    c.transform(1, 0, -0.125, 1, 0, 0);
    c.font = "400 85px Bungee, sans-serif";
    c.strokeStyle = "#0b0716";
    c.lineWidth = 12;
    c.strokeText(text, 0, 6, 449);
    c.fillStyle = "#fff7e8";
    c.fillText(text, 0, 4, 449);
  } else {
    for (let i = 0; i < 11; i++) {
      c.save();
      c.translate(258, 67);
      c.rotate((i * Math.PI * 2) / 11);
      c.fillStyle = "#5c2385";
      c.fill(new Path2D("M0 0L-31 303H31Z"));
      c.restore();
    }
    for (const [x, y, r] of [
      [50, 31, 14],
      [471, 94, 20],
      [23, 75, 11],
      [475, 24, 9],
      [67, 105, 10],
      [419, 18, 8],
    ]) {
      c.save();
      c.translate(x, y);
      c.scale(r, r);
      c.fillStyle = "#fff8b2";
      c.fill(
        new Path2D("M-1 0L-.19 -.21L0 -1.3L.2 -.2L1 0L.2 .2L0 1.3L-.19 .2Z"),
      );
      c.restore();
    }
    c.font = '400 81px "Luckiest Guy", sans-serif';
    const gold = c.createLinearGradient(0, 31, 0, 95);
    gold.addColorStop(0, "#fff39e");
    gold.addColorStop(0.5, "#ffbd23");
    gold.addColorStop(0.51, "#ff8d15");
    gold.addColorStop(1, "#ff5e18");
    c.lineWidth = 13;
    c.strokeStyle = "#1e0a32";
    c.strokeText(text, 256, 80, 418);
    c.lineWidth = 7;
    c.strokeStyle = "#fff9da";
    c.strokeText(text, 256, 73, 418);
    c.fillStyle = gold;
    c.fillText(text, 256, 73, 418);
  }
}
// The two shops still have power. The deep windows face the road, but the
// projecting marquees turn towards the approaching pack under the rafters.
function mallShop(a, s, racing, sign) {
  const face = group(a, s * 4.5, 0, 0);
  face.rotation.y = (-s * Math.PI) / 2;
  const neon = racing ? 0xff1842 : 0xff9127,
    trim = racing ? 0x2d1228 : 0x482055;
  const glow = racing ? 0xff4899 : 0x7b42ff;
  box(face, trim, 0, 6.7, 4.5, 20.1, 13.4, 9);
  box(face, 0x0f0a20, 0, 3, -0.04, 19.6, 6, 0.14);
  for (const h of [0.4, 5.95, 10.75]) {
    box(face, black, 0, h, -0.69, 20, 0.56, 1.48);
    light(face, neon, 0, h, -1.45, 20, 0.16, 0.09);
  }
  for (const x of [-9.55, -2.62, 2.62, 9.55]) {
    box(face, black, x, 3, -0.7, 0.61, 5.61, 1.48);
    light(face, glow, x, 3, -1.46, 0.12, 5.34, 0.09);
  }
  // A locked gate with a small gap below it.
  for (let j = -4; j <= 4; j++)
    box(face, steel, j * 0.53, 3.7, -0.8, 0.066, 4.52, 0.07);
  for (let j = 0; j < 8; j++)
    box(face, steel, 0, 1.43 + j * 0.58, -0.82, 4.89, 0.082, 0.09);
  for (const wing of sides) {
    const window = group(face, 6 * wing, 0, -0.34);
    box(window, trim, 0, 3, 0.12, 6.24, 5.34, 0.12);
    if (racing) {
      // Racing shirts with bold stripes and a smiling mascot in each window.
      for (let j = -1; j <= 1; j++) {
        const tee = group(window, j * 2.05, 2.25, 0);
        const tint = j === 0 ? 0x15101a : 0x5c1c40;
        box(tee, tint, 0, 0, 0, 1.33, 1.91, 0.27);
        for (const arm of sides)
          box(tee, tint, 0.73 * arm, 0.49, 0, 0.46, 0.79, 0.27).rotation.z =
            arm * 0.47;
        for (const y of [-0.65, -0.39])
          light(tee, j ? neon : chalk, 0, y, -0.15, 1.33, 0.081, 0.038);
      }
      lamp(window, 0, 4.45, -0.35, gold, 1.08);
      for (const eye of sides)
        ball(window, black, .39 * eye, 4.59, -1.35, .127, .227, .112);
      for (let j = -2; j <= 2; j++)
        box(window, black, .205*j, 3.98 + .049*j*j, -1.304, .222, .116, .129)
          .rotation.z = .383*j;
      for (const band of [-1, 1])
        for (let j = 0; j < 8; j++)
          light(
            window,
            j % 2 ? chalk : black,
            band * (1.52 + 0.37 * (j % 2)),
            3.67 + j * 0.248,
            -0.13,
            0.36,
            0.24,
            0.04,
          );
    } else {
      // Oversized blacklight lava lamps and stacks of ribboned parcels.
      for (const j of [-1, 0, 1]) {
        const lampBase = group(window, j * 2.02, 1, -0.48);
        const tint = [pink, mint, neon][j + 1];
        cyl(lampBase, steel, 0, 0.47, 0, 0.75, 0.94, "y", 0.52);
        luminous(cyl(lampBase, 0x411894, 0, 2.16, 0, 0.71, 2.68, "y", 0.34));
        cyl(lampBase, steel, 0, 3.73, 0, 0.397, 0.47, "y", 0.31);
        for (let n = 0; n < 3; n++)
          lamp(
            lampBase,
            0.17 * Math.cos(n * 4 + j),
            1.38 + 0.79 * n,
            -0.62 + n * 0.102,
            tint,
            0.31 - n * 0.04,
          );
        const gift = group(window, j * 1.71 + 0.62, 1.15, -1.21);
        box(gift, tint, 0, 0, 0, 1.06, 0.97, 0.8);
        light(gift, chalk, 0, 0, 0, 0.21, 1, 0.84);
        light(gift, chalk, 0, 0.21, 0, 1.1, 0.14, 0.84);
      }
    }
  }
  const blade = group(face, -s * 5.45, 7.86, -5.41);
  blade.rotation.y = s * 1.12;
  box(blade, black, 0, 0, 0, 11.96, 3.88, 0.58);
  for (const edge of sides) {
    light(blade, neon, 0, edge * 1.83, -0.32, 11.96, 0.15, 0.14);
    light(blade, glow, edge * 5.89, 0, -0.32, 0.18, 3.8, 0.14);
    for (let i = -8; i <= 8; i++)
      lamp(blade, i * 0.66, edge * 1.55, -0.34, i % 2 ? neon : chalk, 0.105);
  }
  sign(
    blade,
    racing ? "PIT STOP" : "GLOW GIFTS",
    0,
    0,
    -0.322,
    11.38,
    2.82,
    racing ? "#94132a" : "#652080",
    0,
    marquee,
  );
}
function ghost(a, tint, i, side) {
  a.userData.apparition = { tint, i, side };
  const b = group(a, 0, 3 + 2 * Math.cos(i), 0);
  b.rotation.z = Math.sin(i) * 0.23;
  luminous(ball(b, tint, 0, 0.73, 0, 1.37, 1.47, 1.37));
  luminous(cyl(b, tint, 0, 0, 0, 1.36, 1.48));
  for (const x of [-0.86, 0, 0.86]) lamp(b, x, -0.65, 0, tint, 0.5);
  for (const t of sides) {
    ball(b, night, t * 0.49, 0.97, -1.3, 0.2, 0.38, 0.12);
    lamp(b, t * 1.34, 0.26, 0, tint, 0.49);
  }
  ball(b, night, 0, 0.13, -1.34, 0.27, 0.35, 0.08);
}
function jet(a, paint = blue) {
  // Twin jet airliner with swept wings, underslung nacelles and split tail.
  ball(a, 0xf8f7eb, 0, 4, 0, 2.66, 2.58, 17.6);
  ball(a, paint, 0, 3.18, 0.48, 2.66, 2.03, 17.35);
  ball(a, 0x203548, 0, 4.84, -14.67, 1.44, 0.71, 2.1);
  for (const s of sides) {
    for (let j = -12; j <= 12; j++)
      ball(
        a,
        0x1b3960,
        2.62 * s * Math.sqrt(1 - (j * j) / 296),
        4.54,
        j,
        0.13,
        0.24,
        0.19,
      );
    const wing = group(a, s * 9, 3.33, 2);
    wing.rotation.y = -s * 0.4;
    wing.rotation.z = s * 0.06;
    box(wing, 0xd6e1eb, 0, 0, 0, 17.2, 0.43, 4.2);
    box(wing, paint, s * 8.4, 0.68, 0, 0.33, 1.75, 3.8).rotation.z = -s * 0.4;
    lamp(wing, s * 8.42, 1.6, -1.4, s < 0 ? red : mint, 0.27);
    box(a, steel, 6.67 * s, 2.7, -1, 0.54, 1.4, 3.2);
    cyl(a, paint, 6.67 * s, 1.86, -1.87, 1.32, 4.61, "z");
    cyl(a, steel, 6.67 * s, 1.86, -4.18, 1.35, 0.34, "z");
    cyl(a, black, 6.67 * s, 1.86, -4.37, 1.08, 0.15, "z");
    cyl(a, chalk, 6.67 * s, 1.86, -4.48, 0.24, 0.17, "z");
    box(a, paint, s * 3.44, 5, 13.35, 7.6, 0.31, 2.81).rotation.y = -s * 0.33;
    for (const z of [-9, 3, 4.38])
      cyl(a, black, s * (z < 0 ? 0.46 : 2.33), 0.68, z, 0.68, 0.43, "x");
  }
  box(a, paint, 0, 7.42, 13.9, 0.6, 7.5, 4.36).rotation.x = 0.4;
  box(a, red, 0, 10.92, 15.39, 0.65, 0.7, 4.22);
}
function tower(a) {
  cyl(a, 0xdddcd3, 0, 13, 0, 2.87, 26, "y", 2.53);
  cyl(a, night, 0, 26, 0, 4, 2.5, "y", 6.5);
  cyl(a, 0x2d6794, 0, 29, 0, 5.8, 4, "y", 7);
  cyl(a, 0xf7f5ef, 0, 31, 0, 7.5, 1.57);
  for (let j = 0; j < 14; j++)
    cyl(
      a,
      chalk,
      6.42 * Math.sin(j * 0.4488),
      29,
      6.42 * Math.cos(j * 0.4488),
      0.113,
      5,
    );
  cyl(a, night, 0, 34.6, 0, 0.18, 6.5);
  lamp(a, 0, 38, 0, red, 0.43);
}
function hangar(a, s, sign, index) {
  box(a, 0xabb3b6, 0, 8, 0, 22, 16, 37);
  for (const z of [-18, 0, 18]) box(a, steel, s * 11.25, 8, z, 0.62, 16, 0.73);
  for (const z of [-9, 9]) {
    box(a, 0x374453, 11.1 * s, 6.5, z, 0.21, 13, 16.6);
    for (let j = 0; j < 11; j++)
      box(a, 0x87929c, s * 11.26, j + 1, z, 0.14, 0.07, 16.56);
  }
  box(a, chalk, 0, 16.32, 0, 23.3, 1, 38.4);
  box(a, blue, s * 11.15, 14.33, 0, 0.41, 2.1, 37);
  if (index % 2 === 0)
    sign(
      a,
      "FLIGHT LINE  0" + ((index % 9) + 1),
      11.44 * s,
      14.33,
      0,
      13,
      2.2,
      "#154994",
      -s * 1.57,
    );
}
function sailboat(a, i) {
  ball(a, night, 0, 0.31, 0, 2.33, 1.34, 7);
  ball(a, chalk, 0, 1.16, 0, 2.33, 0.5, 6);
  cyl(a, steel, 0, 7, 0, 0.13, 14);
  for (let k = 0; k < 24; k++) {
    const w = (24 - k) / 4;
    box(
      a,
      k >= 15 && k < 19 ? [red, blue, 0x30d8c6][i % 3] : chalk,
      0.11,
      2.68 + 0.46 * k,
      w * 0.5,
      0.16,
      0.48,
      w,
    );
    box(
      a,
      k > 4 && k < 9 ? red : chalk,
      0.11,
      2.68 + 0.35 * k,
      -w * 0.31,
      0.16,
      0.38,
      w * 0.61,
    );
  }
}
function ferry(a, sign) {
  const orange = 0xf46019;
  for (const y of [0.4, 2.5, 4.6]) {
    box(a, y ? orange : night, 0, y, 0, 9, 2.2, 30);
    for (const z of [-15, 15]) cyl(a, orange, 0, y, z, 4.5, 2.2);
    if (y > 0.5) {
      for (const x of [-4.6, 4.6]) {
        for (let z = -14; z <= 14; z += 2)
          box(a, night, x, y, z, 0.24, 1.18, 1.62);
      }
      box(a, chalk, 0, y + 1.01, 0, 9.52, 0.24, 30);
    }
  }
  box(a, orange, 0, 6.66, 0, 6, 3.33, 25);
  box(a, night, 0, 7.4, -12.5, 6, 0.92, 0.3);
  for (const s of sides) {
    cyl(a, black, s * 2, 8.6, 0, 1.15, 5);
    cyl(a, chalk, s * 2, 10.03, 0, 1.21, 0.75);
    sign(
      a,
      "STATEN ISLAND",
      s * 3.05,
      6.84,
      -4,
      13.8,
      1.94,
      "#ca3d15",
      -s * 1.57,
    );
  }
}
function castle(a) {
  cyl(a, 0x97452f, 0, 4, 0, 12.3, 8);
  cyl(a, 0xc77949, 0, 8.1, 0, 12.53, 0.62);
  for (let j = 0; j < 22; j++) {
    const b = group(a);
    b.rotation.y = (j * Math.PI) / 11;
    box(b, 0x422f33, 0, 4.44, -12.25, 1.37, 2.14, 0.38);
    box(b, 0xd08958, 0, 5.76, -12.39, 1.86, 0.31, 0.36);
  }
}
function carousel(a) {
  cyl(a, 0xfffcec, 0, 0.5, 0, 10, 1);
  for (let i = 0; i < 27; i++) {
    const b = group(a);
    b.rotation.y = 0.23271 * i;
    const h = 7 + i * 0.29;
    box(
      b,
      [0x48abcf, 0x5de1d5, 0x9deff2][i % 3],
      0,
      h * 0.5,
      9.5,
      2.33,
      h,
      0.18,
    );
    box(b, chalk, 1.13, h * 0.5, 9.5, 0.13, h, 0.27);
    light(b, mint, 0, h, 9.5, 2.33, 0.28, 0.28);
    ball(b, 0x4b91c1, 0, 3.86, 9.71, 1, 1.16, 0.35);
    lamp(b, 0.39, 4, 10.05, chalk, 0.19);
  }
}
function bridge(a, sign) {
  const iron = 0x6c434d;
  archedTruss(a, iron, 33, 13.5);
  for (const x of [-14, 14]) {
    for (const z of [-4, 4]) {
      box(a, iron, x, 18, z, 1.5, 36, 1.5);
      for (let y = 14; y < 34; y += 4)
        beam(a, iron, x, y, z, x, y + 4, -z, 0.66);
      for (let j = -6; j < 6; j++) {
        const u = j * 4;
        const height = (v) => 34.75 - 1.27 * Math.abs(v) + 0.024 * v * v;
        beam(
          a,
          0xf7c1a7,
          x + u,
          height(u),
          z,
          x + u + 4,
          height(u + 4),
          z,
          0.37,
        );
        beam(a, iron, x + u, height(u), z, x + u, 15.2, z, 0.11);
      }
    }
    box(a, iron, x, 35, 0, 2.6, 1.46, 11);
    lamp(a, x, 36, -4.1, red, 0.4);
  }
  sign(a, "WILLIAMSBURG", 0, 15.19, -4.13, 16, 2.2, "#723e4c");
}
function factory(a, s) {
  stripe(a, 0xb45535, 0, 8, 0, 16, 16, 33, "brick");
  for (let j = -3; j <= 3; j++) {
    box(a, 0x623520, s * 8.1, 8.15, j * 4.38, 1, 16.3, 0.49);
    for (let k = 0; k < 3; k++)
      box(
        a,
        j % 2 ? 0xffba60 : 0x563a38,
        s * 8.2,
        3.1 + 4.7 * k,
        j * 4.38 + 1.97,
        0.22,
        3.4,
        3.21,
      );
  }
  for (let j = -1; j <= 1; j++) {
    cyl(a, 0x8c3e29, 0, 24, 7 * j, 2.11, 25, "y", 1.78);
    for (const y of [31, 34, 36]) cyl(a, 0xb96f4e, 0, y, 7 * j, 2.02, 0.77);
  }
}
function crane(a, s) {
  cyl(a, night, 0, 8.3, 0, 1.32, 16.6);
  box(a, gold, 0, 15, 0, 4.4, 5, 5.45);
  box(a, night, 0, 16, -2.8, 3.82, 1.42, 0.22);
  for (const z of [-1.67, 1.67]) {
    beam(a, 0xf68c34, 0, 14.52, z, -s * 15, 24, z, 1.25);
    beam(a, night, 0, 21, z, -s * 15, 24, z, 0.23);
  }
  box(a, gold, -s * 15, 24, 0, 2, 1.83, 4.45);
  box(a, night, -s * 15, 18, 0, 0.13, 12, 0.13);
  box(a, 0xe04d3e, -s * 15, 11, 0, 5, 3.21, 6.76);
}
function highrise(a, s, i, nightScene) {
  const h = (nightScene ? 46 : 27) + 8 * Math.cos(i * 4);
  const glass = [0x253462, 0x203442, 0x38375b, 0x2c304e][i % 4];
  box(a, glass, 0, h / 2, 0, 17, h, 21.77);
  // The two end walls face racers on approach and in rear view. Carry
  // mullions and lights around the corner instead of leaving a blank slab.
  const trim = nightScene ? 0x685889 : [0x577293, 0x5b8e99, 0x936261][i % 3];
  for (let z = -10; z <= 10; z += 5)
    box(a, trim, s * 8.59, h / 2, z, 0.48, h, 0.43);
  for (const x of [-8, -4, 0, 4, 8])
    box(a, trim, x, h / 2, 0, 0.26, h, 22.13);
  for (let y = 2; y < h - 1; y += 4) {
    const sky = nightScene ? 0x355078 : y > h * 0.55 ? 0x79a9cb : 0x426786;
    for (let n = 0; n < 4; n++) {
      const lit = (y * (i + 1) + n * 9) % 7 < (nightScene ? 4 : 1);
      const tint = (i + n) % 2 ? 0xffd287 : 0xffecbf;
      (lit ? light : box)(a, lit ? tint : sky, s * 8.58, y, n * 5 - 7.5, 0.23, 2.57, 3.68);
      const on = (i * 17 + y * (n + 1)) % 11 < (nightScene ? 4 : 2);
      (on ? light : box)(a, on ? tint : sky, n * 4 - 6, y, 0, 3.1, 1.84, 22.01);
    }
    box(a, 0x253044, 0, y - 1.94, 0, 17.75, 0.34, 22.31);
  }
  box(a, trim, 0, h, 0, 17.92, 0.52, 22.4);
  box(a, night, 0, h + 0.72, 0, 12, 1.5, 14);
  if (i % 3 === 1) {
    cyl(a, steel, 0, h + 4.21, -4, 0.27, 6.2, "y", 0.08);
    lamp(a, 0, h + 7.32, -4, red, 0.19);
  }
}
// The illuminated posters share artwork per circuit. Canvas textures let the
// same illustrated marquees travel in the standalone build without image I/O.
function posterAtlas() {
  const art = new Map();
  return (b, i) => {
    const variant = i % 5;
    if (!art.has(variant)) {
      const canvas = document.createElement("canvas"),
        c = canvas.getContext("2d");
      if (!c.fillText) return;
      canvas.width = 384;
      canvas.height = 512;
      const [top, bottom, accent, name, tag] = [
        ["#fe1b68", "#57023e", "#ffdd27", "ENCORE", "BROADWAY"],
        ["#009dcb", "#122791", "#77ffc9", "N.Y.C.", "NEW YORK CITY"],
        ["#fb6613", "#b10411", "#fff658", "TURBO", "THE LAST LAP"],
        ["#4a10b6", "#0a0e55", "#05f9ed", "ARCADE", "AFTER HOURS"],
        ["#072865", "#0b1139", "#ffe000", "SUNDAY", "SERVICE KART"],
      ][variant];
      const g = c.createLinearGradient(0, 0, 384, 512);
      g.addColorStop(0, top);
      g.addColorStop(1, bottom);
      c.fillStyle = g;
      c.fillRect(0, 0, 384, 512);
      const dot = (x, y, r, col) => {
        c.beginPath();
        c.arc(x, y, r, 0, Math.PI * 2);
        c.fillStyle = col;
        c.fill();
      };
      if (variant === 1 || variant === 3) {
        dot(192, 182, 130, variant === 3 ? "#ff2d86" : "#edf6ff");
        for (let k = 0; k < 20; k++) {
          const h = 188 + 63 * Math.cos(k * 7.9) + 28 * Math.cos(k * 4.5);
          c.fillStyle = bottom;
          c.fillRect(20 * k, h, 21, 350 - h);
          for (let y = h + 10; y < 330; y += 11) {
            c.fillStyle = accent;
            c.fillRect(k * 20 + 3, y, 4, 5);
          }
        }
        c.fillStyle = bottom;
        c.fillRect(162, 126, 52, 206);
        c.fillRect(174, 96, 28, 40);
        c.fillRect(184, 42, 8, 70);
      } else {
        c.save();
        c.translate(192, 203);
        for (let j = 0; j < 18; j++) {
          c.rotate(Math.PI / 9);
          c.beginPath();
          c.moveTo(0, 0);
          c.lineTo(505, -72);
          c.lineTo(505, 22);
          c.closePath();
          c.fillStyle = "#ffffff24";
          c.fill();
        }
        c.restore();
        if (!variant) {
          c.beginPath();
          for (let j = 0; j < 10; j++) {
            const angle = (j * Math.PI) / 5,
              r = j % 2 ? 61 : 149;
            c.lineTo(192 + Math.sin(angle) * r, 203 - Math.cos(angle) * r);
          }
          c.closePath();
          c.fillStyle = accent;
          c.fill();
        } else {
          c.save();
          c.translate(192, 191);
          c.rotate(-0.16);
          dot(0, 0, 133, "#071439");
          dot(0, 0, 110, accent);
          dot(0, 0, 91, bottom);
          for (let j = 0; j < 8; j++)
            for (let k = 0; k < 4; k++) {
              c.fillStyle = (j + k) % 2 ? "#fbfcff" : "#121631";
              c.fillRect((j - 4) * 26, (k - 2) * 26, 26, 26);
            }
          c.restore();
        }
      }
      for (let x = 16; x <= 370; x += 16)
        for (let y of [12, 500]) dot(x, y, 3, "#fffed4");
      c.fillStyle = "#081332";
      c.fillRect(0, 334, 384, 138);
      c.textAlign = "center";
      c.font = "400 89px Bungee, sans-serif";
      c.fillStyle = accent;
      c.fillText(name, 192, 414, 348);
      c.font = "400 32px Bungee, sans-serif";
      c.fillStyle = "white";
      c.fillText(tag, 192, 458, 332);
      for (let y = 0; y < 512; y += 4) {
        c.fillStyle = "#03051524";
        c.fillRect(0, y, 384, 1);
      }
      const map = new T.CanvasTexture(canvas);
      map.colorSpace = T.SRGBColorSpace;
      map.anisotropy = 4;
      art.set(variant, new T.MeshBasicMaterial({ map }));
    }
    const image = new T.Mesh(new T.PlaneGeometry(16.8, 20.9), art.get(variant));
    image.rotation.y = Math.PI;
    image.position.set(0, 14.8, -0.53);
    b.add(image);
  };
}
function billboard(a, s, i, poster) {
  const colors = [0xf50055, 0x6434df, 0x1f89ef, 0xeaff00, 0x00bcaf, 0xe81d9c];
  const b = group(a, s * 11.34, 0, 0);
  b.rotation.y = -s * 1.06;
  box(b, night, 0, 14.8, 0, 17.5, 21.6, 0.78);
  poster(b, i);
  for (const v of sides)
    light(a, colors[(i + 3) % 6], s * 8.9, 19, v * 10, 1.1, 35, 0.48);
}
function memorial(a, sign) {
  const bronze = 0x4f4336;
  cyl(a, 0xb09166, 0, 1.78, 0, 5.3, 3.56, "y", 3.98);
  const b = group(a, 0, 4, 0);
  b.rotation.y = 0.64;
  b.scale.setScalar(1.68);
  ball(b, bronze, 0, 1.45, 0, 1.92, 0.83, 0.6);
  beam(b, bronze, -1, 1.56, 0, -1.84, 3.24, 0, 0.7);
  ball(b, bronze, -2.13, 3.26, 0, 0.81, 0.45, 0.47);
  for (const t of sides) {
    beam(b, bronze, 0.82, 1.27, t * 0.41, 1.52, 0, t * 0.44, 0.36);
    beam(b, bronze, -0.82, 1.27, t * 0.41, -1.54, 0.19, t * 0.44, 0.32);
  }
  ball(b, bronze, 0.23, 2.8, 0, 0.58, 0.86, 0.49);
  ball(b, bronze, 0, 3.8, 0, 0.42);
  cyl(b, bronze, 0, 4.04, 0, 0.74, 0.16);
  beam(b, bronze, -0.3, 3.1, 0, -1.44, 2.72, 0, 0.22);
  sign(a, "LAND RUSH", 0, 2, -5, 8, 1.88, "#724424");
}
function landmark(a, s, name, sign, i, poster) {
  switch (name) {
    case "Land Rush Statue":
      memorial(a, sign);
      break;
    case "Rock Fountain":
      fountain(a, false);
      break;
    case "Historical Museum":
      stripe(a, 0x982f19, 0, 4, 0, 9, 8, 23, "brick");
      for (let z = -9; z < 10; z += 3)
        cyl(a, chalk, s * 5.62, 3.7, z, 0.39, 7.4);
      box(a, 0xe0c4a4, 0, 7.53, 0, 13.4, 1.33, 25);
      break;
    case "Railroad Avenue":
      mill(a);
      return;
    case "Rose Bakery": {
      const cherry = 0xa6383e, rose = 0xf98e87, gilt = 0xffde9f;
      stripe(a, cherry, 0, 4.6, 0, 12, 9.2, 20, "boards");
      for (const y of [4.2, 9.2]) {
        box(a, timber, 1.5 * s, y, 0, 16, 0.46, 21);
        box(a, gilt, 9.5 * s, y, 0, 0.2, 0.21, 21);
      }
      for (let z = -10; z <= 10; z += 4) {
        box(a, rose, s * 9, 4.6, z, 0.3, 9.2, 0.3);
        lamp(a, s * 9, 3.4, z, 0xffde74, 0.42);
      }
      for (let z = -8; z <= 8; z += 4) {
        for (const y of [2, 6.7]) {
          box(a, gilt, s * 6, y, z, 0.38, 3.46, 2.72);
          box(a, z || y > 2 ? 0xff863e : night, s * 6.2, y, z, 0.22, 3.1, 2.4);
          for (const side of [-1, 1])
            box(a, rose, s * 6.4, y, z + side, 0.22, 3.24, 0.48).rotation.x = side * 0.18;
        }
      }
      for (let z = -10; z <= 10; z += 0.5)
        box(a, gilt, s * 9, 5, z, 0.12, 1.3, 0.12);
      box(a, rose, s * 9, 5.7, 0, 0.3, 0.26, 20.4);
      box(a, cherry, s * 7, 10.8, 0, 0.6, 3.6, 17);
      box(a, gilt, s * 7, 12.65, 0, 0.84, 0.25, 17.4);
      sign(a, "ROSE BAKERY", s * 7.4, 10.8, 0, 16, 3, "#941435", -s * 1.57);
      sign(a, "CUPCAKES", 0, 6.5, -10.1, 11, 3, "#941435");
      return;
    }
    case "Buster’s Diner":
      diner(a, s, sign);
      return;
    case "River Road":
      windmill(a);
      return;
    case "Gypsum Hills":
      butte(a, i);
      return;
    case "Cattle Guard":
      cattle(a, i);
      return;
    case "Riverfront Stadium":
      for (let z = -16; z <= 16; z += 4) {
        box(a, 0x96432b, 0, 6, z, 16, 12, 4);
        box(a, 0xffdfa7, s * 8, 6, z, 0.69, 12, 0.42);
        for (let j = 0; j < 6; j++)
          box(
            a,
            j % 2 ? 0x203453 : red,
            s * j,
            12.3 + j * 0.56,
            z,
            1.1,
            0.62,
            4,
          );
      }
      for (const z of [-15, 15]) {
        cyl(a, steel, 0, 14, z, 0.42, 28);
        for (let j = -3; j <= 3; j++)
          for (const y of [26, 27.6]) lamp(a, j * 1.6, y, z, chalk, 0.68);
      }
      sign(
        a,
        "RIVERFRONT STADIUM",
        s * 8.56,
        9,
        0,
        25,
        3,
        "#103266",
        -s * 1.57,
      );
      return;
    case "Keeper of the Plains":
      keeper(a);
      return;
    case "Exploration Place":
      return explorationPlace(a, s, sign);
    case "Century II":
      return centuryII(a, s, sign);
    case "Food Court":
      for (let k = -2; k <= 2; k++)
        market(group(a, 0, 0, k * 6), s, k + 2, true);
      break;
    case "Fountain":
      fountain(a, true);
      return;
    case "Cinema":
      box(a, 0x722a4e, 0, 6, 0, 7, 12, 25);
      for (let j = -9; j <= 9; j++) lamp(a, s * 4.1, 8, j, gold, 0.25);
      light(a, 0x4a1629, s * 4, 5, 0, 3, 4, 20);
      sign(a, "NOW SHOWING", s * 5.61, 5, 0, 13, 3, "#8a314d", -s * 1.57);
      break;
    case "Loading Dock":
      mall(a, s, i + 1, sign);
      break;
    case "Hangar 1":
    case "Assembly Hall":
      hangar(a, s, sign, 1);
      break;
    case "Test Flight":
      tower(a);
      return;
    case "Flight Line":
      jet(a, red);
      return;
    case "Castle Clinton":
      castle(a);
      break;
    case "SeaGlass Carousel":
      carousel(a);
      return;
    case "Staten Island Ferry":
      ferry(a, sign);
      return;
    case "Bowling Green":
      fountain(a, false);
      return;
    case "One Times Square":
      highrise(a, s, 2, true);
      billboard(a, s, 4, poster);
      cyl(a, steel, 0, 61, 0, 0.4, 21);
      lamp(a, 0, 62, 0, mint, 4.21);
      for (let j = 0; j < 10; j++)
        lamp(
          a,
          4 * Math.sin(0.628 * j),
          62,
          4 * Math.cos(0.628 * j),
          pink,
          0.64,
        );
      return;
    case "Red Steps":
      for (let k = 0; k < 21; k++)
        light(a, 0xe52a30, 0, 0.22 * k, k - 10, 14, 0.44 * k + 0.1, 1.2);
      return;
    case "Broadway":
      highrise(a, s, 1, true);
      billboard(a, s, 0, poster);
      break;
    case "Bryant Park":
    case "Marsha P. Johnson Park":
      for (let j = -2; j <= 2; j++) poplar(a, 0, j * 6, i + j);
      break;
    case "Domino Park":
      return refinery(a, s, sign);
    case "Northside Piers":
      crane(a, s);
      return;
  }
  sign(
    a,
    name.toUpperCase(),
    s * 8.71,
    6.31,
    0,
    15,
    2.45,
    "#17495a",
    -s * 1.35,
  );
}

// Generate each bank from the same samples as the road. Distances and x
// offsets therefore use the same signs as the steering code.
export function bankGeometry(route, st, id, strip = ribbon) {
  const s = st.water;
  return strip(route, st.start, st.end, {
    left: s * 9.41,
    right: s * (id === 6 ? 115 : 183),
    water: true,
    lift: -0.065,
  });
}
function bank(world, route, st, id) {
  const geo = bankGeometry(route, st, id);
  const mat = new T.MeshBasicMaterial({
    map: surface("water"),
    color: id === 11 ? 0x867792 : id === 9 ? 0x27afcb : 0x4da7be,
    side: T.DoubleSide,
  });
  world.add(new T.Mesh(geo, mat));
}
function plantBypass(route, id, at) {
  for (const cut of route.cuts) {
    for (let j = 2; j <= 8; j++) {
      const d = cut.start + (cut.span * j) / 10;
      const a = at(d, 0, cut);
      if (id === 7 || id === 8 || id === 10) {
        const color = id === 7 ? mint : id === 8 ? gold : pink;
        for (const s of sides) {
          box(a, night, s * 6.6, 4.85, 0, 0.44, 9.7, 0.4);
          light(a, color, s * 6.34, 4.85, 0, 0.13, 9.7, 0.26);
        }
        box(a, night, 0, 9.7, 0, 13.6, 0.6, 0.45);
        light(a, color, 0, 9.7, -0.31, 12.7, 0.28, 0.18);
      } else if (id === 4 || id === 5 || id === 12) {
        for (const s of sides)
          roundedFence(group(a, 6.5 * s, 0, 0), chalk, timber, 12.2);
      } else for (const s of sides) {
        if (id === 6 && cut.name === "Footbridge") {
          // Low lamps leave the sightline to the Keeper open from both forks.
          cyl(a, night, s * 6, 0.41, 0, 0.18, 0.84);
          luminous(cyl(a, 0xffdf7d, s * 6, 0.93, 0, 0.2, 0.21));
        } else streetlight(group(a, 6 * s, 0, 0), id);
      }
    }
  }
}
// These store fronts and piers fill existing openings on the racing line.
// Keep incidental props separate from named landmarks.
const streetscapes = {
  4: [[6, 0.77, 1, 22, kiowaDepot]],
  7: [[0, 0.547, 1, 20, towneWest]],
  8: [[0, 0.838, -1, 25, aviationMuseum]],
  9: [[1, 0.176, 1, 35, pierA]],
  10: [[4, 0.45, -1, 23, radioCity]],
};
export function landscapeTrack({ route, id, at, world, sign, block }) {
  const { streets, frame, length } = route;
  const landmarks = [...route.landmarks];
  for (const [sector, portion, side, lane, build] of streetscapes[id] ?? []) {
    const { start, end } = streets[sector];
    landmarks.push({ d: start + portion * (end - start), side, lane, build });
  }
  const samples = [];
  for (let d = 0; d < length; d += 5) samples.push(route.point(d));
  for (const c of route.cuts) samples.push(...c.path.getPoints(64));
  function clear(d, x, r) {
    const p = frame(d, x).pos;
    p.y = 0; // Building clearance is measured on the plan.
    return !samples.some((q) => p.distanceToSquared(q) < (r + 8.3) ** 2);
  }
  if (id === cloudCarnival) {
    carnivalWorld({ world, route, at, sign, clear });
    return;
  }
  if (id === pumpkinParade) {
    pumpkinWorld({ world, route, at, sign, clear });
    return;
  }
  if (isGrandPrix(id)) {
    grandPrixWorld({ world, route, id, at, sign, clear });
    return;
  }
  if (id >= 15) {
    cosmo({ world, route, id, at, sign, sailboat, streetlight, fountain, clear, block });
    plantBypass(route, id, at);
    return;
  }
  const closeToMark = (d, s, spacing) =>
    landmarks.some((mark) => {
      // Give the vertical Radio City sign room to clear the nearest LED boards.
      const margin = mark.build === radioCity && d < mark.d ? 44 : 0;
      return mark.side === s && Math.abs(d - mark.d) < spacing + margin;
    });
  const poster = posterAtlas();
  const animations = [];
  // Movable props are batched in local coordinates so that their world
  // transforms can change without re-uploading vertices or instance data.
  function animate(d, x, build, tick) {
    const prop = group();
    build(prop);
    batch(prop, surface);
    const { pos, yaw } = frame(d, x);
    prop.position.copy(pos);
    prop.rotation.y = yaw;
    world.add(prop);
    animations.push((time, eye) => {
      prop.visible = eye.distanceToSquared(pos) < 285 * 285;
      if (prop.visible) tick(prop, time, pos, yaw);
    });
  }
  function flyover(d) {
    const vec = frame(d).side;
    animate(
      d,
      0,
      (a) => jet(a),
      (obj, t, p, yaw) => {
        const x = (((t + d * 0.031) % 16) - 8) * 42;
        obj.position.copy(p).addScaledVector(vec, x);
        obj.position.y = p.y + 20 + Math.abs(x) * 0.09;
        obj.rotation.y = yaw + Math.PI / 2;
        obj.rotation.z = -0.14;
      },
    );
  }
  if (id === 12) gypHills(route,at,sign,windmill,cattle);
  if (id === 13) hutchinson({route,at,sign,mill});
  if (id === 14) {
    eastRiverBridges(route,world,sign,sailboat);
    bridgeParks({route,at,sign,fountain,block});
  }
  for (const [i, mark] of landmarks.entries()) {
    if (id >= 12) break;
    const { d, side: s, name } = mark;
    if (mark.build) {
      mark.build(at(d, s * mark.lane), s, sign);
      continue;
    }
    if (name === "Williamsburg Bridge") {
      bridge(at(d), sign);
      continue;
    }
    const radius =
      name === "Gypsum Hills"
        ? 22
        : [
              "SeaGlass Carousel",
              "Castle Clinton",
              "Exploration Place",
              "Century II",
            ].includes(name)
          ? 14
          : name === "Fountain"
            ? 6
            : 11;
    const distance = name === "Century II" || name === "Domino Park" ? 26 : radius + 9;
    const a = at(d, s * distance);
    landmark(a, s, name, sign, i, poster);
    if (name === "Keeper of the Plains") keeperBridge(world, route, d + 41);
  }
  if (id === 8) {
    flyover(98);
    flyover(1680);
    flyover(3101);
    flyover(4408);
  }
  if (id === 11) for (const d of [343, 538, 722]) crane(at(d, -25), -1);
  if (id === 4) waterTower(at(81, -32), sign);
  for (const [k, st] of streets.entries()) {
    const w = st.water;
    if (w) bank(world, route, st, id);
    const l = st.end - st.start;
    const n = Math.max(1, Math.round(l / 21));
    const inside = id === 7 && k >= 3 && k <= 7;
    for (let j = 0; j < n; j++) {
      const i = k * 27 + j,
        d = st.start + ((j + 0.5) * l) / n;
      if (id === 14 && ((d > 137 && d < 1070) || (d > 3100 && d < 4165))) continue;
      if (inside) {
        const a = at(d);
        for (let s of sides) {
          box(a, 0x423b52, s * 8.25, 14.53, 0, 18, 1, 30).rotation.z =
            -s * 0.12;
          beam(a, 0x795979, s * 14, 11.37, 0, 0, 15.1, 0, 0.42);
          light(a, i % 3 ? mint : pink, 7 * s, 13.28, 0, 0.46, 0.18, 12);
        }
        box(a, 0x413049, 0, 11.93, 0, 32, 0.36, 0.38);
      }
      if (id === 8 && k === 5 && j % 2 === 0) archedTruss(at(d), steel, 13, 13);
      if (id === 6 && [1, 12].includes(k) && j === 1)
        archedTruss(at(d), 0x34636f, 17, 10);
      if (id === 5 && k === 4 && j === 4) {
        const a = at(d);
        for (const s of sides) butte(group(a, s * 24, 0, 0), 1);
        for (let e = -2; e < 3; e++)
          ball(a, e % 2 ? 0x913f2b : 0xbe603d, e * 7, 16, 0, 7.21, 6.61, 10);
      }
      for (const s of sides) {
        if (!clear(d, 11 * s, 1.5)) continue;
        const pole = at(d, 10.3 * s);
        if (w === s) {
          roundedFence(pole, 0xe6e9df, 0x233647, l / n + 0.46);
          if (i % 3 === 0) streetlight(pole, id);
          if (id !== 6 && j % 4 === 2 && !closeToMark(d, s, 50)) {
            const x = (48 + 12 * Math.sin(i)) * s;
            if (clear(d, x, 12)) {
              const a = at(d, x);
              a.rotation.y += 0.53 * Math.sin(i);
              sailboat(a, i);
            }
          }
          if (id === 6 && i % 7 === 0 && clear(d, 65 * s, 12)) {
            const a = at(d, 65 * s);
            ball(a, 0x567733, 0, -0.3, 0, 8, 1.12, 11);
            poplar(a, 0, 3, i);
            poplar(a, 1, -6, i + 2);
          }
          continue;
        }
        if ([4, 6, 7, 9, 10, 11, 13].includes(id) && !(id === 4 && k > 0) &&
          !(id === 13 && d>735 && d<805))
          box(
            pole,
            id === 10
              ? 0x443751
              : id === 7
                ? 0x51415c
                : id === 4
                  ? 0xcdb897
                  : 0xb1afa6,
            -s * 1.37,
            -0.1,
            0,
            8.64,
            0.22,
            l / n + 1.57,
          );
        if (id === 4 || id === 5 || id === 12) {
          if (k === 0 && i % 2 === 0) streetlight(pole, id);
          else
            roundedFence(pole, k % 2 ? 0xf5e7bc : timber, timber, l / n + 0.33);
          if (
            j % 4 === 2 &&
            s < 0 &&
            clear(d, 13 * s, 3.2) &&
            !closeToMark(d, s, 34)
          )
            spectators(at(d, 13 * s), i);
        } else if (id === 8) {
          if (i % 3 === 0) {
            for (const y of [1, 6])
              box(pole, steel, 0, y, 0, 0.23, 2 * y, 0.23);
            for (let k = -1; k <= 1; k++)
              lamp(pole, 0, 11.8, k * 0.8, 0xfffae2, 0.43);
          }
        } else if (id === 7) {
          if (!inside && i % 2 === 1) streetlight(pole, id);
          // Haunt the edges between the three ground-level crossings.
          if (
            s === (k % 2 ? 1 : -1) &&
            (j === Math.floor(n * 0.18) || j === Math.floor(n * 0.5) || j === Math.floor(n * 0.82))
          ) {
            animate(
              d,
              8.35 * s,
              (a) => ghost(a, i % 3 ? mint : 0xf68bff, i, s),
              (o, t, p, yaw) => {
                const drift = 1.4 * Math.cos(i + t * 1.16);
                o.position.x = p.x + drift * Math.cos(yaw);
                o.position.z = p.z - drift * Math.sin(yaw);
                o.position.y = p.y + 0.73 * Math.sin(i + t * 2.1);
                o.rotation.y = yaw - s * 0.48 + 0.32 * Math.sin(i + t);
              },
            );
          }
        } else {
          if (id === 6 && s === 1 && k === 4) continue;
          if (i % 2 === 0 && !closeToMark(d, s, id===13 ? 52 : 26) &&
            !(id===13 && s>0 && d>740 && d<1190)) streetlight(pole, id);
          if (clear(d, s * 11.95, 3) && !closeToMark(d, s, 28)) {
            if (i % 7 === 1 && s < 0) spectators(at(d, s * 11.95), i);
            else if (id === 10 && i % 3 === 0) taxi(at(d, s * 11.95));
            else if ((id === 11 || id === 9) && i % 8 === 3)
              market(at(d, s * 11.95), s, i, false);
          }
        }
        if (closeToMark(d, s, id >= 12 ? 52 : 36)) continue;
        if (!clear(d, 22 * s, 11.64)) continue;
        const a = at(d, 22 * s);
        const t = i + (s + 1) * 3;
        switch (id) {
          case 4:
            if (k === 0 || (k === 1 && j < 6)) {
              if (i % 6 === 4) {
                market(group(a, 6 * s, 0, 0), s, t, false);
                poplar(a, -4, 6, t + 7, true);
              } else
                block(
                  a,
                  s,
                  t,
                  6 + (t % 3) * 3,
                  t % 4 === 0
                    ? ["FEED & SEED", "BOOKS", "SODA", "HARDWARE"][
                        Math.floor(t / 4) % 4
                      ]
                    : null,
                );
            } else if (k >= 4 && s < 0) tanker(a, t);
            // Keep two extra mills along the rail spur near Railroad Avenue.
            else if (i % 50 === 12) mill(a);
            else if (i % 2 === 0) cattle(a, t);
            else {
              poplar(a, 0, 0, t + 7, true);
              poplar(a, 5, 8, t);
            }
            if (clear(d, 47 * s, 18))
              for (let b = -7; b <= 7; b++)
                box(
                  a,
                  b % 2 ? gold : 0xe6a631,
                  b * 1.91 - 25 * s,
                  0.46,
                  0,
                  1.77,
                  1.09,
                  23,
                );
            break;
          case 5:
            if (t % 3 === 0) windmill(a);
            else if (t % 4 === 1) cattle(a, i);
            else {
              pine(a, 5, 2, i);
              pine(a, -1, -5, t + 4);
            }
            if (clear(d, 51 * s, 25) && (i % 2 || k === 4))
              butte(at(d, s * 51), t);
            break;
          case 6:
            if (k >= 7 && k <= 9 && i % 3 !== 2)
              block(a, s, t, 6 + (t % 5) * 3, null);
            else {
              poplar(a, 0, 2, t);
              poplar(a, -7, -6, t + 4);
              box(a, 0x658638, s * 6, 0.47, 0, 2.4, 1, 17);
            }
            if (i % 3 === 0 && clear(d, s * 57, 16))
              highrise(at(d, s * 57), s, t, false);
            break;
          case 7:
            if (
              (k === 4 && j === 5 && s === -1) ||
              (k === 6 && j === 5 && s === 1)
            )
              mallShop(group(a, s * 4, 0, 0), s, k === 4, sign);
            else if (inside) mall(group(a, s * 4, 0, 0), s, t, sign);
            else {
              if (i % 4 !== 0) {
                stripe(a, 0x5e5368, 0, 6, 0, 16, 12, 22, "brick");
                box(a, 0x282338, s * 8.37, 4, 0, 0.74, 8, 12);
                for (let y = 1; y <= 8; y++)
                  box(a, 0x807788, s * 8.81, y, 0, 0.21, 0.1, 12);
                if (t % 5 === 0)
                  sign(
                    a,
                    "TOWNE WEST",
                    s * 8.57,
                    10,
                    0,
                    17,
                    2.51,
                    "#461e4b",
                    -s * 1.57,
                  );
              } else {
                pine(a, 0, 6, t);
                pine(a, -3, -2, t + 4);
              }
            }
            break;
          case 8:
            if (s < 0 && i % 2 === 0 && clear(d, 36 * s, 24))
              jet(at(d, 36 * s), t % 3 ? blue : red);
            if (s > 0 && i % 2 === 0 && clear(d, 28 * s, 19))
              hangar(at(d, 28 * s), s, sign, i);
            if (i % 14 === 4 && s < 0) tower(a);
            if (i % 3 === 1 && clear(d, s * 70, 20))
              hangar(at(d, 70 * s), s, sign, i);
            break;
          case 9:
            if (k >= 6 && j % 3 !== 2) highrise(at(d, 25 * s), s, t, false);
            else {
              poplar(a, 0, 0, t + 7, true);
              poplar(a, 5, -6, t);
              poplar(a, -6, 8, t + 3);
            }
            if (i % 2 === 1 && clear(d, 63 * s, 16))
              highrise(at(d, s * 63), s, t + 1, false);
            break;
          case 10:
            if (k === 8 && s < 0 && j > 5) {
              poplar(a, 0, 0, t + 7, true);
              poplar(a, 4, 8, i);
              break;
            }
            const b = group(a, -s * 5.8, 0, 0);
            highrise(b, s, t, true);
            if (t % 4 !== 1) billboard(b, s, t, poster);
            else {
              box(b, red, s * 10, 5.2, 0, 3, 1.1, 19);
              for (let n = -8; n <= 8; n++)
                lamp(b, s * 11.59, 5.2, n, chalk, 0.31);
              sign(
                b,
                "BROADWAY",
                s * 9,
                7.72,
                0,
                16,
                3.3,
                "#92184a",
                -s * 1.57,
              );
            }
            break;
          case 11:
            if (i % 5 === 0) {
              poplar(a, 0, 0, t + 7, true);
              poplar(a, 5, 7, t);
            } else block(a, s, t, 9 + 3 * (i % 5), null);
            if (i % 5 === 3 && clear(d, s * 56, 19))
              factory(at(d, s * 56), s);
            break;
          case 12: {
            if (k===0 || k===1) {
              if (t%8===0) windmill(a);
              else if (t%7===1) cattle(a,t);
              else if (t%5===0) poplar(a,0,0,t,true);
            } else if (t%11===0) cattle(a,t);
            else if (t%3===1) pine(a,0,0,t);
            const cliff = k===3 || k===4 || k===6 || k===9;
            const x = s*(cliff ? 43 : 78);
            if (t%(cliff ? 3 : 5)===0 && clear(d,x,cliff ? 29 : 46))
              mesa(at(d,x),t,cliff ? 22 : 34, (cliff ? 23:31)+9*Math.sin(t));
            if (t%6===1 && clear(d,s*142,73))
              mesa(at(d,s*142),t+1,55,40+11*Math.cos(t));
            break;
          }
          case 13: {
            if (d>740 && d<2300) {
              if (t%4===0) market(a,s,t,true);
              else poplar(a,0,0,t,true);
              if (t%3===0) pine(a,6,-7,t);
              if (i%3===0 && clear(d,55*s,17)) block(at(d,55*s),s,t,12,null);
            } else if (t%7===2) poplar(a,0,0,t,true);
            else if (t%11===0 && d<760) mill(a);
            else block(a,s,t,8+(t%3)*3,
              t%4===1 ? ["ANTIQUES","COFFEE","BLUE DRAGONS","SALT CITY"][Math.floor(t/4)%4] : null);
            break;
          }
          case 14: {
            const park = (d > 1880 && d < 2480) || (d > 4760 && d < 5660);
            if (park) {
              if (i%3 === 0) market(a,s,t,false);
              else poplar(a,0,0,t,true);
              if (i%2===0) poplar(a,s*5,6,t+1);
            } else if (i%4===1 && d < 3000) taxi(a,s);
            else if (d < 3000) block(a,s,t,9+t%4*3,null);
            else highrise(a,s,t,false);
            if (d>4300 && Math.abs(frame(d,s*60).pos.z)>342 &&
                i%2===0 && clear(d,s*60,19)) highrise(at(d,s*60),s,i,true);
            break;
          }
        }
      }
    }
  }
  plantBypass(route, id, at);
  world.userData.animate = (time, eye) => {
    for (const fn of animations) fn(time, eye);
  };
}
