import { newShepard } from "./new-shepard.js";
import { face } from "./faces.js";
import { baseballCap } from "./caps.js";
import * as T from "three";
import { RoundedBoxGeometry } from "three/examples/jsm/geometries/RoundedBoxGeometry.js";
export const names = ["Traffas", "Keegan", "Rob", "Jess", "Brock", "Curly"];
export const cars = [
  "Massey Ferguson Combine",
  "Subaru Outback",
  "Mercedes E63 AMG",
  "Toyota Prius",
  "Blue Origin New Shepard",
  "Chrysler Pacifica",
];
// Game tuning, not manufacturer specs. Speed, acceleration, steering, brakes and shoulder speed.
export const MPS_PER_MPH = 0.44704;
export const handling = [
  [168 * MPS_PER_MPH, 18, 10, 36, 64, "Field king"],
  [176 * MPS_PER_MPH, 21, 14, 42, 49, "Rally grip"],
  [186 * MPS_PER_MPH, 15, 11, 40, 29, "Top speed"],
  [172 * MPS_PER_MPH, 23, 16, 48, 38, "Corner ace"],
  [180 * MPS_PER_MPH, 26, 12, 36, 30, "Quick launch"],
  [174 * MPS_PER_MPH, 20, 13, 43, 43, "Steady ride"],
];
export const colors = [
  0x27a34c, 0xee3523, 0x2782ec, 0xb79ad8, 0xff8e11, 0x8942e6,
];
const black = 0x182037,
  white = 0xfff8e8,
  gold = 0xffbf0e,
  steel = 0xc3d5e3;
export function group(parent, x = 0, y = 0, z = 0) {
  let g = new T.Group();
  parent?.add(g);
  g.position.set(x, y, z);
  return g;
}
const mats = new Map();
function part(g, c, geo, x, y, z) {
  if (!mats.has(c))
    mats.set(c, new T.MeshStandardMaterial({ color: c, roughness: 0.58 }));
  let m = new T.Mesh(geo, mats.get(c));
  g.add(m);
  m.position.set(x, y, z);
  return m;
}
export function box(g, c, x, y, z, w, h, d, r = 0) {
  return part(
    g,
    c,
    r
      ? new RoundedBoxGeometry(w, h, d, r < 0.035 ? 1 : 3, r)
      : new T.BoxGeometry(w, h, d),
    x,
    y,
    z,
  );
}
export function ball(g, c, x, y, z, w, h = w, d = w) {
  let m = part(
    g,
    c,
    new T.SphereGeometry(1, w < 0.18 ? 16 : 32, w < 0.18 ? 10 : 22),
    x,
    y,
    z,
  );
  m.scale.set(w, h, d);
  return m;
}
export function cyl(g, c, x, y, z, r, h, axis = "y", top = r) {
  let m = part(
    g,
    c,
    new T.CylinderGeometry(top, r, h, r < 0.09 ? 12 : 32),
    x,
    y,
    z,
  );
  if (axis === "x") m.rotation.z = Math.PI / 2;
  if (axis === "z") m.rotation.x = Math.PI / 2;
  return m;
}
function ring(g, c, x, y, z, r, t) {
  return part(g, c, new T.TorusGeometry(r, t, 8, 32), x, y, z);
}
export function suitColor(i) {
  return i === 3 ? 0x16131f : i === 5 ? 0x099baf : colors[i];
}

