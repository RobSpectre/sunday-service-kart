// The app icon: Ada in racing goggles in front of a paint splat. The large
// drawing is a model photographed in soft light. Below 64 pixels that turns to
// mush, so a second, flat drawing repeats the same dog on a 16-cell grid.
import * as T from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";
import { group } from "../model-parts.js";

const { sin, cos, PI, max, min, hypot, abs, sqrt, exp } = Math;
const smooth = T.MathUtils.smoothstep;
const size = 1024, sides = [-1, 1], turn = PI * 2;
const navy = "#0b1a38", pink = [255, 52, 176], orange = 0xff6410, paintBlue = 0x0a8cff;
// Same coat as makeAda() in sharon-animals.js, a little deeper so it holds up
// next to the bright tile.
const charcoal = 0x343240, slate = 0x4d4a5e, cream = 0xfffaf1, ink = 0x2a1626, pupil = 0x120d1c;

// ---- Canvas helpers ----

function canvas(w, h = w) {
  const c = document.createElement("canvas");
  c.width = w;
  c.height = h;
  return c;
}
function pen(c) {
  const x = c.getContext("2d", { willReadFrequently: true });
  x.imageSmoothingQuality = "high";
  return x;
}
function fade(x, y0, y1, ...stops) {
  const g = x.createLinearGradient(0, y0, 0, y1);
  stops.forEach((s, i) => g.addColorStop(...(Array.isArray(s) ? s : [i / (stops.length - 1), s])));
  return g;
}
function tilePath(x, margin, radius) {
  x.beginPath();
  x.roundRect(margin, margin, size - 2 * margin, size - 2 * margin, radius);
}
function dot(x, cx, cy, r) {
  x.beginPath();
  x.arc(cx, cy, r, 0, turn);
  x.fill();
}
// Box around the visible pixels.
function bounds(c) {
  const d = pen(c).getImageData(0, 0, c.width, c.height).data;
  let left = c.width, top = c.height, right = 0, bottom = 0;
  for (let y = 0; y < c.height; y += 2) for (let x = 0; x < c.width; x += 2)
    if (d[(y * c.width + x) * 4 + 3] > 40) {
      left = min(left, x); right = max(right, x);
      top = min(top, y); bottom = max(bottom, y);
    }
  return { x: left, y: top, w: right - left, h: bottom - top };
}
// Thick sticker edge around a cut-out. The result grows by w on every side.
function sticker(c, w, color) {
  const shape = canvas(c.width, c.height), s = pen(shape);
  s.drawImage(c, 0, 0);
  s.globalCompositeOperation = "source-in";
  s.fillStyle = color;
  s.fillRect(0, 0, c.width, c.height);
  const out = canvas(c.width + w * 2, c.height + w * 2), x = pen(out);
  for (let i = 0; i < 48; i++) x.drawImage(shape, w + w * cos(i * PI / 24), w + w * sin(i * PI / 24));
  x.drawImage(shape, w, w);
  x.drawImage(c, w, w);
  return out;
}
function texture(c) {
  const t = new T.CanvasTexture(c);
  t.colorSpace = T.SRGBColorSpace;
  t.anisotropy = 8;
  return t;
}

// ---- Materials ----

// Something for eyes, nose and goggles to reflect: a bright studio, or a black
// room with one window where only the single highlight is wanted.
function room(window) {
  const c = canvas(1024, 512), x = pen(c);
  x.fillStyle = window ? "#000" :
    fade(x, 0, 512, [0, "#ffffff"], [.45, "#cfe3f5"], [.55, "#e6b9d8"], [1, "#c86aa8"]);
  x.fillRect(0, 0, 1024, 512);
  if (window) {
    x.fillStyle = "#fff";
    x.filter = "blur(5px)";
    x.beginPath();
    x.roundRect(770, 70, 150, 120, 30);
    x.fill();
  }
  const t = texture(c);
  t.mapping = T.EquirectangularReflectionMapping;
  return t;
}
function lensArt() {
  const c = canvas(512), x = pen(c);
  x.fillStyle = fade(x, 30, 482, "#067f97", "#0bc4c4", "#6dfbe6");
  x.fillRect(0, 0, 512, 512);
  x.translate(256, 256);
  x.rotate(.62);
  x.fillStyle = "#fff";
  x.beginPath();
  x.roundRect(-128, -170, 74, 300, 37);
  x.fill();
  x.globalAlpha = .85;
  x.beginPath();
  x.roundRect(-30, -196, 32, 210, 16);
  x.fill();
  return texture(c);
}
// Deep red webbing, so the strap stays apart from the orange rims.
function strapArt() {
  const c = canvas(512, 128), x = pen(c);
  x.fillStyle = "#b3260c";
  x.fillRect(0, 0, 512, 128);
  x.fillStyle = "#ff8a3c";
  x.fillRect(0, 0, 512, 16);
  x.fillRect(0, 112, 512, 16);
  x.strokeStyle = "#ffe3b8";
  x.lineWidth = 7;
  x.lineCap = "round";
  x.setLineDash([15, 15]);
  for (const y of [30, 98]) {
    x.beginPath();
    x.moveTo(0, y);
    x.lineTo(512, y);
    x.stroke();
  }
  return texture(c);
}

// ---- Fur ----

const curve = points => new T.CatmullRomCurve3(points.map(p => new T.Vector3(...p)));

// Width along a lock of hair: narrow root, full belly at m, soft point.
const leaf = (r, m, root, tip) => t => r * (t < m
  ? root + (1 - root) * sin(PI / 2 * t / m)
  : tip + (1 - tip) * Math.pow(cos(PI / 2 * (t - m) / (1 - m)), .85));

