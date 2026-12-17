// Local +Z follows the racing lane on each bridge. Fix the towers to the
// bed while the deck and vertical suspender feet follow the road gradient.
import * as T from "three";
import { group, box, cyl, ball, luminous } from "./scenery-parts.js";
import { beam, frontage } from "./landmark-parts.js";

const sides = [-1, 1],
  night = 0x172535,
  zinc = 0xb2d1de,
  gold = 0xffdb76;
const blue = 0x28578c,
  sky = 0x6f9bbb,
  granite = 0xb89679,
  pale = 0xecd7b7;
const glow = (...args) => luminous(box(...args));

function stoneArch(a, x, spring, radius, rise, top, depth, gothic) {
  // The Brooklyn Bridge arches meet in points. Canal Street has a single
  // rounded vault. Carve the openings right through the entire stone mass.
  const paint = gothic ? granite : pale;
  const curve = (side, t) => {
    const theta = t * Math.PI * 0.5;
    return [
      x + side * radius * (gothic ? 1 - t * t : Math.cos(theta)),
      spring + rise * (gothic ? t : Math.sin(theta)),
    ];
  };
  const shape = new T.Shape();
  shape.moveTo(x - radius, top);
  for (let i = 0; i <= 28; i++) shape.lineTo(...curve(-1, i / 28));
  for (let i = 27; i >= 0; i--) shape.lineTo(...curve(1, i / 28));
  shape.lineTo(x + radius, top);
  const roof = new T.ExtrudeGeometry(shape, { depth, bevelEnabled: false });
  roof.translate(0, 0, -depth / 2);
  a.add(new T.Mesh(roof, new T.MeshLambertMaterial({ color: paint })));
  for (const s of sides)
    for (const face of sides) {
      for (let i = 0; i < 18; i++) {
        const [px, py] = curve(s, i / 18),
          [qx, qy] = curve(s, (i + 1) / 18);
        const length = Math.hypot(qx - px, qy - py);
        const dx = (s * (qy - py)) / length,
          dy = (-s * (qx - px)) / length;
        const v = group(a, (px + qx) / 2 + dx * 0.86, (py + qy) / 2 + dy * 0.86, face * (depth / 2 + 0.16));
        v.rotation.z = Math.atan2(qy - py, qx - px);
        box(v, i % 2 ? 0xe1c09e : 0xf6e1bc, 0, 0, 0, length + 0.03, 1.86, 0.41);
        box(v, 0x9a755f, 0, s * 1.01, 0, length + 0.13, 0.22, 0.33);
      }
    }
}

function graniteTower(a, left) {
  const tint = [0xcbac8b, 0xb48f72, 0xbe9e7f, 0xd7b493, 0xaf8a68];
  for (const x of [-54, -18, 18]) {
    box(a, granite, x, 15, 0, 6.4, 64, 11);
    box(a, 0x896f60, x, -9, 0, 9, 22, 14);
    for (const face of sides) {
      for (let i = 0; i < 24; i++)
        for (let j = -1; j <= 1; j++) {
          const t = tint[(i * 7 + j + 2) % 5];
          box(a, t, x + j * 2.17, 1 + i * 1.94, face * 5.61, 2.13, 1.87, 0.32);
        }
      for (const s of sides) box(a, pale, x + 2.91 * s, 10, face * 5.92, 0.66, 21, 0.63);
    }
    for (const y of [0.11, 19.75, 46.15]) box(a, 0x987461, x, y, 0, 7.1, 0.85, 12.53);
    box(a, pale, x, 47, 0, 7.3, 0.65, 13);
    box(a, granite, x, 48.55, 0, 5.9, 2.52, 10.97);
    box(a, pale, x, 50, 0, 6.88, 0.47, 12.7);
  }
  for (const x of [-36, 0]) stoneArch(a, x, 20, 14.8, 21, 46.6, 11, true);
  for (const [y, w, h, t] of [
    [44.3, 77, 1, 0x94755a],
    [45, 78, 0.68, pale],
    [46.83, 80, 1.3, pale],
    [47.94, 79, 1.1, granite],
  ])
    box(a, t, -18, y, 0, w, h, 12.5);
  // Waving flag on the middle pier. Stagger the red and cream ribbons
  // along a common sinusoid so the banner reads from the opposite bank.
  cyl(a, night, -18, 54, 0, 0.14, 10);
  for (let j = 0; j < 7; j++)
    for (let i = 0; i < 9; i++) {
      const z = Math.sin(i * 0.91) * 0.53;
      box(
        a,
        j < 4 && i < 4 ? 0x294886 : j % 2 ? pale : 0xcc3b3a,
        -18 + left * (0.37 + i * 0.78),
        58.3 - j * 0.55,
        z,
        0.84,
        0.56,
        0.15,
      ).rotation.y = -left * 0.58 * Math.cos(i * 0.91);
    }
}

