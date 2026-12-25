import * as T from "three";
import { group, part, ball, box, cyl, ring, line } from "../model-parts.js";
import { star } from "../buddy-art.js";
import { stationModel } from "../station-art.js";

const amber = 0xff7404, honey = 0xffaa06, gold = 0xffd820, lemon = 0xfff269;
const teal = 0x0666af, cyan = 0x00ccea, mint = 0x33ffe2, foam = 0xbffff0;
const pink = 0xff2e93, berry = 0xc71070, violet = 0x6928d6, plum = 0x31095c;
const navy = 0x17295a, paper = 0xfffdf1, both = [-1, 1];

// Each row gives the radius, elevation and enamel colour of one band.
// Two soft-box reflections keep the deep curves visible at HUD scale.
function lathe(parent, rows) {
  const geo = new T.LatheGeometry(rows.map(([r, y]) => new T.Vector2(r, y)), 144);
  const p = geo.attributes.position;
  const tints = new T.BufferAttribute(new Float32Array(p.count * 3), 3);
  const white = new T.Color(paper), tint = new T.Color();
  const gleam = x => Math.exp(-x*x);
  for (let i = 0; i < p.count; ++i) {
    const angle = Math.atan2(p.getX(i), p.getZ(i));
    const edge = .49*gleam((angle + .84) / .159) + .27*gleam((angle - 1.29) / .096);
    tint.setHex(rows[i % rows.length][2]).lerp(white, edge);
    tints.setXYZ(i, tint.r, tint.g, tint.b);
  }
  geo.setAttribute("color", tints);
  const m = new T.Mesh(geo, new T.MeshStandardMaterial({
    vertexColors: true, roughness: .32, metalness: .1, side: T.DoubleSide,
  }));
  parent.add(m);
  return m;
}

function raised(parent, color, shape, z, depth, bevel) {
  return part(parent, color, new T.ExtrudeGeometry(shape, {
    depth, bevelEnabled: true, bevelThickness: bevel, bevelSize: bevel, bevelSegments: 4,
    curveSegments: 14,
  }), 0, 0, z);
}

function feather(parent, x, y, angle, scale, color) {
  const quill = group(parent, x, y, 0);
  quill.rotation.z = angle;
  quill.scale.setScalar(scale);
  const shape = new T.Shape();
  shape.moveTo(0, -.13);
  shape.bezierCurveTo(.39, -.16, .696, .022, .769, .412);
  shape.bezierCurveTo(.792, .522, .751, .546, .677, .481);
  shape.bezierCurveTo(.401, .243, .237, .238, .048, .234);
  shape.bezierCurveTo(-.067, .232, -.109, -.099, 0, -.13);
  raised(quill, teal, shape, -.103, .168, .061);
  raised(quill, color, shape, .088, .042, .053);
  const sheen = [[.19,.201,.191],[.441,.272,.191],[.655,.402,.191]];
  line(quill, foam, .017, sheen);
  for (const end of [sheen[0], sheen[2]]) ball(quill, foam, ...end, .017);
}

