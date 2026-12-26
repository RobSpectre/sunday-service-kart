// Reusable roadside props. Each kit is modelled from ordinary scenery parts,
// then folded into one vertex-coloured mesh (plus one for its lamps), so a
// scarecrow or a whole fairground stall costs a single instanced draw.
import * as T from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";
import { group, box, ball, cyl, foliage, luminous } from "./scenery-parts.js";
import { beam } from "./landmark-parts.js";

export const tau = Math.PI * 2, both = [-1, 1];
const up = new T.Vector3(0, 1, 0);

const shapes = new Map();
function shape(name) {
  if (!shapes.has(name))
    shapes.set(name, name === "box" ? new T.BoxGeometry() :
      name === "ball" ? new T.SphereGeometry(1, 9, 6) :
      name === "spire" ? new T.CylinderGeometry(.02, 1, 1, 4, 1, false, Math.PI / 4) :
      new T.CylinderGeometry(+name.slice(4), 1, 1, 10));
  return shapes.get(name);
}

// Lighten towards the top of each part, so flat-lit props keep some form.
function fold(parts, tint) {
  const c = new T.Color(), pieces = [];
  for (const o of parts) {
    const g = (o.userData.prototype ?? shape(o.userData.shape)).clone();
    g.deleteAttribute("uv");
    c.set(o.userData.paint);
    const p = g.attributes.position, own = g.attributes.color;
    const rgb = new Float32Array(p.count * 3);
    g.computeBoundingBox();
    const { min, max } = g.boundingBox;
    for (let i = 0; i < p.count; i++) {
      const k = tint ? .8 + .2 * (p.getY(i) - min.y) / (max.y - min.y || 1) : 1;
      rgb[3*i] = c.r * k * (own?.getX(i) ?? 1);
      rgb[3*i+1] = c.g * k * (own?.getY(i) ?? 1);
      rgb[3*i+2] = c.b * (.5 + k * .5) * (own?.getZ(i) ?? 1);
    }
    g.setAttribute("color", new T.BufferAttribute(rgb, 3));
    if (!g.index) g.setIndex([...Array(p.count).keys()]);
    pieces.push(g.applyMatrix4(o.matrixWorld));
  }
  return pieces.length ? mergeGeometries(pieces) : null;
}

const kits = new Map();
export function kit(name, build, shadow = true) {
  if (!kits.has(name)) {
    const a = group(), solid = [], glow = [];
    build(a);
    a.updateMatrixWorld(true);
    a.traverse(o => {
      if (o.userData.shape) (o.userData.lit ? glow : solid).push(o);
    });
    const made = [fold(solid, true), fold(glow, false)];
    // The shadow pass leaves plain BufferGeometry, such as turf, alone.
    if (shadow && made[0]) made[0].type = "Prop";
    for (const g of made) if (g) { g.name = name; g.userData.cell = 114; }
    kits.set(name, made);
  }
  return kits.get(name);
}

// Merge one copy of a kit into the scenery. Turf and flowers may be tinted.
export function put(a, made, x = 0, y = 0, z = 0, size = 1, yaw = 0, tint = 0xffffff) {
  const [solid, glow] = made;
  let last;
  for (const g of [solid, glow]) {
    if (!g) continue;
    last = foliage(a, g === solid ? tint : 0xffffff, g, x, y, z, size, size, size);
    last.rotation.y = yaw;
    if (g === glow) luminous(last);
  }
  return last;
}

// Double-sided slivers. Upright normals light a clump like the ground below.
export function blades(list, single = false) {
  const xyz = [], rgb = [], normal = [], c = new T.Color();
  for (const [points, low, high] of list) {
    for (const order of single ? [[0, 1, 2]] : [[0, 1, 2], [2, 1, 0]])
      for (const i of order) {
        xyz.push(...points[i]);
        c.set(i === 2 ? high : low);
        rgb.push(c.r, c.g, c.b);
        normal.push(0, 1, 0);
      }
  }
  const g = new T.BufferGeometry();
  g.setAttribute("position", new T.Float32BufferAttribute(xyz, 3));
  g.setAttribute("normal", new T.Float32BufferAttribute(normal, 3));
  g.setAttribute("color", new T.Float32BufferAttribute(rgb, 3));
  return g;
}

