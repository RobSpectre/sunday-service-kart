import { labCoat } from "./lab-coat.js";
import * as T from "three";
import { group, part, box, ball, cyl, ring, line, patch } from "./model-parts.js";
import { coiffure, lock, band, frames } from "./driver-details.js";
import { face, faceGeometry } from "./faces.js";
import { ada, zelda } from "./dog-drivers.js";

const dark = 0x121528, slate = 0x343953, silver = 0xbfd7e7, ivory = 0xfff6d7;
const ice = 0x51efff, red = 0xff163a, gold = 0xffbd30, wine = 0xaf1634;
const green = 0x5aba2f, leather = 0x743b24;

// IDs 0–5 keep their original drivers and karts. Each costume has its own
// readable outline, colours and detail on both sides of the head joint.
export const costumes = [
  { name: "Callan", kart: 5, color: 0x24dfff, paint: 0x008aa9, make: glider,
    top: dark, pants: dark, glove: slate, trim: ice, shoe: 0x536583 },
  { name: "Gavin", kart: 1, color: 0xffe92e, paint: wine, make: wizard,
    top: 0x231c34, pants: 0x241b26, glove: wine, trim: gold, shoe: 0x29283c },
  { name: "Brian", kart: 3, color: 0x84dd1f, paint: green, make: explorer,
    top: green, pants: 0x202a4c, glove: 0x334880, trim: ivory, shoe: leather,
    sleeve: ivory, boots: true },
  { name: "Nolan", kart: 2, color: 0xb8125f, paint: 0x2a3041, make: pilot,
    top: 0x242536, pants: dark, glove: dark, trim: red, shoe: slate },
  // The family's two dogs. Fur for a suit, paws for gloves and shoes.
  { name: "Ada", kart: 4, color: 0xff5fe0, paint: 0xd92fb8, make: ada, dog: true, sign: "ADA",
    top: 0xe9e2d8, pants: 0x4a4753, glove: 0xfffaf1, trim: 0xff5fa8, shoe: 0xfffaf1 },
  { name: "Zelda", kart: 0, color: 0x08808c, paint: 0x0c9384, make: zelda, dog: true, sign: "GOOD DOG",
    top: labCoat.fur, pants: labCoat.fur, glove: labCoat.cream, trim: 0x08d1c0, shoe: labCoat.cream },
];
export const costume = id => costumes[id - 6];
// The browser gives each driver one kart. Costumes share six chassis.
// The desktop garage also ships these paint jobs for their own drivers.
export const liveries = [10, 11];
export const chassisOf = id => costume(id)?.kart ?? id;

export function dress(body, head, id, outfit) {
  const { shoulders, waist, sleeve } = frames[id];
  const { top } = outfit;
  cyl(body, top, 0, -.306, 0, .21, .3);
  // The rounded yoke meets the arm pivots on both the web and desktop rigs.
  cyl(body, top, 0, -.81, 0, .51*waist, .56, "y", .49*shoulders).scale.z = .88;
  ball(body, top, 0, -.557, 0, .53*shoulders, .223, .414);
  ball(body, top, 0, -1.043, 0, .51*waist, .115, .38);
  for (const side of [-1,1])
    ball(body, top, side*.468*shoulders, -.63, .012, .22*sleeve, .237, .215);
  outfit.make(body, head, id);
}

function child(head, id, hair) {
  const skin = id === 7 ? 0xffbe92 : 0xffc28f;
  const skull = part(head, skin, faceGeometry(id), 0, 0, 0);
  skull.scale.set(.75, .68, .68);
  skull.material = face(id, skin, hair);
  coiffure(head, 0, hair);
  ball(head, 0xff9965, 0, -.1, .66, .088, .071, .089);
  ball(head, ivory, -.028, -.077, .739, .018, .008, .007);
  for (const s of [-1,1]) {
    ball(head, skin, .729*s, -.048, .025, .136, .167, .109);
    ball(head, 0xf68a66, .766*s, -.052, .115, .063, .091, .028);
    lock(head, hair, .643*s, .245, .213, .108, .256, .173, Math.PI + s*.31, s*.18);
  }
}

