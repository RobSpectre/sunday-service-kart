import { group, box, ball, cyl, luminous } from "./scenery-parts.js";
import { beam, frontage } from "./landmark-parts.js";
import { poplar, pine } from "./grove.js";
import { spectators } from "./scenery.js";
import { channels } from "./east-river.js";
import { both, cap, glass, gold, green, house, ink, moving, portal, slate, snow } from "./cosmo-parts.js";
import { bus, london, towerBridge } from "./cosmo-london.js";
import { petersburg } from "./cosmo-petersburg.js";
import { charlesBridge, prague } from "./cosmo-prague.js";
import { shenzhen, skyline } from "./cosmo-shenzhen.js";
import { tokyo, cityBlock } from "./cosmo-tokyo.js";

const cities = {
  15: { build: london, sign: "#14416d", stripe: "#e32939", park: [4, 8] },
  16: { build: petersburg, sign: "#125464", stripe: "#ffc248", park: [4, 5, 8] },
  17: { build: prague, sign: "#852b20", stripe: "#eda44c", park: [8, 9, 13] },
  18: { build: shenzhen, sign: "#272369", stripe: "#04efde", park: [2, 3, 4, 5] },
  19: { build: tokyo, sign: "#341947", stripe: "#ff325f", park: [2, 5, 12, 15] },
};

// The channel crosses two different sectors. Find each midpoint using the
// actual road spline rather than assuming a symmetric approach at the grid.
function crossing({ route, id, world, sign }, index, arm) {
  const st = route.streets[index], signZ = Math.sign(st.p.z);
  const tint = id === 15 ? arm ? 0x41886d : 0x316cca : id === 16 ? 0x426378 : arm ? 0x3c968e : 0x96796b;
  let lo = st.start, hi = st.end;
  for (let i = 0; i < 24; i++) {
    const d = (lo + hi) * .5;
    if (Math.sign(route.point(d).z) === signZ) lo = d;
    else hi = d;
  }
  const d = (lo + hi) * .5;
  const a = portal(world, route, d);
  a.position.y = 0;
  if (id === 15 && !arm) towerBridge(a, sign);
  if (id === 17 && !arm) charlesBridge(a);
  // Each railing segment is built in world space. The curve and vertical
  // crown are sampled again at both ends, including the approach grade.
  const at = (x, y, delta) => {
    const { pos, side } = route.frame(d + delta);
    return [pos.x - side.x * x, pos.y + y, pos.z - side.z * x];
  };
  for (let i = -18; i < 18; i++) {
    const z = 8 * i;
    const deck = portal(world, route, d + z + 4);
    deck.rotation.order = "YXZ";
    deck.rotation.x = -Math.atan(route.frame(d + z + 4).grade);
    box(deck, tint, 0, -.84, 0, 30, 1.43, 8.27);
    if (i % 5 === 0) {
      const h = deck.position.y + 8.45;
      box(a, 0x857b70, 0, h / 2 - 10, z + 4, 28.5, h, 4.23);
    }
    for (const s of both) {
      const x = s * 14.57;
      for (const y of [.26, 1.39])
        beam(world, tint, ...at(x, y, z), ...at(x, y, z + 8), .42);
      for (let j = 0; j < 4; j++) box(world, tint, ...at(x, .77, z + 2 * j), .24, 1.56, .24);
      if (i % 3 === 0 && !(id === 17 && !arm)) {
        cyl(world, ink, ...at(x, 2.71, z), .19, 5.52);
        const ornate = id === 16 || id === 17;
        for (let j = ornate ? -1 : 0; j <= (ornate ? 1 : 0); j++) {
          const h = 6.66 - Math.abs(j);
          beam(world, tint, ...at(x, 4.4, z), ...at(x, h, z + j), .17);
          luminous(ball(world, 0xffed99, ...at(x, h, z + j), .43, .68, .43));
          cyl(world, ink, ...at(x, h + .63, z + j), .51, .5, "y", .09);
        }
      }
      if (id === 16 && arm && (i === -12 || i === 12)) {
        const t = group(world, ...at(s * 18, 0, z));
        t.rotation.y = deck.rotation.y;
        box(t, ink, 0, 2.3, 0, 5.8, 6, 5.8);
        cyl(t, green, 0, 11, 0, 2, 14, "y", .82);
        luminous(ball(t, gold, 0, 19, 0, 1.41));
      }
      if (id === 16 && !arm) {
        const y = 3.5 + 2.1 * Math.sin(i * Math.PI / 18);
        luminous(beam(world, 0xffaf67, ...at(x, y, z), ...at(x, 3.5 + 2.1 * Math.sin((i + 1) * Math.PI / 18), z + 8), .14));
        if (i % 3 === 0) box(world, ink, ...at(x, y / 2, z), .1, y, .1);
      }
    }
  }
}