export function blade(x, z, angle, lean, width, height, low, high) {
  const c = Math.cos(angle), s = Math.sin(angle);
  return [[[x - s * width, 0, z + c * width], [x + s * width, 0, z - c * width],
    [x + c * lean, height, z + s * lean]], low, high];
}

// Ground cover is cheap to draw but common, so cull it in wider blocks.
const loose = g => {
  g.userData.cell = 152;
  g.userData.planting = true;
  return [g, null];
};
const turf = new Map();
function cached(name, make) {
  if (!turf.has(name)) turf.set(name, loose(make()));
  return turf.get(name);
}

export function tuft(low = 0x3d6b35, high = 0xa9c95a) {
  return cached("tuft" + low + high, () => blades(Array.from({ length: 10 }, (_, i) => {
    const a = i * 2.4, r = .1 + .044 * i;
    return blade(r * Math.cos(a), r * Math.sin(a), a, .12 + .021 * i,
      .085, .5 + .34 * Math.abs(Math.sin(i * 7.1)), low, high);
  })));
}

export function reeds(low = 0x7a6a35, high = 0xf2cf6a, height = 1.5) {
  return cached("reeds" + low + high + height, () => blades(Array.from({ length: 15 }, (_, i) => {
    const a = i * 2.4, r = .12 + .07 * i;
    return blade(r * Math.cos(a), r * Math.sin(a), a, .22, .07,
      height * (.76 + .32 * Math.abs(Math.sin(i * 5.3))), low, high);
  })));
}

// Stems, a ring of petals and a raised eye. Colours repeat round the clump.
export function flowers(name, colors, height = .62) {
  return cached("flowers" + name, () => {
    const list = [], petals = [];
    for (let i = 0; i < 13; i++) {
      const a = i * 2.4, r = .14 + .072 * i;
      const x = r * Math.cos(a), z = r * Math.sin(a);
      const h = height * (.72 + .45 * Math.abs(Math.sin(i * 3.7)));
      list.push(blade(x, z, a, .05, .045, h, 0x2f6237, 0x66a044));
      list.push(blade(x, z, a + 2, .23, .09, h * .6, 0x2f6237, 0x7cb14b));
      // A closed, faceted bloom reads as a round flower from any height.
      const paint = colors[i % colors.length], size = .13 + .035 * (i % 3);
      const ring = k => [x + size * Math.cos(k * tau / 6), h, z + size * Math.sin(k * tau / 6)];
      const shade = new T.Color(paint).multiplyScalar(.5).getHex();
      const crown = new T.Color(paint).lerp(new T.Color(0xffd65c), .4).getHex();
      for (let k = 0; k < 6; k++) {
        petals.push([[ring(k + 1), ring(k), [x, h + size * .6, z]], paint, crown]);
        petals.push([[ring(k), ring(k + 1), [x, h - size * .7, z]], paint, shade]);
      }
    }
    return mergeGeometries([blades(list), blades(petals, true)]);
  });
}

export function litter(name, colors) {
  return cached("litter" + name, () => {
    const list = [];
    for (let i = 0; i < 22; i++) {
      const a = i * 2.4, r = .34 * Math.sqrt(i), t = i * 1.7, s = .15 + .05 * (i % 3);
      const x = r * Math.cos(a), z = r * Math.sin(a), y = .03 + .05 * (i % 4);
      const at = (k, w) => [x + w * Math.cos(t + k), y + (k ? 0 : .06), z + w * Math.sin(t + k)];
      const paint = colors[i % colors.length];
      list.push([[at(0, s * 1.5), at(1.6, s * .7), at(4.7, s * .7)], paint, paint]);
      list.push([[at(3.1, s * 1.5), at(1.6, s * .7), at(4.7, s * .7)], paint, paint]);
    }
    return blades(list);
  });
}

