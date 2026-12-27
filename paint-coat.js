import * as T from "three";
import { colors } from "./models.js";
import { paintDrips } from "./paint-drips.js";

// Wet paint on the karts and drivers. A hit leaves a stain in the simulation,
// and everything here is drawn from those stains on the race clock.
export const coatLayers = 4;
const { clamp } = T.MathUtils;
export const coatLife = amount => 11.6 + 2.4 * amount;
const spent = (layer, time) => clamp((time - layer.at) / layer.life, 0, 1);

// SimCoat.Dose. One light bead leaves a splat, a rocket nearly fills a kart.
export const coatDose = weight => Math.min(.8, .18 + .0065 * weight);

export function dryCoat(coat, time) {
  for (let i = coat.length - 1; i >= 0; i--)
    if (time >= coat[i].at + coat[i].life) coat.splice(i, 1);
  return coat.length;
}

// Oldest first, so the latest colour lands on top. Paint from one shooter
// builds up where it lands; a fifth splat goes over the oldest colour.
export function addCoat(coat, { paint, dose, x, y, z }, time) {
  dryCoat(coat, time);
  const same = coat.filter(l => l.paint === paint);
  let layer = same.find(l => l.x * x + l.y * y + l.z * z > .4);
  if (!layer && (coat.length < coatLayers || !same.length)) {
    if (coat.length === coatLayers) coat.shift();
    layer = { paint, amount: 0, x, y, z, at: time, life: 0 };
  } else {
    layer ??= same.at(-1);
    layer.amount *= 1 - spent(layer, time);
    coat.splice(coat.indexOf(layer), 1);
    const w = dose / (dose + layer.amount);
    const point = new T.Vector3(layer.x, layer.y, layer.z).lerp(new T.Vector3(x, y, z), w);
    // Opposite sides meet halfway round, never inside the kart.
    if (point.lengthSq() < .04) point.set(x, y, z);
    point.normalize();
    Object.assign(layer, { x: point.x, y: point.y, z: point.z });
  }
  layer.amount = 1 - (1 - layer.amount) * (1 - dose);
  layer.life = coatLife(layer.amount);
  layer.at = time;
  coat.push(layer);
  return layer;
}

// How much paint is still on, for drips and spots.
export function coatAmount(coat, time) {
  let dry = 1;
  for (const l of coat) dry *= 1 - l.amount * (1 - spent(l, time));
  return 1 - dry;
}