// Separate tubes look like sausages, so locks are melted together instead: each
// one is a chain of beads, soft sets how far neighbours blend, and surface nets
// put a smooth skin on the sum. lock = { points, width(t), colors: [root, tip] }
function fur(locks, { soft = .03, flat = 1, cell = .0085, beads = 34 } = {}) {
  const chains = locks.map(({ points, width, colors }) => {
    const path = curve(points);
    return {
      colors: colors.map(c => new T.Color(c)),
      beads: Array.from({ length: beads + 1 }, (_, i) => {
        const p = path.getPointAt(i / beads);
        return [p.x, p.y, p.z / flat, width(i / beads)];
      }),
    };
  });

  let along = 0; // how far down the last measured chain its nearest bead sits
  function toChain(chain, x, y, z) {
    let best = 9;
    for (let i = 0; i < beads; i++) {
      const a = chain[i], b = chain[i + 1], X = b[0] - a[0], Y = b[1] - a[1], Z = b[2] - a[2];
      const t = min(1, max(0, ((x - a[0]) * X + (y - a[1]) * Y + (z - a[2]) * Z) / (X * X + Y * Y + Z * Z)));
      const u = x - a[0] - X * t, v = y - a[1] - Y * t, w = z - a[2] - Z * t;
      const d = sqrt(u * u + v * v + w * w) - a[3] - (b[3] - a[3]) * t;
      if (d < best) { best = d; along = (i + t) / beads; }
    }
    return best;
  }
  function distance(x, y, z) {
    let all = 9;
    for (const chain of chains) {
      const d = toChain(chain.beads, x, y, z / flat), blend = max(0, soft - abs(all - d)) / soft;
      all = min(all, d) - blend * blend * soft * .25;
    }
    return all;
  }
  function colorAt(x, y, z) {
    const mix = [0, 0, 0];
    let total = 0;
    for (const chain of chains) {
      const w = exp(-toChain(chain.beads, x, y, z / flat) / .025), t = smooth(along, .1, .75);
      const [root, tip] = chain.colors.map(c => c.toArray());
      total += w;
      for (let i = 0; i < 3; i++) mix[i] += w * (root[i] + (tip[i] - root[i]) * t);
    }
    return mix.map(v => v / total);
  }

  const lo = [9, 9, 9], hi = [-9, -9, -9];
  for (const chain of chains) for (const [x, y, z, r] of chain.beads)
    [[x, 1], [y, 1], [z, flat]].forEach(([v, s], i) => {
      lo[i] = min(lo[i], (v - r) * s - .04);
      hi[i] = max(hi[i], (v + r) * s + .04);
    });
  const [A, B, C] = lo.map((v, i) => Math.ceil((hi[i] - v) / cell) + 1);
  const field = new Float32Array(A * B * C), vertex = new Int32Array(A * B * C).fill(-1);
  for (let z = 0, i = 0; z < C; z++) for (let y = 0; y < B; y++) for (let x = 0; x < A; x++, i++)
    field[i] = distance(lo[0] + x * cell, lo[1] + y * cell, lo[2] + z * cell);

  // One vertex for every cell the surface crosses.
  const position = [], normal = [], color = [], index = [], edges = [];
  const corner = Array.from({ length: 8 }, (_, i) => (i & 1) + (i >> 1 & 1) * A + (i >> 2) * A * B);
  for (let a = 0; a < 8; a++) for (const b of [1, 2, 4]) if (!(a & b)) edges.push([a, a | b]);
  for (let z = 0; z < C - 1; z++) for (let y = 0; y < B - 1; y++) for (let x = 0; x < A - 1; x++) {
    const i = x + A * (y + B * z), c = [0, 0, 0];
    let hits = 0;
    for (const [a, b] of edges) {
      const u = field[i + corner[a]], v = field[i + corner[b]];
      if (u < 0 === v < 0) continue;
      hits++;
      for (let q = 0; q < 3; q++) c[q] += (a >> q & 1) + ((b >> q & 1) - (a >> q & 1)) * u / (u - v);
    }
    if (!hits) continue;
    let p = [x, y, z].map((v, q) => lo[q] + (v + c[q] / hits) * cell), slope;
    // Two steps towards the true surface remove the last trace of the grid.
    for (let step = 0; step < 3; step++) {
      slope = [0, 1, 2].map(q => {
        const a = [...p], b = [...p];
        a[q] += .014;
        b[q] -= .014;
        return (distance(...a) - distance(...b)) / .028;
      });
      const steep = slope[0] ** 2 + slope[1] ** 2 + slope[2] ** 2, d = distance(...p);
      if (step < 2) p = p.map((v, q) => v - slope[q] * max(-cell, min(cell, d / steep)));
      else slope = slope.map(v => v / (sqrt(steep) || 1));
    }
    vertex[i] = position.length / 3;
    position.push(...p);
    normal.push(...slope);
    color.push(...colorAt(...p));
  }
  for (let z = 1; z < C - 1; z++) for (let y = 1; y < B - 1; y++) for (let x = 1; x < A - 1; x++) {
    const i = x + A * (y + B * z), inside = field[i] < 0;
    for (const [d, u, v] of [[1, A, A * B], [A, A * B, 1], [A * B, 1, A]]) {
      if (inside === field[i + d] < 0) continue;
      const [a, b, c, e] = [vertex[i], vertex[i - u], vertex[i - u - v], vertex[i - v]];
      if (min(a, b, c, e) < 0) continue;
      index.push(...(inside ? [a, b, c, a, c, e] : [a, c, b, a, e, c]));
    }
  }
  return mesh3({ position, normal, color }, index);
}
function mesh3(attributes, index) {
  const g = new T.BufferGeometry();
  for (const [name, values] of Object.entries(attributes))
    g.setAttribute(name, new T.Float32BufferAttribute(values, name === "uv" ? 2 : 3));
  g.setIndex(index);
  return g;
}

// ---- Ada ----

