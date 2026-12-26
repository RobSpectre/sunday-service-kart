// A miniature of the real scenery. Use a tighter bend and compress the
// distances so the main landmarks still read at course-tile size.
import * as T from "three";
import { toyboxCastle, carnivalWheel, balloonRide, duck } from "../cloud-carnival.js";
import { garden, tulips, cake, presents, sheep } from "../cloud-park.js";
import { put, helter, castleBounce, balloons as bunch } from "../trackside.js";
import { batch } from "../scenery-parts.js";
import { group, box, ball, ring } from "../model-parts.js";
import { stationModel } from "../station-art.js";

const V = T.Vector3, tau = Math.PI * 2;
const paper = 0xfffdf0, gold = 0xffd52a, peach = 0xff8124, pink = 0xff2666;
const blue = 0x18acff, mint = 0x2ef4b3, violet = 0x9252ff, navy = 0x223377;
const candy = [pink, peach, gold, mint, blue, violet];

function sky() {
  const canvas = document.createElement("canvas");
  canvas.width = 1920;
  canvas.height = 1080;
  const ctx = canvas.getContext("2d");
  ctx.scale(2, 2);
  const color = ctx.createLinearGradient(0, 0, 0, 540);
  color.addColorStop(0, "#245be6");
  color.addColorStop(.36, "#1ac5ff");
  color.addColorStop(.61, "#98faff");
  color.addColorStop(1, "#fbf0ff");
  ctx.fillStyle = color;
  ctx.fillRect(0, 0, 960, 540);
  // A distant rainbow and the last rays of sunlight behind the balloons.
  const arch = ctx.createRadialGradient(446, 408, 312, 446, 408, 356);
  for (const [i, band] of ["#7a47ff00","#9c41ff","#238dfa","#36ffba","#ffea2a","#ff8a22","#ff3063","#fd61b000"].entries())
    arch.addColorStop(i / 7, band);
  ctx.globalAlpha = .88;
  ctx.fillStyle = arch;
  ctx.fillRect(0, 0, 960, 420);
  ctx.globalAlpha = 1;
  const sun = ctx.createRadialGradient(87, -16, 0, 87, -16, 428);
  sun.addColorStop(0, "#fff9e5ed");
  sun.addColorStop(.21, "#fff9e551");
  sun.addColorStop(.73, "#89e8ff19");
  sun.addColorStop(1, "#89e8ff00");
  ctx.fillStyle = sun;
  ctx.fillRect(0, 0, 960, 540);
  const ray = ctx.createRadialGradient(87, -16, 0, 87, -16, 470);
  ray.addColorStop(0, "#ffeaa843");
  ray.addColorStop(1, "#ffeaff00");
  ctx.fillStyle = ray;
  for (let i = 0; i < 7; ++i) {
    ctx.beginPath();
    ctx.moveTo(87, -16);
    ctx.arc(87, -16, 470, .12 + .29*i, .19 + .29*i);
    ctx.fill();
  }
  const map = new T.CanvasTexture(canvas);
  map.colorSpace = T.SRGBColorSpace;
  return map;
}

