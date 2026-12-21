import * as T from "three";
import { group, box, cyl } from "./models.js";
import { wrap } from "./stunt-liveries.js";
import { detail } from "./stunt-details.js";
import { vanCab, classicTrim, classicRim } from "./stunt-classics.js";

const ink=0x111828, carbon=0x202939, alloy=0xc7d3e0, white=0xf8fbff, bronze=0xd6933b;

// Stations run from the rear apron to the nose. Each one specifies the
// longitudinal position, half breadth, centre height and fender shoulder.
// Axles are independent of the centreline, as are the rear glass and roof.
const cars = [
  { // Interceptor Utility
    plate:"POLICE", paint:0x182031, accent:0x3678ff, rims:carbon, spokes:7,
    axles:[-1.268,1.251,.921,.407], bed:.976,
    cab:[-1.926,-1.714,1.71,.765], upright:true,
    body:[[-2,.844,1.047,1.013],[-1.923,.966,1.11,1.062],[-1.617,1.025,1.14,1.099],
      [-1.29,1.039,1.15,1.11],[-.767,.96,1.134,1.078],[.62,.961,1.1,1.05],
      [1.254,1.031,1.059,1.043],[1.763,.986,1.001,.986],[1.953,.886,.974,.934]]
  },
  { // Model 3 with a plaid race package
    plate:"PLAID", paint:0xdf1538, accent:0xff3356, rims:0x637287, spokes:10,
    axles:[-1.144,1.112,.886,.369], bed:.821,
    cab:[-1.665,-.772,1.412,.681],
    body:[[-1.879,.711,.837,.788],[-1.825,.832,.929,.876],[-1.646,.961,.967,.922],
      [-1.184,.997,1.008,.974],[-.625,.948,1.012,.938],[.39,.926,.972,.904],
      [1.11,.995,.867,.89],[1.555,.943,.776,.834],[1.796,.821,.725,.756],[1.879,.716,.679,.663]]
  },
  { // R8
    plate:"R8  V10", paint:0xffbd0b, accent:0xffac0d, rims:alloy, spokes:5,
    axles:[-1.137,1.166,.951,.376], bed:.776,
    cab:[-1.225,-.739,1.29,.67],
    body:[[-1.826,.884,.881,.868],[-1.712,1.017,.941,.923],[-1.18,1.069,.976,.966],
      [-.866,1.022,.962,.94],[-.39,.953,.922,.865],[.522,.948,.913,.85],
      [1.197,1.047,.798,.881],[1.61,1.01,.724,.786],[1.819,.835,.668,.678]]
  },
  { // Twin-turbo Hoonicorn
    plate:"UNICORN", paint:0x252d3c, accent:0x38d7ec, rims:bronze, spokes:6,
    axles:[-1.223,1.214,.944,.399], bed:.873,
    cab:[-1.697,-.847,1.4,.7],
    body:[[-1.967,.866,.976,.95],[-1.85,.985,1.01,.984],[-1.248,1.072,1.026,1.034],
      [-.677,.929,.981,.923],[.648,.926,.98,.916],[1.253,1.074,.94,.984],
      [1.862,.963,.914,.899],[2.014,.863,.898,.864]]
  },
  { // Hoonipig
    plate:"OINK!", paint:0xff79b5, accent:0xff246e, rims:white, spokes:8,
    axles:[-1.13,1.128,.967,.395], bed:.819,
    cab:[-1.716,-.667,1.388,.682],
    body:[[-1.851,.79,.78,.781],[-1.721,.989,.872,.859],[-1.152,1.106,.977,1.011],
      [-.716,1.029,.979,.971],[-.434,.929,.952,.919],[.543,.918,.947,.87],
      [1.166,1.059,.799,.957],[1.635,1.015,.682,.809],[1.829,.877,.619,.634]]
  },
  { // Electric S1 Hoonitron
    plate:"E-TRON", paint:0x252e40, accent:0xff4328, rims:white, spokes:7,
    axles:[-1.082,1.075,.974,.389], bed:.85,
    cab:[-1.377,-.811,1.384,.722],
    body:[[-1.803,.944,.935,.907],[-1.709,1.046,.984,.963],[-1.204,1.09,1.003,1.02],
      [-.725,1.068,.993,.994],[-.617,.957,.961,.912],[.527,.94,.978,.91],
      [.711,1.057,.965,.959],[1.313,1.075,.926,.975],[1.703,1.022,.815,.894],[1.812,.888,.777,.79]]
  },
  { // Airslayer
    plate:"AIR 199", paint:0x1555dc, accent:0xf4e534, rims:0xffce24, spokes:8,
    axles:[-1.189,1.131,.949,.403], bed:.887,
    cab:[-1.534,-.902,1.501,.709],
    body:[[-1.933,.836,.977,.969],[-1.829,.988,1.045,.988],[-1.259,1.065,1.053,1.037],
      [-.789,1.012,1.035,1.003],[-.524,.94,1.008,.946],[.543,.949,.978,.918],
      [.827,1.018,.955,.974],[1.281,1.067,.931,.979],[1.724,1.007,.867,.89],[1.905,.857,.816,.831]]
  },
  { // Family Huckster GL wagon
    plate:"HUCKSTER", paint:0xf1f5fa, accent:0xf43528, rims:0xe7a23b, spokes:6,
    axles:[-1.212,1.184,.926,.374], bed:.862,
    cab:[-1.918,-1.724,1.497,.754], upright:true,
    body:[[-2.001,.874,.958,.925],[-1.926,.958,.999,.969],[-1.46,1.025,1,.982],
      [-.916,1.024,1,.987],[-.696,.937,.985,.937],[.673,.94,.969,.913],
      [.862,1.022,.955,.934],[1.546,1.021,.909,.917],[1.871,.971,.891,.874],[1.929,.873,.88,.848]]
  },
  { // Brataroo pickup
    plate:"4WD 95", paint:0xffba0a, accent:0xff5924, rims:white, spokes:5,
    axles:[-1.193,1.183,.965,.411], bed:.874,
    cab:[-.901,-.78,1.531,.737], upright:true,
    body:[[-1.979,.932,.977,.974],[-1.901,1.016,1.005,.989],[-1.104,1.074,1.018,1.047],
      [-.824,1.038,1.006,1.015],[-.603,.945,.982,.945],[.604,.945,.984,.952],
      [.803,1.039,.941,.966],[1.399,1.072,.932,.991],[1.802,.987,.881,.89],[1.918,.867,.852,.844]]
  },
  { // Escort RS Cosworth. High, rounded hatch with an overhanging whale tail.
    plate:"COSSIE", paint:0x1e2944, accent:0x0ce1ca, rims:white, spokes:10,
    axles:[-1.101,1.062,.923,.392],bed:.891,
    cab:[-1.632,-1.014,1.493,.721],
    body:[[-1.822,.824,.899,.888],[-1.741,.949,1.013,.988],[-1.446,1.012,1.059,1.028],
      [-1.082,1.066,1.041,1.032],[-.688,.993,1.031,1.004],[-.401,.926,1.019,.972],
      [.486,.924,1.002,.955],[.852,1.033,.982,.952],[1.081,1.053,.946,.973],
      [1.514,.979,.879,.863],[1.721,.914,.826,.801],[1.815,.789,.794,.738]]
  },
  { // Short-wheelbase Sport quattro with slab arches and a steep backlight.
    plate:"S1 E2",paint:0xf6f4eb,accent:0xffcc28,rims:white,spokes:12,
    axles:[-1.041,1.039,.987,.406],bed:.908,
    cab:[-1.596,-.832,1.445,.722],
    body:[[-1.957,.976,.986,.975],[-1.843,1.094,1.048,1.023],[-1.368,1.116,1.059,1.051],
      [-.786,1.111,1.047,1.037],[-.585,1.072,1.045,1.012],[-.473,.95,1.037,.983],
      [.483,.949,1.023,.954],[.603,1.048,1.01,.973],[.741,1.108,1.004,1.011],
      [1.418,1.108,.97,.961],[1.643,1.074,.933,.932],[1.843,.951,.916,.906]]
  },
  { // BRZ. Low cowl and arched rear haunches.
    plate:"BOXER",paint:0x0c50d2,accent:0xff642a,rims:bronze,spokes:5,
    axles:[-1.169,1.134,.913,.358],bed:.789,
    cab:[-1.561,-.675,1.306,.665],
    body:[[-1.914,.739,.849,.841],[-1.82,.891,.934,.901],[-1.638,.978,.994,.935],
      [-1.191,1.029,.976,.971],[-.896,1.008,.982,.899],[-.519,.924,.928,.858],
      [.571,.904,.883,.828],[1.065,.997,.798,.886],[1.328,.991,.759,.829],
      [1.696,.868,.692,.754],[1.853,.708,.661,.654]]
  },
  { // Nissan Heritage #100, the 1985 HZ31 Fairlady Z 300ZX in its No. 23 colors.
    paint:0xfcfbf6,accent:0xe92f25,blue:0x133d89,rims:0xc4b6a1,spokes:16,
    axles:[-1.138,1.182,.822,.357],bed:.897,
    cab:[-1.763,-.789,1.349,.687],
    body:[[-2.047,.866,.981,.942],[-1.971,.918,.99,.971],[-1.748,.951,.993,.985],
      [-1.144,.962,1.006,1.002],[-.707,.946,.998,.97],[-.402,.925,.996,.963],
      [.565,.921,.976,.938],[1.18,.958,.912,.927],[1.512,.949,.864,.877],
      [1.859,.898,.754,.772],[2.045,.826,.641,.64]]
  },
  { // C8 Z06. Long engine deck, forward cabin and sharply tapered point.
    plate:"C8 Z06",paint:0xff541c,accent:0xffb024,rims:carbon,spokes:5,
    axles:[-1.157,1.12,.956,.376],bed:.744,
    cab:[-1.326,-.618,1.254,.657],
    body:[[-1.987,.913,.886,.86],[-1.879,1.036,.951,.972],[-1.613,1.103,.93,1.002],
      [-1.178,1.124,.919,.991],[-.832,1.057,.923,.947],[-.657,.97,.93,.841],
      [-.432,.938,.91,.783],[.367,.937,.895,.795],[.782,1.014,.843,.884],
      [1.154,1.062,.754,.916],[1.517,1.023,.678,.816],[1.794,.917,.606,.715],
      [1.953,.745,.55,.62]]
  },
  { // Skyline GT-R R34. Broad level trunk, squared shoulders and taller greenhouse.
    plate:"R34",paint:0xc5d5ea,accent:0x1665eb,rims:alloy,spokes:6,
    axles:[-1.167,1.13,.914,.379],bed:.862,
    cab:[-1.527,-.823,1.392,.705],
    body:[[-1.987,.887,.931,.941],[-1.866,.962,.995,.979],[-1.491,1.005,1.008,.966],
      [-1.196,1.029,1.009,.98],[-.874,.982,1.013,.955],[-.617,.931,.998,.923],
      [.67,.928,.969,.914],[.873,.994,.944,.914],[1.119,1.016,.927,.943],
      [1.651,.966,.862,.87],[1.876,.914,.818,.795],[1.944,.822,.771,.771]]
  },
  { // 1972 Chevrolet G20. Short nose, slab cargo panels and raised driving position.
    classic:true, van:true, plate:"FUNK 72",paint:0x086369,accent:0xffb128,rims:alloy,spokes:5,
    axles:[-1.303,1.289,.924,.41],bed:1.068,
    body:[[-2.035,.925,1.117,1.094],[-1.963,.994,1.128,1.099],
      [-1.305,1.012,1.126,1.1],[-.851,1.001,1.124,1.1],[-.452,1,1.122,1.1],
      [.709,.993,1.12,1.095],[1.312,1.013,1.116,1.084],[1.87,.983,1.077,1.048],
      [2.035,.942,1.034,1.028]]
  },
  { // 1972 Ford Granada Mk I. Reverse rake at the grille and a kicked-up rear haunch.
    classic:true, plate:"GRANADA",paint:0xd9d4ff,accent:0x9558ef,rims:alloy,spokes:8,
    axles:[-1.17,1.19,.886,.368],bed:.909,vinyl:0x472760,
    cab:[-1.51,-.976,1.424,.712],
    body:[[-1.997,.854,.932,.946],[-1.85,.937,.973,.991],[-1.339,1.004,1.034,1.055],
      [-1.121,.996,1.049,1.064],[-.613,.946,1.029,.999],[-.228,.935,1.008,.969],
      [.665,.935,1.002,.967],[1.15,.99,.941,.96],[1.744,.956,.901,.931],
      [1.928,.921,.911,.913],[1.998,.857,.904,.886]]
  },
  { // Oldsmobile Delta 88 Brougham. Padded landau roof and long squared-off boot.
    classic:true, plate:"BIG 88",paint:0x871637,accent:0xeeb960,rims:bronze,spokes:14,
    axles:[-1.255,1.21,.92,.385],bed:.959,vinyl:0xf6d5a4,
    cab:[-1.499,-1.231,1.522,.773],
    body:[[-2.13,.967,1.019,1.019],[-2.018,1.022,1.027,1.042],[-1.405,1.056,1.054,1.067],
      [-.848,1.025,1.062,1.058],[-.458,.993,1.068,1.045],
      [.566,.992,1.071,1.042],[1.248,1.037,1.049,1.021],
      [1.95,1.011,1.025,1.01],[2.13,.906,1.011,.995]]
  }
];
export const vehicleCount = 7 + cars.length;

