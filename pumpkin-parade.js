// A twilight festival for the pumpkin-shaped circuit. Reuse the same
// pumpkins, houses and balloons in the clubhouse and on the actual road.
import * as T from "three";
import { group, box, cyl, ball, luminous, foliage } from "./scenery-parts.js";
import { moving, lit } from "./cosmo-parts.js";
import { beam } from "./landmark-parts.js";
import { spectators } from "./scenery.js";
import { dressParade } from "./pumpkin-park.js";

const tau = Math.PI * 2, both = [-1, 1];
const ink = 0x2d194b, grape = 0x583089, plum = 0x783a8b, lilac = 0xb986ff;
const orange = 0xff8021, ember = 0xec5522, sun = 0xffb73b, honey = 0xffe879;
const cream = 0xffedcc, white = 0xfff8ef, cocoa = 0x732f35, cedar = 0xbe6942;
const blush = 0xff7681, red = 0xdc325b, blue = 0x364291;
const mint = 0x41ded1, pine = 0x107873, grass = 0x68ae41;
const lanterns = [honey, orange, blush, honey, mint, lilac];
const walls = [0xe06b49, 0xffba50, 0x599cb4, 0xd47693, 0x7cbca8, 0xbd75b4];
const glow = (...args) => luminous(pebble(...args));
const light = (...args) => luminous(beam(...args));

// A fluted shell with ten broad ribs. A hint of yellow along the crown
// catches the lantern light, with darker grooves and a dimple at the stem.
function gourdShell(sides, rows) {
  const g = new T.SphereGeometry(1, sides, rows);
  const p = g.attributes.position;
  const paint = new Float32Array(p.count * 3);
  for (let i = 0; i < p.count; i++) {
    const x = p.getX(i), y = p.getY(i), z = p.getZ(i);
    const rib = .5 + .5 * Math.cos(10 * Math.atan2(x, z));
    const r = (1 - .085 * rib ** 2) * (1 + .31 * y * y);
    p.setXYZ(i, x * r, .91 * y * (1 - .17 * y ** 12), z * r);
    const shade = (1 - .26 * rib ** 2) * (.86 + y * .13);
    paint[i * 3] = shade;
    paint[i * 3 + 1] = shade * (.7 + .28 * y);
    paint[i * 3 + 2] = .68;
  }
  g.setAttribute("color", new T.BufferAttribute(paint, 3));
  g.computeVertexNormals();
  return g;
}
const shell = gourdShell(50, 16);
const patch = gourdShell(20, 5);
function unpainted(g) {
  const neutral = new Float32Array(g.attributes.position.count * 3).fill(1);
  g.setAttribute("color", new T.BufferAttribute(neutral, 3));
  return g;
}
const bead = unpainted(new T.SphereGeometry(1, 8, 5));
const spark = unpainted(new T.OctahedronGeometry(1));
const roof = unpainted(new T.CylinderGeometry(1, 1, 1, 3)
  .rotateX(-Math.PI / 2).translate(0, .5, 0).scale(1 / Math.sqrt(3), 2 / 3, 1));
function pebble(a, color, x, y, z, r, h = r, d = r) {
  return foliage(a, color, bead, x, y, z, r, h, d);
}
// Thousands of pinpoints on fence tops and strings. Give each one an
// eight-triangle silhouette, reserving the round globes for hero models.
function bulb(a, color, x, y, z, r, h = r, d = r) {
  return luminous(foliage(a, color, spark, x, y, z, r, h, d));
}

function smile(a, litFace = false) {
  for (const s of both) {
    const x = s * .347;
    pebble(a, ink, x, .125, -.947, .115, .155, .05);
    if (litFace) glow(a, honey, x, .125, -.97, .097, .132, .036);
    glow(a, white, x + .026, .191, -1.002, .034, .039, .018);
    glow(a, blush, s * .524, -.095, -.829, .131, .067, .045).rotation.y = -s * .55;
  }
  function lip(t) { return [t * .254, -.244 + .135 * t * t, -.983 + .052 * t * t]; }
  for (let i = -4; i < 4; i++) {
    const l = lip(i / 4), r = lip((i + 1) / 4);
    if (litFace) light(a, honey, ...l, ...r, .055);
    else beam(a, ink, ...l, ...r, .048);
  }
  return a;
}

function leaf(a, x, y, z, r, tilt, color) {
  const g = group(a, x, y, z);
  g.scale.setScalar(r);
  g.rotation.z = tilt;
  pebble(g, color, 0, .62, 0, .355, .689, .124);
  box(g, pine, 0, .44, -.112, .068, .95, .052);
  return g;
}

