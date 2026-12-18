import { group, box, ball, cyl } from "./scenery-parts.js";
import { beam } from "./landmark-parts.js";
import { arch, both, cap, churchCross, clock, gable, glass, gold, green, house, moving,
  ink, lit, portal, slate, snow, tau } from "./cosmo-parts.js";

const stone = 0x9a7965, warm = 0xffc78e, roof = 0xb7452b, bronze = 0x476264;

function needle(a, x, y, z, width, rise) {
  cap(a, slate, x, y, z, width, rise);
  cyl(a, gold, x, y + rise, z, .13, 1.8);
  ball(a, gold, x, y + rise + .72, z, .4);
}

function gothic(a, x, y, z, w, h) {
  const t = group(a, x, y, z);
  house(t, 0xbda98d, w, h, w, 3, 3, warm, ink);
  needle(t, 0, h, 0, w * 1.22, w * 1.96);
  for (const i of both) for (const j of both) {
    const px = i * w * .49, pz = j * w * .49;
    box(t, stone, px, h / 2 + 1.63, pz, 1.31, h + 3.27, 1.31);
    needle(t, px, h + 3.26, pz, w * .22, w * .74);
    needle(t, px * .61, h + w * .81, pz * .61, w * .23, w * .71);
  }
}

function gate(a, sign, text) {
  arch(a, stone, 0xc39a78, 11, 9, 11.4);
  for (const s of both) {
    box(a, stone, s * 18.5, 12.63, 0, 7.86, 28, 11.4);
    for (const z of both) {
      box(a, 0xb8967d, s * 21, 20, 5.46 * z, 2.22, 42, 2.32);
      needle(a, 21 * s, 41, z * 5.46, 3.51, 10);
      for (let j = 0; j < 9; j++) box(a, 0x745f52, 18.5 * s, j * 2.25, 5.77 * z, 7.76, .21, .29);
    }
  }
  box(a, stone, 0, 29.9, 0, 43.4, 17.45, 11.4);
  for (const y of [21.6, 29, 37, 38.6]) box(a, 0xbea087, 0, y, 0, 44, .57, 12.38);
  for (let j = -5; j <= 5; j++) {
    const x = j * 3.47;
    box(a, ink, x, 33, -5.71, 1.73, 5, .31);
    box(a, warm, x, 33, -5.94, .19, 4.87, .11);
    cyl(a, ink, x, 35.36, -5.83, .91, .28, "z");
    if (j % 2 === 0) {
      box(a, j % 4 ? roof : 0x232e68, x, 26, -5.75, 2.7, 3.68, .45);
      lit(a, gold, x, 26.2, -6.07, 1.86, .53, .14);
      lit(a, gold, x, 26, -6.07, .51, 2.34, .15);
    }
  }
  cap(a, slate, 0, 39, 0, 45, 14, 14);
  for (const x of [-14, 0, 14]) needle(a, x, x ? 43 : 51, 0, 4, x ? 9 : 8);
  sign(a, text, 0, 22.71, -6.71, 17, 1.95, "#7b2923");
}

export function charlesBridge(a) {
  // Two files of statues, each on a separate pedestal beside the river.
  for (let i = 0; i < 15; i++) {
    const d = (i - 7) * 17;
    for (const s of both) {
      const y = 5 * (1 - (d / 205) ** 2) ** 3;
      const plinth = group(a, s * 14.76, y, d);
      plinth.rotation.y = s * Math.PI / 2;
      box(plinth, stone, 0, .46, 0, 2.75, 2.45, 2.56);
      box(plinth, 0xd4ac8b, 0, 1.86, 0, 3, .52, 2.91);
      cyl(plinth, bronze, 0, 3.57, 0, .98, 3, "y", .51);
      ball(plinth, bronze, 0, 5.5, 0, .49, .62, .49);
      const arm = i % 2 ? 1.13 : .33;
      beam(plinth, bronze, -.36, 4.63, 0, -1.29, 4 + arm, -.33, .42);
      beam(plinth, bronze, .36, 4.63, 0, 1.16, 4.68 - arm, -.45, .47);
      if (i % 3 === 0) churchCross(plinth, -1.28, 4.4, -.28, 1.27);
      else cyl(plinth, gold, 0, 5.6, .37, .76, .15, "z");
    }
  }
}

function castle(a) {
  // Red roofs, a transverse nave, rose window and three distinctive towers.
  for (const s of both) {
    const wing = group(a, s * 43, 0, 8);
    house(wing, 0xefd6ae, 47, 17, 17, 12, 3);
    cap(wing, roof, 0, 17, 0, 49, 7, 19);
  }
  house(a, stone, 41, 31, 23, 8, 2);
  gable(a, 0x7a6560, 0, 31, 0, 39, 18, 23);
  for (const s of both) {
    gothic(a, s * 15, 0, -12, 10, 41);
    beam(a, slate, s * 20, 30, -11, 0, 49, -11, 1.4);
  }
  const tower = group(a, 10, 0, 16);
  house(tower, 0xb39574, 14, 56, 14, 3, 5);
  ball(tower, green, 0, 56, 0, 8.24, 7.8, 8.24);
  cyl(tower, green, 0, 68, 0, 3, 12, "y", .18);
  churchCross(tower, 0, 74, 0, 1.4);
  cyl(a, ink, 0, 23, -11.75, 8.29, 1.2, "z");
  for (let i = 0; i < 16; i++) {
    const rose = group(a, 0, 23, -12.5);
    rose.rotation.z = i * tau / 16;
    ball(rose, i % 2 ? 0x38a8cf : 0xcf3955, 0, 5, 0, .83, 2.61, .3);
    box(rose, warm, 0, 5.1, -.34, .19, 5.72, .22);
  }
  cyl(a, gold, 0, 23, -13.1, 2.23, .63, "z");
  for (let i = -1; i <= 1; i++) {
    const x = i * 6;
    box(a, ink, x, 5, -11.67, 5, 10, .81);
    gable(a, warm, x, 10, -11, 5.7, 4.1, 2.44);
  }
}

