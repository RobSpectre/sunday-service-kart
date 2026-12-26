import { carnivalDeck } from "./carnival-deck.js";
import * as T from "three";
import { RoundedBoxGeometry } from "three/examples/jsm/geometries/RoundedBoxGeometry.js";
import { group, box, cyl, ball, luminous } from "./scenery-parts.js";
import { moving } from "./cosmo-parts.js";
import { beam } from "./landmark-parts.js";
import { spectators } from "./scenery.js";
import { dressSky } from "./cloud-park.js";

const navy=0x22255f, plum=0x54259b, lilac=0xa390ff, blue=0x3872ec, sky=0x18c5ff;
const gold=0xffcf29, peach=0xff833b, lemon=0xffed8d, mint=0x2fedc1;
const white=0xfff8ec, blush=0xff90bc, rose=0xf63878, cherry=0xdd225e;
const colors=[rose,peach,gold,mint,sky,lilac], both=[-1,1], tau=2*Math.PI;

// Shared silhouettes. The ordinary scenery batcher instances each shape per
// cell in the browser and carries the same vertex colours to the native mesh.
const molds=new Map();
function mold(obj,name,make){
  if(!molds.has(name)){
    const g=make(), p=g.attributes.position;
    g.computeBoundingBox();
    const {min,max}=g.boundingBox;
    const tint=new Float32Array(p.count*3);
    for(let i=0;i<p.count;i++){
      const height=(p.getY(i)-min.y)/(max.y-min.y);
      tint[3*i]=.85+.15*height;
      tint[3*i+1]=.88+.12*height;
      tint[3*i+2]=1;
    }
    g.setAttribute("color",new T.BufferAttribute(tint,3));
    molds.set(name,g);
  }
  obj.userData.shape="toy-"+name;
  obj.userData.prototype=molds.get(name);
  return obj;
}
const soft=(...args)=>mold(box(...args),"block",()=>new RoundedBoxGeometry(1,1,1,1,.105));
const puff=(...args)=>mold(ball(...args),"puff",()=>new T.SphereGeometry(1,12,8));
const lamp=(...args)=>luminous(puff(...args));

function starMold(){
  const path=new T.Shape();
  function tip(i) {
    let a=i*tau/10;
    return new T.Vector2(Math.sin(a),Math.cos(a)).multiplyScalar(i%2===0?.92:.5);
  }
  for(let i=0;i<10;i++){
    let p=tip(i),q=p.clone().lerp(tip(i-1),.165),r=p.clone().lerp(tip(i+1),.165);
    if(i===0)path.moveTo(q.x,q.y);else path.lineTo(q.x,q.y);
    path.quadraticCurveTo(p.x,p.y,r.x,r.y);
  }
  path.closePath();
  let g=new T.ExtrudeGeometry(path,{
    curveSegments:3,depth:.18,bevelThickness:.084,bevelSize:.081,bevelSegments:2,
  });
  g.translate(0,0,-.09);
  return g;
}

function face(a,x,y,z,r,sleep=false){
  const f=group(a,x,y,z);
  f.scale.setScalar(r);
  for(const s of both){
    if(sleep){
      for(const t of both)beam(f,navy,s*.24,.015,-.013,s*.24+t*.105,.068,-.01,.039);
    }else{
      puff(f,navy,s*.22,.04,0,.075,.139,.03);
      lamp(f,white,s*.22+.018,.086,-.028,.025);
    }
    puff(f,blush,s*.361,-.092,.013,.103,.058,.032);
    beam(f,navy,0,-.19,-.015,s*.103,-.112,-.015,.039);
  }
}
function star(a,x,y,z,size,smile=false){
  const g=group(a,x,y,z);
  g.scale.setScalar(size);
  mold(box(g,gold,0,0,0,1,1,1),"star",starMold);
  if(smile){
    face(g,0,0,-.177,.93);
    puff(g,white,.069,.603,-.18,.034,.097,.019).rotation.z=-.4;
  }
  return g;
}

function flags(a,x,y,z,color){
  cyl(a,peach,x,y+1.7,z,.126,3.7);
  puff(a,gold,x,y+3.61,z,.38);
  for(let i=0;i<3;i++)
    soft(a,color,x+i*1.36+.73,y+2.63-.18*Math.sin(i*2),z,.04+1.37,1.42-i*.2,.15);
}

