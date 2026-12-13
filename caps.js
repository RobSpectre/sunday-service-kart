import * as T from "three";
import { TessellateModifier } from "three/examples/jsm/modifiers/TessellateModifier.js";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";

const { sin, cos, sqrt, PI } = Math;
const caps = new Map();
const hem = 0.32;

// Wrap the patches, seams and eyelets onto the same six-panel crown.
// The arched notch opposite the bill is cut out of the fabric itself.
function crown(a, y, lift = 0) {
  const t = (y - hem) / 0.72;
  const r = 0.855 * sqrt(Math.max(0, 1 - t ** 3)) + lift;
  return new T.Vector3(r * sin(a), y, r * cos(a));
}
function edge(a) {
  const d = PI - Math.abs(a);
  return hem + 0.348 * sqrt(Math.max(0, 1 - (d / (PI / 8)) ** 2));
}

function surface(cols, rows, sample) {
  const xyz = [],
    uv = [],
    indices = [];
  for (let j = 0; j <= rows; j++) {
    for (let i = 0; i <= cols; i++) {
      const u = i / cols,
        v = j / rows;
      const p = sample(u, v);
      xyz.push(p.x, p.y, p.z);
      uv.push(u, v);
      if (i && j) {
        const k = j * (cols + 1) + i;
        indices.push(k - cols - 2, k - cols - 1, k, k - cols - 2, k, k - 1);
      }
    }
  }
  const geo = new T.BufferGeometry();
  geo.setAttribute("position", new T.Float32BufferAttribute(xyz, 3));
  geo.setAttribute("uv", new T.Float32BufferAttribute(uv, 2));
  geo.setIndex(indices);
  geo.computeVertexNormals();
  return geo;
}

// Capitals drawn on a twelve-unit grid, with clipped corners and open counters.
const letters = {
  "[": "5,0 0,0 0,12 5,12 5,10 2,10 2,2 5,2",
  H: "0,1 0,11 2.5,11 2.5,7 5.5,7 5.5,11 8,11 8,1 5.5,1 5.5,5 2.5,5 2.5,1",
  O: "0,2 0,10 1,11 7,11 8,10 8,2 7,1 1,1|2.5,3 5.5,3 5.5,9 2.5,9",
  N: "0,1 0,11 2.5,11 5.6,5.8 5.6,11 8,11 8,1 5.6,1 2.4,6.3 2.4,1",
  I: "0,1 0,11 2.6,11 2.6,1",
  G: "0,2 0,10 1,11 7,11 8,10 8,7.8 5.5,7.8 5.5,9 2.5,9 2.5,3 5.5,3 5.5,5 4,5 4,6.7 8,6.7 8,2 7,1 1,1",
  A: "0,1 1.4,11 6.6,11 8,1 5.5,1 5.2,3.5 2.8,3.5 2.5,1|3,5.4 5,5.4 4.5,9 3.5,9",
  "]": "0,0 0,2 3,2 3,10 0,10 0,12 5,12 5,0",
};

function lettering(add, white) {
  let left = -38.8;
  for (const ch of "[HOONIGAN]") {
    const paths = letters[ch].split("|").map((str) =>
      str.split(" ").map((s) => {
        const [x, y] = s.split(",").map(Number);
        return new T.Vector2((left + x) * 0.0142, 0.503 + y * 0.018);
      }),
    );
    const shape = new T.Shape(paths[0]);
    if (paths[1]) shape.holes.push(new T.Path(paths[1]));
    add(white, embroidery(shape, 0.014));
    left += ch === "I" ? 3.6 : ch === "[" ? 6 : 9;
  }
}

