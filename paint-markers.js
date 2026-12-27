import * as T from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";

// Original HideoutView / HideoutGuns / HideoutTools IDs, enamel colours and
// silhouettes. Every style launches washable paint. No ammo limit, so a child
// can always play the next balloon station. Cadences are in 60 Hz ticks.
// Driver and kart are the paint each of them takes from one hit. The bigger
// number decides how many hits knock a kart out. Push is how hard it shoves,
// and a marker that can pop a kart into the air says so.
function marker(id, name, color, shade, light, ticks, speed, driver, kart, push, extra) {
  return { id, name, color, shade, light, ticks, speed, driver, kart, push, ...extra };
}
export const markers = [
  marker(0, "Bubble", 0xfff9e9, 0x98b4cc, 0xffffff, 27, 66, 15, 25, 2.4),
  marker(1, "Spritz", 0x24c7ff, 0x1149a5, 0xaaefff, 11, 66, 8, 12, .9),
  marker(2, "Scatter", 0xff8b26, 0xcb3e16, 0xffde74, 34, 61, 20, 34, 5, { spread: true }),
  marker(3, "Grape", 0xb368ff, 0x5c27ad, 0xf6b8ff, 14, 85, 14, 15, 1.4),
  marker(4, "Rocket", 0x49f88c, 0x138150, 0xd8ffae, 40, 66, 45, 100, 9, { size: .65, pop: true }),
  marker(7, "Zap", 0x22e6ff, 0x234acf, 0xc3fcff, 24, 77, 34, 14, 2.6),
  marker(12, "Scope", 0x42ffd0, 0x04655a, 0xcfffff, 41, 135, 50, 30, 5.4, { pop: true }),
  marker(13, "Whirl", 0xff5c26, 0x761b39, 0xffe18c, 8, 72, 6, 9.5, .8),
  marker(14, "Cannon", 0xff398e, 0x9e164f, 0xffd5eb, 36, 90, 35, 50, 6.6, { size: .52, pop: true }),
  marker(15, "Burst", 0xd1ff36, 0x3e6336, 0xf5ffc4, 31, 83, 15, 20, 1.7, { burst: true }),
  marker(16, "Lever", 0xffcb60, 0x7b3425, 0xffefb1, 33, 112, 50, 26, 4.6, { pop: true }),
  marker(17, "Plasma", 0x34eaff, 0x273391, 0xc3fffa, 20, 75, 24, 34, 3.2, { size: .49 }),
  marker(18, "Portal", 0xa158ff, 0x4c1286, 0xeacbff, 26, 101, 32, 34, 3),
];
// With no kart around them a driver takes the worst of it, half as much again.
export const footShare = 1.5;
export const footPaint = marker => footShare * Math.max(marker.driver, marker.kart);

const ink = 0x182039, navy = 0x293657, steel = 0x70869d, silver = 0xbcd4d9;
const gold = 0xffc235, ivory = 0xfff9e9, mint = 0x34f7cf, sides = [-1, 1];

