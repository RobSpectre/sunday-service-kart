import * as T from "three";
import { raceLaps } from "./race-finish.js";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";
import { labCoat } from "./lab-coat.js";
import { alignKart } from "./dynamics.js";

const tau = Math.PI * 2,
  { sin, cos } = Math;
const { smoothstep } = T.MathUtils;
const sides = [-1, 1];
const { fur, cream } = labCoat;
const cocoa = 0x512112,
  ink = 0x211424,
  ivory = 0xfff8df,
  gold = 0xffbd25;
const strideHz = 2.48,
  stance = 0.283,
  reach = 0.614;
export const dogSpeed = (2 * reach * strideHz) / stance;
export const zeldaStride = strideHz;
// A Labrador stands about hip high beside a driver, and Ada comes to the
// thigh. Stride length follows the size, so shorter legs step quicker.
export const zeldaSize = 0.66;

// Each rigid part is a single multicolour draw. Animal skins and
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
  return { root, oval, rod, curve, segment, dispose };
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

// Ada has a compact frame and a shorter muzzle than the Labrador. Her
// markings, swept ears and curled plume are part of the animated meshes.
export const adaSize = 0.54;
export function makeAda() {
  const draw = rig("Ada");
  const { root, oval, rod, curve, segment } = draw;
  const charcoal=0x393743, slate=0x575467, silver=0xb6b1b5, cream=0xfffaf1;
  oval(charcoal,0,.02,-.06,.424,.407,.934,.05,0,22);
  oval(slate,0,.03,-.55,.426,.397,.47);
  oval(cream,0,.014,.52,.445,.507,.519,0,0,22);
  oval(cream,0,.29,.728,.39,.56,.386,.42);
  // Shaggy bib and a dark saddle that stops at the white ruff.
  for (const s of sides) {
    oval(charcoal,.265*s,.052,.029,.18,.35,.517);
    for(let i=0;i<5;i++)
      oval(i%2?0xeee7de:cream,s*(.08+i*.062),-.118,.928-i*.037,.081,.313-i*.016,.124,-.32,s*.20);
  }
  const body=segment(root,"White ruff");
  rod(ink,[0,.13,.655],[0,.291,.763],.452,.453,24);
  for(const s of sides) for (const a of [.63,1.27])
    oval(0xcac5bf,s*sin(a)*.458,.21-cos(a)*.254,.71+cos(a)*.38,.038);
  curve(silver,[[0,.01,1.11],[0,-.131,1.154],[0,-.187,1.154]],.02);
  oval(0x23beaf,0,-.316,1.133,.176,.116,.034);
  rod(0xffbca9,[-.135,-.226,1.188],[.135,-.226,1.188],.078);
  for(const s of sides) for(const y of [-.283,-.17]) oval(0xffc7ae,s*.153,y,1.183,.073,.065,.063);
  segment(body,"Pink bone tag");

  oval(slate,0,.052,0,.601,.566,.543,0,0,24);
  oval(cream,0,.242,.316,.165,.406,.221,-.44);
  oval(cream,0,.46,.039,.185,.174,.426);
  for(const s of sides) {
    oval(charcoal,s*.316,.081,.29,.287,.301,.235);
    oval(silver,s*.282,.346,.389,.241,.067,.086,0,s*.16);
    oval(0xefe8df,s*.222,.377,.395,.162,.048,.074,0,s*.25);
    for(let j=0;j<4;j++) {
      oval(j%2?silver:cream,s*(.285+.063*j),-.153,.386-.072*j,.146,.29-.019*j,.18,-.21,s*.39);
      oval(cream,s*(.038+.038*j),.572-j*.012,.145,.055,.157,.107,-.44,s*(.29+j*.15));
    }
  }
  oval(cream,0,-.289,.357,.375,.22,.287);
  // Ada's chin sits in front of her whiskers. Her left canine peeks
  // up from that lip (positive X, on the right when we face her).
  oval(cream,0,-.348,.548,.283,.135,.217);
  oval(silver,0,-.304,.643,.23,.084,.137);
  oval(ink,0,-.237,.609,.269,.078,.164);
  curve(0x39333e,[[-.205,-.256,.705],[0,-.288,.773],[.205,-.256,.705]],.026);
  rod(ivory,[.131,-.279,.751],[.16,-.204,.777],.038,.01,12);
  oval(ivory,.16,-.204,.777,.01);
  for(const s of sides) {
    oval(0xe8ded4,s*.137,-.07,.539,.226,.181,.192);
    for(let j=0;j<4;j++)
      oval(j%2?cream:0xd6cbc0,s*(.116+.057*j),-.145-j*.018,.649-j*.028,.077,.139,.064,-.13,s*.64);
    for(let j=0;j<3;j++)oval(slate,s*(.13+j*.051),-.086-j*.019,.736-j*.017,.016);
  }
  oval(0x211f2b,0,.026,.725,.192,.123,.107,0,0,20);
  oval(0x918b9a,.044,.084,.81,.053,.019,.015);
  const head=segment(body,"Ada face",0,.625,.879);
  const ears=[];
  for(const s of sides) {
    oval(charcoal,s*.083,-.085,0,.187,.214,.246,0,s*.48);
    for(let j=0;j<5;j++)
      oval(j===1?0x706672:charcoal,s*(.142+j*.027),-.217,-.131+j*.063,.106,.344-j*.014,.111,-.28,s*.22);
    ears.push(segment(head,"Floppy ear",s*.443,.385,-.018));
  }
  for(const s of sides) {
    oval(ink,s*.267,0,0,.154,.173,.107);
    oval(0x694839,s*.263,.009,.063,.134,.149,.083);
    oval(0x171220,s*.251,.025,.095,.114,.126,.077);
    oval(0xffffff,s*.239+.031,.086,.163,.044);
    oval(cream,s*.218-.035,-.034,.165,.018);
  }
  const eyes=segment(head,"Eyes",0,.127,.457);
  curve(slate,[[0,0,0],[0,.25,-.283],[0,.477,-.287]],.151);
  const tail=segment(body,"Tail",0,.13,-.838);
  curve(cream,[[0,0,0],[0,.162,-.046],[0,.366,.167],[0,.296,.535]],.16);
  oval(cream,0,.31,.451,.191,.17,.233,.55);
  for(let i=-3;i<=3;i++) {
    const x=.055*i;
    const end=[x,.112+.014*i*i,.658-.017*i*i];
    curve(i%2?cream:0xe7e3df,[[x,.01,0],[x,.285,0],[x,.425,.286],end],.067);
    oval(i%2?cream:0xe7e3df,...end,.068,.133,.069,-.37);
    rod(i%2?cream:0xe7e3df,end,[x*1.1,end[1]-.178,end[2]+.126],.067,.014);
  }
  const tip=segment(tail,"Plume",0,.477,-.287);
  return dogStride(draw,{body,head,ears,eyes,tail,tip},true);
}

