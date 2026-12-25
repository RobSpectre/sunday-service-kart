import * as T from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";
import { group, part, ball, box, cyl, ring, line } from "./model-parts.js";

const ink = 0x12112b, white = 0xfffef5, cream = 0xffecbd, pink = 0xff6186;
const mint = 0x38fbc5, ice = 0x51efff, aqua = 0x00a8df, sun = 0xffd825, amber = 0xff8215;
const sides = [-1, 1];

// A gently rounded outline for the wing membranes, felt appliqués and badges.
// The shapes face +Z so they share the race drivers' export coordinate system.
export function patch(parent, color, x, y, z, points, depth, bevel) {
  const shape = new T.Shape(points.map(p => new T.Vector2(...p)));
  return part(parent, color, new T.ExtrudeGeometry(shape, {
    depth, bevelEnabled: true, bevelSize: bevel, bevelThickness: bevel, bevelSegments: 3,
  }), x, y, z);
}

export function star(parent, x, y, z, radius, color = sun, count = 5) {
  const points = Array.from({ length: count * 2 }, (_, i) => {
    const angle = Math.PI * i / count, r = i % 2 ? .44 : .87;
    return [Math.sin(angle) * r, Math.cos(angle) * r];
  });
  const badge = patch(parent, color, x, y, z, points, .111, .058);
  badge.scale.setScalar(radius);
  return badge;
}

function joint(parent, name, x, y, z) {
  const node = group(parent, x, y, z);
  node.name = name;
  return node;
}

function eyes(body, x, y, z, r, color, robot = false) {
  const open = joint(body, "eyes", 0, y, z);
  const happy = joint(body, "happy", 0, y, z);
  for (const s of sides) {
    const a = group(open, s * x);
    const b = group(happy, s * x);
    a.rotation.y = b.rotation.y = s * .235;
    a.scale.setScalar(r);
    b.scale.setScalar(r);
    if (robot) {
      box(a, color, 0, 0, 0, 1.36, 2.21, .48, .237);
      box(a, white, -.155, .394, .241, .643, .752, .115, .051);
    } else {
      ball(a, ink, 0, 0, 0, .914, 1.188, .42);
      ball(a, color, 0, -.14, .136, .775, .98, .33);
      ball(a, ink, 0, .096, .226, .684, .854, .304);
      ball(a, white, -.289, .485, .503, .281, .314, .071);
      ball(a, white, .301, -.293, .497, .106);
      ball(a, white, -.093, -.848, .356, .173, .06, .04);
    }
    const tint = robot ? ice : ink;
    line(b, tint, .241, [[-.74, -.11, .284], [0, .591, .498], [.74, -.11, .284]]);
    for (const side of sides) ball(b, tint, side*.74, -.11, .284, .237);
  }
}

function footPair(body, x, y, z, shade, toe) {
  for (const s of sides) {
    const foot = group(body, x*s, y, z);
    foot.rotation.z = s*.215;
    ball(foot, shade, 0, 0, 0, .115, .107, .138);
    for (const i of [-1, 0, 1])
      ball(foot, toe, .057*i, -.041, .101, .038, .032, .045);
  }
}

function cheek(body, s, x, y, z) {
  const blush = group(body, s*x, y, z);
  blush.rotation.y = s*.56;
  ball(blush, pink, 0, 0, 0, .079, .046, .023);
  ball(blush, 0xffd4bf, -.023, .009, .021, .02, .008, .004);
}

function wing(body, s, x, y, z) {
  return joint(body, s < 0 ? "wingL" : "wingR", x*s, y, z);
}

