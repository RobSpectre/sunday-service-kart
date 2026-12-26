import { newShepard, livery, comet } from "./new-shepard.js";
import { face, faceGeometry } from "./faces.js";
import { coiffure, lock, bun, band, visor, raceSuit, frames } from "./driver-details.js";
import { baseballCap } from "./caps.js";
import * as T from "three";
import { group, part, box, ball, cyl, ring, line } from "./model-parts.js";
import { costume, costumes, dress } from "./costumes.js";
import { paw, toes } from "./dog-drivers.js";
import { engineClasses, defaultCC } from "./engine-class.js";
import { gridSize } from "./starting-grid.js";
export { group, box, ball, cyl };
export const names = ["Traffas", "Keegan", "Rob", "Jess", "Brock", "Curly"];
export const cars = [
  "Massey Ferguson Combine",
  "Subaru Outback",
  "Mercedes E63 AMG",
  "Toyota Prius",
  "Blue Origin New Shepard",
  "Chrysler Pacifica",
];
// Game tuning, not manufacturer specs. Speed, acceleration, steering, brakes and shoulder speed.
export const MPS_PER_MPH = 0.44704;
export const handling = [
  [168 * MPS_PER_MPH, 18, 10, 36, 64, "Field king"],
  [176 * MPS_PER_MPH, 21, 14, 42, 49, "Rally grip"],
  [186 * MPS_PER_MPH, 15, 11, 40, 29, "Top speed"],
  [172 * MPS_PER_MPH, 23, 16, 48, 38, "Corner ace"],
  [180 * MPS_PER_MPH, 26, 12, 36, 30, "Quick launch"],
  [174 * MPS_PER_MPH, 20, 13, 43, 43, "Steady ride"],
];
export const colors = [
  0x27a34c, 0xee3523, 0x2782ec, 0xb79ad8, 0xff8e11, 0x8942e6,
];
// Browser drivers start in their signature kart. The chassis and driver
// keep separate identities when trading rides during a lap.
export const regulars = names.map((_, id) => id);
export const crew = costumes.map((_, i) => regulars.length + i);
for (const outfit of costumes) {
  names.push(outfit.name);
  cars.push(cars[outfit.kart]);
  colors.push(outfit.color);
  handling.push(handling[outfit.kart]);
}
// Build once for all chassis, including the costume crew. Never mutate the
// base ratings when switching between a local lap and an online room.
const classStats = new Map(engineClasses.map(c => [c.cc, handling.map(
  ([top, launch, turn, brakes, grass, specialty]) => [
    top * c.speed, launch * c.launch, turn * c.turn, brakes * c.brake, grass * c.speed, specialty,
  ],
)]));
export const classHandling = cc => classStats.get(cc) ?? classStats.get(defaultCC);
export function startingGrid(seats, guest = 0) {
  const visitors = [...regulars.slice(guest), ...regulars.slice(0, guest)];
  return [...new Set([...seats, ...crew, ...visitors])].slice(0, gridSize);
}
const black = 0x182037,
  white = 0xfff8e8,
  gold = 0xffbf0e,
  steel = 0xc3d5e3;
export function suitColor(i) {
  return costume(i)?.top ?? (i === 3 ? 0x16131f : i === 5 ? 0x099baf : colors[i]);
}