const declarations = `
uniform vec4 coatSpot[${coatLayers}], coatPaint[${coatLayers}], coatAge[${coatLayers}];
uniform float coatTime, coatEase;
uniform vec4 coatBody;
varying vec3 coatAt;
float coatHash(vec3 p) {
  p = fract(p * .3183099 + vec3(.71, .113, .419));
  p *= 17.;
  return fract(p.x * p.y * p.z * (p.x + p.y + p.z));
}
float coatNoise(vec3 x) {
  vec3 i = floor(x), f = fract(x);
  f = f * f * (3. - 2. * f);
  vec2 e = vec2(0., 1.);
  return mix(mix(mix(coatHash(i), coatHash(i + e.yxx), f.x), mix(coatHash(i + e.xyx), coatHash(i + e.yyx), f.x), f.y),
    mix(mix(coatHash(i + e.xxy), coatHash(i + e.yxy), f.x), mix(coatHash(i + e.xyy), coatHash(i + e.yyy), f.x), f.y), f.z);
}
// Colour and coverage of the wet paint here, with its thickness in height.
vec4 wetCoat(out float height) {
  vec3 p = coatAt;
  float broad = coatNoise(p * 2.3 + 4.);
  float fine = coatNoise(p * 7.1);
  float column = smoothstep(.15, .85, coatNoise(vec3(p.x * 5.3, 2.7, p.z * 5.3)));
  // One runnel per cell of the plan view: a finger with a rounded tip on
  // the way down, and the thinner trail it leaves above.
  vec2 cell = floor(p.xz * 4.4);
  vec2 pick = vec2(coatHash(vec3(cell, 1.3)), coatHash(vec3(cell, 5.9)));
  float gap = length(fract(p.xz * 4.4) - .5 - .38 * (pick - .5)) / 4.4;
  float finger = smoothstep(.095, .025, gap) * (.25 + pick.x);
  float trail = smoothstep(.05, .0, gap) * (.2 + pick.y);
  float wary = coatBody.z * smoothstep(coatBody.w - .12, coatBody.w + .12, p.z);
  float level = pow(max(0., (p.y - coatBody.x) / coatBody.y), coatEase);
  // Slow streaks through the coat, and beads sliding down the runnels.
  float flow = coatNoise(vec3(p.x * 8., p.y * 1.9 + coatTime * .4, p.z * 8.));
  float bead = fract(p.y * .9 + coatTime * .33 + pick.y * 3.);
  bead = smoothstep(0., .14, bead) * (1. - bead) * (1. - bead);
  vec4 wet = vec4(0.);
  height = 0.;
  for (int i = 0; i < ${coatLayers}; i++) {
    float reach = coatSpot[i].w, age = coatTime - coatAge[i].x;
    if (reach <= 0. || age < 0.) continue;
    float spent = clamp(age / coatAge[i].y, 0., 1.);
    float lobe = coatAge[i].z > .5 ? 1. - broad : broad;
    // Runs lengthen under their own weight, one column faster than the next.
    vec3 q = p - coatSpot[i].xyz;
    float sag = coatBody.y * (.04 + .3 * column + .95 * finger) * (1. - exp(-.3 * age));
    if (q.y < 0.) q.y = min(0., q.y + sag);
    float d = length(q) - reach * smoothstep(-.03, .16, age);
    float h = -d + (lobe - .5) * (.3 + .26 * reach) + (fine - .5) * .17;
    // Loose flecks outside the splat, and gaps for the colour below it.
    h = max(h, min((fine - .7) * 1.4, .55 * reach + .3 - d));
    h = min(h, (1. - lobe) * .8 + (fine - .5) * .14 + coatPaint[i].w + .5 * max(0., -d / reach));
    // The coat lets go from the top. Heavy columns hang on the longest.
    float front = 1.27 - 1.43 * pow(spent, 1.4) + ((column - .5) * .3 + trail * .5) * min(1., 3. - 3. * spent) + (lobe - .5) * .2;
    h = min(h, (front - level) * coatBody.y * .7);
    // Tyres and faces only ever catch a few spots.
    h = min(h, (fine - .66) * .7 + (lobe - .5) * .5 + 1.2 * (1. - wary));
    float edge = clamp(fwidth(h), .008, .2);
    float cover = smoothstep(0., edge, h);
    float thick = 1. - pow(1. - clamp(h / .15, 0., 1.), 2.);
    vec3 tint = coatPaint[i].rgb * mix(.6, 1., smoothstep(.0, .055, h)) * (.87 + .24 * flow);
    wet = vec4(mix(wet.rgb, tint, cover), max(wet.a, cover));
    height = mix(height, height * .4 + thick, smoothstep(0., .07, h));
  }
  height += wet.a * (.42 * flow + .9 * finger * bead);
  return wet;
}
`;