// Model origins rest on the ground, with the front facing local -Z.
export function pumpkin(size = 1, happy = true, litFace = false) {
  const a = group(), g = group(a, 0, .816, 0);
  a.scale.setScalar(size);
  foliage(g, 0xffa237, happy && size > 1.5 ? shell : patch, 0, 0, 0, 1, 1, 1);
  if (happy) {
    smile(g, litFace);
    leaf(g, .03, .845, -.09, .46, -1.32, grass);
    leaf(g, -.07, .772, -.09, .39, 1.14, pine);
  }
  const stem = happy && size > 1.5 ?
    cyl(g, cocoa, -.072, .939, -.006, .117, .482, "y", .092) :
    box(g, cocoa, -.072, .939, -.006, .209, .482, .209);
  stem.rotation.z = .31;
  return a;
}

function place(a, object, x, y, z) {
  a.add(object);
  object.position.set(x, y, z);
  return object;
}

export function pumpkinBalloon() {
  const a = group();
  box(a, cocoa, 0, 1.45, 0, 5.3, 2.9, 4.6);
  for (let i = 0; i < 5; i++)
    box(a, i % 2 ? cedar : sun, 0, .4 + i * .61, 0, 5.59, .53, 4.82);
  box(a, pine, 0, 3.1, 0, 6, .51, 5.18);
  for (const s of both) {
    for (const z of [-2.06, 2.06])
      beam(a, cream, s * 2.49, 3.29, z, s * 4.87, 12.8, z * 1.8, .194);
    glow(a, honey, 2.56 * s, 3.24, -2.36, .61);
  }
  cyl(a, pine, 0, 10, 0, 3.71, 2.1, "y", 5.15);
  luminous(cyl(a, honey, 0, 9.69, 0, 4.1, .63, "y", 4.55));
  place(a, pumpkin(10.25, true, true), 0, 9.55, 0);
  return a;
}

function floatBase(a, radius, color) {
  for (const s of both) {
    for (const side of both) {
      const x = radius * .78 * s, z = radius * .56 * side;
      cyl(a, ink, x, 1.9, z, 1.94, 1.31, "x");
      cyl(a, sun, x + .68 * s, 1.9, z, 1.36, .26, "x");
      bulb(a, honey, x + .88 * s, 1.9, z, .42);
    }
  }
  cyl(a, grape, 0, 3.28, 0, radius, 2.52);
  cyl(a, color, 0, 4.84, 0, radius * 1.03, 1.03);
  luminous(cyl(a, sun, 0, 2.82, 0, radius * 1.015, .41));
  for (let i = 0; i < 24; i++) {
    const x = Math.sin(tau * i / 24) * radius, z = Math.cos(tau * i / 24) * radius;
    bulb(a, i % 2 ? cream : honey, x, 4.22, z, .45);
  }
}

function peppermint(a, x, y, z, r, color = red) {
  const g = group(a, x, y, z);
  g.scale.setScalar(r);
  cyl(g, cream, 0, 0, 0, 1, .37, "z");
  for (let j = 0; j < 9; j++) {
    const beam = group(g);
    beam.rotation.z = j * tau / 9;
    box(beam, color, 0, .63, -.21, .271, .671, .152).rotation.z = -.28;
  }
  glow(g, honey, 0, 0, -.24, .329, .329, .133);
  return g;
}

export function pumpkinKing() {
  const a = group();
  floatBase(a, 10.7, plum);
  place(a, pumpkin(10.21), 0, 5.19, 0);
  const crown = group(a, -1, 21, -.21);
  crown.rotation.z = .14;
  cyl(crown, sun, 0, .58, 0, 4.75, 2.58, "y", 5.02);
  luminous(cyl(crown, honey, 0, -.28, 0, 4.99, .38));
  for (let i = 0; i < 8; i++) {
    const tooth = group(crown);
    tooth.rotation.y = i * tau / 8;
    box(tooth, sun, 0, 1.9, -4.12, 2.94, 2.94, 1.42).rotation.z = Math.PI / 4;
    glow(tooth, honey, 0, 4, -4.12, .51);
    ball(tooth, i % 2 ? mint : red, 0, 1.07, -4.9, .6, .73, .39);
  }
  for (const s of both) {
    ball(a, mint, s * 2.05, 7.41, -8.37, 2.59, 2.16, 1).rotation.z = s * .41;
    for (const t of both)
      bulb(a, cream, s * 2.94, 7.62 + .76 * t, -9.24, .29);
    ball(a, orange, s * 9.54, 10.24, -.68, 2.36, 2.53, 2.1);
  }
  ball(a, pine, 0, 7.4, -8.92, 1.47);
  // The candy sceptre is a giant striped lollipop.
  beam(a, cream, 10.2, 8.28, -3, 14.2, 20.2, -3, .71);
  ball(a, orange, 10.5, 10.2, -2.84, 1.69, 1.61, 1.63);
  ball(a, orange, 9.78, 10.92, -3.86, .76, .87, .72);
  peppermint(a, 14.2, 20.2, -3, 3.93);
  return a;
}