function petrin(a) {
  const point = (j, h) => {
    const r = 4.31 + 10 * (1 - h / 58) ** 2;
    return [Math.cos(j * tau / 8) * r, h, Math.sin(j * tau / 8) * r];
  };
  cyl(a, stone, 0, 2, 0, 14.5, 5);
  cyl(a, 0x9aaeb8, 0, 28, 0, 2.32, 55);
  for (let i = 0; i < 8; i++)
    for (let h = 4; h < 52; h += 4) {
      beam(a, ink, ...point(i, h), ...point(i, h + 4), .55);
      beam(a, slate, ...point(i, h), ...point(i + 1, h + 4), .24);
      beam(a, slate, ...point(i + 1, h), ...point(i, h + 4), .24);
      beam(a, ink, ...point(i, h), ...point(i + 1, h), .29);
    }
  for (const h of [20, 52]) {
    const r = h === 20 ? 11 : 6;
    cyl(a, snow, 0, h, 0, r, 4.1);
    cyl(a, glass, 0, h, 0, r + .14, 2.91);
  }
  cyl(a, ink, 0, 60, 0, .65, 15);
}

export function prague({ facade, world, route, mark, sign }) {
  for (const [name, label] of [["Old Town Bridge Tower", "KARLŮV MOST"], ["Powder Gate", "PRAŠNÁ BRÁNA"]])
    gate(portal(world, route, mark(name).d), sign, label);
  const c = facade("Clementinum", 38);
  house(c, warm, 51, 16, 23, 13, 3);
  house(group(c, 0, 14, 0), 0xffe8c1, 10, 19, 10, 3, 3);
  ball(c, green, 0, 35, 0, 6.49, 6, 6.49);
  cyl(c, gold, 0, 41, 0, .37, 4.87);
  ball(c, gold, 0, 44, 0, 1.68);
  const town = facade("Astronomical Clock", 31);
  house(town, 0xcc966a, 35, 17, 14, 7, 3);
  const hall = group(town, -6, 0, -7);
  house(hall, stone, 15, 36, 12, 4, 3, warm);
  needle(hall, 0, 36, 0, 16, 18);
  for (const x of both) for (const z of both) needle(hall, 7 * x, 35, z * 6, 3.1, 9);
  clock(hall, 0, 29, -6.21, 3.48);
  box(hall, 0xceab86, 0, 10, -6.65, 13, 20, 1.27);
  clock(hall, 0, 14.6, -7.68, 4.82, true);
  clock(hall, 0, 5, -7.68, 3.48, true);
  for (const s of both) box(hall, glass, s * 2.24, 21.6, -6.27, 2.24, 3.52, 1.32);
  const tyn = facade("Church of Our Lady before Týn", 37);
  house(tyn, 0xc99871, 39, 23, 23, 8, 3);
  gable(tyn, stone, 0, 23, 0, 32, 17, 21);
  for (const s of both) gothic(tyn, 14 * s, 0, -8, 10, s > 0 ? 39 : 42);
  ball(tyn, gold, 0, 29, -10.87, 2.62, 2.62, .4);
  const synagogue = facade("Old-New Synagogue", 34);
  house(synagogue, warm, 27, 10, 16, 5, 1);
  gable(synagogue, roof, 0, 10, 0, 28, 12, 17);
  for (let i = 0; i < 7; i++)
    box(synagogue, 0xb56c50, 0, 10 + 1.92 * i, -8.5, 28 - 4 * i, 2.11, 1.07);
  const metro = facade("Prague Metronome", 26);
  box(metro, stone, 0, 1.7, 0, 29, 4, 11);
  for (const s of both) beam(metro, ink, 9 * s, 4, 0, 0, 14, 0, .94);
  const wand = group(metro, 0, 14, 0);
  beam(wand, 0xec342f, 0, -10, 0, 0, 25, 0, .96);
  box(wand, 0xcb3123, 0, -9, 0, 4, 4.6, 3);
  moving(wand, "pendulum");
  cyl(metro, ink, 0, 14, 0, 2.93, 2.77, "z");
  castle(facade("Prague Castle", 53));
  const lane = facade("Golden Lane", 27);
  for (let i = -3; i <= 3; i++) {
    const home = group(lane, i * 8.24, 0, 0);
    house(home, [0x349eba, 0xec9651, 0xab4d33, 0xffda9c][(i + 3) % 4], 8, 6.45, 9, 3, 1);
    gable(home, roof, 0, 6.45, 0, 8.23, 3.63, 10);
  }
  petrin(facade("Petřín Tower", 37));
  const nicholas = facade("St Nicholas Church", 42);
  house(nicholas, warm, 47, 19, 24, 11, 3);
  cyl(nicholas, warm, 0, 24, 0, 12, 11);
  ball(nicholas, green, 0, 30, 0, 13, 13, 13);
  cyl(nicholas, green, 0, 43, 0, 3, 7);
  churchCross(nicholas, 0, 47, 0, 1.7);
  gothic(nicholas, 17, 0, -7, 8, 33);
}