// The head pivots independently for the menu pose and racing posture.
export function driver(i) {
  const root = group(), g = group(root),
    neck = group(root, 0, i===1?.213:.17, 0.03), head=group(neck);
  const frame = frames[i];
  head.scale.setScalar(frame.head);
  g.scale.z=frame.depth;
  neck.name = "head";
  if (costume(i)) {
    dress(g, head, i, costume(i));
    return root;
  }
  const skin = [0xffbb86, 0xf9ae7b, 0xf5ad82, 0xffc19a, 0xffc393, 0xffbf9b][i],
    hair = [0x663114, 0x482323, 0x2c1820, 0xc72b18, 0x9a4316, 0x482032][i],
    col = suitColor(i),
    girl = i === 3 || i === 5;
  const { welt, panel, chest } = raceSuit(g, i, col);
  cyl(g,skin,0,-.308,.016,.194,.224);
  // The zipper runs over the chest curve into the belt. Keep it on the
  // body joint so it remains attached in seated, running and crawling poses.
  line(g, panel, .023, [[0,-.43,.333],[0,-.609,.431],[0,-.793,.454],[0,-.97,.41]]);
  line(g, steel, .009, [[0,-.468,.366],[0,-.614,.45],[0,-.792,.471],[0,-.952,.431]]);
  box(g, steel, 0,-.672,.465,.052,.091,.026,.011);
  box(g, welt, 0,-.7,.481,.036,.029,.018,.007);
  box(g, steel, 0,-.994,.409,.174,.099,.039,.015);
  box(g, panel, 0,-.994,.433,.118,.06,.018,.008);
  for (const side of [-1,1]) {
    const shoulder=.468*frame.shoulders, pad=.219*frame.sleeve;
    ball(g,col,side*shoulder,-.667,.017,pad,.26*frame.sleeve,.268);
    line(g, welt, .016, Array.from({length:9}, (_,k) => {
      const a = (k-4)*Math.PI/8;
      return [side*(shoulder+pad*Math.cos(a)), -.669+.02*Math.cos(a), .017+.269*Math.sin(a)];
    }));
    for (const c of [panel,welt])
      box(g,c,side*.213*chest,-.785+(c===welt?.034:0),.416,.163*chest,.026,.03,.009)
        .rotation.set(0,side*.335,side*.18,"YXZ");
    box(g, panel, side*.245*frame.waist,-.987,.349,.074,.121,.048,.016).rotation.y = side*.426;
    cyl(g, steel, side*.245*frame.waist,-.978,.378,.019,.01,"z");
  }
  const skull = part(head, skin, faceGeometry(i), 0, 0, 0);
  skull.scale.set(.75,.68,.68);
  skull.material = face(i, skin, hair);
  coiffure(head, i, hair);
  const nose = girl ? 0.088 : i === 0 ? 0.142 : 0.123;
  ball(head, 0xff995e, 0, -0.115, 0.669, nose, nose * 0.81, nose * 0.89);
  ball(head,0xffc78f,-nose*.225,-.099,.667+nose*.845,nose*.217,nose*.096,nose*.07);
  for (const s of [-1, 1]) {
    ball(head, skin, s * 0.733, -0.07, 0.013, 0.154, 0.193, 0.135);
    ball(head, 0xf6895d, s * 0.783, -0.066, 0.123, 0.068, 0.099, 0.033);
    line(head, skin, .021, [[s*.739,-.059,.144],[s*.764,.018,.142],
      [s*.829,-.021,.125],[s*.815,-.092,.143]]);
    if (girl) {
      ball(head, i === 3 ? steel : gold, s*.788,-.22,.125,.049);
      ring(head, i===3 ? steel : gold, s*.795,-.278,.117,.058,.015).rotation.y = s*.47;
    }
    ball(head, hair, s * 0.662, 0.21, 0.205, 0.098, 0.27, 0.166).rotation.z = s*.2;
    if (i === 1 || i === 2)
      ball(
        head,
        hair,
        s * 0.635,
        -0.124,
        0.183,
        0.085,
        0.25,
        0.135,
      ).rotation.z = -s * 0.38;
  }
  function tuft(x, y, z, w, h, d, angle, sweep, color = hair) {
    return lock(head, color, x, y, z, w, h, d, angle, sweep);
  }
  function badge(parent, x, y, z, color) {
    const a = group(parent, x, y, z);
    for (let j = 0; j < 4; j++) {
      const p = group(a);
      p.rotation.z = (j * Math.PI) / 2;
      ball(p, color, 0, 0.065, 0, 0.039, 0.092, 0.022);
    }
    ball(a, white, 0, 0, 0.017, 0.037);
  }
  if (i === 0 || i === 2) {
    head.add(baseballCap(i === 0));
    if (i === 0) {
      tuft(-.23,.456,.571,.177,.234,.138,2.79,.37);
      tuft(-.065,.482,.532,.136,.197,.137,2.28,.29);
    }
    if (i === 2) {
      // A rounded jaw and overlapping swept locks keep the smile visible.
      ball(head, hair, 0, -.54, .135, .635, .341, .408);
      for(const side of [-1,1]) {
        ball(head, hair, .566*side, -.274, .25, .161, .334, .219).rotation.z = -side*.46;
        for(let j=0;j<4;j++) {
          const x=.103+.147*j;
          tuft(side*x,-.666+.312*x,.404-.085*x,.16-.008*j,.296-.006*j,
            .185, Math.PI-side*x*.80, side*.16,j===2?0x351f28:hair);
        }
      }
    }
    for (const s of [-1, 1])
      tuft(
        s * 0.579,
        0.319,
        0.386,
        0.102,
        0.175,
        0.094,
        Math.PI + s * 0.24,
        s * 0.13,
      );
  } else if (i === 1) {
    for (let j = -2; j <= 2; j++)
      tuft(
        j * 0.22,
        0.683,
        0.02,
        0.217,
        0.441 - 0.06 * Math.abs(j),
        0.395,
        -0.36 + j * -0.19,
        0.29,
      );
    const goggles = group(head, 0, .514, -.032);
    goggles.rotation.z = -0.082;
    band(goggles, col, .182, .792, .798);
    box(goggles,black,0,0,-.798,.292,.205,.062,.027);
    box(goggles,steel,0,0,-.838,.211,.095,.021,.009);
    box(goggles,panel,0,0,-.852,.135,.055,.017,.007);
    box(goggles, black, 0, 0.041, 0.722, 0.32, 0.079, 0.11, 0.031);
    for (const s of [-1, 1]) {
      const weltLine = ring(goggles,welt,0,.054*s,0,.797,.009);
      weltLine.rotation.x = Math.PI/2;
      box(goggles, black, s*.79,0,0,.081,.22,.189,.028);
      box(goggles, steel, s*.835,0,0,.03,.127,.094,.014);
      const lens = group(goggles, s * 0.302, 0.058, 0.66);
      lens.rotation.set(-0.34, s * 0.35, 0);
      ball(lens, col, 0, 0, 0, 0.316, 0.231, 0.142);
      ball(lens, black, 0, 0, 0.054, 0.277, 0.192, 0.132);
      visor(lens);
      ball(lens, white, -0.076, 0.065, 0.191, 0.076, 0.021, 0.013).rotation.z =
        0.55;
    }
  } else if (i === 4) {
    for (let j = 0; j < 5; j++)
      tuft(
        -0.5 + j * 0.238,
        0.593 + 0.09 * Math.sin(j),
        0.225,
        0.26,
        0.451,
        0.345,
        -0.59,
        0.57,
      );
    const wrap = group(head,0,.356,-.082);
    band(wrap,col,.157,.799,.85);
    for (const s of [-1,1]) {
      const edge = ring(wrap,s<0 ? panel:welt,0,.052*s,0,.801,.013);
      edge.rotation.x = Math.PI/2;
      edge.scale.y = 1.064;
    }
    const knot = group(wrap,.331,0,-.786);
    knot.rotation.y = -.432;
    ball(knot,0xef5711,0,0,0,.117,.098,.078);
    box(knot,col,.137,-.131,-.056,.124,.394,.067,.025).rotation.z = .836;
    box(knot,0xf77509,.017,-.23,-.023,.119,.397,.063,.025).rotation.z = .14;
    badge(wrap,-.327,.014,.782,panel);
  } else {
    if (i === 3) {
      for (const s of [-1, 1]) {
        const part = ball(head, hair, s * 0.24, 0.5, 0, 0.476, 0.334, 0.564);
        part.rotation.z = s * 0.12;
        const tie = group(head, s * 0.57, 0.595, -0.12);
        tie.rotation.z = -s * 0.79;
        ring(tie, 0x87739e, 0, 0, 0, 0.3, 0.06).rotation.x = Math.PI / 2;
        bun(head, i, hair, s);
      }
    } else {
      for (const s of [-1, 1]) {
        ball(head, col, s * 0.549, 0.548, -0.235, 0.31, 0.323, 0.314);
        bun(head, i, hair, s);
        ball(head, white, s * 0.705, 0.613, 0.09, 0.085);
      }
      const cap = group(head, 0, 0.923, 0.04);
      cap.scale.z = 1.34;
      cap.rotation.x = -0.13;
      cyl(cap, white, 0, 0, 0, 0.515, 0.42, "y", 0.65).scale.z = 0.71;
      cyl(cap, col, 0, -0.13, 0, 0.55, 0.046, "y", 0.57).scale.z = 0.71;
      for(const [radius, y, color] of [[.649,.201,col],[.573,-.102,white],[.533,-.173,panel]]) {
        const edge = ring(cap,color,0,y,0,radius,.018);
        edge.rotation.x = Math.PI/2;
        edge.scale.y = .71;
      }
      box(cap, col, 0,.215,0,.122,.014,.348,.006);
      box(cap, col, 0,.215,0,.469,.014,.092,.006);
      for (const side of [-1, 1]) {
        const mark = group(cap, 0, 0.05, side * 0.428);
        mark.rotation.x = side * 0.21;
        box(mark, col, 0, 0, 0, 0.274, 0.085, 0.032, 0.012);
        box(mark, col, 0, 0, 0, 0.085, 0.274, 0.032, 0.012);
        const strap=group(g);
        strap.scale.x=frame.waist;
        box(
          strap,
          white,
          side * 0.23,
          -0.65,
          0.405,
          0.36,
          0.08,
          0.07,
          0.025,
        ).rotation.z = side * 0.51;
        line(strap, black, 0.025, [
          [side * 0.34, -0.51, 0.29],
          [side * 0.37, -0.68, 0.39],
          [side * 0.29, -0.82, 0.44],
        ]);
        cyl(strap, panel, side*.29, -.82, .453, .078, .037, "z");
        cyl(strap, steel, side*.29, -.82, .473, .066, .033, "z");
        cyl(strap, white, side*.29, -.82, .496, .051, .012, "z");
      }
    }
    for (const s of [-1, 1]) {
      tuft(
        s * 0.694,
        -0.096,
        0.101,
        0.159,
        0.58,
        0.255,
        Math.PI + s * 0.14,
        s * 0.59,
      );
      tuft(s * 0.394, 0.557, 0.42, 0.215, 0.414, 0.171, -s * 2.11, -s * 0.29);
    }
    if (i === 3) badge(head, 0.628, 0.395, 0.56, steel);
  }
  return root;
}

