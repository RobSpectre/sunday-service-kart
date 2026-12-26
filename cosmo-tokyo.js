// Tokyo is a compressed nighttime route. Keep distant buildings inexpensive
// with one dark core, a few lit floor bands and a rooftop silhouette.
import { group, box, ball, cyl, luminous } from "./scenery-parts.js";
import { beam } from "./landmark-parts.js";
import { both, ink, slate, snow, gold, lit, tau } from "./cosmo-parts.js";

const night = 0x1c2441, indigo = 0x3a3662, silver = 0xc6c2d2, red = 0xd62238;
const ice = 0x67dfff, rose = 0xff3869, amber = 0xff873a, lemon = 0xffdd74;
const neon = [ice, rose, lemon, 0x9e7afa, amber];

export function cityBlock(a, seed, far) {
  const h = far ? 41 + seed * 23 % 60 : 14 + seed * 7 % 25;
  const w = far ? 28 : 18, d = far ? 23 : 15;
  const tint = neon[seed % neon.length];
  box(a, [ink, night, indigo, slate][seed % 4], 0, h/2 - 3, 0, w, h+6, d);
  box(a, night, w*.16, h, 0, w*.43, 6, d*.68);
  for (let i = 0; i < 7; ++i) {
    const y = 6 + i * (h - 6)/7;
    lit(a, i === 6 ? tint : i % 3 ? 0x4b6796 : 0x8e7690, 0, y, 0, w+.17, .68, d+.15);
  }
  if (far) {
    // Rooms still lit between the floor bands, right through to both faces.
    for (let i = 0; i < 14; i++) {
      const y = 6 + ((i >> 1) + .5) * (h - 6)/7, n = seed * 5 + i * 11, s = i % 2 ? 1 : -1;
      const glow = n % 5 ? [lemon, 0xffb869, 0x8fc6e8][n % 3] : tint;
      lit(a, glow, s*(2.6 + n % 9), y, 0, 2.4 + n % 4 * 1.3, 1.9, d + .1);
      lit(a, glow, 0, y, s*(2.4 + n % 6), w + .1, 1.9, 2.2 + n % 3 * 1.4);
    }
    box(a, slate, 0, h + 6, 0, .25, 11, .25);
    lit(a, rose, 0, h + 11.4, 0, .68, .8, .68);
    return;
  }
  // Street-level shops with a lit fascia, deep awning and projecting blade.
  lit(a, seed % 2 ? 0xffb869 : 0x78cacc, 0, 1.83, -7.55, 15.6, 3.3, .2);
  for (let i = -2; i <= 2; i++) box(a, night, i*3.87, 1.95, -7.8, .23, 4, .28);
  box(a, night, 0, 3.88, -8.38, 17.24, .62, 2.42);
  lit(a, tint, 0, 3.91, -9.63, 17, .36, .12);
  const s = seed % 2 ? 1 : -1;
  box(a, night, s*7.21, 10, -9.11, .41, 10.4, 3.26);
  for (let j = 0; j < 4; ++j) lit(a, j===3 ? snow : tint, s*7.21, 6.43+j*2.34, -9.11, .55, 2, 2.8);
}

// The taper is a stack of square trusses with diagonal braces and light bands.
function tower(a) {
  const profile = [[-4, 18], [16, 12], [31, 8], [49, 5.1], [70, 3.5], [94, 1.6]];
  for (let i = 0; i < profile.length-1; i++) {
    const [y,w] = profile[i], [v,r] = profile[i+1];
    const color = i % 2 ? snow : amber;
    for (let side = 0; side < 4; ++side) {
      const frame = group(a);
      frame.rotation.y = side * tau/4;
      luminous(beam(frame, color, -w,y,w, -r,v,r, 1.22));
      lit(frame, color, 0,v,r, 2*r,.73,.73);
      for (const s of both) luminous(beam(frame, color, s*w,y,w, -s*r,v,r, .41));
    }
  }
  for (const [y,w] of [[36,19], [75,9]]) {
    box(a, night, 0,y,0, w,6,w);
    for (const s of both) lit(a, lemon, 0,y+2.1*s,0, w+.34,.78,w+.34);
  }
  for (let j = 0; j < 6; j++) luminous(cyl(a, j % 2 ? snow : rose, 0,97+5*j,0, 1.23-j*.16,5));
  luminous(ball(a, red, 0,125,0, .88));
}