const quiff = [
  [.115, [-.26, .6, -.02], [-.38, .75, -.02], [-.37, .9, -.02], [-.24, 1, -.02]],
  [.135, [-.08, .62, .06], [-.17, .8, .07], [-.12, .97, .07], [.06, 1.085, .05]],
  [.12, [.08, .62, .1], [.06, .79, .13], [.15, .94, .14], [.35, 1.02, .12]],
  [.098, [.2, .6, .03], [.24, .73, .05], [.35, .82, .05], [.54, .86, .04]],
];
const cheeks = [
  [.14, [.32, -.12, .24], [.52, -.13, .2], [.71, -.21, .08]],
  [.15, [.3, -.2, .28], [.47, -.33, .24], [.62, -.48, .13]],
  [.14, [.24, -.28, .3], [.3, -.42, .28], [.34, -.57, .2]],
];
// One ear hangs and one flies up, with room on it for the paint.
const ears = [
  [.055, [-.38, .4, -.05], [-.52, .5, 0], [-.65, .45, .03], [-.73, .28, .05]],
  [.085, [.4, .5, -.05], [.55, .62, -.02], [.72, .61, .02], [.85, .44, .06]],
];

// The head follows makeAda(): same skull, patches, blaze, brows, freckles and
// one tooth on her left. It has far more detail and a mouth that can laugh.
function adaHead() {
  const root = group(), shine = room(false);
  const coat = new T.MeshStandardMaterial({ vertexColors: true, roughness: .6, envMap: shine, envMapIntensity: .25 });
  const matte = new T.MeshStandardMaterial({ vertexColors: true, roughness: .8 });
  const gloss = new T.MeshPhysicalMaterial({
    vertexColors: true, roughness: .16, clearcoat: 1, clearcoatRoughness: .05, envMap: shine, envMapIntensity: .5,
  });
  let parts = [];
  const paint = (g, c) => {
    g.deleteAttribute("uv");
    const { r, g: green, b } = new T.Color(c), n = g.attributes.position.count;
    g.setAttribute("color", new T.Float32BufferAttribute(Array.from({ length: n }, () => [r, green, b]).flat(), 3));
    parts.push(g);
  };
  const oval = (c, x, y, z, w, h = w, d = w, rx = 0, rz = 0) =>
    paint(new T.SphereGeometry(1, 56, 40).scale(w, h, d).rotateX(rx).rotateZ(rz).translate(x, y, z), c);
  const seal = (parent, material, x = 0, y = 0, z = 0) => {
    const m = new T.Mesh(mergeGeometries(parts), material);
    parts = [];
    m.position.set(x, y, z);
    m.castShadow = m.receiveShadow = true;
    parent.add(m);
    return m;
  };

  oval(slate, 0, .052, 0, .601, .566, .543);
  oval(slate, 0, .2, -.06, .5, .5, .45);
  // The blaze narrows on its way up and slips under the goggles.
  parts.push(fur([{
    points: [[0, .02, .54], [0, .2, .52], [0, .37, .445], [0, .53, .33], [0, .67, .19], [0, .78, .02]],
    width: t => .118 * (1 - .5 * smooth(t, .12, .6)), colors: [cream, cream],
  }], { flat: .8, beads: 90 }));
  for (const s of sides) {
    oval(charcoal, s * .325, .1, .27, .325, .345, .265);
    parts.push(fur([
      ...cheeks.map(([r, ...points]) => ({
        points: points.map(([x, y, z]) => [s * x, y, z]), width: leaf(r, .4, .8, .2), colors: [0xf4ecef, cream],
      })),
      { points: [[s * .28, -.19, .2], [s * .3, -.2, .21], [s * .32, -.21, .22]], width: () => .25, colors: [0xf4ecef, 0xf4ecef] },
    ], { soft: .06, flat: .85 }));
    const up = s < 0 ? .02 : .04; // keeps dark fur between each brow and its rim
    parts.push(fur([{
      points: [[s * .17, .4 + up * .9, .46 - up * .35], [s * .29, .425 + up, .41 - up * .35], [s * .45, .3366 + up, .31 - up * .3]],
      width: t => .059 * sqrt(1 - t) * (.72 + .9 * t) * sqrt(1 - (1 - min(1, .04 + t * 5)) ** 2),
      colors: [cream, cream],
    }], { flat: .9, cell: .006 }));
  }
  parts.push(fur(quiff.map(([r, ...points]) => ({ points, width: leaf(r, .36, .75, .3), colors: [0xcfc3d2, cream] })),
    { soft: .02, flat: .85 }));
  // Chin: a soft crescent that hugs the smile.
  parts.push(fur([{
    points: [[-.32, -.17, .46], [-.23, -.4, .59], [0, -.53, .64], [.23, -.4, .59], [.32, -.17, .46]],
    width: t => .088 * (.5 + .5 * sin(PI * t)), colors: [cream, cream],
  }], { beads: 60 }));
  oval(cream, 0, -.36, .33, .31, .2, .24);
  for (const s of sides) {
    oval(0xfdf7f1, s * .165, -.085, .53, .25, .172, .21, 0, s * .2);
    for (const [x, y] of [[.17, -.075], [.245, -.105], [.2, -.145]])
      oval(slate, s * x, y, .742 - (x - .15) * .5, .017);
  }
  const head = seal(root, coat);
  oval(ink, 0, -.19, .5, .315, .37, .17);
  seal(head, matte);
  oval(0x211f2b, 0, .035, .74, .185, .125, .11);
  oval(0xff6b9e, -.02, -.404, .57, .19, .144, .14, -.25);
  parts.push(fur([{
    points: [[.158, -.494, .555], [.157, -.388, .61], [.167, -.285, .63]],
    width: t => max(.004, .054 * Math.pow(1 - t * t, .6)), colors: [0xfffdf4, 0xfffdf4],
  }], { cell: .004 }));
  seal(head, gloss);

  sides.forEach((s, i) => {
    const [belly, ...points] = ears[i];
    parts.push(fur([{
      points, width: t => .09 + belly * sin(PI * min(1, .1 + t * .82)), colors: [charcoal, 0x3d3a4c],
    }], { flat: .5 }));
    seal(head, coat);
    oval(0xffffff, 0, 0, -.01, .186, .205, .1);
    oval(0xb8692f, -s * .004, .004, .05, .138, .156, .083);
    oval(0xf0a04c, -s * .006, -.05, .056, .108, .096, .083);
    oval(pupil, -s * .012, .02, .085, .116, .131, .077);
    const eye = seal(head, gloss, s * .27, .14, .5);
    eye.scale.set(1.4, 1.4, 1);
    oval(0xffffff, -s * .012 - .038, .068, .158, .048, .052, .02);
    if (s > 0) oval(0xffffff, .03, -.045, .158, .022, .022, .012);
    seal(eye, new T.MeshBasicMaterial({ color: 0xffffff })).castShadow = false;
  });
  goggles(root);
  return root;
}

