import * as T from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";
import { group } from "./model-parts.js";

const { sin, cos, PI } = Math;
const { smoothstep } = T.MathUtils;
const ink = 0x30182b, toast = 0x9b4720, white = 0xfffdf1, red = 0xed2739;
const teal = 0x00b8ad, shade = 0x006578, mint = 0x79ffe1;
const paint = new T.MeshPhongMaterial({ vertexColors: true, shininess: 16 });

// Alternate half-step rings around the two lobes. Each diamond shares its
// raised golden edges with its neighbours and has a darker recessed centre.
function shell(radii, height, sides, depth) {
  const positions = [], colors = [], indices = [];
  const crust = new T.Color(0xf3ac56), hollow = new T.Color(0xa84e20);
  const rows = radii.length - 1;
  function vertex(x, y, z, color) {
    positions.push(x, y, z);
    colors.push(color.r, color.g, color.b);
    return positions.length / 3 - 1;
  }
  for (const [i, radius] of radii.entries()) {
    const row = i === 1 ? .62 : i === rows-1 ? rows-.62 : i;
    for (let j = 0; j < sides; j++) {
      const angle = 2 * PI * (j + .5 * (i % 2)) / sides;
      vertex(radius * sin(angle), height * (row / rows - .5), depth * radius * cos(angle), crust);
    }
  }
  for (let i = 0; i < rows - 1; i++) {
    for (let j = 0; j < sides; j++) {
      const a = i * sides + j, right = j + i % 2;
      const rim = [a, (i+1)*sides + right%sides, a+2*sides, (i+1)*sides + (right+sides-1)%sides];
      const middle = [0, 1, 2].map(k => rim.reduce((sum, p) => sum + positions[3*p+k], 0) / 4);
      const start = positions.length / 3;
      for (const p of rim) {
        const at = k => positions[3*p+k] * .65 + middle[k] * .35;
        vertex(at(0) * .965, at(1), at(2) * .965, hollow);
      }
      for (let k = 0; k < 4; k++) {
        const n = (k+1)%4;
        indices.push(rim[k], rim[n], start+n, rim[k], start+n, start+k);
      }
      indices.push(start, start+1, start+2, start, start+2, start+3);
    }
  }
  const geo = new T.BufferGeometry();
  geo.setAttribute("position", new T.Float32BufferAttribute(positions, 3));
  geo.setAttribute("color", new T.Float32BufferAttribute(colors, 3));
  geo.setIndex(indices);
  geo.computeVertexNormals();
  return geo;
}

let peanut;
export function makePeanut() {
  const root = group();
  root.name = "Peanut";
  peanut ??= shell([0,.20,.245,.21,.16,.215,.26,.215,0], 1.15, 7, 1).rotateZ(-PI/2);
  root.add(new T.Mesh(peanut, paint));
  return root;
}