function windowPane(a, x, y, z, w, h, on) {
  box(a, ink, x, y, z, w + .5, h + .54, .27);
  lit(a, on ? honey : 0x9b74da, x, y, z - .15, w, h, .22);
  box(a, cream, x, y, z - .29, .13, h, .16);
  box(a, cream, x, y + .23, z - .29, w, .14, .16);
  box(a, cream, x, y - h * .5 - .13, z - .29, w + .72, .29, .64);
}

function gable(a, x, y, z, width, rise, depth, trim) {
  const angle = Math.atan2(rise, width / 2);
  foliage(a, trim, roof, x, y, z, width, rise, depth);
  for (const s of both) {
    box(a, ink, x + s * width / 4, y + rise / 2, z,
      Math.hypot(width / 2, rise) + 1.49, .64, depth + 1.34).rotation.z = -s * angle;
    const front = z - depth / 2 - .8;
    beam(a, cream, x, y + rise + .26, front, x + s * width * .55, y - .21, front, .53);
    for (let i = 0; i < 7; i++) {
      let t = i / 7;
      bulb(a, lanterns[i % lanterns.length], x + width * s * t * .54,
        y + rise * (1 - t) - .36, front - .16, .211);
    }
  }
}

export function candyCottage(tint = 0xac549c) {
  const a = group();
  box(a, tint, 0, 4, 0, 15, 11.2, 11);
  box(a, cream, 0, .42, 0, 15.47, .9, 11.38);
  box(a, cream, 0, 9.6, 0, 15.56, .56, 11.54);
  box(a, cocoa, 4.73, 10.77, 3.59, 1.95, 7.1, 1.93);
  box(a, cream, 4.73, 14.08, 3.59, 2.5, .6, 2.5);
  gable(a, 0, 9.8, 0, 15, 5.33, 11.5, tint);
  windowPane(a, 0, 11.72, -5.83, 2.28, 2.22, true);
  for (const s of both) {
    const wall = group(a, s * 7.55, 0, 0);
    wall.rotation.y = -s * Math.PI / 2;
    for (const t of both) {
      windowPane(wall, t * 2.43, 7.53, 0, 2.42, 2.55, t > 0);
      windowPane(wall, t * 2.43, 3.21, 0, 2.72, 3.32, true);
    }
    windowPane(a, s * 4.36, 7.48, -5.57, 2.83, 2.45, true);
    windowPane(a, s * 4.72, 3.24, -5.57, 2.54, 3.1, true);
    box(a, cream, s * 7.43, 5.06, -5.44, .45, 9.44, .48);
    cyl(a, cream, s * 2.43, 2.92, -8.14, .285, 5.2);
    box(a, cocoa, s * 2.43, 1.08, -8.14, .84, 1.73, .84);
    bulb(a, honey, s * 2.25, 3.91, -5.91, .385, .62, .385);
  }
  box(a, ink, 0, 2.9, -5.77, 3.41, 4.89, .46);
  box(a, pine, 0, 2.81, -6, 2.92, 4.38, .37);
  glow(a, honey, 0, 3.84, -6.21, .72, .66, .16);
  ball(a, sun, -.93, 2.55, -6.22, .183);
  gable(a, 0, 5.14, -7.19, 6.19, 2.6, 3.29, cream);
  for (let i = 0; i < 3; i++)
    box(a, cedar, 0, .24 * i, -8.72 + i * .69, 4.49, .38, 2.1);
  place(a, pumpkin(1.16, true, true), 3.59, .03, -7.29);
  place(a, pumpkin(.82, false), -3.29, .09, -7.26);
  return a;
}

function cable(a, width, height, dip, count, size) {
  function point(i) {
    const t = i / count * 2 - 1;
    return [width * t / 2, height - dip * (1 - t * t), 0];
  }
  for (let i = 0; i < count; i++) {
    beam(a, ink, ...point(i), ...point(i + 1), size * .19);
    const [x, y] = point(i + .5);
    box(a, cocoa, x, y - size * .4, 0, size * .68, size, size * .68);
    bulb(a, lanterns[i % 6], x, y - size * 1.56, 0, size, size * 1.19, size);
  }
}

function streetLights(a, large) {
  const half = 9.78, h = large ? 13.9 : 11.8;
  for (const s of both) {
    const x = s * half;
    cyl(a, plum, x, h / 2, 0, .157, h + .6);
    for (const y of [1.9, 6, h - .6])
      luminous(cyl(a, orange, x, y, 0, .184, .49));
    bulb(a, honey, x, h + .52, 0, .6);
  }
  cable(a, 2 * half, h, large ? 2.3 : 1.46, 21, .219);
  if (large) {
    for (const s of both)
      place(a, pumpkin(1.24, true, true), s * 6.6, h - 3.62, 0);
  }
}

