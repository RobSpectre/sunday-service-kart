// Shared craft for the four cities. The front of a facade faces local -Z.
// Keep the base of every substantial structure a box or a cylinder so that
// the native solid exporter measures its actual, transformed footprint.
import * as T from "three";
import { box, cyl, ball, group, luminous, batch } from "./scenery-parts.js";
import { surface } from "./detail.js";
import { beam } from "./landmark-parts.js";

export const ink = 0x1b2c48, glass = 0x2c5773, snow = 0xfff7df, gold = 0xfdb945;
export const green = 0x247870, slate = 0x35405b;
export const both = [-1, 1], tau = Math.PI * 2;
export const lit = (...args) => luminous(box(...args));

// Isolate the moving geometry before static batching. Its anchor carries
// the pivot and local Z axis to Unity. The rest of the landmark stays
// attached to the ground, including its structural collision volumes.
export function moving(a, motion) {
  const parts = group();
  for (const child of [...a.children]) parts.add(child);
  batch(parts, surface);
  a.add(parts);
  a.userData.motion = motion;
}

// Centreline structures are already built to the desktop deck width.
export function portal(world, route, d) {
  const { pos, yaw } = route.frame(d);
  const a = group(world);
  a.position.copy(pos);
  a.rotation.y = yaw;
  return a;
}

export function cap(a, c, x, y, z, width, height, depth = width) {
  const t = box(a, c, x, y + height / 2, z, width / Math.SQRT2, height, depth / Math.SQRT2);
  t.userData.shape = "spire";
  return t;
}

export function gable(a, color, x, y, z, w, h, d) {
  const shape = new T.Shape();
  shape.moveTo(-w / 2, 0);
  shape.lineTo(0, h);
  shape.lineTo(w / 2, 0);
  shape.closePath();
  const roof = new T.Mesh(new T.ExtrudeGeometry(shape, { depth: d, bevelEnabled: false }),
    new T.MeshLambertMaterial({ color }));
  roof.position.set(x, y, z - d / 2);
  a.add(roof);
}

export function churchCross(a, x, y, z, r) {
  cyl(a, gold, x, y + r, z, .1 * r, 2.4 * r);
  box(a, gold, x, y + 1.48 * r, z, 1.32 * r, .17 * r, .18 * r);
  ball(a, gold, x, y, z, .35 * r);
}

// Recessed front plane, stepped cornices and inset windows. Tint a different
// row at street level for shopfront glazing and colonnades.
export function house(a, wall, w, h, d, bays, floors, trim = snow, window = glass) {
  box(a, wall, 0, h / 2 - 1, 0, w, h + 2, d);
  for (const y of [1, h - 1.2, h]) box(a, trim, 0, y, 0, w + .48, .5, d + .6);
  const px = w / bays, py = (h - 2.4) / floors;
  for (let j = 0; j < floors; j++) {
    const y = 1 + (j + .5) * py;
    for (let i = 0; i < bays; i++) {
      const x = (i - (bays - 1) / 2) * px;
      box(a, window, x, y, -d * .5, px * .54, py * .72, .34);
      box(a, trim, x, y - py * .37, -d * .5, px * .68, .21, .72);
      box(a, trim, x, y, -d * .5 - .18, .13, py * .7, .09);
      box(a, trim, x, y + .17 * py, -d * .5 - .18, px * .54, .12, .09);
    }
    // The chase camera sees the ends of buildings down the block well
    // before their fronts. Continue the cornice and sash rhythm around them.
    const count = Math.max(2, Math.min(6, Math.round(d / px)));
    const pitch = d / count;
    for (const s of both) {
      for (let k = 0; k < count; k++) {
        const z = (k - (count - 1) / 2) * pitch;
        box(a, window, s * w / 2, y, z, .31, .69 * py, .46 * pitch);
        box(a, trim, s * w / 2, y - py * .36, z, .7, .21, .58 * pitch);
        box(a, trim, s * (w / 2 + .17), y + py * .13, z, .12, .14, .46 * pitch);
      }
      box(a, trim, s * w / 2, y, -d / 2, .49, .94 * py, .48);
    }
  }
}

export function colonnade(a, paint, x, y, z, w, h, count) {
  const radius = Math.min(.92, w / count * .215);
  for (let i = 0; i < count; i++) {
    const u = x + w * (i / (count - 1) - .5);
    cyl(a, paint, u, y + h / 2, z, radius, h, "y", radius * .83);
    for (const v of [.4, h - .4]) box(a, paint, u, y + v, z, radius * 2.8, .85, radius * 2.8);
  }
  box(a, paint, x, y + h + .52, z, w + radius * 4, 1.23, radius * 3.5);
}

// A dial with readable individual markers even at oblique angles.
export function clock(a, x, y, z, r, astronomical = false) {
  const face = group(a, x, y, z);
  const disc = (color, size, depth) => cyl(face, color, 0, 0, -depth, size * r, .22, "z");
  disc(ink, 1.13, 0);
  disc(gold, 1.06, .1);
  luminous(disc(astronomical ? 0x142a4c : 0xfff9d8, 1, .22));
  if (astronomical) {
    disc(0x257dae, .76, .36);
    disc(0xe76346, .57, .45);
    disc(0x193052, .51, .56);
    disc(gold, .38, .68);
  }
  for (let i = 0; i < 60; i++) {
    const m = group(face);
    m.rotation.z = tau * i / 60;
    box(m, astronomical ? gold : ink, 0, (i % 5 ? .93 : .86) * r, -.56,
      i % 5 ? .08 : .25, (i % 5 ? .08 : .2) * r, .11);
  }
  for (const [angle, length] of [[-.85, .56], [1.12, .83]]) {
    const arm = group(face);
    arm.rotation.z = angle;
    box(arm, astronomical ? snow : ink, 0, r * length * .44, -.92, .33, r * length, .15);
  }
  ball(face, gold, 0, 0, -1, r * .11);
}

// Actual vault through the gate, with a continuous lining and stone trim.
export function arch(a, paint, trim, spring, rise, depth, r = 14.7) {
  const xy = t => [-r * Math.cos(t), spring + rise * Math.sin(t)];
  const shape = new T.Shape();
  shape.moveTo(-r, spring + rise + 1.4);
  for (let i = 0; i <= 24; i++) shape.lineTo(...xy(i * Math.PI / 24));
  shape.lineTo(r, spring + rise + 1.4);
  const g = new T.ExtrudeGeometry(shape, { depth, bevelEnabled: false });
  g.translate(0, 0, -depth / 2);
  a.add(new T.Mesh(g, new T.MeshLambertMaterial({ color: paint })));
  for (const s of both) {
    const z = s * (depth / 2 + .18);
    for (let i = 0; i < 24; i++) {
      const [x, y] = xy(i * Math.PI / 24), [u, v] = xy((i + 1) * Math.PI / 24);
      beam(a, i % 3 ? trim : snow, x, y, z, u, v, z, 1.03);
    }
  }
}

export function portico(a, color, w, h, d) {
  colonnade(a, color, 0, 0, -d, w, h, 8);
  gable(a, color, 0, h + 1, -d + 2, w + 3.3, 5, 7.4);
  for (const s of both) beam(a, snow, s * (w / 2 + 1.7), h + 1, -d - 1.85, 0, h + 6, -d - 1.85, .57);
  for (let j = 0; j < 3; j++) box(a, color, 0, j * .31, -d + 1, w + 4 - j * .47, .52, 8 - j);
}