// A low mound with a tree line, for the horizon. The rim sinks below grade.
export function hill(name, low, high, trees, homes) {
  return kit("hill" + name, a => {
    const g = new T.SphereGeometry(1, 18, 5, 0, tau, 0, Math.PI / 2);
    const p = g.attributes.position, rgb = new Float32Array(p.count * 3);
    const top = new T.Color(high), base = new T.Color(low), c = new T.Color();
    for (let i = 0; i < p.count; i++) {
      const y = p.getY(i), k = Math.atan2(p.getX(i), p.getZ(i));
      p.setY(i, y * (1 + .16 * Math.sin(3 * k)));
      c.copy(base).lerp(top, y * .8 + .1 + .1 * Math.sin(k * 5));
      rgb.set([c.r, c.g, c.b], i * 3);
    }
    g.setAttribute("color", new T.BufferAttribute(rgb, 3));
    g.computeVertexNormals();
    foliage(a, 0xffffff, g, 0, 0, 0, 34, 9, 22);
    const ground = (x, z) => 9 * Math.sqrt(Math.max(0, 1 - (x / 34) ** 2 - (z / 22) ** 2)) - .5;
    for (let i = 0; trees && i < 26; i++) {
      const x = -30 + i * 2.4, z = 9 * Math.sin(i * 2.1), h = 1.9 + 1.1 * Math.abs(Math.sin(i * 4.7));
      if (homes && i % 6 === 3) continue;
      ball(a, trees[i % trees.length], x, ground(x, z) + h * .8, z, h * .84, h * 1.2, h * .84);
    }
    for (let i = 0; homes && i < 4; i++) {
      const x = -22.8 + i * 14.4, z = -6 + 3 * (i % 2), y = ground(x, z);
      box(a, homes[i % homes.length], x, y + 1.8, z, 4.4, 4.6, 4);
      for (const s of both)
        box(a, 0x3c2b58, x + s * 1.2, y + 5, z, 3.3, .35, 4.7).rotation.z = -s * .72;
      for (const s of both)
        luminous(box(a, 0xffd98a, x + s * 1.1, y + 2.2, z - 2.06, 1, 1.3, .14));
    }
  }, false);
}

export function bunting(name, colors, span = 8, dip = .9, drop = .56) {
  return kit("bunting" + name + span, a => {
    const n = Math.round(span / .72);
    const y = t => -dip * (1 - (2 * t - 1) ** 2);
    for (let i = 0; i < n; i++) {
      const t = i / n, u = (i + 1) / n;
      beam(a, 0x4a3560, 0, y(t), t * span, 0, y(u), u * span, .05);
      const m = (t + u) / 2, c = colors[i % colors.length];
      foliage(a, c, blades([[[[0, 0, -.26], [0, 0, .26], [0, -drop, 0]], 0xffffff, 0xffffff]]),
        0, y(m), m * span, 1, 1, 1);
    }
  }, false);
}

export function hayRoll() {
  return kit("hay roll", a => {
    cyl(a, 0xd9a13f, 0, 1.35, 0, 1.35, 2.3, "x");
    for (const s of both) {
      cyl(a, 0xf3c96b, s * 1.17, 1.35, 0, 1.22, .06, "x");
      cyl(a, 0xc08a34, s * 1.21, 1.35, 0, .72, .06, "x");
      cyl(a, 0xf3c96b, s * 1.25, 1.35, 0, .4, .06, "x");
      cyl(a, 0x9c6b2f, s * .62, 1.35, 0, 1.385, .09, "x");
    }
  });
}

