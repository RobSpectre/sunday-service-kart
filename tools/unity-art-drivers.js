import * as T from "three";
import { vehicle, driver, group, ball, cyl, box, suitColor, racingGlove } from "../models.js";
import { newGlenn } from "../new-glenn.js";
import { stuntCar } from "../stunt-cars.js";
import { costume, chassisOf } from "../costumes.js";
import { frames } from "../driver-details.js";
import { hindPaw } from "../dog-drivers.js";

// models.js places a character, two arms and a wheel in the car. Keep the
// steering wheel, but replace the entire occupant with a single socket.
export function chassis(id) {
  if (id >= 7) {
    const {root, seat, accent, bed} = stuntCar(id);
    cockpit(root, seat.position, id, accent, bed);
    return root;
  }
  // The seventh vehicle has its own seat and no corresponding driver ID.
  if (id === 6) {
    const kart = newGlenn();
    cockpit(kart, kart.getObjectByName("seat").position, id);
    trimChassis(kart, id);
    return kart;
  }
  return emptySeat(vehicle(id), id);
}

// The same chassis in one driver's own colours, as in the browser edition.
export const livery = driver => emptySeat(vehicle(driver), chassisOf(driver), costume(driver).color);

function emptySeat(root, id, trimColor) {
  const occupant = root.getObjectByName("head")?.parent;
  const arms = root.children.filter(o => o.name === "arm");
  if (occupant?.parent !== root || arms.length !== 2)
    throw Error("No separable occupant for vehicle " + id);
  root.remove(occupant, ...arms);
  const seat = group(root);
  seat.name = "seat";
  seat.position.copy(occupant.position);
  cockpit(root, seat.position, id, trimColor);
  trimChassis(root, id);
  if (root.getObjectByName("arm") || root.getObjectByName("head"))
    throw Error("Duplicate occupant for vehicle " + id);
  return root;
}

const ink = 0x182037;
const cream = 0xfff8e8;
const trim = 0xffbb28;

// Add detail to surfaces visible from the chase camera. The lamps are
// batched as a separate emissive material, controlled by Unity per kart.
function trimChassis(root, id) {
  const steel = 0xb8c9d6, rubber = 0x151f30;
  const lamp = (x,y,z,w,h) => {
    const lens = box(root, 0xff193a, x,y,z,w,h,.029,.012);
    lens.material = new T.MeshStandardMaterial({
      color:0xec1031,emissive:0xff1226,emissiveIntensity:.32,roughness:.15
    });
  };
  for(const side of [-1,1]){
    if(id===6) {
      for(let j=0;j<3;j++)
        lamp(side*(.732+j*.104),1.251,-2.045,.081,.056);
      continue;
    }
    if(id===0) {
      // Reflective chevrons, rear inspection lights and bolted ladder.
      box(root, rubber, side*.782,1.795,-1.643,.4,.25,.065,.028);
      lamp(side*.782,1.824,-1.686,.312,.098);
      for(let j=0;j<5;j++)
        box(root,j%2?0xf44429:0xffefb6,side*(.25+.14*j),.918,-1.454,.133,.126,.022,.009).rotation.z=side*.35;
      for(let j=0;j<6;j++)
        cyl(root,steel,side*.965,1.59+j*.094,-1.613,.026,.032,'z');
      continue;
    }
    if(id===4) {
      for(let j=0;j<6;j++){
        const a=(j+.5)*Math.PI/6;
        cyl(root,steel,side*Math.sin(a)*.425,.88+Math.cos(a)*.425,-2.065,.034,.041,'z');
      }
      lamp(side*.598,.875,-1.973,.111,.106);
      continue;
    }
    const z=[0,1.85,1.84,1.69,0,1.96][id];
    const paint=[0,0x25b2a5,0xaab3c4,0x504860,0,0xaf85f4][id];
    // Segmented light bars and recessed rear valance vents.
    for(let j=0;j<7;j++){
      let x=.359+j*.061;
      lamp(side*x,.779+.037*j/6,-z-.111+.047*(j/6)**3,.05,.043);
    }
    for(let j=0;j<3;j++)
      box(root,rubber,side*.552,.501+j*.038,-z-.016,.26,.019,.036,.007);
    box(root,paint,side*.632,.39,-z-.019,.367,.021,.033,.008);
    for(let j=0;j<3;j++){
      const fin=box(root,rubber,side*(.094+j*.111),.228,-z+.063,.028,.129,.31,.009);
      fin.rotation.x=-.135;
    }
    if(id===2){
      box(root,rubber,side*.49,.974,-z+.14,.054,.15,.092,.016);
      box(root,0xd83c28,side*.708,1.044,-z+.14,.055,.051,.18,.012);
      for(const x of [.55,.709]){
        cyl(root,0xedebed,side*x,.302,-z-.079,.063,.097,'z');
        cyl(root,0x070c15,side*x,.302,-z-.133,.049,.018,'z');
      }
    } else if(id===1||id===5){
      const high=id===5?1.72:1.56;
      for(const f of [.26,.84])
        box(root,rubber,side*.589,high+.044,-z+f,.075,.132,.136,.025);
      box(root,steel,side*.589,high+.116,-z+.55,.074,.064,.784,.029);
      box(root,rubber,side*.715,.244,-z+.284,.297,.235,.059,.025);
    } else {
      box(root,rubber,side*.508,1.008,-z+.175,.063,.224,.079,.028).rotation.x=-.31;
      box(root,paint,side*.377,1.104,-z+.139,.762,.057,.207,.028);
    }
  }
}

