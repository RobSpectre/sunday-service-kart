import * as T from "three";
import { group, part, ball, box, cyl, ring, line } from "./model-parts.js";
import { patch } from "./buddy-art.js";

const cyan = 0x06c5ff, pink = 0xff5098, purple = 0x8056ff, mint = 0x24ffbc;
const gold = 0xffdc26, orange = 0xff7f13, ink = 0x07152f, paper = 0xfffef5;
const both = [-1, 1];

// Bevel a second, smaller face over the orange rim. Rounded tips survive
// even when a kiosk stamp is reduced to a tiny chip in a split view.
function medal(g,x,y,z,size) {
  const root=group(g,x,y,z);
  root.scale.setScalar(size);
  const shape=new T.Shape();
  const pts=Array.from({length:10},(_,i)=>{
    const a=i*Math.PI/5,r=i%2 ? .582 : 1.039;
    return new T.Vector2(r*Math.sin(a),r*Math.cos(a));
  });
  const start=pts[0].clone().lerp(pts[9],.31);
  shape.moveTo(start.x,start.y);
  for(let i=0;i<10;i++) {
    const t=i%2 ? .121 : .31;
    const p=pts[i], a=p.clone().lerp(pts[(i+9)%10],t), b=p.clone().lerp(pts[(i+1)%10],t);
    shape.lineTo(a.x,a.y);
    shape.quadraticCurveTo(p.x,p.y,b.x,b.y);
  }
  shape.closePath();
  const outline=part(root,orange,new T.ExtrudeGeometry(shape,{
    depth:.164, bevelThickness:.081, bevelSize:.082, bevelSegments:6,
  }),0,0,-.112);
  const face=part(root,gold,outline.geometry.clone(),0,.013,.001);
  face.scale.set(.948,.948,1);
  for(const s of both) {
    ball(root,ink,s*.264,.057,.249,.087,.155,.034);
    ball(root,paper,s*.264-.024,.122,.28,.031,.041,.009);
    ball(root,pink,s*.444,-.084,.251,.103,.062,.023);
    ball(root,0xffb694,s*.444-.03,-.064,.274,.034,.012,.005);
  }
  line(root,ink,.032,[[-.114,-.054,.249],[0,-.132,.249],[.114,-.054,.249]]);
  for(const s of both)ball(root,ink,s*.114,-.054,.249,.032);
  ball(root,0xfff5a9,-.089,.692,.247,.036,.115,.014).rotation.z=-.468;
  ball(root,paper,-.174,.546,.246,.021,.025,.012);
  return root;
}

function chevron(g,x,y,z,k,color) {
  const badge=group(g,x,y,z);
  badge.rotation.x=-Math.PI/2;
  badge.scale.setScalar(k);
  patch(badge,color,0,0,0,[[-.34,-.18],[0,.009],[.34,-.18],[.34,-.01],[0,.193],[-.34,-.01]],.027,.014);
}

function ramp(root) {
  const tilt=group(root,0,-.387,0);
  tilt.rotation.x=.334;
  for(let i=0;i<4;i++) {
    const z=.59-i*.394;
    box(tilt,ink,0,-.082,z,1.82,.221,.424,.047);
    box(tilt,[pink,orange,mint,cyan][i],0,.028,z,1.8,.212,.388,.059);
  }
  for(const z of [.411,-.124]) chevron(tilt,0,.152,z,1.22,paper);
  for(const s of both) {
    box(tilt,ink,.872*s,.128,0,.091,.159,1.622,.031);
    box(tilt,paper,.872*s,.217,.081,.072,.026,1.392,.013);
  }
  const hoop=group(root,0,.644,-.719);
  hoop.scale.x=1.256;
  ring(hoop,orange,0,0,0,.604,.108);
  ring(hoop,gold,0,0,.071,.606,.084);
  for(let i=0;i<20;i++) {
    const a=i*Math.PI/10;
    ball(hoop,paper,.601*Math.sin(a),.601*Math.cos(a),.161,.034);
  }
  medal(root,0,.653,-.561,.475);
}

function balloons(root) {
  for(const [x,y,z,r,c,gloss] of [
    [0,.691,-.345,.548,cyan,0x99faff],
    [-.617,.217,.016,.49,pink,0xffb6ce],
    [.626,.219,.03,.498,purple,0xc698ff],
  ]) {
    const balloon=group(root,x,y,z);
    balloon.rotation.z=-.33*x;
    ball(balloon,c,0,0,0,r,r*1.17,r);
    cyl(balloon,c,0,-1.243*r,0,.185*r,.246*r,"y",.052*r);
    ball(balloon,gloss,-.369*r,.618*r,.754*r,.141*r,.279*r,.082*r).rotation.set(-.47,-.17,-.482);
    ball(balloon,paper,-.359*r,.661*r,.783*r,.097*r,.166*r,.069*r).rotation.set(-.47,-.17,-.482);
    ball(balloon,paper,-.516*r,.352*r,.818*r,.06*r);
    line(root,c,.027,[[x*.789,y-r*1.1,z],[x*.673,-.507,z+.06],[x*.055,-.971,.254]]);
  }
  for(const s of both) {
    const ribbon=group(root,0,-.733,.287);
    ribbon.rotation.z=s*.412;
    patch(ribbon,s===1?pink:purple,0,0,0,[[-.106,0],[.106,0],[.106,-.494],[0,-.403],[-.106,-.494]],.031,.014);
  }
  medal(root,0,-.576,.354,.486);
}

function gates(root) {
  for(const s of both) {
    const arch=group(root,s*.569,0,0);
    const c=s===-1?cyan:purple;
    const deep=s===-1?0x0059bb:0x390d87;
    box(arch,ink,0,-.518,.234,1.118,.143,1.055,.073);
    box(arch,deep,0,-.468,.234,1.101,.111,1.048,.034);
    for(const side of both) {
      box(arch,deep,.441*side,.012,0,.258,1.163,.453,.056);
      for(let i=0;i<3;i++)
        box(arch,c,side*.437,-.246+i*.325,.115,.243,.318,.353,.043);
      box(arch,ink,.437*side,-.338,.059,.268,.212,.531,.037);
      box(arch,paper,side*.429,.021,.301,.069,.436,.02,.008);
    }
    box(arch,c,0,.57,.051,1.116,.289,.5,.097);
    box(arch,deep,0,.48,.129,.539,.117,.291,.032);
    for(const z of [.207,.562])chevron(arch,0,-.407,z,.772,mint);
    medal(arch,0,.834,.342,.362);
  }
}

export const stationNames = ["Sky Ramp", "Paint Pop", "Turbo Gates", "Star"];
export function stationModel(id) {
  const root = group();
  [ramp, balloons, gates, g => medal(g,0,0,0,1)][id](root);
  return root;
}