export function makeToasty() {
  const root = group();
  root.name = "Toasty";
  // Batch the coloured pieces once per moving joint.
  const pieces = [];
  function add(g, color, x, y, z, tilt = 0) {
    g.deleteAttribute("uv");
    g.rotateZ(tilt).translate(x, y, z);
    const tint = new T.Color(color);
    const rgb = new Float32Array(g.attributes.position.count * 3);
    for (let i = 0; i < rgb.length; i += 3) tint.toArray(rgb, i);
    g.setAttribute("color", new T.BufferAttribute(rgb, 3));
    pieces.push(g);
  }
  function oval(c, x, y, z, w, h = w, d = w, tilt = 0, n = 10) {
    add(new T.SphereGeometry(1, w < .16 ? 8 : n, w < .16 ? 5 : 6).scale(w, h, d), c, x, y, z, tilt);
  }
  function tube(c, x, y, z, top, bottom, h, depth = 1) {
    add(new T.CylinderGeometry(top, bottom, h, top > .4 ? 16 : 10).scale(1, 1, depth), c, x, y, z);
  }
  function joint(parent, name, x = 0, y = 0, z = 0) {
    const mesh = new T.Mesh(mergeGeometries(pieces), paint);
    for (const p of pieces) p.dispose();
    pieces.length = 0;
    mesh.name = name;
    mesh.position.set(x, y, z);
    parent.add(mesh);
    return mesh;
  }

  for (const s of [-1, 1]) {
    const x = .47*s, z = -.14*s;
    oval(toast, .41*s, .68, z, .135, .51, .14, .15*s);
    tube(white, x, .47, z, .156, .167, .29);
    tube(teal, x, .54, z, .16, .16, .064);
    oval(ink, x, .101, z+.11, .326, .101, .51);
    oval(white, x, .155, z+.11, .343, .108, .519);
    oval(red, x, .287, z+.086, .319, .203, .5);
    oval(white, x, .258, z+.428, .26, .14, .188);
    for (const k of [0, 1]) oval(white, x, .472-.035*k, z+.181+.094*k, .165, .031, .032);
  }
  joint(root, "Red sneakers");
  const hips = group(root, 0, 1.15, 0);
  const body = group(hips, 0, -1.15, 0);
  pieces.push(shell([0,.47,.64,.72,.71,.61,.525,.56,.68,.775,.79,.76,.65,.47,0],
    2.66, 12, .82).translate(0, 2.07, 0));
  tube(shade, 0, 3.014, 0, .568, .759, .255, .844);
  tube(teal, 0, 3.025, 0, .584, .772, .225, .844);
  tube(mint, 0, 3.066, 0, .627, .653, .034, .85);
  oval(teal, -.622, 2.99, -.19, .174, .147, .164);
  for (const s of [-1, 1]) {
    oval(ink, .27*s, 2.821, .586, .179, .046, .055, .12*s);
    oval(0xf87a48, .45*s, 2.267, .431, .124, .061, .055, .2*s);
  }
  joint(body, "Waffle shell");
  // Two loose ends flying out behind the knot.
  function ribbon(color, length, angle, z) {
    const edge = [[0,-.057],[.3,-.115],[length,-.069],[length-.13,.028],
      [length+.018,.164],[.32,.081],[0,.075]];
    const shape = new T.Shape(edge.map(([x, y]) => new T.Vector2(x, y)));
    const g = new T.ExtrudeGeometry(shape, { depth: .055, bevelEnabled: false });
    g.setIndex(Array.from({ length: g.attributes.position.count }, (_, i) => i));
    add(g, color, 0, 0, z, angle);
  }
  ribbon(shade, .67, -.62, .022);
  ribbon(teal, .85, .14, -.064);
  oval(mint, .405, .104, -.069, .266, .018, .015, .21);
  const tails = joint(body, "Headband tails", -.62, 2.99, -.2);

  for (const s of [-1, 1]) {
    oval(ink, .244*s, 0, -.02, .252, .326, .125, -.09*s, 14);
    oval(white, .244*s, 0, .004, .233, .304, .126, -.09*s, 14);
    oval(0x147477, .208*s, 0, .108, .141, .202, .055);
    oval(ink, .208*s, .018, .135, .118, .169, .055);
    oval(white, .208*s-.041, .096, .182, .046);
    oval(white, .208*s+.047, -.024, .187, .021);
  }
  const eyes = joint(body, "Eyes", 0, 2.493, .598);
  oval(ink, 0, 0, 0, .267, .199, .09, 0, 16);
  oval(white, 0, .082, .073, .199, .055, .03);
  oval(0xff536b, 0, -.094, .069, .146, .067, .035);
  const mouth = joint(body, "Shout", 0, 2.02, .465);

  function arm(side, name) {
    tube(toast, 0, -.28, 0, .116, .099, .56);
    oval(toast, 0, -.56, 0, .106);
    const upper = joint(body, name + " shoulder", side*.49, 1.95, 0);
    tube(toast, 0, -.2, 0, .10, .126, .4);
    tube(shade, 0, -.35, 0, .146, .17, .135);
    tube(teal, 0, -.363, 0, .158, .175, .097);
    oval(white, 0, -.443, 0, .208, .084, .2);
    oval(white, 0, -.627, 0, .232, .237, .202);
    oval(white, -side*.179, -.567, .103, .115, .153, .113, -side*.55);
    for (const k of [-1, 0, 1]) oval(white, k*.114, -.729, .046, .104, .14, .144);
    const lower = joint(body, name + " mitt");
    // Absolute segment angles keep the elbow ahead of the wrist on release.
    function swing(pitch, flare, wrist, spread) {
      upper.rotation.set(pitch, 0, side*flare, "XZY");
      lower.position.set(0, -.56, 0).applyQuaternion(upper.quaternion).add(upper.position);
      lower.rotation.set(wrist, 0, side*spread, "XZY");
    }
    return { lower, swing };
  }
  const throwing = arm(1, "Throwing"), lead = arm(-1, "Leading");
  const held = makePeanut();
  throwing.lower.add(held);
  held.position.set(0, -.84, 0);
  held.rotation.z = .29;

  function pose(t, age) {
    const a = Number.isFinite(age) ? age : Infinity;
    const load = smoothstep(a, -.85, -.28);
    const swing = smoothstep(a, -.22, .055);
    const extend = smoothstep(a, -.025, .22);
    const settle = smoothstep(a, .22, .78);
    const wind = load - swing, toss = swing - extend, follow = extend - settle;
    const call = smoothstep(a, -.82, -.62) * (1 - smoothstep(a, .04, .31));
    const sway = sin(4*t) * (1 - load + settle);
    hips.position.set(.12*wind - .13*follow, 1.15+.029*sway-.09*wind-.09*follow, 0);
    hips.rotation.set(-.13*wind+.2*follow, .45*wind-.55*follow, .032*sway-.06*wind+.15*follow, "YXZ");
    tails.rotation.set(.13*sin(t*8), PI-.29-.26*sin(t*6), -.17*sin(t*7)-.31*wind+.35*follow);
    const blink = smoothstep(Math.abs(sin(t*1.27+.63)), .012, .12);
    eyes.scale.y = (.085+.915*blink)*(1-.13*wind+.06*toss);
    mouth.scale.set(1-.23*call, .51+call*(.56+.13*sin(34*t)), 1);

    // The view samples the held peanut at age zero as the volley origin.
    // The elbow leads the swing, then the mitt sweeps across the chest.
    throwing.swing(.13+.075*sway+1.04*wind-2.51*toss-.98*follow,
      .61+.57*wind+.23*toss-.63*follow, -1.05-2.56*wind-.98*toss+.24*follow,
      .31+.05*wind-.45*toss-.82*follow);
    lead.swing(-.14-.075*sway-1.24*wind+.55*toss+.72*follow,
      .68-.33*wind+.42*toss, -1.02-.87*wind+.82*toss+1.17*follow, .32+.56*toss+.4*follow);
    held.visible = a >= -.85 && a < 0;
    held.scale.setScalar(held.visible ? .7*smoothstep(a, -.85, -.67) : .7);
  }
  pose(0, Infinity);
  return { root, pose };
}