function steelTower(a) {
  for (const s of sides) {
    const x = s * 17.4;
    box(a, granite, x, -11, 0, 8, 23, 14);
    for (const face of sides) {
      box(a, blue, x, 22, face * 4.43, 3.4, 48, 3.11);
      for (const rim of sides) box(a, sky, x + rim * 1.49, 22, face * 6, 0.36, 48, 0.42);
      for (let i = 0; i < 11; i++) {
        const y = i * 4;
        beam(a, sky, x, y, face * 4.5, x, y + 4, -face * 4.5, 0.42);
        box(a, zinc, x, 1 + y, face * 6.31, 2.45, 0.15, 0.24);
      }
    }
    box(a, blue, x, 46.1, 0, 4.92, 2.17, 13);
    box(a, zinc, x, 47.36, 0, 5.34, 0.47, 13.48);
    for (const z of [-4.3, 4.3]) {
      cyl(a, blue, x, 49, z, 1.72, 3.2);
      cyl(a, sky, x, 51.71, z, 1.78, 2.27, "y", 0.26);
      luminous(ball(a, gold, x, 53.14, z, 0.42));
    }
  }
  for (const face of sides) {
    const z = face * 4.51;
    for (const h of [18, 33, 42]) {
      for (const y of [h, h + 3.17]) box(a, blue, 0, y, z, 33, 0.79, 1.18);
      for (let j = -5; j < 5; j++) {
        beam(a, sky, j * 3.3, h, z, (j + 1) * 3.3, h + 3.17, z, 0.37);
        beam(a, sky, j * 3.3, h + 3.17, z, (j + 1) * 3.3, h, z, 0.37);
      }
      glow(a, gold, 0, h - 0.46, z, 32, 0.18, 0.21);
    }
    for (const s of sides) {
      beam(a, blue, 15 * s, 21, z, 0, 33, z, 0.83);
      beam(a, blue, 15 * s, 33, z, 0, 21, z, 0.83);
      beam(a, sky, 15 * s, 10, z, 7 * s, 18, z, 0.96);
      beam(a, blue, 15 * s, 13, z, 10 * s, 18, z, 0.44);
    }
  }
}

function subway(a, i) {
  const chrome = 0xb0bccc;
  box(a, chrome, 0, 2.31, 0, 3.8, 3.68, 17.5);
  box(a, night, 0, 0.48, 0, 3.26, 0.68, 16);
  box(a, blue, 0, 1.33, 0, 3.94, 0.46, 17.6);
  for (const s of sides) {
    box(a, night, 0, 2.87, 8.84 * s, 3.64, 1.96, 0.21);
    for (let j = -5; j <= 5; j++) {
      const z = j * 1.48;
      if (j % 3 === 0) box(a, zinc, 1.947 * s, 2.39, z, 0.11, 3.1, 1.43);
      box(a, night, 2 * s, 2.94, z, 0.12, 1.61, 1.32);
      glow(a, i === 2 ? gold : 0xffefbe, 2.08 * s, 2.94, z, 0.05, 1.34, 1.04);
    }
    for (const t of sides) luminous(ball(a, gold, s * 1.3, 1.35, t * 8.85, 0.23));
  }
}

