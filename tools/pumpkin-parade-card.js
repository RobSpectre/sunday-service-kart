// A miniature Kansas main street, lit for the costume parade. The king,
// cottages, riders and lanterns are built from the race's actual models.
import * as T from "three";
import { Reflector } from "three/examples/jsm/objects/Reflector.js";
import { candyCottage, pumpkinKing, pumpkinBalloon, pumpkin } from "../pumpkin-parade.js";
import { sunflower, tractor, wagon, cart, farBarn } from "../pumpkin-park.js";
import { put } from "../trackside.js";
import { group, box, ball, cyl, luminous, batch } from "../scenery-parts.js";
import { spectators } from "../scenery.js";
import { beam } from "../landmark-parts.js";

const tau = 2*Math.PI, V = T.Vector3;
const cream = 0xfff1bc, honey = 0xffb727, orange = 0xff741e, lemon = 0xfff28b;
const teal = 0x0ccdac, lilac = 0xb964ff, berry = 0xf42d78, indigo = 0x31234b;
const bulbs = [0xffea8c, 0xff8d40, 0xffeb8f, 0xff5895, 0xffee93, 0x74fbe4];
const gauss = x => Math.exp(-x*x);
const middle = d => 4.5 + 1.35*Math.cos(.12*d) - 10.6*gauss((d-44)/17) + 5.8*gauss((d-90)/20);

function canvas(w, h) {
  const c = document.createElement("canvas");
  c.width = w;
  c.height = h;
  return c;
}

function glow(ctx, x, y, r, color, strength) {
  const g = ctx.createRadialGradient(x, y, 0, x, y, r);
  g.addColorStop(0, color);
  g.addColorStop(.34, color+"70");
  g.addColorStop(1, color+"00");
  ctx.fillStyle = g;
  ctx.globalAlpha = strength;
  ctx.fillRect(x-r, y-r, r*2, r*2);
  ctx.globalAlpha = 1;
}

function sparkle(ctx, x, y, radius) {
  ctx.save();
  ctx.translate(x, y);
  ctx.rotate(.15);
  ctx.scale(radius*.76, radius);
  ctx.beginPath();
  ctx.moveTo(1,0);
  for (let i = 0; i < 4; ++i) {
    ctx.quadraticCurveTo(0,0,0,1);
    ctx.rotate(Math.PI/2);
  }
  ctx.fillStyle = "#ffffd6";
  ctx.fill();
  ctx.restore();
}

function moonrise() {
  const sky = canvas(1920, 1080), ctx = sky.getContext("2d");
  ctx.scale(2, 2);
  const wash = ctx.createLinearGradient(0, 0, 0, 352);
  wash.addColorStop(0, "#260e62");
  wash.addColorStop(.32, "#5131a6");
  wash.addColorStop(.62, "#be55a2");
  wash.addColorStop(.89, "#ff8f67");
  wash.addColorStop(1, "#ffd398");
  ctx.fillStyle = wash;
  ctx.fillRect(0, 0, 960, 540);

  // Stipple the sky deterministically so the card can be rebuilt exactly.
  let seed = 3721;
  const rnd = () => (seed = (Math.imul(1664525, seed) + 1013904223) >>> 0) / 4294967296;
  for (let i = 0; i < 220; ++i) {
    const x = rnd()*960, y = rnd()*232;
    const r = .41 + rnd()**3 * 1.14;
    ctx.fillStyle = i % 3 ? "#ffde97b2" : "#e9d3ff";
    ctx.beginPath();
    ctx.arc(x, y, r, 0, tau);
    ctx.fill();
    if (i % 14 === 0) {
      glow(ctx,x,y,14,"#ffb975",.33);
      sparkle(ctx,x,y,4.3);
    }
  }
  const x = 267, y = 111, radius = 43;
  glow(ctx, x, y, 177, "#ffac4d", .68);
  glow(ctx, x, y, 95, "#ffd658", .6);
  const glowMoon = ctx.createLinearGradient(0,y-radius,0,y+radius);
  glowMoon.addColorStop(0, "#ffffdf");
  glowMoon.addColorStop(1, "#ffce80");
  ctx.fillStyle = glowMoon;
  ctx.beginPath();
  ctx.arc(x, y, radius, 0, tau);
  ctx.fill();
  for (const [u,v,r] of [[-19,-11,12],[-25,8,7],[-8,-21,6],[18,12,11],[7,25,5]]) {
    ctx.fillStyle = "#ffb94c55";
    ctx.beginPath();
    ctx.arc(x+u, y+v, r, 0, tau);
    ctx.fill();
  }

  // Staggered banks of candy-coloured cloud over the distant town.
  for (let i = 0; i < 13; ++i) {
    const x = 97*i - 56, y = 189 + rnd()*92;
    for (let j = 0; j < 9; ++j) {
      const width = 19 + 32*rnd(), h = width * (.25 + .26*rnd());
      ctx.fillStyle = "#ffad986b";
      ctx.beginPath();
      ctx.ellipse(x + 18*j, y + 10*rnd(), width, h, 0, 0, tau);
      ctx.fill();
    }
  }
  for (let i = 0; i < 67; ++i) {
    const x = i*15, y = 311 - 22*Math.sin(i*.18) - 17*rnd();
    ctx.fillStyle = "#82417e";
    ctx.fillRect(x,y,16,88);
    ctx.beginPath();
    ctx.moveTo(x-2,y);
    ctx.lineTo(x+8,y-8);
    ctx.lineTo(x+18,y);
    ctx.fill();
    for (let j = 0; j < 3; ++j) {
      ctx.fillStyle = rnd() < .7 ? "#ffc988" : "#ff8c6a";
      ctx.fillRect(x+2+j*4.3, y+6, 2, 5);
    }
  }
  const texture = new T.CanvasTexture(sky);
  texture.colorSpace = T.SRGBColorSpace;
  return texture;
}