// Pip. Ears like folded kite fabric, and stepped pixel cut-outs in the wings.
function bat(body) {
  const navy = 0x202648, indigo = 0x424ca5, teal = 0x00699d;
  ball(body, navy, 0, -.267, -.092, .32, .308, .29);
  ball(body, teal, 0, -.312, .078, .209, .218, .139);
  footPair(body, .126, -.499, .043, indigo, ice);
  // Cut two matching spherical bands along one latitude, so the edge of
  // the mask stays smooth when viewed at full portrait size.
  for (const [color,start,end] of [[indigo,0,1.124], [navy,1.124,Math.PI]]) {
    const cap = new T.SphereGeometry(1,56,21,0,2*Math.PI,start,end-start);
    part(body,color,cap,0,.089,0).scale.set(.552,.448,.467);
  }
  for (const s of sides) {
    const ear = group(body, s*.315, .374, -.009);
    ear.rotation.z = -s*.467;
    ear.rotation.y = s*.31;
    ball(ear, indigo, 0, .092, 0, .167, .341, .121);
    ball(ear, navy, 0, .108, .047, .143, .297, .107);
    ball(ear, ice, 0, .123, .091, .106, .225, .072);

    const membrane = wing(body, s, .293, -.197, -.123);
    const stepped = [[-.062,.024],[.118,.182],[.352,.331],[.682,.331],[.682,.228],
      [.782,.228],[.782,-.016],[.636,-.016],[.636,-.143],[.469,-.143],
      [.469,-.07],[.325,-.07],[.325,-.204],[.204,-.204],[.204,-.137],[.048,-.137]];
    patch(membrane, navy, 0, 0, 0, stepped.map(([u,v]) => [u*s,v]), .057,.026);
    for (const [row, tile] of ["...444", "..43213", ".321224", "123431", ".1221"].entries()) {
      for (let col=0;col<tile.length;col++) {
        if(tile[col] === ".") continue;
        const shade = [null, teal, aqua, ice, 0xbdfbff][tile[col]];
        box(membrane, shade, s*(.155+.091*col), .276-.081*row, .03, .089, .079, .125);
      }
    }
    cheek(body, s, .35, -.052, .345);
    // The little teeth sit above a smile.
    cyl(body, white, s*.067, -.088, .465, .004, .072, "y", .031);
  }
  eyes(body, .212, .099, .441, .133, aqua);
  ball(body, 0x332749, 0, -.054, .462, .113, .066, .029);
  ball(body, pink, 0, -.087, .48, .058, .031, .017);
  ball(body, 0x6051c6, 0, .006, .49, .049, .034, .033);
  for (const [u,v] of [[0,0],[1,1],[-1,1],[0,2]])
    box(body, v===1 ? aqua : ice, u*.064, .301+v*.06, .424-v*.053, .066,.066,.031).rotation.x = -.65;
  const tail = joint(body,"tail",0,-.337,-.261);
  line(tail, navy,.037, [[0,0,0],[.077,-.125,-.166],[.221,-.214,-.241]]);
  box(tail,ice,.236,-.235,-.228,.127,.127,.127,.017).rotation.z = .715;
}

// Twinkle. Fan the tips of each wing out from the shoulder and offset
// each feather in depth, so the fan also reads from the side.
function owl(body) {
  const chestnut=0x953c2d, caramel=0xdc702b, wine=0x9c163b, plum=0x5d2052;
  ball(body,chestnut,0,-.246,-.031,.375,.342,.298);
  ball(body,cream,0,-.26,.009,.322,.309,.291);
  for(const s of sides) {
    const fan = wing(body,s,.279,-.181,-.081);
    ball(fan,chestnut,s*.184,-.014,0,.282,.198,.122).rotation.z=s*.19;
    for (let i=0; i<4; i++) {
      const feather = group(fan,s*.238,-.021-.019*i,.015*i);
      feather.rotation.z = s*(.51-.403*i);
      const len=.286-i*.026;
      ball(feather, i%2 ? chestnut : caramel, s*len,0,0,len+.046,.108,.101);
      ball(feather, i%2 ? amber : sun, s*(len*1.51),0,.079,len*.387,.051,.061);
    }
    for(let i=0;i<3;i++)
      ball(fan, amber, s*(.178+.063*i), .062-.061*i,.117,.076,.046,.028).rotation.z=-s*.49;
  }
  footPair(body,.166,-.535,.098,amber,sun);
  ball(body,wine,0,-.226,0,.431,.103,.383);
  for(const z of [-.05,.03]) box(body,wine,-.295,-.421,z+.25,.117,.396,.069,.024).rotation.z=-.241;
  box(body,sun,-.334,-.534,.337,.11,.035,.028).rotation.z=-.241;
  star(body,.001,-.275,.371,.118);
  ball(body,caramel,0,.121,.008,.538,.435,.438);
  for(const s of sides) {
    ball(body,cream,s*.207,.105,.244,.297,.299,.214).rotation.z=-s*.173;
    cheek(body,s,.361,-.034,.417);
    ball(body,chestnut,s*.403,.358,0,.091,.188,.156).rotation.z=-s*.622;
  }
  eyes(body,.21,.134,.45,.142,0x348ddd);
  ball(body,amber,0,.016,.456,.071,.092,.069);
  ball(body,sun,0,.048,.478,.079,.047,.076);
  // Miniature bent wizard cap with a star bell at the end.
  const hat = group(body,-.112,.494,-.008);
  hat.rotation.z = .22;
  ball(hat,plum,0,-.013,0,.49,.08,.416);
  ball(hat,wine,0,.024,0,.466,.072,.39);
  const rows = [[.014,.358,0],[.089,.323,0],[.196,.251,-.011],[.296,.185,-.035],
    [.362,.139,-.069],[.414,.082,-.132],[.44,.038,-.211],[.449,.001,-.241]];
  const cone = new T.LatheGeometry(rows.map(([y,r])=>new T.Vector2(r,y)),40);
  const p = cone.attributes.position;
  for(let i=0;i<p.count;i++)p.setX(i,p.getX(i)+rows[i%rows.length][2]);
  cone.computeVertexNormals();
  part(hat,plum,cone,0,0,0);
  cyl(hat,wine,0,.104,0,.324,.081,"y",.278);
  cyl(hat,sun,0,.077,0,.33,.023,"y",.314);
  star(hat,-.228,.452,.049,.143);
  star(hat,.104,.245,.254,.098);
  const tail=joint(body,"tail",0,-.375,-.232);
  for(const s of [-1,0,1])
    ball(tail,s ? chestnut : amber,.09*s,-.098,-.162,.085,.077,.236).rotation.set(-.41,-s*.288,0);
}