function turret(a,x,z,h,r,accent,trim){
  const mount=group(a,x,0,z);
  cyl(mount,white,0,h*.5,0,r,h);
  for(const [y,radius,tall,tint] of [[.91,1.11,2,accent],[3,1.06,1,gold],
    [h-4,1.05,1,trim],[h-1,1.16,2,accent],[h+.38,1.2,.88,gold]])
    cyl(mount,tint,0,y,0,r*radius,tall);
  for(let n=0;n<7;n++){
    const bay=group(mount);
    bay.rotation.y=n*tau/7;
    for(let y=h-9;y>=6;y-=8.2){
      soft(bay,trim,0,y,-r,2.5,5.2,.48);
      soft(bay,navy,0,y,-r-.23,1.71,4.2,.52);
      box(bay,lemon,0,y+.33,-r-.55,1.7,.28,.2);
      box(bay,lemon,0,y,-r-.55,.25,4.1,.2);
      box(bay,gold,0,y-2.41,-r-.5,2.9,.43,1);
    }
    puff(bay,white,0,h-1,-r*1.155,.4);
  }
  const rise=r*2.69;
  cyl(mount,accent,0,h+rise*.5+1,0,1.28*r,rise,"y",.16);
  cyl(mount,trim,0,h+rise*.4+1.2,0,.845*r,1.04,"y",.744*r);
  puff(mount,gold,0,h+rise+1,0,.83);
  flags(mount,0,h+rise+.83,0,accent);
}

// Standalone models face -Z so the thumbnail and course use one design.
export function toyboxCastle(){
  const a=group();
  box(a,plum,0,4.1,1,61,8.2,24);
  soft(a,sky,0,9.4,1,63,4,25);
  soft(a,white,0,17,1,52,14,23);
  soft(a,lilac,0,23.8,1,54,2.4,24);
  for(let i=-5;i<=5;i++){
    soft(a,white,i*4.91,26,-9,3.12,3.8,3);
    if(Math.abs(i)>=2){
      soft(a,blue,i*4.91,17,-10.6,3.1,7,.52);
      soft(a,sky,i*4.91,17,-10.92,1.96,5.92,.47);
      box(a,gold,i*4.91,17,-11.18,.26,5.9,.3);
    }
  }
  for(const s of both){
    turret(a,s*21,9,34,6.4,blue,sky);
    turret(a,s*31,-8,23,5.8,rose,blush);
    turret(a,s*11,-12,19,4.3,mint,sky);
  }
  turret(a,0,4,46,8.57,rose,blush);
  soft(a,white,0,9,-11,17,18,5);
  for(const [tint,r,z] of [[gold,7.4,-13.5],[cherry,6.1,-14.1],[navy,5.3,-14.6]]){
    cyl(a,tint,0,10,z,r,1.01,"z");
    box(a,tint,0,5,z,r*2,10.15,1.05);
  }
  for(let i=-3;i<=3;i++)soft(a,lilac,i*1.21,5,-15.19,.91,10,.26);
  for(const s of both)soft(a,gold,s*.79,4.45,-15.51,.48,1.74,.5);
  cyl(a,plum,0,35,-5.1,9.75,2.8,"z");
  cyl(a,sky,0,35,-6.5,9.04,1.5,"z");
  for(let i=0;i<24;i++)lamp(a,white,9.21*Math.cos(tau*i/24),35+9.21*Math.sin(tau*i/24),-7.32,.28);
  star(a,0,35,-8.23,8.5,true);
  star(a,0,20,-14.3,3.9);
  return a;
}