function candyDancer(a, index, animate) {
  floatBase(a, 6.1, index % 2 ? mint : sun);
  const topper = group(a, 0, 11, -.2);
  if (index % 2 === 0) {
    ball(topper, cream, 0, 0, 0, 5.36, 5.7, 5.36);
    smile(group(topper, 0, .31, -.31)).scale.setScalar(5.21);
    for (let i = 0; i < 9; i++) {
      const p = group(topper);
      p.rotation.y = i * tau / 9;
      ball(p, cream, 0, -3.4, 3.19, 1.58, 1.73, 1.46);
    }
    for (const s of both)
      ball(topper, cream, s * 5.27, .27, 0, 1.13, 2.22, 1.26).rotation.z = -s * .79;
    cyl(topper, grape, 0, 5.2, 0, 4.49, .56);
    cyl(topper, plum, 0, 7.3, 0, 3.33, 4.61, "y", .15);
    luminous(cyl(topper, sun, 0, 6.12, 0, 2.93, .62, "y", 2.54));
    glow(topper, honey, 0, 9.72, 0, .62);
  } else {
    for (const s of both) {
      const candy = group(topper, 0, -2, 0);
      candy.rotation.z = -s * .51;
      cyl(candy, cream, 0, 2.9, 0, .29, 8.65);
      peppermint(candy, 0, 7.15, 0, 3.26, s > 0 ? red : mint);
    }
    place(topper, pumpkin(3.77), 0, -4.61, -1.54);
  }
  moving(topper, "balloon");
  animate.push(t => topper.position.y = 11 + 1.44 * Math.sin(.93 * t + index));
}

function cinnamonMill(a, animate, sign) {
  box(a, ember, 0, 6.41, 0, 21, 16.82, 19.4);
  box(a, cream, 0, 1.2, 0, 21.6, 2.9, 20.1);
  for (const s of both) {
    box(a, cedar, 6.82 * s, 5.52, -9.86, 5.4, 8.23, .46);
    for (const t of both)
      beam(a, cream, s * 6.8 - 2.62 * t, 1.52, -10.28, s * 6.8 + 2.62 * t, 9.41, -10.28, .32);
    windowPane(a, 2.16 * s, 5.71, -9.92, 2.42, 4, true);
  }
  sign(a,"CINNAMON MILL",0,12,-9.9,18,3.41,"#a53151");
  cyl(a, cocoa, 0, 15, 0, 14.21, 1.76);
  cyl(a, cream, 0, 21.4, 0, 9.43, 13, "y", 6.14);
  for (const h of [17, 24.61]) cyl(a, red, 0, h, 0, 9.51 - (h - 15) * .247, 1.23);
  cyl(a, ink, 0, 31, 0, 7.78, 7.28, "y", .23);
  bulb(a, honey, 0, 34.62, 0, 1.07);
  cyl(a, plum, 0, 25, -8.12, 1.71, 9.62, "z");
  const blades = group(a, 0, 25, -13.21);
  for (let i = 0; i < 4; i++) {
    const blade = group(blades);
    blade.rotation.z = i * tau / 4;
    box(blade, cocoa, 0, 9, 0, .68, 18, .82);
    for (let n = 0; n < 8; n++)
      box(blade, n % 2 ? cream : red, 1.71, n * 1.47 + 6.67, 0, 3.75, 1.39, .49);
    light(blade, honey, 3.6, 6, -.36, 3.6, 17.81, -.36, .18);
    glow(blade, honey, 0, 18, 0, .61);
  }
  peppermint(blades, 0, 0, -.66, 3.29);
  moving(blades, "spinner");
  animate.push(t => blades.rotation.z = t * .85);
}

function bale(a, x, y, z) {
  box(a, 0xc98630, x, y + 1.11, z, 4.83, 2.22, 2.71);
  for (const h of [.16, 1.4, 2.01])
    box(a, 0xf1b33f, x, h + y, z, 4.83, .26, 2.78);
  for (const s of both)
    box(a, 0x905534, x + 1.41 * s, y + 1.13, z, .15, 2.31, 2.89);
}

function hayrack(a) {
  for (let i = -3; i <= 3; i++)
    for (let j = 0; j < 4 - Math.abs(i); j++) bale(a, i * 4.86, j * 2.22, 0);
  for (const s of both) place(a, pumpkin(2.21, true, true), s * 9.83, 4.47, -.47);
  place(a, pumpkin(6.54), 0, 8.38, 0);
  cyl(a, sun, 0, 18.73, 0, 7, .61);
  cyl(a, sun, 0, 20.43, 0, 4.41, 3.32, "y", 3.5);
  cyl(a, red, 0, 19.56, 0, 4.39, .87, "y", 4.19);
  leaf(a, 3.6, 18.91, -.53, 2.13, -.63, pine);
}

