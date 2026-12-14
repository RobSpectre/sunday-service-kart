import * as T from "three";
import { ball, box, cyl, group, luminous } from "./scenery-parts.js";
import { market, spectators } from "./scenery.js";

// Keep the town filler out of these two parcels, including the approaches.
// Centre distances are metres from the grid. Positive is the driver's right.
const stageD = 2158,
  siteD = 2465;
export function sharonParcel(d, side) {
  return (
    (side >= 0 && d > stageD - 77 && d < stageD + 59) ||
    (side <= 0 && d > siteD - 74 && d < siteD + 84)
  );
}

const sides = [-1, 1];
const dark = 0x151932,
  metal = 0x748aa4,
  chrome = 0xd9eaf5,
  white = 0xfff7d8,
  yellow = 0xffc31b,
  orange = 0xf8790d,
  coral = 0xff3749,
  aqua = 0x1cebd2,
  plum = 0x601074;

function beam(a, tint, x, y, z, X, Y, Z, width) {
  const axis = new T.Vector3(X - x, Y - y, Z - z);
  const b = box(
    a,
    tint,
    (x + X) / 2,
    (y + Y) / 2,
    (z + Z) / 2,
    width,
    width,
    axis.length(),
  );
  b.quaternion.setFromUnitVectors(new T.Vector3(0, 0, 1), axis.normalize());
  return b;
}

function truss(a, color, length, span, bays, weight) {
  for (const s of sides)
    box(a, color, (s * span) / 2, length / 2, 0, weight, length, weight);
  for (let j = 0; j < bays; j++) {
    const x = (j % 2 ? -0.5 : 0.5) * span;
    beam(
      a,
      color,
      x,
      (j * length) / bays,
      0,
      -x,
      ((j + 1) * length) / bays,
      0,
      weight * 0.82,
    );
  }
}

function festivalArt(c) {
  c.fillStyle = "#20123f";
  c.fillRect(0, 0, 512, 128);
  // A sunburst printed behind a two-tone festival playbill.
  for (let i = 0; i < 28; i++) {
    const a = (i * Math.PI) / 14;
    c.fillStyle = i % 2 ? "#53164b" : "#3e154e";
    c.beginPath();
    c.moveTo(237, 63);
    for (const q of [a, a + 0.213])
      c.lineTo(237 + 320 * Math.cos(q), 63 + 320 * Math.sin(q));
    c.fill();
  }
  c.lineWidth = 4;
  c.strokeStyle = "#ffb21c";
  c.strokeRect(5, 5, 502, 118);
  c.textAlign = "center";
  c.textBaseline = "middle";
  c.font = "400 79px Bungee, sans-serif";
  for (const [word, x, w] of [
    ["SOUTH", 111, 197],
    ["SHARON", 381, 230],
  ]) {
    c.fillStyle = "#f0512e";
    c.fillText(word, x, 73, w);
    c.fillStyle = "#fff6c3";
    c.fillText(word, x, 67, w);
  }
  c.translate(237, 64);
  c.rotate(-0.18);
  c.fillStyle = "#18ecd0";
  c.fillRect(-25, -28, 50, 56);
  c.font = "400 35px Bungee,sans-serif";
  c.fillStyle = "#21163c";
  c.fillText("BY", 0, 2, 44);
}

function dataCenterArt(c) {
  c.fillStyle = "#fff";
  c.fillRect(0, 0, 512, 128);
  c.textAlign = "center";
  c.textBaseline = "middle";
  c.font = "800 69px Barlow,sans-serif";
  c.fillStyle = "#17233c";
  c.fillText("Google", 128, 60, 215);
  c.fillStyle = "#17396b";
  c.fillRect(249, 0, 263, 128);
  c.fillStyle = "#f4faff";
  c.font = "400 48px Bungee,sans-serif";
  c.fillText("DATA", 381, 39);
  c.fillText("CENTER", 381, 86, 232);
  ["#4285f4", "#ea4335", "#fbbc04", "#34a853"].forEach((c1, j) => {
    c.fillStyle = c1;
    c.fillRect(62 * j, 116, 63, 12);
  });
}