// Pushed up on her forehead, because her eyes have to come first.
function goggles(root) {
  const g = group(root, 0, .79, .3), shine = room(true), radius = .148, apart = .23;
  g.rotation.set(-.38, 0, .075, "ZXY");
  const toy = (color, more) => new T.MeshPhysicalMaterial({
    color, roughness: .4, clearcoat: 1, clearcoatRoughness: .05, envMap: shine, envMapIntensity: 5.5, side: T.DoubleSide, ...more,
  });
  const put = (parent, geometry, material) => {
    const m = new T.Mesh(geometry, material);
    m.castShadow = m.receiveShadow = true;
    parent.add(m);
  };
  const map = lensArt(), rim = toy(orange);
  const glass = toy(0xffffff, { map, emissive: 0xffffff, emissiveMap: map, emissiveIntensity: .38, roughness: .12, envMapIntensity: 0 });
  // One fat rounded cup, turned on a lathe.
  const cup = new T.SplineCurve([[0, -.17], [.045, -.18], [.07, -.1], [.068, 0], [.044, .05], [.004, .06], [-.018, .03], [-.018, -.04]]
    .map(([r, z]) => new T.Vector2(radius + r, z))).getPoints(48);
  for (const s of sides) {
    const side = group(g, s * apart, 0, 0);
    side.rotation.y = s * .2;
    put(side, new T.LatheGeometry(cup, 96).rotateX(PI / 2), rim);
    const lens = new T.SphereGeometry(1, 72, 48).scale(radius + .004, radius + .004, .05), { position, uv } = lens.attributes;
    for (let i = 0; i < position.count; i++)
      uv.setXY(i, .5 + position.getX(i) / radius / 2.05, .5 + position.getY(i) / radius / 2.05);
    put(side, lens, glass);
  }
  put(g, new T.CapsuleGeometry(.062, .05, 16, 40).rotateZ(PI / 2).scale(1, 1, .9).translate(0, 0, .035), toy(0x17305e));

  // The strap runs from the rim to behind the raised ear. The other side is out
  // of sight, so it is left out.
  g.updateMatrix();
  const start = new T.Vector3(apart + .1, -.05, -.1).applyMatrix4(g.matrix);
  const path = curve([start.toArray(), [.3734, .5159, .2011], [.4503, .4937, .0783], [.6, .56, -.16]]);
  const steps = 48, around = 24, position = [], uv = [], index = [];
  const square = v => Math.sign(v) * sqrt(abs(v)); // a circle pushed towards a flat band
  for (let i = 0; i <= steps; i++) {
    const p = path.getPointAt(i / steps), along = path.getTangentAt(i / steps);
    // Lean the band towards the camera, or the stitching is seen edge-on.
    const out = p.clone().sub(new T.Vector3(0, .1, 0)).multiply(new T.Vector3(1, 1, 1.1)).normalize().add(new T.Vector3(0, 0, 1.3));
    out.addScaledVector(along, -out.dot(along)).normalize();
    const across = new T.Vector3().crossVectors(along, out);
    if (i === 14) put(root, buckle().applyMatrix4(new T.Matrix4().makeBasis(along, across.clone().negate(), out)
      .setPosition(p.clone().addScaledVector(out, .03))), toy(0xffd21f, { envMapIntensity: 3 }));
    for (let j = 0; j <= around; j++) {
      const a = j / around * turn, w = square(cos(a));
      position.push(...p.clone().addScaledVector(across, w * .074).addScaledVector(out, square(sin(a)) * .024).toArray());
      uv.push(i / steps, .5 + w / 2);
      const b = i * (around + 1) + j, next = b + around + 1;
      if (i < steps && j < around) index.push(b, b + 1, next, b + 1, next + 1, next);
    }
  }
  const strap = mesh3({ position, uv }, index);
  strap.computeVertexNormals();
  put(root, strap, toy(0xffffff, { map: strapArt(), roughness: .85, clearcoat: 0, envMapIntensity: 0 }));
}
function buckle() {
  const frame = (path, w, h, r) => {
    path.moveTo(-w + r, -h);
    for (const [x, y, dx, dy] of [[w, -h, -1, 1], [w, h, -1, -1], [-w, h, 1, -1], [-w, -h, 1, 1]]) {
      const flat = x * y < 0; // which edge this corner is reached along
      path.lineTo(x + (flat ? dx * r : 0), y + (flat ? 0 : dy * r));
      path.quadraticCurveTo(x, y, x + (flat ? 0 : dx * r), y + (flat ? dy * r : 0));
    }
    return path;
  };
  const shape = frame(new T.Shape(), .048, .094, .026);
  shape.holes.push(frame(new T.Path(), .024, .063, .012));
  return new T.ExtrudeGeometry(shape, { depth: .004, bevelSize: .007, bevelThickness: .008, bevelSegments: 6, curveSegments: 12 });
}

// ---- Camera ----

let renderer;
function studio() {
  renderer ??= new T.WebGLRenderer({ alpha: true, antialias: true, preserveDrawingBuffer: true });
  return renderer;
}
const view = 2048, lens = 17, away = 8;

