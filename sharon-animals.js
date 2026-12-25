import * as T from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";
import { alignKart } from "./dynamics.js";

const tau = Math.PI * 2,
  { sin, cos } = Math;
const { smoothstep } = T.MathUtils;
const sides = [-1, 1];
const fur = 0x854125,
  walnut = 0x632817,
  cocoa = 0x512112,
  ink = 0x211424,
  ivory = 0xfff8df,
  gold = 0xffbd25;
const strideHz = 2.48,
  stance = 0.283,
  reach = 0.614;
export const dogSpeed = (2 * reach * strideHz) / stance;
export const zeldaStride = strideHz;
export const zeldaSize = 1.38;

// Each rigid part is a single multicolour draw. Animal skins, tags and
// feathers are modelled directly so the same rig works offline and in Node.
function rig(name) {
  const root = new T.Group();
  root.name = name;
  const coat = new T.MeshPhongMaterial({
    vertexColors: true,
    shininess: 22,
    specular: 0x282024,
  });
  const pieces = [];
  function add(g, c, x = 0, y = 0, z = 0, rx = 0, ry = 0, rz = 0) {
    if (rx) g.rotateX(rx);
    if (ry) g.rotateY(ry);
    if (rz) g.rotateZ(rz);
    g.translate(x, y, z);
    g.deleteAttribute("uv");
    const rgb = new T.Color(c);
    const count = g.attributes.position.count;
    const attr = new T.BufferAttribute(new Float32Array(count * 3), 3);
    for (let i = 0; i < count; i++) attr.setXYZ(i, rgb.r, rgb.g, rgb.b);
    g.setAttribute("color", attr);
    pieces.push(g);
  }
  function oval(c, x, y, z, w, h = w, d = w, rx = 0, rz = 0, n = 12) {
    add(
      new T.SphereGeometry(1, n, Math.ceil(n * 0.68)).scale(w, h, d),
      c,
      x,
      y,
      z,
      rx,
      0,
      rz,
    );
  }
  function rod(c, a, b, width, tip = width, n = 9) {
    const start = new T.Vector3(...a),
      end = new T.Vector3(...b),
      v = end.clone().sub(start);
    const g = new T.CylinderGeometry(tip, width, v.length(), n);
    g.applyQuaternion(
      new T.Quaternion().setFromUnitVectors(
        new T.Vector3(0, 1, 0),
        v.normalize(),
      ),
    );
    add(g, c, ...start.lerp(end, 0.5).toArray());
  }
  function curve(c, pts, r) {
    const line = new T.CatmullRomCurve3(pts.map((v) => new T.Vector3(...v)));
    add(new T.TubeGeometry(line, pts.length * 3, r, 7), c);
  }
  function segment(parent, name, x = 0, y = 0, z = 0) {
    const geo = mergeGeometries(pieces);
    for (const p of pieces) p.dispose();
    pieces.length = 0;
    const mesh = new T.Mesh(geo, coat);
    mesh.name = name;
    parent.add(mesh);
    mesh.position.set(x, y, z);
    return mesh;
  }
  function dispose() {
    root.removeFromParent();
    root.traverse((m) => m.geometry?.dispose());
    coat.dispose();
  }
  return { root, add, oval, rod, curve, segment, dispose };
}

// The ink on the little brass dog bone is geometry too. Z E L D A
const strokes = [
  [
    [0, 1],
    [0.65, 1],
    [0, 0],
    [0.65, 0],
  ],
  [
    [0.65, 1],
    [0, 1],
    [0, 0.5],
    [0.57, 0.5],
    [0, 0.5],
    [0, 0],
    [0.65, 0],
  ],
  [
    [0, 1],
    [0, 0],
    [0.65, 0],
  ],
  [
    [0, 0],
    [0, 1],
    [0.38, 1],
    [0.65, 0.77],
    [0.65, 0.23],
    [0.38, 0],
    [0, 0],
  ],
  [
    [0, 0],
    [0.325, 1],
    [0.65, 0],
    [0.52, 0.4],
    [0.13, 0.4],
  ],
];
function nameplate(draw, sign) {
  const { oval, rod, add } = draw;
  add(new T.BoxGeometry(4.84, 1.68, 0.35), gold);
  for (const s of sides)
    for (const y of sides)
      oval(gold, 2.61 * s, 0.655 * y, 0, 0.676, 0.661, 0.228);
  for (const [i, glyph] of strokes.entries()) {
    const at = ([x, y]) => [x + i - 2.325, y - 0.5, 0.201];
    for (let j = 1; j < glyph.length; j++)
      rod(sign ? ink : walnut, at(glyph[j - 1]), at(glyph[j]), 0.084, 0.084, 6);
  }
}