export function carnivalWheel(animations){
  const a=group(), pivot=group(a,0,40,0);
  const r=31.5;
  soft(a,blue,0,1,0,43,3.7,16.8);
  soft(a,mint,0,3,0,40,1.21,15);
  for(const side of both){
    for(const z of [-5.7,5.7]){
      beam(a,plum,side*17,2,z,0,40,z,2.69);
      beam(a,blush,side*17,2,z-1.25,0,40,z-1.25,.59);
    }
    cyl(a,peach,0,40,side*6,5.5,2,"z");
  }
  cyl(a,blue,0,40,0,3.74,14,"z");
  const cabins=[];
  for(let i=0;i<48;i++){
    const theta=tau*i/48;
    const x=Math.sin(theta),y=Math.cos(theta);
    const u=Math.sin(theta+tau/48),v=Math.cos(theta+tau/48);
    for(const [radius,z,tint,width] of [[r,-2.61,rose,1.15],[r,2.61,blue,.94],[r-3,-2.61,gold,.78]])
      beam(pivot,tint,x*radius,y*radius,z,u*radius,v*radius,z,width);
    lamp(pivot,white,x*r,y*r,-3.28,.44);
    if(i%4!==0)continue;
    for(const s of both)
      beam(pivot,white,0,0,s*2.54,x*r,y*r,s*2.54,.52);
    cyl(pivot,peach,x*r,y*r,0,.6,5.84,"z");
    const pod=group(a,x*r,40+y*r,0);
    const tint=colors[i/4%6];
    soft(pod,tint,0,-5,0,6,2.54,4.95);
    soft(pod,navy,0,-2.63,0,5.31,2.61,4.66);
    soft(pod,white,0,-1,0,6.4,1,5.4);
    soft(pod,tint,0,-.53,0,5.8,.47,4.84);
    soft(pod,gold,0,-2.6,-2.35,.35,2.6,.28);
    if(animations){
      moving(pod,"pod");
      cabins.push([pod,theta]);
    }
  }
  star(a,0,40,-8.5,9.62,true);
  if(animations){
    moving(pivot,"wheel");
    animations.push((t)=>{
      pivot.rotation.z=-t*.083;
      for(const [pod,theta] of cabins){
        pod.position.x=r*Math.sin(theta+t*.083);
        pod.position.y=40+r*Math.cos(theta+t*.083);
      }
    });
  }
  return a;
}

export function balloonRide(color=rose){
  const a=group();
  soft(a,peach,0,1.58,0,5.23,3.19,4.32);
  soft(a,gold,0,3.12,0,5.72,.81,4.84);
  for(const s of both)for(const z of [-1.83,1.83])
    beam(a,navy,s*2.3,3,z,s*3.64,9.44,z*1.51,.21);
  cyl(a,blue,0,8.92,0,3.45,1.2);
  cyl(a,white,0,11.57,0,3.38,4.37,"y",6.5);
  for(let n=0;n<12;n++){
    let angle=n*tau/12;
    const gore=group(a);
    gore.rotation.y=angle;
    puff(gore,n%2?white:color,0,19,-4.84,3.29,9.72,4.28);
  }
  puff(a,gold,0,27.66,0,4,2,4);
  star(a,0,18,-9.3,3.86,true);
  return a;
}

function cloud(a,x,y,z,r){
  const mass=group(a,x,y,z);
  mass.scale.setScalar(r);
  puff(mass,0xc4dbff,0,-.14,0,1.26,.45,.79);
  puff(mass,0xfff7fc,-.77,.05,0,.62,.48,.66);
  puff(mass,0xf8f9ff,.63,.07,.1,.71,.62,.74);
  puff(mass,0xfffcff,-.15,.2,0,.76,.74,.85);
  puff(mass,0xe5faff,.29,-.07,-.48,.65,.46,.52);
  return mass;
}

function island(a,w){
  cyl(a,0x42389f,0,-3.44,0,w*.8,4.61,"y",w);
  cyl(a,mint,0,-.78,0,w,1.57);
  cyl(a,lemon,0,-1.39,0,w*1.01,.45);
  for(let i=0;i<8;i++){
    let t=tau*i/8;
    cloud(a,w*.78*Math.sin(t),-w*.19-4,w*.81*Math.cos(t),w*.36);
  }
}