function band(a) {
  const kit = group(a, 0, 2.9, 0);
  cyl(kit, coral, 0, 1.2, 0, 1.28, 1.71, "z");
  cyl(kit, chrome, 0, 1.2, -0.85, 1.31, 0.13, "z");
  cyl(kit, dark, 0, 1.2, -0.95, 1.17, 0.11, "z");
  for (let i = 0; i < 12; i++) {
    const theta = (i * Math.PI) / 6;
    ball(
      kit,
      yellow,
      0.56 * Math.sin(theta),
      1.2 + 0.56 * Math.cos(theta),
      -1.03,
      0.17,
      0.17,
      0.056,
    );
  }
  for (const s of sides) {
    cyl(kit, coral, s * 0.84, 2.72, 0, 0.74, 0.86);
    cyl(kit, chrome, s * 0.84, 3.13, 0, 0.76, 0.12);
    cyl(kit, chrome, s * 2.47, 1.84, 0, 0.064, 3.68);
    cyl(kit, yellow, s * 2.47, 3.71, 0, 1.08, 0.09).rotation.z = s * 0.22;
    beam(kit, chrome, s * 1.53, 2.19, -0.6, s * 2.47, 0.14, -0.6, 0.11);
    const player = group(a, s * 5.9, 2.9, -2.51);
    player.userData.guitarist = s;
    for (const k of sides) {
      cyl(player, dark, k * 0.43, 0.87, 0, 0.27, 1.74);
      ball(player, 0x6b321a, k * 0.43, 0.19, -0.13, 0.37, 0.23, 0.53);
    }
    ball(player, s > 0 ? aqua : coral, 0, 2.08, 0, 0.99, 0.99, 0.59);
    ball(player, 0xffb97c, 0, 3.54, 0, 1.02);
    for (const k of sides)
      ball(player, dark, k * 0.34, 3.51, -0.95, 0.1, 0.16, 0.08);
    cyl(player, s > 0 ? white : yellow, 0, 4.16, 0, 1.36, 0.2);
    cyl(player, s > 0 ? white : yellow, 0, 4.5, 0, 0.87, 0.63, "y", 0.7);
    const guitar = group(player, 0, 1.97, -0.76);
    guitar.rotation.z = s * 0.36;
    ball(guitar, s > 0 ? orange : aqua, -0.62 * s, 0, 0, 0.92, 0.96, 0.24);
    ball(guitar, s > 0 ? orange : aqua, 0.29 * s, 0, 0, 0.71, 0.74, 0.24);
    cyl(guitar, dark, 0, 0, -0.24, 0.29, 0.1, "z");
    box(guitar, 0x703f25, s * 1.91, 0, 0, 2.83, 0.29, 0.23);
    box(guitar, yellow, 3.43 * s, 0, 0, 0.7, 0.53, 0.23);
    for (const k of sides) {
      const x = k === s ? s * 1.66 : -s * 0.79;
      beam(guitar, 0xffb97c, k * 0.8, 0.74, 0.61, x, 0, -0.29, 0.37);
      ball(guitar, 0xffb97c, x, 0, -0.29, 0.25);
    }
    cyl(player, chrome, -0.77 * s, 1.69, -1.56, 0.068, 3.38);
    cyl(player, dark, -0.77 * s, 3.38, -1.56, 0.18, 0.64, "z");
  }
}