// Sprout. A pear-shaped belly, curled horns and a flexible leafy tail.
function dragon(body) {
  const leaf=0x75db34, pine=0x00964c, lime=0xb6f44b, teal=0x009f93;
  ball(body,pine,0,-.27,-.052,.325,.326,.282);
  ball(body,leaf,0,-.265,.029,.314,.325,.286);
  ball(body,cream,0,-.322,.189,.232,.235,.16);
  for(const s of sides) {
    const sail = wing(body,s,.244,-.197,-.168);
    const edge = [[-.056,-.032],[.083,.118],[.331,.29],[.579,.384],[.698,.361],
      [.614,.28],[.726,.023],[.565,.087],[.463,.045],[.438,-.123],[.32,-.067],[.18,-.074],[.15,-.173]];
    patch(sail,teal,0,0,0,edge.map(([u,v])=>[s*u,v]),.038,.024);
    line(sail,leaf,.038,[[0,0,.049],[s*.325,.267,.049],[s*.655,.367,.049]]);
    line(sail,mint,.023,[[s*.313,.256,.063],[s*.473,.168,.063],[s*.691,.049,.063]]);
    line(sail,mint,.021,[[s*.291,.225,.055],[s*.341,.036,.056],[s*.424,-.078,.059]]);
    ball(sail,lime,s*.665,.376,.038,.059);
    ball(body,leaf,s*.245,-.305,.199,.099,.159,.109).rotation.z=-s*.544;
    ball(body,lime,s*.192,-.406,.258,.087,.067,.072);
  }
  footPair(body,.17,-.54,.059,pine,cream);
  ball(body,leaf,0,.127,.019,.516,.422,.444);
  for(const s of sides) {
    const ear=group(body,s*.428,.243,-.016);
    ear.rotation.z=-s*.911;
    ball(ear,pine,0,.118,0,.104,.213,.116);
    ball(ear,lime,0,.134,.069,.067,.154,.064);
    const horn=group(body,s*.317,.406,-.099);
    horn.rotation.z=-s*.39;
    cyl(horn,amber,0,.11,0,.117,.261,"y",.081);
    ball(horn,sun,0,.241,0,.082);
    cyl(horn,sun,0,.28,-.037,.092,.183,"y",.029).rotation.x=-.54;
    ball(horn,cream,0,.361,-.085,.038);
    cheek(body,s,.362,-.011,.329);
  }
  for(const s of [-1,1])
    ball(body,s===1?pine:teal,s*.072,.525,.017,.082,.17,.08).rotation.z=-s*.51;
  eyes(body,.214,.177,.426,.124,teal);
  ball(body,cream,0,-.027,.357,.281,.174,.191);
  ball(body,lime,0,.018,.369,.29,.123,.186);
  for(const s of sides)
    ball(body,pine,s*.087,.045,.547,.022,.032,.01).rotation.z=-s*.35;
  line(body,0x793336,.015,[[-.089,-.064,.528],[0,-.093,.536],[.089,-.064,.528]]);
  for (const s of sides) ball(body,0x793336,s*.089,-.064,.528,.015);
  const tail=joint(body,"tail",0,-.389,-.188);
  line(tail,pine,.082,[[0,0,0],[-.249,-.067,-.143],[-.427,-.16,-.199],[-.526,-.158,-.211],[-.628,-.063,-.221]]);
  ball(tail,leaf,-.632,-.026,-.22,.081,.137,.073).rotation.z=-.251;
  ball(tail,lime,-.686,-.048,-.206,.065,.139,.068).rotation.z=.99;
}

// A curved display with baked sky and horizon reflections. The smooth
// superellipsoid is a closed surface even when Zip rolls upside down.
function display(body, color, x, y, z) {
  const geometry = new T.SphereGeometry(1, 48, 32);
  const p = geometry.attributes.position;
  const tint = new T.BufferAttribute(new Float32Array(p.count * 3), 3);
  const curve = u => Math.sign(u) * Math.abs(u)**.53;
  const dark = new T.Color(ink), blue = new T.Color(0x48548b), c = new T.Color();
  for (let i=0;i<p.count;i++) {
    const u = curve(p.getX(i)), v = curve(p.getY(i));
    p.setXYZ(i,u,v,curve(p.getZ(i)));
    const light = Math.max(0,v-.094*u*u+.033*u);
    const shine = Math.exp(-(((u-.36*v+.461)/.083)**2));
    c.lerpColors(dark,blue,.72*light+.19*shine*light);
    tint.setXYZ(i,c.r,c.g,c.b);
  }
  if (color === ink) geometry.setAttribute("color", tint);
  geometry.computeVertexNormals();
  part(body,color,geometry,0,.113,color===ink?.171:.126).scale.set(x,y,z);
}