// The head pivots independently for the menu pose and racing posture.
export function driver(i) {
  const g = group(),
    head = group(g, 0, 0.17, 0.03);
  head.name = "head";
  const skin = [0xffbb86, 0xf9ae7b, 0xf5ad82, 0xffc19a, 0xffc393, 0xffbf9b][i],
    hair = [0x663114, 0x482323, 0x2c1820, 0x100d19, 0x9a4316, 0x482032][i],
    col = suitColor(i),
    girl = i === 3 || i === 5;
  ball(g, col, 0, -0.71, 0, 0.61, 0.55, 0.43);
  ball(g, i === 3 ? 0x41374e : white, 0, -0.53, 0, 0.51, 0.145, 0.43);
  for (const s of [-1, 1]) {
    ball(g, col, s * 0.49, -0.735, 0.1, 0.22, 0.27, 0.28);
    ball(g, i === 3 ? steel : gold, s * 0.23, -0.78, 0.391, 0.068);
  }
  const skull = ball(head, skin, 0, 0, 0, 0.75, 0.68, 0.68);
  skull.geometry = new T.SphereGeometry(1, 64, 44);
  skull.material = face(i, skin, hair);
  ball(head, hair, 0, 0.115, -0.18, 0.79, 0.715, 0.68);
  const nose = girl ? 0.088 : i === 0 ? 0.142 : 0.123;
  ball(head, 0xff995e, 0, -0.115, 0.669, nose, nose * 0.81, nose * 0.89);
  for (const s of [-1, 1]) {
    ball(head, skin, s * 0.733, -0.07, 0.013, 0.154, 0.193, 0.135);
    ball(head, 0xf6895d, s * 0.783, -0.066, 0.123, 0.068, 0.099, 0.033);
    if (girl) ball(head, i === 3 ? steel : gold, s * 0.788, -0.22, 0.125, 0.068);
    const lock = ball(head, hair, s * 0.662, 0.21, 0.205, 0.098, 0.27, 0.166);
    lock.rotation.z = s * 0.2;
    if (i === 1 || i === 2)
      ball(
        head,
        hair,
        s * 0.635,
        -0.124,
        0.183,
        0.085,
        0.25,
        0.135,
      ).rotation.z = -s * 0.38;
  }
  // Tapered, swept tufts, with a raised ridge down the middle.
  function tuft(x, y, z, w, h, d, angle, sweep, color = hair) {
    const m = ball(head, color, x, y, z, w, h, d),
      pos = m.geometry.attributes.position;
    for (let j = 0; j < pos.count; j++) {
      const t = pos.getY(j),
        k = 1 - 0.52 * t;
      pos.setXYZ(j, pos.getX(j) * k + sweep * t * t, t, pos.getZ(j) * k);
    }
    pos.needsUpdate = true;
    m.geometry.computeVertexNormals();
    m.rotation.z = angle;
    return m;
  }
  function badge(parent, x, y, z, color) {
    const a = group(parent, x, y, z);
    for (let j = 0; j < 4; j++) {
      const p = group(a);
      p.rotation.z = (j * Math.PI) / 2;
      ball(p, color, 0, 0.065, 0, 0.039, 0.092, 0.022);
    }
    ball(a, white, 0, 0, 0.017, 0.037);
  }
  if (i === 0 || i === 2) {
    head.add(baseballCap(i === 0));
    if (i === 2) {
      // A rounded jaw and overlapping swept locks keep the smile visible.
      ball(head, hair, 0, -.54, .135, .635, .341, .408);
      for(const side of [-1,1]) {
        ball(head, hair, .566*side, -.274, .25, .161, .334, .219).rotation.z = -side*.46;
        for(let j=0;j<4;j++) {
          const x=.103+.147*j;
          tuft(side*x,-.666+.312*x,.404-.085*x,.16-.008*j,.296-.006*j,
            .185, Math.PI-side*x*.80, side*.16,j===2?0x351f28:hair);
        }
      }
    }
    for (const s of [-1, 1])
      tuft(
        s * 0.579,
        0.319,
        0.386,
        0.102,
        0.175,
        0.094,
        Math.PI + s * 0.24,
        s * 0.13,
      );
  } else if (i === 1) {
    for (let j = -2; j <= 2; j++)
      tuft(
        j * 0.22,
        0.683,
        0.02,
        0.217,
        0.441 - 0.06 * Math.abs(j),
        0.395,
        -0.36 + j * -0.19,
        0.29,
      );
    const goggles = group(head, 0, 0.55, 0);
    goggles.rotation.z = -0.082;
    ball(goggles, col, 0, 0, 0, 0.818, 0.136, 0.781);
    box(goggles, black, 0, 0.041, 0.722, 0.32, 0.079, 0.11, 0.031);
    for (const s of [-1, 1]) {
      const lens = group(goggles, s * 0.302, 0.058, 0.66);
      lens.rotation.set(-0.34, s * 0.35, 0);
      ball(lens, col, 0, 0, 0, 0.316, 0.231, 0.142);
      ball(lens, black, 0, 0, 0.054, 0.277, 0.192, 0.132);
      ball(lens, 0x079ed7, 0, 0.006, 0.078, 0.247, 0.157, 0.127);
      ball(lens, white, -0.076, 0.065, 0.191, 0.076, 0.021, 0.013).rotation.z =
        0.55;
    }
  } else if (i === 4) {
    for (let j = 0; j < 5; j++)
      tuft(
        -0.5 + j * 0.238,
        0.593 + 0.09 * Math.sin(j),
        0.225,
        0.26,
        0.451,
        0.345,
        -0.59,
        0.57,
      );
    ball(head, col, 0, 0.347, -0.07, 0.812, 0.112, 0.813);
  } else {
    if (i === 3) {
      // Sweep the hair up from a centre part, winding five locks around
      // each bun. The coils face both the driver card and chase cameras.
      function locks(bun) {
        const geo = bun
          ? new T.SphereGeometry(1, 64, 36)
          : new T.SphereGeometry(1, 52, 42, Math.PI, Math.PI);
        const points = geo.attributes.position;
        const tones = new T.BufferAttribute(
          new Float32Array(points.count * 3),
          3,
        );
        const strand = new T.Vector3();
        for (let j = 0; j < points.count; j++) {
          strand.fromBufferAttribute(points, j);
          const { x, y, z } = strand;
          const part = Math.abs(x);
          const curl = bun
            ? 5 * Math.atan2(z, x) + 6 * Math.acos(y)
            : 10 * Math.atan2(0.74 * y - 0.67 * part, -z) + 2 * part;
          const lift = bun
            ? Math.hypot(x, z)
            : Math.min(1, part * 9, Math.max(0, -z * 3));
          const groove = ((1 + Math.cos(curl)) / 2) ** 3;
          const radius = bun
            ? 1 - 0.108 * lift * groove
            : 1.01 + 0.048 * lift * (1 - groove);
          points.setXYZ(j, x * radius, y * radius, z * radius);
          const tone =
            1 +
            lift * (bun ? 1 : 0.65) * (0.3 * Math.sin(curl) - 0.56 * groove);
          tones.setXYZ(j, tone, tone, tone);
        }
        geo.setAttribute("color", tones);
        geo.computeVertexNormals();
        return geo;
      }
      const coil = locks(true).rotateX(Math.PI / 2);
      const raven = new T.MeshStandardMaterial({
        color: hair,
        vertexColors: true,
        roughness: 0.55,
      });
      const back = new T.Mesh(locks(false), raven);
      back.position.set(0, 0.115, -0.18);
      back.scale.set(0.79, 0.715, 0.68);
      head.add(back);
      for (const s of [-1, 1]) {
        const part = ball(head, hair, s * 0.24, 0.5, 0, 0.476, 0.334, 0.564);
        part.rotation.z = s * 0.12;
        const tie = group(head, s * 0.57, 0.595, -0.12);
        tie.rotation.z = -s * 0.79;
        ring(tie, 0x87739e, 0, 0, 0, 0.3, 0.06).rotation.x = Math.PI / 2;
        const bun = new T.Mesh(coil, raven);
        bun.name = "Space bun";
        bun.position.set(s * 0.699, 0.746, -0.12);
        bun.rotation.y = s * 0.28;
        bun.scale.set(s * 0.322, 0.316, 0.318);
        head.add(bun);
      }
    } else {
      for (const s of [-1, 1]) {
        ball(head, col, s * 0.549, 0.548, -0.235, 0.31, 0.323, 0.314);
        ball(head, hair, s * 0.691, 0.704, -0.32, 0.377, 0.369, 0.384);
        ball(head, white, s * 0.705, 0.613, 0.09, 0.085);
      }
      const cap = group(head, 0, 0.923, 0.04);
      cap.scale.z = 1.34;
      cap.rotation.x = -0.13;
      cyl(cap, white, 0, 0, 0, 0.515, 0.42, "y", 0.65).scale.z = 0.71;
      cyl(cap, col, 0, -0.13, 0, 0.55, 0.046, "y", 0.57).scale.z = 0.71;
      for (const side of [-1, 1]) {
        const mark = group(cap, 0, 0.05, side * 0.428);
        mark.rotation.x = side * 0.21;
        box(mark, col, 0, 0, 0, 0.274, 0.085, 0.032, 0.012);
        box(mark, col, 0, 0, 0, 0.085, 0.274, 0.032, 0.012);
        box(
          g,
          white,
          side * 0.23,
          -0.65,
          0.405,
          0.36,
          0.08,
          0.07,
          0.025,
        ).rotation.z = side * 0.51;
        line(g, black, 0.025, [
          [side * 0.34, -0.51, 0.29],
          [side * 0.37, -0.68, 0.39],
          [side * 0.29, -0.82, 0.44],
        ]);
        cyl(g, steel, side * 0.29, -0.82, 0.457, 0.069, 0.04, "z");
      }
    }
    for (const s of [-1, 1]) {
      tuft(
        s * 0.694,
        -0.096,
        0.101,
        0.159,
        0.58,
        0.255,
        Math.PI + s * 0.14,
        s * 0.59,
      );
      tuft(s * 0.394, 0.557, 0.42, 0.215, 0.414, 0.171, -s * 2.11, -s * 0.29);
    }
    if (i === 3) badge(head, 0.628, 0.395, 0.56, steel);
  }
  return g;
}
export function vehicle(i) {
  let g = group(),
    c = [0xda1826, 0x168787, 0x686b70, 0x10101a, 0xff8e11, 0x8942e6][i],
    farm = i === 0,
    van = i === 5;
  // Rear badging stays visible in the chase camera.
  function plate(text, y, z, w, h, front = false) {
    const cv = document.createElement("canvas"),
      ctx = cv.getContext("2d");
    if (!ctx.fillText) return;
    cv.width = 512;
    cv.height = 96;
    ctx.fillStyle = front ? "#e7eaec" : "#111521";
    ctx.fillRect(0, 0, 512, 96);
    ctx.fillStyle = front ? "#191a1b" : "#f6fbff";
    ctx.font = "400 72px Bungee, sans-serif";
    ctx.textAlign = "center";
    ctx.textBaseline = "middle";
    ctx.fillText(text, 256, 53, 482);
    const map = new T.CanvasTexture(cv);
    map.colorSpace = T.SRGBColorSpace;
    const label = part(g, black, new T.PlaneGeometry(w, h), 0, y, z);
    label.material = new T.MeshBasicMaterial({ map });
    if (!front) label.rotation.y = Math.PI;
  }
  function wheel(x, z, r, w) {
    let a = group(g, x, r, z),
      s = Math.sign(x) || 1;
    a.name = "wheel";
    cyl(a, 0x141a27, 0, 0, 0, r, w, "x");
    for (let k = 0; k < 18; k++) {
      let b = group(a);
      b.rotation.x = (k * Math.PI) / 9;
      box(b, 0x262c39, 0, r * 0.982, 0, w * 1.04, r * 0.09, r * 0.21, 0.018);
    }
    for (let side of [s]) {
      cyl(a, 0x30394a, side * w * 0.48, 0, 0, r * 0.83, 0.055, "x");
      cyl(a, steel, side * w * 0.53, 0, 0, r * 0.64, 0.061, "x");
      cyl(a, black, side * w * 0.59, 0, 0, r * 0.44, 0.062, "x");
      cyl(a, steel, side * w * 0.63, 0, 0, r * 0.22, 0.09, "x");
      for (let k = 0; k < 6; k++)
        cyl(
          a,
          farm ? black : steel,
          side * w * 0.68,
          Math.cos(k * 1.047) * r * 0.34,
          Math.sin(k * 1.047) * r * 0.34,
          r * 0.049,
          0.035,
          "x",
        );
    }
  }
  const y = farm ? 2.295 : i === 4 ? 2.13 : van ? 1.813 : 1.717;
  let d = driver(i);
  d.position.set(0, y, farm ? 0.42 : 0.08);
  g.add(d);
  for (let s of [-1, 1]) {
    const arm = group(g, s * 0.471, y - 0.56, farm ? 0.44 : 0.08);
    arm.name = "arm";
    ball(
      arm,
      i === 3 || i === 5 ? suitColor(i) : c,
      0,
      0,
      0.33,
      0.17,
      0.164,
      0.406,
    ).rotation.x = 0.025;
    const grip = group(arm, -s * 0.078, 0.045, farm ? 0.608 : 0.657);
    const glove = i === 3 ? 0x292433 : white;
    ball(grip, glove, 0, 0, 0, 0.192, 0.183, 0.197);
    ball(grip, glove, -s * 0.129, 0.059, 0.078, 0.092, 0.104, 0.101);
    ball(grip, glove, 0, -0.013, -0.155, 0.194, 0.181, 0.073);
  }
  ring(g, black, 0, y - 0.7, farm ? 1.02 : 0.72, 0.384, 0.058).rotation.x = farm
    ? -0.39
    : -0.73;
  if (farm) {
    for (const s of [-1, 1]) {
      line(g, black, 0.034, [
        [s * 0.77, 1.37, 1.19],
        [s * 0.95, 1.85, 0.94],
        [s * 1.12, 1.87, 0.76],
      ]);
      box(g, black, s * 1.13, 1.79, 0.76, 0.19, 0.33, 0.115, 0.045);
      box(g, steel, s * 1.13, 1.79, 0.825, 0.15, 0.28, 0.02);
      cyl(g, black, s * 0.78, 2.28, -1.37, 0.095, 0.12);
      cyl(g, 0xff9900, s * 0.78, 2.38, -1.37, 0.08, 0.136, "y", 0.065);
      for (let k = 0; k < 5; k++)
        box(
          g,
          black,
          s * 0.57,
          1.45 - k * 0.061,
          -1.449,
          0.52,
          0.032,
          0.045,
          0.012,
        );
      line(g, steel, 0.026, [
        [s * 1.05, 0.38, -0.5],
        [s * 1.15, 1.3, -0.37],
        [s * 1.03, 1.56, 0.03],
      ]);
      for (let j = 0; j < 4; j++)
        box(
          g,
          steel,
          s * 1.074,
          0.43 + j * 0.21,
          -0.39,
          0.21,
          0.044,
          0.32,
          0.014,
        );
    }
    cyl(g, 0x323842, 0, 2.325, -0.99, 1.16, 0.22, "y", 1.33).geometry =
      new T.CylinderGeometry(1.33, 1.16, 0.22, 4, 1, false, Math.PI / 4);
    g.children.at(-1).scale.z = 0.69;
    box(g, c, 0, 1.19, -0.19, 1.87, 1, 2.51, 0.15);
    box(g, c, 0, 1.84, -0.98, 2.1, 0.77, 1.32, 0.12);
    box(g, black, 0, 2.22, -0.98, 1.93, 0.06, 1.17, 0.03);
    box(g, steel, 0, 1.16, 0, 1.94, 0.141, 2.48);
    box(g, c, 0, 1.27, 1.09, 1.95, 0.49, 0.38, 0.095);
    for (let s of [-1, 1]) {
      wheel(s * 0.98, 0.48, 0.674, 0.46);
      wheel(s * 0.904, -1.09, 0.449, 0.333);
      box(g, white, s * 0.683, 1.32, 1.285, 0.34, 0.178, 0.047, 0.022);
      box(g, steel, s * 1.052, 1.81, -0.98, 0.024, 0.126, 1.26);
      for (let k = 0; k < 5; k++)
        box(g, black, s * 1.051, 2, -1.42 + k * 0.139, 0.021, 0.157, 0.058);
      box(g, 0x314032, s * 0.98, 0.52, 1.49, 0.109, 0.201, 1.52).rotation.x =
        0.19;
      box(g, c, s * 1.63, 0.45, 1.842, 0.116, 0.659, 0.93, 0.046);
      cyl(g, steel, s * 1.71, 0.56, 1.91, 0.126, 0.094, "x");
    }
    cyl(g, black, -0.79, 2.35, -0.66, 0.089, 0.81);
    cyl(g, black, -0.79, 2.76, -0.66, 0.12, 0.099);
    cyl(g, 0x252934, 1.21, 1.97, -0.81, 0.13, 1.434, "x");
    cyl(g, black, 1.894, 1.822, -0.81, 0.133, 0.37);
    box(g, c, 0, 0.264, 1.81, 3.274, 0.16, 0.781);
    cyl(g, black, 0, 0.56, 1.91, 0.148, 3.361, "x");
    for (let k = 0; k < 6; k++) {
      let a = group(g, 0, 0.56, 1.91);
      a.rotation.x = (k * Math.PI) / 3;
      cyl(a, 0x353342, 0, 0.32, 0, 0.038, 3.205, "x");
      for (let j = -9; j <= 9; j++)
        cyl(a, black, j * 0.16, 0.26, 0, 0.009, 0.16);
      for (let x of [-1.46, 0, 1.46])
        box(a, steel, x, 0.16, 0, 0.06, 0.32, 0.046);
    }
    for (let k = -7; k <= 7; k++)
      box(g, steel, k * 0.207, 0.207, 2.24, 0.146, 0.063, 0.419).rotation.x =
        0.12;

    plate("MASSEY FERGUSON", 1.31, 1.287, 0.977, 0.135, true);
    plate("MASSEY FERGUSON", 1.21, -1.482, 1.65, 0.234);
    for (const [x, y] of [
      [-0.14, 1.908],
      [0.14, 1.908],
      [0, 1.701],
    ]) {
      cyl(g, white, x, y, -1.645, 0.14, 0.036, "z").geometry =
        new T.CylinderGeometry(0.14, 0.14, 0.036, 3);
    }
    for (let s of [-1, 1])
      box(g, 0xff4545, s * 0.742, 1.612, -1.64, 0.34, 0.132, 0.056, 0.012);
  } else if (i === 4) {
    newShepard(g);
    for (const s of [-1, 1]) {
      alloy(g, i, s * 0.87, -1.23, 0.4);
      alloy(g, i, s * 0.84, 1.13, 0.345);
    }
  } else {
    const wagon = i === 1,
      amg = i === 2;
    const z = [0, 1.85, 1.84, 1.69, 0, 1.96][i];
    coachwork(g, i, c, z);
    box(g, black, 0, 0.645, z, 0.864, amg ? 0.42 : 0.272, 0.079, 0.046);
    if (amg) {
      for (let k = -5; k <= 5; k++)
        box(g, steel, k * 0.07, 0.646, z + 0.041, 0.021, 0.341, 0.013);
      cyl(g, black, 0, 0.646, z + 0.059, 0.171, 0.035, "z");
      ring(g, steel, 0, 0.646, z + 0.083, 0.15, 0.017);
      for (let k = 0; k < 3; k++) {
        const a = group(g, 0, 0.646, z + 0.085);
        a.rotation.z = k * 2.094;
        box(a, steel, 0, 0.07, 0, 0.022, 0.146, 0.024);
      }
      box(g, black, 0, 1.04, -z + 0.14, 1.53, 0.048, 0.169, 0.02);
      ring(g, steel, 0, 0.76, -z - 0.014, 0.079, 0.01);
    }
    plate(
      ["", "OUTBACK", "E 63  AMG", "PRIUS", "", "PACIFICA"][i],
      0.534,
      -z - 0.044,
      0.565,
      0.136,
    );
    if (wagon) {
      ball(g, 0x20428b, 0, 0.663, z + 0.051, 0.164, 0.09, 0.035);
      for (let k = 0; k < 5; k++)
        ball(
          g,
          white,
          -0.108 + k * 0.049,
          0.65 + (k % 2) * 0.037,
          z + 0.082,
          0.016,
        );
      box(g, steel, 0, 0.354, z + 0.025, 0.86, 0.115, 0.044, 0.023);
    }
    if (van) {
      box(g, steel, 0, 0.722, z + 0.046, 1.08, 0.037, 0.038);
      ball(g, 0x1c3353, 0, 0.728, z + 0.071, 0.123, 0.046, 0.028);
      box(g, 0xe81c39, 0, 0.788, -z, 0.976, 0.059, 0.07);
    }
  }
  return g;
}

