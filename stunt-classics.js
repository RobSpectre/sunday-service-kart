import * as T from "three";
import { group, box, cyl } from "./models.js";

const chrome = 0xe3eef9, steel = 0x95a8bf, rubber = 0x131926, slate = 0x30394b;
const gold = 0xf9b93c, glass = 0x19334c, ivory = 0xfff3cc, amber = 0xff8611;
const brake = new T.MeshStandardMaterial({
  color:0xec1031, emissive:0xff1226, emissiveIntensity:.32, roughness:.15,
});
const headlight = new T.MeshStandardMaterial({
  color:0xfff7dd, emissive:0xffedbd, emissiveIntensity:.24, roughness:.19,
});

function lens(parent,material,x,y,z,w,h) {
  box(parent,ivory,x,y,z,w,h,.028,.012).material = material;
}

// All four wheels still use the regular animated joint and tire geometry.
export function classicRim(wheel,{id,spokes,rims},s,r,mesh) {
  function ring(color,radius,width,d) {
    const bead = mesh(wheel,new T.TorusGeometry(r*radius,width,6,40),color);
    bead.position.x=s*d;
    bead.rotation.y=Math.PI/2;
  }
  ring(id===24 ? ivory : 0x363b47,.833,id===24?.024:.007,.176);
  ring(chrome,.674,.019,.179);
  cyl(wheel,rubber,0,0,0,r*.687,.309,"x");
  cyl(wheel,slate,s*.162,0,0,r*.596,.028,"x");
  if(id===23) {
    // Pressed alloy caps with oval cooling slots around a deep centre.
    cyl(wheel,steel,s*.182,0,0,r*.575,.035,"x",r*.54);
    for(let k=0;k<spokes;k++) {
      const hub=group(wheel);
      hub.rotation.x=k*2*Math.PI/spokes;
      box(hub,rubber,s*.204,r*.453,0,.014,.041,.086,.006);
    }
    ring(chrome,.34,.011,.204);
  } else {
    for(let k=0;k<spokes;k++) {
      const hub=group(wheel);
      hub.rotation.x=k*2*Math.PI/spokes;
      // Slot mags on the van, laced gold wires on the Delta.
      if(id===22)box(hub,rims,s*.183,r*.42,0,.046,r*.49,.098,.021);
      else for(const dir of [-1,1])
        box(hub,rims,s*.186,r*.432,dir*.039,.02,r*.54,.017).rotation.x=dir*.574;
    }
  }
  cyl(wheel,chrome,s*.215,0,0,r*.262,.044,"x");
  cyl(wheel,id===24?gold:rubber,s*.24,0,0,r*.194,.017,"x");
  cyl(wheel,id===22?chrome:id===23?0x224fa0:0x9d1536,s*.253,0,0,r*.126,.019,"x");
}

// A short, high windshield leaves the steering wheel and seated driver exposed.
export function vanCab(root,{paint},material,mesh) {
  box(root,paint,0,1.427,-1.236,1.969,.844,1.588,.077);
  box(root,rubber,0,1.462,-.444,1.791,.681,.071,.033);
  box(root,0xffeed0,0,1.838,-1.234,1.986,.146,1.59,.071);
  box(root,chrome,0,1.795,-1.234,2.003,.03,1.604,.014);
  for(let i=-3;i<=3;i++)
    box(root,ivory,i*.209,1.909,-1.237,.084,.021,1.255,.01);

  for(const s of [-1,1]) {
    const panel=group(root,s*.986,1.283,-1.233);
    panel.rotation.y=s*Math.PI/2;
    const sign=new T.PlaneGeometry(1.391,.316);
    const uv=sign.attributes.uv;
    for(let i=0;i<uv.count;i++)uv.setXY(i,(uv.getX(i)*970+555)/1536,(uv.getY(i)*124+1)/1024);
    mesh(panel,sign,material);
    for(const y of [-1,1])
      box(panel,0xdea347,0,y*.151,.003,1.385,.01,.006);
    // Circular, deeply tinted coach window in each rear quarter.
    const port=group(panel,s*.499,.327,.01);
    cyl(port,chrome,0,0,0,.17,.031,"z");
    cyl(port,rubber,0,0,.018,.151,.023,"z");
    cyl(port,glass,0,0,.035,.133,.016,"z");
    for(const k of [-1,1])
      box(port,0x73aec9,k*.041,.025,.046,k>0?.029:.059,.174,.009).rotation.z=-.54;
    for(let i=0;i<3;i++)
      box(panel,0xe7ac3f,s*(.078-i*.051),.33,.009,.019,.106,.015).rotation.z=-s*.37;
  }
  const frame=group(root,0,1.338,1.292);
  frame.rotation.x=-.355;
  box(frame,chrome,0,0,0,1.824,.569,.068,.031);
  box(frame,rubber,0,0,-.029,1.788,.534,.05,.024);
  box(frame,glass,0,0,-.053,1.729,.474,.03,.014);
  box(frame,rubber,0,.205,-.092,.344,.126,.041,.02);
  box(frame,0x62879e,0,.205,-.109,.301,.092,.026,.013);
  box(frame,rubber,0,0,.023,1.768,.533,.079,.034);
  box(frame,glass,0,0,.055,1.706,.474,.046,.022);
  for(const s of [-1,1]) {
    box(frame,0x4986a3,s*.442,.061,.079,.198,.37,.007).rotation.z=-.492;
    box(frame,0x6cb3c3,s*.442+.179,.071,.079,.038,.348,.007).rotation.z=-.492;
    box(frame,rubber,s*.431,-.163,.092,.593,.022,.023).rotation.z=.11;
  }
  box(frame,paint,0,.282,.014,1.861,.071,.135,.034);
}