function trophy() {
  const cup = group();
  // Broad feathered handles silhouette the sides of the bowl.
  for (const side of both) {
    const wing = group(cup, side*.69, .48, -.086);
    wing.scale.x = side;
    wing.rotation.y = side*.206;
    feather(wing, -.065, -.441, -.37, .74, 0x04b5eb);
    feather(wing, .064, -.214, -.167, .84, cyan);
    feather(wing, .117, .107, .091, 1, mint);
  }
  lathe(cup, [
    [0,-1.25,navy],[.73,-1.25,navy],[.789,-1.21,navy],[.789,-1.155,navy],
    [.786,-1.13,teal],[.76,-1.1,cyan],[.699,-.825,navy],[.686,-.8,teal],
    [.676,-.793,honey],[.7,-.746,gold],[.68,-.696,lemon],[.53,-.681,honey],
    [.5,-.615,amber],[.366,-.588,gold],[.24,-.49,lemon],[.216,-.32,honey],
    [.264,-.26,amber],[.305,-.245,lemon],[.322,-.19,gold],[.282,-.163,amber],
    [.432,-.102,honey],[.595,.053,amber],[.698,.207,amber],[.786,.427,honey],
    [.843,.728,gold],[.876,1.079,gold],[.903,1.1,amber],[.947,1.122,honey],
    [.972,1.171,gold],[.96,1.228,lemon],[.89,1.254,lemon],[.818,1.234,honey],
    [.78,1.172,amber],[.71,.538,0xc45203],[.52,.132,honey],[0,.114,amber],
  ]);
  ring(cup, gold, 0, -1.166, 0, .79, .033).rotation.x = Math.PI / 2;
  ring(cup, lemon, 0, -.703, 0, .662, .029).rotation.x = Math.PI / 2;
  box(cup, amber, 0, -.978, .74, .799, .306, .138, .062);
  box(cup, gold, 0, -.957, .786, .748, .247, .093, .042);
  for (const side of both)
    ball(cup, paper, side*.288, -.953, .83, .038, .038, .021);
  star(cup, 0, -.958, .826, .097, amber, 4);

  // Seat the familiar mascot against a turquoise enamel medallion.
  const badge = group(cup, 0, .521, .936);
  badge.rotation.x = -.067;
  cyl(badge, amber, 0, 0, -.068, .605, .207, "z");
  cyl(badge, teal, 0, 0, .022, .56, .146, "z");
  ring(badge, lemon, 0, 0, .071, .574, .038);
  ring(badge, cyan, 0, 0, .094, .492, .037);
  const face = stationModel(3);
  badge.add(face);
  face.scale.setScalar(.537);
  face.position.set(0, -.017, .116);
  star(cup, -1.138, 1.22, .31, .157, lemon, 4);
  star(cup, 1.138, 1.19, .22, .112, gold, 4);
  return cup;
}

function splat(root) {
  const outline = new T.Shape();
  outline.moveTo(-.67, .09);
  outline.bezierCurveTo(-.77,.162,-1.133,.071,-1.233,.292);
  outline.bezierCurveTo(-1.342,.554,-1.072,.706,-.845,.532);
  outline.bezierCurveTo(-.622,.371,-.421,.472,-.602,.852);
  outline.bezierCurveTo(-.769,1.236,-.259,1.323,-.215,.983);
  outline.bezierCurveTo(-.161,.506,.002,.526,.134,.667);
  outline.bezierCurveTo(.338,.891,.518,.765,.515,.577);
  outline.bezierCurveTo(.508,.291,.666,.16,.882,.264);
  outline.bezierCurveTo(1.324,.498,1.327,-.124,.986,-.112);
  outline.bezierCurveTo(.591,-.113,.62,-.3,.798,-.487);
  outline.bezierCurveTo(1.041,-.744,.787,-.985,.551,-.758);
  outline.bezierCurveTo(.231,-.46,.095,-.669,.155,-.979);
  outline.bezierCurveTo(.249,-1.434,-.402,-1.448,-.304,-.925);
  outline.bezierCurveTo(-.23,-.572,-.422,-.511,-.737,-.719);
  outline.bezierCurveTo(-1.107,-.98,-1.213,-.443,-.841,-.422);
  outline.bezierCurveTo(-.548,-.405,-.467,-.046,-.67,.09);
  raised(root, berry, outline, .193, .106, .048);
  raised(root, pink, outline, .283, .089, .046);
  for (const [x,y,r,angle] of [[-.469,.998,.087,-.56],[-1.11,.478,.102,-.69],
    [-.224,-1.103,.064,.42],[1.01,.198,.058,-.59],[.67,-.661,.059,.57]]) {
    ball(root, 0xffc6df, x, y, .413, r*.55, r, .018).rotation.z = angle;
  }
}