function mesh(root, geometry, paint) {
  const mat = paint.isMaterial ? paint : new T.MeshStandardMaterial({color:paint, roughness:.58});
  const m = new T.Mesh(geometry,mat);
  root.add(m);
  return m;
}

// The rows can be faceted independently of the longitudinal normal smoothing.
// Mirror the complete half, including its normals, once at the mesh level.
function skin(root, material, rows, mirror = 1, uv = null, colors = null) {
  const p = [], indices = [], n = rows[0].length;
  for(const [i,row] of rows.entries()) for (const [j,v] of row.entries()) {
    p.push(...v);
    if (i && j) {
      const k = i*n+j;
      indices.push(k-n-1,k-1,k-n, k-n,k-1,k);
    }
  }
  const g=new T.BufferGeometry();
  g.setAttribute("position",new T.Float32BufferAttribute(p,3));
  if (uv) g.setAttribute("uv",new T.Float32BufferAttribute(uv,2));
  if (colors) g.setAttribute("color",new T.Float32BufferAttribute(colors,3));
  g.setIndex(indices);
  g.computeVertexNormals();
  const panel=mesh(root,g,material);
  panel.scale.x=mirror;
  return panel;
}

function tube(root, color, size, points) {
  const path = new T.CatmullRomCurve3(points.map(v=>new T.Vector3(...v)));
  return mesh(root,new T.TubeGeometry(path,Math.max(8,points.length*2),size,8),color);
}