// A rough reflective finish catches lanterns and warm windows in the
// road. Break up the reflections vertically instead of a mirror finish.
function pavement(scene) {
  const road = new Reflector(new T.PlaneGeometry(165,156), {
    color: 0x463861, textureWidth: 960, textureHeight: 540, multisample: 0,
    shader: {
      ...Reflector.ReflectorShader,
      fragmentShader: `
        uniform sampler2D tDiffuse;
        uniform vec3 color;
        varying vec4 vUv;
        float grain(vec2 at) {
          vec3 q = fract(vec3(at.xyx) * .1031);
          q += dot(q, q.yzx + 33.33);
          return fract((q.x + q.y) * q.z);
        }
        void main() {
          vec2 uv = vUv.xy / vUv.w;
          float g = grain(floor(gl_FragCoord.xy * vec2(.22,.69)));
          float h = grain(gl_FragCoord.xy);
          vec2 shift = vec2(.009*(h-.5),.068*(g-.5));
          vec3 lights = texture2D(tDiffuse, uv + shift).rgb;
          lights += texture2D(tDiffuse, uv + .51*shift).rgb;
          lights += texture2D(tDiffuse, uv - .74*shift).rgb;
          lights += texture2D(tDiffuse, uv + .28*shift + vec2(0.,.008)).rgb;
          lights += texture2D(tDiffuse, uv - .32*shift - vec2(0.,.008)).rgb;
          vec3 asphalt = color * (.31 + .17*g + .29*h);
          float sheen = smoothstep(.02,.36,uv.y);
          gl_FragColor = vec4(asphalt + lights * (.024+.032*sheen+.012*g), 1.);
          #include <colorspace_fragment>
        }`,
    },
  });
  road.rotation.x = -Math.PI/2;
  road.position.z = -74;
  scene.add(road);
  return road;
}

function street(world) {
  const stand = (d, lane) => {
    const o = group(world, middle(d) + lane, 0, -d);
    o.rotation.y = -Math.atan(middle(d+.5)-middle(d-.5));
    return o;
  };
  for (const side of [-1, 1]) {
    for (let d = 4; d < 110; ++d) {
      const span = Math.hypot(middle(d+.5)-middle(d-.5),1);
      // Link the horizontal sidewalk strips without tilting the lanterns.
      box(world, 0x8e427d, middle(d)+side*28, .004, -d, 40.44, .28, 1.025);
      const lip = stand(d, side*7.77);
      box(lip, d % 4 < 2 ? cream : orange, 0, .086, 0, .78, .24, 1.07*span);
      box(lip, 0x432258, side*.447, .117, 0, .119, .115, 1.07*span);
      box(stand(d, side*7.04), cream, 0, .006, 0, .156, .012, 1.08*span);
      if (d % 5 === 0) {
        const reflector = stand(d, side*7.56);
        luminous(box(reflector, lemon, 0, .217, 0, .095, .042, .32));
      }
    }
    for (let d = 11; d < 80; d += 2) {
      const x = middle(d)+side*9.53;
      const end = middle(d+2)+side*9.53;
      cyl(world, indigo, x, .882, -d, .105, 1.54);
      cyl(world, orange, x, 1.46, -d, .163, .13);
      luminous(ball(world, 0xffbe48, x, 1.72, -d, .169));
      for (const h of [.56, 1.27])
        beam(world, 0x56206c, x,h,-d, end,h,-d-2,.114);
      for (let j = 0; j < 4; ++j) {
        const h = 1.07 - .148*Math.sin(j*Math.PI/4);
        luminous(ball(world, bulbs[(d+j)%6], x+(end-x)*j/4-side*.04,h,-d-j*.5,.077));
      }
    }
    for (const d of [17,28,46,68]) {
      const crowd = stand(d, side*10.84);
      crowd.position.y = .16;
      crowd.rotation.y = side > 0 ? Math.PI-.3 : -.2;
      spectators(crowd,d);
    }
  }
  for (let i = 0; i < 17; ++i)
    box(stand(5+i*5.8, 0), 0xffd996, 0, .009, 0, .184, .017, 2.85);
}