// The painted face stays readable. Everything that isn't kart material (map,
// glow, metal) disappears under the paint.
function wetMaterial(source, uniforms) {
  // Number plates and badges are unlit. Paint over them needs a surface.
  const { map, color, transparent, alphaTest, side, vertexColors, polygonOffset, polygonOffsetFactor } = source;
  const material = source.isMeshStandardMaterial ? source.clone() : new T.MeshStandardMaterial({
    map, color, transparent, alphaTest, side, vertexColors, polygonOffset, polygonOffsetFactor,
    emissive: color, emissiveMap: map, emissiveIntensity: .45, roughness: .8,
  });
  material.onBeforeCompile = shader => {
    Object.assign(shader.uniforms, uniforms);
    shader.vertexShader = "varying vec3 coatAt;\nuniform vec3 coatRest;\n" + shader.vertexShader
      .replace("#include <begin_vertex>", "#include <begin_vertex>\n  coatAt = position + coatRest;");
    shader.fragmentShader = shader.fragmentShader
      .replace("void main() {", declarations + "void main() {")
      .replace("#include <color_fragment>", `#include <color_fragment>
  float wetHeight;
  vec4 wet = wetCoat(wetHeight);
  diffuseColor = vec4(mix(diffuseColor.rgb, wet.rgb, wet.a), max(diffuseColor.a, wet.a));`)
      .replace("#include <roughnessmap_fragment>", `#include <roughnessmap_fragment>
  roughnessFactor = mix(roughnessFactor, .16, wet.a);`)
      .replace("#include <metalnessmap_fragment>", `#include <metalnessmap_fragment>
  metalnessFactor *= 1. - wet.a;`)
      .replace("#include <normal_fragment_maps>", `#include <normal_fragment_maps>
  {
    vec3 across = -dFdx(vViewPosition), up = -dFdy(vViewPosition);
    vec3 r1 = cross(up, normal), r2 = cross(normal, across);
    float area = dot(across, r1) * faceDirection;
    vec3 slope = sign(area) * (dFdx(wetHeight) * r1 + dFdy(wetHeight) * r2) * .085;
    vec3 bent = normalize(abs(area) * normal - slope);
    normal = normalize(mix(normal, bent, .85 * wet.a));
  }`)
      .replace("#include <emissivemap_fragment>", `#include <emissivemap_fragment>
  totalEmissiveRadiance = mix(totalEmissiveRadiance, wet.rgb * .23, wet.a);`)
      .replace("#include <opaque_fragment>", `
  {
    // A wet clearcoat, whatever the light rig of the course.
    vec3 eye = normalize(vViewPosition);
    vec3 sky = reflect(-eye, normal);
    float gleam = pow(max(0., dot(sky, normalize(vec3(-.35, .85, .4)))), 24.);
    float rim = pow(1. - max(0., dot(eye, normal)), 3.);
    outgoingLight += wet.a * (gleam * .55 + rim * .22);
  }
#include <opaque_fragment>`);
  };
  material.customProgramCacheKey = () => "paint-coat";
  return material;
}

const color = new T.Color(), point = new T.Vector3();

// Body frame: centre and half extents of the splat positions, and the
// distance that covers everything from the far bumper.
const shell = { centre: new T.Vector3(0, .82, 0), size: new T.Vector3(.95, .62, 1.55), reach: 3.7, ease: 1 };
const plane = { centre: new T.Vector3(0, 1.9, -.5), size: new T.Vector3(1.5, .9, 2.4), reach: 4.6, ease: 1 };
const suit = { centre: new T.Vector3(0, .35, 0), size: new T.Vector3(.5, .75, .42), reach: 2.7, ease: 1.7 };

