import * as T from "three";
import { vehicle, driver, group, ball, cyl, box, colors } from "../models.js";

// models.js places a character, two arms and a wheel in the car. Keep the
// steering wheel, but replace the entire occupant with a single socket.
export function chassis(id) {
  const root = vehicle(id);
  const occupant = root.getObjectByName("head")?.parent;
  const arms = root.children.filter(o => o.name === "arm");
  if (occupant?.parent !== root || arms.length !== 2)
    throw Error("No separable occupant for vehicle " + id);
  root.remove(occupant, ...arms);
  const seat = group(root);
  seat.name = "seat";
  seat.position.copy(occupant.position);
  cockpit(root, seat.position, id);
  if (root.getObjectByName("arm") || root.getObjectByName("head"))
    throw Error("Duplicate occupant for vehicle " + id);
  return root;
}

const ink = 0x182037;
const cream = 0xfff8e8;
const trim = 0xffbb28;

// The empty garage preview exposes the upholstery, steering boss and dash.
// Keep these fixed to the chassis when the driver gets out.
function cockpit(root, socket, id) {
  const accent = [0xf43a29, 0x35c8bc, 0xb4c0ca, 0xff77c2, 0x5293f1, 0xbf76ff][id];
  const cloth = 0x32405a;
  const bed = [1.69, 1.21, 1.095, 1.095, 1.53, 1.14][id];
  const tub = group(root, 0, bed, socket.z);
  const width = id === 4 ? .84 : 1.13;
  box(tub, ink, 0, .028, 0, width, .11, .92, .052);
  box(tub, cloth, 0, .083, 0, width * .75, .076, .75, .036);
  const back = group(tub, 0, .252, -.361);
  back.rotation.x = -.145;
  box(back, ink, 0, 0, 0, width, .53, .19, .089);
  box(back, cloth, 0, -.01, .056, width * .73, .43, .139, .064);
  for (const s of [-1, 1]) {
    box(tub, ink, s * width * .435, .095, .055, .15, .167, .864, .072);
    box(back, accent, s * width * .334, 0, .129, .062, .398, .025, .012);
    box(back, 0x121729, s * width * .148, .123, .133, .181, .082, .018, .008);
    box(tub, accent, s * width * .433, .173, .108, .047, .029, .524, .012);
  }
  const hub = group(root, 0, socket.y - .7, id === 0 ? 1.02 : .72);
  hub.rotation.x = id === 0 ? -.39 : -.73;
  cyl(hub, ink, 0, 0, 0, .123, .166, "z");
  for (const a of [-1.21, 0, 1.21]) {
    const spoke = group(hub);
    spoke.rotation.z = a;
    box(spoke, ink, 0, .208, 0, .075, .401, .064, .029);
  }
  cyl(hub, accent, 0, 0, .089, .091, .027, "z");
}