export function duck(a,x=0,y=0,z=0,size=1){
  const g=group(a,x,y,z);
  g.scale.setScalar(size);
  ball(g,gold,0,.81,.3,1.21,.9,1.49);
  ball(g,peach,0,.72,1.32,.62,.51,.74);
  for(const s of both)
    ball(g,0xffb31e,s*1.06,.89,.19,.37,.61,.98).rotation.x=.27;
  cyl(g,rose,0,1.51,-.34,.86,.27);
  ball(g,gold,0,2.1,-.42,1.02,1,1.02);
  for(const s of both){
    puff(g,navy,.387*s,2.25,-1.346,.124,.181,.07);
    puff(g,white,.366*s,2.31,-1.41,.042);
    puff(g,blush,.633*s,2.01,-1.19,.141,.082,.088);
  }
  soft(g,peach,0,1.956,-1.54,.95,.25,.69);
  soft(g,0xef6019,0,1.816,-1.49,.76,.13,.58);
  puff(g,sky,0,2.94,-.43,.73,.41,.76);
  soft(g,blue,0,2.9,-1,.94,.11,.98);
  puff(g,rose,0,3.33,-.43,.15);
  return g;
}

function sleepy(a){
  cloud(a,0,0,0,18);
  face(a,-3,6.25,-15.02,16,true);
  for(const s of both){
    puff(a,0xdad6ff,12*s,-8,0,3.43,6.18,4.5).rotation.z=-s*.47;
    star(a,s*23,13+s*3,-7,3.15).rotation.z=s*.31;
  }
  const cap=group(a,-6.4,13,-1.9);
  cap.rotation.z=.31;
  cyl(cap,lilac,0,5,0,9,12,"y",1);
  cyl(cap,plum,0,2,0,8.46,1.71,"y",7.35);
  cyl(cap,plum,0,6,0,5.83,1.71,"y",4.5);
  cyl(cap,white,0,.24,0,10.34,2.46);
  puff(cap,gold,0,11,0,2.91);
}

function pinwheel(a,height,r,animations){
  cyl(a,blue,0,height/2,0,.36,height);
  const g=group(a,0,height,-.75);
  for(let i=0;i<6;i++){
    const blade=group(g);
    blade.rotation.z=tau*i/6;
    soft(blade,colors[i],r*.162,r*.52,0,r*.34,r*.91,r*.11).rotation.z=-.4;
  }
  puff(g,gold,0,0,-.5,r*.25);
  moving(g,"spinner");
  animations.push(t=>g.rotation.z=t*.85);
}

function coasterPoint(t){
  return new T.Vector3(46*Math.sin(t),25+16*Math.sin(2*t+.2)+5*Math.cos(3*t),23*Math.cos(t));
}

function ribbonCoaster(a,animations){
  const n=108;
  for(let i=0;i<n;i++){
    const t=tau*i/n;
    const p=coasterPoint(t),q=coasterPoint(t+tau/n);
    const side=new T.Vector3(Math.sin(t),0,Math.cos(t));
    const other=new T.Vector3(Math.sin(t+tau/n),0,Math.cos(t+tau/n));
    for(const s of both){
      const start=p.clone().addScaledVector(side,2.14*s);
      const end=q.clone().addScaledVector(other,2.14*s);
      beam(a,rose,...start.toArray(),...end.toArray(),1.23);
    }
    if(i%2===0){
      beam(a,gold,...p.clone().addScaledVector(side,2.78).toArray(),
        ...p.clone().addScaledVector(side,-2.78).toArray(),.76);
    }
    if(i%6===0){
      const prev=coasterPoint(t-tau/18);
      beam(a,blue,p.x,-5,p.z,p.x,p.y,p.z,1.34);
      beam(a,sky,p.x,-3,p.z,prev.x,prev.y-.54,prev.z,.73);
      cloud(a,p.x,-9,p.z,11.3);
    }
  }
  for(let i=0;i<4;i++){
    const car=group(a);
    soft(car,colors[i],0,2.32,0,4.46,3.53,4.86);
    soft(car,white,0,3.78,0,4.73,.74,5.01);
    puff(car,i===0?gold:colors[5-i],0,5.21,0,1.78);
    const front=group(car);
    front.rotation.y=Math.PI;
    face(front,0,5.4,-1.71,2.5);
    moving(car,"coaster"+i);
    animations.push(seconds=>{
      const t=seconds*.62-i*.18;
      car.position.copy(coasterPoint(t));
      car.quaternion.setFromUnitVectors(new T.Vector3(0,0,1),
        coasterPoint(t+.01).sub(car.position).normalize());
    });
  }
  // A second, vertical loop reads as a roller coaster before the riders
  // come into view, even from the far end of the straight.
  for(let n=0;n<40;n++){
    let p=tau*n/40,q=p+tau/40;
    for(const z of [-2,2])
      beam(a,peach,21*Math.sin(p),22+21*Math.cos(p),z,
        21*Math.sin(q),22+21*Math.cos(q),z,1.81);
    if(n%2===0)box(a,gold,21*Math.sin(p),22+21*Math.cos(p),0,.81,.82,5);
  }
  star(a,0,22,-4,10,true);
}