// One photograph has hard shadows. The average of many, with the sun and sky
// moved a little each time, has soft ones and gently dark corners.
function photo(root, shots = 64) {
  const r = studio(), scene = new T.Scene();
  r.setSize(view, view, false);
  r.shadowMap.enabled = true;
  r.shadowMap.type = T.PCFSoftShadowMap;
  scene.add(root, new T.HemisphereLight(0xfffcff, 0xc890cc, 1.02));
  const light = (color, power, x, y, z) => {
    const l = new T.DirectionalLight(color, power);
    l.position.set(x, y, z);
    scene.add(l);
    return l;
  };
  const sun = light(0xfff4e4, 1.5, -3, 6, 6), sky = light(0xf3f0ff, .62, 0, 6, 3);
  light(0xffc4ec, .6, 5, 1, 3);
  light(0xffffff, 2.6, 3, 4, -5);
  light(0xbfe6ff, 1.8, -4, 3, -4);
  for (const { shadow } of [sun, sky]) {
    shadow.mapSize.set(1536, 1536);
    shadow.bias = -.0006;
    shadow.normalBias = .03;
    Object.assign(shadow.camera, { left: -1.6, right: 1.6, top: 1.6, bottom: -1.6, near: .1, far: 20 });
  }
  sun.castShadow = sky.castShadow = true;
  const camera = new T.PerspectiveCamera(lens, 1, .1, 100);
  camera.position.set(0, .1, away);
  camera.lookAt(0, .08, 0);

  const out = canvas(view), x = pen(out), sum = new Float32Array(view * view * 4);
  for (let i = 0; i < shots; i++) {
    const spread = sqrt((i + .5) / shots), a = i * 2.39996, b = i * 1.61803 * PI;
    sun.position.set(-3 + 2.6 * spread * cos(a), 6 + 1.4 * spread * sin(a), 6 - 1.8 * spread * sin(a));
    const height = .15 + .85 * (i * .754877 % 1), low = sqrt(1 - height * height);
    sky.position.set(8 * low * cos(b), 8 * height, 8 * abs(low * sin(b)) + 1);
    // Turn the shadow map as well, so that its pixels never line up.
    for (const l of [sun, sky]) l.shadow.camera.up.set(cos(i * 1.7), sin(i * 1.7), .3).normalize();
    r.render(scene, camera);
    x.clearRect(0, 0, view, view);
    x.drawImage(r.domElement, 0, 0);
    const shot = x.getImageData(0, 0, view, view).data;
    for (let n = 0; n < shot.length; n++) sum[n] += shot[n];
  }
  const image = x.createImageData(view, view);
  for (let n = 0; n < sum.length; n++) {
    const v = sum[n] / shots;
    image.data[n] = .5 + (n % 4 === 3 ? v : v + 26 * smooth(v, 90, 225) * (1 - v / 255) * 1.6);
  }
  x.putImageData(image, 0, 0);
  scene.remove(root);
  return out;
}

// ---- Paint ----

// Uneven arms and one loose drop. Even arms made it look like a snowflake.
const earPaint = {
  at: [.705, .6, .1], radius: .094, drop: [-44, 1.95, .25],
  arms: [[114, 1.2, .3], [40, 1.75, .28], [-14, 1.16, .34], [-76, 1, .34], [-164, 1.66, .27]],
};
// Wet paint has to follow the ear: photograph her depth from the front, smooth
// it, then raise a domed skin on top.
function paintEar(root) {
  const { at, radius: r, arms, drop } = earPaint, half = r * 2.4, n = 480;
  const polar = (deg, reach) => [r * reach * cos(deg * PI / 180), r * reach * sin(deg * PI / 180)];
  const blobs = [[0, 0, 0, 0, r, r]];
  for (const [deg, reach, tip] of arms) {
    const [x, y] = polar(deg, reach);
    blobs.push([...polar(deg, .4), x, y, r * .42, r * tip * .72], [x, y, x, y, r * tip, r * tip]);
  }
  const loose = polar(drop[0], drop[1]);
  blobs.push([...loose, ...loose, r * drop[2], r * drop[2]]);
  const outline = (x, y) => blobs.reduce((all, [ax, ay, bx, by, a, b]) => {
    const X = bx - ax, Y = by - ay, L = X * X + Y * Y, t = L ? min(1, max(0, ((x - ax) * X + (y - ay) * Y) / L)) : 0;
    const d = hypot(x - ax - X * t, y - ay - Y * t) - a - (b - a) * t, soft = r * .22;
    const h = min(1, max(0, .5 + .5 * (all - d) / soft));
    return all + (d - all) * h - soft * h * (1 - h);
  }, 9);

  const middle = new T.Vector3(...at).applyQuaternion(root.quaternion), scene = new T.Scene();
  const camera = new T.OrthographicCamera(-half, half, half, -half, .01, 6);
  camera.position.copy(middle).z += 3;
  scene.add(root);
  scene.overrideMaterial = new T.ShaderMaterial({
    side: T.DoubleSide,
    vertexShader: "varying float z; void main() { vec4 p = modelViewMatrix * vec4(position, 1.); z = p.z + 3.; gl_Position = projectionMatrix * p; }",
    fragmentShader: "varying float z; void main() { gl_FragColor = vec4(z, 0., 0., 1.); }",
  });
  const target = new T.WebGLRenderTarget(n, n, { type: T.FloatType }), pixels = new Float32Array(n * n * 4), gl = studio();
  gl.setClearColor(0, 0);
  gl.setRenderTarget(target);
  gl.clear();
  gl.render(scene, camera);
  gl.readRenderTargetPixels(target, 0, 0, n, n, pixels);
  gl.setRenderTarget(null);
  target.dispose();
  scene.remove(root);

  const none = -9, raw = Float32Array.from({ length: n * n }, (_, i) => pixels[i * 4 + 3] > .5 ? pixels[i * 4] : none);
  let depth = raw;
  for (let pass = 0; pass < 24; pass++) {
    const next = depth.slice();
    for (let j = 2; j < n - 2; j++) for (let i = 2; i < n - 2; i++) {
      const a = j * n + i;
      if (raw[a] === none) continue;
      const near = [a - 2, a + 2, a - 2 * n, a + 2 * n, a].filter(b => depth[b] !== none);
      next[a] = near.reduce((sum, b) => sum + depth[b], 0) / near.length;
    }
    depth = next;
  }
  const position = [], level = [], index = [];
  for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) {
    const x = ((i + .5) / n * 2 - 1) * half, y = ((j + .5) / n * 2 - 1) * half, d = outline(x, y), z = depth[j * n + i];
    const seen = d <= .012 && z !== none, inner = min(1, max(0, -d / (r * .3)));
    const dome = .2 * sqrt(1 - (1 - inner) ** 2) + .2 * exp(-2.2 * (x * x + y * y) / (r * r)) * smooth(inner, 0, 1);
    position.push(...(seen ? [middle.x + x, middle.y + y, middle.z + z + (d > 0 ? -.5 * d : r * dome + .006)] : [0, 0, 0]));
    level.push(seen ? z : none);
  }
  for (let j = 0; j < n - 1; j++) for (let i = 0; i < n - 1; i++) {
    const a = j * n + i, quad = [a, a + 1, a + n, a + n + 1], z = quad.map(q => level[q]);
    if (min(...z) !== none && max(...z) - min(...z) < .08) index.push(a, a + 1, a + n, a + 1, a + n + 1, a + n);
  }
  const skin = mesh3({ position }, index).applyQuaternion(root.quaternion.clone().invert());
  skin.computeVertexNormals();
  const paint = new T.Mesh(skin, new T.MeshPhysicalMaterial({
    color: paintBlue, emissive: paintBlue, emissiveIntensity: .42, roughness: .35, clearcoat: 1, clearcoatRoughness: .04,
    side: T.DoubleSide, envMap: room(true), envMapIntensity: 3.6,
  }));
  paint.castShadow = paint.receiveShadow = true;
  root.add(paint);
}

