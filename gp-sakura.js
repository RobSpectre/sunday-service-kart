// Rides, garden buildings and festival stalls for the figure-of-eight
// circuit. Models face local -Z and rest on the ground.
import * as T from "three";
import { moving, clock, lit } from "./cosmo-parts.js";
import { group, box, bulb, cyl, beam, prop, fans, parasol, luminous, pick, chance, both, tau,
  white, ink, steel, red, gold, blue, mint, pink, violet, orange } from "./gp-craft.js";

const vermilion = 0xe2472f, tile = 0x3a4a58, cedar = 0x8b4c32, paper = 0xfff3d0, sky = 0x74c8f2, cream = 0xfff3dc;
const pastel = [0xff9dbd, 0xffd27a, 0x8fd8c4, 0x9cc7ff, 0xc9a8f0, 0xffb08a];

export function wheel(a, sign, animate) {
  const hub = 38, r = 31, spin = group(a, 0, hub, 0), pods = [];
  box(a, 0xf4f0f8, 0, 1, 0, 42, 3.6, 16);
  box(a, 0xff9dbd, 0, 2.9, 0, 40, .7, 14.6);
  for (const s of both) for (const z of [-5.6, 5.6]) {
    beam(a, white, s * 17, 2, z, 0, hub, z, 1.7);
    beam(a, 0xff6f9e, s * 17, 2, z - 1, 0, hub, z - 1, .5);
    beam(a, white, s * 8.6, 20, -5.6, s * 8.6, 20, 5.6, .6);
  }
  cyl(a, 0xff6f9e, 0, hub, 0, 2.6, 13, "z");
  prop(spin, "rim", b => {
    for (let i = 0; i < 48; i++) {
      const t = tau * i / 48, u = t + tau / 48, p = (q, k, z) => [Math.sin(q) * k, Math.cos(q) * k, z];
      for (const z of [-2.7, 2.7]) {
        beam(b, pick(pastel, i >> 3), ...p(t, r, z), ...p(u, r, z), .8);
        beam(b, white, ...p(t, r - 2.8, z), ...p(u, r - 2.8, z), .42);
        beam(b, white, ...p(t, r, z), ...p(u, r - 2.8, z), .26);
      }
      if (i % 3 === 0) for (const z of [-2.7, 2.7]) beam(b, i % 6 ? white : 0xd8e3f2, 0, 0, z, ...p(t, r, z), .36);
    }
    cyl(b, white, 0, 0, 0, 3.4, 6.4, "z");
    cyl(b, 0xffd27a, 0, 0, -3.4, 2.2, .6, "z");
    for (let i = 0; i < 8; i++) bulb(b, 0xff6f9e, 1.4 * Math.sin(i * tau / 8), 1.4 * Math.cos(i * tau / 8), -3.8, .62, .62, .3);
  }, 0, 0, 0, 1, 0, 0xffffff, 14, 0);
  for (let i = 0; i < 32; i++) luminous(bulb(spin, i % 2 ? 0xfff6cf : 0xffd1e2, Math.sin(tau * i / 32) * r, Math.cos(tau * i / 32) * r, -3.2, .46));
  for (let i = 0; i < 16; i++) {
    const t = tau * i / 16, pod = group(a, Math.sin(t) * r, hub + Math.cos(t) * r, 0);
    prop(pod, "gondola", b => {
      bulb(b, 0xffffff, 0, -2.7, 0, 1.9, 1.7, 1.9);
      cyl(b, 0x35566f, 0, -2.2, 0, 1.86, 1.1);
      for (let k = 0; k < 6; k++) box(b, 0xffffff, 1.86 * Math.cos(k * tau / 6), -2.2, 1.86 * Math.sin(k * tau / 6), .24, 1.2, .24);
      cyl(b, 0xffffff, 0, -1.2, 0, 2.1, .9, "y", .5);
      cyl(b, 0xd0d8e4, 0, -.4, 0, .16, 1);
    }, 0, 0, 0, 1.12, 0, pick(pastel, i), 12, .16);
    moving(pod, "pod");
    pods.push([pod, t]);
  }
  moving(spin, "wheel");
  animate.push(time => {
    spin.rotation.z = -time * .083;
    for (const [pod, t] of pods) {
      pod.position.x = r * Math.sin(t + time * .083);
      pod.position.y = hub + r * Math.cos(t + time * .083);
    }
  });
  sign(a, "SKY WHEEL", 0, 5.4, -8.2, 18, 4, "#d8487e");
  for (const s of both) fans(a, s * 14, 3.2, -6.4, s + 2);
}