// Solve elbows and knees in the animal's sagittal plane. A planted paw
// travels backward at the dog's world speed throughout its stance phase.
function limb(leg, anchorY, anchorZ, phase) {
  const { front, upper, lower, hock, paw, side, a, b } = leg;
  const u = phase - Math.floor(phase);
  const swing = Math.max(0, (u - stance) / (1 - stance));
  const lift = sin(swing * Math.PI);
  const step =
    u < stance
      ? 1 - (2 * u) / stance
      : -cos(swing * Math.PI) - 0.16 * sin(tau * swing);
  const py = 0.122 + lift * (front ? 0.337 : 0.316);
  const pz = (front ? 0.65 : -0.584) + reach * step;
  const x = side * (front ? 0.251 : 0.274);
  paw.position.set(x, py, pz);
  paw.rotation.x = 0.4 * sin(tau * swing);
  const ty = py + (front ? 0 : 0.212 + lift * 0.041);
  const tz = pz - (front ? 0 : 0.147 + 0.126 * lift);
  if (hock) fitBone(hock, x, ty, tz, py, pz);
  const dy = ty - anchorY,
    dz = tz - anchorZ;
  const d = Math.hypot(dy, dz);
  const along = (a * a - b * b + d * d) / (2 * d);
  const bend = (front ? -1 : 1) * Math.sqrt(Math.max(0, a * a - along * along));
  const y = anchorY + (dy * along + dz * bend) / d;
  const z = anchorZ + (dz * along - dy * bend) / d;
  fitBone(upper, x, anchorY, anchorZ, y, z);
  fitBone(lower, x, y, z, ty, tz);
}
function fitBone(bone, x, y, z, endY, endZ) {
  bone.position.set(x, y, z);
  bone.scale.y = Math.hypot(endY - y, endZ - z);
  bone.rotation.x = Math.atan2(z - endZ, y - endY);
}

