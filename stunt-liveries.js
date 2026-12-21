import * as T from "three";

// One paint atlas per chassis. The two flanks are laid out independently so
// lettering reads forwards on both sides, with space below for the tail badge.
const white = "#f4faff", ink = "#10192b", blue = "#1453c5", red = "#ff2733", gold = "#ffcb31";

// The No. 23 nose and tail use the bottom strip of the same atlas as the doors.
export const zDecals = {
  model: [0, 280, "#a11128", "300ZX"],
  make: [288, 358, "#fcfbf6", "NISSAN"],
  tire: [654, 353, "#fcfbf6", "DUNLOP"],
  team: [1015, 257, "#fcfbf6", "NISMO"],
  number: [1280, 135, "#fcfbf6", "23"],
  lamp: [1423, 113, "#ffdb59", "CIBIÉ"]
};

// The Granada carries a bank of purple clouds up over each rear wheel.
// The visible door area is roughly x = -250..250, y = -100..140.
function purpleClouds(c) {
  const bank = new Path2D("M-770 146 V-26 Q-655 -91 -575 -35 Q-545 -88 -470 -71 " +
    "Q-412 -133 -339 -67 Q-261 -89 -217 -25 Q-174 -57 -123 -31 " +
    "C-129 -97 -51 -117 -14 -75 Q50 -110 81 -56 Q126 -81 170 -65 " +
    "C186 -129 268 -160 331 -107 Q372 -158 440 -122 Q541 -181 581 -97 " +
    "Q655 -137 705 -72 L770 -59 V200 H-770Z");
  c.lineJoin = "round";
  c.fillStyle = "#6d33b9"; c.strokeStyle = "#45225f"; c.lineWidth = 12;
  c.stroke(bank); c.fill(bank);
  c.save(); c.clip(bank);
  c.lineWidth = 15; c.strokeStyle = "#fff1ff"; c.stroke(bank);
  c.translate(2,24); c.fillStyle="#c181ff"; c.fill(bank);
  c.fillStyle = "#9054df";
  c.fill(new Path2D("M-740 73 V-5 Q-468 -94 -252 56 Q-201 4 -133 33 " +
    "Q-118 -13 -73 7 C-100 46 -48 45 -41 11 C-38 -10 -56 -13 -66 -17 " +
    "C10 -44 8 51 65 26 Q110 -26 177 -11 Q205 -79 302 -55 Q382 -143 506 -76 " +
    "L800 -48 V211 H-740Z"));
  c.fillStyle = "#582a9d";
  c.fill(new Path2D("M-749 144 V32 C-573 16 -354 -15 -242 74 Q-192 33 -153 80 " +
    "C-105 37 -58 119 17 65 Q56 27 102 58 Q151 -1 213 28 " +
    "C261 47 262 -23 222 -10 Q263 -74 340 -37 L780 -26 V184 H-750Z"));
  c.restore();
  for(const [x,y,r] of [[-227,41,18],[6,-23,13],[71,87,23],[180,33,9],[218,-79,17],[580,-63,14]]) {
    c.fillStyle="#fff4ed";
    c.save(); c.translate(x,y); c.scale(r,r);
    c.fill(new Path2D("M0 -1.44 Q.13 -.18 .98 0 Q.13 .18 0 1.44 Q-.13 .18 -.98 0 Q-.13 -.18 0 -1.44"));
    c.restore();
  }
}

