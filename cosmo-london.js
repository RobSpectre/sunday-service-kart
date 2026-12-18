import { group, box, ball, cyl, luminous } from "./scenery-parts.js";
import { beam, vault } from "./landmark-parts.js";
import { arch, both, cap, churchCross, clock, colonnade, gold, glass, house, moving,
  ink, lit, portico, slate, snow, tau } from "./cosmo-parts.js";

const buff = 0xdab889, white = 0xeae0ce, red = 0xdf2836, blue = 0x127ad2;

function turret(a, x, y, z, w, h, stone, roof) {
  box(a, stone, x, y + h / 2, z, w, h, w);
  for (const s of both) box(a, ink, x, y + h * .64, z + s * w / 2, w * .43, h * .45, .16);
  for (const v of [.12, .95]) box(a, white, x, y + h * v, z, w * 1.11, .44, w * 1.11);
  cap(a, roof, x, y + h, z, w * 1.23, w * 1.85);
  cyl(a, gold, x, y + h + w * 1.88, z, .1, 2.6);
}

// Two masonry towers supporting two open, parallel high-level walkways.
export function towerBridge(a, sign) {
  for (const s of both) {
    const tower = group(a, 0, 0, 60 * s);
    arch(tower, 0xb5a694, white, 12, 10, 12);
    for (const side of both) {
      const pier = group(tower, side * 19, 0, 0);
      box(pier, 0x837564, 0, -6, 0, 10, 14, 19);
      box(pier, 0xbbaea0, 0, 16.3, 0, 9, 34, 13);
      for (const face of both) {
        for (let y = 3; y < 28; y += 5)
          for (const x of [-2, 0, 2]) box(pier, glass, x, y, face * 6.53, 1.1, 2.4, .32);
        for (const corner of both)
          turret(pier, corner * 3.8, 24, 5.6 * face, 2.7, 14, white, slate);
      }
      for (const y of [2, 12, 22, 30, 32])
        box(pier, white, 0, y, 0, 9.7, .58, 13.7);
      cap(pier, slate, 0, 32, 0, 10.1, 11, 14.3);
      cyl(pier, gold, 0, 45, 0, .14, 5);
      ball(pier, gold, 0, 47.4, 0, .61);
    }
    box(tower, 0xbbaea0, 0, 28, 0, 32, 10.4, 12);
    cap(tower, slate, 0, 33, 0, 33, 7.8, 13.1);
    turret(tower, 0, 34, 0, 4, 5, white, slate);
    for (let i = -5; i <= 5; i++) {
      const win = group(tower, i * 2.5, 28, -6.11);
      box(win, glass, 0, 0, 0, 1.8, 5, .25);
      box(win, white, 0, .12, -.18, .17, 5.1, .2);
    }
    for (const y of [23.3, 32.2]) box(tower, white, 0, y, 0, 31, .78, 13.8);
    if (s < 0) sign(tower, "TOWER BRIDGE", 0, 22.6, -7.16, 16, 2.4, "#12629b");
    for (const side of both) {
      const x = side * 16.4;
      const point = i => [x, 6 + 25 * (1 - i / 20) ** 2, s * (60 + i * 5)];
      for (let i = 0; i < 20; i++) {
        const [u, h, z] = point(i), [v, k, t] = point(i + 1);
        for (const y of [0, 1.58]) beam(a, blue, u, h + y, z, v, k + y, t, .83);
        beam(a, white, u, h, z, v, k + 1.58, t, .26);
        const floor = 8 * Math.max(0, 1 - (z / 214) ** 2) ** 3;
        beam(a, blue, u, h, z, u, floor, z, .36);
      }
    }
    const x = 15.74 * s;
    for (const y of [29, 32.6]) box(a, blue, x, y, 0, 3.3, .92, 120);
    for (let i = 0; i < 24; i++) {
      const z = i * 5 - 60;
      for (const t of both)
        beam(a, white, x - 1.55 * s, 30.8 + t * 1.7, z, x - 1.55 * s, 30.8 - t * 1.7, z + 5, .34);
    }
    box(a, red, x, 28.36, 0, 3.42, .24, 119);
  }
}

