import * as T from "three";

const {sin, cos, atan2, PI} = Math;
const clamp = n => Math.max(0, Math.min(1, n));
const paint = new T.MeshStandardMaterial({ vertexColors: true, roughness: .52 });

// Keep strand highlights and ambient occlusion in mesh colours. They batch
// together in the Unity archive, including when two locks have different hues.
function sculpt(geometry, color, sample) {
  const {position: p} = geometry.attributes;
  const tint = new T.BufferAttribute(new Float32Array(p.count * 3), 3);
  const base = new T.Color(color);
  const point = new T.Vector3();
  for (let j = 0; j < p.count; j++) {
    point.fromBufferAttribute(p, j);
    const tone = sample(point);
    p.setXYZ(j, point.x, point.y, point.z);
    tint.setXYZ(j, base.r * tone, base.g * tone, base.b * tone);
  }
  geometry.setAttribute("color", tint);
  geometry.computeVertexNormals();
  return new T.Mesh(geometry, paint);
}

export function coiffure(head, id, color) {
  const buns = id === 3 || id === 5;
  // On the shorter cuts the creases descend from the crown. The longer
  // styles sweep from a centre part toward each bun instead.
  const scalp = sculpt(new T.SphereGeometry(1, 112, 40), color, p => {
    const {x,y,z} = p;
    const angle = atan2(x,-z);
    const crown = Math.acos(y);
    const lift = Math.hypot(x,z) * clamp(.74 - 1.53*z);
    const phase = buns
      ? 11 * atan2(.74*y-.67*Math.abs(x), -z) + 2*Math.abs(x)
      : [17,15,18,0,13][id]*angle + 3.1*crown + .8*sin(6*angle+crown*4);
    const flow = lift * (buns ? clamp(Math.abs(x)*10)*clamp(-z*6) : 1);
    const groove = (.5 + .5*cos(phase))**3;
    const bevel = flow * (id === 5 ? .068 : .045);
    p.multiplyScalar(1 + bevel*(.59 - groove));
    if (!buns) p.y -= .072 * lift * clamp(-y*2) * (1-groove);
    const shine = .5+.5*cos(phase*2-.31);
    return .85 + flow*(.34 + .37*sin(phase) + .29*shine - .89*groove) + .22*y;
  });
  scalp.position.set(0, .115, -.18);
  scalp.scale.set(.79, .715, .68);
  head.add(scalp);
}

// Taper and sweep the whole strand while curving its smaller ridges.
export function lock(head, color, x, y, z, w, h, d, angle, sweep) {
  const mesh = sculpt(new T.SphereGeometry(1, w < .18 ? 24 : 36, 16), color, p => {
    const t = p.y;
    const f = 5 * atan2(p.x,p.z) + 1.4*t + sweep*2;
    const cut = (.5+.5*cos(f))**3;
    const k = (1-.49*t) * (1 + .055*(.5-cut));
    p.x = p.x*k + sweep*t*t;
    p.z *= k;
    return 1.23 + .46*sin(f) - .7*cut + .18*t;
  });
  mesh.position.set(x,y,z);
  mesh.scale.set(w,h,d);
  mesh.rotation.z = angle;
  head.add(mesh);
  return mesh;
}

export function bun(head, id, color, sign) {
  const coil = sculpt(new T.SphereGeometry(1,64,34), color, p => {
    const phase = (id === 3 ? 5 : 6) * atan2(p.z,p.x) + (id === 3 ? 6 : 10)*Math.acos(p.y);
    const lift = Math.hypot(p.x,p.z);
    const groove = (.5 + .5*cos(phase))**3;
    p.multiplyScalar(1 - .122*lift*groove);
    return 1.23 + lift*(.49*sin(phase) - .84*groove);
  });
  coil.geometry.rotateX(PI/2);
  coil.position.set(...(id === 3 ? [sign*.699,.746,-.12] : [sign*.691,.704,-.32]));
  // Rotate the sculpted bun, never reflect its winding in the browser rig.
  coil.rotation.y = sign*.28;
  coil.scale.setScalar(id === 3 ? .322 : .384);
  head.add(coil);
}