function carousel(a, animate) {
  cyl(a, plum, 0, .27, 0, 16, 3.6);
  cyl(a, sun, 0, 2.18, 0, 16.83, .61);
  cyl(a, grape, 0, 8, 0, 3.6, 14);
  for (let j = 0; j < 7; j++)
    cyl(a, j % 2 ? red : cream, 0, 3.4 + j * 1.76, 0, 3.68, 1.79);
  const spindle = group(a);
  for (let i = 0; i < 8; i++) {
    const bay = group(spindle);
    bay.rotation.y = i * tau / 8;
    cyl(bay, honey, 11.43, 9, 0, .31, 14.2);
    place(bay, pumpkin(3.4, true, !!(i % 2)), 11.43, 3.22 + (i % 2) * 1.93, 0);
    const tile = group(a);
    tile.rotation.y = i * tau / 8;
    box(tile, i % 2 ? cream : red, 9, 17.16, 0, 18.84, 1.16, 7.32).rotation.z = -.34;
    bulb(tile, honey, 17.19, 13.57, 0, .93);
    peppermint(tile, 0, 14.31, -16.42, 1.65, i % 2 ? red : mint);
  }
  cyl(a, plum, 0, 14.49, 0, 17.88, 1.82);
  cyl(a, red, 0, 17.38, 0, 17.94, 6.04, "y", 1.63);
  place(a, pumpkin(4.62, true, true), 0, 19.62, 0);
  moving(spindle, "carousel");
  animate.push(t => spindle.rotation.y = -t * .44);
}

function awning(a, sign, name, tint) {
  box(a, cedar, 0, 2.07, 0, 13, 5.1, 6.1);
  box(a, cream, 0, 4.38, 0, 13.88, .41, 6.72);
  box(a, cocoa, 0, 5.77, 2.41, 13, 4.1, 1);
  for (const s of both) box(a, cream, s * 6.19, 6.48, -2.72, .38, 4.84, .38);
  for (let j = -5; j <= 5; j++) {
    const x = j * 1.29;
    box(a, j % 2 ? tint : cream, x, 8.61, -.48, 1.34, .47, 8.48).rotation.x = -.19;
    pebble(a, j % 2 ? tint : cream, x, 7.63, -4.49, .652, .79, .53);
    bulb(a, honey, x, 6.71, -4.51, .19);
    const kind = j < -1 ? sun : j < 2 ? red : grass;
    pebble(a, kind, x * .85, 4.93, -2.89, .51);
  }
  sign(a, name, 0, 2.45, -3.17, 11.68, 3.61, "#6f285d");
}

function balloonBarn(a, sign) {
  box(a, red, 0, 6.43, 0, 32, 17.16, 18);
  gable(a, 0, 14.93, 0, 32, 9.64, 18, ember);
  for (const s of both) {
    const panel = group(a, s * 6, 0, -9.42);
    box(panel, cocoa, 0, 5.87, 0, 11.66, 11.74, .67);
    for (const t of both) {
      beam(panel, cream, -5.76 * t, .18, -.48, 5.76 * t, 11.51, -.48, .31);
      box(panel, cream, t * 5.81, 5.88, -.38, .42, 11.88, .57);
    }
    windowPane(a, s * 8, 16.77, -9.3, 2.31, 2.31, true);
    cyl(a, cream, s * 21, 9.76, 3, 4.69, 21.81);
    cyl(a, plum, s * 21, 22.81, 3, 5.23, 4.43, "y", .29);
    luminous(cyl(a, sun, s * 21, 19.06, 3, 4.76, .44));
  }
  box(a, cream, 0, 11.88, -9.51, 24.3, .57, 1.21);
  sign(a, "BALLOON BARN", 0, 13.72, -9.76, 23.5, 3.01, "#203d64");
  peppermint(a, 0, 19.27, -9.54, 3.32, mint);
}

// A mix of cider apples, hanging lanterns and little amber fireflies.
// The outer groves use the same tree with the secondary details removed.
function maple(a, index, kind) {
  const tint = [0xcd5033, 0xe69730, 0xd7465e, 0xf78038, 0x7d6293];
  const color = kind === "apple" ? 0x549a44 : kind === "firefly" ? pine : tint[index % 5];
  cyl(a, cocoa, 0, 2.7, 0, .61, 7.36, "y", .38);
  for (const s of both) {
    beam(a, cocoa, 0, 3.42, 0, 2.31 * s, 6.2, .31, .58);
    pebble(a, color, s * 2.22, 7.35, .71, 2.79, 3.35, 2.94);
  }
  pebble(a, color, .32, 8.11, -1.55, 3.91, 4.21, 3.63);
  pebble(a, color, -.28, 10.95, .29, 3.27, 3.52, 3.14);
  if (kind === "outer") return;
  for (let j = 0; j < 10; j++) {
    const t = tau * j / 10 + index;
    const x = 4.23 * Math.sin(t), z = 4.12 * Math.cos(t) - .51;
    const y = 6.46 + .49 * Math.cos(t * 2);
    if (kind === "apple") pebble(a, red, x, y, z, .46);
    else {
      box(a, cocoa, x, y - .31, z, .041, 2.1, .041);
      bulb(a, lanterns[j % 6], x, y - 1.31, z, .326, .51, .326);
      if (kind === "firefly") {
        bulb(a, honey, x * 1.68, y + 4.12 * Math.sin(t * 3), z * 1.68, .152);
        bulb(a, mint, x * 1.28, y - 2.64, z * 1.28, .117);
      }
    }
  }
}