// Cantilevered spindle, cable spokes and 32 individual glazed capsules.
function eye(frame) {
  const a = group(frame, 0, 44, 0);
  a.rotation.y = -.36;
  const wheel = group(a);
  const rim = (i, r, z) => [Math.sin(i * tau / 64) * r, Math.cos(i * tau / 64) * r, z];
  for (let i = 0; i < 64; i++) {
    for (const side of both) {
      const z = side * 1.16;
      beam(wheel, snow, ...rim(i, 37, z), ...rim(i + 1, 37, z), .65);
      beam(wheel, white, ...rim(i, 35, 0), ...rim(i + 1, 37, z), .34);
      if (i % 2) beam(wheel, white, 0, 0, side * 3.1, ...rim(i, 35, 0), .12);
    }
    beam(wheel, snow, ...rim(i, 35, 0), ...rim(i + 1, 35, 0), .49);
    if (i % 2) continue;
    const car = group(a, ...rim(i, 39, 0));
    ball(car, i === 8 ? red : 0x6dacc5, 0, 0, 0, 2.1, 1.54, 2.52);
    box(car, snow, 0, -.66, 0, 3.71, .34, 4.55);
    for (const s of both) box(car, ink, s * 1.24, 0, 0, .2, 1.83, 4.13);
    moving(car, "pod");
  }
  moving(wheel, "wheel");
  cyl(a, white, 0, 0, 2, 3.1, 11, "z");
  cyl(a, glass, 0, 0, -3.71, 2.3, .5, "z");
  for (const s of both) {
    beam(a, snow, 0, 0, 6, s * 13, -45, 18, 2.1);
    box(a, white, s * 13, -42, 18, 6.71, 5.5, 7);
  }
}

function parliament(a) {
  const hall = group(a, 0, 0, 12);
  house(hall, buff, 90, 23, 15, 26, 3, white);
  for (let j = -13; j <= 13; j++) {
    const x = j * 3.3;
    box(hall, 0xad8353, x, 12, -8, .5, 24, .57);
    if (j % 2 === 0) turret(hall, x, 21, -7.5, 1.4, 4, buff, slate);
  }
  const t = group(a, 10, 0, -3);
  box(t, buff, 0, 22, 0, 12.8, 47, 12.8);
  for (let k = 0; k < 4; k++) {
    const wall = group(t);
    wall.rotation.y = k * Math.PI / 2;
    for (let i = -3; i <= 3; i++) {
      box(wall, 0x976a45, i * 1.72, 14, -6.4, 1.13, 27, .29);
      box(wall, white, i * 1.72 + .66, 14, -6.58, .24, 29, .42);
      box(wall, ink, i * 1.72, 48, -5.29, .96, 5, .3);
    }
    clock(wall, 0, 37, -6.65, 5.2);
    turret(wall, 5.3, 42, -5.3, 1.6, 8.6, buff, slate);
  }
  for (const y of [5, 15, 25, 29, 30, 44, 45]) box(t, white, 0, y, 0, 14.15, .63, 14.15);
  box(t, buff, 0, 48, 0, 10.7, 6.3, 10.7);
  cap(t, slate, 0, 51, 0, 13.3, 17);
  for (const [y, w] of [[54, 11.6], [58, 8.64], [62, 5.75]])
    box(t, gold, 0, y, 0, w, .52, w);
  turret(t, 0, 64, 0, 3.26, 4, 0xc88c43, slate);
}

function skyscraper(a, shard) {
  if (shard) {
    box(a, 0x35748d, 0, 15, 0, 26, 32, 26);
    for (let i = 0; i < 3; i++) {
      const fin = group(a, (i - 1) * 3.5, 0, 0);
      fin.rotation.y = i * .41;
      cap(fin, [0x379aba, 0x78cadb, 0x256593][i], 0, 0, 0, 34, 158 - 9 * i, 28);
      for (const s of both) beam(fin, snow, s * 17, 0, -14, 0, 158 - 9 * i, 0, .45);
    }
  } else {
    const radius = i => 15.4 * Math.sqrt(Math.max(.001, 1 - ((i - 6) / 11) ** 2));
    for (let i = 0; i < 17; i++) {
      const r = radius(i), u = radius(i + 1);
      cyl(a, i % 2 ? 0x4984a7 : 0x5899ae, 0, i * 5 + 2.5, 0, r, 5.02, "y", u);
      for (let j = 0; j < 14; j++) {
        const t = j * tau / 14 + i * .13;
        for (const side of both)
          beam(a, side > 0 ? ink : 0xaeccd7, r * Math.cos(t), i * 5, r * Math.sin(t),
            u * Math.cos(t + side * .13), i * 5 + 5, u * Math.sin(t + side * .13), side > 0 ? .75 : .25);
      }
    }
  }
}