export function balloons(name, colors) {
  return kit("balloons" + name, a => {
    box(a, 0x7a4a8f, 0, .3, 0, .6, .6, .6);
    for (let i = 0; i < 6; i++) {
      const t = i * tau / 5, r = i === 5 ? 0 : .95;
      const x = r * Math.cos(t), z = r * Math.sin(t), y = 4.1 + .35 * (i % 3) + (i === 5 ? .9 : 0);
      beam(a, 0xfff4dd, 0, .5, 0, x, y - .8, z, .035);
      ball(a, colors[i % colors.length], x, y, z, .66, .82, .66);
      ball(a, 0xffffff, x - .22, y + .32, z - .48, .1, .16, .07);
    }
  });
}

export function mushrooms(cap = 0xff5f6a, glow = 0) {
  return kit("mushrooms" + cap, a => {
    for (const [x, z, h, r] of [[0, 0, 1.5, .95], [1.15, .4, .9, .62], [-.95, .62, .66, .5], [.4, -1, .5, .38]]) {
      cyl(a, 0xfff0d5, x, h / 2, z, r * .3, h, "y", r * .22);
      const top = cyl(a, cap, x, h + r * .22, z, r, r * .62, "y", r * .36);
      if (glow) luminous(top);
      cyl(a, 0xffd7b0, x, h - r * .08, z, r * .92, .06);
      for (let i = 0; i < 6; i++)
        ball(a, 0xfff8e8, x + r * .7 * Math.cos(i * tau / 6), h + r * .27, z + r * .7 * Math.sin(i * tau / 6), r * .13);
    }
  });
}

// Striped marquee with a scalloped valance. `core` is the solid floor plan.
export function tent(name, tint, trim = 0xfff3dc) {
  return kit("tent" + name, a => {
    for (let i = 0; i < 12; i++) {
      const bay = group(a);
      bay.rotation.y = i * tau / 12;
      const c = i % 2 ? trim : tint;
      box(bay, c, 0, 2.1, 4.72, 2.62, 4.2, .24);
      box(bay, c, 0, 4.14, 5.24, 2.76, .9, .2);
      const slope = box(bay, c, 0, 6.2, 2.62, 1.45, .22, 6.2);
      slope.rotation.x = .72;
      box(bay, c, 0, 5.1, 4.2, 2.3, .22, 2.2).rotation.x = .72;
      ball(bay, 0xffc93c, 0, 4.72, 5.2, .22);
    }
    cyl(a, tint, 0, 7.5, 0, 2.2, 3, "y", .1);
    ball(a, 0xffc93c, 0, 9.2, 0, .4);
    beam(a, 0xffe7b0, 0, 9, 0, 0, 11, 0, .13);
    box(a, tint, .95, 10.5, 0, 1.9, .9, .1);
    box(a, 0x3a2357, 0, 1.7, -4.8, 2.1, 3.4, .32);
    for (const s of both) box(a, 0xffc93c, s * 1.25, 1.7, -4.95, .3, 3.6, .24);
  });
}

export function stall(name, tint, goods, trim = 0xfff3dc) {
  return kit("stall" + name, a => {
    box(a, tint, 0, .98, -1.4, 6.6, 1.9, 1.5);
    box(a, trim, 0, 2, -1.45, 6.9, .2, 1.8);
    for (const x of [-3.1, 3.1]) for (const z of [-2, 1.9])
      box(a, 0x74412f, x, 2.4, z, .26, 4.8, .26);
    box(a, 0x5b3360, 0, 2.3, 1.95, 6.2, 4.4, .16);
    for (let i = -4; i <= 4; i++) {
      const c = i % 2 ? tint : trim;
      box(a, c, i * .8, 5.15, -.4, .8, .16, 5.6).rotation.x = -.17;
      ball(a, c, i * .8, 4.55, -3.1, .4, .46, .14);
      luminous(ball(a, 0xffe28a, i * .8, 4.02, -3.1, .11));
    }
    for (let i = 0; i < 11; i++)
      ball(a, goods[i % goods.length], -2.9 + i * .58, 2.36 + .16 * (i % 2), -1.5 + .3 * (i % 3), .32);
    for (let i = 0; i < 7; i++)
      ball(a, goods[(i + 1) % goods.length], -2.5 + i * .84, 3.5 - .2 * (i % 2), 1.6, .34, .42, .3);
  });
}