function hayFence(a, index) {
  // One group for each panel, so a roadside pickup can open the fence.
  for (const z of [-5.86, 0]) {
    const panel = group(a, 0, 0, z);
    box(panel, cocoa, 0, .86, 0, .191, 1.99, .191);
    bulb(panel, index % 2 ? honey : orange, 0, 1.87, 0, .267);
    for (const y of [.46, 1.31]) box(panel, cedar, 0, y, 2.93, .17, .19, 5.93);
    for (let j = 1; j < 5; j++)
      bulb(panel, lanterns[(j + index) % 6], 0, 1.35, j * 1.17, .127);
  }
}

function lanternPost(a, color) {
  box(a, grape, 0, 2.78, 0, .22, 5.86, .22);
  box(a, plum, 0, .65, 0, .64, 1.46, .64);
  luminous(cyl(a, color, 0, 6, 0, .61, 1.45));
  cyl(a, ink, 0, 6.97, 0, .86, .58, "y", .15);
  cyl(a, plum, 0, 5.36, 0, .77, .14);
  bulb(a, honey, 0, 7.3, 0, .25);
}

// A masonry walk between porch and fence. The surface carries soft pools
// of light in its vertex colours, without adding any real-time lights.
function lanternWalk(world, route, edge) {
  const material = new T.MeshLambertMaterial({vertexColors:true, side:T.DoubleSide});
  const stone = new T.Color(0x97646a), warm = new T.Color(0xffaa64);
  const tint = new T.Color();
  const lanes = [0, .41, 1.62, 3.57, 5.78, 6.33];
  for (const [start, end] of [[0, 475], [1262, 1736], [2530, route.length]]) {
    for (let d = start; d < end; d += 70) {
      const xyz = [], rgb = [], index = [];
      const n = Math.ceil(Math.min(end - d, 70)), stride = lanes.length;
      for (let i = 0; i <= n; i++) {
        const distance = Math.min(d + i, end);
        const {pos, side} = route.frame(distance);
        const glow = Math.pow(.5 + .5 * Math.cos((distance - 6) * tau / 11.5), 2);
        for (const s of both) {
          const from = xyz.length / 3;
          for (let j = 0; j < stride; j++) {
            const lane = s * (edge + lanes[j]);
            const x = pos.x + side.x * lane, z = pos.z + side.z * lane;
            xyz.push(x, route.height(x, z) - .052, z);
            tint.copy(stone).lerp(warm, .91 * glow * Math.exp(-((lanes[j] - 1.62) ** 2) * .34));
            if (j === 0 || j === stride - 1) tint.multiplyScalar(.61);
            rgb.push(tint.r, tint.g, tint.b);
            if (j && i) {
              const a = from + j, b = a - stride * 2;
              index.push(a - 1, a, b, b, b - 1, a - 1);
            }
          }
        }
      }
      const g = new T.BufferGeometry();
      g.setAttribute("position", new T.Float32BufferAttribute(xyz, 3));
      g.setAttribute("color", new T.Float32BufferAttribute(rgb, 3));
      g.setIndex(index);
      g.computeVertexNormals();
      world.add(new T.Mesh(g, material));
    }
  }
}

function shortcuts(route, at, sign) {
  for (const cut of route.cuts) {
    const cider = cut.name === "Cider Press";
    for (let i = 0; i < 3; i++) {
      const a = at(cut.start + (.32 + i * .18) * cut.span, 0, cut);
      cable(a, 16.6, 10.6, 1.4, 11, .241);
      for (const s of both) {
        const x = s * 8.3;
        box(a, cocoa, x, 5, 0, .31, 11.42, .31);
        if (cider) {
          pebble(a, red, x, 10.95, 0, 1.38);
          leaf(a, x, 11.9, 0, 1.24, -1, grass);
          bale(a, x + s * .8, -.51, 0);
        } else {
          glow(a, honey, x, 10.76, 0, .95, 1.46, .95);
          cyl(a, plum, x, 11.98, 0, 1, .58, "y", .35);
          place(a, pumpkin(1.79, true, true), x, 0, 0);
        }
      }
      if (i === 0) {
        box(a, cocoa, 0, 10.67, 0, 16.93, .43, .48);
        sign(a, cut.name.toUpperCase(), 0, 11.36, -.33, 13.3, 2.24,
          cider ? "#b0333d" : "#72307d");
      }
    }
  }
}