// The native ride follows the same curve, so keep its constants in step.
const rail = t => new T.Vector3(46 * Math.sin(t), 25 + 16 * Math.sin(2 * t + .2) + 5 * Math.cos(3 * t), 23 * Math.cos(t));
export function coaster(a, sign, animate) {
  prop(a, "coaster", b => {
    const n = 96;
    for (let i = 0; i < n; i++) {
      const t = tau * i / n, p = rail(t), q = rail(t + tau / n);
      const out = k => new T.Vector3(Math.sin(k), 0, Math.cos(k));
      for (const s of both)
        beam(b, 0xff5f8d, ...p.clone().addScaledVector(out(t), 1.3 * s), ...q.clone().addScaledVector(out(t + tau / n), 1.3 * s), .5);
      beam(b, white, p.x, p.y - .9, p.z, q.x, q.y - .9, q.z, .7);
      if (i % 2) beam(b, white, ...p.clone().addScaledVector(out(t), 1.6), ...p.clone().addScaledVector(out(t), -1.6), .28);
      if (i % 4) continue;
      const far = p.y * .16;
      for (const s of both) {
        const foot = p.clone().addScaledVector(out(t), s * far);
        beam(b, 0xf2f6ff, foot.x, 0, foot.z, p.x, p.y - .9, p.z, .5);
      }
      for (let y = 7; y < p.y - 2; y += 7) {
        const w = far * (1 - y / p.y);
        beam(b, 0x9cc7ff, p.x + Math.sin(t) * w, y, p.z + Math.cos(t) * w, p.x - Math.sin(t) * w, y, p.z - Math.cos(t) * w, .34);
      }
    }
  }, 0, 0, 0, 1, 0, 0xffffff, 6, 0);
  for (let i = 0; i < 5; i++) {
    const car = group(a);
    box(car, pick(pastel, i), 0, .9, 0, 2.5, 1.5, 3.1);
    box(car, white, 0, 1.7, 0, 2.6, .24, 3.2);
    if (!i) bulb(car, gold, 0, 1, 1.7, 1.1, .8, 1);
    for (const x of both) {
      bulb(car, pick([0xf6c49a, 0xa9683f, 0xfbd8b4], i + x + 1), x * .6, 2.5, 0, .44);
      bulb(car, pick([red, blue, mint, violet], i * 2 + x + 1), x * .6, 2.74, .05, .47, .3, .47);
      beam(car, pick([gold, red, blue], i + x + 1), x * .7, 2.1, 0, x * 1.05, 3.4, -.1, .24);
    }
    moving(car, "coaster" + i);
    animate.push(s => {
      const t = s * .62 - i * .18;
      car.position.copy(rail(t));
      car.quaternion.setFromUnitVectors(new T.Vector3(0, 0, 1), rail(t + .01).sub(car.position).normalize());
    });
  }
  box(a, 0xf4f0f8, 0, 1.2, -25, 26, 3.6, 7);
  for (let i = -3; i <= 3; i++) box(a, i % 2 ? 0xff9dbd : white, i * 3.8, 6.6, -26.4, 3.9, .3, 9).rotation.x = -.12;
  for (const s of both) for (const z of [-29.6, -23]) cyl(a, white, s * 12.4, 4.4, z, .2, 4.4);
  sign(a, "CHERRY COASTER", 0, 4.4, -29.2, 18, 2.6, "#d8487e");
  fans(a, -5, 3, -26, 1);
  fans(a, 6, 3, -26, 2);
}