function line(g, color, r, points) {
  const path = new T.CatmullRomCurve3(points.map((v) => new T.Vector3(...v)));
  return part(
    g,
    color,
    new T.TubeGeometry(path, points.length * 4, r, 8),
    0,
    0,
    0,
  );
}
// Horizontal sections [height, half width, rear, nose, squareness].
// Varying both overhangs independently lets the glass sweep into the deck.
function shell(g, color, sections, roughness = 0.29) {
  const points = [],
    uv = [],
    idx = [],
    n = 64;
  for (const [j, [y, w, rear, front, p]] of sections.entries()) {
    const pow = (x) => Math.sign(x) * Math.pow(Math.abs(x), p);
    for (let a = 0; a < n; a++) {
      const t = (2 * Math.PI * a) / n;
      points.push(
        w * pow(Math.sin(t)),
        y,
        (rear + front + (front - rear) * pow(Math.cos(t))) / 2,
      );
      uv.push(a / n, j / (sections.length - 1));
      const k = j * n + a,
        b = j * n + ((a + 1) % n);
      if (j) idx.push(k - n, b - n, k, b - n, b, k);
    }
  }
  const last = (sections.length - 1) * n;
  for (let a = 1; a < n - 1; a++)
    idx.push(0, a + 1, a, last, last + a, last + a + 1);
  const geo = new T.BufferGeometry();
  geo.setAttribute("position", new T.Float32BufferAttribute(points, 3));
  geo.setAttribute("uv", new T.Float32BufferAttribute(uv, 2));
  geo.setIndex(idx);
  geo.computeVertexNormals();
  const mesh = part(g, color, geo, 0, 0, 0);
  mesh.material = new T.MeshStandardMaterial({
    color,
    roughness,
    metalness: 0.12,
  });
  return mesh;
}
function alloy(g, i, x, z, r) {
  const a = group(g, x, r, z),
    s = Math.sign(x);
  a.name = "wheel";
  const profile = [
    [0.65, -0.16],
    [0.87, -0.16],
    [0.97, -0.13],
    [1, -0.09],
    [1, 0.09],
    [0.98, 0.13],
    [0.92, 0.16],
    [0.8, 0.17],
    [0.69, 0.168],
    [0.65, 0.15],
  ];
  part(
    a,
    0x151925,
    new T.LatheGeometry(
      profile.map(([u, v]) => new T.Vector2(u * r, v)),
      48,
    ),
    0,
    0,
    0,
  ).rotation.z = -Math.PI / 2;
  const lip = (color, rad, depth, t) =>
    (ring(a, color, s * depth, 0, 0, rad * r, t).rotation.y = Math.PI / 2);
  lip(0x272d38, 0.87, 0.165, 0.008);
  lip(steel, 0.715, 0.17, 0.014);
  cyl(a, 0x101523, s * 0.126, 0, 0, r * 0.71, 0.064, "x");
  cyl(a, 0x5c6674, s * 0.16, 0, 0, r * 0.55, 0.009, "x");
  box(
    g,
    i === 2 ? 0xf13017 : black,
    x + s * 0.17,
    r + 0.01,
    z + 0.17,
    0.025,
    0.17,
    0.069,
    0.012,
  );
  const spokes = [0, 6, 5, 10, 9, 7][i];
  for (let k = 0; k < spokes; k++) {
    const f = group(a);
    f.rotation.x = (2 * Math.PI * k) / spokes;
    for (const sign of i === 2 || i === 1 ? [-1, 1] : [1])
      box(
        f,
        i === 4 ? 0x1663c7 : steel,
        s * 0.185,
        r * 0.385,
        sign * 0.027,
        0.029,
        r * 0.62,
        i === 4 ? 0.082 : 0.032,
        0.009,
      ).rotation.x = sign * (i === 4 ? 0.38 : 0.19);
  }
  cyl(a, steel, s * 0.184, 0, 0, r * 0.2, 0.038, "x");
  cyl(a, black, s * 0.207, 0, 0, r * 0.136, 0.014, "x");
}

