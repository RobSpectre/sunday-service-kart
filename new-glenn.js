import * as T from "three";
import { group, alloy, box, cyl } from "./models.js";
import { livery } from "./new-shepard.js";

// The desktop garage can pair any of the six drivers with this chassis.
// Wide tail strakes, a closed payload fairing and seven luminous bells
// distinguish the heavy rocket at speed, even in a split-screen viewport.
const white = 0xf4faff, blue = 0x114ccc, navy = 0x0d2240;
const titanium = 0x8fa9c6, copper = 0xf99832, dark = 0x0b1425;
const axis = .95;

function markings() {
  const canvas = document.createElement("canvas");
  const c = canvas.getContext("2d");
  if (!c?.createLinearGradient) return null;
  canvas.width = 2048;
  canvas.height = 1280;
  c.fillStyle = "#f7fbff";
  c.fillRect(0, 0, 2048, 1280);
  livery(c);
  for (const side of [-1, 1]) {
    c.save();
    c.translate(side === 1 ? 512 : 1536, 602);
    c.rotate(side * Math.PI / 2);
    c.fillStyle = "#0d2e67";
    c.textAlign = "center";
    c.font = "400 100px Bungee, sans-serif";
    c.fillText("NEW GLENN", -side*16, -206, 674);
    for (const end of [-1, 1]) {
      c.fillStyle = "#ed8b22";
      c.fillRect(end * 390 - 30 - side*16, -271, 60, 64);
    }
    c.restore();
  }
  const map = new T.CanvasTexture(canvas);
  map.colorSpace = T.SRGBColorSpace;
  map.wrapS = T.RepeatWrapping;
  map.anisotropy = 8;
  return map;
}