function carousel(a,animations){
  island(a,23);
  cyl(a,rose,0,1,0,18,2);
  cyl(a,lemon,0,2,0,17,.76);
  cyl(a,peach,0,11,0,2,21);
  const ride=group(a);
  for(let i=0;i<8;i++){
    let p=group(ride);
    p.rotation.y=i*tau/8;
    cyl(p,lilac,12,9,0,.36,16);
    duck(p,12,3+i%2,0,2.82);
    const roof=group(a);
    roof.rotation.y=i*tau/8;
    soft(roof,i%2?white:blush,9.1,16.51,0,18.42,1.81,7.42).rotation.z=-.29;
    lamp(roof,lemon,17.91,13.35,0,1.04);
  }
  cyl(a,rose,0,17.7,0,18.85,6.79,"y",2);
  cyl(a,cherry,0,14.42,0,19.14,1.02);
  star(a,0,24,0,4.16,true);
  moving(ride,"carousel");
  animations.push(t=>ride.rotation.y=-t*.44);
}

function toyTowers(a){
  island(a,32);
  for(let i=-2;i<=2;i++){
    const x=9.41*i,z=5*(i%2),n=5-Math.abs(i);
    for(let j=0;j<n;j++){
      soft(a,colors[(i+2+j)%6],x,4.51+j*9.02,z,9.13,8.98,9.13);
      if(j===n-1)face(a,x,4.51+j*9.02,z-4.59,7.41);
      else if(j%2===0)star(a,x,4.51+j*9.02,z-4.6,3);
      else for(const s of both)soft(a,white,x+s*1.89,4.51+j*9.02,z-4.4,2.31,3.52,.61);
    }
    flags(a,x,n*9.02,z,colors[3-i]);
  }
}

function canopy(a,hoop){
  // Portal feet sit outside the painted racing line. Keep all decorations
  // above a fully charged jump, even at the low point of the bunting.
  const base=hoop?3.86:11.3;
  for(const s of both){
    cyl(a,navy,8.59*s,base*.5,0,.31,base);
    for(let i=0;i<3;i++)soft(a,colors[i],8.59*s,.84+i*1.19,0,1.08,1.13,1.07);
    puff(a,gold,8.59*s,base,0,.71);
  }
  if(hoop){
    for(let ring=0;ring<5;ring++){
      let r=8.15+ring*.41;
      for(let i=0;i<22;i++){
        const p=(i/22-.5)*Math.PI,q=p+Math.PI/22;
        beam(a,colors[4-ring],r*Math.sin(p),base+r*Math.cos(p),0,
          r*Math.sin(q),base+r*Math.cos(q),0,.48);
      }
    }
    for(const s of both)cloud(a,s*8.55,base,-.3,1.43);
  }else{
    for(let i=0;i<16;i++){
      const x=(i-8)*1.075,y=8.9+.032*x*x,b=x+1.075;
      beam(a,navy,x,y,0,b,8.9+.032*b*b,0,.071);
      const p=group(a,x+.55,8.26+.032*(x+.55)**2,0);
      soft(p,colors[i%6],0,.22,0,.91,.83,.098);
      soft(p,colors[i%6],0,-.18,0,.645,.645,.098).rotation.z=Math.PI/4;
    }
  }
}