// Wrap solid raised lettering around the front pair of panels.
function embroidery(shape, lift, bevel = 0) {
  const flat = new T.ExtrudeGeometry(shape, {
    depth: 0.012,
    curveSegments: 9,
    bevelEnabled: !!bevel,
    bevelSize: bevel,
    bevelThickness: 0.006,
    bevelSegments: 2,
  });
  // Long diagonals across a curved patch would vanish into the fabric.
  const geo = new TessellateModifier(0.091, 5).modify(flat);
  const { position: p, normal: n } = geo.attributes;
  const faces = [];
  for (let j = 0; j < p.count; j++) {
    const a = p.getX(j),
      y = p.getY(j);
    const point = crown(a, y, p.getZ(j) + lift);
    if (n.getZ(j) > 0.99) {
      const tangent = crown(a, y + 0.001).sub(crown(a, y - 0.001));
      const normal = new T.Vector3(cos(a), 0, -sin(a))
        .cross(tangent)
        .normalize();
      faces.push([j, normal]);
    }
    p.setXYZ(j, point.x, point.y, point.z);
  }
  geo.computeVertexNormals();
  for (const [j, v] of faces) n.setXYZ(j, v.x, v.y, v.z);
  return geo;
}

function boston(add, white, red) {
  // A broad slab serif B with scalloped feet and a second, wider layer of thread.
  const b = new T.Shape();
  b.moveTo(-0.238, 0.84);
  b.lineTo(-0.135, 0.853);
  b.lineTo(-0.085, 0.839);
  b.bezierCurveTo(0.225, 0.91, 0.288, 0.728, 0.146, 0.65);
  b.bezierCurveTo(0.307, 0.575, 0.213, 0.393, -0.074, 0.462);
  b.lineTo(-0.144, 0.445);
  b.lineTo(-0.239, 0.461);
  b.lineTo(-0.222, 0.521);
  b.lineTo(-0.158, 0.517);
  b.lineTo(-0.158, 0.62);
  b.lineTo(-0.211, 0.65);
  b.lineTo(-0.158, 0.68);
  b.lineTo(-0.158, 0.78);
  b.lineTo(-0.218, 0.776);
  b.closePath();
  for (const y of [0.561, 0.738]) {
    const hole = new T.Path();
    hole.moveTo(-0.047, y - 0.05);
    hole.bezierCurveTo(0.139, y - 0.077, 0.139, y + 0.077, -0.047, y + 0.05);
    hole.closePath();
    b.holes.push(hole);
  }
  add(white, embroidery(b, 0.012, 0.022));
  add(red, embroidery(b, 0.025, 0.002));
}