export function bus(a) {
  box(a, red, 0, 2.52, 0, 3.5, 4.74, 12);
  box(a, snow, 0, 2.71, 0, 3.64, .18, 12.1);
  for (const s of both) {
    for (const y of [1.98, 4.05]) {
      for (let j = -3; j <= 3; j++) box(a, ink, 1.74 * s, y, j * 1.56, .14, 1.09, 1.43);
      box(a, ink, 0, y, s * 6, 3.25, 1.19, .12);
    }
    for (const z of [-3.84, 3.84]) {
      cyl(a, ink, s * 1.67, .68, z, .72, .44, "x");
      cyl(a, snow, s * 1.91, .68, z, .32, .1, "x");
    }
    lit(a, gold, s * 1.37, .93, -6, .38, .29, .32);
  }
}

export function london({ facade, sign, fountain }) {
  const castle = facade("Tower of London", 40);
  house(castle, white, 32, 23, 21, 7, 3, buff);
  for (const x of both)
    for (const z of both) turret(castle, 15 * x, 0, 9 * z, 6, 28, white, slate);
  skyscraper(facade("The Shard", 48), true);
  const market = facade("Borough Market", 29);
  house(market, 0x327661, 32, 7, 17, 6, 1);
  vault(market, 33, 17, 7, 5, 0, 0x6dc8b5, 10);
  sign(market, "BOROUGH MARKET", 0, 6, -9, 20, 2.4, "#12604a");
  const globe = facade("Shakespeare’s Globe", 35);
  cyl(globe, white, 0, 7, 0, 16, 15);
  for (const y of [1, 6, 10, 14]) cyl(globe, ink, 0, y, 0, 16.31, .48);
  for (let i = 0; i < 24; i++) {
    const rim = group(globe);
    rim.rotation.y = i * tau / 24;
    box(rim, ink, 0, 7, 16, .6, 14, .6);
    beam(rim, ink, 0, 6, 16, 4.1, 10, 15.6, .43);
  }
  cyl(globe, 0xba8343, 0, 16, 0, 17.6, 4.7, "y", 12);
  const tate = facade("Tate Modern", 36);
  house(tate, 0xae735d, 53, 22, 20, 12, 2, 0xcf8d78);
  box(tate, 0x916652, 0, 31, -8, 6, 63, 7);
  lit(tate, 0xaff1ff, 0, 64, -8, 6, 3, 7);
  eye(facade("London Eye", 35));
  parliament(facade("Big Ben", 38));
  const abbey = facade("Westminster Abbey", 44);
  house(abbey, white, 42, 25, 19, 7, 2, buff);
  for (const s of both) {
    const t = group(abbey, 14 * s, 0, -9);
    house(t, white, 11, 39, 11, 3, 3, buff);
    for (const i of both) for (const j of both) turret(t, 5 * i, 37, 5 * j, 1.94, 4, white, slate);
  }
  clock(abbey, 0, 18, -9.82, 5.7, true);
  const sq = facade("Trafalgar Square", 36);
  box(sq, white, 0, 1.6, 0, 12, 4, 12);
  cyl(sq, 0xa39487, 0, 19, 0, 1.76, 32);
  box(sq, buff, 0, 35, 0, 5, 1, 5);
  cyl(sq, slate, 0, 37.75, 0, 1, 4.64, "y", .7);
  ball(sq, slate, 0, 40.6, 0, .64);
  for (const x of both) fountain(group(sq, x * 21, 0, 0), false);
  const pauls = facade("St Paul’s Cathedral", 45);
  house(pauls, white, 46, 23, 22, 10, 2);
  portico(pauls, white, 25, 16, 16);
  cyl(pauls, buff, 0, 29, 0, 10, 12);
  for (let i = 0; i < 28; i++) {
    const bay = group(pauls);
    bay.rotation.y = i * tau / 28;
    colonnade(bay, white, 0, 23, 10.4, 1.21, 11, 2);
  }
  ball(pauls, slate, 0, 35.6, 0, 12, 15.7, 12);
  cyl(pauls, white, 0, 52, 0, 2.2, 5.1);
  churchCross(pauls, 0, 55, 0, 1.7);
  for (const x of both) turret(pauls, 18 * x, 19, -8, 8, 16, white, 0x52617a);
  skyscraper(facade("The Gherkin", 46), false);
}
