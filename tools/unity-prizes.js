// Race prizes share a silhouette between the slot reel, the kart and the
// launched model. Model them at pickup scale, with the camera looking down Z.
import * as T from "three";
import { group, cyl, box, ball } from "../models.js";

const ink=0x132143, red=0xf9323f, coral=0xff7522, gold=0xffb203, lemon=0xffef70;
const aqua=0x38f9ee, blue=0x135ee8, cream=0xfffbe2, violet=0x7222dc;

function emblem(parent, color, x, y, z, size, bolt=false) {
  const points=bolt ? [[.03,1],[-.71,-.16],[-.07,-.16],[-.28,-1],[.75,.3],[.13,.3],[.62,1]]
    : Array.from({length:10},(_,i) => {
      const a=i*Math.PI/5, r=i%2 ? .5 : 1;
      return [Math.sin(a)*r,Math.cos(a)*r];
    });
  const path=new T.Shape(points.map(([x,y])=>new T.Vector2(x*size,y*size)));
  const mesh=new T.Mesh(new T.ExtrudeGeometry(path,{depth:.03,bevelSize:.016,bevelThickness:.012,bevelSegments:2}),
    new T.MeshStandardMaterial({color, roughness:.32, metalness:.12}));
  mesh.position.set(x,y,z);
  parent.add(mesh);
  return mesh;
}
function hoop(parent, color, x, y, z, radius, width) {
  const mesh=new T.Mesh(new T.TorusGeometry(radius,width,10,36),new T.MeshStandardMaterial({color,roughness:.37}));
  mesh.position.set(x,y,z);
  parent.add(mesh);
  return mesh;
}

export function prize(id) {
  const root=group();
  if (id===16) {
    const club=group(root);
    club.rotation.z=.49;
    cyl(club,gold,-.32,0,0,.104,1.64,"x");
    for(let i=0;i<7;i++) cyl(club,i%2?ink:blue,-1+i*.086,0,0,.135,.088,"x");
    ball(club,red,-1.13,0,0,.16,.17,.17);
    cyl(club,ink,.41,0,0,.38,1.54);
    cyl(club,red,.41,0,0,.407,1.09);
    for(const s of [-1,1]){
      cyl(club,gold,.41,.52*s,0,.44,.15);
      cyl(club,ink,.41,.65*s,0,.43,.12);
      cyl(club,aqua,.41,.76*s,0,.39,.13);
      cyl(club,cream,.41,.83*s,0,.31,.052);
      const patch=group(club,.41,0,s*.37);
      patch.rotation.y=s>0?0:Math.PI;
      cyl(patch,ink,0,0,0,.346,.078,"z");
      cyl(patch,gold,0,0,.05,.294,.065,"z");
      emblem(patch,cream,0,0,.09,.229);
    }
  } else if (id===17) {
    const wand=group(root);
    wand.rotation.z=.53;
    cyl(wand,ink,-.55,0,0,.18,.93,"x");
    for(let i=0;i<5;i++) cyl(wand,blue,-.94+.13*i,0,0,.204,.073,"x");
    cyl(wand,gold,-.1,0,0,.31,.26,"x");
    cyl(wand,ink,.3,0,0,.225,.63,"x");
    for(let i=0;i<4;i++) cyl(wand,aqua,.086+.143*i,0,0,.308-i*.023,.089,"x");
    ball(wand,blue,.67,0,0,.31,.32,.32);
    ball(wand,cream,.76,.09,.18,.101);
    for(const s of [-1,1]){
      const lightning=emblem(wand,lemon,.83,s*.52,0,.314,true);
      lightning.rotation.z=-.71*s;
      const patch=group(wand,-.1,0,.29*s);
      patch.rotation.y=s>0?0:Math.PI;
      emblem(patch,cream,0,0,0,.251,true);
    }
  } else if (id===18) {
    // A wind-up festival noisemaker with a star-shaped key.
    const orb=group(root);
    orb.rotation.z=-.23;
    ball(orb,violet,0,0,0,.62);
    cyl(orb,ink,0,0,0,.633,.31);
    for(const s of [-1,1]){
      cyl(orb,aqua,0,.164*s,0,.624,.081);
      const patch=group(orb,0,0,.607*s);
      patch.rotation.y=s>0?0:Math.PI;
      cyl(patch,gold,0,0,0,.297,.085,"z");
      emblem(patch,cream,0,0,.06,.244);
    }
    for(let i=0;i<10;i++){
      const stud=group(orb);
      stud.rotation.y=Math.PI*(i+.5)/5;
      for(const s of [-1,1]) ball(stud,lemon,0,.357*s,.479,.076);
    }
    cyl(orb,ink,0,.582,0,.265,.185);
    cyl(orb,gold,0,.72,0,.205,.174);
    hoop(orb,lemon,0,.991,0,.197,.055);
  } else if (id===19) {
    // A Kansas thunderhead with swept feather vanes and a funnel tail.
    for(const side of [-1,1]){
      const wing=group(root,side*.42,.25,0);
      wing.rotation.z=side*.49;
      for(let i=0;i<3;i++) {
        const len=.69-i*.115;
        ball(wing,i===0?gold:i===1?cream:aqua,side*len,-i*.19,0,len,.126,.164);
      }
    }
    for(let i=0;i<5;i++){
      const funnel=group(root,Math.sin(i*1.15)*.112,-.23-.153*i,0);
      funnel.rotation.z=.16;
      ball(funnel,i%2?blue:ink,0,0,0,.58-i*.102,.166,.55-i*.093);
      hoop(funnel,aqua,0,0,0,.545-i*.099,.039).rotation.x=Math.PI/2;
    }
    ball(root,blue,0,.36,0,.694,.568,.632);
    for(const s of [-1,1]){
      ball(root,blue,s*.46,.111,0,.415,.387,.481);
      const brow=group(root);
      brow.rotation.y=s>0?0:Math.PI;
      ball(brow,ink,0,.203,.519,.556,.299,.122);
      for (const side of [-1,1]){
        ball(brow,lemon,side*.22,.201,.621,.153,.074,.054).rotation.z=side*.42;
      }
      emblem(brow,lemon,0,.702,.508,.275,true);
    }
  } else if (id===20) {
    box(root,ink,0,.63,0,.89,.49,.276,.126);
    box(root,aqua,0,.788,0,.67,.161,.296,.064);
    box(root,0x067c78,0,0,0,1.73,1.19,.815,.19);
    box(root,ink,0,.152,0,1.763,.139,.829,.059);
    box(root,0x0df5b4,0,.381,0,1.75,.372,.83,.135);
    for(const s of [-1,1]){
      for(const side of [-1,1]){
        box(root,gold,.564*side,.142,s*.421,.212,.34,.091,.041);
        box(root,ink,.564*side,.146,s*.471,.099,.056,.029,.012);
      }
      cyl(root,ink,0,-.033,s*.438,.391,.08,"z");
      for(let i=0;i<2;i++) box(root,cream,0,-.032,s*.51,i?.181:.584,i?.58:.178,.077,.028);
    }
  } else throw new Error("Unknown kart prize " + id);
  return root;
}