export function wrap(spec) {
  const {id, paint, plate} = spec;
  const bg = "#" + paint.toString(16).padStart(6, "0");
  const sheet = document.createElement("canvas");
  sheet.width = 1536;
  sheet.height = 1024;
  const c = sheet.getContext("2d");
  c.fillStyle = bg;
  c.fillRect(0, 0, sheet.width, sheet.height);
  function path(color, points) {
    c.fillStyle = color;
    c.beginPath();
    for (let i = 0; i < points.length; i += 2) c.lineTo(points[i], points[i+1]);
    c.closePath();
    c.fill();
  }
  function circle(color, x, y, r) {
    c.fillStyle = color;
    c.beginPath(); c.arc(x,y,r,0,2*Math.PI); c.fill();
  }
  function title(color, label, x, y, size, width, slant = -.13) {
    c.save();
    c.fillStyle = color;
    c.textAlign = "center"; c.textBaseline = "middle";
    c.font = "400 " + size + "px Bungee, sans-serif";
    c.translate(x,y); c.transform(1,0,slant,1,0,0);
    c.fillText(label,0,0,width);
    c.restore();
  }
  function rally(color, label, x, y, w, h, slant = -.12) {
    c.save();
    c.translate(x,y);
    c.fillStyle=color;
    c.font='900 100px "Barlow Condensed", sans-serif';
    const m=c.measureText(label);
    c.transform(w/m.width,0,slant*h/70,h/70,0,0);
    c.fillText(label,-m.width/2,35);
    c.restore();
  }
  function star(color,x,y,r) {
    const points=[];
    for(let i=0;i<10;i++) {
      const a = i*Math.PI/5, size = i%2 ? .442*r : r;
      points.push(x+Math.sin(a)*size,y-Math.cos(a)*size);
    }
    path(color,points);
  }
  function number(x,y,fg,bg,label) {
    circle(ink,x+4,y+4,87);
    circle(bg,x,y,86);
    title(fg,label,x,y,105,144);
  }
  function blocks(x,y,w,h,...colors) {
    for(const color of colors) {
      path(color,[x,y,x+w,y,x+w-h*.52,y+h,x-h*.52,y+h]);
      x += w*1.14;
    }
  }
  for (const side of [1,-1]) {
    c.save();
    c.translate(768,side === 1 ? 221 : 669);
    c.beginPath(); c.rect(-768,-221,1536,442); c.clip();
    // Positive local X here always points towards the rear wheel.
    c.scale(side,1);
    switch(id) {
      case 7:
        path(white,[-281,-221,366,-221,261,151,-260,151]);
        for(const [y,width,color] of [[-65,14,blue],[-48,6,gold],[79,9,blue],[91,9,gold]]) {
          path(color,[-297,y,508,y-24,441,y+width-24,-297,y+width]);
        }
        blocks(578,-110,28,130,white,gold,white);
        break;
      case 8:
        // Warp-speed plaid over deep candy paint.
        c.save();
        c.beginPath(); c.moveTo(-480,140); c.lineTo(760,129);c.lineTo(760,-130); c.clip();
        for(let i=-7;i<=30;i++) {
          const x=i*39;
          path("#58041a99",[x,138,x+19,138,x+186,-154,x+167,-154]);
        }
        for(let y=-100;y<170;y+=33)
          path("#eb827648",[-500,y+91,782,y-60,782,y-48,-500,y+103]);
        c.restore();
        path(ink,[-601,127,532,-4,478,170,-601,170]);
        path(white,[-248,97,444,16,411,29,-248,102]);
        break;
      case 9:
        path(ink,[214,-217,412,-189,214,142,111,141]);
        path("#495568",[234,-177,280,-155,173,136,152,136]);
        path(ink,[-271,125,299,62,284,165,-271,165]);
        blocks(-174,81,20,35,red,ink,ink);
        break;
      case 10:
        // Stealth facets with sky blue and red speed lines.
        for(let i=-9;i<=8;i++) {
          const x=i*86;
          path(i%2 ? "#383e50" : "#2e3242",[x-164,-167,x+60,-110,x,102,x-28,17]);
          star("#76869b",x+19,-89+i*2,20);
          star("#647084",x-13,-36+i*2,13);
        }
        path("#138dbc",[-764,67,704,-121,736,-29,-764,144]);
        path(red,[-723,117,790,-53,735,2,-723,142]);
        path(ink,[-345,147,448,-12,590,179,-397,176]);
        for(let i=0;i<4;i++)blocks(61+i*42,-68,23,102,"#e6f0fa");
        break;
      case 11:
        c.strokeStyle="#cf1553"; c.lineWidth=9;
        for(let i=-3;i<=2;i++) {
          c.beginPath();
          c.moveTo(i*212,-238); c.bezierCurveTo(253+i*212,-94,-112+i*212,38,127+i*212,176); c.stroke();
          c.beginPath();
          c.moveTo(-768,30+i*110); c.bezierCurveTo(-232,-42+i*110,254,141+i*110,760,16+i*110); c.stroke();
        }
        // A hand-drawn flying pig and speed feathers.
        for(let k=0;k<3;k++)path(white,[51,-27+k*34,263-k*32,-126+k*56,190-k*29,-56+k*48,98,31+k*19]);
        circle(ink,71,13,58);
        path(ink,[2,-60,55,-32,119,-61,105,18,39,13]);
        circle(white,71,13,48);
        for(const x of [46,93])circle(ink,x,2,6);
        circle("#ff579e",69,31,25);
        for(const x of [60,78])circle(ink,x,30,5);
        break;
      case 12:
        path(white,[-200,-224,606,-224,137,181,-483,181]);
        for(let i=0;i<7;i++) {
          const x=573-i*50;
          path(i%2?ink:"#bec8d7",[x,-175,x+45,-175,x-119,177,x-168,177]);
        }
        for(const x of [-710,-413,248])blocks(x,-185,54,361,red,"#ff6436",ink);
        path(red,[-321,136,718,-70,718,12,-321,157]);
        break;
      case 13:
        path("#103fbb",[-327,-198,780,-174,790,153,-669,153]);
        path(white,[-679,120,202,-121,425,-120,-280,152,-709,152]);
        path(red,[-587,125,300,-119,339,-119,-484,154,-684,154]);
        for(let i=0;i<5;i++)star(white,77+74*i,36-i*24,32-i*2);
        path(ink,[-639,144,668,46,688,169,-715,181]);
        blocks(544,-133,28,174,white,red,white);
        break;
      case 14:
        path(blue,[-783,113,40,19,332,-163,757,-153,753,193,-778,207]);
        path(red,[-775,24,25,-24,313,-192,810,-192,781,-165,296,-155,40,3,-772,96]);
        for(let i=0;i<3;i++) {
          const x=50+i*63;
          path(white,[x,111,x+12,110,x+360,-109,x+338,-109]);
        }
        break;
      case 16:
        // Layer chevrons and alternating turquoise blocks over indigo.
        for(let j=-6;j<=5;j++){
          const x=j*139, y=-84-(j%3)*21;
          path(j%2?"#217091":"#125477",[x-105,128,x+19,y,x+69,y-23,x-41,96]);
          path("#08ebce",[x-41,96,x+69,y-23,x+96,y-32,x+36,78]);
          path(white,[x+2,-111,x+32,-140,x+84,-144,x+33,-101]);
        }
        path(ink,[-690,71,476,5,775,40,770,210,-690,202]);
        for(let j=0;j<6;j++)blocks(178+j*33,31,16,95,"#ff6641");
        break;
      case 17:
        path("#ffcb14",[-768,18,768,-68,768,221,-768,221]);
        for(const [i,color] of [ink,"#815135","#ed262d"].entries()) {
          const x=i*76;
          path(color,[-617+x,156,-388+x,-171,-308+x,-171,-536+x,156]);
          path(color,[68+x,161,278+x,-177,359+x,-177,149+x,161]);
        }
        path(white,[-196,-125,95,-125,95,101,-196,101]);
        break;
      case 18:
        for(const [i,color] of ["#163ab2","#2286ed","#27c7ef",ink].entries()){
          const y=62+31*i;
          path(color,[-740,y,126,y-49,484,y-174,768,y-152,768,194,-740,194]);
        }
        path("#ff642a",[-672,159,118,43,692,-134,211,52,-44,120,-743,174]);
        for(let j=0;j<5;j++)star(white,175+j*63,-11-j*15,22-2*j);
        break;
      case 19: {
        // Nissan's blue shoulders and red lower bands frame the white doors.
        const navy="#133d89", vermilion="#e92f25";
        path(navy,[-738,-190,-49,-190,-110,-65,-446,-59,-719,-9]);
        path(vermilion,[-716,-9,-446,-60,-110,-66,-69,17,-443,14,-720,11]);
        path(navy,[137,-185,760,-189,758,-63,198,-61]);
        path(vermilion,[198,-62,759,-65,759,38,274,14,232,-9]);
        path("#19161d44",[164,-149,165,-149,201,156,199,156]);
        path("#19161d44",[-122,-157,-120,-157,-203,153,-205,153]);
        path("#1d223416",[-757,18,759,18,759,23,-757,23]);
        path("#28273122",[-268,131,263,131,263,143,-268,143]);
        c.fillStyle=gold; c.fillRect(-259,-58,151,67);
        c.fillStyle=navy; c.fillRect(-93,31,54,66);
        c.fillStyle=bg; c.fillRect(272,-123,161,47);
        break;
      }
      case 20:
        // The deep side intake tapers to a point underneath the door.
        path(ink,[-520,147,10,94,260,-105,351,-133,280,155,-520,170]);
        path("#384252",[-45,127,252,-77,222,108]);
        path(gold,[-498,123,-45,80,174,-52,-30,93]);
        break;
      case 21:
        // Twin blue sweeps wrap the sill and rise into the rear quarter.
        path("#102870",[-740,160,-80,41,248,80,526,-137,754,-88,754,184,-742,184]);
        path("#155df0",[-740,100,13,0,184,36,477,-144,661,-138,203,85,8,41,-737,119]);
        path("#60dcff",[-689,115,35,32,202,74,550,-100,217,92,27,51]);
        blocks(118,-116,24,69,blue,blue,blue);
        break;
      case 22: {
        // A five-colour ribbon curves around the wheel cutouts.
        const stripe = new Path2D("M-777 -98 H-475 C-220 -98 -270 43 -65 43 H24 C236 43 180 -108 418 -108 H765");
        c.lineWidth=26;
        for(const [i,color] of ["#fff0bb","#ffbd1f","#ff781b","#f1482e","#a8234b"].entries()) {
          c.save(); c.translate(0,-39+i*22);
          c.strokeStyle=color; c.stroke(stripe);
          c.restore();
        }
        break;
      }
      case 23:
        purpleClouds(c);
        break;
      case 24:
        c.fillStyle="#f6c373";
        for(const y of [-110,-101])c.fillRect(-776,y,1552,4);
        c.fillStyle="#530922"; c.fillRect(-776,98,1552,104);
        c.fillStyle="#dfb687"; c.fillRect(-776,98,1552,6);
        break;
      case 15:
        for(const [i,color] of [gold,"#ff8624","#ef2827","#941832",ink].entries()){
          const y=-98+i*55;
          path(color,[-776,y+87,27,y+64,277,y-64,774,y-88,771,180,-766,215]);
        }
        for(let i=0;i<5;i++)blocks(416+i*48,-128,16,84,white);
        break;
    }
    c.scale(side,1);
    if(id===7) {
      star("#a07023",-202*side,14,55);
      star(gold,-202*side,14,44);
      circle(blue,-202*side,13,16);
      title(ink,"POLICE",50*side,15,104,364,-.2);
      title(white,"911",549*side,-82,56,97);
    }
    if(id===8) title(white,"PLAID",133*side,77,32,118);
    if(id===9) title(ink,"V10",-163*side,30,42,115);
    if(id===10||id===11) number(-92*side,9,ink,white,"43");
    if(id===12) title(ink,"43",-30*side,0,178,188,-.23);
    if(id===13||id===14)number(-97*side,7,id===13?gold:white,ink,"199");
    if(id===15) {
      number(-100*side,1,ink,white,"199");
      title(white,"4WD",115*side,79,51,123);
    }
    if(id===16)number(-74*side,5,white,ink,"43");
    if(id===17){
      title(ink,"5",-52*side,-2,162,173,0);
      title(ink,"quattro",-28*side,124,47,260);
    }
    if(id===18)title(white,"BRZ",-75*side,0,87,252,-.32);
    if(id===19) {
      const navy="#133d89", night="#121221";
      rally(night,"23",33*side,4,130,186,0);
      rally(white,"DUNLOP",-411*side,-86,182,30);
      rally(white,"Y.NAKAHARA",-200*side,-99,116,14,0);
      rally(white,"M.KAMIOKA",-200*side,-80,116,14,0);
      rally(night,"CIBIÉ",-183*side,-23,133,46,0);
      rally(navy,"NISMO",-166*side,64,124,54,0);
      rally(white,"PIAA",-66*side,65,43,25,0);
      rally(navy,"THE MAN",352*side,-99,144,36);
      rally(white,"NISSAN",526*side,-96,142,33);
      rally(white,"DUNLOP",610*side,-29,153,38);
    }
    if(id===20) title(ink,"Z06",-146*side,-32,43,137);
    if(id===21) title(ink,"34",-62*side,-42,103,130,-.23);
    if(id>=10 && id!==19 && !spec.classic){
      title(white,"SSK",(-643)*side,-19,32,91);
      title(white,"RACING",(-643)*side,10,17,96);
    }
    c.restore();
  }
  if(id===19) {
    for(const [x,w,color,label] of Object.values(zDecals)) {
      c.fillStyle=color; c.fillRect(x,900,w,124);
      const team=label==="NISMO";
      if(team){
        c.strokeStyle="#d22532"; c.lineWidth=4;
        c.beginPath(); c.ellipse(x+w/2,962,w*.47,55,0,0,Math.PI*2); c.stroke();
      }
      rally(team?"#133d89":"#111423",label,x+w/2,962,w*(team?.77:.88),team?52:91,
        label==="NISSAN"||label==="DUNLOP" ? -.15 : 0);
    }
  } else {
    const badge = id===7 ? white : ink;
    c.fillStyle=badge; c.fillRect(0,904,544,120);
    title(id===7?ink:white,plate,272,965,86,498,0);
    if(spec.van) {
      // Both side signs sample the same strip in reading order.
      c.save(); c.translate(1040,964); c.transform(1,0,-.13,1,0,0);
      c.font='400 121px "Alfa Slab One", sans-serif';
      c.textAlign="center"; c.textBaseline="middle";
      for(const [color,d] of [["#811638",15],["#f44e21",10],["#ffab15",5],["#fff1b4",0]]) {
        c.fillStyle=color;
        c.fillText("Funk Wagon",-d,-6+d,874);
      }
      c.restore();
    }
  }
  const map=new T.CanvasTexture(sheet);
  map.colorSpace=T.SRGBColorSpace;
  map.anisotropy=8;
  return map;
}