// The carnival has two clear scales. The main landmarks look towards the
// approaching player. Shops, fences and orchards follow the street edge.
export function pumpkinWorld({ world, route, at, sign, clear }) {
  const animate = [], plots = [];
  const nearBypass = (d, side) => route.cuts.some(c =>
    d > c.start - 18 && d < c.end + 18 && Math.sign(c.side) === side);
  function plot(d, lane, r, look = 0) {
    if (!clear(d, lane, r)) return null;
    const { x, z } = route.frame(d, lane).pos;
    if (plots.some(p => (p.x - x) ** 2 + (p.z - z) ** 2 < (p.r + r) ** 2)) return null;
    plots.push({ x, z, r });
    const a = at(d, lane);
    const eye = route.frame(d - look).pos;
    a.rotation.y = Math.atan2(x - eye.x, z - eye.z);
    return a;
  }
  function landmark(mark, lane, r, look = 46) {
    for (const shift of [0, 13, -13, 26, -26, 39]) {
      const a = plot(mark.d + shift, mark.side * lane, r, look);
      if (a) return a;
    }
    throw Error("Need more room for " + mark.name);
  }
  function balloon(d, lane, height, size) {
    const a = at(d, lane);
    delete a.userData.slope;
    const eye = route.frame(d - 67).pos;
    a.rotation.y = Math.atan2(a.position.x - eye.x, a.position.z - eye.z);
    const b = place(a, pumpkinBalloon(), 0, height, 0);
    b.scale.setScalar(size);
    moving(b, "balloon");
    animate.push(t => b.position.y = height + 1.44 * Math.sin(.93 * t + d));
  }
  for (const mark of route.landmarks) {
    const { d, side } = mark;
    switch (mark.name) {
      case "Candy Cottage": {
        const home = landmark(mark, 25, 12, 18);
        home.add(candyCottage());
        sign(home, "CANDY COTTAGE", 0, 9.44, -6.4, 12.65, 2, "#763688");
        break;
      }
      case "Maple Market":
        awning(landmark(mark, 24, 9, 16), sign, "MAPLE MARKET", plum);
        break;
      case "Pumpkin King Square": {
        const a = landmark(mark, 35, 22, 70);
        const king = pumpkinKing();
        king.scale.setScalar(1.18);
        a.add(king);
        for (const s of both) {
          const arm = plot(d + 46 * s, 27 * side, 11, 47);
          if (arm) candyDancer(arm, s === 1 ? 1 : 2, animate);
        }
        break;
      }
      case "Cider Cart":
        awning(landmark(mark, 24, 9, 18), sign, "FRESH CIDER", ember);
        break;
      case "Cinnamon Windmill":
        cinnamonMill(landmark(mark, 37, 24, 84), animate, sign);
        break;
      case "Hayrack Hill":
        hayrack(landmark(mark, 33, 19));
        break;
      case "Apple Orchard":
        awning(landmark(mark, 26, 9), sign, "APPLE PIE", red);
        break;
      case "Lantern Lane":
        for (const t of [-84, -52, -20, 12, 44, 76]) streetLights(at(d + t), false);
        break;
      case "Candy Carousel":
        carousel(landmark(mark, 39, 23, 67), animate);
        break;
      case "Costume Clubhouse": {
        const club = landmark(mark, 32, 19, 42);
        const cottage = candyCottage(walls[2]);
        cottage.scale.setScalar(1.46);
        club.add(cottage);
        sign(club,"COSTUME CLUB",0,14,-9.58,18.8,3.19,"#743198");
        for (const s of both)
          place(club, pumpkin(3.42, true, true), s * 12.23, .1, -8.92);
        break;
      }
      case "Pumpkin Patch": {
        const a = landmark(mark, 34, 19, 59);
        place(a, pumpkin(12, true, true), 0, 0, 0);
        for (const s of both) place(a, pumpkin(4.25), s * 11.57, 0, -6.28);
        break;
      }
      case "Firefly Grove":
        for (let j = -4; j <= 4; j++) {
          const a = plot(d + 11.78 * j, 21 * side, 5, 3);
          if (a) maple(a, j + 4, "firefly");
        }
        break;
      case "Pumpkin Balloon Barn":
        balloonBarn(landmark(mark, 44, 30, 72), sign);
        balloon(d - 28, 32 * side, 25, .91);
        balloon(d + 37, 52 * side, 10, 1.32);
        break;
      case "Taffy Trolley": {
        const a = landmark(mark, 26, 11);
        candyDancer(a, 1, animate);
        sign(a, "TAFFY", 0, 3.77, -6.53, 8.7, 2.49, "#b12257");
        for (const s of both) {
          const b = plot(d + 28 * s, 22 * side, 10, 26);
          if (b) candyDancer(b, s + 1, animate);
        }
        break;
      }
    }
  }

  const gate = at(0);
  // Compensate for the desktop adapter's wider arch. Bunting stretches,
  // but the jack-o'-lantern on top always keeps its round cheeks.
  const span = route.frame(0).pos.distanceTo(route.frame(0, 8.24).pos);
  lanternWalk(world, route, span + .15);
  shortcuts(route, at, sign);
  const mascot = place(gate, pumpkin(2.2, true, true), 0, 8.36, -.31);
  mascot.scale.x *= 8.24 / span;
  cable(group(gate, 0, 0, -.66), 17.19, 10.11, .6, 23, .183);
  for (const s of both)
    for (let i = 0; i < 9; i++) bulb(gate, lanterns[i % 6], s * 8, .83 * i + 1, -.4, .18);

  for (const d of [68, 172, 305, 481, 615, 1016, 1361, 1502, 1759, 1857, 2220, 2418, 2536, 2707])
    streetLights(at(d), d % 2 === 0);
  for (const [d, lane, height, size] of [[82, -36, 13, .89], [354, -44, 13, 1.21],
    [627, 66, 22, .76], [965, -44, 11, .79], [1352, -47, 13, 1.06],
    [1742, -41, 15, .89], [2188, 55, 23, .84], [2567, -46, 11, 1.06]])
    balloon(d, lane, height, size);

  // Reserve the cheering rows separately so the native build can animate
  // each spectator, while the browser batches the same figures together.
  for (let i = 0; i < 17; i++) {
    const d = [18, 55, 129, 208, 313, 395, 478, 699, 1071, 1354,
      1504, 1630, 1797, 2253, 2496, 2660, 2795][i];
    for (const s of i % 4 === 0 ? both : [i % 2 ? 1 : -1]) {
      const row = at(d, s * 16.3);
      if (s < 0) row.rotation.y += Math.PI;
      spectators(row, i, pebble);
    }
  }

  const fill = dressParade({ route, at, plot, clear, animate, nearBypass });

  for (let i = 0, d = 12; d < route.length; d += 23, i++) {
    for (const s of both) {
      const j = s === 1 ? i + 2 : i;
      if (nearBypass(d, s)) continue;
      const block = d < 313 || d > 2680 || (d > 1279 && d < 1720);
      const inView = route.landmarks.some(m => s === m.side && m.d > d - 12 && m.d - d < 92);
      if (block && j % 4 !== 2 && (!inView || d < 300)) {
        const home = plot(d, s * 26.4, 11, 5);
        if (home) home.add(candyCottage(walls[j % 6]));
      } else if (j % 2 === 0 && !inView) {
        const tree = plot(d, s * 19.34, 6.24, 4);
        if (tree) {
          const kind = d > 810 && d < 1091 ? "apple" : d > 1877 && d < 2220 ? "firefly" : "lantern";
          maple(tree, j, kind);
        }
      }
      const fence = at(d, 14.9 * s);
      hayFence(fence, j);
      hayFence(at(d + 11.48, 14.9 * s), j);
      if (j % 3 === 1) lanternPost(at(d + 5.9, s * 14.9), j % 2 ? honey : blush);
      else if (j % 3 === 2) {
        const a = at(d + 5.38, 16.6 * s);
        a.rotation.y += s * .55;
        place(a, pumpkin(1.29, true, j % 2 === 0), 0, -.04, 0);
        place(a, pumpkin(.73, false), 1.66 * s, -.03, -.51);
      }
      if ((d > 778 && d < 1092) || (d > 1740 && d < 2018)) {
        const farm = plot(d, 29 * s, 8);
        if (farm) {
          for (let n = -2; n <= 2; n++)
            for (let k = -1; k < 2; k++) {
              const r = 1.1 + .36 * Math.sin(j + n + k * 2);
              place(farm, pumpkin(r, false), n * 3.66, -.09, k * 4 + .41 * Math.sin(n + i));
            }
        }
      }
      if (j % 5 === 1 && !block) {
        const hay = plot(d, s * 15.3, 3.52, 4);
        if (hay) bale(hay, 0, -.28, 0);
      }
    }
  }

  fill();

  // Break the horizon with taller amber trees and banks of smaller shrubs.
  // A gap behind each landmark keeps a clear silhouette against the sky.
  for (let i = 0, d = 0; d < route.length; i++, d += 16.8)
    for (const s of both) {
      const a = plot(d, s * (58 + 14 * Math.sin(i * 2.3 + s)), 7.6);
      if (!a) continue;
      a.scale.setScalar(.89 + .71 * (.5 + .5 * Math.cos(i * 1.57 + s)));
      maple(a, i, "outer");
    }
  world.userData.animate = (t, eye) => {
    if (eye.isVector3) for (const step of animate) step(t);
  };
}