export function makeZelda() {
  const draw = rig("Zelda");
  const { root, add, oval, rod, curve, segment, dispose } = draw;
  // Deep chest, tucked waist and strong retriever hindquarters.
  oval(fur, 0, 0, 0.09, 0.412, 0.413, 0.921, 0.083, 0, 24);
  oval(fur, 0, -0.025, 0.469, 0.446, 0.515, 0.523, 0, 0, 20);
  oval(fur, 0, 0.009, -0.543, 0.412, 0.397, 0.439, 0, 0, 20);
  oval(fur, 0, 0.255, 0.694, 0.361, 0.596, 0.35, 0.51, 0, 20);
  oval(0x9f542c, 0, -0.077, 0.803, 0.272, 0.343, 0.201, -0.17, 0, 16);
  const body = segment(root, "Chest");
  // Collar slopes toward the sternum. The brass clasp hangs clear of the chin.
  rod(0x086071, [0, 0.091, 0.64], [0, 0.331, 0.79], 0.428, 0.432, 32);
  rod(0x08d1c0, [0, 0.113, 0.656], [0, 0.307, 0.774], 0.439, 0.439, 32);
  for (const s of sides)
    for (const a of [0.61, 1.42]) {
      oval(
        gold,
        sin(a) * s * 0.443,
        0.208 - cos(a) * 0.237,
        0.713 + cos(a) * 0.373,
        0.042,
      );
    }
  add(new T.TorusGeometry(0.071, 0.021, 7, 16), gold, 0, -0.1, 1.092);
  segment(body, "Teal collar");
  nameplate(draw, false);
  const tag = segment(body, "Zelda's brass tag", 0, -0.233, 1.101);
  tag.scale.setScalar(0.082);
  // Rounded cranium, wide cheeks, soft muzzle, mouth and raised nose.
  oval(fur, 0, 0.05, 0, 0.551, 0.507, 0.506, 0, 0, 26);
  oval(walnut, 0, -0.113, 0.187, 0.494, 0.344, 0.391, 0, 0, 24);
  oval(ink, 0, -0.241, 0.417, 0.315, 0.19, 0.282, -0.193, 0, 20);
  oval(cocoa, 0, -0.358, 0.412, 0.279, 0.122, 0.249, 0, 0, 20);
  oval(0x974f2a, 0, 0.026, 0.417, 0.26, 0.235, 0.264, 0, 0, 20);
  for (const s of sides) {
    oval(0xa65b33, s * 0.147, -0.092, 0.531, 0.239, 0.173, 0.205, 0, 0, 20);
    for (const [x, y, z] of [
      [0.255, -0.086, 0.713],
      [0.224, -0.144, 0.717],
      [0.302, -0.135, 0.68],
    ])
      oval(cocoa, x * s, y, z, 0.015, 0.018, 0.012, 0, 0, 7);
    curve(
      ink,
      [
        [0, -0.127, 0.692],
        [s * 0.14, -0.222, 0.658],
        [s * 0.258, -0.212, 0.599],
        [s * 0.379, -0.127, 0.444],
      ],
      0.023,
    );
    oval(
      0xba6834,
      s * 0.278,
      0.341,
      0.313,
      0.132,
      0.041,
      0.063,
      0,
      -s * 0.241,
      14,
    );
  }
  oval(0x261a23, 0, 0.031, 0.713, 0.22, 0.133, 0.121, 0, 0, 22);
  for (const s of sides)
    oval(0x100d16, s * 0.091, 0.008, 0.807, 0.051, 0.037, 0.023, 0, -s * 0.202);
  oval(0xa48782, 0.052, 0.099, 0.809, 0.066, 0.019, 0.012);
  const head = segment(body, "Zelda face", 0, 0.548, 0.968);
  const ears = [];
  for (const s of sides) {
    oval(
      walnut,
      s * 0.056,
      -0.19,
      -0.057,
      0.143,
      0.303,
      0.258,
      -0.38,
      s * 0.086,
      18,
    );
    oval(
      cocoa,
      s * 0.087,
      -0.401,
      -0.136,
      0.141,
      0.246,
      0.228,
      -0.361,
      s * 0.092,
      16,
    );
    curve(
      0x78301c,
      [
        [s * 0.09, -0.015, 0.137],
        [s * 0.154, -0.17, 0.135],
        [s * 0.195, -0.4, -0.015],
      ],
      0.037,
    );
    ears.push(
      segment(head, s === 1 ? "Left ear" : "Right ear", s * 0.446, 0.265, 0),
    );
  }
  for (const s of sides) {
    oval(0x341724, s * 0.255, 0, 0, 0.15, 0.187, 0.11, 0, 0, 20);
    oval(ivory, s * 0.255, 0, 0.012, 0.133, 0.17, 0.109, 0, 0, 20);
    oval(0x80411b, s * 0.237, 0, 0.075, 0.112, 0.141, 0.081, 0, 0, 18);
    oval(0x261624, s * 0.226, 0.015, 0.099, 0.098, 0.119, 0.067, 0, 0, 18);
    oval(0xffffff, s * 0.229 + 0.039, 0.075, 0.154, 0.043);
    oval(ivory, s * 0.219 - 0.046, -0.035, 0.157, 0.018);
  }
  const eyes = segment(head, "Eyes", 0, 0.137, 0.389);
  oval(0xf06181, 0, -0.103, 0.048, 0.152, 0.184, 0.101, -0.196, 0, 18);
  oval(0xff90a2, 0, -0.189, 0.107, 0.144, 0.091, 0.071, 0, 0, 16);
  curve(
    0xbd3559,
    [
      [0, 0, 0.114],
      [0, -0.095, 0.154],
      [0, -0.187, 0.177],
    ],
    0.011,
  );
  const tongue = segment(head, "Tongue", 0, -0.25, 0.575);
  rod(fur, [0, 0, 0], [0, 0.174, -0.487], 0.128, 0.092);
  oval(fur, 0, 0.174, -0.487, 0.092);
  const tail = segment(body, "Tail", 0, 0.124, -0.844);
  rod(fur, [0, 0, 0], [0, 0.233, -0.511], 0.093, 0.052);
  oval(fur, 0, 0.233, -0.511, 0.052);
  const tip = segment(tail, "Tail tip", 0, 0.174, -0.487);
  const legs = [];
  for (const front of [true, false])
    for (const side of sides) {
      const word =
        (front ? "Front " : "Hind ") + (side === 1 ? "left " : "right ");
      const width = front ? 0.17 : 0.205;
      oval(fur, 0, -0.232, 0, width, 0.697, width * 1.17, 0, 0, 16);
      rod(fur, [0, -0.353, 0], [0, -1, 0], width * 0.869, 0.113);
      oval(fur, 0, -1, 0, 0.114, 0.19, 0.114);
      const upper = segment(root, word + "upper leg");
      rod(0x7e3920, [0, 0, 0], [0, -1, 0], 0.112, 0.083);
      oval(0x7e3920, 0, -0.944, 0, 0.085, 0.171, 0.085);
      const lower = segment(root, word + "lower leg");
      let hock;
      if (!front) {
        rod(0x7e3920, [0, 0, 0], [0, -1, 0], 0.086, 0.079);
        hock = segment(root, word + "hock");
      }
      oval(0x77371f, 0, 0, 0.047, 0.141, 0.121, 0.193);
      for (const x of [-1, 0, 1]) {
        oval(0x914522, x * 0.084, -0.034, 0.158, 0.062, 0.076, 0.089);
        oval(cocoa, x * 0.084, -0.058, 0.228, 0.024, 0.024, 0.034, 0, 0, 7);
      }
      const paw = segment(root, word + "paw");
      legs.push({
        upper,
        lower,
        hock,
        paw,
        front,
        side,
        a: front ? 0.515 : 0.583,
        b: front ? 0.673 : 0.525,
      });
    }
  function animate(time) {
    const t = time * strideHz,
      gait = t * tau;
    const lift = -0.045 * cos(2 * gait - 1.96),
      pitch = 0.106 * cos(gait - 0.923);
    body.position.y = 1.052 + lift;
    body.rotation.x = pitch;
    head.rotation.set(
      -pitch * 0.566 - 0.099 + 0.044 * sin(gait),
      0.119 * sin(time * 2),
      0.097 * sin(time * 2.43),
    );
    const blink = Math.abs((time + 1.591) % 2.76);
    eyes.scale.y =
      0.076 + 0.924 * smoothstep(Math.min(blink, 2.76 - blink), 0.005, 0.082);
    tongue.rotation.x = 0.013 + 0.197 * sin(gait + 0.41);
    tongue.rotation.z = 0.15 * sin(gait * 0.5);
    tag.rotation.z = 0.156 * sin(gait);
    tail.rotation.y = 0.606 * sin(time * 12.99);
    tail.rotation.x = 0.124 + 0.16 * sin(gait - 0.426);
    tip.rotation.y = 0.554 * sin(time * 12.99 - 0.789);
    for (const [idx, ear] of ears.entries()) {
      ear.rotation.z = sides[idx] * (0.211 + 0.143 * sin(gait - 0.94));
      ear.rotation.x = 0.18 + 0.253 * cos(gait - 0.51);
    }
    for (const leg of legs) {
      const z = leg.front ? 0.581 : -0.54;
      limb(
        leg,
        body.position.y - z * sin(pitch),
        z * cos(pitch),
        t + (leg.front ? 0 : 0.493) + leg.side * 0.069,
      );
    }
  }
  animate(0);
  return { root, animate, dispose };
}

