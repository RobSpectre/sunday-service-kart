import * as T from "three";
import { group, box, cyl, ball, luminous } from "./scenery-parts.js";
import { beam, frontage, vault } from "./landmark-parts.js";

const mint = 0x75baa2, cream = 0xffebbe, blue = 0x32476e, dark = 0x182033;
const sides = [-1, 1];
const light = (...args) => luminous(box(...args));

export function pierA(a, s, sign) {
  const b = frontage(a, s);
  const green = 0x295f59, wood = 0x704933;
  box(b, wood, 0, 1.12, 0, 45, 0.68, 16.2).userData.surface = "boards";
  box(b, 0xd3cec1, 0, 5.68, 0, 40, 8.41, 11.32);
  for (const side of sides) {
    const wall = group(b);
    wall.rotation.y = side > 0 ? 0 : Math.PI;
    box(wall, mint, 0, 11.15, -3.02, 41, 0.43, 6.86).rotation.x = -0.43;
    for (let j = -5; j <= 5; j++) {
      const x = j * 3.87;
      cyl(wall, wood, x, 0.58, -7.78, 0.35, 4.74);
      cyl(wall, cream, x, 2.85, -7.78, 0.4, 0.24);
      box(wall, green, x, 5.91, -5.81, 0.24, 8.71, 0.48);
      for (const y of [3.52, 7.92])
        for (const dx of [0.93, 2.87])
          if (j < 5) box(wall, blue, x + dx, y, -5.72, 1.39, 2.87, 0.24);
    }
    for (const y of [2.38, 5.72, 9.97])
      box(wall, green, 0, y, y < 3 ? -7.82 : -5.87, 40, 0.22, 0.32);
  }
  // The timber walkway ties the pier to the esplanade. Keep the race-side
  // barrier closed, as this decorative deck sits over simulated deep water.
  box(b, wood, 13, 0.79, -17.3, 4.7, 0.49, 19).userData.surface = "boards";
  for (const x of [10.86, 15.14]) {
    box(b, green, x, 2.01, -17.3, 0.15, 0.19, 19);
    for (let i = 0; i < 5; i++)
      cyl(b, wood, x, 0.21, -8.81 - i * 4.49, 0.21, 3.92);
  }
  for (const side of sides) {
    const gable = group(b, side * 20.17, 0, 0);
    gable.rotation.y = -side * Math.PI / 2;
    for (let j = -2; j <= 2; j++) {
      box(gable, green, j * 2.23, 5.71, 0, 2.06, 8.37, 0.22);
      for (const h of [3.72, 7.81])
        box(gable, blue, j * 2.23, h, -0.21, 1.58, 3.31, 0.27);
    }
    for (const h of [2.3, 5.83, 9.63])
      box(gable, cream, 0, h, -0.34, 11.19, 0.19, 0.16);
  }
  const tower = group(b, -16.09, 1.31, -3.51);
  box(tower, 0xd0d2cb, 0, 8.11, 0, 6.03, 16.22, 6.03);
  box(tower, green, 0, 16.3, 0, 6.38, 0.42, 6.38);
  box(tower, dark, 0, 19.2, 0, 6.16, 5.83, 6.16);
  for (let k = 0; k < 4; k++) {
    const wall = group(tower);
    wall.rotation.y = k * Math.PI / 2;
    for (const x of [-2.83, 2.83]) box(wall, green, x, 11, -3.04, 0.25, 22, 0.25);
    box(wall, green, 0, 13.44, -3.05, 1.61, 3.71, 0.12);
    for (let j = 0; j < 6; j++)
      box(wall, 0x87bca7, 0, 12.02 + j * 0.56, -3.18, 1.38, 0.21, 0.14);
    sign(wall, "PIER A", 0, 16.97, -3.15, 6.07, 1.07, "#346059");
    luminous(cyl(wall, 0xffe4ae, 0, 19.84, -3.19, 2.19, 0.2, "z"));
    for (let j = 0; j < 12; j++) {
      const hour = group(wall, 0, 19.84, -3.34);
      hour.rotation.z = j * Math.PI / 6;
      box(hour, green, 0, 1.8, 0, 0.16, j % 3 ? 0.37 : 0.56, 0.09);
    }
    beam(wall, dark, 0, 19.84, -3.41, 1.08, 20.39, -3.41, 0.22);
    beam(wall, dark, 0, 19.84, -3.41, -0.71, 21.19, -3.41, 0.15);
  }
  box(tower, green, 0, 22.28, 0, 6.63, 0.43, 6.63);
  cyl(tower, mint, 0, 26.01, 0, 4.69, 7.21).userData.shape = "spire";
  cyl(tower, green, 0, 29.52, 0, 0.081, 2.16);
  ball(tower, cream, 0, 30.36, 0, 0.22);
}