// One vertex-coloured mesh per design, shared by its crate signs and riders.
export function markerGeometry({ id, color: c, shade: s, light: l }) {
  const pieces = [];
  function add(g, tint, x, y, z, angle) {
    g.rotateZ(angle).translate(x, y, z);
    g.deleteAttribute("uv");
    const rgb = new T.Color(tint);
    const n = g.attributes.position.count;
    const colors = new Float32Array(n * 3);
    for (let i = 0; i < n; i++) rgb.toArray(colors, 3 * i);
    g.setAttribute("color", new T.BufferAttribute(colors, 3));
    pieces.push(g);
  }
  const tile = (tint, x, y, w, h, d, degrees = 0, z = 0) =>
    add(new T.BoxGeometry(w, h, d), tint, x, y, z, degrees * Math.PI / 180);
  const tube = (tint, a, b, y, r, z = 0) =>
    add(new T.CylinderGeometry(r, r, b-a, 10), tint, (a+b)/2, y, z, Math.PI/2);
  if (id <= 3) {
    const reach = [.42,.65,.92,1.04][id], deep = id === 2 ? .49 : .34;
    tile(ink,-.41,-.27,.35,.87,.32,-17);
    tile(s,-.41,-.27,.26,.7,.34,-17);
    tile(gold,-.5,-.57,.34,.11,.35,-17);
    tile(ink,(reach-.72)*.5,.18,reach+.72,deep+.12,.39);
    tile(c,-.23,.2,.89,deep+.16,.44);
    tile(l,-.25,.23+deep*.5,.75,.08,.46);
    tile(s,-.21,.1-deep*.5,.86,.11,.45);
    for (const z of id === 2 ? [-.145,.145] : [0]) {
      const r = id === 2 ? .134 : .166;
      tube(navy,reach-.075,reach+.24,.18,r,z);
      tube(gold,reach+.1,reach+.22,.18,r+.028,z);
      tube(c,reach+.24,reach+.26,.18,r*.65,z);
    }
    tile(ink,reach-.09,.49,.084,.155,.09);
    tile(l,reach-.09,.565,.089,.066,.097);
    if (id === 1) tile(navy,.14,-.21,.25,.47,.27,11);
    if (id === 2) {
      tile(0x922938,.53,-.12,.51,.19,.47);
      for (let n=0;n<4;n++) tile(gold,.35+n*.12,-.13,.049,.21,.5);
    }
    if (id === 3) {
      tile(ink,-.81,.09,.4,.36,.32,12);
      tile(c,-.94,.08,.16,.48,.37);
      tile(navy,.09,-.25,.28,.53,.31,18);
      tile(c,.14,.52,.61,.16,.23);
    }
    for (const side of sides) {
      tile(navy,-.27,.19,.55,.23,.035,0,.23*side);
      for (let j=0;j<=id;j++) tile(ivory,-.46+.125*j,.19,.068,.15,.03,-16,.255*side);
      tile(c,reach*.55,.22,reach*.54,.085,.045,0,.208*side);
    }
  } else if (id === 4) {
    tile(ink,-.18,.07,1.97,.55,.52);
    tile(s,-.2,.09,1.7,.48,.56);
    tile(c,-.23,.17,1.68,.26,.57);
    tile(gold,-1.12,.07,.17,.75,.68);
    tile(navy,-.36,-.39,.34,.56,.31,-12);
    tile(gold,.74,.07,.17,.69,.61);
    tile(c,1.09,.07,.55,.55,.55,45);
    for (const side of sides) for (const j of sides)
      tile(ivory,.13,j*.09+.07,.29,.10,.04,-j*42,side*.3);
  } else if (id === 7) {
    tile(ink,-.33,0,1.51,.19,.19);
    for (let j=0;j<6;j++) tile(j%2 ? s : gold,-1+j*.1,0,.085,.228,.23);
    tile(gold,-1.093,0,.12,.3,.3);
    tile(gold,-.15,0,.224,.52,.51);
    for (let j=0;j<4;j++) tile(c,.07+j*.154,0,.088,.44,.44);
    tile(s,.77,0,.48,.48,.46,45);
    tile(l,.77,0,.21,.21,.49,45);
    for (const side of sides) tile(gold,.92,.46*side,.16,.401,.14,-27);
  } else if (id === 12) {
    tile(ink,-1.16,.05,.17,.62,.4);
    tile(s,-.86,.19,.63,.24,.35);
    tile(c,-.86,-.11,.59,.09,.26,21);
    tile(ink,-.35,-.24,.24,.55,.26,-18);
    tile(steel,.04,-.23,.27,.35,.26,7);
    tile(ink,-.13,.11,1.14,.38,.37);
    tile(s,-.1,.11,.94,.29,.41);
    tile(c,-.1,.15,.96,.08,.43);
    tube(steel,.44,1.39,.10,.078);
    tube(navy,1.16,1.59,.10,.145);
    tube(c,1.56,1.62,.10,.164);
    for (let n=0;n<3;n++) tile(ink,1.24+.114*n,.1,.06,.13,.305,18);
    tile(navy,-.29,.37,.37,.18,.19);
    tube(steel,-.73,.15,.56,.118);
    for (const side of sides) {
      const x = -.29+.37*side;
      tube(ink,x-.09,x+.09,.56,.192);
      tube(c,x-.105,x+.105,.56,.133);
      tube(ivory,x-.109,x+.109,.59,.047,.04);
    }
  } else if (id === 13) {
    tube(ink,-1.06,.08,0,.43);
    tube(s,-.88,-.21,0,.46);
    tube(c,-.21,-.10,0,.47);
    tile(ink,-.38,-.42,.27,.62,.29,-16);
    tile(ink,-.51,.6,.64,.12,.16);
    for (const side of sides) tile(steel,-.51+side*.27,.49,.11,.25,.15);
    for (let j=0;j<5;j++) tile(j ? gold : ivory,-.82+.128*j,0,.082,.41,.92,17);
    for (let n=0;n<6;n++) {
      const y = Math.cos(n*Math.PI/3)*.272, z = Math.sin(n*Math.PI/3)*.272;
      tube(n%2 ? silver : steel,.07,1.32,y,.092,z);
      tube(c,1.3,1.42,y,.113,z);
    }
    for (const x of [.18,1.03]) {
      tube(ink,x-.107,x+.107,0,.396);
      tube(gold,x-.037,x+.037,0,.408);
    }
  } else if (id === 14) {
    tile(ink,-.2,-.18,.36,.77,.28,-19);
    tile(s,-.24,-.29,.29,.45,.31,-19);
    tile(gold,-.32,-.52,.39,.105,.33,-19);
    tile(ink,-.12,.18,.66,.39,.34);
    tile(gold,-.42,.4,.19,.13,.14,-32);
    tube(ink,-.08,.38,.16,.355);
    tube(c,-.04,.34,.16,.37);
    for (let j=0;j<6;j++) {
      const a = (j+.5)*Math.PI/3;
      tube(s,.01,.29,.16+.345*Math.cos(a),.053,.345*Math.sin(a));
    }
    tile(ink,.58,.19,.55,.43,.34);
    tile(gold,.58,.25,.54,.083,.36);
    tile(l,.75,.46,.08,.12,.09);
    tube(steel,.79,1.01,.19,.25);
    tube(gold,.89,.98,.19,.269);
  } else if (id === 15) {
    tile(ink,-.78,.09,.75,.39,.31);
    tile(s,-.68,-.22,.26,.53,.23,18);
    tile(c,-.59,-.46,.32,.097,.28,18);
    tile(steel,-1.14,.04,.12,.57,.32);
    tile(ink,-.17,-.23,.235,.52,.24,-19);
    tile(s,.084,.09,1.29,.4,.36);
    tile(c,.11,.284,1.29,.105,.38);
    tile(ink,.55,-.09,.5,.17,.32,12);
    for (let j=0;j<3;j++) tile(c,.11+j*.18,.055,.097,.212,.41,-21);
    tile(ink,-.14,.37,.47,.102,.22);
    tube(ink,-.27,.004,.54,.15);
    tube(l,-.28,.015,.54,.099);
    tube(steel,.71,1.14,.15,.106);
    tube(ink,1.05,1.32,.15,.151);
    tube(c,1.12,1.18,.15,.162);
    tube(silver,1.32,1.34,.15,.082);
  } else if (id === 16) {
    tile(s,-.85,.025,.97,.35,.24,7);
    tile(ink,-1.34,-.035,.105,.45,.258);
    tile(c,-1.235,-.022,.056,.37,.25);
    tile(0xbb6c35,-.398,.078,.58,.225,.204,11);
    tile(c,-.029,.121,.611,.302,.248);
    tile(s,-.025,.105,.298,.12,.263);
    tile(ink,-.248,.285,.13,.119,.121,-23);
    tube(ink,.22,1.70,.212,.09);
    tube(steel,.26,1.49,.056,.075);
    tile(s,.71,.068,.872,.211,.26);
    tile(c,1.091,.113,.067,.325,.28);
    tile(c,1.51,.151,.062,.307,.2);
    tile(0xe84838,1.54,.327,.077,.098,.058);
    tube(steel,1.64,1.71,.212,.098);
    for (let i=0;i<12;i++) {
      const a = (i+.5)*Math.PI/6;
      tile(gold,-.194+.234*Math.cos(a),-.14+.117*Math.sin(a),
        .53*Math.hypot(.234*Math.sin(a),.117*Math.cos(a)),.052,.072,
        Math.atan2(Math.cos(a),-2*Math.sin(a))*180/Math.PI);
    }
  } else if (id === 17) {
    tile(ink,-.27,-.28,.33,.62,.27,-16);
    tube(s,-.92,-.14,.14,.365);
    tube(ink,-1.03,-.88,.14,.32);
    tube(c,-.87,-.78,.14,.38);
    tube(c,-.14,.89,.14,.24);
    for (let n=0;n<4;n++) tube(l,.01+.215*n,.09+.215*n,.14,.266);
    for (const side of sides) {
      tile(ivory,.31,.14+side*.329,1.56,.165,.255);
      tile(s,.37,.14+side*.336,.83,.091,.265);
    }
    tube(s,.81,1.10,.14,.405);
    tube(ink,1.1,1.24,.14,.354);
    tube(c,1.24,1.30,.14,.262);
    tube(l,1.30,1.34,.14,.187);
  } else if (id === 18) {
    tile(navy,-.35,-.33,.25,.71,.21,-19);
    tile(c,-.42,-.59,.29,.09,.23,-19);
    tube(ink,-.94,.18,.11,.36);
    tube(c,-.99,-.77,.11,.251);
    tube(s,-.79,-.14,.11,.391);
    for (let j=0;j<4;j++) tube(j ? silver : mint,-.75+.16*j,-.68+.16*j,.11,.413);
    tube(gold,.11,.21,.11,.45);
    tube(c,.22,1.25,.11,.144);
    for (let j=-2;j<=2;j++)
      tube(j ? mint : ivory,.69+.12*j,.77+.12*j,.11,.30-.069*Math.abs(j));
    for (const side of sides) {
      tile(s,.36,.11+side*.426,.59,.133,.26,side*12);
      tile(ivory,.87,.11+side*.427,.61,.116,.23,-side*9);
      tile(c,.88,.11+side*.434,.48,.049,.24,-side*9);
    }
    tube(s,1.11,1.33,.11,.41);
    tube(ink,1.3,1.43,.11,.339);
    tube(c,1.43,1.51,.11,.30);
    tube(mint,1.51,1.53,.11,.169);
  }
  return mergeGeometries(pieces);
}