// The empty garage preview exposes the upholstery, steering boss and dash.
// Keep these fixed to the chassis when the driver gets out.
function cockpit(root, socket, id, trimColor, seatHeight) {
  const accent = trimColor ?? [0xf43a29, 0x35c8bc, 0xb4c0ca, 0x675275, 0x5293f1, 0xbf76ff, 0xf89a22][id];
  const cloth = 0x32405a;
  const bed = seatHeight ?? [1.69, 1.21, 1.095, 1.095, 1.53, 1.14, 1.614][id];
  const tub = group(root, 0, bed, socket.z);
  const width = id === 4 || id === 6 ? .84 : 1.13;
  box(tub, ink, 0, .028, 0, width, .11, .92, .052);
  box(tub, cloth, 0, .083, 0, width * .75, .076, .75, .036);
  const back = group(tub, 0, .252, -.361);
  back.rotation.x = -.145;
  box(back, ink, 0, 0, 0, width, .53, .19, .089);
  box(back, cloth, 0, -.01, .056, width * .73, .43, .139, .064);
  for(let k=-1;k<=1;k++) {
    box(back, 0x455473, 0,-.05+k*.065,.123,width*.494,.032,.018,.009);
    box(tub, 0x455473, 0,.125,.024+k*.087,width*.512,.016,.048,.008);
  }
  for (const s of [-1, 1]) {
    box(tub, ink, s * width * .435, .095, .055, .15, .167, .864, .072);
    box(back, accent, s * width * .334, 0, .129, .062, .398, .025, .012);
    box(back, 0x121729, s * width * .148, .123, .133, .181, .082, .018, .008);
    box(tub, accent, s * width * .433, .173, .108, .047, .029, .524, .012);
  }
  const hub = group(root, 0, socket.y - .558, id === 0 ? 1.02 : .72);
  hub.rotation.x = id === 0 ? -.39 : -.73;
  cyl(hub, ink, 0, 0, 0, .123, .166, "z");
  cyl(hub, 0x7c8da6, 0, 0, .079, .108, .031, "z");
  for (const a of [-1.21, 0, 1.21]) {
    const spoke = group(hub);
    spoke.rotation.z = a;
    box(spoke, ink, 0, .208, 0, .075, .401, .064, .029);
  }
  cyl(hub, accent, 0, 0, .103, .086, .027, "z");
}