const walls = {
  15: [0xb76449, 0xc88567, 0xac6548, 0x96766d, 0xe8c69a],
  16: [0x6ec5ba, 0xf8d594, 0xdfabac, 0x9bc8e1, 0x78a5bf],
  17: [0xefba8b, 0xc57d52, 0xdb9563, 0xe2a75d, 0xe1b39c],
};

function borough(a, id, seed, far) {
  if (id === 18) return skyline(a, seed, far);
  if (id === 19) return cityBlock(a, seed, far);
  const paint = walls[id][seed % 5];
  const h = (far ? 24 : 10) + (seed * 7 % 4) * 3;
  const w = far ? 30 : 18;
  if (far) {
    box(a, paint, 0, h / 2 - 3, 0, w, h + 6, 19);
    for (let j = 4; j < h; j += 4) {
      box(a, glass, 0, j, -9.57, 28, 1.93, .21);
      for (const s of both) box(a, glass, s * w / 2, j, 0, .21, 1.93, 16);
    }
  } else {
    const trim = id === 16 ? snow : 0xfbe3c5;
    const windows = [0x294d72, 0x42668c, 0x26586a, 0x394369];
    house(a, paint, w, h, 13, 4, Math.floor(h / 4), trim, windows[seed % 4]);
    // Door jambs, stone steps and a projecting entrance canopy.
    const door = seed % 2 ? -2.25 : 2.25;
    box(a, id === 15 ? 0x872c3a : green, door, 1.62, -6.76, 2.56, 3.3, .29);
    box(a, glass, door, 2.57, -6.92, 1.8, .84, .11);
    box(a, trim, door, .24, -7.21, 3.81, .53, 1.51);
    for (const s of both) box(a, trim, door + s * 1.32, 1.82, -6.92, .32, 3.46, .44);
    box(a, trim, door, 3.56, -6.93, 3.42, .36, .82);
    if (id === 16) {
      box(a, green, 0, h + .63, 0, w + .85, 1.35, 13.72);
      for (const s of both) box(a, snow, 6.4 * s, h + 1.35, 0, 1.23, 3.41, 1.23);
    }
    // Ground-floor canopies punctuate the pastel shopfronts.
    if (seed % 4 === 0)
      for (let j = -6; j <= 6; j++) {
        const shade = id === 15 ? 0x833732 : 0x278168;
        box(a, j % 2 ? shade : snow, j * 1.14, 4.2, -7.5, 1.15, .23, 2.86).rotation.x = -.34;
      }
  }
  if (id !== 16) {
    cap(a, id === 15 ? slate : 0xc34d32, 0, h, 0, w + 1, id === 15 ? 4 : 8, far ? 20 : 14);
    for (const s of both) box(a, paint, s * .36 * w, h + 1.4, 1, 1.23, 6.71, 1.23);
  }
}