function concert(at, sign) {
  const a = at(stageD, 28);
  a.rotation.y -= 0.715;
  box(a, dark, 0, 1.4, 0, 31, 2.8, 13);
  box(a, metal, 0, 2.8, 0, 31, 0.19, 13);
  box(a, 0x241234, 0, 7.1, 6.35, 31, 9, 0.52);
  box(a, plum, 0, 12.6, 0, 33, 0.77, 14);
  for (const s of sides) {
    for (const z of [-5.9, 5.9])
      truss(group(a, s * 14.46, 0, z), chrome, 12.5, 1.35, 11, 0.23);
    // A line array on either wing, with twin woofers in each cabinet.
    for (let i = 0; i < 3; i++) {
      const rack = group(a, 11.4 * s, 4.16 + i * 2.6, -4.5);
      box(rack, 0x080e22, 0, 0, 0, 3.31, 2.49, 2.46);
      for (const k of sides) {
        cyl(rack, metal, k * 0.79, 0, -1.26, 0.718, 0.18, "z");
        cyl(rack, dark, k * 0.79, 0, -1.38, 0.58, 0.12, "z");
        cyl(rack, chrome, k * 0.79, 0, -1.45, 0.21, 0.091, "z");
      }
    }
    for (const h of [1.78, 2.27])
      luminous(
        box(a, h > 2 ? coral : yellow, s * 7.3, h, -6.55, 14.54, 0.21, 0.18),
      );
  }
  const gantry = group(a, -15, 11.4, -6.1);
  gantry.rotation.z = -Math.PI / 2;
  truss(gantry, chrome, 30, 1.43, 22, 0.2);
  box(a, dark, 0, 15, -6.37, 25.5, 6.86, 0.59);
  sign(
    a,
    "SOUTH BY SHARON",
    0,
    15,
    -6.72,
    24.87,
    6.14,
    "#20123f",
    0,
    festivalArt,
  );
  for (const s of sides)
    for (let i = -10; i <= 10; i++) {
      luminous(
        ball(a, i % 2 ? aqua : yellow, 1.19 * i, 15 + 3.29 * s, -6.75, 0.16),
      );
    }
  for (let j = -4; j <= 4; j++) {
    const lamp = group(a, j * 2.34, 10.17, -6.29);
    cyl(lamp, dark, 0, 0, 0, 0.71, 1.13, "z");
    luminous(
      cyl(
        lamp,
        [coral, yellow, aqua][(j + 4) % 3],
        0,
        0,
        -0.61,
        0.56,
        0.15,
        "z",
      ),
    );
  }
  band(a);
  for (let d = -41; d <= 42; d += 5) {
    const barrier = at(stageD + d, 10.28);
    barrier.userData.breakable = "rail";
    box(barrier, dark, 0, 0.87, 0, 0.24, 1.75, 5.12);
    luminous(
      box(barrier, d < 0 ? aqua : coral, 0.15, 1.54, 0, 0.13, 0.21, 5.12),
    );
  }
  for (let j = -3; j <= 2; j++) {
    const crowd = at(stageD + 9 * j, 12.65);
    spectators(crowd, j + 3);
  }
  for (const d of [-48, 42])
    market(at(stageD + d, 14), 1, d > 0 ? 1 : 0, false);
  // The back wall is a single animated bank of LEDs, batched separately
  // from the fixed scenery so the lights can pulse to the Sharon tempo.
  const bars = new T.InstancedMesh(
    new T.BoxGeometry(),
    new T.MeshBasicMaterial(),
    27,
  );
  const obj = new T.Object3D(),
    color = new T.Color();
  for (let i = 0; i < 27; i++)
    bars.setColorAt(i, color.set([aqua, coral, yellow][Math.floor(i / 3) % 3]));
  bars.frustumCulled = false;
  a.add(bars);
  return (time, eye) => {
    bars.visible = eye.distanceToSquared(a.position) < 215 ** 2;
    if (!bars.visible) return;
    for (let i = 0; i < 27; i++) {
      const beat = (time * 155) / 60;
      const h =
        1.2 +
        6.4 *
          Math.abs(
            Math.sin(beat * Math.PI * 0.5 + i * 0.37) *
              Math.cos(i * 1.7 + beat * 0.4),
          );
      obj.position.set((i - 13) * 0.92, 2.91 + h / 2, 5.98);
      obj.scale.set(0.73, h, 0.18);
      obj.updateMatrix();
      bars.setMatrixAt(i, obj.matrix);
    }
    bars.instanceMatrix.needsUpdate = true;
  };
}