export function carousel(a, animate) {
  cyl(a, 0xf4f0f8, 0, .5, 0, 9.4, 1.6);
  cyl(a, gold, 0, 1.36, 0, 9.6, .22);
  const spin = group(a);
  prop(spin, "horses", b => {
    for (let i = 0; i < 8; i++) {
      const g = group(b);
      g.rotation.y = i * tau / 8;
      const y = i % 2 ? 3.4 : 2.7, c = pick([white, 0xffc9da, 0xfff0c8, 0xcde6ff], i);
      cyl(g, gold, 6.6, 4.6, 0, .12, 6.6);
      bulb(g, c, 6.6, y, 0, .7, .72, 1.4);
      beam(g, c, 6.6, y + .3, -1, 6.6, y + 1.7, -1.7, .6);
      bulb(g, c, 6.6, y + 1.8, -2, .36, .42, .72);
      box(g, pick(pastel, i), 6.6, y + .6, .1, .96, .3, .9);
      for (const s of both) for (const z of [-.8, .8]) beam(g, c, 6.6 + s * .36, y - .4, z, 6.6 + s * .36, y - 1.5, z - .5, .24);
      beam(g, pick(pastel, i + 2), 6.6, y + .4, 1.3, 6.6, y - .4, 2, .3);
    }
    cyl(b, 0xffd9e6, 0, 4.7, 0, 2.2, 7);
    for (let i = 0; i < 10; i++) box(b, i % 2 ? gold : white, 2.2 * Math.cos(i * tau / 10), 4.7, 2.2 * Math.sin(i * tau / 10), .3, 6.8, .3);
  }, 0, 0, 0, 1, 0, 0xffffff, 8, .05);
  moving(spin, "carousel");
  animate.push(t => spin.rotation.y = -t * .44);
  prop(a, "canopy", b => {
    for (let i = 0; i < 16; i++) {
      const g = new T.ConeGeometry(10.2, 4.6, 1, 1, true, i * tau / 16, tau / 16);
      b.add(new T.Mesh(g, new T.MeshLambertMaterial({ color: i % 2 ? white : 0xff86ad })));
      bulb(b, i % 2 ? 0xff86ad : white, 10 * Math.sin((i + .5) * tau / 16), -2.6, 10 * Math.cos((i + .5) * tau / 16), 1, .8, .5);
    }
    bulb(b, gold, 0, 2.7, 0, .7);
  }, 0, 10.2, 0, 1, 0, 0xffffff, 8, .06);
}
export function teacups(a, animate) {
  cyl(a, 0xcde9df, 0, .4, 0, 9, 1.2);
  const spin = group(a);
  prop(spin, "cups", b => {
    for (let i = 0; i < 6; i++) {
      const g = group(b, 6 * Math.cos(i * tau / 6), 1, 6 * Math.sin(i * tau / 6));
      cyl(g, white, 0, .15, 0, 2.2, .24);
      cyl(g, pick(pastel, i), 0, 1.3, 0, 1.1, 2, "y", 1.9);
      cyl(g, white, 0, 2.3, 0, 1.95, .2);
      for (const s of both) bulb(g, pick([red, blue, gold, mint], i + s), s * .7, 2.7, 0, .5, .6, .5);
      bulb(g, white, 2, 1.4, 0, .4, .6, .2);
    }
    cyl(b, pick(pastel, 1), 0, 1.6, 0, 1.6, 2, "y", 2.2);
    bulb(b, pick(pastel, 1), 0, 2.8, 0, 2.2, 1.4, 2.2);
    bulb(b, white, 0, 4.4, 0, .5);
  }, 0, 0, 0, 1, 0, 0xffffff, 12, .08);
  moving(spin, "carousel");
  animate.push(t => spin.rotation.y = -t * .44);
}
export function dropTower(a, sign, animate) {
  cyl(a, 0xf4f0f8, 0, .8, 0, 5, 2);
  box(a, white, 0, 17, 0, 2.2, 34, 2.2);
  for (let i = 0; i < 9; i++) box(a, pick(pastel, i), 0, 3.6 + i * 3.7, 0, 2.6, 1.5, 2.6);
  cyl(a, 0xff86ad, 0, 34.6, 0, 3, 2, "y", .4);
  luminous(bulb(a, gold, 0, 36.2, 0, .8));
  const ride = group(a, 0, 19, 0);
  cyl(ride, 0x9cc7ff, 0, 0, 0, 3.6, 1.2);
  for (let i = 0; i < 10; i++) {
    const t = i * tau / 10;
    bulb(ride, pick([red, gold, blue, mint, orange], i), 3.9 * Math.cos(t), .5, 3.9 * Math.sin(t), .6, .8, .6);
    bulb(ride, pick([0xf6c49a, 0xa9683f, 0xfbd8b4], i), 3.9 * Math.cos(t), 1.6, 3.9 * Math.sin(t), .42);
  }
  moving(ride, "balloon");
  animate.push(t => ride.position.y = 19 + 1.44 * Math.sin(.93 * t));
}
export function swingShip(a, animate) {
  for (const s of both) for (const z of [-2.6, 2.6]) beam(a, 0xc9a8f0, s * 7, 0, z, 0, 15, z, .7);
  cyl(a, white, 0, 15, 0, .7, 6.6, "z");
  const ship = group(a, 0, 15, 0);
  prop(ship, "ship", b => {
    for (let i = -4; i <= 4; i++) box(b, i % 2 ? 0xffd27a : 0xff9d6e, i * 1.5, -11.4 + i * i * .16, 0, 1.6, 2, 3.4 - Math.abs(i) * .24);
    for (const s of both) {
      bulb(b, 0xffd27a, s * 7, -8, 0, .9, 1.4, .8);
      for (const z of both) beam(b, white, s * 4, -10, z * 1.4, 0, 0, z * 1.4, .3);
    }
    for (let i = -3; i <= 3; i++) for (const z of both) bulb(b, pick([red, blue, mint, gold, violet], i * 2 + z + 9), i * 1.5, -9.7 + i * i * .16, z * .8, .5, .7, .5);
  }, 0, 0, 0, 1, 0, 0xffffff, 8, .05);
  moving(ship, "pendulum");
  animate.push(t => ship.rotation.z = .63 * Math.sin(t * 1.7));
}