function wizard(body, head, id) {
  const hair = 0xb9793a;
  child(head, id, hair);
  for (let i = -3; i <= 3; i++) {
    const x = i * .174;
    lock(head, i%2 ? 0xd59d61 : hair, x, .564-.49*x*x, .441-.64*x*x,
      .178, .238+.041*Math.cos(i*2.7), .226, Math.PI+.68*x-.44, .19);
  }
  for (let i = -2; i <= 2; i++)
    lock(head, i%2 ? 0xd19259 : hair, .204*i, .728-.025*i*i, .086,
      .193, .212, .369, -.33, .26);
  // Open robe, grey jumper and the striped tie under a white collar.
  box(body, 0x797384, 0, -.786, .349, .416, .547, .159, .07);
  for (const s of [-1,1]) {
    const lapel = group(body, s*.321, -.771, .298);
    lapel.rotation.y = s*.54;
    box(lapel, dark, 0, 0, 0, .289, .696, .15, .044);
    box(lapel, wine, -s*.13, 0, .075, .046, .673, .045, .017);
    ball(body, wine, s*.393, -.48, .01, .308, .141, .402).rotation.z = -s*.241;
    line(body, wine, .083, [[s*.583,-.53,.126],[s*.393,-.485,.362],[s*.187,-.618,.44]]);
    line(body, gold, .014, [[s*.583,-.576,.194],[s*.407,-.556,.431],[s*.18,-.686,.495]]);
    patch(body, ivory, 0, -.475, .455, [[0,0],[s*.19,.066],[s*.15,-.154]]);
    line(body, wine, .018, [[s*.17,-.938,.431],[0,-1.007,.431]]);
    line(body, gold, .009, [[s*.17,-.967,.431],[0,-1.036,.431]]);
  }
  patch(body, wine, 0, -.51, .476, [[0,-.369],[-.071,-.312],[-.036,0],[.036,0],[.071,-.312]]);
  for (let i=0; i<3; i++)
    box(body, gold, 0, -.614-.089*i, .508, .094+.017*i, .028, .01).rotation.z = .47;
  box(body, wine, 0, -.525, .507, .137, .101, .072, .029);
  const crest = group(body,.329,-.794,.389);
  crest.rotation.y = .54;
  patch(crest,gold,0,0,0,[[-.092,.081],[.092,.081],[.072,-.048],[0,-.115],[-.072,-.048]]);
  patch(crest,wine,0,0,.025,[[-.068,.059],[.068,.059],[.051,-.039],[0,-.084],[-.051,-.039]]);
  patch(crest,ivory,0,0,.053,[[0,.05],[.012,.01],[.044,0],[.012,-.01],[0,-.052],[-.012,-.01],[-.044,0],[-.012,.01]]);
  // A folded hood on the back of the robe shows above the car seat.
  ball(body,wine,0,-.541,-.293,.508,.278,.184);
  line(body,gold,.024,[[-.412,-.523,-.405],[0,-.765,-.42],[.412,-.523,-.405]]);
}

function explorer(body, head, id) {
  const hair = 0x955529;
  child(head, id, hair);
  for (let i = -2; i <= 2; i++) {
    const x = i*.211;
    lock(head, i%2 ? hair : 0xad6530, x, .489-.35*x*x, .548-.76*x*x,
      .153, .21, .157, 3.73+.64*x, .31);
  }
  // Knit cap curls down the back, clear of the shoulders in a turn.
  ball(head, green, .006, .615, -.141, .824, .48, .845);
  ball(head, 0x4aa824, .308, .645, -.68, .554, .387, .618).rotation.z = -.56;
  ball(head, green, .654, .379, -.89, .236, .428, .272).rotation.z = .607;
  ball(head, 0x97d944, .873, .026, -.926, .112);
  const hem = group(head,0,.403,-.058);
  hem.rotation.x = -.201;
  band(hem, 0x74c92d, .194,.84,.887);
  const edge = ring(hem,0x39791b,0,-.091,0,.835,.019);
  edge.rotation.x = Math.PI/2;
  edge.scale.y = 1.053;
  for (const s of [-1,1])
    patch(body, ivory, 0, -.449, .386, [[0,0],[s*.224,.045],[s*.292,-.129],[s*.074,-.085],[0,-.193]]);
  // The diagonal satchel strap follows the curve of the green tunic.
  line(body, leather, .067, [[-.431,-.41,-.047],[-.45,-.51,.179],[-.289,-.564,.354],[.108,-.79,.397],[.397,-.941,.193],[.415,-1.018,-.058]]);
  const clasp = group(body,.106,-.776,.439);
  clasp.rotation.z = -.489;
  box(clasp,gold,0,0,0,.142,.141,.068,.026);
  box(clasp,leather,0,0,.033,.082,.081,.024,.009);
  cyl(body,leather,0,-1.012,0,.43,.149).scale.z = .963;
  box(body,silver,0,-1.012,.417,.215,.151,.039,.018);
  box(body,leather,0,-1.012,.445,.148,.091,.025,.009);
  box(body,silver,.051,-1.012,.464,.095,.022,.015,.006);
  box(body,leather,-.353,-1.019,.24,.172,.198,.157,.033).rotation.y = -.582;
  ball(body,gold,-.37,-1.022,.332,.025);
}