function crane(a) {
  const mast = group(a, -15, 0, -5);
  box(mast, metal, 0, 0.9, 0, 6, 1.8, 6);
  for (const s of sides) {
    truss(group(mast, 0, 0, s * 1.43), yellow, 24, 2.88, 10, 0.33);
    const end = group(mast, s * 1.43);
    end.rotation.y = Math.PI / 2;
    truss(end, yellow, 24, 2.88, 10, 0.32);
  }
  box(mast, dark, 0, 24, 0, 4, 0.7, 4);
  box(mast, yellow, 1, 25.4, 0, 4, 2.5, 3.6);
  box(mast, 0x1b4866, 1.4, 25.7, -1.69, 2.64, 1.46, 0.46);
  for (const s of sides) {
    const boom = group(mast, -9, 27.5, s * 1.27);
    boom.rotation.z = -Math.PI / 2;
    truss(boom, yellow, 44, 2.17, 22, 0.28);
    beam(mast, dark, 0, 33, s * 1.28, s < 0 ? -9 : 31, 28.6, s * 1.28, 0.14);
    beam(mast, yellow, s * 1.42, 28, 0, 0, 33, 0, 0.36);
  }
  for (let x = -8; x <= 34; x += 2)
    box(mast, yellow, x, 26.46, 0, 0.22, 0.25, 2.65);
  for (let x = -9; x <= -5; x += 1.34)
    box(mast, metal, x, 26, 0, 1.22, 4, 3.41);
  luminous(ball(mast, coral, 0, 33.1, 0, 0.33));
  for (const s of sides) {
    box(mast, dark, 26 + 0.4 * s, 23.71, 0, 0.083, 5.56, 0.1);
    beam(mast, dark, 26, 20.94, 0, 26 + s * 4.19, 19.1, 0, 0.12);
    box(mast, orange, 26, 19 + 0.53 * s, 0, 12.26, 0.18, 1.27);
  }
  box(mast, orange, 26, 19, 0, 12.26, 1, 0.24);
  box(mast, dark, 26, 21, 0, 1.42, 1.46, 1.32);
}

function excavator(a) {
  // Crawler treads, cab, hydraulic arm and a bucket sunk into the spoil.
  for (const s of sides) {
    const belt = group(a, 0, 0, 1.43 * s);
    box(belt, dark, 0, 0.79, 0, 6.52, 1.58, 1.09);
    for (let x = -3.16; x < 3.32; x += 1.05) {
      cyl(belt, metal, x, 0.8, 0, 0.67, 1.12, "z");
      cyl(belt, dark, x, 0.8, 0, 0.37, 1.16, "z");
    }
  }
  box(a, yellow, 0, 2.54, 0, 6.71, 1.83, 4.35);
  box(a, dark, 0, 2.21, 0, 6.8, 0.47, 4.45);
  box(a, 0x1d4256, 1.28, 4.76, -0.74, 3.28, 2.87, 2.6);
  box(a, yellow, 1.28, 6.33, -0.74, 3.57, 0.36, 2.96);
  box(a, yellow, 1.3, 4.71, -2.05, 0.21, 2.95, 0.09);
  luminous(cyl(a, orange, 0.21, 6.8, -1.48, 0.22, 0.46));
  beam(a, yellow, -2.44, 3.23, 0, -5.7, 9.32, 0, 1.03);
  beam(a, yellow, -5.7, 9.32, 0, -10, 9.14, 0, 1.03);
  beam(a, orange, -9.73, 10.65, 0, -11.64, 3.35, 0, 1.14);
  beam(a, chrome, -2.42, 2.91, -0.67, -6.15, 8.54, -0.67, 0.33);
  beam(a, dark, -2.42, 2.91, -0.67, -4.87, 6.59, -0.67, 0.49);
  for (const [x, y] of [
    [-2.44, 3.23],
    [-5.7, 9.32],
    [-10, 9.14],
    [-11.6, 3.4],
  ])
    cyl(a, dark, x, y, 0, 0.44, 1.22, "z");
  box(a, metal, -11.5, 2.57, 0, 1.26, 2.29, 2.96).rotation.z = 0.31;
  box(a, dark, -10.56, 1.57, 0, 2.67, 0.41, 2.96).rotation.z = -0.16;
}