// Rounded stepped observation decks with cobalt glass and a slim antenna.
function skytree(a) {
  cyl(a, 0x7786b1, 0,69,0, 8,146,"y",2);
  for (let j = 0; j < 10; j++) {
    const x = Math.sin(tau*j/10), z = Math.cos(tau*j/10);
    luminous(beam(a, j%2 ? ice : silver, x*9,-3,z*9, x*2,142,z*2, .54));
  }
  for (const [y,r] of [[81,14],[112,9]]) {
    cyl(a, night, 0,y,0, .61*r,12,"y",r);
    for (let j = 0; j <= 4; j++) luminous(cyl(a, j === 4 ? snow : ice, 0,y-6+j*3,0, r*(.63+.097*j),.55));
  }
  cyl(a, silver, 0,157,0, 1.44,38,"y",.43);
  luminous(ball(a, rose, 0,176,0, .9));
}

function stadium(a, dome) {
  a.scale.set(1.42,1,1);
  cyl(a, slate, 0,5,0, 22,15);
  for (let i = 0; i < 4; i++) {
    const r = 21 + .34*i;
    cyl(a, dome ? silver : 0xba7551, 0,3+i*3,0, r,2.2);
    luminous(cyl(a, dome ? ice : lemon, 0,4.1+i*3,0, r,.24));
  }
  if (dome) ball(a, snow, 0,13,0, 22,12,22);
  for (let n = 0; n < 24; ++n) {
    const rib = group(a);
    rib.rotation.y = n*tau/24;
    box(rib, night, 0,6,22, .47,13,.59);
    if (dome) beam(rib, silver, 0,13,22, 0,26,0, .39);
    else lit(rib, snow, 0,14,20, 5,.27,3);
  }
}

function gateway(a, sign, temple) {
  for (const side of both) {
    const x = side*10;
    cyl(a, temple ? red : slate, x,6,0, 1.28,15);
    cyl(a, night, x,.66,0, 1.64,2.2);
    if (!temple) lit(a, rose, x,6,-1.31, 1.22,11,.3);
  }
  box(a, red, 0,12,0, 27,3.5,4);
  if (!temple) {
    lit(a, rose, 0,14,0, 28,.79,5);
    sign(a,"KABUKICHO",0,12,-2.07,21,3.3,"#ab163e");
    for (let j=-9;j<=9;j++) luminous(ball(a, lemon, j*1.38,10.2,-2, .31));
    return;
  }
  for (let j = 0; j < 6; ++j) {
    box(a, j%2 ? slate : night, 0,14+j*.8,0, 34-j*2.68,1,10-j);
    for (const s of both)
      beam(a, slate, s*(17-j*1.34),14+j*.8,0, s*(20-j*1.34),15.6+j*.8,0, 1.23);
  }
  luminous(ball(a, 0xff4929, 0,6.8,-1.1, 3.04,3.91,3.04));
  for (const s of both) cyl(a, night, 0,6.8+s*3.14,-1.1, 2,.78);
  for (let j=-3; j<=3; j++) cyl(a, red, 0,6.8+j*.64,-1.1, 3.08*Math.sqrt(1-(j*.17)**2), .08);
}

function lights(a, label, sign, color, floors) {
  const h = floors*4;
  box(a, night, 0,h*.5-3,0, 35,h+6,22);
  for (let j=1;j<floors;j++) lit(a, j%2 ? ice : 0x7c79de, 0,j*4,0, 35.4,.87,22.3);
  box(a, slate, 0,h*.59,-11.5, 31,15,2);
  sign(a,label,0,h*.59,-12.61,30,12,color);
  for (const s of both) {
    lit(a, rose, 0,h*.59+s*6.3,-12.61, 30,.47,.34);
    lit(a, lemon, s*16.4,h*.5,-11.4, .53,h,.55);
  }
}