export function torii(a, size = 1) {
  const g = group(a);
  g.scale.setScalar(size);
  for (const s of both) {
    cyl(g, vermilion, s * 4.2, 4.2, 0, .5, 9.4, "y", .42);
    cyl(g, ink, s * 4.2, .4, 0, .66, 1.4);
    beam(g, ink, 0, 9.1, 0, s * 6.6, 9.75, 0, .8);
  }
  box(g, vermilion, 0, 8.4, 0, 11.6, .74, .8);
  box(g, vermilion, 0, 6.6, 0, 9.8, .6, .5);
  box(g, gold, 0, 7.5, -.1, .9, 1.3, .3);
}
function eave(a, y, w, d, rise, lift = .5) {
  const m = prop(a, "eave", b => {
    const g = new T.CylinderGeometry(.42, 1, 1, 4, 3, true, Math.PI / 4), p = g.attributes.position;
    for (let i = 0; i < p.count; i++) {
      const t = .5 - p.getY(i), corner = Math.abs(Math.abs(p.getX(i)) - Math.abs(p.getZ(i))) < .01 ? 1 : 0;
      const pull = t > 0 && t < 1 ? .86 : 1;
      p.setXYZ(i, p.getX(i) * pull * Math.SQRT1_2 * 1.0, p.getY(i) + corner * .1 * t * t, p.getZ(i) * pull * Math.SQRT1_2);
    }
    g.computeVertexNormals();
    b.add(new T.Mesh(g, new T.MeshLambertMaterial({ color: 0xffffff })));
    box(b, 0xffffff, 0, .5, 0, .62, .04, .62);
    box(b, 0x8a7a6c, 0, -.42, 0, .84, .06, .84);
  }, 0, y + rise / 2, 0, [w, rise, d], 0, tile, 8, .25);
  return m;
}
export function pagoda(a, floors = 3) {
  box(a, 0xb9b2a4, 0, .6, 0, 15, 2.4, 15);
  for (let i = 0; i < floors; i++) {
    const w = 9.6 - i * 1.7, y = 1.8 + i * 5.2;
    box(a, i % 2 ? 0xf8ecd6 : 0xfff3dc, 0, y + 1.7, 0, w, 3.8, w);
    for (const s of both) for (const t of both) box(a, vermilion, s * w / 2, y + 1.7, t * w / 2, .5, 3.8, .5);
    for (const k of [0, 1, 2, 3]) {
      const face = group(a);
      face.rotation.y = k * Math.PI / 2;
      lit(face, 0xffdf9a, 0, y + 1.5, -w / 2 - .06, w * .3, 2.3, .12);
      for (const s of both) box(face, vermilion, s * w * .17, y + 1.5, -w / 2 - .1, .2, 2.6, .2);
      box(face, vermilion, 0, y + 3.3, -w / 2 - .5, w + 1.6, .4, .3);
    }
    eave(a, y + 3.4, (w + 6.4) * 1.0, (w + 6.4) * 1.0, 2.5);
  }
  cyl(a, gold, 0, 1.8 + floors * 5.2 + 3, 0, .16, 6);
  for (let k = 0; k < 5; k++) cyl(a, gold, 0, 2.6 + floors * 5.2 + k * .8, 0, .62 - k * .07, .2);
}
export function teaHouse(a, i = 0) {
  box(a, cedar, 0, .5, 0, 15, 1.4, 11);
  box(a, cream, 0, 3.2, .8, 12, 4.2, 7.6);
  for (let k = -3; k <= 3; k++) {
    lit(a, 0xffeab8, k * 1.6, 2.8, -3.1, 1.36, 2.8, .12);
    box(a, cedar, k * 1.6 + .8, 2.8, -3.16, .2, 3.2, .2);
    box(a, cedar, k * 1.6, 2.8, -3.2, 1.4, .1, .1);
  }
  for (const s of both) for (const z of [-4.8, 5]) box(a, cedar, s * 7, 3.2, z, .4, 4.6, .4);
  eave(a, 5, 19, 15.4, 4.2);
  box(a, tile, 0, 9.3, 0, 8, .8, 1.2);
  for (const s of both) {
    cyl(a, red, s * 4.4, 4.1, -4.9, .5, 1.1);
    parasol(a, s * 5.4, 0, -8.6, 1.5, red);
    box(a, red, s * 3, .55, -8.4, 3, .3, 1.2);
  }
  fans(a, 0, 1.2, -4.5, i, .7);
}

