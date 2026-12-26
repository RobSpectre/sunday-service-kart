// Hand-painted far horizons for circuits that need more than a stock skyline.
// The band is 4096 px round. East is at .5, south .75, west 1 and north .25;
// the horizon line is y = 788 and ten degrees up is y = 675.
import { monaco } from "./grand-prix-routes.js";

function ridge(c, color, from, to, base, points) {
  const w = 4096;
  c.fillStyle = color;
  for (const shift of [-w, 0, w]) {
    c.beginPath();
    c.moveTo(from * w + shift, 880);
    for (const [u, high] of points) c.lineTo((from + (to - from) * u) * w + shift, base - high);
    c.lineTo(to * w + shift, 880);
    c.fill();
  }
}

// Mountains stand behind the city from the south-west round to the north-east.
// The rest is open sea with a low cape and a few sails.
function riviera(c, { rect, disc, rand, w }) {
  const wave = (n, k, size) => Array.from({ length: n + 1 }, (_, i) => {
    const u = i / n, fade = Math.min(1, u * 7, (1 - u) * 7);
    return [u, fade * size * (.72 + .2 * Math.sin(u * 19 + k) + .13 * Math.sin(u * 47 + k * 2) + .06 * rand())];
  });
  ridge(c, "#a9c6de", .8, 1.43, 790, wave(60, 1, 158));
  ridge(c, "#8fb0c4", .82, 1.42, 794, wave(64, 4, 112));
  // The Dog's Head: a sheer pale cliff with a flat crown, west of the harbour.
  ridge(c, "#b8c3c4", .9, 1.02, 796, [[0, 20], [.1, 92], [.2, 158], [.27, 206], [.36, 222], [.52, 214], [.6, 196], [.66, 150], [.78, 128], [1, 30]]);
  ridge(c, "#cfd2c8", .925, .985, 760, [[0, 30], [.12, 116], [.24, 172], [.5, 178], [.72, 164], [.8, 120], [1, 44]]);
  ridge(c, "#86aa8c", .84, 1.4, 798, wave(70, 7, 74));
  // Pale rows of houses climbing out of the haze, nearest last.
  const rows = 9;
  c.globalAlpha = .5;
  for (let row = 0; row < rows; row++) for (let u = .85; u < 1.39; u += .0021 + rand() * .0026) {
    const edge = Math.min(1, (u - .85) * 14, (1.39 - u) * 14), y = 800 - (rows - row) * 11 * edge - rand() * 5;
    if (rand() < .22) continue;
    const x = (u % 1) * w, wide = 9 + rand() * 9, tall = 9 + rand() * (row % 3 ? 11 : 24);
    rect(["#e9e3d8", "#e8d3bd", "#e3c2b0", "#eee9de", "#cfdbe0"][Math.floor(rand() * 5)], x, y - tall, wide, tall + 14);
    if (rand() < .4) rect("#cf9478", x - 1, y - tall - 3, wide + 2, 3);
    for (let k = 3; k < tall; k += 5) rect("#93b0c0", x + 2, y - tall + k, wide - 4, 2);
  }
  c.globalAlpha = 1;
  ridge(c, "#93b9cf", .4, .53, 792, wave(26, 2, 34));
  for (let i = 0; i < 15; i++) {
    const x = (.44 + .36 * rand()) * w, y = 787, r = 9 + rand() * 13;
    c.fillStyle = i % 4 ? "#ffffff" : "#ff9d8c";
    c.beginPath();
    c.moveTo(x, y - r * 2);
    c.lineTo(x + r, y);
    c.lineTo(x - r * .25, y);
    c.fill();
  }
  disc("#ffffff55", .62 * w, 791, 300, 5);
}

export const horizons = { [monaco]: riviera };