// Zip. Raised red ear cups flank a dark curved display. The halo and
// two articulated fans are independently visible from the chase angle.
function bot(body) {
  const navy=0x28304c, red=0xff123a, cherry=0xc91438, cloud=0xd2eeff;
  ball(body,navy,0,-.272,-.018,.29,.245,.251);
  ball(body,cloud,0,-.307,.043,.252,.208,.245);
  box(body,ink,0,-.324,.269,.217,.116,.066,.032);
  for(const i of [-1,0,1]) box(body,i===1?pink:red,i*.058,-.324,.309,.038,.064,.017,.006);
  for(const s of sides) {
    const fan=wing(body,s,.231,-.255,-.03);
    cyl(fan,navy,s*.142,0,0,.09,.321,"x");
    ball(fan,red,s*.312,-.006,0,.167,.213,.167);
    ball(fan,cloud,s*.312,.054,.024,.152,.139,.152);
    cyl(fan,ink,s*.312,-.126,0,.171,.096);
    cyl(fan,red,s*.312,-.173,0,.142,.052);
    ball(fan,ice,s*.312,-.203,0,.079,.102,.079);
  }
  box(body,navy,0,.114,0,1.091,.803,.837,.309);
  box(body,cloud,0,.151,.039,1.082,.784,.82,.284);
  display(body,cherry,.532,.376,.351);
  display(body,ink,.507,.341,.35);
  for(const s of sides) {
    cyl(body,red,s*.514,.145,0,.226,.161,"x");
    cyl(body,ink,s*.608,.145,0,.168,.069,"x");
    cyl(body,ice,s*.644,.145,0,.091,.016,"x");
    const antenna=group(body,s*.327,.422,.004);
    antenna.rotation.z=-s*.41;
    box(antenna,navy,0,.102,0,.147,.375,.121,.057);
    box(antenna,red,0,.157,.029,.106,.293,.102,.047);
    ball(antenna,red,0,.289,0,.077);
    ball(antenna,pink,-.019,.309,.062,.026);
    ball(body,pink,s*.316,.019,.505,.047,.023,.014);
  }
  eyes(body,.206,.138,.524,.099,ice,true);
  line(body,ice,.018,[[-.071,.076,.527],[0,.034,.528],[.071,.076,.527]]);
  for(const s of sides)ball(body,ice,s*.071,.076,.527,.018);
  const tail=joint(body,"tail",0,-.517,0);
  ring(tail,red,0,0,0,.236,.04).rotation.x=Math.PI/2;
  ball(tail,ice,0,-.014,0,.14,.072,.14);
}

// Merge the paint of each joint once. This keeps a buddy under eight
// draw calls even with four views, with identical geometry in Unity.
function bake(node, material) {
  const pieces = [];
  node.updateMatrixWorld(true);
  node.traverse(m => {
    if (!m.isMesh) return;
    const g = m.geometry;
    g.applyMatrix4(m.matrixWorld);
    const n = g.attributes.position.count;
    if (!g.index) g.setIndex(Array.from({length:n}, (_,i)=>i));
    if (!g.attributes.color) {
      const c = new T.BufferAttribute(new Float32Array(n*3),3);
      const {r,g:green,b} = m.material.color;
      for (let i=0;i<n;i++) c.setXYZ(i,r,green,b);
      g.setAttribute("color",c);
    }
    pieces.push(g);
  });
  node.clear();
  node.add(new T.Mesh(mergeGeometries(pieces), material));
  for (const p of pieces) p.dispose();
}

export const buddyNames = ["Pip", "Twinkle", "Sprout", "Zip"];
export function buddyModel(id) {
  const body = group();
  [bat,owl,dragon,bot][id](body);
  const flash = joint(body,"glints",0,.297,.014);
  for(const [x,y,r] of [[-.725,.311,.158],[.713,.417,.126],[.16,.681,.114]])
    star(flash,x,y,0,r,sun,4);
  const material = new T.MeshStandardMaterial({vertexColors:true, roughness:.46});
  const joints = body.children.filter(c=>c.name);
  for(const node of joints) {
    body.remove(node);
    const origin = node.position.clone();
    node.position.setScalar(0);
    bake(node,material);
    node.position.copy(origin);
  }
  bake(body,material);
  body.add(...joints);
  return body;
}