// A single continuous mitten surface with four padded knuckles. The wrist
// stripe and thumb share the hand's pivot in both the browser and Unity rigs.
export function racingGlove(grip, id, side) {
  grip.scale.setScalar(.62+.38*frames[id].sleeve);
  if (costume(id)?.dog) return paw(grip, costume(id));
  const glove = costume(id)?.glove ?? (id === 3 ? 0x292433 : white);
  const stripe = costume(id)?.trim ?? (id === 3 ? 0xccaccf : suitColor(id));
  const geo = new T.SphereGeometry(1, 32, 32);
  const p = geo.attributes.position;
  for (let j = 0; j < p.count; j++) {
    const x = p.getX(j), y = p.getY(j), z = p.getZ(j);
    const fold = (.5 + .5*Math.cos(y*13))**4;
    p.setXYZ(j, x*(1-.036*fold), y,
      z + Math.max(0,z)*(.31*y*y - .13*fold));
  }
  geo.computeVertexNormals();
  const hand = part(grip, glove, geo, 0,0,0);
  hand.scale.set(.193,.184,.201);
  ball(grip, glove, -side*.131, .065,.078,.092,.109,.102).rotation.x = .41;
  cyl(grip,glove,0,-.013,-.15,.175,.115,"z",.188);
  cyl(grip,stripe,0,-.013,-.176,.183,.025,"z");
  box(grip,stripe,side*.186,.006,.002,.023,.108,.086,.011).rotation.x = .28;
}

// Legs pivot at the hips. Only the race rig needs them, so the original
// seated models keep their existing geometry for the lineup and intro.
export function runningLeg(id, side) {
  const outfit = costume(id);
  const leg = group();
  const pants = outfit?.pants ?? 0x212e4c;
  const shoe = outfit?.shoe ?? 0x25324b;
  cyl(leg, pants, 0, -.28, 0, .151, .6, "y", .19);
  ball(leg, pants, 0, -.3, .015, .177, .192, .18);
  cyl(leg, outfit?.trim ?? colors[id], 0, -.51, 0, .162, .08);
  ball(leg, shoe, 0, -.625, .085, .194, .161, .32);
  if (outfit?.dog) toes(leg, shoe, 0, -.66, .33);
  else box(leg, white, 0, -.733, .091, .362, .081, .565, .04);
  leg.position.x = side * .232;
  return leg;
}