function crossing(route, world, sign, stone) {
  const st = route.streets[stone ? 0 : 8];
  // Locate the channel midpoint on the spline, independent of grid offset.
  let lo = st.start,
    hi = st.end;
  for (let i = 0; i < 20; i++) {
    const d = (lo + hi) / 2;
    if (route.point(d).z < 0 === stone) lo = d;
    else hi = d;
  }
  const center = (lo + hi) / 2,
    half = stone ? 213 : 205;
  const root = group(world);
  // The road bows slightly, even over the straight-looking spans. Reuse
  // its tangent at every cross section to keep the rail offset constant.
  const stations = new Map();
  function frame(d) {
    if (!stations.has(d)) stations.set(d, route.frame(center + d));
    return stations.get(d);
  }
  function at(x, y, d) {
    const { pos, side } = frame(d);
    return [pos.x - side.x * x, y, pos.z - side.z * x];
  }
  const ground = (d) => frame(d).pos.y;
  function rigid(x, y, d, pitch = 0) {
    const a = group(root, ...at(x, y, d));
    a.rotation.set(pitch, frame(d).yaw, 0, "YXZ");
    return a;
  }
  function wire(tint, x, y, d, nextY, nextD, width) {
    return beam(root, tint, ...at(x, y, d), ...at(x, nextY, nextD), width);
  }
  const paint = stone ? 0x974837 : blue;
  for (const s of sides) {
    const d = s * half;
    const tower = rigid(0, ground(d), d);
    if (stone) graniteTower(tower, s);
    else steelTower(tower);
    if (s < 0) {
      if (stone) {
        for (const y of [13.3, 14.7]) box(tower, night, 0, y, -6.39, 33, 0.29, 0.44);
        for (let i = -12; i <= 12; i += 2) beam(tower, night, i - 1, 13.31, -6.39, i + 1, 14.71, -6.39, 0.18);
      }
      sign(
        tower,
        stone ? "BROOKLYN BRIDGE" : "MANHATTAN BRIDGE",
        0,
        stone ? 14 : 17.8,
        -6.73,
        17.4,
        2.17,
        stone ? "#1d554a" : "#16406e",
      );
    }
  }

  const lines = stone ? [-52.5, -15.6, 15.6] : [-16.5, 16.5];
  for (const x of lines) {
    const cable = (z) => {
      const t = Math.abs(z) / half;
      const peak = ground(z < 0 ? -half : half) + (stone ? 47 : 46);
      const bottom = ground(0) + 6;
      return t <= 1 ? bottom + (peak - bottom) * t * t : 3 + (peak - 3) * (2 - t) ** 1.54;
    };
    for (let j = -54; j < 54; j++) {
      const z = (half * j) / 27,
        next = (half * (j + 1)) / 27;
      const h = ground(z),
        end = ground(next);
      wire(paint, x, cable(z), z, cable(next), next, 0.64);
      wire(0x3b3a40, x, h + 1, z, cable(z), z, 0.15);
      for (const y of [0.58, 1.61]) wire(paint, x, h + y, z, end + y, next, 0.24);
      wire(zinc, x, h - 1, z, end - 1, next, 0.54);
      if (j % 3 === 0) {
        cyl(root, paint, ...at(x, h + 2.6, z), 0.15, 5.2);
        luminous(ball(root, gold, ...at(x, h + 5.39, z), 0.48));
      }
      if (x !== lines[0]) continue;
      const pitch = -Math.atan2(end - h, next - z);
      // Keep the structural deck below the apron, above the terrain at
      // the abutments. Matching the ground exactly would cause flicker.
      const deck = rigid(0, (h + end) * 0.5 - 0.67, (z + next) * 0.5, pitch);
      box(deck, stone ? 0x947055 : blue, 0, 0, 0, 35, 1.14, next - z + 0.24);
      if (stone) {
        const b = rigid(-35, (h + end) * 0.5 - 0.54, (z + next) * 0.5, pitch);
        box(b, 0x927155, 0, 0, 0, 40, 0.8, next - z + 0.19);
        for (let n = -2; n <= 2; n++) box(b, pale, n * 6, 0.42, 0, 0.13, 0.03, next - z + 0.19);
      } else {
        wire(blue, -22, h - 0.36, z, end - 0.36, next, 1.18);
        wire(blue, -19, h - 0.36, z, end - 0.36, next, 1.18);
        box(root, night, ...at(-20.5, h - 0.7, z), 7, 0.44, 0.81).rotation.y = frame(z).yaw;
      }
    }
    if (stone)
      for (const s of sides)
        for (const dir of sides)
          for (let n = 1; n <= 10; n++) {
            const start = s * half,
              end = start + dir * (21 + 16 * n);
            wire(0x72524b, x, cable(start) - 0.6, start, ground(end) + 1.65, end, 0.125);
          }
  }
  if (!stone)
    for (let i = 0; i < 6; i++) {
      const z = -49 + i * 18;
      const a = rigid(-20.5, ground(z), z, -Math.atan2(ground(z + 9) - ground(z - 9), 18));
      subway(a, i);
    }
}