// The pink splat behind her. Fat pools hide behind the head and hold the arms
// together: [x, y, tip x, tip y, half width at the root, tip radius].
const pools = [[660, 600, 268], [700, 720, 205], [262, 765, 120]];
const arms = [
  [800, 520, 966, 478, 92, 40], [780, 700, 930, 862, 120, 58], [230, 750, 110, 796, 84, 46],
  [652, 760, 652, 960, 74, 40], [756, 780, 756, 938, 60, 27],
];
function splat() {
  const flat = canvas(size), x = pen(flat);
  x.fillStyle = "#fff";
  for (const pool of pools) dot(x, ...pool);
  for (const [ax, ay, bx, by, w, tip] of arms) {
    const l = hypot(bx - ax, by - ay), ux = (bx - ax) / l, uy = (by - ay) / l, n = tip * .72;
    const mx = (ax + bx) / 2, my = (ay + by) / 2;
    x.beginPath();
    x.moveTo(ax - uy * w, ay + ux * w);
    x.quadraticCurveTo(mx - uy * n, my + ux * n, bx - uy * n, by + ux * n);
    x.lineTo(bx + uy * n, by - ux * n);
    x.quadraticCurveTo(mx + uy * n, my - ux * n, ax + uy * w, ay - ux * w);
    x.fill();
    dot(x, bx, by, tip);
  }
  // Blur and threshold melts the shapes together. The blurred height then
  // lights every pixel like thick gloss.
  const blur = (values, r) => {
    for (let pass = 0; pass < 3; pass++) for (const [step, row] of [[1, size], [size, 1]]) {
      const out = new Float32Array(size * size);
      for (let l = 0; l < size; l++) {
        const at = i => i < 0 || i >= size ? 0 : values[l * row + i * step];
        let sum = 0;
        for (let i = -r; i <= r; i++) sum += at(i);
        for (let i = 0; i < size; i++) {
          out[l * row + i * step] = sum / (2 * r + 1);
          sum += at(i + r + 1) - at(i - r);
        }
      }
      values = out;
    }
    return values;
  };
  const alpha = x.getImageData(0, 0, size, size).data;
  const mask = blur(Float32Array.from({ length: size * size }, (_, i) => alpha[i * 4 + 3] / 255), 9)
    .map(v => smooth(v, .455, .53));
  const fine = blur(mask, 6), broad = blur(mask, 16), image = x.createImageData(size, size);
  const height = (X, Y) => {
    const i = min(size - 1, max(0, Y)) * size + min(size - 1, max(0, X));
    return fine[i] * 20 + broad[i] * 46;
  };
  for (let Y = 0; Y < size; Y++) for (let X = 0; X < size; X++) {
    const i = Y * size + X;
    if (!mask[i]) continue;
    const nx = (height(X - 2, Y) - height(X + 2, Y)) / 2, ny = (height(X, Y - 2) - height(X, Y + 2)) / 2, l = hypot(nx, ny, 1);
    const lit = (-nx * .45 - ny * .75 + .5) / l, shade = min(0, lit - .44) * .8;
    const shine = min(.92, max(0, (-nx * .5 - ny * .72 + .48) / l) ** 30);
    [.4, .95, .5].forEach((depth, c) => {
      const v = pink[c] * (1 + shade * depth) + max(0, lit - .5) * 55;
      image.data[i * 4 + c] = v + (255 - v) * shine;
    });
    image.data[i * 4 + 3] = 255 * mask[i];
  }
  x.putImageData(image, 0, 0);
  return flat;
}

// ---- Large icon ----