// Alternate tall shade trees with beds of low clipped shrubs, keeping the
// canopies clear of landmark signs and leaving walking paths to the shops.
function boulevard(a, id, seed) {
  const warm = id === 17 && seed % 3 === 0;
  if (id === 19) {
    // A slim lantern at eye level leaves the illuminated shops visible.
    const accent = seed % 3 === 0 ? 0xff4669 : 0xffb26e;
    box(a, ink, 0, 1.96, 0, .23, 4.12, .23);
    box(a, ink, 0, 4, 0, .32, .2, 2.92);
    for (const side of both) {
      luminous(cyl(a, accent, 0, 3.32, side, .35, 1.15));
      cyl(a, ink, 0, 2.69, side, .24, .11);
    }
    return;
  }
  if (id === 18) {
    const palm = group(a);
    palm.rotation.y = seed;
    cyl(palm, 0x755047, 0, 3.35, 0, .36, 7.45, "y", .19);
    for (let i = 0; i < 8; i++) {
      const spray = group(palm, 0, 6.93, 0);
      spray.rotation.y = i * Math.PI / 4;
      const leaf = i % 2 ? 0x1f8e79 : 0x46b884;
      ball(spray, leaf, 1.11, .48, 0, 1.55, .21, .52).rotation.z = .31;
      ball(spray, leaf, 2.52, .32, 0, 1.19, .15, .37).rotation.z = -.62;
    }
  } else {
    const crown = group(a);
    crown.scale.setScalar(.76 + .12 * (seed % 4));
    poplar(crown, 0, 0, warm ? 5 : seed % 5, true);
  }
  box(a, 0x657166, 0, .17, 0, 2.08, .49, 6.86);
  for (let j = -2; j <= 2; j++) {
    ball(a, (j + seed) % 2 ? 0x418145 : 0x689735, 0, .62, j * 1.33, .94, .61, 1.15);
    if (j === 0) continue;
    ball(a, warm ? 0xff9a23 : j < 0 ? 0xf76773 : 0xffdf7c, .18, 1.18, j * 1.37, .39, .25, .32);
  }
}

function marker({ at, sign, city }, m) {
  const a = at(m.d - 20, m.side * 12.3);
  a.rotation.y -= m.side * .55;
  const w = Math.min(13, Math.max(7.8, m.name.length * .68));
  for (const s of both) box(a, ink, s * (w / 2 - .74), 2, 0, .22, 4.53, .22);
  sign(a, m.name.toUpperCase(), 0, 4.4, -.17, w, 1.94, city.sign, 0, (c, label) => {
    c.fillStyle = city.sign;
    c.fillRect(0, 0, 512, 128);
    c.fillStyle = city.stripe;
    c.fillRect(0, 104, 512, 24);
    c.fillStyle = "#fffdf3";
    c.textAlign = "center";
    c.textBaseline = "middle";
    c.font = '900 76px "Barlow Condensed", sans-serif';
    c.fillText(label, 256, 51, 496);
  });
}