// Paint the two long, vertical blade signs at their native aspect ratio.
// The opaque panel reads well from the chase camera as well as on foot.
function neon(type, word, w, h) {
  const canvas = document.createElement("canvas");
  canvas.width = type === "blade" ? 192 : 768;
  canvas.height = type === "blade" ? 1536 : 256;
  const c = canvas.getContext("2d");
  if (!c.fillText) return null;
  c.fillStyle = type === "blade" ? "#260e38" : "#392d37";
  c.fillRect(0, 0, canvas.width, canvas.height);
  c.textAlign = "center";
  c.textBaseline = "middle";
  c.lineJoin = "round";
  c.lineWidth = 10;
  if (type === "blade") {
    c.shadowColor = c.strokeStyle = "#009fff";
    c.shadowBlur = 15;
    c.strokeRect(9, 9, 174, 1518);
    c.font = "900 146px 'Barlow Condensed', sans-serif";
    c.shadowColor = c.strokeStyle = "#ff052b";
    c.fillStyle = "#ffe5d4";
    for (let i = 0; i < word.length; i++) {
      const y = 108 + i * 147;
      c.strokeText(word[i], 96, y);
      c.fillText(word[i], 96, y);
    }
  } else {
    c.shadowColor = c.strokeStyle = "#ff9300";
    c.shadowBlur = 18;
    c.lineWidth = 8;
    c.fillStyle = "#ffe157";
    c.font = "italic 400 152px 'Alfa Slab One', serif";
    c.strokeText(word, 376, 91, 701);
    c.fillText(word, 376, 91, 701);
    c.font = "400 76px Bungee, sans-serif";
    c.strokeText("S U G A R", 384, 204, 590);
    c.fillText("S U G A R", 384, 204, 590);
  }
  const map = new T.CanvasTexture(canvas);
  map.colorSpace = T.SRGBColorSpace;
  map.anisotropy = 8;
  return new T.Mesh(new T.PlaneGeometry(w, h), new T.MeshBasicMaterial({ map }));
}

export function radioCity(a, s, sign) {
  const b = frontage(a, s);
  const limestone = 0xa28586, red = 0xff294b, tube = 0x228aff;
  box(b, limestone, 0, 19, 0, 36, 38, 16);
  box(b, 0x423557, 0, 43.9, 2, 32, 36, 11);
  for (let i = -5; i <= 5; i++) {
    const x = i * 2.86;
    box(b, 0x9d7894, x, 50, -3.58, 0.58, 24, 0.26);
    for (let j = 0; j < 6; j++) {
      const lit = (i + j * 3) % 5 === 1;
      (lit ? light : box)(b, lit ? cream : dark, x + 1.34, 40.5 + j * 3.74, -3.69, 1.84, 2.97, 0.37);
    }
  }
  for (let i = -2; i <= 2; i++) {
    box(b, dark, 18.09, 16, i * 2.83, 0.24, 29, 2.11);
    light(b, i % 2 ? red : tube, 18.26, 16, i * 2.83, 0.18, 27, 0.33);
  }
  const blade = neon("blade", "RADIO CITY", 3.34, 17.74);
  for (const x of [-14.8, 0, 14.8]) {
    box(b, dark, x, 17.51, -9.26, 0.68, 19.88, 3.91);
    for (const side of sides) {
      const panel = blade?.clone();
      if (panel) {
        panel.rotation.y = side * Math.PI / 2;
        panel.position.set(x + side * 0.36, 17.89, -9.32);
        b.add(panel);
      }
      light(b, tube, x + side * 0.27, 17.89, -11.23, 0.13, 18.93, 0.11);
    }
  }
  for (let j = -5; j <= 5; j++) {
    const x = j * 3.13;
    box(b, dark, x, 2.72, -8.11, 2.91, 5.48, 0.28);
    box(b, blue, x, 2.59, -8.29, 2.39, 4.27, 0.12);
    light(b, cream, x, 2.41, -8.38, 0.084, 4.36, 0.13);
    if (j % 3) {
      box(b, dark, x, 21.25, -8.12, 1.48, 23.24, 0.27);
      light(b, 0xffc350, x, 20.28, -8.33, 0.61, 20.12, 0.27);
    }
  }
  box(b, dark, 0, 6.8, -9.72, 36.42, 3.33, 4.88);
  for (const y of [5.12, 5.52, 8.52])
    light(b, y === 5.52 ? red : tube, 0, y, -9.72, 36.74, 0.21, 5.16);
  for (let x = -18; x <= 18; x += 0.77)
    for (const z of [-9.38, -11.35]) light(b, cream, x, 4.97, z, 0.38, 0.25, 0.41);
  sign(b, "RADIO CITY MUSIC HALL", 0, 7.04, -12.22, 29, 2.15, "#981935");
  for (const side of sides)
    sign(b, "MUSIC HALL", side * 18.27, 6.99, -9.72, 4.72, 2.23, "#981935", -side * Math.PI / 2);
}