function bouquet(parent, x, y, z, size) {
  const cluster = group(parent, x, y, z);
  cluster.scale.setScalar(size);
  for (const [u,v,w,c] of [[-.71,3.41,.03,berry],[.64,3.64,.19,teal],
    [.02,4.72,-.26,honey],[-.08,2.98,.76,lilac]]) {
    beam(cluster, 0xffcda1, 0,0,0,u,v,w,.029);
    const balloon = group(cluster,u,v,w);
    balloon.rotation.z = -.39*u;
    ball(balloon,c,0,0,0,.752,.902,.752);
    cyl(balloon,c,0,-.924,0,.159,.219,"y",.022);
    luminous(ball(balloon,0xfff3b8,-.231,.369,.643,.083,.141,.039)).rotation.set(-.36,-.21,-.56);
    luminous(ball(balloon,0xfff3b8,-.392,.159,.634,.054));
  }
}

function flowers(parent, x, y, z, size) {
  const plant = group(parent, x, y, z);
  plant.scale.setScalar(size);
  for (let j = 0; j < 12; ++j) {
    const stem = group(plant, .56*Math.cos(j*2.4), 0, .61*Math.sin(j*2.4));
    stem.rotation.z = -.59*Math.cos(j*2.4);
    ball(stem, 0x03875d, 0,.36,0,.18,.449,.18);
    if (j%4===0) continue;
    const flower = group(stem, 0,.63+.32*Math.sin(j*3.7),0);
    const hue = [cream,berry,honey,orange][(j*3)%4];
    for (let n=0; n<6; ++n) {
      const petal = group(flower);
      petal.rotation.z = tau*n/6;
      ball(petal,hue,0,.157,0,.108,.165,.089);
    }
    luminous(ball(flower, lemon, 0,0,.065,.124));
  }
}

function garland(parent, emit, x, y, z, width, depth, size, count) {
  const pos = t => [x+(t-.5)*width, y + depth*(2*t-1)**2, z];
  for (let i = 0; i < count; ++i) {
    const p = pos(i/count), q = pos((i+1)/count);
    beam(parent, indigo, ...p, ...q, .059*size);
    const [u,v,w] = pos((i+.5)/count);
    const c = bulbs[i % bulbs.length];
    cyl(parent, indigo, u,v-.117*size,w,.072*size,.242*size);
    luminous(ball(parent,c,u,v-.307*size,w,.156*size,.21*size,.156*size));
    emit.push([new V(u,v-.307*size,w), size, c]);
  }
}

function props(world) {
  function add(object,x,y,z,scale,yaw) {
    world.add(object);
    object.position.set(x,y,z);
    object.rotation.y = Math.PI + yaw;
    object.scale.multiplyScalar(scale);
  }
  const king = pumpkinKing();
  add(king, 18,.191,-46,1,-.29);
  king.rotation.x = .071;
  add(candyCottage(), -24,.164,-36,1.1,.74);
  add(candyCottage(0x406cb2), -23,.164,-61,.95,.57);
  add(candyCottage(0xb23564), -11,.164,-86,.86,.35);
  add(candyCottage(0x4d3697), 24,.164,-82,1.1,-.48);
  add(pumpkinBalloon(), -11.4,17,-71,.66,.22);
  for (const side of [-1,1]) {
    for (const d of side < 0 ? [8,16,23,33,45,58] : [14,20,25,35,44,57]) {
      const radius = d === 8 ? 1.08 : .59 + .21*Math.sin(d);
      add(pumpkin(radius,true,d>8), middle(d)+side*8.68, .191,-d,1,-side*.42);
    }
  }
  // Farm kits from the verges of the parade route.
  for (const [kit, x, z, size, yaw] of [
    [sunflower(), -13.6, -24, 1.3, .5], [sunflower(), 22.5, -30, 1.35, -.6],
    [cart(), -14.2, -47, 1.15, 1.1], [wagon(), 5.5, -76, 1.15, 1.2], [tractor(), 12.4, -71, 1.2, .5],
    [farBarn(), 2, -112, 1, 0],
  ]) put(group(world, x, .16, z), kit, 0, 0, 0, size, Math.PI + yaw);
  bouquet(world, 13.14,2.1,-16.2,1.29);
  bouquet(world, -9.16,2.42,-13.4,.86);
  flowers(world, -5.3,.16,-7.6,1.22);
  flowers(world, -3.41,.16,-7,.66);
  flowers(world, 11.3,.16,-17.7,1.1);
}