function pier(a){
  island(a,23);
  soft(a,white,0,4.96,0,31,10,12);
  box(a,rose,0,5.04,0,29.94,8.33,11.93);
  soft(a,navy,0,5,-6.21,27.88,6.31,.52);
  for(let i=-5;i<=5;i++){
    let c=i%2?blush:rose;
    soft(a,c,i*2.88,9.96,-6.67,2.94,.91,6.87).rotation.x=-.24;
    puff(a,c,i*2.88,8.89,-10,1.44,1.13,.55);
  }
  soft(a,white,0,11,0,30,2.06,12);
  for(const s of both)star(a,11*s,14,0,3.85).rotation.z=-s*.16;
  duck(a,0,11.98,0,4.91);
}

function kite(a,color,animations){
  soft(a,color,0,0,0,9.41,9.41,.63).rotation.z=Math.PI/4;
  beam(a,lemon,-6,0,-.43,6,0,-.43,.37);
  beam(a,lemon,0,-6,-.43,0,6,-.43,.37);
  star(a,0,0,-.98,4.21,true);
  for(let i=1;i<=5;i++){
    const x=Math.sin(i*.96)*2.2,y=-5-i*2.2;
    beam(a,white,x,y,0,Math.sin((i-1)*.96)*2.2,y+2.2,0,.14);
    for(const s of both)soft(a,colors[i],x+.63*s,y,0,1.34,.55,.25).rotation.z=s*.54;
  }
  moving(a,"kite");
  animations.push(t=>a.rotation.z=.29*Math.sin(t*1.9));
}

function starsAbove(a){
  for(let i=0;i<7;i++){
    const x=i*7.1-21,y=i*4;
    soft(a,colors[i%6],x,y,0,7.08,7.08,8.12);
    star(a,x,y,-4.23,2.21);
  }
  star(a,21,40,0,9.25,true);
}