export function refinery(a, s, sign) {
  const b = frontage(a, s);
  const brick = 0xa45539, ledge = 0xbd6848, shadow = 0x612e2c;
  box(b, brick, 0, 10, 0, 43, 20, 15.8).userData.surface = "brick";
  for (const y of [0.79, 7.6, 19.79]) box(b, ledge, 0, y, 0, 44, 0.63, 16.35);
  for (let j = -8; j <= 8; j++) {
    const x = j * 2.49;
    for (let i = 0; i < 4; i++) {
      const y = 3.03 + i * 4.48;
      const paint = (j + 2 * i) % 5 === 1 ? 0xf4ab5d : 0x302939;
      box(b, paint, x, y, -8.06, 1.44, 2.82, 0.34);
      cyl(b, paint, x, y + 1.38, -8.06, 0.72, 0.31, "z");
      box(b, shadow, x, y + 0.28, -8.29, 0.12, 3.43, 0.13);
    }
    if (!(j % 2)) box(b, ledge, x + 1.23, 10.42, -8.21, 0.47, 18.84, 0.48);
  }
  for (const side of sides) {
    const wall = group(b, side * 21.56, 0, 0);
    wall.rotation.y = -side * Math.PI / 2;
    for (let j = -2; j <= 2; j++) {
      const x = 3.08 * j;
      box(wall, ledge, x + 1.52, 10, -0.18, 0.5, 19.12, 0.62);
      for (let k = 0; k < 4; k++) {
        const h = 3.15 + k * 4.54;
        const glass = (k * 2 + j) % 4 === 1 ? 0xffb261 : dark;
        box(wall, shadow, x, h, -0.11, 2.36, 3.34, 0.27);
        box(wall, glass, x, h, -0.27, 1.96, 2.71, 0.23);
        box(wall, shadow, x, h, -0.4, 0.16, 2.8, 0.11);
      }
    }
  }
  vault(b, 41.33, 14.93, 20.18, 8.09, 0, 0x79cdee, 23);
  // The single masonry smokestack is offset from the barrel-vaulted glass.
  box(b, brick, 7.61, 12.23, -7.1, 6.44, 24.6, 5.21).userData.surface = "brick";
  cyl(b, brick, 7.61, 32.5, -7.1, 2.48, 17.3, "y", 1.72).userData.surface = "brick";
  for (let k = 0; k <= 6; k++)
    cyl(b, shadow, 7.61, 25.28 + 2.51 * k, -7.1, 2.49 - k * 0.11, 0.18);
  const lettering = neon("refinery", "Domino", 17.66, 8.51);
  if (lettering) {
    lettering.rotation.y = Math.PI;
    lettering.position.set(-6.72, 24.11, -8.19);
    b.add(lettering);
  }
  for (const x of [-13.51, 0]) box(b, dark, x, 24.21, -7.83, 0.27, 8.91, 0.34);
  sign(b, "DOMINO PARK", 0, 5.26, -10.11, 14.83, 2.34, "#205457");
  box(b, dark, 0, 5.26, -9.33, 15.14, 2.63, 1.49);
  for (const x of [-18.98, -15.21, -11.44]) {
    cyl(b, mint, x, 3.25, -10.54, 1.55, 6.53);
    for (const y of [1.22, 5.1, 6.4]) cyl(b, 0x346264, x, y, -10.54, 1.61, 0.17);
    ball(b, mint, x, 6.55, -10.54, 1.51, 0.45, 1.52);
  }
}
