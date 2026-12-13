import * as T from "three";
import { RoundedBoxGeometry } from "three/examples/jsm/geometries/RoundedBoxGeometry.js";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";

const gold = 0xffb61f,
  lemon = 0xffed68,
  cream = 0xfffcdc,
  ink = 0x171636,
  copper = 0xb6570d,
  red = 0xf92d31,
  berry = 0x980e3c,
  leaf = 0x40c441,
  teal = 0x00747e;
const tau = 2 * Math.PI;
const both = [-1, 1];
const bolt = [
  [0.05, 1],
  [-0.78, -0.1],
  [-0.12, -0.1],
  [-0.36, -1],
  [0.8, 0.15],
  [0.13, 0.15],
  [0.5, 1],
];
const star = Array.from({ length: 10 }, (_, i) => {
  const a = (Math.PI * i) / 5,
    r = i % 2 ? 0.5 : 1;
  return [r * Math.sin(a), r * Math.cos(a)];
});

// One indexed mesh per sculpture. The only separate moving parts are the
// rooster's wings. The front of a held item faces the chase camera (-Z).
function sculpture(type) {
  const pieces = [];
  function part(g, color, x = 0, y = 0, z = 0, rx = 0, ry = 0, rz = 0) {
    if (rx) g.rotateX(rx);
    if (ry) g.rotateY(ry);
    if (rz) g.rotateZ(rz);
    g.translate(x, y, z);
    g.deleteAttribute("uv");
    const rgb = new T.Color(color),
      p = g.attributes.position;
    if (!g.index) g.setIndex(Array.from({ length: p.count }, (_, i) => i));
    const tint = new T.BufferAttribute(new Float32Array(p.count * 3), 3);
    for (let i = 0; i < p.count; i++) {
      // Warm the top edges and deepen the lower silhouette on bright roads.
      const value = T.MathUtils.clamp(1 + 0.19 * p.getY(i), 0.77, 1.16);
      tint.setXYZ(i, rgb.r * value, rgb.g * value, rgb.b);
    }
    g.setAttribute("color", tint);
    pieces.push(g);
  }
  function ball(c, x, y, z, w, h = w, d = w, rz = 0, detail = 10, rx = 0) {
    part(
      new T.SphereGeometry(1, detail, Math.ceil(detail * 0.68)).scale(w, h, d),
      c,
      x,
      y,
      z,
      rx,
      0,
      rz,
    );
  }
  function can(c, y, r, h, top = r) {
    part(new T.CylinderGeometry(top, r, h, 28), c, 0, y);
  }
  function band(c, y, r, t) {
    part(new T.TorusGeometry(r, t, 7, 28), c, 0, y, 0, Math.PI / 2);
  }
  function box(c, x, y, z, w, h, d, bevel, rz = 0) {
    part(new RoundedBoxGeometry(w, h, d, 2, bevel), c, x, y, z, 0, 0, rz);
  }
  function badge(shape, c, x, y, z, s, thick = 0.04) {
    const outline = new T.Shape(
      shape.map(([a, b]) => new T.Vector2(a * s, b * s)),
    );
    part(
      new T.ExtrudeGeometry(outline, {
        depth: thick,
        bevelSegments: 2,
        bevelSize: 0.012,
        bevelThickness: 0.012,
      }),
      c,
      x,
      y,
      z,
    );
  }
  // Tapered sweeps for feathers, wisps of wind, peppers and curled leaves.
  function stroke(c, points, width, end = width, steps = 10, sides = 6) {
    const curve = new T.CatmullRomCurve3(
      points.map((p) => new T.Vector3(...p)),
    );
    const g = new T.TubeGeometry(curve, steps, width, sides);
    if (end !== width) {
      const p = g.attributes.position,
        point = new T.Vector3(),
        center = new T.Vector3();
      for (let i = 0; i <= steps; i++) {
        curve.getPointAt(i / steps, center);
        const taper =
          typeof end === "function"
            ? end(i / steps)
            : T.MathUtils.lerp(1, end / width, i / steps);
        for (let j = 0; j <= sides; j++) {
          const k = i * (sides + 1) + j;
          point
            .fromBufferAttribute(p, k)
            .sub(center)
            .multiplyScalar(taper)
            .add(center);
          p.setXYZ(k, point.x, point.y, point.z);
        }
      }
      g.computeVertexNormals();
    }
    part(g, c);
  }
  function glare(x, y, z, h, rz = 0) {
    ball(cream, x, y, z, 0.046, h, 0.032, rz, 8);
  }
  switch (type) {
    case 0: {
      // Bound wheat roll with a tight spiral on each cut end.
      part(
        new T.CylinderGeometry(0.91, 0.91, 1.94, 28),
        gold,
        0,
        0,
        0,
        0,
        0,
        Math.PI / 2,
      );
      for (let i = 0; i < 26; i++) {
        const a = (i * tau) / 26;
        ball(
          [lemon, 0xe48308, 0xffce35, 0xf9a20d][i % 4],
          0,
          Math.cos(a) * 0.895,
          Math.sin(a) * 0.895,
          1.02 + 0.04 * Math.sin(i * 7),
          0.106,
          0.118,
          0,
          8,
        );
      }
      for (const s of both) {
        const coil = Array.from({ length: 48 }, (_, i) => {
          const r = 0.06 + i * 0.017,
            a = i * 0.47;
          return [s * 0.982, Math.cos(a) * r, Math.sin(a) * r];
        });
        stroke(copper, coil, 0.045, 0.033, 78);
        stroke(
          lemon,
          coil.map(([x, y, z]) => [x, y * 1.1, z * 1.1]),
          0.025,
          0.045,
          78,
        );
        part(
          new T.CylinderGeometry(1.013, 1.013, 0.164, 28, 1, true),
          0x622418,
          s * 0.59,
          0,
          0,
          0,
          0,
          Math.PI / 2,
        );
        for (const edge of both)
          part(
            new T.TorusGeometry(1.015, 0.022, 5, 28),
            0xc37739,
            s * 0.59 + edge * 0.08,
            0,
            0,
            0,
            Math.PI / 2,
          );
        box(copper, s * 0.59, 0, -1.014, 0.28, 0.21, 0.05, 0.02);
        ball(lemon, s * 0.59, 0, -1.053, 0.052);
      }
      break;
    }
    case 1: {
      // Enamel pail and drippy mud.
      can(0x299dc2, -0.24, 0.62, 1.25, 0.9);
      can(0x59e0ec, 0.02, 0.8, 0.38, 0.886);
      band(0x125285, -0.78, 0.64, 0.075);
      band(0xb8f7fa, -0.75, 0.66, 0.04);
      band(0x114468, 0.36, 0.905, 0.096);
      band(cream, 0.41, 0.92, 0.052);
      part(new T.TorusGeometry(0.91, 0.065, 8, 20, Math.PI), 0xbde7ff, 0, 0.17);
      box(ink, 0, 1.065, 0, 0.69, 0.21, 0.21, 0.09);
      for (const s of both) ball(ink, s * 0.896, 0.15, 0, 0.102, 0.15, 0.15);
      ball(0x633222, 0, 0.47, 0, 0.873, 0.24, 0.88, 0, 20);
      for (let j = 0; j < 9; j++) {
        const a = (j * tau) / 9,
          x = Math.sin(a),
          z = -Math.cos(a);
        const h = 0.16 + 0.32 * (0.5 + 0.5 * Math.sin(11 * j));
        ball(0x823c25, x * 0.9, 0.48 - h / 2, z * 0.9, 0.15, h, 0.16);
        ball(0xbb6331, x * 0.61, 0.62, z * 0.61, 0.12, 0.075, 0.105);
      }
      glare(-0.44, -0.33, -0.633, 0.246, -0.12);
      break;
    }
    case 2: {
      // Crooked vines with a determined face peering out.
      ball(0x77310e, 0, 0, 0, 0.8, 0.85, 0.8, 0, 16);
      for (let k = 0; k < 14; k++) {
        const roll = k * 1.948;
        const points = Array.from({ length: 14 }, (_, j) => {
          const a = (j * tau) / 13 + k,
            tilt = k * 2.39,
            r = 0.866 + 0.124 * Math.sin(a * 3 + k),
            x = r * Math.cos(a) * Math.cos(tilt),
            y = r * Math.sin(a) + 0.08 * Math.sin(a * 4);
          return [
            x * Math.cos(roll) - y * Math.sin(roll),
            y * Math.cos(roll) + x * Math.sin(roll),
            r * Math.cos(a) * Math.sin(tilt),
          ];
        });
        stroke(
          [0xb45812, 0xf39017, 0xffcb50, 0x853a19][k % 4],
          points,
          0.074,
          0.039,
          26,
          5,
        );
      }
      for (const s of both) {
        ball(leaf, s * 0.175, 1.015, 0.13, 0.136, 0.315, 0.067, -s * 0.88);
        ball(ink, s * 0.29, 0.06, -0.94, 0.34, 0.29, 0.126, s * 0.36);
        ball(cream, s * 0.29, 0.055, -1, 0.264, 0.22, 0.094, s * 0.36);
        ball(ink, s * 0.212, 0.02, -1.085, 0.108, 0.155, 0.058);
        ball(cream, s * 0.18, 0.088, -1.144, 0.039);
        ball(ink, s * 0.295, 0.24, -1.057, 0.375, 0.078, 0.09, s * 0.51);
      }
      break;
    }
    case 3: {
      // Capped red glass with an apple and a lightning seal.
      can(berry, -0.27, 0.59, 1.38);
      can(red, 0.59, 0.59, 0.35, 0.297);
      band(red, 0.4, 0.535, 0.065);
      can(berry, 0.836, 0.3, 0.21);
      band(lemon, 0.907, 0.305, 0.054);
      can(gold, 1.018, 0.365, 0.172);
      for (let i = 0; i < 14; i++)
        ball(
          lemon,
          0.356 * Math.sin((i * tau) / 14),
          1.017,
          0.356 * Math.cos((i * tau) / 14),
          0.034,
          0.099,
          0.033,
          0,
          6,
        );
      band(copper, -0.93, 0.544, 0.064);
      can(cream, -0.23, 0.601, 0.76);
      for (const s of both) {
        band(gold, -0.23 + s * 0.365, 0.6, 0.038);
        ball(red, s * 0.125, -0.263, -0.608, 0.234, 0.265, 0.057, -s * 0.36);
      }
      ball(leaf, -0.126, 0.048, -0.641, 0.168, 0.074, 0.04, -0.43);
      badge(bolt, gold, 0, -0.222, -0.705, 0.274);
      glare(0.375, 0.36, -0.45, 0.159, 0.23);
      glare(0.404, -0.786, -0.431, 0.105);
      break;
    }
    case 4: {
      // Rooster flies along +Z. Wings hinge independently.
      for (const s of both) {
        stroke(
          teal,
          [
            [0, 0.1, -0.35],
            [s * 0.2, 0.73, -0.94],
            [s * 0.42, 0.84, -1.35],
            [s * 0.46, 0.48, -1.6],
          ],
          0.23,
          0.03,
          12,
          9,
        );
        stroke(
          0x1ba68c,
          [
            [0, 0, -0.41],
            [s * 0.43, 0.4, -0.88],
            [s * 0.55, 0.17, -1.26],
          ],
          0.155,
          0.02,
        );
        ball(gold, s * 0.281, -0.61, 0.21, 0.188, 0.092, 0.36);
      }
      ball(cream, 0, -0.033, 0, 0.72, 0.63, 0.872, 0, 20);
      ball(0xfffeee, 0, 0.517, 0.417, 0.578, 0.574, 0.62, 0, 20);
      for (let j = -1; j <= 1; j++)
        ball(
          red,
          0,
          1.069 - j * 0.061,
          0.461 + 0.248 * j,
          0.135,
          0.278 - j * j * 0.036,
          0.175,
          0,
          12,
          -0.37,
        );
      for (const s of both) {
        ball(red, s * 0.094, 0.035, 0.949, 0.12, 0.214, 0.094, s * 0.221);
        ball(ink, s * 0.28, 0.637, 0.949, 0.103, 0.158, 0.079);
        ball(cream, s * 0.294, 0.698, 1.017, 0.033);
        ball(ink, s * 0.296, 0.778, 0.949, 0.231, 0.048, 0.066, s * 0.414);
      }
      part(new T.ConeGeometry(0.239, 0.527, 16), gold, 0, 0.371, 1.154, 1.68);
      break;
    }
    case 5:
    case 10: {
      // Forged shoe and enamel magnet use a common square-section U.
      const lucky = type === 5,
        main = lucky ? gold : red;
      const u = new T.Shape();
      u.moveTo(-0.935, 0.84);
      u.lineTo(-0.935, 0);
      u.absarc(0, 0, 0.935, Math.PI, 2 * Math.PI, false);
      u.lineTo(0.935, 0.84);
      u.lineTo(0.503, 0.84);
      u.lineTo(0.503, 0);
      u.absarc(0, 0, 0.503, 0, -Math.PI, true);
      u.lineTo(-0.503, 0.84);
      u.closePath();
      const g = new T.ExtrudeGeometry(u, {
        depth: 0.335,
        bevelSize: 0.066,
        bevelThickness: 0.078,
        bevelSegments: 3,
        curveSegments: 16,
      });
      part(g, main, 0, 0, -0.167);
      part(
        new T.TorusGeometry(0.87, 0.022, 5, 28, Math.PI),
        lucky ? lemon : 0xffb49a,
        0,
        0,
        -0.247,
        0,
        0,
        Math.PI,
      );
      for (const s of both) {
        box(
          lucky ? lemon : 0xceefff,
          s * 0.72,
          0.85,
          0,
          lucky ? 0.686 : 0.576,
          lucky ? 0.29 : 0.466,
          0.53,
          0.066,
        );
        if (lucky) {
          for (const [x, y] of [
            [0.719, 0.484],
            [0.719, 0.12],
            [0.653, -0.29],
            [0.451, -0.552],
          ]) {
            ball(copper, s * x, y, -0.248, 0.088, 0.093, 0.022);
            ball(ink, s * x, y - 0.019, -0.264, 0.062, 0.069, 0.018);
          }
        } else {
          box(0x5484b0, s * 0.72, 0.605, 0, 0.564, 0.089, 0.505, 0.034);
          box(cream, s * 0.72, 1.024, 0, 0.556, 0.057, 0.53, 0.022);
          badge(bolt, gold, s * 1.061, 0.15, -0.286, 0.317);
        }
      }
      if (lucky) {
        badge(star, teal, 0, -0.63, -0.321, 0.402, 0.126);
        badge(star, 0x24f2ab, 0, -0.63, -0.38, 0.296, 0.066);
        glare(0.096, -0.555, -0.397, 0.099, 0.61);
      }
      break;
    }
    case 6: {
      part(new T.TorusGeometry(0.272, 0.104, 8, 26), gold, 0, 0.801);
      can(gold, 0.012, 0.918, 1.206, 0.484);
      band(lemon, 0.566, 0.47, 0.056);
      can(red, -0.297, 0.858, 0.191, 0.79);
      band(lemon, -0.572, 0.923, 0.079);
      can(copper, -0.608, 0.856, 0.07);
      ball(ink, 0, -0.719, 0, 0.261, 0.283, 0.261);
      stroke(
        cream,
        [
          [0.35, -0.11, -0.664],
          [0.28, 0.187, -0.58],
          [0.239, 0.393, -0.514],
        ],
        0.042,
        0.018,
      );
      break;
    }
    case 7: {
      for (let j = 0; j < 8; j++) {
        const f = j / 7;
        const r = 0.326 - 0.126 * f ** 3;
        for (let i = 0; i < 9; i++) {
          const a = ((i + j * 0.055) * tau) / 9;
          ball(
            (i + j) % 4 ? gold : lemon,
            Math.cos(a) * r,
            j * 0.197 - 0.57,
            Math.sin(a) * r,
            r * 0.464,
            0.139,
            r * 0.464,
            0,
            7,
          );
        }
      }
      for (let j = 0; j < 5; j++) {
        const a = (tau * j) / 5;
        const tip = j % 2 ? 0.14 : 0.34;
        part(
          new T.SphereGeometry(1, 9, 7)
            .scale(0.172, 0.66, 0.254)
            .rotateZ(-tip)
            .translate(0.442, -0.437, 0),
          j % 2 ? leaf : 0x15974b,
          0,
          0,
          0,
          0,
          a,
        );
      }
      ball(0xa7d943, 0, -0.92, 0, 0.246, 0.252, 0.251);
      break;
    }
    case 8: {
      // Linked, tapered helical ribbons leave the core dark and the crest bright.
      for (let k = 0; k < 4; k++) {
        const ribbon = Array.from({ length: 42 }, (_, j) => {
          const u = j / 41,
            a = 2.65 * tau * u + (k * tau) / 4,
            r = 0.115 + 1.441 * u * u;
          return [
            Math.cos(a) * r + 0.3 * Math.cos(u * 5),
            u * 3.13 - 1.464,
            Math.sin(a) * r,
          ];
        });
        const color = [0x4ba8fa, 0x7657d5, 0x94e2ff, 0x4e77e5][k];
        stroke(color, ribbon, 0.109, 0.338, 65, 8);
        ball(color, ...ribbon.at(-1), 0.341);
        stroke(
          0xd3ffff,
          ribbon
            .slice(3, -1)
            .map(([x, y, z]) => [x * 1.216, y + 0.093, z * 1.216]),
          0.085,
          0.054,
          56,
          5,
        );
      }
      for (const s of both)
        badge(bolt, gold, 0.313 * s, 0.572, 1.216 * s, 0.466);
      break;
    }
    case 9: {
      for (const s of both) {
        stroke(
          0xff8312,
          [
            [0.166, 0.263, s * 0.17],
            [0.532, 0.498, s * 0.17],
            [0.587, 0.83, s * 0.17],
            [0.886, 1.179, s * 0.17],
          ],
          0.19,
          0.009,
        );
        stroke(
          lemon,
          [
            [0.219, 0.296, s * 0.284],
            [0.477, 0.505, s * 0.284],
            [0.593, 0.863, s * 0.284],
          ],
          0.114,
          0.007,
        );
      }
      stroke(
        red,
        [
          [-0.48, 1.024, 0],
          [-0.24, 0.626, 0],
          [-0.082, 0.296, 0],
          [0.067, -0.215, 0],
          [0.455, -0.655, 0],
          [0.97, -0.615, 0],
        ],
        0.483,
        (u) =>
          Math.min(1, Math.sqrt(1 - Math.max(0, 1 - 5 * u) ** 2) + 0.006) *
          (1 - u ** 1.64),
        36,
        18,
      );
      stroke(
        0xfff085,
        [
          [-0.363, 0.55, -0.436],
          [-0.25, 0.334, -0.4],
          [-0.111, -0.095, -0.318],
        ],
        0.067,
        0.013,
        10,
      );
      for (const s of both)
        ball(leaf, -0.417 + s * 0.166, 0.986, 0, 0.31, 0.131, 0.384, -0.65 * s);
      stroke(
        0x139644,
        [
          [-0.493, 0.883, 0],
          [-0.677, 1.19, 0],
          [-0.609, 1.329, 0],
        ],
        0.119,
        0.055,
      );
      break;
    }
    case 11: {
      // A prickly pear in bloom. Pale thorns break up the silhouette even
      // when only the back of the plant is visible in the rear camera.
      ball(0x079859, 0, -0.148, 0, 0.615, 0.789, 0.371, 0, 24);
      for (const s of both) {
        ball(0x42c54c, 0.621 * s, 0.393, 0, 0.349, 0.568, 0.26, -s * 0.551, 17);
        for (const [x, y, a] of [
          [0.971, 0.275, -1.134],
          [0.987, 0.719, -1.192],
          [0.344, 0.664, 0.19],
          [0.53, -0.476, -2.208],
          [0.268, -0.82, -2.69],
        ]) {
          part(
            new T.ConeGeometry(0.089, 0.351, 8),
            lemon,
            x * s,
            y,
            0,
            0,
            0,
            a * s,
          );
        }
        // A glowing flower at the tip of each arm.
        for (let j = 0; j < 6; j++) {
          const a = (tau * j) / 6;
          ball(
            0xff4288,
            0.861 * s + 0.119 * Math.cos(a),
            0.886 + 0.119 * Math.sin(a),
            -0.027,
            0.163,
            0.091,
            0.116,
            a,
          );
        }
        ball(lemon, 0.861 * s, 0.886, -0.126, 0.124);
        for (const z of both) {
          ball(
            0x8fef4d,
            0.648 * s,
            0.418,
            z * 0.23,
            0.094,
            0.239,
            0.061,
            -s * 0.551,
          );
          for (const j of [-1, 0, 1]) {
            ball(0xc4ea37, 0.409 * s, -0.271 + j * 0.222, z * 0.253, 0.044);
          }
        }
        ball(ink, 0.197 * s, 0.043, -0.338, 0.074, 0.139, 0.044);
        ball(cream, 0.197 * s, 0.103, -0.377, 0.025);
        ball(0xff9c64, 0.291 * s, -0.144, -0.331, 0.086, 0.042, 0.024);
      }
      stroke(
        ink,
        [
          [-0.112, -0.166, -0.371],
          [0, -0.24, -0.367],
          [0.112, -0.166, -0.371],
        ],
        0.021,
      );
      for (const s of both)
        part(
          new T.ConeGeometry(0.089, 0.316, 8),
          lemon,
          s * 0.163,
          0.666,
          0,
          0,
          0,
          -s * 0.286,
        );
      break;
    }
    case 12: {
      // A continuous ridged rind and curled vine. Baked in a single mesh
      // so even a cluster of pumpkins only needs one draw per fruit.
      const shell = new T.SphereGeometry(1, 90, 26);
      const p = shell.attributes.position;
      for (let i = 0; i < p.count; i++) {
        const x = p.getX(i),
          y = p.getY(i),
          z = p.getZ(i);
        const r =
          1 - 0.042 * (1 - Math.cos(10 * Math.atan2(x, -z))) * (1 - y * y);
        p.setXYZ(i, x * r, 0.889 * y - 0.126 * y ** 9, z * r);
      }
      shell.computeVertexNormals();
      part(shell, 0xff740b);
      stroke(
        0x4d7e25,
        [
          [0, 0.617, 0],
          [0.032, 0.858, 0],
          [-0.082, 1.049, 0],
          [-0.037, 1.186, 0],
        ],
        0.152,
        0.084,
        12,
        9,
      );
      ball(0xb69238, -0.037, 1.186, 0, 0.084, 0.032, 0.084);
      ball(leaf, 0.317, 0.911, 0, 0.371, 0.128, 0.223, 0.269, 15);
      stroke(
        0x7fc323,
        [
          [-0.049, 0.92, 0],
          [-0.452, 0.947, 0],
          [-0.602, 0.761, -0.116],
          [-0.484, 0.729, -0.207],
          [-0.423, 0.837, -0.26],
        ],
        0.041,
        0.017,
      );
      for (const s of both) {
        ball(ink, s * 0.317, 0.093, -0.885, 0.157, 0.186, 0.093, s * 0.164, 15);
        ball(lemon, s * 0.31, 0.117, -0.96, 0.077, 0.103, 0.03);
        ball(ink, s * 0.307, 0.26, -0.866, 0.209, 0.061, 0.094, s * 0.471);
        glare(s * 0.538, 0.396, -0.617, 0.124, s * 0.482);
      }
      stroke(
        ink,
        [
          [-0.399, -0.152, -0.848],
          [-0.217, -0.294, -0.906],
          [0, -0.32, -0.932],
          [0.217, -0.294, -0.906],
          [0.399, -0.152, -0.848],
        ],
        0.069,
        0.069,
        16,
        8,
      );
      box(lemon, 0.094, -0.303, -0.989, 0.104, 0.097, 0.049, 0.013);
      break;
    }
    case "puddle": {
      // The footprint matches the 3.35 m half-width of the trap.
      ball(0x513024, 0, 0, 0, 2.61, 0.145, 1.792, 0, 26);
      for (let j = 0; j < 15; j++) {
        const a = (tau * j) / 15,
          x = 2.299 * Math.sin(a),
          z = 1.605 * Math.cos(a);
        ball(
          j % 2 ? 0x672f22 : 0x723821,
          x,
          0,
          z,
          0.81 + 0.16 * Math.sin(j * 7),
          0.095,
          0.47 + 0.19 * Math.cos(j * 4),
        );
        ball(0xc17640, x, 0.092, z, 0.246, 0.034, 0.061, 0);
      }
      for (let j = 0; j < 9; j++) {
        const x = 1.919 * Math.sin(j * 13),
          z = 1.033 * Math.cos(j * 4);
        ball(0x925025, x, 0.11, z, 0.29, 0.097, 0.224);
        ball(0xe19553, x + 0.051, 0.189, z, 0.103, 0.029, 0.067);
      }
      break;
    }
    case "wing": {
      ball(cream, 0, 0, 0, 0.24, 0.48, 0.568);
      for (let i = 0; i < 4; i++)
        ball(
          i % 2 ? 0xffe1a0 : cream,
          0,
          -0.34,
          -0.46 + i * 0.246,
          0.132,
          0.405 - 0.044 * i,
          0.188,
          0,
          10,
          0.278,
        );
      break;
    }
  }
  const g = mergeGeometries(pieces);
  for (const p of pieces) p.dispose();
  g.computeBoundingSphere();
  return g;
}

// Keep the immutable CPU meshes across rematches. Prepare them while loading
// the course so a player's first throw never blocks a physics tick.
const shapes = new Map();
export function itemModels(trial) {
  function shape(type) {
    if (!shapes.has(type)) shapes.set(type, sculpture(type));
    return shapes.get(type);
  }
  if (trial) shape(3);
  else {
    for (let i = 0; i <= 12; i++) shape(i);
    shape("puddle");
    shape("wing");
  }
  const paint = new T.MeshPhongMaterial({
    vertexColors: true,
    shininess: 30,
    specular: 0x45415b,
  });
  function model(type) {
    const body = new T.Mesh(shape(type), paint);
    if (type === 4) {
      for (const side of both) {
        const wing = model("wing");
        wing.position.set(side * 0.587, 0.178, 0);
        wing.userData.side = side;
        body.add(wing);
      }
    }
    return body;
  }
  return {
    model,
    dispose() {
      paint.dispose();
      for (const shape of shapes.values()) shape.dispose();
    },
  };
}