// Open farm approaches, clear of ramp entries, signposts, bridge decking,
// and each picket line. Fur and feathers never enter race physics.
const crossings = [
  { d: 29, guinea: false, delay: 0.98 },
  { d: 440, guinea: true, delay: 6.62 },
  { d: 1097, guinea: false, delay: 13.71 },
  { d: 3850, guinea: true, delay: 10.5 },
  { d: 4167, guinea: false, delay: 3.96 },
];
function softShadow() {
  const geo = new T.CircleGeometry(1, 24).rotateX(-Math.PI / 2);
  const alpha = new Float32Array(geo.attributes.position.count * 4).fill(1);
  for (let i = 1; i < alpha.length / 4; i++) alpha[4 * i + 3] = 0;
  geo.setAttribute("color", new T.BufferAttribute(alpha, 4));
  const paint = new T.MeshBasicMaterial({
    vertexColors: true,
    color: 0x3b2230,
    transparent: true,
    depthWrite: false,
    opacity: 0.67,
  });
  return new T.Mesh(geo, paint);
}

export function makeZeldaSign() {
  const sign = rig("Zelda name sign");
  nameplate(sign, true);
  sign.segment(sign.root, "Brass dog bone");
  return sign;
}

export function sharonAnimals(
  scene,
  route,
  viewer,
  racers = [viewer],
  viewers = [viewer],
  farm = true,
) {
  const delta = (d) => route.wrap(d + route.length / 2) - route.length / 2;
  const group = new T.Group();
  group.name = "Traffas farm animals";
  scene.add(group);
  const dog = makeZelda();
  dog.root.scale.setScalar(zeldaSize);
  const sign = makeZeldaSign();
  const patch = softShadow();
  group.add(dog.root, sign.root, patch);
  const flocks = (farm ? [false, true] : []).map((guinea) => {
    const first = makeBird(guinea);
    return Array.from({ length: guinea ? 4 : 3 }, (_, j) => {
      const bird = j ? first.clone() : first;
      const shade = patch.clone();
      group.add(bird.root, shade);
      bird.root.scale.setScalar([1.03, 0.889, 1.066, 0.936][j]);
      return { bird, shade };
    });
  });
  function zelda(time, observer) {
    // Choose the nearest pass per camera. Reposition only out of view.
    const interval = route.length / 4;
    const base = 8 - dogSpeed * time;
    const pass = Math.round((observer.d - base) / interval);
    const gap = base + pass * interval - observer.d;
    const d = route.wrap(observer.d + gap);
    const side = pass % 2 ? -1 : 1;
    dog.root.visible = patch.visible = !observer.cut && gap > -14 && gap < 125;
    sign.root.visible = false;
    if (!dog.root.visible) return;
    const bridge = route.bridge;
    const onDeck = bridge
      ? 1 -
        smoothstep(
          Math.abs(bridge.center - d),
          bridge.half - 2,
          bridge.half + 12,
        )
      : 0;
    let x = 7.64 + 0.135 * sin(time * 2.12) - .55 * onDeck;
    for (const r of racers) {
      if (r.cut || (r.x ?? 0) * side < 5) continue;
      const near = 1 - smoothstep(Math.abs(delta(d - r.d)), 6, 24);
      x += near * Math.max(0, r.x * side + 2.53 - x);
    }
    const ground = route.frame(d, side * x);
    const leap = 1.981 * sin(Math.PI * smoothstep(x, 9.03, 10.89));
    dog.root.position.copy(ground.pos);
    dog.root.position.y += leap;
    alignKart(dog.root, ground, Math.PI);
    dog.animate(time / zeldaSize);
    patch.position.copy(ground.pos);
    patch.position.y += 0.069;
    patch.quaternion.copy(dog.root.quaternion);
    patch.scale.set(1.32, 1, 2.36);
    if (gap > 4 && gap < 76) {
      const size = smoothstep(gap, 4, 9) * (1 - smoothstep(gap, 57, 76));
      sign.root.visible = true;
      sign.root.position.copy(dog.root.position);
      sign.root.position.y += 4.1 + sin(time * 4.23) * 0.061;
      const p = route.frame(observer.d, observer.x ?? 0).pos;
      sign.root.rotation.y = Math.atan2(p.x - ground.pos.x, p.z - ground.pos.z);
      sign.root.scale.setScalar(size * (0.54 + gap * 0.011));
    }
  }
  function tick(time) {
    if (viewers.length === 1) zelda(time, viewer);
    if (!farm) return;
    for (const flock of flocks)
      for (const { bird, shade } of flock)
        bird.root.visible = shade.visible = false;
    for (const site of crossings) {
      if (
        !viewers.some((r) => {
          const gap = delta(site.d - r.d);
          return !r.cut && gap >= -36 && gap <= 110;
        })
      )
        continue;
      const flock = flocks[Number(site.guinea)];
      for (const [j, { bird, shade }] of flock.entries()) {
        const t = time - site.delay - j * 0.185;
        const a = (t * tau) / (site.guinea ? 6.64 : 7.13);
        const x = 8.964 * Math.sin(a);
        const d = site.d + (j - 1) * 2.027 + 0.384 * sin(a * 2 + j);
        const road = route.frame(d, x);
        // A nearby kart sends the birds fluttering above head height.
        // Query the current scene analytically so rewind and TT are identical.
        let fly = 0;
        for (const r of racers) {
          if (r.cut) continue;
          const near = 1 - smoothstep(Math.abs(delta(d - r.d)), 6, 31);
          const lateral = 1 - smoothstep(Math.abs(x - (r.x ?? 0)), 3.51, 7.12);
          fly = Math.max(fly, near * lateral * (4.955 + (r.height || 0)));
        }
        bird.root.visible = shade.visible = true;
        const y = 0.038 - 0.153 * smoothstep(Math.abs(x), 7.46, 8);
        bird.root.position.copy(road.pos);
        bird.root.position.y += y + fly;
        alignKart(bird.root, road, Math.atan2(Math.cos(a), -0.152));
        bird.animate(t, Math.abs(Math.cos(a)), Math.min(1, fly));
        shade.position.copy(road.pos);
        shade.position.y += y + 0.058;
        shade.quaternion.copy(bird.root.quaternion);
        shade.scale.set(0.664, 1, 0.856);
      }
    }
  }
  function dispose() {
    group.removeFromParent();
    dog.dispose();
    sign.dispose();
    patch.geometry.dispose();
    patch.material.dispose();
    for (const flock of flocks) flock[0].bird.dispose();
  }
  return { tick, zelda, dispose };
}