function body(form, parts, light) {
  const coat = [], meshes = [];
  const time = { value: 0 };
  const spots = Array.from({ length: coatLayers }, () => new T.Vector4());
  const paints = Array.from({ length: coatLayers }, () => new T.Vector4());
  const ages = Array.from({ length: coatLayers }, () => new T.Vector4());
  let low = Infinity, high = -Infinity;
  for (const { node, rest, wary, face } of parts) node.traverse(mesh => {
    if (!mesh.isMesh) return;
    const { min, max } = mesh.geometry.boundingBox ?? (mesh.geometry.computeBoundingBox(), mesh.geometry.boundingBox);
    low = Math.min(low, min.y + rest.y);
    high = Math.max(high, max.y + rest.y);
    meshes.push({ mesh, rest, wary, face, dry: mesh.material });
  });
  for (const item of meshes) item.wet = wetMaterial(item.dry, {
    coatSpot: { value: spots }, coatPaint: { value: paints }, coatAge: { value: ages },
    coatTime: time, coatEase: { value: form.ease }, coatRest: { value: item.rest },
    coatBody: { value: new T.Vector4(low, Math.max(.1, high - low), item.wary, item.face ?? -9) },
  });
  let shown = false;
  function show(on) {
    if (shown === on) return;
    shown = on;
    for (const { mesh, dry, wet } of meshes) mesh.material = on ? wet : dry;
  }
  function refresh() {
    for (let i = 0; i < coatLayers; i++) {
      const l = coat[i];
      // Two colours are plenty on a small screen.
      if (!l || (light && i < coat.length - 2)) { spots[i].w = 0; continue; }
      const reach = .34 + form.reach * l.amount ** 2.2;
      point.set(l.x, l.y, l.z).multiply(form.size).add(form.centre);
      spots[i].set(point.x, point.y, point.z, reach);
      // Leave room for the other colours underneath.
      const over = coat.slice(0, i).some(o => o.paint !== l.paint);
      color.setHex(colors[l.paint] ?? 0xffffff);
      paints[i].set(color.r, color.g, color.b, 1.15 * l.amount - (over ? .72 : .3));
      ages[i].set(l.at, l.life, i % 2, 0);
    }
  }
  return {
    coat, show,
    hit(stain, now) { addCoat(coat, stain, now); refresh(); show(true); },
    draw(now) {
      time.value = now;
      if (!coat.length) return;
      const count = coat.length;
      if (dryCoat(coat, now) !== count) refresh();
      if (!coat.length) show(false);
    },
    dispose() {
      show(false);
      for (const { wet } of meshes) wet.dispose();
    },
  };
}

export function shellCoat(rig, light) {
  const zero = new T.Vector3();
  return body(shell, rig.chassis.children.map(node => {
    const wheel = rig.wheels.includes(node);
    return { node, rest: wheel ? node.position.clone() : zero, wary: wheel ? .85 : 0 };
  }), light);
}

// An aircraft wears paint too, near and far. The rig is from aircraftRig.
export function aircraftCoat(rig, light) {
  const zero = new T.Vector3();
  return body(plane, rig.skins.map(node => ({ node, rest: node.name ? node.position.clone() : zero, wary: 0 })), light);
}

export function suitCoat(rig, light) {
  const from = node => node.position.clone().sub(rig.seat);
  return body(suit, [
    { node: rig.rider, rest: new T.Vector3(), wary: 0 },
    { node: rig.head, rest: rig.neck.clone().sub(rig.seat), wary: 1, face: .24 },
    ...[...rig.arms, ...rig.legs].map(node => ({ node, rest: from(node), wary: 0 })),
  ], light);
}

// One coat per kart and one per driver, so both keep their own paint when
// they part. Stains are read once, in the frame of the kart they landed on.
export function paintCoats(scene, route, racers, rigs, light = false) {
  const shells = new Map(), suits = new Map(), local = new T.Vector3();
  for (const [id, rig] of rigs) shells.set(id, shellCoat(rig, light));
  for (const r of racers) suits.set(r, suitCoat(rigs.get(r.id), light));
  const bodies = [...shells.values(), ...suits.values()];
  const drips = paintDrips(scene, route, light);
  // Compile the wet materials behind the starting lights, not on a hit.
  let warm = 1;
  for (const b of bodies) b.show(true);
  return {
    shells, suits,
    draw(time, viewers) {
      for (const r of racers) {
        for (const { paint, dose, at, kart } of r.stains?.splice(0) ?? []) {
          r.m.updateWorldMatrix(true, false);
          r.m.worldToLocal(local.copy(at));
          local.y -= kart == null ? 1.5 : .82;
          if (local.lengthSq() < .01) local.set(0, .3, -1);
          const { x, y, z } = local.normalize();
          shells.get(kart)?.hit({ paint, dose, x, y, z }, time);
          suits.get(r).hit({ paint, dose: kart == null ? dose : dose * .85, x, y, z }, time);
        }
        if (viewers) drips.shed(r, (r.onFoot ? suits.get(r) : shells.get(r.kart.id)).coat, time, viewers);
      }
      for (const b of bodies) {
        b.draw(time);
        if (warm === 0 && !b.coat.length) b.show(false);
      }
      warm--;
      drips.draw(time);
    },
    dispose() {
      for (const b of bodies) b.dispose();
      drips.dispose();
    },
  };
}