function buildBody(root,spec,material) {
  const {id, paint, body, axles:[back,front,track,r], bed} = spec;
  const rear=body[0][0], nose=body.at(-1)[0];
  const finish = new T.MeshStandardMaterial({color:paint,metalness:.16,roughness:.28});
  const sweep = new T.CatmullRomCurve3(body.map(([z,x,y])=>new T.Vector3(x,y,z)));
  const flank = new T.CatmullRomCurve3(body.map(([z,x,,y])=>new T.Vector3(x,y,z)));
  function profile(t) {
    const {x:w,y:h,z}=sweep.getPoint(t);
    const d=Math.min(Math.abs(z-back),Math.abs(z-front));
    const arch=r+.047;
    const low=d<arch ? r+Math.sqrt(arch**2-d**2) : .232;
    const edge=Math.max(flank.getPoint(t).y,low+.061);
    return {w,h,z,low,edge};
  }
  const count=144;
  const samples=Array.from({length:count+1},(_,i)=>profile(i/count));
  const breadth=z=>samples.reduce((a,b)=>Math.abs(a.z-z)<Math.abs(b.z-z)?a:b).w;
  for(const side of [-1,1]) {
    const deck=[], flank=[], uv=[];
    for(const {w,h,z,low,edge} of samples) {
      const v=.927*w;
      // Shaped sill and shoulder, a continuous deck around a dropped seat.
      const slot=Math.max(0, Math.min(1,(z+.487)*14,(.714-z)*14));
      deck.push([[0,h+(bed-.078-h)*slot,z],[.542,h+(bed-.078-h)*slot,z],
        [.598,h-.009,z],[v*.839, .412*h+.588*edge+.014,z],[v,edge,z]]);
      const delta=edge-low;
      const wall=[[v,edge,z],[w*.976,edge-.021,z],[w,edge-.047,z],
        [w*.997,edge-.047-delta*.061,z],[w*.992,edge-.04-delta*.261,z],
        [w*.981,edge-.024-delta*.742,z],[w*.963,low,z]];
      flank.push(wall);
      for(const [,y,z] of wall)uv.push((768-side*z*345)/1536, 1-((side===1?221:669)+(.622-y)*363)/1024);
    }
    skin(root,finish,deck,side);
    if(id===19) {
      // Follow the actual outer edge of each fender with the blue shoulder.
      for(const [start,end] of [[-1.986,-.51],[.77,1.934]]) {
        const band=deck.filter(row=>row[0][2]>=start && row[0][2]<=end);
        skin(root,spec.blue,band.map(row=>row.map(([x,y,z])=>[x||.4,y+.004,z])),side);
      }
    }
    skin(root,material,flank,side,uv);
    const lipColor = id===7 || id===12 || id===15 ? ink : paint;
    for(const z of [front,back]) {
      const arch=[],liner=[],bolts=[];
      for(let i=0;i<=40;i++) {
        const angle=Math.PI*(1-i/40), c=Math.cos(angle), s=Math.sin(angle);
        const at=z+(r+.057)*c, w=breadth(at);
        const y=r+(r+.057)*s;
        arch.push([[w*.982,y+.042,at+.039*c],[w+.025,y+.025,at+.029*c],
          [w+.03,y-.022,at-.017*c],[w*.963,y-.05,at-.042*c]]);
        liner.push([[w-.017,y-.023,at-.016*c],[.684,y-.023,at-.016*c]]);
        if(id>=10 && id!==19 && !spec.classic && i%5===0)bolts.push([side*(w+.033),y+.001,at]);
      }
      // Liner faces into the wheel well.
      skin(root,lipColor,arch,side);
      skin(root,ink,liner,side);
      for(const [x,y,z] of bolts)cyl(root,alloy,x,y,z,.013,.015,"x");
    }
    const sill = (back+front)*.5;
    box(root,ink,side*.894,.205,sill,.202,.112,front-back-2*r-.028,.025);
    if(id!==19)box(root,id===7||spec.classic?alloy:spec.accent,side*.984,.212,sill,.029,.027,front-back-2*r-.099,.01);
    const mirror=group(root,side*.933,samples[Math.round(count*.6)].h+.108,.745);
    box(mirror,ink,side*.026,-.036,0,.279,.048,.077,.021).rotation.z=side*.259;
    box(mirror,id===7||id===19?ink:paint,side*.153,.027,0,.201,.116,.161,.054);
    box(mirror,carbon,side*.151,.008,-.054,.184,.094,.079,.034);
    box(mirror,0x8cc8e4,side*.152,.013,-.096,.151,.07,.014,.006);
    box(mirror,0xffae41,side*.184,.012,.077,.092,.014,.012);
    if(id===19) {
      box(root,ink,side*breadth(-.388),.864,-.388,.018,.085,.127,.008);
      box(root,0x515762,side*(breadth(-.388)+.012),.879,-.388,.017,.023,.096,.006);
    } else if(!spec.classic&&(id<=10||id>=13))
      box(root,id===7?ink:alloy,side*(breadth(-.367)*.993),bed-.048,-.367,.024,.042,.154,.011);
  }
  // Match the actual crown of the deck at both bulkheads.
  for(const end of [samples[0],samples.at(-1)]) {
    const {w,h,z,edge}=end;
    const pts=[[0,h],[.542,h],[.598,h-.009],[.778*w,.412*h+.588*edge+.014],
      [.927*w,edge],[.976*w,edge-.021],[w,edge-.047],[.994*w,.45],[.963*w,.232]];
    const shape=new T.Shape(pts.concat(pts.slice(1).reverse().map(([x,y])=>[-x,y]))
      .map(([x,y])=>new T.Vector2(x,y)));
    const cap=mesh(root,new T.ShapeGeometry(shape),finish);
    if(z<0)cap.rotation.y=Math.PI;
    cap.position.z=z;
    box(root,carbon,0,.226,z*.993,w*2,.094,.166,.035);
  }
  box(root,ink,0,.326,0,1.432,.242,nose-rear-.16,.088);
  for(const z of [rear,nose]) {
    const length=z<0 ? back-r-.04-rear : nose-front-r-.04;
    box(root,ink,0,.23,z-Math.sign(z)*length*.5,1.77,.086,length,.029);
  }
  if(id!==19) {
    const badge=new T.PlaneGeometry(id===7?.894:.621,id===7?.199:.14);
    const uv=badge.attributes.uv;
    for(let i=0;i<uv.count;i++)uv.setXY(i,(uv.getX(i)*532+6)/1536,(uv.getY(i)*112+4)/1024);
    const plate=mesh(root,badge,material);
    plate.rotation.y=Math.PI;
    plate.position.set(0,id===7?.583:spec.classic?.686:.513,rear-.09);
    box(root,id===7?ink:alloy,0,plate.position.y,rear-.058,id===7?.946:.657,id===7?.231:.171,.056,.025);
  }
  // Sample the same panels as the body so race stripes stay just above
  // the finish, including on the low sloping noses.
  function deckY(x,z) {
    let i=1;
    while (i<count&&samples[i].z<z) i++;
    const a=samples[i-1], b=samples[i];
    const height=({w,h,edge})=>{
      const u=Math.abs(x), k=.778*w;
      const rise=.412*h+.588*edge+.014;
      if (u<.542) return h;
      if (u<.598) return h-.009*(u-.542)/.056;
      if (u<k) return h-.009+(rise-h+.009)*(u-.598)/(k-.598);
      return rise+(edge-rise)*(u-k)/(.927*w-k);
    };
    return T.MathUtils.lerp(height(a),height(b),(z-a.z)/(b.z-a.z));
  }
  return {rear,nose,deckY,breadth,material};
}