export function vehicle(id) {
  const outfit = costume(id), i = outfit?.kart ?? id;
  let g = group(),
    c = outfit?.paint ?? [0xda1826, 0x168787, 0x686b70, 0x10101a, 0xff8e11, 0x8942e6][i],
    farm = i === 0,
    van = i === 5;
  // Rear badging stays visible in the chase camera.
  function plate(text, y, z, w, h, front = false) {
    const cv = document.createElement("canvas"),
      ctx = cv.getContext("2d");
    if (!ctx.fillText) return;
    cv.width = 512;
    cv.height = 96;
    ctx.fillStyle = front ? "#e7eaec" : "#111521";
    ctx.fillRect(0, 0, 512, 96);
    ctx.fillStyle = front ? "#191a1b" : "#f6fbff";
    ctx.font = "400 72px Bungee, sans-serif";
    ctx.textAlign = "center";
    ctx.textBaseline = "middle";
    ctx.fillText(text, 256, 53, 482);
    const map = new T.CanvasTexture(cv);
    map.colorSpace = T.SRGBColorSpace;
    const label = part(g, black, new T.PlaneGeometry(w, h), 0, y, z);
    label.material = new T.MeshBasicMaterial({ map });
    if (!front) label.rotation.y = Math.PI;
  }
  function wheel(x, z, r, w) {
    let a = group(g, x, r, z),
      s = Math.sign(x) || 1;
    a.name = "wheel";
    cyl(a, 0x141a27, 0, 0, 0, r, w, "x");
    for (let k = 0; k < 18; k++) {
      let b = group(a);
      b.rotation.x = (k * Math.PI) / 9;
      box(b, 0x262c39, 0, r * 0.982, 0, w * 1.04, r * 0.09, r * 0.21, 0.018);
    }
    for (let side of [s]) {
      cyl(a, 0x30394a, side * w * 0.48, 0, 0, r * 0.83, 0.055, "x");
      cyl(a, steel, side * w * 0.53, 0, 0, r * 0.64, 0.061, "x");
      cyl(a, black, side * w * 0.59, 0, 0, r * 0.44, 0.062, "x");
      cyl(a, steel, side * w * 0.63, 0, 0, r * 0.22, 0.09, "x");
      for (let k = 0; k < 6; k++)
        cyl(
          a,
          farm ? black : steel,
          side * w * 0.68,
          Math.cos(k * 1.047) * r * 0.34,
          Math.sin(k * 1.047) * r * 0.34,
          r * 0.049,
          0.035,
          "x",
        );
    }
  }
  const y = farm ? 2.295 : i === 4 ? 2.13 : van ? 1.813 : 1.717;
  let d = driver(id);
  d.name = "rider";
  d.position.set(0, y, farm ? 0.42 : 0.08);
  g.add(d);
  for (let s of [-1, 1]) {
    const {sleeve,shoulders}=frames[id];
    const x=.471*shoulders;
    const arm = group(g, s*x, y - 0.56, farm ? 0.44 : 0.08);
    arm.name = "arm";
    const bend=s*(.393-x), reach=farm?.608:.657;
    ball(arm,suitColor(id),bend*.5,0,.33,.17*sleeve,.164*sleeve,.406)
      .rotation.set(.025,Math.atan2(bend,reach),0);
    const grip = group(arm, bend, 0.045, reach);
    racingGlove(grip, id, s);
  }
  ring(g, black, 0, y - .558, farm ? 1.02 : 0.72, 0.384, 0.058).rotation.x = farm
    ? -0.39
    : -0.73;
  if (farm) {
    for (const s of [-1, 1]) {
      line(g, black, 0.034, [
        [s * 0.77, 1.37, 1.19],
        [s * 0.95, 1.85, 0.94],
        [s * 1.12, 1.87, 0.76],
      ]);
      box(g, black, s * 1.13, 1.79, 0.76, 0.19, 0.33, 0.115, 0.045);
      box(g, steel, s * 1.13, 1.79, 0.825, 0.15, 0.28, 0.02);
      cyl(g, black, s * 0.78, 2.46, -1.47, 0.095, 0.12);
      cyl(g, 0xff9900, s * 0.78, 2.567, -1.47, 0.08, 0.136, "y", 0.065);
      cyl(g, 0xffeb73, s*.78, 2.563,-1.47,.08,.049,"y",.075);
      box(g, steel, s*.917,2.434,-.99,.053,.03,1.26,.012);
      box(g, 0xb4111e, s*.501,2.44,-.99,.689,.045,.942,.021);
      for(let j=0;j<7;j++)
        box(g, 0x272f44, s*.49,2.464,-1.315+j*.105,.496,.024,.05,.009);
      for(const t of [-1,1])
        cyl(g, steel, s*.794,2.475,-.99+t*.385,.021,.019);
      for (let k = 0; k < 5; k++)
        box(
          g,
          black,
          s * 0.57,
          1.45 - k * 0.061,
          -1.449,
          0.52,
          0.032,
          0.045,
          0.012,
        );
      line(g, steel, 0.026, [
        [s * 1.05, 0.38, -0.5],
        [s * 1.15, 1.3, -0.37],
        [s * 1.03, 1.56, 0.03],
      ]);
      for (let j = 0; j < 4; j++)
        box(
          g,
          steel,
          s * 1.074,
          0.43 + j * 0.21,
          -0.39,
          0.21,
          0.044,
          0.32,
          0.014,
        );
    }
    cyl(g, 0x323842, 0, 2.325, -0.99, 1.16, 0.22, "y", 1.33).geometry =
      new T.CylinderGeometry(1.33, 1.16, 0.22, 4, 1, false, Math.PI / 4);
    g.children.at(-1).scale.z = 0.69;
    box(g, c, 0, 1.19, -0.19, 1.87, 1, 2.51, 0.15);
    box(g, c, 0, 1.84, -0.98, 2.1, 0.77, 1.32, 0.12);
    box(g, black, 0, 2.22, -0.98, 1.93, 0.06, 1.17, 0.03);
    box(g, steel, 0, 1.16, 0, 1.94, 0.141, 2.48);
    box(g, c, 0, 1.27, 1.09, 1.95, 0.49, 0.38, 0.095);
    for (let s of [-1, 1]) {
      wheel(s * 0.98, 0.48, 0.674, 0.46);
      wheel(s * 0.904, -1.09, 0.449, 0.333);
      box(g, white, s * 0.683, 1.32, 1.285, 0.34, 0.178, 0.047, 0.022);
      box(g, steel, s * 1.052, 1.81, -0.98, 0.024, 0.126, 1.26);
      for (let k = 0; k < 5; k++)
        box(g, black, s * 1.051, 2, -1.42 + k * 0.139, 0.021, 0.157, 0.058);
      box(g, 0x314032, s * 0.98, 0.52, 1.49, 0.109, 0.201, 1.52).rotation.x =
        0.19;
      box(g, c, s * 1.63, 0.45, 1.842, 0.116, 0.659, 0.93, 0.046);
      cyl(g, steel, s * 1.71, 0.56, 1.91, 0.126, 0.094, "x");
    }
    cyl(g, black, -0.79, 2.35, -0.66, 0.089, 0.81);
    cyl(g, black, -0.79, 2.76, -0.66, 0.12, 0.099);
    cyl(g, steel,-.79,2.634,-.66,.096,.047);
    cyl(g, 0x090e1b,-.79,2.815,-.66,.079,.017);
    cyl(g, 0x252934, 1.21, 1.97, -0.81, 0.13, 1.434, "x");
    cyl(g, black, 1.894, 1.822, -0.81, 0.133, 0.37);
    for (const x of [1.101,1.639,1.764]) cyl(g, steel,x,1.97,-.81,.143,.055,"x");
    cyl(g, 0xd32a28,1.894,1.663,-.81,.151,.067);
    line(g, 0x3a4858,.03,[[1.033,1.879,-.984],[1.271,1.841,-.967],
      [1.514,1.913,-.963],[1.849,1.92,-.953],[1.903,1.806,-.941]]);
    box(g, c, 0, 0.264, 1.81, 3.274, 0.16, 0.781);
    cyl(g, black, 0, 0.56, 1.91, 0.148, 3.361, "x");
    for (let k = 0; k < 6; k++) {
      let a = group(g, 0, 0.56, 1.91);
      a.rotation.x = (k * Math.PI) / 3;
      cyl(a, 0x353342, 0, 0.32, 0, 0.038, 3.205, "x");
      for (let j = -9; j <= 9; j++)
        cyl(a, black, j * 0.16, 0.26, 0, 0.009, 0.16);
      for (let x of [-1.46, 0, 1.46])
        box(a, steel, x, 0.16, 0, 0.06, 0.32, 0.046);
    }
    for (let k = -7; k <= 7; k++)
      box(g, steel, k * 0.207, 0.207, 2.24, 0.146, 0.063, 0.419).rotation.x =
        0.12;

    const badge = outfit?.sign ?? "MASSEY FERGUSON";
    plate(badge, 1.31, 1.287, 0.977, 0.135, true);
    plate(badge, 1.21, -1.482, 1.65, 0.234);
    for (const [x, y] of [
      [-0.14, 1.908],
      [0.14, 1.908],
      [0, 1.701],
    ]) {
      cyl(g, white, x, y, -1.645, 0.14, 0.036, "z").geometry =
        new T.CylinderGeometry(0.14, 0.14, 0.036, 3);
    }
    for (let s of [-1, 1])
      box(g, 0xff4545, s * 0.742, 1.612, -1.64, 0.34, 0.132, 0.056, 0.012);
  } else if (i === 4) {
    newShepard(g, outfit?.paint, outfit ? comet : livery, outfit ? 0xffb5f2 : undefined);
    for (const s of [-1, 1]) {
      alloy(g, i, s * 0.87, -1.23, 0.4, outfit?.paint);
      alloy(g, i, s * 0.84, 1.13, 0.345, outfit?.paint);
    }
  } else {
    const wagon = i === 1,
      amg = i === 2;
    const z = [0, 1.85, 1.84, 1.69, 0, 1.96][i];
    coachwork(g, i, c, z);
    box(g, black, 0, 0.645, z, 0.864, amg ? 0.42 : 0.272, 0.079, 0.046);
    if (amg) {
      for (let k = -5; k <= 5; k++)
        box(g, steel, k * 0.07, 0.646, z + 0.041, 0.021, 0.341, 0.013);
      cyl(g, black, 0, 0.646, z + 0.059, 0.171, 0.035, "z");
      ring(g, steel, 0, 0.646, z + 0.083, 0.15, 0.017);
      for (let k = 0; k < 3; k++) {
        const a = group(g, 0, 0.646, z + 0.085);
        a.rotation.z = k * 2.094;
        box(a, steel, 0, 0.07, 0, 0.022, 0.146, 0.024);
      }
      box(g, black, 0, 1.04, -z + 0.14, 1.53, 0.048, 0.169, 0.02);
      ring(g, steel, 0, 0.76, -z - 0.014, 0.079, 0.01);
    }
    plate(
      ["", "OUTBACK", "E 63  AMG", "PRIUS", "", "PACIFICA"][i],
      0.534,
      -z - 0.052,
      0.565,
      0.136,
    );
    if (wagon) {
      ball(g, 0x20428b, 0, 0.663, z + 0.051, 0.164, 0.09, 0.035);
      for (let k = 0; k < 5; k++)
        ball(
          g,
          white,
          -0.108 + k * 0.049,
          0.65 + (k % 2) * 0.037,
          z + 0.082,
          0.016,
        );
      box(g, steel, 0, 0.354, z + 0.025, 0.86, 0.115, 0.044, 0.023);
    }
    if (van) {
      box(g, steel, 0, 0.722, z + 0.046, 1.08, 0.037, 0.038);
      ball(g, 0x1c3353, 0, 0.728, z + 0.071, 0.123, 0.046, 0.028);
      box(g, 0xe81c39, 0, 0.788, -z, 0.976, 0.059, 0.07);
    }
  }
  return g;
}