function makeCap(backwards) {
  const cloth = backwards ? 0x10254c : 0x12151c;
  const stitch = backwards ? 0x395482 : 0x393e49;
  const dark = backwards ? 0x08142b : 0x07080a;
  const white = 0xfffaf0,
    red = 0xf61234;
  const parts = new Map();
  function add(color, geo) {
    if (!parts.has(color)) parts.set(color, []);
    parts.get(color).push(geo.index ? geo.toNonIndexed() : geo);
  }
  function piping(color, radius, count, sample) {
    const curve = new T.Curve();
    curve.getPoint = curve.getPointAt = sample;
    curve.getTangentAt = (t) => curve.getTangent(t);
    add(color, new T.TubeGeometry(curve, count, radius, 5));
  }
  function stud(color, point, w, h, d) {
    add(
      color,
      new T.SphereGeometry(1, 10, 6)
        .scale(w, h, d)
        .translate(point.x, point.y, point.z),
    );
  }

  // Denser rings at the crown and a turned lower edge.
  function panel(u, v) {
    const a = (u * 2 - 1) * PI;
    return crown(a, edge(a) + (1.04 - edge(a)) * sin((v * PI) / 2));
  }
  add(cloth, surface(96, 16, panel));
  piping(dark, 0.018, 96, (u) => panel(u, 0));
  piping(stitch, 0.007, 96, (u) => panel(u, 0.033));
  for (let k = -3; k < 3; k++) {
    const angle = (k * PI) / 3;
    const start = edge(angle);
    piping(stitch, 0.005, 16, (t) =>
      crown(angle, start + (1.039 - start) * sin(t * 1.54)),
    );
    const a = angle + PI / 6;
    const center = crown(a, 0.864, 0.005);
    add(
      stitch,
      new T.TorusGeometry(0.031, 0.009, 5, 12)
        .rotateX(-0.89)
        .rotateY(a)
        .translate(center.x, center.y, center.z),
    );
    stud(dark, center, 0.03, 0.03, 0.03);
  }
  stud(cloth, new T.Vector3(0, 1.041, 0), 0.092, 0.043, 0.092);

  // Traffas wears a rolled bill. Rob's sits flatter.
  const curve = backwards ? 0.121 : 0.042;
  function bill(u, v, y = 0) {
    const a = (u - 0.5) * 2.26;
    const x = sin(a) * (0.83 + v * 0.044);
    const reach = sqrt(Math.max(0, 1 - (a / 1.13) ** 4));
    const z = cos(a) * 0.82 + (backwards ? 0.76 : 0.505) * v * reach;
    return new T.Vector3(x, 0.404 - x * x * curve - v * (backwards ? .091 : .039) + y, z);
  }
  add(
    cloth,
    surface(44, 5, (u, v) => bill(u, v)),
  );
  add(
    dark,
    surface(44, 5, (u, v) => bill(u, v, -0.057)),
  );
  add(
    cloth,
    surface(44, 1, (u, v) => bill(u, 1, (v - 1) * 0.057)),
  );
  piping(backwards ? red : stitch, backwards ? .022 : .009, 44, (u) => bill(u, 1, -0.039));
  for (const line of [0.73, 0.87])
    piping(stitch, 0.004, 44, (u) => bill(u, line, 0.001));

  // An overlapping snap strap crosses the real opening. The arc and keeper
  // stitches sit on the strap, independent of the head's pitch.
  const strap = (u, v, lift = 0) =>
    crown(PI + u * 0.49, hem + v * 0.117, 0.017 + lift);
  add(
    backwards ? red : cloth,
    surface(24, 1, (u, v) => strap(2 * u - 1, v)),
  );
  add(
    stitch,
    surface(4, 1, (u, v) => strap(-0.89 + u * 0.12, v, 0.013)),
  );
  for (const v of [0.12, 0.88]) {
    for (let i = 0; i < 21; i++) {
      const x = (i / 21) * 2 - 1;
      add(
        stitch,
        surface(1, 1, (a, b) => strap(x + 0.06 * a, v + b * 0.05, 0.005)),
      );
    }
  }
  for (let j = -3; j <= 3; j++) {
    const p = strap(j * 0.184, 0.5, 0.005);
    stud(j < -1 ? stitch : dark, p, 0.026, 0.026, 0.014);
  }
  if (backwards) {
    boston(add, white, red);
    // Twin red stockings on the side panel identify the team from the
    // driver's face side as well as from the chase camera.
    for (const offset of [-.07,.09]) {
      const sock = new T.Shape();
      const x = -2.18 + offset, h = .813 + offset*.26;
      sock.moveTo(x-.052,h);
      sock.lineTo(x+.055,h);
      sock.lineTo(x+.05,h-.188);
      sock.quadraticCurveTo(x+.057,h-.239,x-.035,h-.238);
      sock.lineTo(x-.116,h-.228);
      sock.quadraticCurveTo(x-.157,h-.185,x-.098,h-.162);
      sock.lineTo(x-.052,h-.158);
      sock.closePath();
      add(white,embroidery(sock,.018,.014));
      add(red,embroidery(sock,.039));
      const stripe=new T.Shape();
      stripe.moveTo(x-.054,h-.028);
      stripe.lineTo(x+.054,h-.028);
      stripe.lineTo(x+.054,h-.048);
      stripe.lineTo(x-.054,h-.048);
      stripe.closePath();
      add(white,embroidery(stripe,.058));
    }
  }
  else lettering(add, white);

  const cap = new T.Group();
  cap.name = backwards ? "Traffas · Boston" : "Rob · Hoonigan";
  cap.position.set(0, 0.016, -0.058);
  // The visor points behind the ears. The contrasting snap strap
  // stays forward, and the off-centre tilt gives the bill a silhouette.
  cap.rotation.set(backwards ? .06 : -.083, backwards ? PI + .34 : 0, backwards ? .095 : .054);
  for (const [color, list] of parts) {
    const material = new T.MeshStandardMaterial({
      color,
      roughness: 0.79,
      side: T.DoubleSide,
    });
    cap.add(new T.Mesh(mergeGeometries(list), material));
    for (const part of list) part.dispose();
  }
  return cap;
}

export function baseballCap(backwards) {
  if (!caps.has(backwards)) caps.set(backwards, makeCap(backwards));
  return caps.get(backwards).clone();
}