function glasshouse(root,spec,deckY) {
  const {cab:[base,top,h,rim],paint,id,bed,upright}=spec;
  const low=bed+.064;
  // Crown follows a curved fastback, or a near-vertical tailgate.
  const roofColor=spec.vinyl ?? (id===8||id===9||id===12||id===20?ink:paint);
  const coating=new T.MeshStandardMaterial({vertexColors:true,metalness:.16,roughness:.165});
  const marine=new T.Color(0x12213b), sky=new T.Color(0x70aece);
  const glass=(rows)=>{
    const colors=[];
    for(const [i,row] of rows.entries())for(const [j] of row.entries()){
      const t=i/(rows.length-1), u=j/(row.length-1);
      const reflection=.13*Math.cos(11*t-6*u)+.23*Math.exp(-(((t-u+.323)/.065)**2));
      const color=new T.Color().lerpColors(marine,sky,
        Math.max(.014,.049+.437*t*t+reflection));
      colors.push(color.r,color.g,color.b);
    }
    return colors;
  };
  const backZ=t=>base+(top-base)*t-.045*Math.sin(t*Math.PI);
  const backY=t=>low+(h-low)*t;
  const backW=t=>.825+(rim-.825)*t+.026*Math.sin(t*Math.PI);
  const wind=[], screen=[];
  for(let i=0;i<=12;i++){
    const t=i/12, a=[], b=[];
    for(let j=-16;j<=16;j++){
      const u=j/16;
      a.push([u*backW(t),backY(t),backZ(t)+u*u*.065]);
      // The screen ends ahead of the steering rim, leaving room for the
      // driver's hands as they move from side to side through a turn.
      const x=-u*(.832-t*.083), z=1.155-t*.206-u*u*.094;
      const sill=deckY(x,z)-.006;
      b.push([x,sill+(bed+.337-sill)*t,z]);
    }
    wind.push(a); screen.push(b);
  }
  skin(root,coating,wind,1,null,glass(wind));
  skin(root,coating,screen,1,null,glass(screen));
  tube(root,roofColor,.03,screen.at(-1));
  tube(root,ink,.032,screen[0]);
  if(id===9||id===10||id===12){
    const n=id===10?6:4;
    for(let j=0;j<n;j++){
      const t=(j+1)/(n+1);
      const z=backZ(t)-.029;
      const y=backY(t)+.024;
      const slope=Math.atan2(h-low,top-base);
      // Rear-window louvers on the rally cars, twin intake banks on the R8.
      if(id===9) {
        for(const s of [-1,1])
          box(root,carbon,s*.463,y,z,.373,.045,.133,.013).rotation.x=-slope*.82;
      } else {
        box(root,id===12?0x384356:carbon,0,y,z,2*backW(t)-.13,.046,.146,.015).rotation.x=-slope*.66;
      }
    }
  }
  for(const s of [-1,1]) {
    const rearPillar=[],sidePanel=[],frontPillar=[];
    for(let i=0;i<=12;i++){
      const t=i/12, z=backZ(t)+.065, x=backW(t), y=backY(t);
      rearPillar.push([x*s,y,z]);
      const row=[];
      for(let j=0;j<=12;j++){
        const u=j/12;
        row.push([x+.012*Math.sin(Math.PI*u),y,z+(-.423-z)*u]);
      }
      sidePanel.push(row);
      const v=screen[i][0]; frontPillar.push([v[0]*s,v[1],v[2]]);
    }
    skin(root,coating,sidePanel,s,null,glass(sidePanel));
    tube(root,id===19?spec.blue:roofColor,upright?.058:.067,rearPillar);
    tube(root,roofColor,.038,frontPillar);
    tube(root,id===19?spec.blue:ink,id===19?.064:.042,[[s*.826,low,-.423],[s*rim,h,-.423]]);
    if(upright&&id!==15)
      tube(root,ink,.039,[[s*.84,low,-1.148],[s*(rim+.007),h,-1.119]]);
    tube(root,ink,.023,[[s*.833,low+.046,base+.167],[s*.851,low+.052,-.397],[s*.857,low+.019,.91]]);
    tube(root,roofColor,.029,[[s*.75,bed+.331,.86],[s*.841,bed+.146,1.066]]);
  }
  const length=-top-.342;
  box(root,roofColor,0,h+.014,top+length*.5,2*rim+.073,.117,length,.052);
  if(id===19) {
    box(root,spec.accent,0,h+.073,top+length*.5,.466,.012,length-.033,.006);
    for(const s of [-1,1])
      box(root,spec.blue,s*.574,h+.035,top+length*.5,.304,.092,length+.003,.035);
    // Thin rubber gasket and wiper on the unobstructed sloping hatch.
    tube(root,ink,.018,wind[1]);
    tube(root,ink,.021,wind.at(-1));
    tube(root,ink,.013,[[.346,1.011,-1.81],[.031,1.085,-1.584],[-.293,1.121,-1.5]]);
  }
  box(root,ink,0,h-.226,-.438,rim*1.983,.47,.071,.031);
  if(upright&&id!==15){
    for(let j=0;j<4;j++){
      const t=.32+.118*j;
      const left=wind[Math.round(t*12)];
      tube(root,0x3f5a76,.007,left.map(([x,y,z])=>[x,y,z-.007]));
    }
    box(root,ink,0,h+.014,top-.033,1.66,.084,.197,.035);
  }
}