export function cosmo({ world, route, id, at, sign, sailboat, streetlight, fountain, clear, block }) {
  const city = cities[id], channel = channels[id];
  const mark = name => route.landmarks.find(m => m.name === name);
  const facade = (name, offset) => {
    const { d, side } = mark(name);
    return frontage(at(d, side * offset), side);
  };
  const ctx = { world, route, id, at, sign, city, fountain, mark, facade };
  if (channel) {
    channel.crossings.forEach((index, arm) => crossing(ctx, index, arm));
    for (let j = 0; j < 14; j++) {
      const x = -790 + j * 122;
      if (channel.crossings.some(i => Math.abs(route.streets[i].p.x - x) < 58)) continue;
      const boat = group(world, x, -2.15, Math.sin(j * 7.84) * 76);
      boat.rotation.y = 1.32 + j % 3 * .28;
      sailboat(boat, j);
      if (id === 16 && j % 2 === 0) {
        // Scarlet Sails on the Neva.
        for (const part of boat.children)
          if (part.position.y >= 2.6 && part.userData.shape === "box") part.userData.paint = 0xea2444;
        boat.scale.setScalar(1.9);
      }
      moving(boat, "sail");
    }
  }
  city.build(ctx);
  for (const m of route.landmarks) {
    if (channel?.crossings.some(i => route.streets[i].name === m.name)) continue;
    if (clear(m.d - 20, m.side * 12.3, 6.3)) marker(ctx, m);
  }

  // Use the same world-space samples for both rows of houses. Side streets
  // open up in front of the landmarks and around the shortcut exits.
  const near = (d, s, radius) => route.landmarks.some(m => {
    const gap = Math.abs(d - m.d);
    const side = m.side === s || m.name === "Civic Center" || m.name === "Gangxia North";
    return side && Math.min(gap, route.length - gap) < radius;
  });
  const dry = (d, x, r) => !channel || Math.abs(route.frame(d, x).pos.z) > channel.bank + r;
  // Frame the monuments with gardens and the next city block. Place the
  // buildings behind the squares, keeping the approach from the race clear.
  const occupied = [];
  const centers = route.landmarks.map(m => route.frame(m.d, m.side * 42).pos);
  for (const [i, m] of route.landmarks.entries()) {
    const s = m.side;
    if (!dry(m.d, 0, 22)) continue;
    for (let j = -3; j <= 3; j++) {
      const d = m.d + j * 33, lane = s * (123 + 9 * Math.sin(i * 6 + j));
      const p = route.frame(d, lane).pos;
      if (!dry(d, lane, 24) || !clear(d, lane, 57) ||
          centers.some(q => p.distanceToSquared(q) < 68 ** 2) ||
          occupied.some(q => p.distanceToSquared(q) < 32 ** 2)) continue;
      occupied.push(p);
      const a = frontage(at(d, lane), s);
      const seed = (i + 2) * 17 + j;
      if (id === 18) {
        const h = 39 + seed * 13 % 56;
        box(a, 0x202b5c, 0, h / 2 - 4, 0, 26, h + 8, 26);
        for (let y = 8; y < h; y += 5)
          luminous(box(a, seed % 3 ? 0x469bef : 0x8362ce, 0, y, 0, 26.3, .59, 26.3));
      } else borough(a, id, seed, true);
    }
    for (let j = -6; j <= 6; j++) {
      if (id === 19 && j % 2 === 0) continue;
      const d = m.d + j * 9.6, lane = s * (78 + 5 * Math.sin(j + i));
      if (!dry(d, lane, 8) || !clear(d, lane, 23)) continue;
      const p = route.frame(d, lane).pos;
      if (centers.some(q => q !== centers[i] && p.distanceToSquared(q) < 38 ** 2)) continue;
      const a = at(d, lane);
      a.scale.setScalar(1.13 + .28 * Math.cos(j * 3.4 + i));
      if (id !== 15 && id !== 18 && j % 3 === 1) pine(a, 0, 0, j);
      else poplar(a, 0, 0, i * 6 + j, true);
    }
  }
  for (const [k, st] of route.streets.entries()) {
    const park = city.park.includes(k), span = st.end - st.start;
    const n = Math.max(1, Math.floor(span / 22));
    for (let j = 0; j < n; j++) {
      const d = st.start + (j + .5) * span / n;
      if (channel && !dry(d, 0, 35)) continue;
      if (id === 19 && Math.abs(d) < 100) continue; // grid and pit entrances
      for (const s of both) {
        const seed = k * 23 + j + (s + 1) * 4;
        if (seed % 3 !== 0 && clear(d - 8, 13.4 * s, 5) && !near(d - 8, s, 31) && dry(d - 8, 13.4 * s, 6))
          boulevard(at(d - 8, 13.4 * s), id, seed);
        if (seed % 2 && clear(d, 11 * s, 3) && !near(d, s, 27)) streetlight(at(d, s * 11), id);
        if (seed % 9 === 3 && clear(d, 12.5 * s, 5) && !near(d, s, 33))
          spectators(at(d, 12.5 * s), seed);
        if (near(d, s, 68)) continue;
        const lane = s * 23;
        if (clear(d, lane, 16) && dry(d, lane, 18)) {
          const a = at(d, lane);
          if (park || seed % 5 === 2) {
            poplar(a, 0, 0, seed, true);
            if (id === 16 || id === 17) pine(a, s * 6, 6, seed + 1);
            else poplar(a, s * 6, 6, seed + 1);
            box(a, 0x349248, 0, .51, 0, 2.72, 1.17, 15.1);
          } else if (id === 15 && seed % 12 === 4) bus(at(d, 14 * s));
          else if (seed % 13 === 1) block(a, s, seed, 9, null);
          else borough(frontage(a, s), id, seed, false);
        }
        if (seed % 2 || park || near(d, s, 94) || !dry(d, 77 * s, 26) || !clear(d, 77 * s, 26)) continue;
        borough(frontage(at(d, 77 * s), s), id, seed + 11, true);
      }
    }
  }
}