function largeTile(x) {
  const margin = 80, radius = 196;
  x.save();
  x.shadowColor = "rgba(8,16,40,.34)";
  x.shadowBlur = 24;
  x.shadowOffsetY = 10;
  tilePath(x, margin, radius);
  x.fillStyle = "#ffc814";
  x.fill();
  x.restore();
  x.save();
  tilePath(x, margin, radius);
  x.clip();
  x.fillStyle = fade(x, margin, size - margin, "#ffec66", "#ffc814", "#ff9c0a");
  x.fillRect(0, 0, size, size);
  const glow = x.createRadialGradient(512, 60, 0, 512, 60, 560);
  glow.addColorStop(0, "rgba(255,255,255,.14)");
  glow.addColorStop(1, "rgba(255,255,255,0)");
  x.fillStyle = glow;
  x.fillRect(0, 0, size, size);
  x.lineWidth = 14;
  x.strokeStyle = fade(x, margin, size - margin,
    [0, "#fffbd0"], [.25, "rgba(255,255,255,.15)"], [.7, "rgba(0,0,0,0)"], [1, "rgba(90,0,40,.22)"]);
  tilePath(x, margin, radius);
  x.stroke();
  x.restore();
}
function drawLarge() {
  const c = canvas(size), x = pen(c);
  largeTile(x);
  x.save();
  x.shadowColor = "rgba(30,10,40,.3)";
  x.shadowBlur = 16;
  x.shadowOffsetY = 9;
  x.drawImage(splat(), 0, 0);
  x.restore();
  // Every blob catches the same window light.
  x.save();
  x.filter = "blur(3px)";
  x.fillStyle = "rgba(255,255,255,.92)";
  for (const [, , tx, ty, , tip] of arms) {
    x.beginPath();
    x.ellipse(tx - tip * .34, ty - tip * .4, tip * .36, tip * .2, -.65, 0, turn);
    x.fill();
  }
  x.restore();

  const ada = adaHead();
  ada.rotation.set(-.02, -.2, .2, "ZYX");
  paintEar(ada);
  const shot = photo(ada), box = bounds(shot), pad = 6, cut = canvas(box.w + pad * 2, box.h + pad * 2);
  pen(cut).drawImage(shot, pad - box.x, pad - box.y);
  // Her head unit is 497 px. The navy line is wide enough to stay a full, crisp
  // pixel at 64 px, and the white one separates her ears from a dark desktop.
  const scale = 497 * 2 * away * Math.tan(lens / 2 * PI / 180) / view, line = 22, halo = 14;
  const ready = sticker(sticker(cut, line / scale, navy), halo / scale, "#ffffff"), edge = pad + (line + halo) / scale;
  x.shadowColor = "rgba(50,0,60,.45)";
  x.shadowBlur = 24;
  x.shadowOffsetY = 14;
  x.drawImage(ready, 519 + (box.x - view / 2 - edge) * scale, 566 + (box.y - view / 2 - edge) * scale,
    ready.width * scale, ready.height * scale);
  return c;
}

// ---- Small icon ----