// Curved carp on one tall pole. Each fish keeps its own colour and swims.
export function carp(a, animate, i = 0) {
  cyl(a, white, 0, 6.5, 0, .14, 13);
  bulb(a, gold, 0, 13.2, 0, .4);
  const school = group(a, 0, 0, 0);
  for (const [k, c] of [ink, red, blue, 0x35a26c].entries()) {
    const size = 1 - k * .14;
    const o = prop(school, "carp" + k, b => {
      for (let j = 0; j < 6; j++) {
        const y = -.12 * j * j * .16, r = [.72, .78, .7, .6, .48, .34][j];
        cyl(b, j ? c : white, .5 + j * .82, y + .1 * Math.sin(j * 1.4), 0, r, .84, "x", r * 1.06);
        if (j > 0 && j < 5) for (const s of both) bulb(b, white, .5 + j * .82, y + .2, s * r * .86, .26, .3, .12);
      }
      for (const s of both) {
        bulb(b, white, .62, .24, s * .62, .3, .3, .16);
        bulb(b, ink, .58, .26, s * .76, .15, .15, .08);
      }
      box(b, c, 5.5, -.2, 0, 1.2, 1.2, .16).rotation.z = .6;
      box(b, c, 5.5, -.7, 0, 1.2, 1.2, .16).rotation.z = .2;
    }, .2, 11.8 - k * 2.2, 0, size * 1.25, 0, 0xffffff, 8, .1);
    o.rotation.z = -.12;
  }
  moving(school, "kite");
  animate.push(t => school.rotation.z = .19 * Math.sin(t * 1.9 + i) + .07 * Math.sin(t * 4));
}