function portal(route, world, d) {
  const frame = route.frame(d),
    a = group(world);
  a.position.copy(frame.pos);
  a.rotation.y = frame.yaw;
  stoneArch(a, 0, 12, 14.9, 14.9, 32.5, 7, false);
  for (const s of sides) {
    box(a, pale, s * 19, 15, 0, 8.2, 34, 7);
    for (let j = 0; j < 7; j++) {
      const t = j * 0.206,
        x = s * (17.2 + 31 * Math.sin(t)),
        z = 30 * (Math.cos(t) - 1);
      const post = group(a, x, 0, z);
      post.rotation.y = s * t;
      const h = j ? 19 : 31;
      box(post, granite, 0, 0.55, 0, 5.9, 2.24, 7.84);
      for (const v of [-2.64, 2.64]) {
        const col = group(post, 0, 0, v);
        cyl(col, pale, 0, h / 2, 0, 1.42, h, "y", 1.12);
        for (const y of [2.12, 2.65, h - 1.6, h - 1]) cyl(col, granite, 0, y, 0, 1.67, 0.33);
        cyl(col, pale, 0, h - 0.34, 0, 1.76, 0.87);
      }
      box(post, granite, 0, 19.44, 0, 6.8, 1.25, 9.22);
      box(post, pale, 0, 20.75, 0, 7.15, 1.46, 9.6);
    }
  }
  box(a, granite, 0, 32.5, 0, 47.4, 1.44, 9.58);
  box(a, pale, 0, 34, 0, 45.7, 1.73, 9);
  for (let j = -18; j <= 18; j++) box(a, granite, j * 1.18, 31.57, -3.77, 0.54, 0.86, 0.86);
  for (const s of sides)
    for (let j = 0; j < 3; j++) box(a, granite, s * 11, 25 + j * 1.6, -3.64, 2 + j * 1.44, 0.74, 0.49);
}

export function eastRiverBridges(route, world, sign, sailboat) {
  crossing(route, world, sign, true);
  crossing(route, world, sign, false);
  const arch = route.landmarks.find((m) => m.name === "Manhattan Bridge Arch");
  portal(route, world, arch.d);
  for (let i = 0; i < 16; i++) {
    const x = -572 + 87 * i;
    if (Math.abs(x + 405) < 62 || Math.abs(x - 532) < 49) continue;
    const boat = group(world, x, -2.15, 195 * Math.sin(5.36 * i));
    boat.rotation.y = 1.43 + 0.67 * Math.sin(i);
    sailboat(boat, i);
  }
}