function steering(root,bed) {
  // Exposed dash, steering rim, shift lights and the cockpit padding.
  const hub=mesh(root,new T.TorusGeometry(.384,.058,9,44),ink);
  hub.position.set(0,bed+.345,.72); hub.rotation.x=-.73;
  box(root,ink,0,bed+.164,.898,1.59,.127,.217,.052);
  for(let j=0;j<7;j++)
    box(root,j<4?0x36f8de:j<6?0xfeca28:0xff4331,(j-3)*.043,bed+.196,.783,.034,.026,.019);
}

function wheel(root,spec,s,z) {
  const {axles:[,,track,r],rims,spokes,id}=spec;
  const a=group(root,s*track,r,z);
  a.name="wheel";
  const profile=[[.55,-.174],[.847,-.174],[.966,-.144],[1,-.101],
    [1,-.061],[.981,-.045],[1,-.03],[1,.03],[.981,.045],[1,.061],
    [1,.101],[.966,.144],[.847,.174],[.717,.177],[.65,.157]];
  const rubber=new T.LatheGeometry(profile.map(([u,v])=>new T.Vector2(u*r,v)),48);
  mesh(a,rubber,0x131a24).rotation.z=-Math.PI/2;
  if(spec.classic)return classicRim(a,spec,s,r,mesh);
  function ring(color,rad,d,t) {
    mesh(a,new T.TorusGeometry(r*rad,t,6,44),color)
      .translateX(s*d).rotation.y=Math.PI/2;
  }
  ring(id===13||id===15?white:0x323846,.876,.174,.008);
  ring(id===7?carbon:alloy,.705,.175,.014);
  cyl(a,0x0c111e,0,0,0,r*.709,.301,"x");
  cyl(a,0x495064,s*.154,0,0,r*.543,.012,"x");
  const disc=id===7 || (id===12&&z>0);
  if(id===19) {
    // Each pair of spokes crosses the next to form the 15-inch basket weave.
    for(let k=0;k<spokes;k++) {
      const hub=group(a);
      hub.rotation.x=k*Math.PI*2/spokes;
      for(const sign of [-1,1])
        box(hub,rims,s*.178,r*.404,r*.12*sign,.016,r*.572,.014).rotation.x=sign*.58;
    }
    ring(rims,.64,.186,.009);
  } else if(disc) {
    cyl(a,rims,s*.184,0,0,r*.667,.043,"x");
    for(let j=0;j<12;j++){
      const t=j*Math.PI/6;
      cyl(a,ink,s*.208,r*.547*Math.cos(t),r*.547*Math.sin(t),r*.088,.009,"x");
    }
    ring(id===7?ink:spec.accent,.393,.206,.011);
  } else {
    box(root,0xf24727,s*(track+.167),r,z+.164,.019,.182,.069,.008);
    for(let k=0;k<spokes;k++){
      const hub=group(a);
      hub.rotation.x=k*Math.PI*2/spokes;
      const split=id===9||id===14||id===18||id===20;
      for(const dir of split?[-1,1]:[1])
        box(hub,rims,s*.189,r*.388,(split?.046:.025)*dir,.045,r*.609,
          split?.033:id===8?.077:.062,.011).rotation.x=dir*(id===8?.373:.164);
      if(id===8||id===15)
        box(hub,ink,s*.215,r*.471,.051,.016,r*.264,.03,.007).rotation.x=.363;
    }
  }
  cyl(a,rims,s*.202,0,0,r*.244,.044,"x");
  cyl(a,ink,s*.229,0,0,r*.168,.022,"x");
  cyl(a,id===7?alloy:id===19?carbon:spec.accent,s*.244,0,0,r*.095,.022,"x");
  for(let j=0;j<5;j++){
    const t=j*Math.PI*.4;
    cyl(a,alloy,s*.233,r*.197*Math.cos(t),r*.197*Math.sin(t),.008,.019,"x");
  }
}