const lantern = (a, x, y, z, c = red, r = .42) => {
  luminous(bulb(a, c, x, y, z, r, r * 1.25, r));
  cyl(a, ink, x, y + r * 1.2, z, r * .5, .12);
  cyl(a, ink, x, y - r * 1.2, z, r * .5, .12);
};
export function stall(a, i, sign) {
  const names = ["RAMEN", "MOCHI", "NOODLES", "ICE PEACH", "RICE BALLS", "GOLDFISH"], tint = pick([red, 0x2f6fae, 0xd8487e, 0x2f8f6a, orange, violet], i);
  box(a, cedar, 0, 1, 0, 6.4, 2.6, 3.6);
  box(a, 0xf0d9ac, 0, 2.36, -.3, 6.8, .2, 4.2);
  for (const s of both) for (const z of [-1.9, 1.7]) box(a, cedar, s * 3.1, 3.4, z, .2, 2.4, .2);
  box(a, ink, 0, 3.2, 1.6, 6, 2, .2);
  for (const s of both) box(a, tint, 0, 5.1, s * 1.35, 7.6, .24, 3).rotation.x = s * .42;
  box(a, white, 0, 5.72, 0, 7.7, .24, .5);
  for (let k = 0; k < 5; k++) box(a, k % 2 ? white : tint, (k - 2) * 1.26, 4, -2.1, 1.2, 1, .08);
  for (let k = 0; k < 5; k++) lantern(a, (k - 2) * 1.55, 3.95, -2.9, k % 2 ? 0xffdc8a : 0xff6a4a, .34);
  for (let k = 0; k < 6; k++) bulb(a, pick([white, pink, 0xa7d873, gold], i + k), (k - 2.5) * .95, 2.7, -1.6, .34, .3, .34);
  sign(a, pick(names, i), 0, 1.2, -1.86, 5.4, 1.3, "#" + new T.Color(tint).multiplyScalar(.62).getHexString());
  bulb(a, 0xf6c49a, .6, 3.4, .4, .4);
  box(a, white, .6, 2.6, .4, .8, 1.2, .6);
}
export function lanternString(a, half, height, i = 0) {
  for (const s of both) {
    cyl(a, vermilion, s * half, height / 2, 0, .16, height);
    bulb(a, gold, s * half, height + .1, 0, .3);
  }
  for (let k = 1; k < 13; k++) {
    const u = k / 13 * 2 - 1, y = height - .3 - 1.6 * (1 - u * u);
    lantern(a, u * half, y - .5, 0, pick([0xff5a4a, 0xffdc8a, 0xff8fb5], k + i), .4);
  }
  for (let k = 0; k < 13; k++) {
    const p = t => { const u = t / 13 * 2 - 1; return [u * half, height - .3 - 1.6 * (1 - u * u), 0]; };
    beam(a, ink, ...p(k), ...p(k + 1), .06);
  }
}