// Smooth closed curve through points. [x, y, 1] is a sharp tip.
function blob(points) {
  const path = new Path2D(), n = points.length, at = i => points[(i + n) % n];
  const lean = i => at(i)[2] ? [0, 0] : [0, 1].map(q => (at(i + 1)[q] - at(i - 1)[q]) / 6);
  path.moveTo(points[0][0], points[0][1]);
  for (let i = 0; i < n; i++) {
    const a = at(i), b = at(i + 1), s = lean(i), e = lean(i + 1);
    path.bezierCurveTo(a[0] + s[0], a[1] + s[1], b[0] - e[0], b[1] - e[1], b[0], b[1]);
  }
  path.closePath();
  return path;
}
// Points down her left side only. The first and last lie on the centre line.
const both = points => blob([...points, ...points.slice(1, -1).reverse().map(([x, y, sharp]) => [-x, y, sharp])]);
function oval(x, y, w, h = w, angle = 0) {
  const path = new Path2D();
  path.ellipse(x, y, w, h, angle, 0, turn);
  return path;
}
// Flat colour with a soft edge: shade from below right or light from above left.
function toy(x, path, color, { shade, light }) {
  x.save();
  x.fillStyle = color;
  x.fill(path);
  x.clip(path);
  x.filter = "blur(16px)";
  x.lineWidth = 46;
  x.translate(...(shade ? [8, 14] : [-4, 6]));
  x.strokeStyle = shade || fade(x, -260, 120, light, "rgba(79,75,99,0)");
  x.stroke(path);
  x.restore();
}
function smallTile(x) {
  tilePath(x, 0, 228);
  x.clip();
  x.fillStyle = fade(x, 0, size, "#ffec66", "#ffc814", "#ff9c0a");
  x.fillRect(0, 0, size, size);
  const paint = new Path2D();
  for (const [cx, cy, r] of [[1000, 1000, 205], [830, 985, 70], [1000, 800, 62], [10, 40, 165], [165, 25, 62], [20, 200, 54]])
    paint.addPath(oval(cx, cy, r));
  x.fillStyle = "#d3158c";
  x.fill(paint);
  x.save();
  x.clip(paint);
  x.translate(0, -9);
  x.fillStyle = "#ff34b0";
  x.fill(paint);
  x.restore();
  x.lineWidth = 26;
  x.strokeStyle = fade(x, 0, size, "rgba(255,255,255,.3)", "rgba(255,255,255,0)", "rgba(120,20,0,.16)");
  tilePath(x, 0, 228);
  x.stroke();
}
function drawSmall() {
  const c = canvas(size), x = pen(c), dark = "#262430", light = "#4f4b63", white = "#fffdfb";
  smallTile(x);
  // One cell is 64 px, one pixel of the 16 px icon. Eyes, nose and lenses are
  // placed so that they fill whole cells, with one step of tilt from eye to eye.
  x.translate(512, 464);
  x.rotate(-Math.atan2(1, 6));
  x.lineCap = x.lineJoin = "round";
  const eye = 192, chin = 440;
  const lowEar = blob([[-250, -190], [-345, -170], [-402, -70], [-410, 40], [-372, 92], [-316, 60], [-270, -40]]);
  const highEar = blob([[220, -190], [300, -262], [380, -232], [412, -130], [404, -26], [356, -2], [306, -60], [250, -90]]);
  const jaw = both([[0, -40], [300, 60], [324, 180], [284, 320], [170, chin - 34], [0, chin]]);
  const skull = both([[0, -262], [200, -264], [314, -170], [340, 20], [316, 138], [226, 172], [130, 150], [0, 140]]);
  const hair = blob([[-170, -230], [-190, -316, 1], [-104, -290], [-60, -342, 1], [-6, -300], [66, -348, 1], [88, -288], [178, -318, 1], [170, -230], [0, -180]]);
  const rims = sides.map(s => oval(s * 163, -210, 122, 76));
  x.strokeStyle = navy;
  x.lineWidth = 96;
  for (const path of [lowEar, highEar, jaw, skull, hair, ...rims]) x.stroke(path);
  for (const ear of [lowEar, highEar]) {
    toy(x, ear, dark, { light });
    // A seam, or the ear and the head become one dark shape.
    x.save();
    x.clip(ear);
    x.lineWidth = 24;
    x.stroke(skull);
    x.restore();
  }
  toy(x, jaw, white, { shade: "#d9c6de" });
  toy(x, skull, dark, { light });
  x.fillStyle = white;
  x.fill(hair);
  x.fill(both([[0, -190], [24, -150], [40, -60], [50, 30], [120, 130], [0, 220]]));
  // A lilac line keeps the white eye rings apart from the white blaze.
  x.save();
  const lilac = x.createLinearGradient(-110, 0, 110, 0);
  for (const [t, a] of [[0, 0], [.22, 1], [.78, 1], [1, 0]]) lilac.addColorStop(t, `rgba(133,123,156,${a})`);
  x.filter = "blur(4px)";
  x.strokeStyle = lilac;
  x.lineWidth = 34;
  for (const s of sides) x.stroke(oval(s * eye, 0, 128, 134));
  x.restore();
  // Muzzle, with a breath of shade under it.
  x.save();
  x.clip(jaw);
  x.filter = "blur(11px)";
  x.fillStyle = "rgba(196,170,206,.62)";
  for (const s of sides) x.fill(oval(s * 112, 172, 136, 84, s * .16));
  x.restore();
  x.fillStyle = white;
  for (const s of sides) x.fill(oval(s * 106, 158, 134, 80, s * .16));
  x.fill(oval(0, 190, 160, 70));
  // Laugh, with the one tooth in the lower lip.
  const lip = chin - 58;
  const mouth = blob([[-206, 172, 1], [-104, 236], [0, 222, 1], [104, 236], [206, 172, 1], [164, 312], [0, lip], [-164, 312]]);
  x.fillStyle = "#2a1626";
  x.fill(mouth);
  x.save();
  x.clip(mouth);
  x.fillStyle = fade(x, lip - 110, lip, "#ff4a8c", "#ff5795", "#ff74a6");
  x.fill(oval(-14, lip - 14, 128, 88));
  x.fillStyle = "#fff";
  x.fill(blob([[98, lip + 10], [104, lip - 80], [122, lip - 98], [140, lip - 80], [150, lip + 10]]));
  x.restore();
  x.fillStyle = "#15121d";
  x.fill(blob([[-88, 98], [-48.8, 56], [68.8, 56], [108, 98], [68.8, 159.2], [10, 176], [-48.8, 159.2]]));
  x.fillStyle = "rgba(255,255,255,.45)";
  x.fill(oval(-16, 83, 32, 10));
  for (const s of sides) {
    x.fillStyle = fade(x, -126, 126, "#fff", "#fff", "#fff", "#efe2f1");
    x.fill(oval(s * eye, 0, 128, 134));
    x.fillStyle = "#d9782c";
    x.fill(oval(s * eye + 9, 9, 90, 99));
    x.fillStyle = fade(x, -90, 90, "#0f0b18", "#0f0b18", "#33202f");
    x.fill(oval(s * eye - 10, -10, 80, 90));
    x.fillStyle = "#fff";
    x.fill(oval(s * eye - 22, -64, 24));
  }
  // Goggles without reflections: at this size a shine only dims the colour.
  x.save();
  x.clip(skull);
  x.fillStyle = fade(x, -244, -156, "#ff6a12", "#d8430a");
  x.fill(blob([[-420, -160], [-380, -236], [0, -244], [380, -236], [420, -160], [0, -160]]));
  x.restore();
  sides.forEach((s, i) => {
    x.fillStyle = fade(x, -278, -126, "#ff8226", "#ff6a12", "#d8430a");
    x.fill(rims[i]);
    x.fillStyle = "#19d6cf";
    x.fill(oval(s * 163, -210, 84, 47));
  });
  // The paint on her ear
  x.fillStyle = x.strokeStyle = "#0a8cff";
  x.lineWidth = 21;
  x.translate(359, -182);
  x.fill(oval(0, 0, 28, 26));
  for (const [dx, dy, r] of [[-18, -30, 13], [29, -20, 14], [10, 38, 12]]) {
    x.beginPath();
    x.moveTo(0, 0);
    x.lineTo(dx, dy);
    x.stroke();
    x.fill(oval(dx, dy, r));
  }
  return c;
}
// Halving keeps edges clean. One big step skips pixels.
function shrink(c, to) {
  while (c.width > to) {
    const half = canvas(c.width / 2);
    pen(half).drawImage(c, 0, 0, half.width, half.width);
    c = half;
  }
  return c;
}

const png = c => c.toDataURL("image/png").split(",")[1];
export const appIcon = () => png(drawLarge());
export const appIconSmall = () => png(shrink(drawSmall(), 256));