// The glass pavilion is represented by its thin mullions. Leave the sides
// open so the three rows of horses remain visible in a fast side view.
function janesCarousel(a) {
  const cream = 0xffeab9,
    red = 0xc22b2a,
    teal = 0x087782;
  box(a, 0x736f68, 0, 0.24, 0, 29, 0.67, 29);
  box(a, zinc, 0, 12.87, 0, 29, 0.42, 29);
  box(a, 0x4f8299, 0, 13.15, 0, 29.3, 0.21, 29.3);
  for (let side = 0; side < 4; side++) {
    const wall = group(a);
    wall.rotation.y = (side * Math.PI) / 2;
    for (let j = -4; j <= 4; j++) box(wall, zinc, j * 3.37, 6.37, -13.5, j % 4 ? 0.09 : 0.37, 12.8, 0.33);
    for (const y of [11.89, 12.15, 12.4]) glow(wall, cream, 0, y, -13.56, 27, 0.08, 0.23);
  }
  cyl(a, 0x913926, 0, 0.77, 0, 12.7, 0.55);
  cyl(a, gold, 0, 1.12, 0, 12.64, 0.19);
  cyl(a, red, 0, 4.83, 0, 3.4, 7.63);
  cyl(a, teal, 0, 7.87, 0, 12.67, 1.13);
  cyl(a, red, 0, 9.96, 0, 12.72, 3.07, "y", 1.13);
  for (let i = 0; i < 32; i++) {
    const top = group(a);
    top.rotation.y = (i * Math.PI) / 16;
    beam(top, cream, 0, 8.51, 12.76, 0, 11.62, 1.14, 0.28);
    ball(top, i % 2 ? 0xe74d3b : 0x078d91, 0, 7.64, 12.55, 1.23, 0.97, 0.31);
    luminous(ball(top, gold, 0, 7.69, 12.83, 0.71, 0.59, 0.21));
    for (const y of [7.36, 8.42]) glow(top, gold, 0, y, 12.67, 2.52, 0.17, 0.21);
  }
  for (let i = 0; i < 48; i++) {
    const ring = Math.floor(i / 16),
      arm = group(a);
    arm.rotation.y = (i * Math.PI) / 8 + 0.13 * ring;
    const r = 10.82 - ring * 2.44;
    cyl(arm, gold, 0, 4.7, r, 0.1, 7);
    const horse = group(arm, 0, 3.16 + 0.55 * Math.cos(3 * i), r);
    horse.rotation.z = 0.14 * Math.sin(i * 6);
    const paint = [cream, 0xd47433, 0xfdf2d3, 0x6f3027, 0x444255][i % 5];
    ball(horse, paint, 0, 0, 0, 1.18, 0.52, 0.39);
    ball(horse, paint, 0.85, 0.54, 0, 0.35, 0.82, 0.31).rotation.z = -0.42;
    ball(horse, paint, 1.37, 1.12, 0, 0.62, 0.28, 0.23).rotation.z = -0.38;
    ball(horse, i % 2 ? teal : red, 0, 0.37, 0, 0.54, 0.24, 0.42);
    for (const s of sides) {
      beam(horse, paint, -0.69, -0.17, s * 0.21, -1.23, -1.17, s * 0.24, 0.22);
      beam(horse, paint, 0.56, -0.17, s * 0.21, 0.97, -0.91, s * 0.24, 0.21);
    }
  }
}