// Bind pose faces local +Z. The runtime folds arms at the elbow for running,
// and hides both leg chains when the same model sits in any vehicle.
export function character(id) {
  const root = driver(id);
  const top = id === 5 ? 0x099baf : colors[id];
  const pants = [0x315580, 0x18213e, 0x222234, 0x472469, 0x224270, 0x087e91][id];
  const sneaker = [0xb65726, 0xdb2135, 0x146cef, 0xe6238c, 0xe0631c, 0xeafbf7][id];
  const stripe = id === 5 ? top : cream;
  const joint = (name, x, y, z = 0) => {
    const node = group(root, x, y, z);
    node.name = name;
    return node;
  };
  for (const s of [-1, 1]) {
    const arm = joint("arm", s * 0.471, -0.56);
    ball(arm, top, 0, 0, 0.186, 0.176, 0.171, 0.268);
    cyl(arm, top, 0, 0, 0.292, 0.17, 0.082, "z");
    cyl(arm, stripe, 0, 0, 0.303, 0.172, 0.028, "z");
    const elbow = joint("elbow", s * 0.471, -0.56, 0.34);
    ball(elbow, top, -s * 0.034, 0, 0.112, 0.149, 0.148, 0.224);
    const grip = group(elbow, -s * 0.078, 0.045, 0.317);
    ball(grip, cream, 0, 0, 0, 0.192, 0.183, 0.197);
    ball(grip, cream, -s * 0.129, 0.059, 0.078, 0.092, 0.104, 0.101);
    ball(grip, cream, 0, -0.013, -0.155, 0.194, 0.181, 0.073);

    const hip = joint("thigh", s * 0.218, -0.986);
    ball(hip, pants, 0, -0.15, 0, 0.235, 0.35, 0.222);
    cyl(hip, pants, 0, -0.285, 0, 0.168, 0.254, "y", 0.213);
    cyl(hip, top, 0, -0.337, 0, 0.187, 0.048, "y", 0.202);
    const knee = joint("shin", s * 0.218, -1.386);
    ball(knee, pants, 0, -0.037, 0, 0.167, 0.208, 0.169);
    cyl(knee, cream, 0, -0.23, 0, 0.119, 0.243, "y", 0.149);
    for (const y of [-0.16, -0.212]) cyl(knee, top, 0, y, 0, 0.149, 0.027);
    const ankle = joint("shoe", s * 0.218, -1.776);
    box(ankle, ink, 0, -0.134, 0.082, 0.388, 0.094, 0.625, 0.046);
    box(ankle, cream, 0, -0.091, 0.082, 0.398, 0.108, 0.636, 0.052);
    ball(ankle, sneaker, 0, -0.039, 0.079, 0.195, 0.165, 0.298);
    ball(ankle, sneaker, 0, 0.033, -0.048, 0.177, 0.152, 0.18);
    ball(ankle, stripe, 0, -0.022, 0.267, 0.178, 0.098, 0.126);
    box(ankle, trim, 0, 0.028, -0.214, 0.194, 0.081, 0.049, 0.02);
    for (let j = 0; j < 3; ++j)
      box(ankle, stripe, 0, 0.123 - 0.018 * j, 0.094 + j * 0.053,
        0.205, 0.031, 0.033, 0.014).rotation.y = (j % 2 ? 1 : -1) * 0.16;
  }
  return root;
}

let renderer;
export async function portrait(root, id) {
  // Oversample the transparent sprite so badges and thin spokes hold up on
  // the small garage tiles. A fixed angle makes silhouettes easy to compare.
  if (!renderer) {
    renderer = new T.WebGLRenderer({ alpha: true, antialias: true });
    renderer.setSize(1280, 1280, false);
  }
  const scene = new T.Scene();
  scene.add(root, new T.HemisphereLight(0xfffafd, 0xbacedf, 1.85));
  for (const [x, y, z, color, strength] of [
    [5, 10, 8, 0xffe6c3, 2.25],
    [-3, 2, 2, 0xb8e4ff, 1.15],
    [2, 4, -5, 0xfff5dc, 2.1],
  ]) {
    const lamp = new T.DirectionalLight(color, strength);
    lamp.position.set(x, y, z);
    scene.add(lamp);
  }
  const camera = new T.OrthographicCamera(-1, 1, 1, -1, 0.1, 50);
  camera.position.set(7.7, 4.6, 8.3);
  camera.lookAt(0, 0, 0);
  camera.updateMatrixWorld();
  root.updateMatrixWorld(true);
  const bounds = new T.Box3();
  const point = new T.Vector3(), view = new T.Matrix4();
  root.traverse(o => {
    if (!o.isMesh) return;
    view.multiplyMatrices(camera.matrixWorldInverse, o.matrixWorld);
    const p = o.geometry.attributes.position;
    for (let i = 0; i < p.count; ++i)
      bounds.expandByPoint(point.fromBufferAttribute(p, i).applyMatrix4(view));
  });
  const size = bounds.getSize(new T.Vector3()), center = bounds.getCenter(point);
  const radius = Math.max(size.x, size.y) * 0.528;
  camera.left = center.x - radius;
  camera.right = center.x + radius;
  camera.bottom = center.y - radius;
  camera.top = center.y + radius;
  camera.updateProjectionMatrix();
  renderer.render(scene, camera);
  const canvas = document.createElement("canvas");
  canvas.width = canvas.height = 640;
  const ctx = canvas.getContext("2d");
  ctx.imageSmoothingQuality = "high";
  ctx.drawImage(renderer.domElement, 0, 0, 640, 640);
  const image = canvas.toDataURL("image/png");
  scene.remove(root);
  root.traverse(o => {
    o.geometry?.dispose();
    o.material?.map?.dispose();
    o.material?.dispose();
  });
  await window.saveKartPortrait(id, image.split(",")[1]);
}