// Horizontal sections [height, half width, rear, nose, squareness].
// Varying both overhangs independently lets the glass sweep into the deck.
function shell(g, color, sections, roughness = 0.29, glass = false) {
  const points = [],
    uv = [],
    idx = [],
    tints = [],
    n = 80;
  const tint = new T.Color(), sky = new T.Color(0x548caf), lower = new T.Color(0x0a1930);
  for (const [j, [y, w, rear, front, p]] of sections.entries()) {
    for (let a = 0; a < n; a++) {
      const t = (2 * Math.PI * a) / n;
      // Sample the same superellipse by ray angle, so flat glass and the
      // centre of the hood get enough vertices for the broad reflections.
      const x = Math.sin(t), z = Math.cos(t);
      const r = (Math.abs(x)**(2/p) + Math.abs(z)**(2/p))**(-p/2);
      const h = j / (sections.length - 1);
      points.push(w*x*r,y,(rear+front+(front-rear)*z*r)/2);
      uv.push(a/n,h);
      if (glass) {
        const reflection = Math.exp(-(((x*r + .36*h - .44)/.17)**2));
        tint.lerpColors(lower,sky,.68*h+.22*reflection+.065*Math.sin(t*13+2*h));
        tints.push(tint.r,tint.g,tint.b);
      }
      const k = j * n + a,
        b = j * n + ((a + 1) % n);
      if (j) idx.push(k - n, b - n, k, b - n, b, k);
    }
  }
  const last = (sections.length - 1) * n;
  for (let a = 1; a < n - 1; a++)
    idx.push(0, a + 1, a, last, last + a, last + a + 1);
  const geo = new T.BufferGeometry();
  geo.setAttribute("position", new T.Float32BufferAttribute(points, 3));
  geo.setAttribute("uv", new T.Float32BufferAttribute(uv, 2));
  if (glass) geo.setAttribute("color",new T.Float32BufferAttribute(tints,3));
  geo.setIndex(idx);
  geo.computeVertexNormals();
  const mesh = part(g, color, geo, 0, 0, 0);
  mesh.material = new T.MeshStandardMaterial({
    color: glass ? 0xffffff : color,
    vertexColors: glass,
    roughness,
    metalness: 0.12,
  });
  return mesh;
}
export function alloy(g, i, x, z, r, tint = 0x1663c7) {
  const a = group(g, x, r, z),
    s = Math.sign(x);
  a.name = "wheel";
  const profile = [
    [0.65, -0.16],
    [0.87, -0.16],
    [0.97, -0.13],
    [1, -0.09],
    [1, -.054],
    [.97, -.041],
    [1, -.031],
    [1, .031],
    [.97, .041],
    [1, .054],
    [1, 0.09],
    [0.98, 0.13],
    [0.92, 0.16],
    [0.8, 0.17],
    [0.69, 0.168],
    [0.65, 0.15],
  ];
  part(
    a,
    0x151925,
    new T.LatheGeometry(
      profile.map(([u, v]) => new T.Vector2(u * r, v)),
      48,
    ),
    0,
    0,
    0,
  ).rotation.z = -Math.PI / 2;
  const lip = (color, rad, depth, t) =>
    (ring(a, color, s * depth, 0, 0, rad * r, t).rotation.y = Math.PI / 2);
  lip(0x272d38, 0.87, 0.165, 0.008);
  lip(steel, 0.715, 0.17, 0.014);
  cyl(a, 0x101523, s * 0.126, 0, 0, r * 0.71, 0.064, "x");
  cyl(a, 0x5c6674, s * 0.16, 0, 0, r * 0.55, 0.009, "x");
  box(
    g,
    i === 2 ? 0xf13017 : black,
    x + s * 0.17,
    r + 0.01,
    z + 0.17,
    0.025,
    0.17,
    0.069,
    0.012,
  );
  const spokes = [0, 6, 5, 10, 9, 7, 7][i];
  for (let k = 0; k < spokes; k++) {
    const f = group(a);
    f.rotation.x = (2 * Math.PI * k) / spokes;
    for (const sign of i === 2 || i === 1 ? [-1, 1] : [1])
      box(
        f,
        i === 4 ? tint : i === 6 ? 0xe28b2e : steel,
        s * 0.185,
        r * 0.385,
        sign * 0.027,
        0.029,
        r * 0.62,
        i === 4 || i === 6 ? 0.082 : 0.032,
        0.009,
      ).rotation.x = sign * (i === 4 ? 0.38 : 0.19);
  }
  cyl(a, steel, s * 0.184, 0, 0, r * 0.2, 0.038, "x");
  cyl(a, black, s * 0.207, 0, 0, r * 0.136, 0.014, "x");
  for(let k=0;k<5;k++) {
    const angle=k*Math.PI*.4;
    cyl(a,steel,s*.219,r*.094*Math.cos(angle),r*.094*Math.sin(angle),.008,.016,"x");
  }
}