// Wrap a mirrored lens around the helmet. Baked highlights and sky reflections
// keep the visor readable in the browser and on mobile graphics in Unity.
function lens(head, width, arc, depth, top, bottom, light) {
  const cols = 88, rows = 32;
  const geometry = new T.PlaneGeometry(1, 1, cols, rows);
  const pos = geometry.attributes.position;
  const colors = new T.BufferAttribute(new Float32Array(pos.count * 3), 3);
  const cyan = new T.Color(light), blue = new T.Color(0x08112b), tint = new T.Color();
  const point = (u, v) => {
    const x = Math.abs(u);
    return [u*width, bottom(x)*(1-v) + top(x)*v, depth-arc*u*u-.096*(v-.5)**2];
  };
  for (let i=0; i<pos.count; i++) {
    const u = 2*pos.getX(i), v = pos.getY(i)+.5;
    pos.setXYZ(i,...point(u,v));
    const stripe = Math.abs(u - .46*v + .626);
    const glint = Math.exp(-((stripe/.063)**4)) + Math.exp(-(((stripe-.141)/.024)**2));
    const sky = Math.abs(v - .643 + .172*u*u);
    tint.lerpColors(blue, cyan, .021 + .34*v*v + .139*Math.exp(-sky*8));
    tint.addScalar(.211*v*glint);
    if (v < .15) tint.multiplyScalar(.25);
    colors.setXYZ(i,tint.r,tint.g,tint.b);
  }
  geometry.setAttribute("color", colors);
  geometry.computeVertexNormals();
  const glass = new T.Mesh(geometry, new T.MeshStandardMaterial({vertexColors:true, roughness:.19}));
  head.add(glass);
  for (const v of [0,1]) {
    const rim = Array.from({length:41}, (_,k) => point(k/20-1,v));
    line(head,dark,.051,rim);
    line(head,slate,.018,rim.map(([x,y,z]) => [x,y+.021,z+.044]));
  }
  for (const s of [-1,1])
    line(head,dark,.051,[point(s,0),point(s,.5),point(s,1)]);
}

function glider(body, head) {
  ball(head, dark, 0, .04, -.078, .844, .829, .816);
  ball(head, slate, 0, -.24, .075, .733, .536, .616);
  const strap = group(head,0,.096,-.065);
  band(strap,slate,.222,.857,.861);
  const pixels = [dark,0x155383,0x008baf,ice,ivory];
  for (const s of [-1,1]) {
    const ear = group(head,s*.782,.078,.085);
    box(ear,dark,0,0,0,.183,.384,.358,.072);
    box(ear,silver,s*.099,0,0,.039,.212,.239,.017);
    box(ear,dark,s*.119,0,0,.036,.153,.179,.013);
    box(ear,ice,s*.138,0,0,.023,.082,.086);
    const wing = group(body, s*.505, -.295, -.193);
    wing.rotation.set(-.113,s*.318,s*.58);
    wing.scale.set(.86,.76,1);
    box(wing,dark,s*.146,-.177,0,.619,.784,.155,.055);
    box(wing,dark,s*.363,.155,0,.364,.246,.176,.039);
    // Block-print feather pattern on the front and reverse of each wing.
    const rows = ["004441","044442","044422","042221","022311","011210","012100","110101"];
    for (const [j,row] of rows.entries())
      for (let i=0; i<row.length; i++) if (row[i] !== "0")
        box(wing,pixels[row[i]],s*(i*.097-.097),.168-j*.096,0,.096,.096,.19);
    for (const [j,row] of ["0031","0230","3321","1210","1102","0021"].entries()) {
      const r = .497-.007*j;
      for (let i=0; i<row.length; i++) if (row[i] !== "0") {
        const a = s*.197*(i+.5);
        box(body,pixels[row[i]],r*Math.sin(a),-.583-j*.083,.88*r*Math.cos(a),.087,.081,.032).rotation.y=a;
      }
    }
    box(head,slate,s*.451,-.397,.5,.252,.081,.114,.026).rotation.z=s*.56;
  }
  patch(head,dark,0,-.403,.648,[[-.302,-.011],[0,.296],[.302,-.011],[.157,-.273],[-.157,-.273]],.118);
  patch(head,slate,0,-.403,.765,[[-.236,-.008],[0,.222],[.236,-.008],[.12,-.215],[-.12,-.215]]);
  for (let i=-2; i<=2; i++)
    box(head,dark,i*.055,-.448,.804,.029,.207-.041*Math.abs(i),.015,.006);
  lens(head,.752,.437,.859, x=>.46-.103*x**4, x=>-.213-.122*Math.sin(x*Math.PI)+.134*x**6,0x3a95e8);
  box(head,ice,0,.452,.894,.094,.062,.022);
  for (const [x,y] of [[0,0],[1,1],[-1,1],[0,2],[0,-1]])
    box(head,ice,x*.098,.089+y*.099,-.923,.092,.092,.024);
}