// Place every major model against a clear patch of the road plan. Faces
// look back toward the approaching driver, not directly across the road.
export function carnivalWorld({world,route,at,sign,clear}){
  carnivalDeck(world,route);
  const animations=[], plots=[];
  for(const [i,[d,s]] of [[-17,-1],[-17,1],[39,1],[362,1],
    [1360,-1],[1890,1],[2460,-1],[3138,1]].entries()){
    const row=at(d,16.4*s), platform=at(d,16.4*s);
    plots.push({x:row.position.x,z:row.position.z,r:7});
    if(s<0)row.rotation.y+=Math.PI;
    spectators(row,i);
    soft(platform,plum,0,-.64,0,5.9,1.23,14.26);
    soft(platform,colors[i%6],0,-1.47,0,5.26,.57,13.77);
    for(const end of both){
      const pole=group(platform,-1.78*s,0,5.43*end);
      pole.rotation.y=Math.PI/2;
      flags(pole,0,0,0,colors[(i+2)%6]);
      cloud(platform,0,-3,3.68*end,3.31);
    }
  }
  function platform(d,x,r,lead=52) {
    if(!clear(d,x,r))throw Error("No room for Cloud Carnival landmark at "+d);
    const a=at(d,x),eye=route.frame(d-lead).pos;
    plots.push({x:a.position.x,z:a.position.z,r});
    // Islands are level even above a steeply banked corner.
    delete a.userData.slope;
    a.rotation.y=Math.atan2(a.position.x-eye.x,a.position.z-eye.z);
    return a;
  }
  function balloon(d,lane,height,color,size){
    const a=platform(d,lane,size*10);
    const balloon=balloonRide(color);
    balloon.scale.setScalar(size);
    balloon.position.y=height;
    a.add(balloon);
    moving(balloon,"balloon");
    animations.push(t=>balloon.position.y=height+1.44*Math.sin(t*.93+lane));
  }
  for(const {d,side,name} of route.landmarks){
    switch(name){
      case "Balloon Bay":
        balloon(d-68,48*side,8,rose,1.31);
        balloon(d,68*side,18,mint,.91);
        balloon(d+39,36*side,3,peach,.63);
        break;
      case "Cloud Pier":{
        const a=platform(d,39*side,24);
        pier(a);
        sign(a,"CLOUD PIER",0,4.91,-6.61,24,5.88,"#6525b1");
        break;
      }
      case "Sleeping Cloud":{
        const a=platform(d,52*side,28);
        a.position.y+=8;
        sleepy(a);
        break;
      }
      case "Ribbon Coaster":{
        const a=platform(d,65*side,53,124);
        ribbonCoaster(a,animations);
        break;
      }
      case "Pinwheel Park":
        for(let i=-1;i<=1;i++){
          const a=platform(d+i*53,(41+18*(i+1))*side,19);
          island(a,16);
          pinwheel(a,21+7*i,12+3*i,animations);
        }
        break;
      case "Kite Flight":
        for(let i=-1;i<=1;i++){
          let a=platform(d+i*48,(33+8*(i+1))*side,11);
          kite(group(a,0,23+6*i,0),colors[1+i*2+2],animations);
        }
        break;
      case "Star Steps":starsAbove(platform(d,46*side,26));break;
      case "Toybox Castle":{
        const a=platform(d,89*side,61,115);
        a.position.y-=5.6;
        island(a,47);
        a.add(toyboxCastle());
        break;
      }
      case "Block Towers":toyTowers(platform(d,59*side,34));break;
      case "Carousel Corner":carousel(platform(d,49*side,24),animations);break;
      case "Cloud Ferris Wheel":{
        const a=platform(d,56*side,40,182);
        a.scale.setScalar(.82);
        a.position.y-=5;
        island(a,31);
        a.add(carnivalWheel(animations));
        break;
      }
      case "Rainbow Bridge":
        canopy(at(d),true);
        canopy(at(d+28),true);
        break;
      case "Duck Parade":
        for(let i=-1;i<=1;i++){
          let a=platform(d+i*56,(43-9*i)*side,19);
          cloud(a,0,-3,0,14);
          duck(a,0,3,0,i===-1?10:6.21);
        }
        break;
      case "Confetti Arch":
        canopy(at(d),false);
        canopy(at(d+24),false);
        break;
    }
  }
  for(const d of [86,489,1275,1825,2339,2760,3241])
    canopy(at(d),false);
  for(const [d,lane,tint] of [[40,-41,sky],[505,68,blush],[1098,-65,gold],
    [1326,56,rose],[1777,56,sky],[2211,-77,mint],[2590,44,lilac],[3012,81,peach]])
    balloon(d,lane,11,tint,.92);
  const gate=at(0);
  for(const s of both){
    star(gate,s*7.94,9.47,0,1.73,true);
    flags(gate,s*8.65,8,0,s===1?rose:sky);
  }
  cloud(gate,0,9.4,.5,2.65);
  star(gate,0,10.84,-2.56,2.31,true);

  // Three staggered layers sell the height even when the vehicle looks
  // straight down a shortcut. Nearby puffs reveal more distant islands.
  for(let i=0,d=0;d<route.length;i++,d+=44){
    for(const s of both){
      const near=at(d,s*(24+9*Math.sin(i*2.44+s)));
      delete near.userData.slope;
      cloud(near,0,-18-5*Math.sin(i*1.36+s),0,9.5+2.1*Math.sin(i*2.2));
      const far=at(d+17,s*(99+29*Math.sin(i*3.23)));
      delete far.userData.slope;
      cloud(far,0,-43+10*Math.sin(i*.45+s),0,30+10*Math.sin(i*.34+s));
      if(i%5===0 && !route.landmarks.some(m=>m.side===s && Math.abs(d-m.d)<145)){
        const high=at(d,s*(74+22*Math.sin(i*.62+s)));
        delete high.userData.slope;
        cloud(high,0,42+15*Math.cos(i),0,11+i%3*2.5);
      }
    }
    if(i%2===0){
      let side=i%4===0?-1:1;
      let a=at(d,side*36);
      plots.push({x:a.position.x,z:a.position.z,r:9});
      for(let j=0;j<3;j++){
        const tint=colors[(i+j)%colors.length];
        let block=soft(a,tint,0,-9+j*4.35,10*j,5.3,5.3,5.3);
        block.rotation.set(.11*j,.56*j,.15*j);
      }
    }
  }
  dressSky({route,at,clear,animate:animations,plots});
  world.userData.animate=(t,eye)=>{
    // The exporter requests the joint bind pose without a player camera.
    if(eye.isVector3)for(const tick of animations)tick(t);
  };
}