function chevy(root,front,tail,spec) {
  const {paint}=spec;
  box(front,chrome,0,.73,-.008,1.874,.444,.154,.031);
  box(front,slate,0,.73,.058,1.809,.382,.05,.024);
  box(front,rubber,0,.74,.083,1.227,.329,.025);
  for(let k=-2;k<=2;k++)
    box(front,chrome,0,.745+.063*k,.102,1.23,.022,.028);
  for(const s of [-1,1]) {
    cyl(front,chrome,s*.747,.751,.091,.152,.067,"z");
    cyl(front,rubber,s*.747,.751,.127,.131,.022,"z");
    cyl(front,ivory,s*.747,.751,.144,.116,.021,"z").material=headlight;
    box(front,amber,s*.742,.584,.103,.222,.043,.036,.012);
    box(front,chrome,s*.591,.747,.106,.026,.35,.053);
    const pipe=group(root,s*1.012,.262,-.007);
    cyl(pipe,steel,0,0,0,.074,1.456,"z");
    cyl(pipe,chrome,0,.026,0,.052,1.466,"z");
    for(const z of [-.594,.594])cyl(pipe,slate,0,0,z,.078,.06,"z");
    cyl(pipe,rubber,0,0,-.735,.059,.016,"z");

    box(tail,0x074849,s*.435,1.452,.003,.824,.716,.055,.027);
    box(tail,paint,s*.435,1.452,.02,.798,.69,.043,.021);
    box(tail,chrome,s*.433,1.48,.037,.641,.468,.047,.023);
    box(tail,rubber,s*.433,1.48,.053,.611,.441,.044,.021);
    box(tail,glass,s*.433,1.48,.075,.576,.407,.02,.009);
    box(tail,0x4a83a9,s*.433,1.501,.088,.139,.319,.009).rotation.z=-.399;
    box(tail,chrome,s*.759,.686,.036,.186,.336,.049,.022);
    lens(tail,brake,s*.759,.726,.066,.145,.21);
    box(tail,ivory,s*.759,.582,.066,.146,.057,.034,.012);
  }
  // Two swept bars over a solid centre form the little gold nose badge.
  box(front,chrome,0,.739,.13,.344,.072,.017);
  box(front,chrome,0,.739,.132,.152,.121,.016).rotation.z=.18;
  box(front,gold,0,.739,.144,.327,.053,.017);
  box(front,gold,0,.739,.145,.137,.106,.016).rotation.z=.18;
  box(tail,chrome,-.122,1.175,.05,.139,.038,.034,.014);
  for(const [i,col] of [ivory,0xffc022,0xff791d,0xef4126,0xa32445].entries())
    box(tail,col,0,1.036-i*.04,.033,1.832,.04,.029);
  box(tail,0x073e47,0,.849,.045,.018,.509,.03);
}