function landmarks(scene) {
  const toys = group(scene), balloons = group(scene);
  function place(parent, toy, x, y, z, size, angle) {
    parent.add(toy);
    toy.position.set(x, y, z);
    toy.rotation.y = Math.PI + angle;
    toy.scale.setScalar(size);
  }
  place(toys, toyboxCastle(), 32, -2, -105, .77, -.26);
  place(toys, carnivalWheel(), -51, .5, -127, .72, .59);
  place(balloons, balloonRide(pink), -24, 14.1, -40, .346, .42);
  place(balloons, balloonRide(violet), -6.4, 21, -82, .395, .22);
  place(balloons, balloonRide(mint), 44.6, 26, -72, .42, -.41);
  const duckling = duck(toys, 16.6, .46, -30, 1.87);
  duckling.rotation.y = Math.PI - .97;
  duckling.rotation.z = -.085;
  // Floating gardens from the park beside the road.
  for (const [x, y, z, size, kit, scale] of [
    [-20.5, 1.5, -47, 1.15, cake(), 1.5], [-33, 2.5, -62, 1.5, helter("sky", [pink, 0x25b9e8, 0xffc93c]), .8],
    [18.5, 1.2, -44, .8, presents(), 1.1], [2.4, 4, -74, 1.2, castleBounce("sky", [0x25b9e8, pink, 0xffc93c, violet]), .8],
  ]) {
    const isle = group(toys, x, y, z);
    isle.rotation.y = Math.atan2(x, z);
    put(isle, garden(), 0, 0, 0, size);
    put(isle, kit, 0, .05, 0, scale);
    for (let i = 0; i < 12; i++)
      put(isle, tulips(), 5 * size * Math.cos(i * .52), .05, 5 * size * Math.sin(i * .52), 1.3, i);
    put(isle, bunch("sky", [pink, violet, mint]), -4 * size, .05, 2, .8);
  }
  for (const group of [toys, balloons]) {
    batch(group, () => null);
    for (const obj of group.children) {
      obj.userData.aerial = group === balloons;
      if (!obj.material?.isMeshLambertMaterial) continue;
      if (obj.geometry.type === "SphereGeometry")
        obj.geometry = new T.SphereGeometry(1, 28, 18);
      obj.material = new T.MeshStandardMaterial({
        roughness: .36, vertexColors: !!obj.geometry.attributes.color,
      });
    }
  }
}

function clouds(scene) {
  const air = group(scene);
  function bank(x, y, z, size) {
    const puffs = group(air, x, y, z);
    puffs.scale.setScalar(size);
    for (const [u, v, w, r] of [[-1.3,.17,0,.67],[-.69,.39,-.25,.79],[0,.53,0,.92],
      [.87,.27,-.08,.74],[1.52,.11,.03,.5],[.44,.01,.57,.68],[-.41,.03,.54,.57]])
      ball(puffs, 0xd9e8fe, u, v, w, r * 1.21, r, r);
  }
  for (let j = 0; j < 12; ++j) {
    bank(-190 + 34*j, 4 + 7*Math.sin(j*3.88), -200, 14 + 5*Math.cos(j*2.46));
    bank(-138 + 24*j, -15, -155, 18);
  }
  for (const side of [-1, 1]) {
    for (let i = 0; i < 14; ++i)
      bank(side*(16 + 2*i), -9.8 + .7*Math.cos(i), -17 - 7*i, 5 + Math.sin(i));
  }
  bank(-25, 4, -40, 3.85);
  bank(40.4, 3.4, -48, 3.77);
  bank(16.63, -2.34, -29, 2.89);
  bank(12.34, -3.6, -21, 2.72);
  bank(-16, -2.1, -20, 3.92);
  bank(14.5, 42, -110, 2.3);
  bank(-52, 52, -109, 4.96);
  bank(35, 46, -85, 4.1);
  bank(-88, -7, -117, 11);
  bank(-48, -2, -121, 10);
}