function brush(root) {
  const pen = group(root, .039, .048, .53);
  pen.rotation.z = -.698;
  lathe(pen, [
    [0,.036,teal],[.183,.049,teal],[.162,.364,cyan],[.116,.738,mint],
    [.159,1.08,cyan],[.179,1.225,teal],[.168,1.314,cyan],[.134,1.368,mint],
    [.085,1.397,mint],[.049,1.41,foam],[0,1.415,foam],
  ]);
  box(pen, navy, 0, -.103, 0, .698, .52, .341, .113);
  box(pen, 0xb0ddff, 0, -.062, .059, .666, .433, .321, .089);
  for (const y of [.151,-.273])
    box(pen, paper, 0, y, .062, .69, .082, .34, .037);
  for (const side of both) ball(pen, 0x416cac, side*.189, -.071, .213, .047);
  box(pen, lemon, 0, .199, .017, .484, .056, .282, .027);

  const bristles = new T.Shape();
  bristles.moveTo(-.284,-.314);
  bristles.lineTo(.288,-.314);
  bristles.bezierCurveTo(.313,-.636,.351,-.967,-.087,-1.123);
  bristles.bezierCurveTo(-.311,-1.204,-.554,-1.194,-.464,-1.065);
  bristles.bezierCurveTo(-.261,-.789,-.319,-.635,-.284,-.314);
  raised(pen, honey, bristles, -.094, .204, .057);
  raised(pen, 0xffe293, bristles, .081, .065, .049);
  const dip = new T.Shape();
  dip.moveTo(-.31,-.689);
  dip.bezierCurveTo(-.094,-.795,-.117,-.539,.09,-.654);
  dip.lineTo(.295,-.721);
  dip.bezierCurveTo(.334,-1.104,-.287,-1.338,-.498,-1.126);
  dip.bezierCurveTo(-.381,-.968,-.32,-.819,-.31,-.689);
  raised(pen, violet, dip, -.1, .294, .059);
  line(pen, 0xea97ff, .028, [[-.23,-.834,.249],[-.263,-.95,.249],[-.339,-1.037,.249]]);
}

function paintAward() {
  const badge = group();
  const rim = group(badge);
  rim.rotation.x = Math.PI/2;
  lathe(rim, [
    [0,-.24,amber],[1,-.24,amber],[1.112,-.186,honey],[1.146,-.117,amber],
    [1.153,.088,honey],[1.111,.162,gold],[1.024,.18,lemon],[.942,.159,gold],
    [.919,.123,amber],[.901,.094,plum],[0,.094,violet],
  ]);
  cyl(badge, violet, 0, 0, .106, .879, .067, "z");
  ring(badge, 0x9c50ff, 0, 0, .137, .832, .041);
  splat(badge);
  brush(badge);
  for (const [x,y,r] of [[-1.036,.865,.108],[-.77,1.202,.064],[1.174,-.504,.095]]) {
    ball(badge, pink, x, y, .21, r);
    ball(badge, 0xffccfa, x - .32*r, y + .4*r, .21 + .82*r, .268*r);
  }
  star(badge, .516, -.389, .442, .189, lemon, 4);
  star(badge, -.735, .706, .444, .143, paper, 4);
  return badge;
}

export function renderPrizes() {
  const renderer = new T.WebGLRenderer({ alpha: true, antialias: true });
  renderer.setSize(1280, 1280, false);
  const stage = new T.Scene();
  stage.add(new T.HemisphereLight(0xfffaff, 0xbebde4, 1.99));
  for (const [x,y,z,color,n] of [[-4,7,6,0xffefda,2.16],[5,3,1,0xc1ebff,1.27],[3,4,-6,0xffe8ce,2.47]]) {
    const light = new T.DirectionalLight(color, n);
    light.position.set(x, y, z);
    stage.add(light);
  }
  const makeCanvas = (w, h) => {
    const c = document.createElement("canvas");
    c.width = w;
    c.height = h;
    return c;
  };
  const proof = makeCanvas(466, 236);
  const gallery = proof.getContext("2d");
  gallery.imageSmoothingQuality = "high";
  for (let row = 0; row < 2; ++row) {
    gallery.fillStyle = row ? "#c9edff" : "#12183b";
    gallery.fillRect(0, row*118, 466, 118);
  }
  const images = [trophy(), paintAward()].map((item, i) => {
    const r = [1.77, 1.44][i];
    const camera = new T.OrthographicCamera(-r, r, r, -r, .1, 30);
    camera.position.set(...[[-.69,2.02,10],[1.25,.94,10]][i]);
    camera.lookAt(0, 0, 0);
    stage.add(item);
    renderer.render(stage, camera);
    stage.remove(item);
    const canvas = makeCanvas(640, 640);
    const ctx = canvas.getContext("2d");
    ctx.imageSmoothingQuality = "high";
    ctx.drawImage(renderer.domElement, 0, 0, 640, 640);
    for (let row = 0; row < 2; ++row) {
      gallery.drawImage(canvas, 17 + i*111, row*118 + 11, 96, 96);
      gallery.drawImage(canvas, 286 + i*82, row*118 + 35, 48, 48);
    }
    return canvas.toDataURL("image/png").split(",")[1];
  });
  renderer.dispose();
  return { images, proof: proof.toDataURL("image/png").split(",")[1] };
}