function finish(ctx, camera, lamps) {
  // A small highlight pass lets the windows spill warm light over the
  // gingerbread trim. Leave the shaded faces and road markings crisp.
  const light = canvas(960,540);
  const threshold = light.getContext("2d");
  threshold.filter = "brightness(.565) contrast(800%)";
  threshold.drawImage(ctx.canvas,0,0);
  ctx.globalCompositeOperation = "screen";
  for (const [blur, amount] of [[6,.29],[18,.19]]) {
    ctx.filter = "blur("+blur+"px)";
    ctx.globalAlpha = amount;
    ctx.drawImage(light,0,0);
  }
  ctx.globalAlpha = 1;
  ctx.filter = "none";
  for (const [position,size,tint] of lamps) {
    const p = position.clone().project(camera);
    const x = (1+p.x)*480, y = (1-p.y)*270;
    const r = 550*size / -position.z;
    glow(ctx, x, y, r, "#"+tint.toString(16).padStart(6,"0"), .57);
    glow(ctx, x, y, r*.325, "#ffffb8", .86);
  }
  for (const [x,y,r] of [[112,197,6],[161,107,9],[208,234,5],[316,214,8],
    [378,128,7],[454,163,5],[476,218,5],[524,134,10],[628,328,6],
    [675,67,7],[716,56,13],[764,71,8],[832,112,7],[909,139,8],[207,436,6]]) {
    glow(ctx, x, y, 2.1*r, "#ffa414", .43);
    sparkle(ctx, x, y, r);
  }
  const shade = ctx.createRadialGradient(510, 250, 285, 510, 250, 583);
  shade.addColorStop(0, "#23134000");
  shade.addColorStop(1, "#1c0b504c");
  ctx.globalCompositeOperation = "source-over";
  ctx.fillStyle = shade;
  ctx.fillRect(0, 0, 960, 540);
}

export function pumpkinCard() {
  const scene = new T.Scene();
  const camera = new T.PerspectiveCamera(53, 16/9, .1, 260);
  camera.position.set(0, 2.3, 0);
  camera.lookAt(0, 7, -33);
  scene.background = moonrise();
  scene.fog = new T.Fog(0xfa7c93, 48, 147);
  const key = new T.DirectionalLight(0xffb775, 2.38);
  key.position.set(-28, 50, 18);
  key.target.position.set(0, 4, -31);
  key.castShadow = true;
  key.shadow.mapSize.set(2048,2048);
  Object.assign(key.shadow.camera, { left:-42, right:42, top:44, bottom:-44, near:1, far:135 });
  key.shadow.camera.updateProjectionMatrix();
  key.shadow.normalBias = .04;
  key.shadow.bias = -.00025;
  const rim = new T.DirectionalLight(0xff7422, 2.87);
  rim.position.set(-27, 20, -36);
  scene.add(new T.HemisphereLight(0xffc6ed, 0x8054dc, 1.49), key, key.target, rim);
  const lamps = [];
  const world = group(scene);
  props(world);
  street(world);
  garland(world, lamps,-3, 10.46,-13.9, 36, 5.34, .94, 34);
  garland(world, lamps, -3, 9,-49, 22, 2.4, .87, 17);
  batch(world, () => null);
  for (const mesh of world.children) {
    if (mesh.material?.isMeshLambertMaterial) {
      // The painted smiles and trim use thin box strips slightly above
      // the surface. Only the rounded bodies should cast contact shadows.
      mesh.castShadow = mesh.geometry.type !== "BoxGeometry";
      mesh.receiveShadow = true;
      mesh.material = new T.MeshStandardMaterial({
        vertexColors: !!mesh.geometry.attributes.color, roughness: .49,
      });
    }
  }
  const road = pavement(scene);
  const renderer = new T.WebGLRenderer({ antialias: true });
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = T.PCFSoftShadowMap;
  renderer.setSize(1920, 1080, false);
  renderer.render(scene, camera);
  const card = canvas(960,540), ctx = card.getContext("2d");
  ctx.imageSmoothingQuality = "high";
  ctx.drawImage(renderer.domElement, 0, 0, 960, 540);
  finish(ctx, camera, lamps);
  road.dispose();
  renderer.dispose();
  return card.toDataURL("image/png").split(",")[1];
}