// Details that stay visible behind the driver on a long straight.
function hatch(g, id, z, h, waist, bottom, back) {
  const rubber = 0x111928;
  const trim = [0, 0xfba429, 0xf53524, 0x57cfec, 0, 0xdabaff][id];
  const frame = -z-.018;
  box(g, rubber, 0,.538,frame,.668,.204,.051,.025);
  for (const side of [-1,1]) {
    cyl(g,steel,side*.309,.542,frame-.032,.012,.018,"z");
    box(g,trim,side*.327,.265,-z-.009,.135,.024,.034,.01);
    box(g,rubber,side*.379,.639,-z+.017,.127,.052,.094,.022);
    box(g,white,side*.379,.636,-z-.034,.069,.022,.021,.009);
  }
  box(g,0xae1530,0,h-.042,back-.066,.572,.039,.044,.017);
  box(g,0xff4061,0,h-.042,back-.09,.477,.018,.013,.006);
  if (id === 2) {
    // Low lip and two fine ribs on the rear deck of the saloon.
    for(let j=0;j<3;j++){
      const arm=group(g,0,.76,-z-.02);
      arm.rotation.z=j*2*Math.PI/3;
      box(arm,steel,0,.038,0,.012,.078,.012);
    }
    box(g,0xf33131,0,1.034,-z+.056,1.285,.016,.021,.007);
    for(const s of [-1,1]) box(g,rubber,s*.497,1.026,-z+.328,.026,.019,.44,.008);
    return;
  }
  // The wiper follows the angle of the glass on each hatch.
  const y = waist+.042+(h-waist-.1)*.159;
  const d = (bottom+.024)*.841+back*.159-.032;
  cyl(g,rubber,.207,y,d,.041,.061,"z");
  box(g,rubber,-.043,y+.021,d-.027,.529,.029,.036,.012).rotation.z = -.077;
  box(g,0x485366,-.197,y+.054,d-.035,.614,.029,.032,.009).rotation.z = -.016;
  if (id === 1) {
    ball(g,steel,0,.771,-z-.009,.134,.066,.026);
    ball(g,0x20428b,0,.771,-z-.024,.115,.053,.021);
    for(let j=-2;j<=2;j++)
      ball(g,white,j*.037,.771+((j+2)%2 ? .012 : -.009),-z-.043,.012);
    // Tie-downs across the roof basket. Keep it aft of the moving head.
    for(const s of [-1,1]) {
      box(g,rubber,s*.448,h+.11,-1.154,.051,.068,.492,.017);
      box(g,rubber,0,h+.136,-1.154+s*.204,1.163,.067,.056,.022);
      box(g,trim,s*.277,h+.161,-1.154,.079,.022,.539,.009);
    }
    for(let j=-2;j<=2;j++) box(g,0x414c5c,j*.171,h+.116,-1.154,.062,.033,.368,.011);
  } else if (id === 5) {
    box(g,0x293854,0,h+.037,-1.191,.89,.048,.605,.022);
    box(g,rubber,0,h+.066,-1.31,1.014,.064,.038,.015);
    box(g,steel,0,.738,-z-.031,.423,.025,.031,.011);
    ball(g,0x1c3353,0,.738,-z-.051,.087,.036,.02);
  } else {
    ring(g,steel,0,.767,-z-.024,.079,.011).scale.y = .68;
    ring(g,trim,0,.769,-z-.035,.048,.009).scale.x = .52;
  }
}