export function newGlenn() {
  const root = group();
  const seat = group(root, 0, 2.214, .08);
  seat.name = "seat";
  const paint = new Map();
  const light = new T.MeshBasicMaterial({ color: 0x9bfbff });
  const trim = new T.MeshBasicMaterial({ color: 0x29acf8 });
  function mesh(geometry, color, x = 0, y = axis, z = 0) {
    if (!paint.has(color)) {
      const alloy = color === titanium || color === copper;
      paint.set(color, color.isMaterial ? color : new T.MeshStandardMaterial({
        color, metalness: alloy ? .5 : .12, roughness: alloy ? .35 : .3,
      }));
    }
    const part = new T.Mesh(geometry, paint.get(color));
    part.position.set(x, y, z);
    root.add(part);
    return part;
  }
  const shell = (profile, n = 72) => new T.LatheGeometry(
    profile.map(([z, r]) => new T.Vector2(r, z)), n,
  ).rotateX(Math.PI / 2);
  const ring = (z, radius, tube, tint) =>
    mesh(new T.TorusGeometry(radius, tube, 8, 72), tint, 0, axis, z);

  const map = markings();
  mesh(shell([[-1.295, .693], [1.015, .693]]), map
    ? new T.MeshStandardMaterial({ map, roughness: .32 }) : white);
  // Circumferential interstage, dark seams and a continuous ogive.
  mesh(shell([[.937,.69],[.969,.704],[1.073,.704],[1.136,.737],[1.211,.737]]), navy);
  mesh(shell([[1.211,.737],[1.245,.756],[1.555,.756],[1.715,.744],
    [1.875,.716],[2.015,.673],[2.195,.592],[2.37,.479],[2.494,.362],
    [2.58,.253],[2.634,.149],[2.657,.061],[2.66,0]]), white);
  mesh(shell([[1.262,.758],[1.49,.758]]), blue);
  ring(1.09,.72,.016,titanium);
  ring(1.23,.747,.019,copper);
  ring(1.553,.756,.009,navy);
  ring(2.37,.479,.009,titanium);
  // Split line on the fairing and the pair of blue identification rings.
  mesh(shell([[2.194,.599],[2.219,.583]]),blue);
  mesh(shell([[2.259,.56],[2.32,.518]]),blue);
  for(const side of [-1,1]) {
    const seam = new T.CatmullRomCurve3([
      [1.553,.757],[1.715,.746],[1.875,.717],[2.015,.674],
      [2.195,.594],[2.37,.48],[2.494,.364],
    ].map(([z,r])=>new T.Vector3(0,side*r,z)));
    mesh(new T.TubeGeometry(seam,24,.008,6), titanium);
  }
  mesh(shell([[2.49,.376],[2.586,.259],[2.64,.151],[2.665,.068],[2.668,0]]), navy);

  // Six folded, ribbed landing-gear covers sit around the aft module.
  mesh(shell([[-2.12,0],[-2.12,.70],[-2.06,.756],[-1.57,.764],
    [-1.467,.759],[-1.27,.694]]), blue);
  mesh(shell([[-2.158,0],[-2.158,.679],[-2.085,.74],[-1.98,.763]]), navy);
  ring(-1.272,.696,.015,titanium);
  ring(-1.519,.764,.025,white);
  ring(-1.615,.765,.012,copper);
  ring(-2.107,.726,.015,titanium);
  for (let k = 0; k < 6; k++) {
    const cover = group(root,0,axis);
    cover.rotation.z = k * Math.PI / 3;
    box(cover, navy, 0,.762,-1.807,.25,.097,.536,.041);
    box(cover, white, 0,.812,-1.81,.171,.025,.412,.01);
    for (const s of [-1,1])
      box(cover,titanium,s*.107,.784,-1.792,.017,.045,.415);
  }

  // A single shared set of bell meshes keeps the seven-engine cluster small
  // in the exported archive. The centre one projects slightly farther aft.
  const bell = shell([[-.308,.202],[-.274,.204],[-.173,.166],[-.089,.135],[0,.16]],32);
  const liner = shell([[-.061,0],[-.064,.081],[-.159,.131],[-.308,.179],[-.308,.202]],32);
  const rim = new T.TorusGeometry(.192,.014,6,32);
  const halo = new T.TorusGeometry(.126,.017,6,32);
  const core = new T.CircleGeometry(.105,32).rotateY(Math.PI);
  for (let k = 0; k <= 6; k++) {
    const a = k * Math.PI / 3, r = k ? .442 : 0;
    const x = r * Math.sin(a), y = axis + r * Math.cos(a);
    const z = k ? -2.149 : -2.209;
    mesh(bell,titanium,x,y,z);
    mesh(liner,dark,x,y,z);
    mesh(rim,copper,x,y,z-.309);
    mesh(halo,trim,x,y,z-.193);
    mesh(core,light,x,y,z-.163);
  }

  // A low swept wing per side is mirrored over each rear wheel, with
  // short, canted fins at the forward raceway. All clear the steering arc.
  function blade(tint, points, thickness, tilt, y) {
    const path = new T.Shape(points.map(([x,z]) => new T.Vector2(x,z)));
    const geo = new T.ExtrudeGeometry(path, {
      depth: thickness, bevelSize: .01, bevelThickness: .008, bevelSegments: 2,
    }).translate(0,0,-thickness/2).rotateX(Math.PI/2).rotateZ(tilt);
    const starboard = mesh(geo,tint,0,y);
    const port = starboard.clone();
    port.scale.x = -1;
    root.add(port);
  }
  blade(white, [[.48,-.39],[1.28,-1.52],[1.31,-2.018],[.508,-2.018]], .104,0,1.251);
  blade(blue, [[.722,-.769],[1.243,-1.548],[1.256,-1.892],[.722,-1.892]], .115,0,1.252);
  blade(navy, [[.523,-1.89],[1.303,-1.89],[1.303,-2.031],[.523,-2.031]], .119,0,1.251);
  blade(blue, [[1.255,-1.535],[1.255,-2.028],[1.291,-2.11],[1.291,-1.694]], .264,0,1.333);
  blade(blue, [[.605,1.246],[1.041,.844],[1.02,.681],[.619,.718]], .075,.623,axis);
  blade(navy, [[.643,1.102],[.994,1.02],[.996,.91],[.657,.901]], .068,-.252,axis);
  for (const s of [-1,1]) {
    box(root, navy,s*.837,1.251,-2.02,.38,.126,.035,.015);
    box(root, copper,s*1.274,1.467,-1.873,.06,.023,.37,.009);
    box(root, titanium,s*.718,axis,1.379,.076,.138,.215,.034);
    box(root, white,s*.762,axis,1.371,.035,.084,.17,.014).material = light;
    alloy(root,6,s*.957,-1.54,.437);
    alloy(root,6,s*.926,1.385,.361);
  }
  for (const [z,y] of [[-1.54,.437],[1.385,.361]]) {
    cyl(root,navy,0,y,z,.103,1.968,"x");
    for(const s of [-1,1]) cyl(root,titanium,s*.719,y,z,.137,.107,"x");
  }
  const hub = new T.TorusGeometry(.384,.058,8,40);
  mesh(hub, navy, 0, seat.position.y-.558, .72).rotation.x = -.73;
  return root;
}