// Clipped rows of tea bushes, laid along local X.
export function teaRows(a, w, n, i) {
  for (let j = 0; j < n; j++)
    prop(a, "teaRow", b => {
      const g = new T.CylinderGeometry(1, 1, 1, 7, 6, true, 0, Math.PI), p = g.attributes.position;
      g.rotateZ(Math.PI / 2);
      for (let k = 0; k < p.count; k++) p.setXYZ(k, p.getX(k) * 10, p.getY(k) * (1.05 + .14 * Math.sin(p.getX(k) * 40)), p.getZ(k) * 1.15);
      const rgb = new Float32Array(p.count * 3), low = new T.Color(0x3f7a33), high = new T.Color(0xb6dd62), tint = new T.Color();
      for (let k = 0; k < p.count; k++) tint.copy(low).lerp(high, Math.min(1, Math.max(0, p.getY(k)))).toArray(rgb, k * 3);
      g.setAttribute("color", new T.BufferAttribute(rgb, 3));
      g.computeVertexNormals();
      b.add(new T.Mesh(g));
    }, 0, 0, (j - (n - 1) / 2) * 3, [w / 10, 1.25, 1], 0, pick([0xffffff, 0xeaf6d0, 0xd9efc4], i + j), 7, 0);
}

export function clockTower(a, sign) {
  box(a, 0xf6f2ea, 0, 7.4, 0, 5.4, 16.8, 5.4);
  for (const y of [1, 5.4, 9.8]) box(a, blue, 0, y, 0, 5.8, .5, 5.8);
  for (const s of both) for (const t of both) box(a, blue, s * 2.6, 7.4, t * 2.6, .7, 16.6, .7);
  box(a, 0x274a8c, 0, 17.6, 0, 7.6, 6, 7.6);
  for (const k of [0, 1, 2, 3]) {
    const face = group(a);
    face.rotation.y = k * Math.PI / 2;
    clock(face, 0, 17.7, -4, 2.3);
  }
  eave(a, 20.6, 11.6, 11.6, 3.2);
  luminous(bulb(a, gold, 0, 24.3, 0, .7));
  sign(a, "HAPPY HOUR", 0, 12.4, -2.8, 5, 1.6, "#d3213a");
}

// White pits with a blue fascia, and the triangular tower beside them.
export function garage(a, i, w = 14) {
  box(a, 0xf4f6f8, 0, 3.8, 7, w, 10, 12);
  box(a, 0x232c3e, 0, 2.1, .9, w - .3, 4.2, .4);
  for (const x of [-1, 0, 1]) {
    box(a, pick([red, white, blue, gold, mint, pink], i * 3 + x + 1), x * w / 3, 4.7, .7, w / 3 - .3, .8, .5);
    for (const s of both) box(a, 0xdfe6ec, x * w / 3 + s * (w / 6 - .15), 2.1, .7, .3, 4.2, .6);
  }
  box(a, white, 0, 5.4, -.6, w, .4, 3.4);
  box(a, 0x3a6f97, 0, 7.2, .9, w - .4, 2.7, .3);
  for (let k = 0; k <= 5; k++) box(a, white, (k / 5 - .5) * w, 7.2, .7, .18, 2.8, .2);
  fans(a, 0, 5.6, -.8, i, w / 10.4);
  box(a, white, 0, 6.6, -2.2, w, .12, .1);
  box(a, i % 2 ? red : blue, 0, 9.5, 5.4, w, .9, 16);
  box(a, white, 0, 10.05, 5.4, w, .3, 16.4);
}
export function delta(a, sign) {
  box(a, 0xf4f6f8, 0, 9, 0, 7, 20, 7);
  for (const y of [5, 9, 13]) box(a, 0x3a6f97, 0, y, 0, 7.3, 1.9, 7.3);
  prop(a, "delta", b => {
    const g = new T.CylinderGeometry(9, 7, 4.4, 3);
    b.add(new T.Mesh(g, new T.MeshLambertMaterial({ color: 0x3a6f97 })));
    b.add(new T.Mesh(new T.CylinderGeometry(9.8, 9.6, .8, 3).translate(0, 2.6, 0), new T.MeshLambertMaterial({ color: red })));
    b.add(new T.Mesh(new T.CylinderGeometry(7.4, 7, .8, 3).translate(0, -2.5, 0), new T.MeshLambertMaterial({ color: white })));
    cyl(b, steel, 0, 6, 0, .2, 7);
    bulb(b, red, 0, 9.6, 0, .5);
  }, 0, 21, 0, 1, Math.PI, 0xffffff, 8, .05);
  sign(a, "RACE CONTROL", 0, 16.2, -3.7, 6.4, 1.4, "#274a8c");
}