function track(scene) {
  const g = group(scene);
  const path = new T.CatmullRomCurve3([
    new V(8, 0, -5), new V(1.6, 0, -19), new V(-4.3, 0, -33), new V(-2, 0, -47),
    new V(15, 0, -59), new V(29, 0, -75), new V(29, 0, -97),
  ]);
  const length = path.getLength();
  function frame(d, lane = 0) {
    const t = T.MathUtils.clamp(d / length, 0, 1);
    const pos = path.getPointAt(t);
    const f = path.getTangentAt(t);
    const right = new V(-f.z, 0, f.x);
    return { pos: pos.addScaledVector(right, lane), yaw: Math.atan2(f.z, f.x) + Math.PI / 2 };
  }
  function deck(lo, hi, y, color) {
    const points = [], indices = [];
    for (let i = 0; i <= 160; ++i) {
      const d = length * i / 160;
      for (const lane of [lo, hi]) {
        const { pos } = frame(d, lane);
        points.push(pos.x, y, pos.z);
      }
      if (i) {
        const j = 2*i;
        indices.push(j-2, j-1, j, j, j-1, j+1);
      }
    }
    const geometry = new T.BufferGeometry();
    geometry.setAttribute("position", new T.Float32BufferAttribute(points, 3));
    geometry.setIndex(indices);
    geometry.computeVertexNormals();
    const material = new T.MeshStandardMaterial({ color, roughness: .42 });
    g.add(new T.Mesh(geometry, material));
  }
  deck(-8.9, 8.9, 0, 0x2b3970);
  for (const s of [-1, 1]) {
    deck(-.17 + s*7.32, .17 + s*7.32, .02, paper);
    deck(-.25 + s*7.79, .25 + s*7.79, .03, 0x19dfff);
    const supports = [];
    for (let j = 0; j < 42; ++j) {
      const d = 2.56*j + 1.28;
      if (d > length) break;
      const { pos, yaw } = frame(d, s*8.76);
      supports.push(pos.x, -1.31, pos.z, pos.x, 1.71, pos.z);
      const block = group(g, pos.x, 0, pos.z);
      block.rotation.y = -yaw;
      box(block, navy, 0, .32, 0, 1.49, 2.64, 2.6, .156);
      box(block, candy[(j + 2) % 6], 0, 1.26, 0, 1.72, 1.34, 2.52, .14);
      box(block, paper, -s*.86, 1.44, 0, .057, .19, 1.94, .027);
      box(block, paper, 0, .43, 0, 1.57, .18, 2.49, .044);
    }
    const ribbon = new T.PlaneGeometry(1, 1, 1, supports.length / 6 - 1);
    ribbon.setAttribute("position", new T.Float32BufferAttribute(supports, 3));
    ribbon.computeVertexNormals();
    g.add(new T.Mesh(ribbon, new T.MeshStandardMaterial({ color: navy, side: T.DoubleSide })));
  }
  for (let j = 0; j < 22; ++j) {
    const d = 4.5*j;
    if (d > length) break;
    const { pos, yaw } = frame(d);
    box(g, paper, pos.x, .018, pos.z, .24, .034, 2.35).rotation.y = -yaw;
  }
  const { pos, yaw } = frame(33);
  const launch = group(g, pos.x, 0, pos.z);
  launch.rotation.y = -yaw;
  for (let j = 0; j < 4; ++j) {
    const color = [pink, peach, mint, blue][j];
    for (let i = 0; i < 4; ++i) {
      const row = group(launch, (i - 1.5)*3.2, .31*j - .152, 5.5 - 1.66*j);
      row.rotation.x = .184;
      box(row, color, 0, 0, 0, 3.17, .54, 1.645, .098);
      if (i === 0 || i === 3)
        box(row, navy, i === 0 ? -1.54 : 1.54, .21, 0, .2, .34, 1.56, .072);
      for (const s of [-1, 1])
        box(row, paper, s*.5, .268, 0, 1.29, .066, .41).rotation.y = -s*.51;
    }
  }
  const hoop = group(launch, 0, 6.79, -3.9);
  hoop.rotation.y = yaw*.86;
  hoop.scale.x = 1.22;
  ring(hoop, peach, 0, 0, -.11, 4.57, .48);
  ring(hoop, gold, 0, 0, .12, 4.57, .413);
  ring(hoop, 0xffffb9, 0, 0, .04, 4.11, .092);
  for (let i = 0; i < 32; ++i) {
    const a = tau * i / 32;
    ball(hoop, paper, Math.cos(a)*4.57, Math.sin(a)*4.57, .49, .14);
  }
  const mascot = stationModel(3);
  launch.add(mascot);
  mascot.position.set(0, 6.79, -3.37);
  mascot.rotation.set(-.04, yaw*.8, -.12);
  mascot.scale.setScalar(2.85);
}