function coachwork(g, i, c, z) {
  const wagon = i === 1,
    amg = i === 2,
    prius = i === 3,
    van = i === 5;
  const glass = 0x19334c,
    trim = 0x111827;
  const r = wagon ? 0.445 : van ? 0.418 : 0.395,
    axle = z - (van ? 0.71 : 0.605);
  const nose = [0, 0.94, 0.89, 0.806, 0, 0.931][i],
    waist = van ? 1.11 : wagon ? 1.045 : 1;
  const p = prius ? 0.38 : 0.29;
  shell(g, trim, [
    [0.195, 0.83, -z + 0.125, z - 0.11, p],
    [0.23, 0.938, -z, z, p],
    [0.31, 0.953, -z, z, p],
    [0.41, 0.928, -z + 0.06, z - 0.06, p],
  ]);
  shell(
    g,
    c,
    [
      [0.28, 0.92, -z + 0.03, z - 0.024, p],
      [0.32, 0.945, -z, z, p],
      [0.39, 0.964, -z - 0.016, z + 0.014, p],
      [0.48, 0.96, -z, z, p],
      [0.56, 0.95, -z + 0.014, z - 0.01, p],
      [0.7, 0.971, -z, z, p],
      [nose - 0.047, 0.973, -z, z, p],
      [nose, 0.967, -z + 0.01, z - 0.041, p],
      [nose + 0.055, 0.951, -z + 0.016, z - 0.162, p],
      [waist - 0.037, 0.929, -z + 0.044, z - 0.57, p],
      [waist, 0.891, -z + 0.108, z - 0.764, p],
      [waist + 0.018, 0.806, -z + 0.196, z - 0.847, p],
    ],
    amg ? 0.88 : 0.255,
  );
  // Open cockpit, rear quarter glass and a short swept windscreen.
  const h = [0, 1.56, 1.34, 1.39, 0, 1.72][i],
    back = -z + [0, 0.34, 0.88, 0.77, 0, 0.3][i];
  const bottom = -z + (wagon || van ? 0.139 : amg ? 0.46 : 0.225);
  shell(
    g,
    glass,
    [
      [waist - 0.055, 0.914, bottom, 0.955, 0.36],
      [waist + 0.045, 0.876, bottom + 0.044, 0.839, 0.36],
      [waist + 0.098, 0.826, bottom + 0.115, 0.684, 0.35],
    ],
    0.16,
  );
  shell(
    g,
    glass,
    [
      [waist + 0.042, 0.875, bottom + 0.024, -0.37, 0.34],
      [h - 0.058, 0.746, back, -0.465, 0.42],
      [h, 0.697, back + 0.076, -0.523, 0.43],
    ],
    0.13,
  );
  shell(
    g,
    c,
    [
      [h - 0.065, 0.764, back - 0.057, -0.406, 0.39],
      [h - 0.006, 0.768, back - 0.05, -0.418, 0.39],
      [h + 0.048, 0.679, back + 0.065, -0.473, 0.4],
    ],
    0.19,
  );
  for (const s of [-1, 1]) {
    const draw = (color, t, ...points) =>
      line(
        g,
        color,
        t,
        points.map(([x, y, d]) => [s * x, y, d]),
      );
    for (const end of [-1, 1]) {
      const center = end * axle;
      alloy(g, i, s * 0.878, center, r);
      const arch = Array.from({ length: 17 }, (_, j) => {
        const a = -0.21 + (j * (Math.PI + 0.42)) / 16;
        return [
          0.972,
          r + (r + 0.037) * Math.sin(a),
          center + (r + 0.037) * Math.cos(a),
        ];
      });
      draw(wagon ? trim : c, wagon ? 0.061 : 0.032, ...arch);
    }
    draw(
      steel,
      0.016,
      [0.89, waist + 0.054, 0.688],
      [0.896, waist + 0.055, -0.49],
      [0.814, waist + 0.055, bottom + 0.13],
    );
    draw(c, 0.044, [0.885, waist + 0.035, -0.384], [0.747, h - 0.032, -0.497]);
    draw(
      c,
      0.054,
      [0.792, waist + 0.036, bottom + 0.105],
      [0.698, h - 0.04, back + 0.077],
    );
    if (wagon || van) {
      draw(
        trim,
        0.033,
        [0.846, waist + 0.062, -1.07],
        [0.744, h - 0.046, -0.976],
      );
      draw(
        trim,
        0.036,
        [0.593, h, -0.541],
        [0.593, h + 0.123, -0.68],
        [0.593, h + 0.123, back + 0.153],
        [0.593, h, back + 0.104],
      );
    }
    box(
      g,
      trim,
      s * 0.958,
      0.316,
      0,
      0.094,
      wagon ? 0.184 : 0.108,
      2 * (axle - r),
      0.036,
    );
    box(
      g,
      wagon ? steel : c,
      s * 1.004,
      0.331,
      0,
      0.021,
      0.033,
      2 * (axle - r - 0.064),
      0.008,
    );
    draw(
      0x394153,
      0.009,
      [0.935, waist - 0.047, 0.013],
      [0.978, 0.735, 0.023],
      [0.956, 0.523, 0.027],
      [0.97, 0.362, 0.009],
    );
    for (const d of [-0.472, 0.193])
      box(
        g,
        steel,
        s * 0.975,
        0.846,
        d,
        0.032,
        0.044,
        0.205,
        0.015,
      );
    if (van) box(g, steel, s * 0.952, 0.973, -0.86, 0.022, 0.033, 1.53);
    draw(
      trim,
      0.037,
      [0.82, waist + 0.028, 0.556],
      [1.025, waist + 0.124, 0.582],
    );
    ball(
      g,
      amg ? trim : c,
      s * 1.052,
      waist + 0.142,
      0.593,
      0.154,
      0.081,
      0.089,
    );
    ball(g, steel, s * 1.052, waist + 0.142, 0.544, 0.129, 0.061, 0.049);
    // Wraparound light clusters and inset running lights.
    // Follow the curved bumper at each lamp position.
    const inset = (x) => z * (1 - (1 - (x / 0.971) ** (2 / p)) ** (p / 2));
    const ly = nose - (wagon ? 0.155 : 0.117);
    const lamp = [
      [0.454, ly, z - 0.009],
      [0.673, ly + (van ? 0 : 0.025), z - inset(0.673)],
      [0.809, ly + (wagon ? 0.022 : 0.057), z - inset(0.809)],
      [
        0.893,
        ly + (van ? 0.048 : 0.074),
        z - inset(0.893),
      ],
    ];
    const width = wagon ? 0.091 : van ? 0.061 : 0.076;
    draw(trim, width, ...lamp);
    for (const [x, y, d] of [lamp[0], lamp[3]])
      ball(g, trim, s * x, y, d, width);
    draw(
      0xd4faff,
      0.026,
      ...lamp.map(([x, y, d], j) => [
        x + j * 0.014,
        y + 0.019,
        d + width * (0.962 - j * 0.084),
      ]),
    );
    if (amg || wagon)
      for (let j = 0; j < 2; j++) {
        const x = 0.53 + j * 0.122;
        cyl(
          g,
          white,
          s * x,
          ly - 0.012,
          z + width - inset(x) - 0.008,
          0.032,
          0.026,
          "z",
        );
      }
    if (prius)
      draw(
        white,
        0.018,
        [0.459, ly, z + 0.095],
        [0.452, ly + 0.126, z + 0.037],
        [0.77, ly + 0.162, z - 0.085],
      );
    box(g, trim, s * 0.674, 0.447, z - 0.012, 0.391, 0.162, 0.111, 0.06);
    if (amg)
      for (const y of [0.423, 0.472])
        box(g, steel, s * 0.673, y, z + 0.047, 0.321, 0.011, 0.014);
    else cyl(g, white, s * 0.729, 0.443, z + 0.047, 0.051, 0.024, "z");
    const tail = [
      [0.326, 0.758, -z - 0.019],
      [0.654, 0.784, -z + inset(0.654)],
      [0.817, 0.819, -z + inset(0.817)],
      [0.895, 0.858, -z + inset(0.895) + 0.056],
    ];
    for (const [x, y, d] of [tail[0], tail[3]])
      ball(g, 0x880e2e, s * x, y, d, 0.079);
    draw(0x880e2e, 0.079, ...tail);
    draw(
      0xff2444,
      0.043,
      ...tail.map(([x, y, d], j) => [x + 0.016 * j, y + 0.02, d - 0.049]),
    );
    draw(white, 0.012, [0.38, 0.732, -z - 0.101], [0.634, 0.763, -z - 0.083]);
    if (prius)
      draw(
        0xff2340,
        0.038,
        [0.819, 0.826, -z + 0.068],
        [0.856, 0.532, -z + 0.123],
        [0.731, 0.386, -z + 0.037],
      );
    if (amg || wagon) {
      for (const x of amg ? [0.55, 0.709] : [0.63]) {
        box(g, steel, s * x, 0.304, -z - 0.014, 0.153, 0.113, 0.092, 0.035);
        box(g, trim, s * x, 0.304, -z - 0.061, 0.119, 0.081, 0.017, 0.008);
      }
    }
  }
  box(g, trim, 0, 0.402, z + 0.015, 0.896, 0.136, 0.065, 0.032);
  for (let k = -3; k <= 3; k++)
    box(g, black, k * 0.109, 0.259, -z, 0.035, 0.118, 0.084, 0.014);
  if (wagon || van)
    for (let k = 0; k < 4; k++)
      box(g, 0x465263, 0, 0.547 + k * 0.063, z + 0.044, 0.808, 0.018, 0.015);
  if (prius) {
    ring(g, steel, 0, 0.793, z + 0.078, 0.102, 0.014).scale.y = 0.68;
    ring(g, steel, 0, 0.793, z + 0.078, 0.061, 0.01).scale.x = 0.53;
    dashboardPet(g);
  }
}
function dashboardPet(g) {
  const a = group(g, 0.706, 1.062, 0.978);
  a.rotation.y = 0.27;
  const mint = 0x06e2c3,
    ink = 0x102041;
  cyl(a, ink, 0, 0, 0, 0.17, 0.088);
  ball(a, mint, 0, 0.137, 0, 0.145, 0.135, 0.123);
  ball(a, white, 0, 0.132, 0.066, 0.105, 0.107, 0.082);
  ball(a, mint, 0, 0.289, 0, 0.221, 0.179, 0.178);
  for (const s of [-1, 1]) {
    for (let j = 0; j < 3; j++)
      ball(
        a,
        0xff8a29,
        s * 0.211,
        0.25 + j * 0.067,
        0,
        0.115,
        0.045,
        0.052,
      ).rotation.z = s * (j - 1) * 0.78;
    ball(a, ink, s * 0.087, 0.307, 0.152, 0.041, 0.054, 0.033);
    ball(a, white, s * 0.081, 0.329, 0.178, 0.014);
    ball(a, 0xff5273, s * 0.136, 0.256, 0.129, 0.031, 0.016, 0.018);
    ball(a, mint, s * 0.096, 0.071, 0.097, 0.061, 0.045, 0.066);
  }
  line(a, ink, 0.009, [
    [-0.041, 0.266, 0.177],
    [0, 0.245, 0.179],
    [0.041, 0.266, 0.177],
  ]);
  ball(a, 0xbfff30, 0.034, 0.488, 0, 0.048, 0.092, 0.044).rotation.z = -0.61;
}