// A helmeted guinea has a round slate body, pearl spots, a blue bare
// neck and an ochre casque. Farm hens have russet saddle feathers and combs.
function makeBird(guinea) {
  const draw = rig(guinea ? "Helmeted guinea fowl" : "Farm hen");
  const { root, oval, rod, segment, dispose } = draw;
  const feathers = guinea ? 0x384158 : 0xf5e9c3;
  const wing = guinea ? 0x242d43 : 0xf5b257;
  const neck = guinea ? 0x5fb2de : 0xdd6422;
  const red = 0xdf2836;
  const feet = guinea ? 0x743e2b : 0xe38b17;
  oval(feathers, 0, 0, 0, 0.365, guinea ? 0.409 : 0.335, 0.526, 0.176, 0, 18);
  for (let k = -1; k <= 1; k++) {
    const up = guinea ? -0.049 : 0.258;
    oval(
      guinea ? ink : 0x883215,
      k * 0.087,
      up,
      -0.432,
      0.076,
      0.085,
      0.287,
      guinea ? -0.15 : 0.83,
      0,
      9,
    );
  }
  if (guinea) {
    for (let j = 0; j < 5; j++)
      for (let i = 0; i < 12; i++) {
        const a = (tau * (i + j * 0.38)) / 12,
          b = -0.62 + j * 0.45;
        const y = 0.412 * sin(b),
          z = 0.528 * cos(a) * cos(b);
        oval(
          ivory,
          0.366 * sin(a) * cos(b),
          y * cos(0.176) - z * sin(0.176),
          z * cos(0.176) + y * sin(0.176),
          0.022,
          0.022,
          0.022,
          0,
          0,
          6,
        );
      }
  }
  const body = segment(root, "Body");
  const cy = guinea ? 0.466 : 0.337;
  oval(
    neck,
    0,
    cy / 2,
    0.029,
    guinea ? 0.111 : 0.207,
    cy * 0.89,
    guinea ? 0.12 : 0.224,
    0.302,
    0,
    14,
  );
  oval(
    neck,
    0,
    cy,
    0.126,
    guinea ? 0.16 : 0.231,
    guinea ? 0.169 : 0.234,
    guinea ? 0.176 : 0.236,
    0,
    0,
    17,
  );
  if (guinea) {
    rod(0xad581f, [0, cy + 0.106, 0.101], [0, cy + 0.32, 0.032], 0.108, 0.033);
    oval(0xffbb4e, 0, cy + 0.304, 0.044, 0.041);
  } else {
    for (let k = -1; k <= 1; k++)
      oval(
        red,
        0,
        cy + 0.237 + 0.047 * cos(k * 1.59),
        0.127 + k * 0.11,
        0.06,
        0.132,
        0.09,
        -0.172,
      );
  }
  const eyeX = guinea ? 0.128 : 0.175;
  for (const s of sides) {
    oval(
      guinea ? 0xd8f3ff : ivory,
      s * eyeX,
      cy + 0.024,
      0.227,
      0.061,
      0.087,
      0.09,
    );
    oval(ink, s * (eyeX + 0.028), cy + 0.029, 0.251, 0.046, 0.066, 0.068);
    oval(0xffffff, s * (eyeX + 0.063), cy + 0.057, 0.277, 0.018);
    oval(
      red,
      s * (guinea ? 0.109 : 0.048),
      cy - 0.165,
      0.25,
      0.068,
      0.126,
      0.071,
      -0.414,
      s * 0.16,
    );
  }
  rod(gold, [0, cy - 0.032, 0.246], [0, cy - 0.082, 0.475], 0.107, 0.007);
  segment(body, "Head", 0, 0.069, 0.296);
  for (const s of sides) {
    oval(wing, 0, -0.146, -0.08, 0.111, 0.197, 0.335, 0.088, 0, 14);
    for (let j = 0; j < 4; j++)
      oval(
        guinea ? 0x4e556b : j % 2 ? 0xffefbd : 0xd38031,
        0,
        -0.29,
        -0.344 + j * 0.135,
        0.084,
        0.178,
        0.082,
        0.535,
        0,
        8,
      );
    if (guinea)
      for (let j = 0; j < 4; j++)
        for (let i = 0; i < 7; i++) {
          const z = (i - 3) * 0.074,
            y = (j - 1.5) * 0.072;
          const x =
            Math.sqrt(Math.max(0, 1 - (y / 0.197) ** 2 - (z / 0.335) ** 2)) *
            0.111;
          oval(
            ivory,
            s * x,
            -0.146 + y,
            -0.08 + z + (j % 2) * 0.019,
            0.02,
            0.024,
            0.024,
            0,
            0,
            6,
          );
        }
    segment(body, "Wing" + s, s * 0.314, 0.15, 0);
    rod(feet, [0, 0, 0], [0, -0.207, -0.038], 0.035, 0.029);
    rod(feet, [0, -0.207, -0.038], [0, -0.342, 0], 0.029, 0.023);
    for (const i of [-1, 0, 1])
      rod(
        feet,
        [0, -0.342, 0],
        [i * 0.081, -0.35, 0.147 - 0.033 * Math.abs(i)],
        0.026,
        0.011,
        6,
      );
    segment(root, "Foot" + s, s * 0.156, 0.376, 0);
  }
  function puppet(root) {
    const torso = root.getObjectByName("Body"),
      head = root.getObjectByName("Head");
    const joints = sides.map((s) => ({
      s,
      wing: root.getObjectByName("Wing" + s),
      foot: root.getObjectByName("Foot" + s),
    }));
    function animate(t, run, fly) {
      const stride = t * 26.7;
      torso.position.y =
        0.595 + 0.036 * cos(stride * 2) * run + fly * 0.035 * sin(t * 27);
      torso.rotation.x = 0.107 * run + 0.049 * sin(stride * 2);
      head.rotation.x = 0.164 * sin(stride * 2) + 0.69 * (1 - run) - 0.21 * fly;
      head.rotation.y = 0.24 * sin(t * 4.9);
      for (const { s, wing, foot } of joints) {
        wing.rotation.z =
          s *
          (0.12 +
            0.16 * run +
            (0.34 * run + fly * 1.147) * (1 + 0.77 * sin(t * 26.92)));
        foot.rotation.x = s * 0.764 * sin(stride) * run - 1.11 * fly;
        foot.position.y =
          0.371 -
          0.077 * run * Math.abs(sin(stride)) +
          0.146 * run * Math.max(0, s * cos(stride)) +
          0.12 * fly;
      }
    }
    return { root, animate, dispose, clone: () => puppet(root.clone()) };
  }
  return puppet(root);
}