// The same four-point glints used in the buddy cheers, picked out on
// the bright edges of the enamel and on the carnival lights.
function highlights(ctx) {
  const shade = ctx.createRadialGradient(480, 245, 270, 480, 245, 598);
  shade.addColorStop(0, "#231b6400");
  shade.addColorStop(1, "#21105c42");
  ctx.fillStyle = shade;
  ctx.fillRect(0, 0, 960, 540);
  ctx.globalCompositeOperation = "screen";
  function glow(x, y, r, color) {
    const gradient = ctx.createRadialGradient(x, y, 0, x, y, r);
    gradient.addColorStop(0, color);
    gradient.addColorStop(.4, color.slice(0, 7) + "28");
    gradient.addColorStop(1, color.slice(0, 7) + "00");
    ctx.fillStyle = gradient;
    ctx.fillRect(x - r, y - r, 2*r, 2*r);
  }
  glow(83, -6, 186, "#ffeab883");
  glow(511, 117, 244, "#fa83a325");
  for (const [x,y,r] of [[55,85,9],[92,230,11],[220,92,7],[296,39,7],
    [345,160,9],[368,141,5],[463,206,7],[485,78,5],[678,51,16],
    [748,73,5],[809,107,11],[908,68,8],[592,277,7],[648,187,11],
    [338,274,16],[461,272,7],[492,376,13],[314,373,9],[386,300,10],
    [315,467,7],[514,477,9],[600,422,9],[817,347,7]]) {
    glow(x,y,2.95*r,"#ffc34dc7");
    ctx.save();
    ctx.translate(x, y);
    ctx.rotate(.14);
    ctx.scale(.76*r, r);
    ctx.fillStyle = "#ffffee";
    ctx.beginPath();
    ctx.moveTo(1, 0);
    for (let i = 0; i < 4; ++i) {
      ctx.quadraticCurveTo(0, 0, 0, 1);
      ctx.rotate(Math.PI/2);
    }
    ctx.fill();
    ctx.restore();
  }
}

export function carnivalCard() {
  const scene = new T.Scene();
  const camera = new T.PerspectiveCamera(44, 16/9, .1, 400);
  camera.position.set(0, 7.8, 0);
  camera.lookAt(0, 13.6, -80);
  scene.background = sky();
  scene.fog = new T.Fog(0x91d6ff, 94, 267);
  const sun = new T.DirectionalLight(0xffefd5, 2.51);
  sun.position.set(-52, 79, 19);
  sun.target.position.set(0, 8, -78);
  sun.castShadow = true;
  sun.shadow.mapSize.set(2048, 2048);
  Object.assign(sun.shadow.camera, { left: -76, right: 76, top: 76, bottom: -76, near: 5, far: 260 });
  sun.shadow.camera.updateProjectionMatrix();
  sun.shadow.normalBias = .066;
  sun.shadow.bias = -.0002;
  const rim = new T.DirectionalLight(0xfffeee, 1.21);
  rim.position.set(20, 29, -40);
  scene.add(new T.HemisphereLight(0xeef2ff, 0xa6acff, 1.65), sun, sun.target, rim);
  landmarks(scene);
  track(scene);
  scene.traverse(o => {
    if (o.isMesh && !o.userData.aerial) o.castShadow = o.receiveShadow = true;
  });
  clouds(scene);
  const renderer = new T.WebGLRenderer({ antialias: true });
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = T.PCFSoftShadowMap;
  renderer.setSize(1920, 1080, false);
  renderer.render(scene, camera);
  const canvas = document.createElement("canvas");
  canvas.width = 960;
  canvas.height = 540;
  const ctx = canvas.getContext("2d");
  ctx.imageSmoothingQuality = "high";
  ctx.drawImage(renderer.domElement, 0, 0, 960, 540);
  highlights(ctx);
  renderer.dispose();
  return canvas.toDataURL("image/png").split(",")[1];
}