// Shared motion: a banked helter-skelter reads from far down a straight.
export function helter(name, colors) {
  return kit("helter" + name, a => {
    for (let i = 0; i < 6; i++)
      cyl(a, i % 2 ? 0xfff3dc : colors[0], 0, 1.5 + i * 3, 0, 3.7 - i * .3, 3, "y", 3.4 - i * .3);
    for (let i = 0; i < 64; i++) {
      const t = i / 64, a0 = t * tau * 2.6, r = 5.2 - 1.5 * t;
      const step = group(a, 0, 1 + 15.4 * t, 0);
      step.rotation.y = a0;
      box(step, colors[1], r, 0, 0, 1.9, .26, 1.75).rotation.x = .24;
      box(step, colors[2], r + .95, .42, 0, .2, .85, 1.75).rotation.x = .24;
    }
    cyl(a, 0xfff3dc, 0, 18.2, 0, 2.7, .5);
    for (let i = 0; i < 8; i++) {
      const p = group(a);
      p.rotation.y = i * tau / 8;
      box(p, 0xfff3dc, 2.2, 19.4, 0, .22, 2.4, .22);
      luminous(ball(p, 0xffe28a, 2.6, 18.6, 0, .24));
    }
    cyl(a, colors[0], 0, 22.2, 0, 3.4, 3.8, "y", .1);
    ball(a, 0xffc93c, 0, 24.3, 0, .55);
    box(a, 0x3a2357, 0, 1.7, -3.7, 1.9, 3.3, .5);
  });
}

export function castleBounce(name, colors) {
  return kit("bounce" + name, a => {
    box(a, colors[0], 0, .9, 0, 11, 1.8, 9);
    box(a, colors[1], 0, 1.95, 0, 10.4, .4, 8.4);
    for (const [x, z] of [[-5, -4], [5, -4], [-5, 4], [5, 4]]) {
      for (let i = 0; i < 4; i++)
        ball(a, i % 2 ? 0xfff3dc : colors[0], x, 1.6 + i * 1.7, z, 1.35, 1.15, 1.35);
      cyl(a, colors[2], x, 8.6, z, 1.6, 2.6, "y", .1);
      ball(a, 0xffc93c, x, 10, z, .3);
    }
    for (let i = -3; i <= 3; i++) {
      ball(a, colors[3], i * 1.35, 5.2, 4.2, .85, 1.1, .7);
      ball(a, colors[1], i * 1.35, 3.2, 4.2, .85, 1.3, .7);
    }
    for (const s of both) for (let i = -2; i <= 2; i++)
      ball(a, colors[3], s * 5.1, 3.2, i * 1.4, .6, .95, .8);
    for (let i = 0; i < 11; i++) {
      const t = Math.PI * i / 10;
      ball(a, colors[2], 3.6 * Math.cos(t), 2.4 + 4.4 * Math.sin(t), -4.5, .85);
    }
  });
}

// A ring of gulls, bats or butterflies. Turning the group flies them round.
export function flock(name, color, count, radius, size, spread = 3) {
  return kit("flock" + name, a => {
    for (let i = 0; i < count; i++) {
      const p = group(a);
      p.rotation.y = i * .29 + (i % 3) * .11;
      const bird = group(p, radius + (i % 4) * spread * .8, (i * 1.7) % spread, 0);
      bird.scale.setScalar(size);
      ball(bird, color, 0, 0, 0, .26, .22, .7);
      for (const s of both) {
        box(bird, color, s * .7, .2, 0, 1.2, .07, .56).rotation.z = s * .42;
        box(bird, color, s * 1.65, .32, .1, .9, .06, .4).rotation.z = -s * .26;
      }
    }
  }, false);
}