function granada(front,tail) {
  box(front,chrome,0,.669,-.013,1.752,.375,.126,.032);
  box(front,rubber,0,.677,.052,1.698,.299,.042,.013);
  for(let i=-3;i<=3;i++)
    box(front,i===0?chrome:steel,0,.682+i*.039,.083,1.085,.014,.02);
  for(const s of [-1,1]) {
    box(front,chrome,s*.684,.681,.08,.304,.259,.052,.025);
    lens(front,headlight,s*.684,.691,.112,.265,.193);
    for(let k=-2;k<=2;k++)
      box(front,0xf3d594,s*.684+k*.046,.69,.129,.01,.184,.006);
    box(front,amber,s*.852,.653,.041,.061,.185,.126,.024);
    box(tail,chrome,s*.603,.669,.034,.543,.234,.076,.032);
    lens(tail,brake,s*.589,.669,.075,.282,.187);
    box(tail,amber,s*.79,.669,.078,.109,.183,.031,.014);
    box(tail,ivory,s*.395,.669,.078,.065,.183,.033,.012);
  }
  cyl(front,chrome,0,.675,.102,.107,.041,"z").scale.y=.54;
  cyl(front,0x194a9b,0,.675,.125,.092,.016,"z").scale.y=.473;
  // Tiny '72 monogram in the nose oval.
  for(const x of [-.03,.03])
    box(front,ivory,x,.696,.141,.04,.011,.012);
  box(front,ivory,-.028,.674,.141,.012,.054,.012).rotation.z=-.432;
  box(front,ivory,.025,.674,.141,.012,.05,.012).rotation.z=-.82;
  box(front,ivory,.03,.654,.141,.046,.011,.012);
  box(tail,slate,0,.861,.024,1.684,.062,.037);
  box(tail,chrome,0,.862,.047,1.673,.017,.021);
  cyl(tail,steel,-.613,.234,.041,.07,.255,"z");
  cyl(tail,rubber,-.613,.234,.172,.055,.015,"z");
}

// A sky, horizon and pavement reflection is baked into the chrome ball.
// It stays legible from the chase camera without a cubemap or extra lights.
function trailerHitch(tail,mesh) {
  box(tail,slate,0,.299,.023,1.438,.154,.238,.027);
  box(tail,rubber,0,.289,.206,.299,.242,.492,.023);
  box(tail,steel,0,.289,.408,.331,.278,.071,.019);
  box(tail,slate,0,.289,.54,.231,.199,.427,.026);
  cyl(tail,chrome,0,.289,.307,.042,.418,"x");
  for(const s of [-1,1]) {
    cyl(tail,gold,s*.207,.289,.307,.062,.044,"x");
    cyl(tail,steel,s*.516,.281,.122,.044,.036,"z");
  }
  box(tail,steel,0,.319,.752,.402,.148,.369,.031);
  cyl(tail,rubber,0,.391,.768,.197,.046);
  cyl(tail,chrome,0,.485,.768,.164,.165,"y",.104);
  cyl(tail,gold,0,.426,.768,.187,.052);
  const globe=new T.SphereGeometry(.311,36,32), colors=[];
  const stops=[[-1,0x132236],[-.75,0xf7fbff],[-.52,0x97abc5],[-.24,0x435370],
    [-.081,0x161828],[0,0x272139],[.075,0xffeac5],[.144,0xe6f5ff],
    [.433,0x5386cb],[.706,0x204d8b],[.826,0xb4dfff],[1,0xf8fdff]];
  const v=new T.Vector3(), color=new T.Color(), second=new T.Color();
  for(let i=0;i<globe.attributes.position.count;i++) {
    v.fromBufferAttribute(globe.attributes.position,i).normalize();
    const y=v.y+.134*v.x*v.z;
    let k=1;
    while(k<stops.length-1 && y>stops[k][0])k++;
    const [a,c]=stops[k-1], [b,d]=stops[k];
    const shine=Math.max(0,.527*v.x+.531*v.y+.663*v.z)**58;
    color.setHex(c).lerp(second.setHex(d),T.MathUtils.clamp((y-a)/(b-a),0,1));
    color.lerp(second.setHex(0xffffff),shine).toArray(colors,colors.length);
  }
  globe.setAttribute("color",new T.Float32BufferAttribute(colors,3));
  mesh(tail,globe,new T.MeshStandardMaterial({vertexColors:true,roughness:.21}))
    .position.set(0,.788,.768);
}

