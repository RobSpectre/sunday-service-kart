import * as T from "three";
import { zDecals } from "./stunt-liveries.js";
import { group, ball, box, cyl } from "./models.js";

const ink=0x0c1322, carbon=0x20293b, recess=0x060c15, iron=0x384356;
const steel=0xbac9dc, chrome=0xe1edf9, red=0xf22537, amber=0xff9a21;
const white=0xf7fcff, ruby=0x9d122c, blue=0x0c53d1, brass=0xe1a744;
const sides=[-1,1];
const brake=new T.MeshStandardMaterial({
  color:0xec1031,emissive:0xff1226,emissiveIntensity:.32,roughness:.15
});
const led=new T.MeshStandardMaterial({
  color:0xe3fbff,emissive:0x9edbff,emissiveIntensity:.24,roughness:.19
});
const blueFlash = new T.MeshStandardMaterial({
  color:0x167dff,emissive:0x006aff,emissiveIntensity:.57,roughness:.19
});
const redFlash = new T.MeshStandardMaterial({
  color:0xff173a,emissive:0xff093d,emissiveIntensity:.249,roughness:.19
});
blueFlash.userData.beacon="blue";
redFlash.userData.beacon="red";

export function detail(root,spec,mesh,tube) {
  const {id,paint,accent,nose,rear,deckY}=spec;
  const front=group(root,0,0,nose), tail=group(root,0,0,rear);
  // In both local spaces, positive Z is out of the car.
  tail.rotation.y=Math.PI;
  const fittings=new Map();
  function lens(g,mat,x,y,z,w,h,d=.028,r=.011) {
    const m=box(g,white,x,y,z,w,h,d,r);
    m.material=mat;
    return m;
  }
  function ring(g,c,x,y,z,r,t) {
    return mesh(g,new T.TorusGeometry(r,t,8,32),c).translateX(x).translateY(y).translateZ(z);
  }
  function bar(g,c,a,b,width,depth=width) {
    const v=new T.Vector3(...a), u=new T.Vector3(...b);
    const length=v.distanceTo(u), mid=v.clone().lerp(u,.5);
    const m=box(g,c,mid.x,mid.y,mid.z,width,depth,length,Math.min(.011,width*.21));
    m.lookAt(g.localToWorld(u));
    return m;
  }
  function plate(g,material,z,points,depth=.039,side=1,bevel=.009) {
    const key=points.flat().join(",")+":"+depth+":"+bevel;
    if(!fittings.has(key)) {
      const shape=new T.Shape(points.map(v=>new T.Vector2(...v)));
      fittings.set(key,new T.ExtrudeGeometry(shape,{
        depth,bevelSize:bevel,bevelThickness:bevel,bevelSegments:2
      }).translate(0,0,-depth*.5));
    }
    const m=mesh(g,fittings.get(key),material);
    m.position.z=z;
    m.scale.x=side;
    return m;
  }
  function stripe(color,x0,x1,w0,w1,back=1.077,end=nose-.003,lift=.006) {
    // A ruled strip conforms to the crown and shoulder of the hood.
    const pts=[],indices=[];
    for(let i=0;i<=30;i++) {
      const t=i/30, z=back+(end-back)*t, x=x0+(x1-x0)*t, w=w0+(w1-w0)*t;
      for(let j=0;j<=4;j++){
        const u=x+w*(j/4-.5);
        pts.push(u,deckY(u,z)+lift,z);
        const k=i*5+j;
        if(i&&j)indices.push(k-6,k-1,k-5,k-5,k-1,k);
      }
    }
    const g=new T.BufferGeometry();
    g.setAttribute("position",new T.Float32BufferAttribute(pts,3));
    g.setIndex(indices);g.computeVertexNormals();
    mesh(root,g,color);
  }
  function vanes(g,x,y,z,w,h,n=4,color=iron) {
    for(let j=0;j<n;j++)
      box(g,color,x,y+h*((j+.5)/n-.5),z,w,h*.36/n,.024,.004).rotation.x=-.27;
  }
  function intake(g,x,y,z,w,h,edge=carbon) {
    box(g,edge,x,y,z,w,h,.079,.031);
    box(g,recess,x,y,z+.036,w-.045,h-.042,.034,.014);
    vanes(g,x,y,z+.058,w-.067,h-.059,Math.max(3,Math.floor(h*16)));
  }
  function exhaust(g,x,y,z,r,w=1) {
    const m=group(g,x,y,z);
    m.scale.x=w;
    cyl(m,steel,0,0,0,r,.114,"z");
    cyl(m,recess,0,0,.059,r*.81,.024,"z");
    ring(m,chrome,0,0,.064,r*.933,r*.063);
  }
  function rings(g,y,z,r,finish=chrome) {
    for(const k of [-3,-1,1,3])ring(g,finish,k*.807*r,y,z,r,.011);
  }
  function oval(g,y,z,color=blue) {
    ball(g,steel,0,y,z,.127,.064,.024);
    ball(g,color,0,y,z+.015,.114,.057,.021);
    for(let j=0;j<5;j++) {
      const x=j===0?-.046:.012+((j-1)%2)*.046;
      const v=j===0?0:(j<3?.021:-.021);
      box(g,white,x,y+v,z+.035,j===0?.061:.026,.009,.006);
      box(g,white,x,y+v,z+.035,.008,j===0?.035:.017,.006);
    }
  }
  function spoiler(y,z,w,chord,foot,cap,high=false) {
    // A shallow, full-span stock foil doubles as the mounting rail for
    // additional sport and high-downforce kits fitted at runtime.
    const foil=group(root,0,y-.031,z);
    foil.rotation.x=.104;
    box(foil,ink,0,0,0,w,.061,chord,.029);
    box(foil,cap,0,.003,-chord*.473,w+.012,.052,.034,.014);
    if(high) {
      box(foil,iron,0,.025,.042,w*.983,.029,chord*.52,.014);
      for(let j=-2;j<=2;j++)
        box(foil,cap,j*.08,.031,-chord*.32,.049,.012,.078).rotation.y=-.23;
      if(id===11) {
        // A wide candy-pink lip with a pair of checkerboard corners.
        box(foil,cap,0,.009,.142,w-.039,.041,.171,.02);
        for(const s of sides)for(let j=0;j<6;j++)
          box(foil,(j%2)?white:cap,s*(.739+.084*j),.046,-.036,.081,.017,.137,.005);
      } else if(id===15) {
        // A second, narrower flap per side leaves the bed's centre open.
        for(const s of sides) {
          box(foil,red,s*.794,.104,.049,.674,.049,.222,.022).rotation.x=.202;
          box(foil,ink,s*.521,.055,.063,.045,.087,.139,.012);
          box(foil,ink,s*1.084,.055,.063,.045,.087,.139,.012);
        }
      }
    }
    for(const s of sides) {
      const up=s*.504;
      const base=[up,foot,z+.187];
      bar(root,ink,base,[up,y-.036,z-.021],.055,.097);
      if(high)bar(root,steel,[up,foot,z+.063],[up,y-.052,z+.051],.04,.047);
      box(root,carbon,...base,.157,.047,.194,.019);
      const tab=group(foil,s*(w*.5-.019),.03,0);
      tab.rotation.x=.085;
      const tabColor=id===13?blue:id===11?paint:high?ink:cap;
      box(tab,tabColor,0,0,0,.051,high?.237:.107,chord+.032,.018);
      if(high) {
        box(tab,id===11?white:cap,0,.028,-chord*.47,.055,.154,.055,.015);
        for(const j of [-1,1])
          box(tab,id===11?ink:cap,s*.029,.003,.03+j*.036,.011,.132,.034).rotation.x=.57;
        if(id===12)box(tab,red,0,.084,-.022,.059,.069,.369,.017);
        if(id===13) {
          box(tab,blue,0,-.158,.037,.043,.166,.19,.016).rotation.x=.222;
          bar(root,blue,[s*.931,.991,-1.617],[s*(w*.5-.019),y-.206,z+.083],.056,.086);
        }
      }
    }
  }
  function scoop(y,z,w,depth,color) {
    const cap=group(root,0,y,z);
    cap.rotation.x=-.054;
    box(cap,color,0,0,0,w,.147,depth,.047);
    box(cap,ink,0,-.011,depth*.493,w*.887,.104,.054,.024);
    box(cap,recess,0,-.015,depth*.544,w*.767,.059,.011,.005);
    for(let i=-2;i<=2;i++)box(cap,iron,i*w*.13,-.016,depth*.557,.015,.066,.018);
  }
  function louvers(x,z,w,n) {
    for(let k=0;k<n;k++) {
      const at=z+k*.086;
      const h=deckY(x,at);
      box(root,ink,x,h+.016,at,w,.031,.069,.011).rotation.x=.162;
      box(root,iron,x,h+.033,at-.021,w*.963,.012,.014,.005);
    }
  }
  function winglet(side,y,w,angle,color=carbon) {
    const tab=group(front,side*.893,y,.069);
    tab.rotation.set(angle,side*.275,-side*.225);
    box(tab,color,0,0,0,w,.044,.211,.019);
    box(tab,accent,side*(w*.5-.014),.022,0,.022,.091,.19,.011);
  }
  function daytime(side,y,x=.62,w=.457) {
    const frame=group(front,side*x,y,.04);
    frame.rotation.set(-.106,side*.167,side*.081);
    frame.scale.x=side*w/.457;
    plate(frame,carbon,0,[[-.228,-.042],[-.135,-.072],[.218,-.073],[.245,.077],[-.209,.054]],.061);
    plate(frame,led,.037,[[-.196,.031],[.218,.048],[.209,.016],[-.115,.007],[-.166,-.031]],.022);
    for(let j=0;j<3;j++)
      lens(frame,led,.009+j*.074,-.031,.046,.049,.029,.027);
  }

  function spot(g,x,y,z,r,shade=ink) {
    const socket=group(g,x,y,z);
    socket.rotation.y=x*.19;
    cyl(socket,shade,0,0,0,r,.141,"z");
    ring(socket,steel,0,0,.075,r*.9,.014);
    const bulb=cyl(socket,white,0,0,.078,r*.817,.026,"z");
    bulb.material=led;
    for(let n=-2;n<=2;n++)
      box(socket,0xc1dbea,n*r*.25,0,.093,.007,r*(n%2?1.29:1.16),.008);
    box(socket,shade,0,-r,.005,.052,r,.084,.012);
  }

  if(id===19) {
    // 1985 All Japan Rally champion, as photographed by Nissan Heritage.
    // Keep the hatch flat so the optional wing can bolt to the deck.
    const navy=spec.blue;
    function mark(parent,key,x,y,z,w,h,tilt=0) {
      const [start,width]=zDecals[key];
      const badge=new T.PlaneGeometry(w,h);
      const uv=badge.attributes.uv;
      for(let i=0;i<uv.count;i++)
        uv.setXY(i,(start+4+uv.getX(i)*(width-8))/1536,(4+uv.getY(i)*116)/1024);
      const decal=mesh(parent,badge,spec.material);
      decal.position.set(x,y,z);
      decal.rotation.x=tilt;
    }

    // Long center stripe, white separators, blue shoulders and asymmetric turbo intake.
    stripe(accent,0,0,.466,.466,.935,1.808);
    for(const s of sides) {
      const pod=group(root,s*.608,.809,1.88);
      box(pod,ink,0,-.02,0,.374,.229,.267,.018);
      box(pod,navy,0,.097,-.012,.393,.031,.303,.011).rotation.x=-.091;
      box(pod,steel,0,-.012,.139,.335,.188,.023,.014);
      lens(pod,led,0,-.012,.154,.288,.153,.022,.009);
      for(let j=-2;j<=2;j++)box(pod,0xc4d3dd,j*.051,-.012,.166,.008,.133,.008);
      const pin=group(root,s*.312,deckY(.312,1.228)+.012,1.228);
      cyl(pin,ink,0,0,0,.032,.016);
      box(pin,steel,0,.009,0,.012,.014,.076).rotation.y=-s*.54;
      mark(root,"team",s*.6,deckY(.6,1.631)+.025,1.631,.195,.102,-1.292);
      for(const axle of spec.axles.slice(0,2)) {
        const flap=group(root,s*spec.axles[2],.209,axle-.443);
        flap.rotation.x=.336;
        box(flap,0x40312d,0,0,0,.294,.287,.029,.011);
        box(flap,ink,0,.11,0,.298,.068,.033,.009);
        for(const n of [-1,1])cyl(flap,steel,n*.098,.121,-.022,.009,.014,"z");
      }
    }
    const vent=group(root,.589,deckY(.589,1.313)+.043,1.313);
    vent.rotation.x=.077;
    box(vent,navy,0,0,0,.216,.067,.293,.022);
    box(vent,ink,0,-.001,.147,.183,.032,.009);
    mark(root,"number",0,deckY(0,1.41)+.02,1.41,.431,.357,-1.393);
    mark(root,"make",0,deckY(0,1.895)+.02,1.895,.633,.159,-1.069);

    // Twin Cibié spot lamps sit below the permanently raised sealed beams.
    box(front,paint,0,.515,.031,1.733,.244,.184,.045);
    box(front,paint,0,.328,.021,1.698,.174,.156,.031);
    intake(front,0,.341,.103,.926,.124);
    mark(front,"tire",0,.59,.126,.356,.062);
    mark(front,"team",0,.451,.126,.225,.098);
    for(const s of sides) {
      box(front,iron,s*.685,.478,.123,.244,.093,.019,.011);
      box(front,amber,s*.685,.478,.137,.208,.066,.021,.007);
      spot(front,s*.312,.579,.188,.137);
      box(front,paint,s*.312,.417,.179,.187,.044,.117,.007);
      mark(front,"lamp",s*.312,.417,.24,.173,.033);
      mark(front,"team",s*.629,.328,.101,.262,.099);
    }

    // Split light clusters, a deep white bumper and twin outlets on the left.
    box(tail,paint,0,.418,.032,1.814,.34,.248,.049);
    box(tail,paint,0,.576,.033,1.808,.068,.252,.03);
    box(tail,ruby,0,.884,.018,1.665,.078,.055,.012);
    mark(tail,"model",0,.884,.048,.37,.061);
    mark(tail,"team",0,.739,.004,.258,.116);
    mark(tail,"tire",0,.484,.159,.503,.108);
    mark(tail,"make",0,.611,.079,.491,.109,-Math.PI/2);
    for(const s of sides) {
      box(tail,ink,s*.577,.763,.023,.548,.326,.061,.017);
      lens(tail,brake,s*.577,.843,.06,.524,.145,.021);
      box(tail,amber,s*.754,.688,.059,.17,.118,.021,.006);
      lens(tail,led,s*.615,.688,.059,.087,.118,.022);
      box(tail,ruby,s*.438,.688,.059,.234,.118,.021,.006);
      cyl(tail,steel,s*.246,.693,.014,.016,.032,"z");
    }
    stripe(accent,0,0,.463,.463,-1.977,-1.715);
    for(let i=0;i<2;i++)exhaust(tail,-.508-i*.126,.25,.143,.054);
    return;
  }

  // Heat shield, diffuser, fasteners and the lift points below the apron.
  box(tail,carbon,0,.312,.019,id===11?1.548:1.68,.181,.132,.031);
  if(id>=9)box(front,ink,0,.212,.098,.369,.061,.286,.02);
  for(const s of sides) {
    for(let i=0;i<3;i++)
      box(tail,ink,s*(.097+.116*i),.238,.076,.031,.164,.224,.009).rotation.x=.171;
    cyl(tail,steel,s*(id===7?.445:.304),id===7?.583:.515,.094,.011,.02,"z");
    if(id!==7)box(tail,red,s*.581,.418,.041,.192,.025,.051,.011);
    if(id>=9) {
      box(front,ink,s*.481,.211,.059,.951,.056,.32,.021).rotation.y=s*.091;
      box(front,id===10?steel:accent,s*.519,.203,.193,.862,.018,.04,.008).rotation.y=s*.091;
    }
  }

  if(id===20) {
    // V-shaped splitter and two deep radiator openings with raised outer blades.
    plate(front,ink,.039,[[-.365,.245],[-.263,.395],[0,.349],[.263,.395],[.365,.245]]);
    for(const s of sides) {
      const pod=group(front,s*.568,0,-.054);
      pod.rotation.y=.39*s;
      pod.scale.x=s;
      plate(pod,carbon,.079,[[-.253,.247],[-.191,.454],[.236,.582],[.329,.28]],.123);
      plate(pod,recess,.15,[[-.213,.282],[-.16,.427],[.194,.526],[.264,.295]]);
      for(let j=0;j<4;j++)box(pod,iron,.023,.313+j*.036,.18,.368-j*.031,.014,.023).rotation.z=.129;
      // Swept lamps set into the shoulders, following the falling hood line.
      stripe(ink,s*.887,s*.566,.112,.205,1.35,1.922);
      stripe(led,s*.907,s*.621,.022,.035,1.375,1.915,.015);
      stripe(led,s*.864,s*.536,.017,.029,1.519,1.915,.016);
      stripe(carbon,s*.29,s*.087,.119,.08,1.12,1.91);
      louvers(s*.501,-1.756,.197,4);
      // Surface blades frame the dark painted door intakes.
      bar(root,carbon,[s*.984,.316,-.058],[s*1.038,.857,-.812],.048,.085);
      bar(root,ink,[s*1.038,.857,-.812],[s*1.08,.931,-1.025],.065,.09);
      // Twin boomerang light assemblies over the rear ventilation grilles.
      plate(tail,ink,.033,[[.238,.76],[.406,.629],[.88,.651],[.969,.853],[.326,.827]],.076,s);
      for(const x of [.32,.584]){
        plate(tail,brake,.079,[[x,.79],[x+.23,.792],[x+.241,.75],
          [x+.128,.749],[x+.156,.692],[x+.088,.692]],.022,s);
      }
      intake(tail,s*.649,.529,.047,.491,.171);
      for(const x of [.096,.248])exhaust(tail,s*x,.321,.138,.073);
      winglet(s,.285,.196,-.134);
    }
    spoiler(1.164,-1.944,2.054,.242,.947,carbon);
    return;
  }
  if(id===21) {
    // Flat hood, offset twin stripes, rectangular grille and a visible intercooler.
    stripe(blue,-.202,-.191,.181,.181);
    stripe(blue,.076,.085,.181,.181);
    intake(front,0,.653,.049,.669,.195);
    box(front,ruby,.166,.661,.136,.08,.083,.022,.01);
    intake(front,0,.393,.057,.813,.257);
    vanes(front,0,.399,.131,.704,.159,6,steel);
    for(const s of sides){
      const pod=group(front,s*.618,.683,.013);
      pod.rotation.y=s*.125;
      box(pod,ink,0,0,0,.512,.164,.079,.032);
      for(const x of [-.115,.048]) {
        ring(pod,steel,x*s,0,.051,.06,.009);
        cyl(pod,white,x*s,0,.051,.049,.028,"z").material=led;
      }
      box(pod,amber,s*.192,0,.048,.069,.093,.024,.011);
      intake(front,s*.652,.416,.065,.293,.162);
      box(front,blue,s*.626,.268,.092,.462,.05,.172,.017);
      louvers(s*.382,1.211,.178,4);
      // Four round brake lamps with darker inner lenses and a chrome lip.
      box(tail,paint,s*.61,.761,.027,.548,.313,.069,.049);
      for(const [x,r] of [[.487,.102],[.728,.131]]){
        cyl(tail,ink,s*x,.765,.065,r,.039,"z");
        ring(tail,chrome,s*x,.765,.087,r-.006,.007);
        cyl(tail,ruby,s*x,.765,.089,r-.015,.023,"z");
        ring(tail,brake,s*x,.765,.102,r*.689,r*.189);
      }
      box(tail,blue,s*.639,.447,.049,.476,.045,.068,.013);
      box(tail,paint,s*.671,1.144,-.188,.095,.347,.219,.034).rotation.x=.143;
    }
    exhaust(tail,.643,.307,.148,.102);
    box(tail,blue,0,1.32,-.179,1.716,.073,.332,.031).rotation.x=-.119;
    for(const s of sides)box(tail,paint,s*.849,1.325,-.179,.061,.154,.353,.024);
    return;
  }

  // The international cars share serviceable lamp pods, pinned bonnets
  // and removable gravel flaps. Each car has its own face and rear deck.
  if(id>=16){
    for(const s of sides) {
      const pin=group(root,s*.491,deckY(.491,nose-.187)+.017,nose-.187);
      cyl(pin,ink,0,0,0,.047,.024);
      cyl(pin,steel,0,.011,0,.03,.014);
      box(pin,accent,0,.024,0,.027,.012,.084,.004).rotation.y=-s*.66;
      if(id!==18){
        const [back,frontAxle,track,r]=spec.axles;
        for(const axle of [back,frontAxle]){
          const flap=group(root,s*track,r-.16,axle-r-.066);
          flap.rotation.x=-.185;
          box(flap,id===16?ink:red,0,0,0,.323,.337,.034,.012);
          box(flap,carbon,0,.129,0,.326,.064,.049,.008);
          for(let n=-1;n<=1;n++)cyl(flap,steel,n*.119,.13,-.027,.012,.014,"z");
          for(let n=0;n<3;n++)
            box(flap,white,(n-1)*.054,-.078,-.019,.021,.084,.009).rotation.z=.26;
        }
      }
    }
    if(id===16){
      // Cossie: twin hood vents, auxiliary rally lights and two-storey whale tail.
      stripe(white,-.163,-.303,.29,.29);
      stripe(accent,.074,-.066,.113,.113);
      intake(front,0,.444,.026,1.025,.298);
      box(front,ink,0,.704,.037,.804,.127,.057,.021);
      ball(front,steel,0,.705,.073,.131,.059,.024);
      ball(front,0x06489e,0,.705,.088,.118,.051,.021);
      box(front,white,0,.707,.109,.118,.008,.005).rotation.z=.19;
      for(const s of sides) {
        daytime(s,.667,.601,.448);
        box(front,amber,s*.788,.67,.121,.079,.115,.043,.019);
        spot(front,s*.687,.425,.098,.112);
        spot(front,s*.909,.419,.059,.096);
        louvers(s*.484,1.144,.294,4);
        box(tail,ink,s*.625,.75,.018,.479,.204,.065,.036);
        for(let i=0;i<3;i++)lens(tail,brake,s*(.483+i*.124),.773,.061,.109,.109);
        box(tail,amber,s*.581,.69,.059,.278,.029,.036,.01);
        bar(root,paint,[s*.758,.986,-1.661],[s*.788,1.54,-1.779],.118,.154);
        bar(root,accent,[s*.807,1.096,-1.662],[s*.799,1.419,-1.858],.029,.042);
        tube(root,white,.033,[[s*.621,1.043,-1.534],[s*.421,1.127,-1.759],[0,1.142,-1.811]]);
      }
      box(root,paint,0,1.528,-1.77,1.702,.123,.413,.055).rotation.x=.142;
      box(root,accent,0,1.568,-1.967,1.702,.046,.049,.017);
      box(root,carbon,0,1.038,-1.782,1.726,.066,.271,.032);
      bar(root,carbon,[0,.998,-1.706],[0,1.539,-1.779],.064,.128);
      exhaust(tail,-.573,.321,.082,.1);
      return;
    }
    if(id===17){
      // Group B short wheelbase, large ducts beside square lights,
      // deep chin splitter and a boxed, slatted twin-plane rear wing.
      for(const [i,col] of [ink,0x8a5337,red].entries())
        stripe(col,-.306+.094*i,.018+.094*i,.088,.088);
      intake(front,0,.768,.018,.919,.233);
      rings(front,.785,.114,.068);
      intake(front,0,.416,.089,1.03,.273,accent);
      box(front,accent,0,.267,.154,2.247,.071,.457,.034);
      scoop(.989,1.352,.478,.323,white);
      for(const s of sides) {
        box(front,ink,s*.689,.757,.055,.459,.224,.14,.019);
        for(const nx of [.586,.787])lens(front,led,s*nx,.757,.134,.18,.173);
        intake(front,s*.784,.477,.117,.478,.325,white);
        winglet(s,.569,.453,.244,accent);
        for(let n=0;n<3;n++)
          box(root,ink,s*1.106,.828,-.728-n*.083,.055,.248,.053,.008).rotation.x=-.31;
        box(tail,ink,s*.676,.819,.028,.576,.208,.064,.011);
        lens(tail,brake,s*.61,.845,.062,.386,.105);
        box(tail,amber,s*.877,.823,.065,.109,.15,.039,.009);
        intake(tail,s*.682,.557,.032,.541,.213);
        bar(root,white,[s*.899,1.006,-1.688],[s*.942,1.465,-1.857],.157,.298);
      }
      spoiler(1.495,-1.881,2.135,.481,1.014,accent,true);
      box(root,white,0,1.212,-1.975,1.97,.058,.272,.017);
      box(root,ink,0,1.257,-2.086,1.947,.056,.062,.016);
      for(let n=-3;n<=3;n++)
        box(root,carbon,n*.188,1.338,-1.896,.031,.244,.195,.012).rotation.x=-.122;
      exhaust(tail,.646,.297,.122,.09);
      return;
    }
    if(id===18){
      // BRZ: bare sweeping blue bonnet, low trapezoid grille,
      // opposed boomerang lights, ducktail and twin exhausts.
      plate(front,ink,.051,[[-.48,.23],[-.518,.312],[-.422,.605],[.422,.605],[.518,.312],[.48,.23]],.078);
      vanes(front,0,.421,.114,.882,.302,6);
      oval(front,.636,.061);
      for(const s of sides) {
        const wrap=group(front,s*.606,.61,-.063);
        wrap.rotation.y=.474*s;
        box(wrap,carbon,0,0,.046,.436,.151,.105,.061).rotation.z=s*.237;
        lens(wrap,led,0,.033,.098,.386,.028,.023).rotation.z=s*.233;
        lens(wrap,led,s*.135,-.013,.099,.072,.073);
        intake(front,s*.648,.361,.018,.197,.216);
        box(root,ink,s*.953,.614,.654,.051,.363,.152,.023).rotation.x=.211;
        box(root,accent,s*.981,.475,.618,.016,.029,.168,.006);
        box(tail,ink,s*.59,.749,.017,.502,.163,.055,.04);
        lens(tail,brake,s*.592,.79,.051,.449,.04);
        lens(tail,brake,s*.774,.734,.056,.072,.126);
        lens(tail,brake,s*.672,.685,.051,.254,.035).rotation.z=s*.16;
        exhaust(tail,s*.643,.304,.125,.107,1.213);
      }
      box(tail,carbon,0,.789,.035,.803,.057,.032,.013);
      oval(tail,.781,.066);
      box(root,paint,0,.972,-1.798,1.63,.087,.223,.04).rotation.x=.276;
      box(root,ink,0,1.003,-1.899,1.566,.038,.054,.018);
      return;
    }
  }

  if(id===7) {
    // Broad shield grille, twin push uprights and end-capped light bar.
    plate(front,iron,.028,[[-.53,.912],[.53,.912],[.424,.568],[-.424,.568]],.055);
    plate(front,recess,.054,[[-.489,.886],[.489,.886],[.396,.597],[-.396,.597]]);
    vanes(front,0,.741,.078,.817,.307,6,carbon);
    ball(front,chrome,0,.759,.098,.128,.057,.027);
    ball(front,0x23569f,0,.759,.115,.111,.046,.019);
    box(front,chrome,0,.76,.134,.122,.011,.009);
    intake(front,0,.422,.023,1.568,.224);
    box(front,carbon,0,.313,.117,1.712,.084,.114,.03);
    for(const y of [.39,.521,.953])cyl(front,ink,0,y,.216,.043,1.044,"x");
    for(const s of sides){
      const color=s<0?redFlash:blueFlash;
      const cap=s<0?red:0x0053dc;
      const side=group(front,s*.703,.803,.024);
      side.rotation.y=s*.245;
      box(side,iron,0,0,0,.424,.213,.096,.029);
      lens(side,led,0,.071,.057,.375,.039);
      lens(side,led,-s*.169,0,.057,.039,.124);
      for(let j=0;j<2;j++){
        cyl(side,carbon,s*(j*.14-.059),-.018,.061,.062,.033,"z");
        cyl(side,0xccecff,s*(j*.14-.059),-.018,.084,.047,.019,"z");
      }
      lens(side,led,s*.179,-.001,.057,.019,.115);
      box(front,ink,s*.434,.677,.19,.107,.723,.134,.033).rotation.x=-.11;
      box(front,steel,s*.424,.466,.258,.027,.228,.025,.012).rotation.x=-.11;
      lens(front,color,s*.242,.587,.237,.262,.075,.051);
      tube(root,ink,.023,[[s*.944,1.078,.694],[s*.874,1.368,.69],[s*.922,1.452,.675]]);
      cyl(root,ink,s*.922,1.452,.688,.107,.139,"z");
      cyl(root,chrome,s*.922,1.452,.761,.082,.019,"z");
      box(root,ink,s*.523,1.822,-.737,.141,.108,.178,.017);
      box(root,cap,s*.396,1.946,-.737,.714,.119,.194,.023);
      for(let j=0;j<5;j++){
        const x=s*(.133+j*.133);
        for(const sign of sides)
          lens(root,color,x,1.946,-.737+sign*.096,.114,.088,.021);
        box(root,white,x,1.976,-.737,.108,.019,.199);
      }
      box(tail,ink,s*.664,.824,.037,.354,.361,.096,.028);
      lens(tail,brake,s*.782,.823,.089,.064,.269);
      for(const i of [-1,1]) {
        lens(tail,brake,s*.665,.822+i*.117,.089,.254,.044);
        lens(tail,led,s*.637,.822+i*.029,.093,.159,.032);
      }
      lens(tail,brake,s*.437,.978,.063,.249,.051);
      exhaust(tail,s*.619,.308,.1,.068,1.23);
      stripe(0x303849,s*.621,s*.493,.029,.011);
      box(root,carbon,s*.631,1.791,-1.138,.071,.076,.983,.029);
    }
    cyl(root,iron,-.28,1.806,-1.482,.073,.101);
    cyl(root,ink,-.28,1.981,-1.482,.016,.318,"y",.008);
    lens(root,brake,0,1.732,-1.852,.621,.041);
    box(root,carbon,0,1.881,-.737,1.599,.082,.242,.03);
    box(root,ink,0,2.018,-.737,1.593,.047,.22,.02);
    box(root,carbon,0,.87,-2.037,.949,.131,.093,.025);
    ball(tail,chrome,0,.866,.093,.12,.052,.025);
    ball(tail,blue,0,.866,.105,.102,.044,.024);
    return;
  }

  if(id===8) {
    // Flush nose with a single cooling slot. Light blades curl into the
    // shoulder on the front and double back towards the centre at the rear.
    plate(front,ink,.018,[[-.626,.39],[.626,.39],[.503,.259],[-.503,.259]]);
    vanes(front,0,.32,.044,.947,.109,3);
    plate(front,chrome,.028,[[-.077,.612],[.077,.612],[.062,.598],[.014,.589],[0,.51],[-.014,.589],[-.062,.598]],.011,1,.003);
    for(const s of sides) {
      const eye=group(front,s*.593,.702,-.038);
      eye.rotation.set(-.43,s*.454,.139*s);
      eye.scale.x=s;
      plate(eye,carbon,.029,[[-.177,-.059],[.155,-.039],[.289,.073],[.044,.054],[-.169,.019]],.074);
      plate(eye,led,.075,[[-.147,.018],[.209,.048],[.146,.021],[-.089,-.009]],.013);
      for(let i=0;i<3;i++)lens(eye,led,.024+i*.05,-.017,.078,.034,.023,.02,.006);
      plate(front,carbon,.019,[[.626,.278],[.718,.286],[.71,.532],[.681,.477]],.052,s);
      stripe(0xbb193b,s*.516,s*.303,.021,.008);
      const t=group(tail,s*.553,.706,.043);
      t.rotation.z=-.034*s;
      t.scale.x=s;
      plate(t,ink,0,[[-.181,.068],[.195,.102],[.214,-.117],[-.037,-.112],[.048,-.022],[-.113,-.016]]);
      plate(t,brake,.026,[[-.152,.031],[.174,.069],[.181,-.089],[.006,-.074],[.141,-.043],[.135,.023]],.017);
      lens(t,led,.059,-.01,.039,.1,.024);
      plate(tail,ink,.034,[[.41,.403],[.676,.445],[.742,.263],[.421,.261]],.024,s);
      lens(tail,brake,s*.587,.379,.056,.167,.03);
    }
    box(tail,carbon,0,.93,-.112,1.348,.047,.117,.017).rotation.x=-.094;
    plate(tail,chrome,.029,[[-.077,.787],[.077,.787],[.062,.771],[.014,.767],[0,.683],[-.014,.767],[-.062,.771]],.011,1,.003);
    for(let i=0;i<4;i++)box(tail,i%2?white:red,.286+i*.032,.628,.033,.021,.071,.026).rotation.z=.297;
    return;
  }

  if(id===9) {
    // R8 honeycomb intakes, single-frame grille and side blades.
    plate(front,carbon,.04,[[-.496,.541],[-.399,.653],[.399,.653],[.496,.541],[.422,.277],[-.422,.277]],.076);
    plate(front,recess,.078,[[-.452,.536],[-.378,.621],[.378,.621],[.452,.536],[.394,.306],[-.394,.306]],.028);
    const hex=new T.TorusGeometry(.03,.005,3,6);
    for(let i=-6;i<=6;i++)for(let j=0;j<5;j++)
      mesh(front,hex,iron).position.set(i*.058+(j%2)*.029-.014,.342+j*.056,.097);
    rings(front,.517,.124,.068);
    for(const s of sides) {
      daytime(s,.624,.672,.452);
      plate(front,ink,.028,[[.477,.291],[.883,.294],[.864,.528],[.544,.556]],.057,s);
      vanes(front,s*.698,.411,.066,.306,.211,3);
      winglet(s,.252,.231,.043);
      stripe(0xf9a21a,.537*s,.349*s,.016,.012);
      const blade=group(root,s*.944,.623,-.406);
      blade.rotation.y=-s*Math.PI*.5;
      plate(blade,carbon,-.011,[[-.086,-.287],[.163,-.216],[.125,.305],[-.163,.273]],.069,s);
      plate(blade,recess,-.039,[[-.061,-.246],[.136,-.196],[.097,.226],[-.078,.169]],.059,s);
      louvers(.623*s,1.002,.109,4);
      for(let j=0;j<5;j++)
        box(root,ink,s*.525,.979,-1.337-.064*j,.261,.038,.042,.014).rotation.x=.133;
      exhaust(tail,s*.622,.304,.129,.101,1.574);
      box(tail,ink,s*.656,.576,.034,.476,.213,.091,.025);
      vanes(tail,s*.656,.582,.085,.414,.166);
      box(tail,ruby,s*.621,.773,.051,.51,.119,.082,.022);
      lens(tail,brake,s*.635,.797,.098,.442,.032);
      for(let i=0;i<4;i++)
        lens(tail,brake,s*(.518+i*.075),.741,.099,.045,.033).rotation.z=s*.197;
    }
    rings(tail,.745,.045,.059);
    box(root,ink,0,.931,-1.642,.698,.039,.139,.016);
    return;
  }

  if(id===10) {
    // Twin compressor housings and a hot-red valley sit clear of the hood.
    plate(front,steel,.039,[[-.567,.821],[.567,.821],[.454,.509],[-.454,.509]],.036);
    plate(front,recess,.062,[[-.533,.799],[.533,.799],[.441,.541],[-.441,.541]],.024);
    vanes(front,0,.662,.079,.872,.224,6);
    box(front,steel,0,.665,.096,.978,.016,.019);
    ring(front,chrome,0,.673,.108,.089,.014);
    plate(front,chrome,.115,[[-.095,.657],[-.076,.701],[.061,.701],[.101,.726],[.063,.659]],.012);
    box(front,ink,0,.454,.057,1.876,.084,.141,.026);
    intake(front,0,.338,.027,1.116,.173);
    box(root,ink,0,.949,1.51,1.084,.088,.626,.034);
    box(root,red,0,1.077,1.433,.279,.237,.467,.058);
    for(let j=0;j<5;j++)box(root,steel,0,1.191,1.293+j*.067,.258,.019,.021,.009);
    box(tail,ink,0,.764,.042,1.648,.337,.072,.033);
    ring(tail,chrome,0,.774,.101,.117,.015);
    cyl(tail,iron,0,.774,.097,.104,.039,"z");
    cyl(tail,steel,0,.774,.123,.067,.021,"z");
    for(const s of sides) {
      stripe(0x4f5968,s*.479,s*.611,.038,.081);
      stripe(accent,s*.545,s*.659,.012,.018);
      winglet(s,.339,.217,.256);
      const lamp=group(front,s*.718,.681,.038);
      cyl(lamp,steel,0,0,0,.165,.095,"z");
      cyl(lamp,recess,0,0,.047,.151,.041,"z");
      ring(lamp,led,0,0,.077,.114,.018);
      cyl(lamp,0x8eb5c8,0,0,.075,.077,.026,"z");
      lens(lamp,led,0,.006,.096,.102,.024);
      box(front,amber,s*.721,.361,.069,.179,.052,.05,.019);
      // Turbine flanges, scroll, turbine blades and return manifold.
      const turbo=group(root,s*.319,1.137,1.53);
      turbo.rotation.set(-.174,s*.099,0);
      cyl(turbo,iron,0,0,0,.179,.269,"z");
      ring(turbo,brass,0,0,.038,.173,.04);
      ring(turbo,steel,0,0,.144,.137,.063);
      cyl(turbo,ink,0,0,.177,.098,.028,"z");
      for(let i=0;i<8;i++){
        const blade=group(turbo); blade.rotation.z=i*Math.PI/4;
        box(blade,steel,.013,.054,.195,.018,.071,.014,.005).rotation.z=.41;
      }
      cyl(turbo,chrome,0,0,.201,.039,.042,"z",.016);
      tube(root,iron,.054,[[s*.351,1.107,1.407],[s*.522,1.066,1.347],
        [s*.511,1.056,1.682],[s*.62,1.012,1.816],[s*.621,.917,1.816]]);
      for(let j=0;j<2;j++){
        const pipe=group(root,s*.972,.337,.468+j*.126);
        cyl(pipe,iron,0,0,0,.074,.273,"x");
        cyl(pipe,chrome,s*.11,0,0,.077,.064,"x");
        cyl(pipe,recess,s*.143,0,0,.06,.019,"x");
      }
      for(let j=0;j<3;j++){
        const x=s*(.438+j*.131);
        box(tail,steel,x,.766,.079,.098,.274,.037,.013).rotation.z=-s*.077;
        lens(tail,brake,x,.766,.105,.074,.246,.031,.012).rotation.z=-s*.077;
        box(tail,0xff5b4d,x,.766,.124,.029,.206,.009).rotation.z=-s*.077;
      }
      intake(tail,s*.604,.513,.024,.384,.144);
    }
    spoiler(1.12,-1.929,1.868,.227,.986,steel);
    return;
  }

  if(id===11) {
    // A low centre section between two raised, swept lamp nacelles.
    intake(front,0,.411,.039,.996,.219);
    box(front,ink,0,.221,.166,2.156,.064,.328,.029);
    box(front,paint,0,.211,.336,2.033,.026,.029,.01);
    box(tail,ink,0,.71,.018,1.655,.171,.089,.029);
    lens(tail,brake,0,.733,.075,1.595,.052);
    box(tail,paint,0,.657,.079,.693,.029,.026,.011);
    const snout=group(root,0,.747,1.49);
    snout.rotation.x=.319;
    cyl(snout,white,0,0,0,.193,.031);
    cyl(snout,accent,0,.018,0,.163,.024);
    for(const s of sides) {
      ball(root,paint,s*.736,.773,1.383,.238,.198,.482);
      const lamp=group(root,s*.731,.818,1.703);
      lamp.rotation.x=-.559;
      cyl(lamp,paint,0,0,0,.202,.147,"z");
      cyl(lamp,carbon,0,0,.086,.173,.041,"z");
      cyl(lamp,0x9fd2eb,0,0,.119,.149,.044,"z");
      ring(lamp,led,0,0,.147,.124,.019);
      for(const u of sides) for(const v of sides)
        cyl(lamp,white,.043*u,.043*v,.148,.023,.022,"z");
      cyl(snout,ruby,s*.069,.037,0,.043,.026);
      stripe(accent,s*.238,s*.271,.014,.026);
      stripe(white,s*.255,s*.299,.016,.028);
      winglet(s,.396,.273,.252);
      box(front,ink,s*.706,.431,.032,.356,.24,.099,.031);
      lens(front,led,s*.701,.486,.089,.292,.039);
      for(let j=0;j<4;j++)
        box(front,iron,s*(.609+j*.061),.38,.087,.028,.111,.026,.011).rotation.z=-s*.227;
      box(front,ink,s*1.057,.293,.156,.044,.201,.324,.017).rotation.x=.089;
      bar(front,iron,[s*.397,.604,.037],[s*.746,.248,.259],.024);
      // Twin exposed outlets and a cross-braced rear crash frame.
      cyl(tail,carbon,s*.545,.519,.084,.151,.179,"z");
      ring(tail,brass,s*.545,.519,.163,.13,.029);
      exhaust(tail,s*.545,.519,.173,.099);
      bar(tail,iron,[s*.841,.678,.097],[s*.381,.302,.193],.045);
      bar(tail,steel,[s*.806,.309,.143],[s*.391,.682,.115],.023);
      lens(tail,brake,s*.702,.683,.084,.203,.026);
      for(let j=0;j<3;j++) {
        const slat=group(root,s*(.683+j*.067),1.011,-1.17);
        box(slat,ink,0,0,0,.035,.031,.313,.01).rotation.x=-.124;
      }
    }
    spoiler(1.538,-1.957,2.527,.462,.828,paint,true);
    box(tail,ink,0,.228,.186,1.941,.057,.267,.019);
    return;
  }

  if(id===12) {
    // Electric Group B silhouette with floating aero shelves and pixel bars.
    plate(front,iron,.067,[[-.633,.843],[.633,.843],[.732,.545],[.576,.275],[-.576,.275],[-.732,.545]],.097);
    plate(front,ink,.126,[[-.558,.773],[.558,.773],[.658,.526],[.512,.336],[-.512,.336],[-.658,.526]],.039);
    plate(front,recess,.151,[[-.461,.738],[.461,.738],[.517,.492],[.472,.37],[-.472,.37],[-.517,.492]],.016);
    rings(front,.553,.183,.092,white);
    stripe(white,0,0,.452,.648);
    stripe(red,-.061,.037,.206,.218,1.077,nose-.003,.011);
    // The wide upper lip tapers towards the central grille.
    for(const s of sides) {
      const pod=group(front,s*.817,.653,.086);
      pod.rotation.y=s*.092;
      box(pod,carbon,0,0,0,.471,.367,.229,.022);
      box(pod,ink,0,.033,.113,.409,.157,.039,.017);
      for(let j=0;j<6;j++)
        lens(pod,led,s*(j-2.5)*.062,.061,.136,.034,.048).rotation.z=-s*.275;
      lens(pod,led,0,-.019,.137,.343,.019);
      box(pod,red,0,.142,.106,.471,.048,.049,.014);
      winglet(s,.237,.507,.084);
      winglet(s,.457,.497,.149,white);
      box(front,red,s*1.075,.359,.035,.047,.278,.227,.016);
      for(let j=0;j<5;j++)
        box(front,iron,s*(.477-.047*j),.399,.168,.028,.05,.012).rotation.z=-s*.265;
      stripe(red,s*.452,s*.58,.079,.039);
      louvers(s*.392,1.23,.145,4);
      box(root,white,s*.916,1.043,1.254,.227,.051,.801,.019).rotation.x=.058;
      for(const at of [.997,1.491])
        box(root,ink,s*.908,.984,at,.06,.116,.137,.013);
      for(let j=0;j<3;j++)
        box(root,carbon,s*.916,1.079,1.197+j*.109,.188,.024,.051,.01);
      box(tail,iron,s*.706,.491,.021,.445,.539,.116,.032);
      vanes(tail,s*.699,.498,.096,.363,.341,6);
      box(tail,ink,s*.861,.812,.052,.32,.143,.153,.025);
    }
    box(tail,ink,0,.81,.043,1.941,.206,.126,.023);
    lens(tail,brake,0,.851,.108,1.602,.033);
    for(let i=-10;i<=10;i++)
      lens(tail,brake,i*.083,.781,.117,.041,.047).rotation.z=.272;
    rings(tail,.661,.083,.047,white);
    spoiler(1.384,-1.772,2.292,.386,.977,red,true);
    return;
  }
  if(id===13) {
    // Airslayer's deep foreplanes and split cooling ducts flank a raised
    // charge-air inlet, with exhausts inboard of the rear ducts.
    plate(front,steel,.047,[[-.422,.736],[.422,.736],[.344,.539],[-.344,.539]],.037);
    plate(front,recess,.079,[[-.39,.717],[.39,.717],[.323,.56],[-.323,.56]],.027);
    vanes(front,0,.638,.098,.615,.147,3,carbon);
    oval(front,.644,.127,0x254482);
    intake(front,0,.393,.082,1.017,.236);
    scoop(1.013,1.362,.707,.466,paint);
    for(const s of sides) {
      daytime(s,.728,.659,.476);
      stripe(white,s*.43,s*.629,.142,.045);
      stripe(red,s*.502,s*.681,.054,.081);
      stripe(white,s*.602,s*.759,.037,.021);
      louvers(s*.837,1.131,.169,5);
      winglet(s,.486,.371,.325);
      winglet(s,.347,.41,.184);
      box(front,ink,s*.725,.441,.033,.32,.257,.113,.028);
      for(let j=-1;j<=1;j++)
        box(front,iron,s*(.726+j*.082),.448,.103,.043,.202,.038,.009).rotation.z=-s*.171;
      box(front,accent,s*.672,.576,.103,.173,.027,.024,.008);
      box(front,ink,s*1.012,.324,.096,.062,.202,.342,.021).rotation.x=-.164;
      bar(front,steel,[s*.416,.522,.139],[s*.529,.238,.23],.021);
      // Rear arch pressure relief and vertical tyre guards.
      box(tail,carbon,s*.801,.49,.04,.264,.349,.128,.024);
      vanes(tail,s*.799,.498,.12,.224,.293,5);
      exhaust(tail,s*.494,.342,.124,.097,1.24);
      box(tail,ruby,s*.613,.8,.023,.526,.189,.116,.03);
      lens(tail,brake,s*.608,.856,.093,.424,.051);
      lens(tail,brake,s*.788,.803,.094,.059,.137);
      lens(tail,led,s*.602,.774,.093,.232,.039);
      for(const j of [-1,1])
        box(root,ink,s*.913,.268,j*1.161-.45,.314,.317,.043,.014);
    }
    oval(tail,.777,.017);
    spoiler(1.52,-1.935,2.289,.392,1.041,accent,true);
    return;
  }

  // Both vintage Subaru shells have recessed, rectangular sealed beams.
  // The pickup wears twin round auxiliary lights behind the bumper guards.
  const ute=id===15;
  box(front,ink,0,.652,.031,1.781,.342,.138,.022);
  box(front,steel,0,.798,.093,1.758,.03,.033,.009);
  vanes(front,0,.642,.109,.816,.254,5);
  oval(front,.666,.128);
  box(front,carbon,0,.417,.047,1.911,.167,.208,.027);
  box(front,ute?red:blue,0,.468,.152,1.823,.036,.027,.009);
  box(tail,carbon,0,.438,.017,1.84,.159,.09,.027);
  box(tail,ink,0,.719,.014,1.772,.269,.126,.018);
  for(const s of sides) {
    for(const j of [0,1]) {
      const x=s*(.526+j*.212);
      box(front,steel,x,.652,.117,.2,.173,.054,.011);
      lens(front,led,x,.652,.146,.175,.151,.022);
      for(let k=-1;k<=1;k++)
        box(front,0xc3e2ef,x+.042*k,.65,.158,.012,.119,.007);
    }
    box(front,amber,s*.869,.645,.113,.043,.16,.054,.013);
    box(front,chrome,s*.691,.395,.157,.314,.037,.021);
    winglet(s,.316,.291,.197);
    box(front,ink,s*.991,.278,.096,.037,.222,.261,.013).rotation.x=-.18;
    for(const axle of [-1.2,1.18]) {
      const guard=group(root,s*.935,.254,axle-.482);
      guard.rotation.x=-.087;
      box(guard,ink,0,0,0,.317,.343,.043,.013);
      box(guard,ute?amber:blue,0,-.113,0,.291,.039,.05,.01);
    }
    const lamp=group(tail,s*.605,.721,.077);
    box(lamp,ruby,0,0,0,.486,.211,.044,.013);
    lens(lamp,brake,-s*.074,.041,.029,.287,.092);
    lens(lamp,brake,s*.149,-.055,.031,.141,.06);
    lens(lamp,led,-s*.074,-.055,.031,.287,.055);
    box(lamp,amber,s*.151,.043,.031,.133,.077,.024,.01);
    for(let i=-1;i<=1;i++)
      box(lamp,ruby,-s*.074+i*.071,.041,.05,.008,.101,.01);
    box(tail,steel,s*.692,.432,.071,.248,.04,.042,.008);
    exhaust(tail,s*.593,.289,.122,.078,1.418);
  }
  intake(front,0,.321,.085,.817,.119,ink);

  if(!ute) {
    // Vented luggage rack, long black rails and a raised tailgate air brake.
    box(root,ink,0,1.646,-1.028,1.363,.058,.794,.021);
    for(const s of sides) {
      stripe(blue,s*.397,s*.464,.179,.096);
      stripe(red,s*.523,s*.556,.068,.056);
      stripe(blue,s*.697,s*.656,.039,.029);
      louvers(s*.706,1.203,.142,5);
      for(const z of [-1.445,-.64])
        box(root,steel,s*.643,1.61,z,.069,.157,.138,.02);
      tube(root,carbon,.039,[[s*.673,1.566,-1.633],[s*.673,1.724,-1.48],
        [s*.673,1.748,-1.201],[s*.673,1.748,-.709],[s*.673,1.588,-.479]]);
      for(const z of [-1.234,-.858])
        cyl(root,steel,0,1.702,z,.028,1.394,"x");
      // Pop-up fender flaps in the parked position.
      box(root,carbon,s*.877,1.014,1.222,.24,.043,.717,.018).rotation.x=.051;
      box(root,blue,s*.882,1.039,1.167,.189,.018,.107).rotation.x=.051;
      box(root,red,s*.882,1.046,1.02,.189,.017,.105).rotation.x=.051;
      box(tail,blue,s*.519,.902,.035,.717,.049,.036,.009);
      box(tail,red,s*.519,.947,.023,.717,.025,.03,.009);
    }
    scoop(.985,1.343,.563,.419,white);
    box(root,blue,0,1.651,-.944,.761,.062,.555,.027);
    box(root,carbon,0,1.681,-.992,.294,.039,.397,.018);
    oval(tail,.727,.077);
    spoiler(1.68,-1.777,1.899,.277,1.559,red);
  } else {
    // The Brataroo bed is a small exposed machinery bay, complete with a
    // braced radiator, twin fans and a pair of spot lamps on the cab.
    box(root,ink,0,1.036,-1.376,1.569,.078,.915,.029);
    box(root,iron,0,1.087,-1.448,1.286,.069,.712,.023);
    for(let j=0;j<14;j++)
      box(root,carbon,0,1.125,-1.759+.049*j,1.194,.019,.024);
    for(const s of sides) {
      stripe(red,s*.312,s*.393,.067,.082);
      stripe(ink,s*.39,s*.472,.068,.068);
      stripe(0xff7831,s*.225,s*.302,.071,.069);
      const pod=group(root,s*.507,1.698,-.627);
      cyl(pod,carbon,0,0,0,.123,.145,"z");
      cyl(pod,chrome,0,0,.074,.11,.026,"z");
      cyl(pod,white,0,0,.091,.086,.016,"z");
      cyl(pod,amber,0,0,.104,.064,.018,"z");
      box(pod,ink,0,-.093,-.021,.111,.112,.107,.018);
      const flap=group(root,s*.862,1.039,1.277);
      flap.rotation.x=.155;
      box(flap,carbon,0,0,0,.326,.058,.736,.022);
      box(flap,red,s*.107,.034,0,.044,.027,.682,.012);
      for(let i=0;i<4;i++)box(flap,ink,-s*.049,.033,-.192+i*.106,.162,.023,.071,.01).rotation.x=.16;
      box(front,ink,s*.409,.424,.174,.087,.324,.07,.017);
      cyl(front,iron,s*.267,.414,.196,.116,.083,"z");
      cyl(front,white,s*.267,.414,.246,.098,.029,"z");
      box(front,amber,s*.267,.414,.262,.171,.028,.014);
      const fan=group(root,s*.302,1.14,-1.44);
      cyl(fan,ink,0,0,0,.271,.051);
      mesh(fan,new T.TorusGeometry(.258,.016,6,32),steel).rotation.x=-Math.PI/2;
      for(let j=0;j<8;j++){
        const hub=group(fan);
        hub.rotation.y=j*Math.PI/4;
        box(hub,iron,.049,.032,.126,.079,.024,.195,.012).rotation.y=.579;
      }
      cyl(fan,amber,0,.043,0,.079,.042);
      tube(root,red,.036,[[s*.737,1.072,-1.867],[s*.727,1.216,-1.553],
        [s*.694,1.431,-1.144],[s*.65,1.561,-.776]]);
      bar(root,steel,[s*.594,1.247,-1.809],[-s*.605,1.247,-1.122],.032);
      box(root,ink,s*.786,1.063,-1.437,.077,.078,1.023,.024);
      for(const row of [0,1])
        box(tail,row?red:amber,s*.459,.889+row*.049,.037,.885,.047,.068,.01);
    }
    scoop(.982,1.356,.442,.428,ink);
    oval(tail,.724,.079);
    spoiler(1.455,-1.93,2.349,.417,1.019,amber,true);
  }
}