// Bind pose faces local +Z. The runtime folds arms at the elbow for running,
// and hides both leg chains when the same model sits in any vehicle.
export function character(id, standing=false) {
  const root = driver(id);
  const { shoulders, sleeve, leg } = frames[id];
  const top = suitColor(id);
  const outfit = costume(id);
  const pants = outfit?.pants ?? [0x315580, 0x18213e, 0x222234, 0x100f18, 0x224270, 0x087e91][id];
  const sneaker = outfit?.shoe ?? [0xb65726, 0xdb2135, 0x146cef, 0x201d2c, 0xe0631c, 0xeafbf7][id];
  const stripe = outfit?.trim ?? (id === 3 ? 0xa898b8 : id === 5 ? top : cream);
  const glove = outfit?.glove ?? (id === 3 ? 0x292433 : cream);
  const joint = (name, x, y, z = 0) => {
    const node = group(root, x, y, z);
    node.name = name;
    return node;
  };
  for (const s of [-1, 1]) {
    // Alter the shoulder span and leg spacing while preserving the joint
    // lengths, glove pivots and sole height used for animation in Unity.
    const x = s*(.471+.32*(shoulders-1)), stance = s*.218*leg;
    const arm = joint("arm", x, -0.56);
    ball(arm, top, 0, 0, 0.186, 0.176*sleeve, 0.171*sleeve, 0.268);
    cyl(arm, top, 0, 0, 0.292, 0.17*sleeve, 0.082, "z");
    cyl(arm, stripe, 0, 0, 0.303, 0.172*sleeve, 0.028, "z");
    const elbow = joint("elbow", x, -0.56, 0.34);
    ball(elbow, outfit?.sleeve ?? top, -s * 0.034, 0, 0.112, 0.149*sleeve, 0.148*sleeve, 0.224);
    const grip = group(elbow, -s * 0.078, 0.045, 0.317);
    racingGlove(grip, id, s);

    const hip = joint("thigh", stance, -0.986);
    hip.scale.set(leg,1,leg);
    ball(hip, pants, 0, -0.15, 0, 0.235, 0.35, 0.222);
    cyl(hip, pants, 0, -0.285, 0, 0.168, 0.254, "y", 0.213);
    cyl(hip, top, 0, -0.337, 0, 0.187, 0.048, "y", 0.202);
    const knee = joint("shin", stance, -1.386);
    knee.scale.set(leg,1,leg);
    ball(knee, pants, 0, -0.037, 0, 0.167, 0.208, 0.169);
    if (!outfit?.dog) {
      box(knee, ink, 0,-.038,.144,.223,.16,.062,.03);
      box(knee, top, 0,-.038,.177,.176,.104,.026,.012);
    }
    if (outfit?.boots) {
      cyl(knee, sneaker, 0, -.215, 0, .164, .345, "y", .203);
      cyl(knee, sneaker, 0, -.083, 0, .215, .102, "y", .224);
      box(knee, trim, 0, -.085, .216, .092, .065, .026, .01);
    } else if (outfit?.dog) {
      cyl(knee, sneaker, 0, -.215, 0, .128, .3, "y", .158);
      cyl(knee, stripe, 0, -.13, 0, .176, .07);
    } else {
      cyl(knee, glove, 0, -0.23, 0, 0.119, 0.243, "y", 0.149);
      for (const y of [-0.16, -0.212]) cyl(knee, top, 0, y, 0, 0.149, 0.027);
    }
    const ankle = joint("shoe", stance, -1.776);
    ankle.scale.set(leg,1,.5+.5*leg);
    if (outfit?.dog) {
      hindPaw(ankle, sneaker);
      if (standing) pose(arm, elbow, ankle, s, sleeve);
      continue;
    }
    box(ankle, ink, 0, -0.134, 0.082, 0.388, 0.094, 0.625, 0.046);
    box(ankle, glove, 0, -0.091, 0.082, 0.398, 0.108, 0.636, 0.052);
    ball(ankle, sneaker, 0, -0.017, 0.079, 0.195, 0.14, 0.298);
    ball(ankle, sneaker, 0, 0.033, -0.048, 0.177, 0.152, 0.18);
    ball(ankle, stripe, 0, -0.022, 0.267, 0.178, 0.098, 0.126);
    box(ankle, id === 3 ? stripe : trim, 0, 0.028, -0.214, 0.194, 0.081, 0.049, 0.02);
    for (let j = 0; j < 3; ++j)
      box(ankle, stripe, 0, 0.123 - 0.018 * j, 0.094 + j * 0.053,
        0.205, 0.031, 0.033, 0.014).rotation.y = (j % 2 ? 1 : -1) * 0.16;
    // The soles face the chase camera while crawling. The pads sit flush
    // with the running contact plane, clear of the coloured upper.
    for (const side of [-1, 1]) {
      box(ankle, stripe, side*.18,-.026,-.027,.022,.046,.152,.009).rotation.x = -.404;
      for (let j = 0; j < 5; j++) {
        box(ankle, j === 0 || j === 4 ? top : 0x41506a,
          side*.079, -.179, -.137 + j*.105,.151,.016,.055,.006).rotation.y = side*.23;
      }
    }
    if(standing)pose(arm, elbow, ankle, s, sleeve);
  }
  return root;
}

// Hang the arms and turn the toes out for the picker's standing picture.
function pose(arm, elbow, ankle, s, sleeve) {
  arm.attach(elbow);
  arm.rotation.set(1.49,s*(.22+.23*(sleeve-1)),0);
  elbow.rotation.x=-.31;
  ankle.rotation.y=s*.153;
}

let renderer;
export async function driverPortraits(id){
  await portrait(driver(id),id,'Driver');
  await portrait(character(id,true),id,'Build');
  await portrait(vehicle(id),id,'Car');
}
export async function portrait(root, id, series='Kart') {
  // Oversample the transparent sprite so badges and thin spokes hold up on
  // the small garage tiles. The customs show their side paint or tow ball.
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
  if(series==='Driver') camera.position.set(id===0?5.45:2.68,1.12,9.9);
  else if(series==='Buddy') camera.position.set(id===2?-2.1:2.1,1.19,9.9);
  else if(series==='Station') camera.position.set(...[[-4,3.56,10],[1.2,1.3,10],[-2.5,3,10],[2,.883,10]][id]);
  else if(series==='Build') camera.position.set(2.1,.64,9.9);
  else if(series==='Car')camera.position.set(-6.5,4.3,9.9);
  else if(series==='Kart' && id===24)camera.position.set(9,3.7,-7.3);
  else if(series==='Kart' && (id===22 || id===23))camera.position.set(9,4.1,7.1);
  else camera.position.set(7.7, 4.6, 8.3);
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
  if(series==='Build') {
    // Common lens and floor. The selection card applies the live profile
    // dimensions so a smaller driver stays smaller beside a taller one.
    camera.left=-1.72; camera.right=1.72;
    camera.bottom=-2.055; camera.top=1.385;
  }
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
  await window.saveKartPortrait(id, image.split(",")[1],series);
}