export function stuntCar(id) {
  const preset=cars[id-7];
  if(!preset)throw Error("Missing chassis "+id);
  const spec={...preset,id};
  const root=group();
  const seat=group(root,0,spec.bed+.903,.08);
  seat.name="seat";
  const material=new T.MeshStandardMaterial({map:wrap(spec),roughness:.284,metalness:.147});
  const shell=buildBody(root,spec,material);
  if(spec.van)vanCab(root,spec,material,mesh);
  else glasshouse(root,spec,shell.deckY);
  steering(root,spec.bed);
  for(const s of [-1,1])for(const z of spec.axles.slice(0,2))wheel(root,spec,s,z);
  const trim=spec.classic ? classicTrim : detail;
  trim(root,{...spec,...shell},mesh,tube);
  // The archive stores one copy per geometry object. All repeated fasteners,
  // spokes and blades transform their mesh, never their primitive's vertices.
  const shared=new Map();
  root.traverse(o=>{
    const g=o.geometry;
    if(!g||!["TorusGeometry","BoxGeometry","RoundedBoxGeometry","CylinderGeometry",
      "LatheGeometry","SphereGeometry"].includes(g.type))return;
    const key=g.type+JSON.stringify(g.parameters);
    if(!shared.has(key))shared.set(key,g);
    o.geometry=shared.get(key);
  });
  return {root,seat,accent:spec.accent,bed:spec.bed};
}