export function band(parent, color, height, radius, depth) {
  const profile = [
    [-.49,.918],[-.49,.983],[-.4,.999],[-.28,1],[.28,1],[.4,.999],[.49,.983],[.49,.918],[-.49,.918]
  ].map(([y,r]) => new T.Vector2(r*radius,y*height));
  const strap = new T.Mesh(new T.LatheGeometry(profile,80),
    new T.MeshStandardMaterial({color,roughness:.72}));
  strap.scale.z = depth/radius;
  parent.add(strap);
}

export function visor(parent) {
  const lens = new T.Mesh(new T.SphereGeometry(1,40,26), paint);
  const p = lens.geometry.attributes.position;
  const c = new T.BufferAttribute(new Float32Array(p.count * 3), 3);
  const blue = new T.Color(0x1a267a), cyan = new T.Color(0x00d5ff);
  const tint = new T.Color();
  for (let j = 0; j < p.count; j++) {
    const x = p.getX(j);
    const y = p.getY(j) + x*.165 - x*x*.22;
    const q = clamp(.5-y*.73);
    tint.lerpColors(blue,cyan,q).multiplyScalar(y<-.31 ? .16-.45*y : 1);
    const shine = .88*Math.exp(-(((y+.24)/.074)**2));
    c.setXYZ(j,tint.r + .35*shine,tint.g + shine,tint.b + shine);
  }
  lens.geometry.setAttribute("color",c);
  lens.position.set(0,.006,.078);
  lens.scale.set(.25,.157,.127);
  parent.add(lens);
}

const team = [0x174369, 0x20233f, 0x141a38, 0x5c467a, 0x243d71, 0x075975];
const stripe = [0xffd74d, 0xffd05d, 0x81e8ff, 0xd5bcff, 0xffec84, 0xe9fffd];

// Suit measurements in the neutral rig. The desktop game applies the
// driver's overall height and width separately, including after a swap.
export const frames = [
  { shoulders:1.25, waist:.89,  depth:.98,  sleeve:1.15, leg:1.01, head:.86 }, // Traffas, broad
  { shoulders:.91,  waist:.72,  depth:.81,  sleeve:.78,  leg:.79,  head:.88 }, // Keegan, lean
  { shoulders:1.14, waist:1.29, depth:1.19, sleeve:1.24, leg:1.22, head:.91 }, // Rob, heavy
  { shoulders:.98,  waist:.84,  depth:.88,  sleeve:.87,  leg:.91,  head:.95 }, // Jess, light
  { shoulders:1.16, waist:1.12, depth:1.07, sleeve:1.12, leg:1.16, head:.95 }, // Brock, stocky
  { shoulders:.81,  waist:.71,  depth:.77,  sleeve:.74,  leg:.75,  head:.86 }, // Curly, feather
  { shoulders:.99,  waist:.85,  depth:.89,  sleeve:.86,  leg:.89,  head:.94 }, // Callan
  { shoulders:.95,  waist:.84,  depth:.89,  sleeve:.86,  leg:.87,  head:.95 }, // Gavin
  { shoulders:.88,  waist:.79,  depth:.84,  sleeve:.80,  leg:.82,  head:.98 }, // Brian
  { shoulders:1.02, waist:.91,  depth:.96,  sleeve:.91,  leg:.93,  head:.93 }, // Nolan
  { shoulders:.86,  waist:.86,  depth:.88,  sleeve:.84,  leg:.84,  head:.98 }, // Ada
  { shoulders:.98,  waist:.94,  depth:.96,  sleeve:.92,  leg:.92,  head:1 },   // Zelda
];

function jacketWidth(id,y) {
  const { shoulders, waist }=frames[id];
  const t=clamp((-y-.53)/.48);
  const cut=shoulders+(waist-shoulders)*t*t*(3-2*t);
  if(id===2)return cut+.155*sin(t*PI); // Rounded midsection above the belt.
  if(id===3)return cut-.095*sin(t*PI); // Tailored side panels.
  return cut;
}

const jackets = new Map();
const hex = color => "#" + color.toString(16).padStart(6, "0");