function construction(at, sign) {
  const a = at(siteD, -38);
  a.rotation.y += 0.78;
  box(a, 0xcda36c, 0, -0.3, 0, 48, 0.73, 28);
  box(a, 0xd0c9b7, 0, 0.28, 8, 41, 0.76, 19);
  for (const z of [0, 8, 16]) {
    for (let i = -3; i <= 3; i++) {
      const x = i * 6.45;
      box(a, 0x924839, x, 8.4, z, 0.63, 16.8, 0.64);
      for (const y of [5.4, 10.8, 16.2]) {
        box(a, orange, x, y, z, 1.1, 0.48, 0.94);
        if (z < 16) box(a, metal, x, y, z + 4, 0.46, 0.61, 8);
      }
    }
    for (const h of [5.4, 10.8, 16.2]) {
      box(a, 0x884133, 0, h, z, 39.8, 0.56, 0.41);
      box(a, orange, 0, h + 0.27, z, 40, 0.15, 0.58);
    }
  }
  // The east bay is already clad. The other end remains exposed steel.
  box(a, chrome, 9.6, 5.65, -0.24, 19.1, 10.9, 0.76);
  for (let i = 0; i < 3; i++) {
    const x = 3.18 + i * 6.45;
    box(a, 0x36435e, x, 2.8, -0.77, 5.67, 4.65, 0.36);
    for (let r = 0; r < 7; r++)
      box(a, metal, x, 0.96 + 0.62 * r, -1.06, 5.48, 0.24, 0.39);
    const unit = group(a, x, 12.25, 3);
    box(unit, chrome, 0, 0, 0, 5.79, 3.11, 5.75);
    for (const s of sides) {
      cyl(unit, dark, s * 1.32, 0, -2.88, 1.15, 0.24, "z");
      for (const angle of [0, 1, 2])
        box(unit, metal, s * 1.32, 0, -3.02, 0.19, 2.08, 0.16).rotation.z =
          angle;
    }
    beam(a, metal, -19.34, 5.4 * i, 0, -12.9, 5.4 * (i + 1), 0, 0.34);
    beam(a, metal, -12.9, 5.4 * i, 0, -19.34, 5.4 * (i + 1), 0, 0.34);
  }
  box(a, dark, 1.5, 13.3, -1.19, 25.5, 6.86, 0.53);
  sign(
    a,
    "Google Data Center",
    1.5,
    13.3,
    -1.51,
    24.88,
    6.25,
    "#17396b",
    0,
    dataCenterArt,
  );
  crane(a);
  excavator(group(a, 9, 0, -10));
  for (let j = 0; j < 9; j++)
    ball(
      a,
      j % 2 ? 0xc28d4b : 0xb37338,
      -8 + j * 1.24,
      0,
      -11 - (j % 3) * 1.87,
      2.28,
      1.25 + Math.cos(j) * 0.74,
      2.26,
    );
  for (let j = 0; j < 7; j++) {
    const stack = at(siteD - 38 + j * 3.15, -17);
    box(stack, dark, 0, 0.71, 0, 4, 0.7, 2.56);
    for (const y of [1.22, 1.68, 2.14])
      box(stack, orange, 0, y, 0, 4.53, 0.39, 2.1);
  }
  for (let j = -12; j < 15; j++) {
    const p = at(siteD + j * 4.6, -10.64);
    p.userData.breakable = "rail";
    box(p, metal, 0, 1.29, 0, 0.17, 2.62, 0.17);
    box(p, 0x21436c, 0, 0.73, 2.3, 0.18, 1.52, 4.69);
    for (const h of [1.78, 2.23]) box(p, orange, 0, h, 2.3, 0.19, 0.112, 4.64);
    for (let i = 0; i < 4; i++)
      box(
        p,
        i % 2 ? white : orange,
        -0.115,
        0.74,
        0.51 + i * 1.12,
        0.08,
        0.97,
        0.66,
      ).rotation.x = 0.44;
    if (j % 2 === 0) {
      const cone = group(p, -1.24, 0, 0);
      cone.userData.breakable = "cone";
      box(cone, dark, 0, 0.13, 0, 0.94, 0.26, 0.94);
      cyl(cone, orange, 0, 0.76, 0, 0.43, 1.19, "y", 0.085);
      cyl(cone, white, 0, 0.81, 0, 0.29, 0.23, "y", 0.217);
    }
  }
}

export function sharonLandmarks(at, sign, world) {
  world.userData.animate = concert(at, sign);
  construction(at, sign);
}