function pavilion(a) {
  const jade = 0x247263,
    red = 0xcc3e2d;
  cyl(a, granite, 0, 0.36, 0, 10.13, 1.2);
  for (let j = 0; j < 8; j++) {
    const section = group(a);
    section.rotation.y = (j * Math.PI) / 4;
    cyl(section, red, 0, 4, 7, 0.45, 8);
    for (const y of [1.47, 6.42]) cyl(section, gold, 0, y, 7, 0.5, 0.35);
    beam(section, red, 0, 5.21, 7, 0, 7, 10, 0.42);
    luminous(ball(section, 0xff6227, 0, 5.5, 9, 0.71, 0.94, 0.71));
    for (const h of [4.55, 6.45]) cyl(section, gold, 0, h, 9, 0.37, 0.18);
    beam(section, gold, 0, 10, 6.12, 0, 11.75, 8.35, 0.23);
    beam(section, jade, 0, 7.6, 10.61, 0, 8.76, 13.31, 0.53);
  }
  for (let i = 0; i < 2; i++) {
    const y = 7 + i * 3.12,
      r = 11 - i * 4;
    cyl(a, gold, 0, y, 0, r, 0.46);
    cyl(a, jade, 0, y + 1.49, 0, r, 2.68, "y", i ? 0.64 : 4);
  }
  ball(a, gold, 0, 13.46, 0, 0.84);
}

export function bridgeParks({ route, at, sign, fountain, block }) {
  for (const { d, name, side: s } of route.landmarks) {
    if (name === "Jane’s Carousel") {
      janesCarousel(at(d, -23));
    } else if (name === "Columbus Park") {
      pavilion(at(d, 22));
    } else if (name === "City Hall Park") {
      const base = at(d, -19);
      fountain(base, false);
      const hall = frontage(at(d, -46), s);
      box(hall, pale, 0, 9, 0, 47, 20, 16);
      for (let i = -7; i <= 7; i++) {
        const x = i * 3;
        for (const y of [3, 9, 15]) box(hall, night, x, y, -8.21, 1.84, 3.37, 0.47);
        if (Math.abs(i) < 4) cyl(hall, 0xfff8ea, x, 6, -11, 0.57, 13);
      }
      box(hall, pale, 0, 12.89, -10, 22, 1.12, 5.76);
      box(hall, granite, 0, 19.47, 0, 49, 1.1, 18);
      cyl(hall, pale, 0, 23, 0, 3.21, 7);
      for (let j = 0; j < 12; j++) {
        const tower = group(hall);
        tower.rotation.y = (j * Math.PI) / 6;
        box(tower, night, 0, 24, -3.17, 0.96, 2.61, 0.22);
      }
      ball(hall, 0x62948a, 0, 26.64, 0, 3.67, 2.76, 3.67);
      cyl(hall, gold, 0, 31, 0, 0.29, 5);
    } else if (name === "Granite Prospect") {
      const a = frontage(at(d, -22), s);
      for (let j = 0; j < 9; j++) {
        box(a, j % 2 ? 0x9b928a : 0xc4b7ad, 0, 0.37 * j, 1.24 * j - 5, 30, 0.43, 1.28);
        for (const x of [-10, 10]) box(a, 0x807978, x, 0.37 * j + 0.28, 1.24 * j - 5, 5, 0.45, 1.28);
      }
    } else if (name === "Empire Stores") {
      const a = at(d, 25 * s);
      for (let j = -1; j < 2; j++) block(group(a, 0, 0, 18.2 * j), s, j + 1, 17, null);
      const front = frontage(a, s);
      for (let i = -7; i <= 7; i++) {
        const x = i * 3.46;
        box(front, 0x9b5b3e, x, 8.71, -7.7, 0.61, 17.41, 1.6);
        cyl(front, 0x633f33, x + 1.72, 14.76, -7.4, 1.21, 0.51, "z");
      }
    } else continue;
    const board = at(d, s * 12);
    board.rotation.y -= s * 0.98;
    for (const side of sides) box(board, night, side * 3.6, 2, 0, 0.24, 4.6, 0.24);
    sign(board, name.toUpperCase(), 0, 3.92, -0.14, 11.18, 1.86, "#106150");
  }
}