function embroidery(id, color) {
  if (jackets.has(id)) return jackets.get(id);
  const canvas = document.createElement("canvas");
  const c = canvas.getContext("2d");
  if (!c.createLinearGradient) return paint;
  canvas.width = 1024;
  canvas.height = 256;
  const base = hex(color), dark = hex(team[id]), accent = hex(stripe[id]);
  c.fillStyle = base;
  c.fillRect(0,0,1024,256);
  c.fillStyle = dark;
  c.fillRect(0,0,1024,85);
  c.fillRect(0,195,1024,61);
  c.fillStyle = accent;
  c.fillRect(0,198,1024,7);
  // Draw across both halves of the front seam. Curly wears a white yoke.
  for (const side of [1,-1]) {
    c.save();
    if (side < 0) c.translate(1024,0);
    c.scale(side,1);
    for (const [offset,tint] of [[12,accent],[0,id === 5 ? "#fafdff" : dark]]) {
      c.fillStyle = tint;
      c.translate(0,offset);
      c.fill(new Path2D("M0 104 L132 65 L280 65 L430 95 L398 27 H0Z"));
      c.translate(0,-offset);
      c.fillRect(198,71,91,124);
    }
    c.setLineDash([4,3]);
    c.strokeStyle = "#ffffff8a";
    c.lineWidth = 2;
    c.stroke(new Path2D("M0 124 L171 79 L190 198 M321 78 L324 195 M0 189 H290"));
    for (let j=0;j<4;j++) {
      for (let k=0;k<2;k++) {
        c.fillStyle = (j+k)%2 ? dark : "#ffffff";
        c.fillRect(94 + j*10,141 + k*10,10,10);
      }
    }
    c.restore();
  }
  c.textAlign = "center";
  c.lineJoin = "round";
  c.font = "italic 400 122px Bungee, sans-serif";
  c.lineWidth = 15;
  c.strokeStyle = dark;
  c.strokeText("0" + (id+1),512,177,208);
  c.fillStyle = "#ffffff";
  c.fillText("0" + (id+1),512,177,208);
  const map = new T.CanvasTexture(canvas);
  map.colorSpace = T.SRGBColorSpace;
  map.anisotropy = 4;
  const material = new T.MeshStandardMaterial({map, vertexColors:true, roughness:.72});
  jackets.set(id,material);
  return material;
}

export function raceSuit(parent, id, color) {
  // Sculpt a fitted jacket, with a rolled hem, reinforced shoulders and
  // fabric gathered into the belt. The cuffs and zipper pivot with the body.
  const profile = [
    [.001,-1.146],[.28,-1.143],[.414,-1.11],[.498,-1.043],
    [.513,-1.003],[.512,-.988],[.51,-.97],[.506,-.96],[.506,-.927],
    [.535,-.918],[.55,-.901],[.556,-.85],[.552,-.816],[.556,-.797],
    [.561,-.753],[.557,-.682],[.533,-.592],[.505,-.526],[.47,-.48],
    [.413,-.424],[.387,-.407],[.365,-.401],[.361,-.355],[.34,-.336],[.001,-.333]
  ];
  const geo = new T.LatheGeometry(profile.map(v=>new T.Vector2(...v)),64);
  const jacket = sculpt(geo, 0xffffff, p => {
    const a = atan2(p.x,p.z);
    const fold = sin(a*12+.5*sin(p.y*17));
    const k = Math.exp(-(((p.y+.89)/.085)**2));
    p.x *= jacketWidth(id,p.y)*(1+.02*k*fold);
    p.z *= .79+.012*k*fold;
    return (.94 + .06*k*fold) * (.62 + .38*clamp((-p.y-.46)/.17)) *
      (.76 + .24*clamp((p.y+1.04)/.1));
  });
  const {position,uv} = geo.attributes;
  for (let j=0;j<position.count;j++)
    uv.setY(j,(position.getY(j)+1.146)/.813);
  jacket.material = embroidery(id,color);
  parent.add(jacket);
  return { welt: stripe[id], panel: team[id], chest:jacketWidth(id,-.77) };
}