function oldsmobile(front,tail,mesh) {
  box(front,chrome,0,.727,.013,1.926,.439,.144,.033);
  box(front,slate,0,.74,.079,1.856,.353,.062,.012);
  for(const s of [-1,1]) {
    const grille=group(front,s*.238,.711,.124);
    grille.rotation.y=s*.088;
    box(grille,chrome,0,0,0,.471,.464,.069,.017);
    box(grille,rubber,0,0,.037,.417,.417,.033);
    for(let i=-5;i<=5;i++)
      box(grille,steel,i*.036,0,.056,.015,.409,.026);
    for(let i=-2;i<=2;i++)
      box(grille,chrome,0,i*.076,.071,.421,.011,.018);
    box(front,chrome,s*.701,.755,.102,.428,.215,.05,.011);
    for(const x of [.599,.803]) {
      box(front,rubber,s*x,.757,.126,.196,.168,.024,.011);
      lens(front,headlight,s*x,.757,.143,.171,.144);
    }
    box(front,amber,s*.704,.575,.11,.389,.073,.035,.009);
    box(tail,chrome,s*.711,.737,.033,.449,.314,.07,.021);
    for(let i=0;i<4;i++)
      lens(tail,brake,s*(.551+i*.106),.737,.076,.092,.262);
    box(tail,ivory,s*.407,.682,.043,.092,.141,.036,.008);
    box(tail,chrome,s*.716,.943,.034,.454,.023,.026);
  }
  box(front,chrome,0,1.046,-.094,.04,.137,.039);
  const crest=mesh(front,new T.TorusGeometry(.078,.011,6,22),gold);
  crest.position.set(0,1.153,-.094);
  crest.scale.x=.72;
  box(front,chrome,0,1.155,-.094,.016,.136,.027).rotation.z=-.214;
  trailerHitch(tail,mesh);
}

export function classicTrim(root,spec,mesh,tube) {
  const {id,nose,rear,breadth,van,bed,deckY}=spec;
  const front=group(root,0,0,nose), tail=group(root,0,0,rear);
  tail.rotation.y=Math.PI;
  const half=id===24?1.017:van?.97:.913;
  for(const end of [front,tail]) {
    box(end,chrome,0,.402,.031,half*2,.161,.211,.031);
    box(end,slate,0,.415,.139,half*1.915,.044,.021);
    for(const s of [-1,1]) {
      box(end,chrome,s*.552,.405,.133,.082,.211,.089,.022);
      box(end,rubber,s*.552,.405,.178,.053,.178,.025,.01);
    }
  }
  for(const s of [-1,1]) {
    for(const z of van?[-.259]:[-.665,.307]) {
      const x=(breadth(z)-.004)*s;
      box(root,rubber,x,bed-.079,z,.031,.048,.161,.01);
      box(root,chrome,x+s*.013,bed-.064,z,.031,.027,.159,.009);
    }
    if(!van) {
      const [base,top,h,rim]=spec.cab;
      // Vinyl-covered sail panels and polished rain gutters.
      const angle=Math.atan2(top-base-.059,h-bed-.064);
      const wide=id===24?.216:.117;
      const rearPost=group(root,s*(rim+.826)*.5,(h+bed+.064)/2,(base+top)/2+.086);
      rearPost.rotation.x=angle;
      rearPost.rotation.z=s*.17;
      box(rearPost,spec.vinyl,0,0,0,.157,Math.hypot(top-base-.059,h-bed-.064)+.054,wide,.026);
      box(rearPost,chrome,s*.079,0,wide*.435,.019,.525,.024);
      tube(root,chrome,.017,[[s*(rim+.023),h+.022,top],[s*(rim+.036),h+.018,-.394]]);
      box(root,steel,s*.833,bed+.11,-.765,.042,.031,.734);
      if(id===24) {
        box(rearPost,gold,s*.085,0,0,.023,.118,.081,.01);
        box(rearPost,0x761c29,s*.099,0,0,.012,.086,.053);
      }
    }
  }
  // Narrow, raised swage lines give the long hoods a distinct centre crown.
  if(!van)for(const s of [-1,1]) {
    const points=[];
    for(let k=0;k<=8;k++) {
      const t=k/8, x=s*(.512-t*.35), z=1.12+t*(nose-1.19);
      points.push([x,deckY(x,z),z]);
    }
    tube(root,id===24?0xa62747:0xc2b9eb,.013,points);
  }
  if(van)chevy(root,front,tail,spec);
  else if(id===23)granada(front,tail);
  else oldsmobile(front,tail,mesh);
}