export function makeZelda() {
  const draw = rig("Zelda");
  const { root, oval, rod, curve, segment } = draw;
  // Deep chest, tucked waist and strong retriever hindquarters.
  oval(fur, 0, 0, 0.09, 0.412, 0.413, 0.921, 0.083, 0, 24);
  oval(fur, 0, -0.025, 0.469, 0.446, 0.515, 0.523, 0, 0, 20);
  oval(fur, 0, 0.009, -0.543, 0.412, 0.397, 0.439, 0, 0, 20);
  oval(fur, 0, 0.255, 0.694, 0.361, 0.596, 0.35, 0.51, 0, 20);
  oval(cream, 0, -0.077, 0.803, 0.272, 0.343, 0.201, -0.17, 0, 16);
  const body = segment(root, "Chest");
  // Collar slopes toward the sternum. Keep just the brass studs.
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
  segment(body, "Teal collar");
  // Rounded cranium, wide cheeks, soft muzzle, mouth and raised nose.
  oval(fur, 0, 0.05, 0, 0.551, 0.507, 0.506, 0, 0, 26);
  oval(0xeaa84c, 0, -0.113, 0.187, 0.494, 0.344, 0.391, 0, 0, 24);
  oval(ink, 0, -0.241, 0.417, 0.315, 0.19, 0.282, -0.193, 0, 20);
  oval(0xeaa84c, 0, -0.358, 0.412, 0.279, 0.122, 0.249, 0, 0, 20);
  oval(0xffd586, 0, 0.026, 0.417, 0.26, 0.235, 0.264, 0, 0, 20);
  for (const s of sides) {
    oval(cream, s * 0.147, -0.092, 0.531, 0.239, 0.173, 0.205, 0, 0, 20);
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
      cream,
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
      labCoat.ears,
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
      0xbb702c,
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
      0xe9a34a,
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
  return dogStride(draw,{body,head,ears,eyes,tongue,tail,tip},false);
}

// The two coats use the same planted-paw solver, blink and ear joints.
function dogStride(draw,{body,head,ears,eyes,tongue,tail,tip},ada) {
  const {root,oval,rod,segment,dispose}=draw;
  const socks=ada?0xfffaf1:0xfad183;
  const legs = [];
  for (const front of [true, false])
    for (const side of sides) {
      const word =
        (front ? "Front " : "Hind ") + (side === 1 ? "left " : "right ");
      const thigh=ada?(front?socks:0x484450):fur;
      const width = front ? 0.17 : 0.205;
      oval(thigh, 0, -0.232, 0, width, 0.697, width * 1.17, 0, 0, 16);
      rod(thigh, [0, -0.353, 0], [0, -1, 0], width * 0.869, 0.113);
      oval(thigh, 0, -1, 0, 0.114, 0.19, 0.114);
      const upper = segment(root, word + "upper leg");
      rod(socks, [0, 0, 0], [0, -1, 0], 0.112, 0.083);
      oval(socks, 0, -0.944, 0, 0.085, 0.171, 0.085);
      const lower = segment(root, word + "lower leg");
      let hock;
      if (!front) {
        rod(socks, [0, 0, 0], [0, -1, 0], 0.086, 0.079);
        hock = segment(root, word + "hock");
      }
      oval(ada?socks:cream, 0, 0, 0.047, 0.141, 0.121, 0.193);
      for (const x of [-1, 0, 1]) {
        oval(ada?0xe0dcd7:0xffedbc, x * 0.084, -0.034, 0.158, 0.062, 0.076, 0.089);
        oval(ada?ink:cocoa, x * 0.084, -0.058, 0.228, 0.024, 0.024, 0.034, 0, 0, 7);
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
    if (tongue) {
      tongue.rotation.x = 0.013 + 0.197 * sin(gait + 0.41);
      tongue.rotation.z = 0.15 * sin(gait * 0.5);
    }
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

export function sharonAnimals(
  scene,
  route,
  viewer,
  racers = [viewer],
  viewers = [viewer],
  farm = true,
  course = -1,
) {
  const delta = (d) => route.wrap(d + route.length / 2) - route.length / 2;
  const group = new T.Group();
  group.name = "Traffas farm animals";
  scene.add(group);
  const dog = makeZelda();
  dog.root.scale.setScalar(zeldaSize);
  const patch = softShadow();
  group.add(dog.root, patch);
  const ada = [3,9,10,11,14].includes(course) ? makeAda() : null;
  const adaShade = ada && patch.clone();
  if (ada) {
    ada.root.scale.setScalar(adaSize);
    ada.root.visible = adaShade.visible = false;
    group.add(ada.root, adaShade);
  }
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
  dog.root.visible = patch.visible = false;
  function zelda(time, observer) {
    // Only the final approach counts. The grid is also beside the finish,
    // so test unwrapped progress before sampling the road.
    const left = route.length - observer.d;
    dog.root.visible = patch.visible = observer.lap === raceLaps && !observer.cut && left >= 0 && left <= 125;
    if (ada) {
      // Ada greets each grid just past the starting arch in New York.
      ada.root.visible = adaShade.visible = !observer.cut && Math.abs(observer.d - 10) < 110;
      if (ada.root.visible) runLoop(ada, adaShade, time*.52, adaSize, 10);
    }
    if (dog.root.visible) runLoop(dog, patch, time*.6, zeldaSize, route.length-12);
  }

  function runLoop(pup, shadow, run, size, center) {

    // One oval on the shoulder just short of the arch. Only the race clock
    // sets her position and stride, even when split cameras swap order.
    const radius = 1.2, half = 10 + Math.PI * radius;
    const travel = T.MathUtils.euclideanModulo(run * dogSpeed, 2 * half);
    const side = travel < half ? 1 : -1;
    const leg = travel % half;
    const turn = Math.max(0, leg - 10) / radius;
    const d = center + side * (5 - Math.min(10, leg) - radius * sin(turn));
    let x = 7.8 - side * radius * cos(turn);
    for (const r of racers) {
      if (r.cut || (r.x ?? 0) < 4 || r.x > 12) continue;
      const near = 1 - smoothstep(Math.abs(delta(d - r.d)), 6, 24);
      x += near * Math.max(0, r.x + 2.53 - x);
    }
    const ground = route.frame(d, x);
    const leap = 1.981 * sin(Math.PI * smoothstep(x, 9.03, 10.89));
    pup.root.position.copy(ground.pos);
    pup.root.position.y += leap;
    alignKart(pup.root, ground, (side === 1 ? Math.PI : 0) - turn);
    pup.animate(run / size);
    shadow.position.copy(ground.pos);
    shadow.position.y += 0.069;
    shadow.quaternion.copy(pup.root.quaternion);
    shadow.scale.set(.96*size, 1, 1.71*size);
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
    ada?.dispose();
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