function coachwork(g, i, c, z) {
  const wagon = i === 1,
    amg = i === 2,
    prius = i === 3,
    van = i === 5;
  const glass = 0x19334c,
    trim = 0x111827;
  const r = wagon ? 0.445 : van ? 0.418 : 0.395,
    axle = z - (van ? 0.71 : 0.605);
  const nose = [0, 0.94, 0.89, 0.806, 0, 0.931][i],
    waist = van ? 1.11 : wagon ? 1.045 : 1;
  const p = prius ? 0.38 : 0.29;
  shell(g, trim, [
    [0.195, 0.83, -z + 0.125, z - 0.11, p],
    [0.23, 0.938, -z, z, p],
    [0.31, 0.953, -z, z, p],
    [0.41, 0.928, -z + 0.06, z - 0.06, p],
  ]);
  shell(
    g,
    c,
    [
      [0.28, 0.92, -z + 0.03, z - 0.024, p],
      [0.32, 0.945, -z, z, p],
      [0.39, 0.964, -z - 0.016, z + 0.014, p],
      [0.48, 0.96, -z, z, p],
      [0.56, 0.95, -z + 0.014, z - 0.01, p],
      [0.7, 0.971, -z, z, p],
      [nose - 0.047, 0.973, -z, z, p],
      [nose, 0.967, -z + 0.01, z - 0.041, p],
      [nose + 0.055, 0.951, -z + 0.016, z - 0.162, p],
      [waist - 0.037, 0.929, -z + 0.044, z - 0.57, p],
      [waist, 0.891, -z + 0.108, z - 0.764, p],
      [waist + 0.018, 0.806, -z + 0.196, z - 0.847, p],
    ],
    amg ? 0.88 : 0.255,
  );
  // Open cockpit, rear quarter glass and a short swept windscreen.
  const h = [0, 1.56, 1.34, 1.39, 0, 1.72][i],
    back = -z + [0, 0.34, 0.88, 0.77, 0, 0.3][i];
  const bottom = -z + (wagon || van ? 0.139 : amg ? 0.46 : 0.225);
  shell(
    g,
    glass,
    [
      [waist - 0.055, 0.914, bottom, 0.955, 0.36],
      [waist + 0.045, 0.876, bottom + 0.044, 0.839, 0.36],
      [waist + 0.098, 0.826, bottom + 0.115, 0.684, 0.35],
    ],
    0.16, true,
  );
  shell(
    g,
    glass,
    [
      ...Array.from({length:9}, (_,k) => {
        const t = k/8, lift = Math.sin(t*Math.PI);
        return [waist+.042+(h-waist-.1)*t, .875-.129*t+.016*lift,
          (bottom+.024)*(1-t)+back*t-.017*lift, -.37-.095*t, .34+.08*t];
      }),
      [h, 0.697, back + 0.076, -0.523, 0.43],
    ],
    0.13, true,
  );
  shell(
    g,
    c,
    [
      [h - 0.065, 0.764, back - 0.057, -0.406, 0.39],
      [h - 0.006, 0.768, back - 0.05, -0.418, 0.39],
      [h + 0.048, 0.679, back + 0.065, -0.473, 0.4],
    ],
    0.19,
  );
  hatch(g,i,z,h,waist,bottom,back);
  for (const s of [-1, 1]) {
    const draw = (color, t, ...points) =>
      line(
        g,
        color,
        t,
        points.map(([x, y, d]) => [s * x, y, d]),
      );
    if (amg || wagon) {
      draw(c,.018, [.305,nose+.057,z-.166],
        [.376,waist-.036,z-.567],[.478,waist+.004,z-.769],[.515,waist+.015,z-.835]);
      if (amg) for(let k=0;k<3;k++)
        box(g,trim,s*.581,waist-.018-k*.009,z-.634+k*.052,.137,.018,.024,.007);
    }
    for (const end of [-1, 1]) {
      const center = end * axle;
      alloy(g, i, s * 0.878, center, r);
      const arch = Array.from({ length: 17 }, (_, j) => {
        const a = -0.21 + (j * (Math.PI + 0.42)) / 16;
        return [
          0.972,
          r + (r + 0.037) * Math.sin(a),
          center + (r + 0.037) * Math.cos(a),
        ];
      });
      draw(wagon ? trim : c, wagon ? 0.061 : 0.032, ...arch);
    }
    draw(
      steel,
      0.016,
      [0.89, waist + 0.054, 0.688],
      [0.896, waist + 0.055, -0.49],
      [0.814, waist + 0.055, bottom + 0.13],
    );
    draw(c, 0.044, [0.885, waist + 0.035, -0.384], [0.747, h - 0.032, -0.497]);
    draw(
      c,
      0.054,
      [0.792, waist + 0.036, bottom + 0.105],
      [0.698, h - 0.04, back + 0.077],
    );
    if (wagon || van) {
      draw(
        trim,
        0.033,
        [0.846, waist + 0.062, -1.07],
        [0.744, h - 0.046, -0.976],
      );
      draw(
        trim,
        0.036,
        [0.593, h, -0.541],
        [0.593, h + 0.123, -0.68],
        [0.593, h + 0.123, back + 0.153],
        [0.593, h, back + 0.104],
      );
    }
    box(
      g,
      trim,
      s * 0.958,
      0.316,
      0,
      0.094,
      wagon ? 0.184 : 0.108,
      2 * (axle - r),
      0.036,
    );
    box(
      g,
      wagon ? steel : c,
      s * 1.004,
      0.331,
      0,
      0.021,
      0.033,
      2 * (axle - r - 0.064),
      0.008,
    );
    draw(
      0x394153,
      0.009,
      [0.935, waist - 0.047, 0.013],
      [0.978, 0.735, 0.023],
      [0.956, 0.523, 0.027],
      [0.97, 0.362, 0.009],
    );
    for (const d of [-0.472, 0.193])
      box(
        g,
        steel,
        s * 0.975,
        0.846,
        d,
        0.032,
        0.044,
        0.205,
        0.015,
      );
    if (van) box(g, steel, s * 0.952, 0.973, -0.86, 0.022, 0.033, 1.53);
    draw(
      trim,
      0.037,
      [0.82, waist + 0.028, 0.556],
      [1.025, waist + 0.124, 0.582],
    );
    ball(
      g,
      amg ? trim : c,
      s * 1.052,
      waist + 0.142,
      0.593,
      0.154,
      0.081,
      0.089,
    );
    ball(g, steel, s * 1.052, waist + 0.142, 0.544, 0.129, 0.061, 0.049);
    // Wraparound light clusters and inset running lights.
    // Follow the curved bumper at each lamp position.
    const inset = (x) => z * (1 - (1 - (x / 0.971) ** (2 / p)) ** (p / 2));
    const ly = nose - (wagon ? 0.155 : 0.117);
    const lamp = [
      [0.454, ly, z - 0.009],
      [0.673, ly + (van ? 0 : 0.025), z - inset(0.673)],
      [0.809, ly + (wagon ? 0.022 : 0.057), z - inset(0.809)],
      [
        0.893,
        ly + (van ? 0.048 : 0.074),
        z - inset(0.893),
      ],
    ];
    const width = wagon ? 0.091 : van ? 0.061 : 0.076;
    draw(trim, width, ...lamp);
    for (const [x, y, d] of [lamp[0], lamp[3]])
      ball(g, trim, s * x, y, d, width);
    draw(
      0xd4faff,
      0.026,
      ...lamp.map(([x, y, d], j) => [
        x + j * 0.014,
        y + 0.019,
        d + width * (0.962 - j * 0.084),
      ]),
    );
    if (amg || wagon)
      for (let j = 0; j < 2; j++) {
        const x = 0.53 + j * 0.122;
        cyl(
          g,
          white,
          s * x,
          ly - 0.012,
          z + width - inset(x) - 0.008,
          0.032,
          0.026,
          "z",
        );
      }
    if (prius)
      draw(
        white,
        0.018,
        [0.459, ly, z + 0.095],
        [0.452, ly + 0.126, z + 0.037],
        [0.77, ly + 0.162, z - 0.085],
      );
    box(g, trim, s * 0.674, 0.447, z - 0.012, 0.391, 0.162, 0.111, 0.06);
    if (amg)
      for (const y of [0.423, 0.472])
        box(g, steel, s * 0.673, y, z + 0.047, 0.321, 0.011, 0.014);
    else cyl(g, white, s * 0.729, 0.443, z + 0.047, 0.051, 0.024, "z");
    const tail = [
      [0.326, 0.758, -z - 0.019],
      [0.654, 0.784, -z + inset(0.654)],
      [0.817, 0.819, -z + inset(0.817)],
      [0.895, 0.858, -z + inset(0.895) + 0.056],
    ];
    for (const [x, y, d] of [tail[0], tail[3]])
      ball(g, 0x880e2e, s * x, y, d, 0.079);
    draw(0x880e2e, 0.079, ...tail);
    draw(
      0xff2444,
      0.043,
      ...tail.map(([x, y, d], j) => [x + 0.016 * j, y + 0.02, d - 0.049]),
    );
    draw(white, 0.012, [0.38, 0.732, -z - 0.101], [0.634, 0.763, -z - 0.083]);
    if (prius)
      draw(
        0xff2340,
        0.038,
        [0.819, 0.826, -z + 0.068],
        [0.856, 0.532, -z + 0.123],
        [0.731, 0.386, -z + 0.037],
      );
    if (amg || wagon) {
      for (const x of amg ? [0.55, 0.709] : [0.63]) {
        box(g, steel, s * x, 0.304, -z - 0.014, 0.153, 0.113, 0.092, 0.035);
        box(g, trim, s * x, 0.304, -z - 0.061, 0.119, 0.081, 0.017, 0.008);
      }
    }
  }
  box(g, trim, 0, 0.402, z + 0.015, 0.896, 0.136, 0.065, 0.032);
  for (let k = -3; k <= 3; k++)
    box(g, black, k * 0.109, 0.259, -z, 0.035, 0.118, 0.084, 0.014);
  if (wagon || van)
    for (let k = 0; k < 4; k++)
      box(g, 0x465263, 0, 0.547 + k * 0.063, z + 0.044, 0.808, 0.018, 0.015);
  if (prius) {
    ring(g, steel, 0, 0.793, z + 0.078, 0.102, 0.014).scale.y = 0.68;
    ring(g, steel, 0, 0.793, z + 0.078, 0.061, 0.01).scale.x = 0.53;
    dashboardPet(g);
  }
}
function dashboardPet(g) {
  const a = group(g, 0.706, 1.062, 0.978);
  a.rotation.y = 0.27;
  const mint = 0x06e2c3,
    ink = 0x102041;
  cyl(a, ink, 0, 0, 0, 0.17, 0.088);
  ball(a, mint, 0, 0.137, 0, 0.145, 0.135, 0.123);
  ball(a, white, 0, 0.132, 0.066, 0.105, 0.107, 0.082);
  ball(a, mint, 0, 0.289, 0, 0.221, 0.179, 0.178);
  for (const s of [-1, 1]) {
    for (let j = 0; j < 3; j++)
      ball(
        a,
        0xff8a29,
        s * 0.211,
        0.25 + j * 0.067,
        0,
        0.115,
        0.045,
        0.052,
      ).rotation.z = s * (j - 1) * 0.78;
    ball(a, ink, s * 0.087, 0.307, 0.152, 0.041, 0.054, 0.033);
    ball(a, white, s * 0.081, 0.329, 0.178, 0.014);
    ball(a, 0xff5273, s * 0.136, 0.256, 0.129, 0.031, 0.016, 0.018);
    ball(a, mint, s * 0.096, 0.071, 0.097, 0.061, 0.045, 0.066);
  }
  line(a, ink, 0.009, [
    [-0.041, 0.266, 0.177],
    [0, 0.245, 0.179],
    [0.041, 0.266, 0.177],
  ]);
  ball(a, 0xbfff30, 0.034, 0.488, 0, 0.048, 0.092, 0.044).rotation.z = -0.61;
}