// A half tyre straddles the road. Tread blocks wrap over the crown.
export function tyreArch(a, sign) {
  const r = 11.4, n = 26;
  for (let i = 0; i < n; i++) {
    const t = Math.PI * i / n, u = Math.PI * (i + 1) / n, p = (q, k, z) => [Math.cos(q) * k, Math.sin(q) * k * .92, z];
    beam(a, 0x232733, ...p(t, r, 0), ...p(u, r, 0), 3.2);
    beam(a, 0x2f3543, ...p(t, r + 1.5, 0), ...p(u, r + 1.5, 0), 2.6);
    for (const z of both) {
      beam(a, i % 6 < 3 ? gold : white, ...p(t, r + .5, z * 1.7), ...p(u, r + .5, z * 1.7), .62);
      if (i % 2) box(a, 0x15181f, ...p(t + .05, r + 2.6, z * .8), 1, .9, 1).rotation.z = t;
    }
  }
  for (const s of both) box(a, 0xc7ced8, s * (r + .4), .2, 0, 5, 1.4, 5);
  sign(a, "ROUND & ROUND", 0, 11.6, -2.05, 11, 1.9, "#c42a34");
}

export function petals(a, animate, i, r = 4) {
  const swirl = group(a, 0, 3.4, 0);
  prop(swirl, "petals", b => {
    for (let k = 0; k < 26; k++) {
      const t = k * 2.4, q = 2 + 5 * chance(k);
      const o = box(b, k % 3 ? 0xffc3d5 : 0xffeaf1, q * Math.cos(t), 4.4 * chance(k + 9) - 2.4, q * Math.sin(t), .3, .05, .22);
      o.rotation.set(k, k * 2, k * .7);
    }
  }, 0, 0, 0, r / 4, i, 0xffffff, 4, 0);
  moving(swirl, "carousel");
  animate.push(t => swirl.rotation.y = -t * .44);
}

export const gallery = {
  wheel, coaster, carousel: (a, s, t) => { carousel(a, t); teacups(group(a, 24, 0, 0), t); },
  tower: (a, s, t) => { dropTower(a, s, t); swingShip(group(a, 18, 0, 0), t); },
  torii: a => { torii(a, 1); pagoda(group(a, 18, 0, 4)); },
  tea: a => { teaHouse(a); teaRows(group(a, 20, 0, 0), 14, 6, 0); },
  carp: (a, s, t) => { carp(a, t); carp(group(a, 10, 0, 0), t, 1); lanternString(group(a, 26, 0, 0), 8, 6); },
  stalls: (a, s) => { for (let i = 0; i < 4; i++) stall(group(a, i * 9, 0, 0), i, s); },
  clockTower, pits: (a, s) => { for (let i = 0; i < 4; i++) garage(group(a, i * 14, 0, 0), i); delta(group(a, 64, 0, 4), s); },
  tyreArch, petals: (a, s, t) => petals(a, t, 0),
};