export function tokyo({ mark, facade, sign, world, route }) {
  const scramble = mark("Scramble Crossing");
  const crossing = group(world);
  const {pos, yaw} = route.frame(scramble.d);
  crossing.position.copy(pos);
  crossing.rotation.y = yaw;
  for (const s of both) {
    const leg = group(crossing);
    leg.rotation.y = s*.68;
    for (let j = -7; j <= 7; j++) box(leg, snow, 0,.046+.004*s,j*1.46, 5,.024,.79);
  }
  lights(facade(scramble.name, 31), "SHIBUYA", sign, "#d12159", 13);
  lights(facade("Harajuku", 33), "HARAJUKU", sign, "#6b3bcc", 7);
  stadium(facade("National Stadium", 44), false);
  const hall = facade("Tokyo City Hall", 43);
  box(hall, slate, 0,26,0, 46,62,23);
  for (const s of both) {
    const wing = group(hall, s*13,0,0);
    box(wing, slate, 0,45,0, 17,96,23);
    box(wing, silver, 0,95,0, 13,7,17);
    for (let j = 0; j < 19; j++) lit(wing, j%3 ? ice : snow, 0,5+j*4.76,0, 17.2,.59,23.21);
    for (const x of [-7,-3,3,7]) box(wing, ink, x,46,-11.7, .6,96,.65);
  }
  gateway(facade("Kabukicho Gate", 27), sign, false);
  stadium(facade("Tokyo Dome", 43), true);
  lights(facade("Electric Town", 34), "AKIBA", sign, "#1454cf", 10);
  gateway(facade("Thunder Gate", 29), sign, true);
  skytree(facade("Skytree", 37));

  const port = facade("Port of Tokyo", 42);
  for (const s of both) {
    const crane = group(port, s*32,0,0);
    for (const x of both) for (const z of both)
      beam(crane, red, x*7,-4,z*7, x*5,19,z*4, 1.34);
    box(crane, red, 0,19,0, 19,3,13);
    beam(crane, red, 0,20,0, 0,44,5, 2.7);
    beam(crane, silver, 0,44,5, 0,27,-19, .35);
    lit(crane, amber, 0,26,-6, 3,2,36);
    for (const x of both) box(crane, ink, x*2,18,-15, .16,16,.16);
    box(crane, s>0 ? rose : ice, 0,9,-15, 10,4,4);
  }
  const market = facade("Big Sight", 43);
  for (const x of both) for (const z of both) {
    box(market, slate, x*13,8,z*12, 8,22,8);
    for (let j=0; j<8; j++) {
      const size=8+j*2;
      box(market, j%2 ? 0x96604a : 0xbb8967, x*13,18+j*1.55,z*12, size,1.67,size);
    }
    lit(market, lemon, x*13,29.85,z*12, 22.2,.47,22.2);
  }
  const tv = facade("Fuji Sphere", 44);
  for (const s of both) box(tv, silver, s*19,20,0, 11,47,14);
  for (const y of [9,17,24,41]) box(tv, slate, 0,y,0, 41,3,12);
  ball(tv, silver, 0,31,-6, 10);
  luminous(cyl(tv, ice, 0,31,-6, 10.1,.44));
  tower(facade("Tokyo Tower", 42));
  lights(facade("Ebisu Garden", 33), "EBISU", sign, "#25457d", 10);

  // Mark turn-in points on the outside shoulder. Two lamp bars form each
  // chevron, so the arrows remain visible even with textures turned down.
  for (const [index, st] of route.streets.entries()) {
    if (!index || [2,12].includes(index)) continue;
    const s = st.sign === "RIGHT" ? -1 : 1;
    for (let j = -1; j <= 1; j++) {
      const p = route.frame(st.start - 32 + j*6, s*10.25);
      const board = group(world);
      board.position.copy(p.pos);
      board.rotation.y = p.yaw - s*.52;
      box(board, night, 0,2.6,0, 4.2,3.3,.27);
      for (const dy of both) luminous(beam(board, gold, -s*1.22,2.6+dy*1.18,-.23, s*1.22,2.6,-.23,.46));
    }
  }
}