function pilot(body, head) {
  ball(head, 0x131829, 0, .002, -.058, .806, .812, .809);
  ball(head, 0x30374d, 0, -.297, .175, .688, .451, .592);
  lens(head,.733,.436,.85, x=>.611-.322*x*x, x=>-.104-.266*x+.118*x**5,0x6c9ad4);
  // The two swept fins sit on articulated ear covers. Red strips also
  // identify the pilot when the visor is facing down the track.
  for (const s of [-1,1]) {
    const hub = group(head,s*.719,-.007,.025);
    cyl(hub,dark,0,0,0,.303,.216,"x");
    cyl(hub,slate,s*.119,0,0,.245,.068,"x");
    ring(hub,red,s*.157,0,0,.159,.025).rotation.y=Math.PI/2;
    cyl(hub,dark,s*.159,0,0,.103,.022,"x");
    const fin = group(hub,0,.039,0);
    fin.rotation.z = -.14*s;
    patch(fin,dark,0,0,-.077,[[-.126,0],[.126,0],[.038,1.168],[-.054,1.137]],.192);
    patch(fin,red,0,0,.117,[[-.063,.188],[.039,.208],[.009,.994]],.012);
    box(fin,red,0,.671,-.092,.046,.784,.019,.006);
    const ribbon = group(body,s*.44,-.479,.197);
    ribbon.rotation.z = s*.191;
    patch(ribbon,red,0,0,0,[[-.077,.226],[.073,.226],[.093,-.31],[.002,-.221],[-.073,-.318]]);
    box(body,slate,s*.268,-.765,.326,.28,.14,.068,.027).rotation.y = s*.611;
    box(body,silver,s*.268,-.738,.37,.215,.025,.029,.01).rotation.y = s*.611;
    for (let i=0; i<3; i++)
      box(body,slate,s*.545,-.529-i*.059,.141,.19,.044,.102,.021).rotation.y = s*.52;
  }
  for (const side of [1,-1]) {
    const halo = group(head,0,side===1 ? -.313 : .076,side===1 ? .794 : -.841);
    if (side === -1) halo.rotation.y = Math.PI;
    cyl(halo,dark,0,0,0,.321,.139,"z");
    ring(halo,slate,0,0,.079,.291,.035);
    ring(halo,red,0,0,.098,.247,.028);
    for (let i=0; i<24; i++) {
      const a = i*Math.PI/12;
      ball(halo,0xff9a86,.248*Math.sin(a),.248*Math.cos(a),.122,.012);
    }
    patch(halo,0x882034,0,0,.067,[[-.139,.077],[.139,.077],[0,-.147]]);
    patch(halo,dark,0,0,.091,[[-.106,.054],[.106,.054],[0,-.112]]);
  }
  box(body,slate,0,-.772,.424,.11,.556,.042,.017);
  box(body,silver,0,-.772,.448,.024,.546,.015,.006);
  box(body,silver,0,-.572,.474,.049,.094,.034,.012);
  cyl(body,dark,0,-1.028,0,.484,.093).scale.z=.92;
  box(body,red,0,-1.028,.455,.125,.072,.031,.013);
}
