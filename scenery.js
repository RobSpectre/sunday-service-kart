import * as T from "three";
import { box, ball, group, cyl } from "./scenery-parts.js";

// Wrap a hand-drawn band around the sky so the horizon survives distance fog.
import { palettes } from "./lighting-presets.js";
import { cloudCarnival, pumpkinParade } from "./catalog.js";
import { horizons } from "./gp-horizon.js";
export function panorama(venue) {
  const id = palettes[venue].background;
  const canvas = document.createElement("canvas"),
    w = (canvas.width = 4096),
    h = (canvas.height = 1024),
    c = canvas.getContext("2d");
  let seed = 45 + venue * 19;
  const rand = () =>
    (seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0) / 4294967296;
  function rect(color, ...args) {
    c.fillStyle = color;
    c.fillRect(...args);
  }
  function disc(color, x, y, r, b = r) {
    c.fillStyle = color;
    for (const cx of [x, x - w, x + w]) {
      if (cx + r < 0 || cx - r > w) continue;
      c.beginPath();
      c.ellipse(cx, y, r, b, 0, 0, Math.PI * 2);
      c.fill();
    }
  }
  const night = id === 3;
  const carnival = venue === cloudCarnival;
  const harvest = venue === pumpkinParade;
  if (harvest) {
    const twilight = c.createLinearGradient(0, 404, 0, 794);
    twilight.addColorStop(0, "#342571");
    twilight.addColorStop(.5, "#653f9b");
    twilight.addColorStop(.77, "#ce668c");
    twilight.addColorStop(1, "#ffb87b");
    rect(twilight, 0, 0, w, h);
  }
  if (night)
    for (let j = 0; j < 1100; j++)
      disc("#fff9cc", rand() * w, rand() * 630, 0.4 + rand());
  for (let j = 0; j < 36; j++) {
    let x = rand() * w,
      y = 320 + rand() * 325;
    const wisp = carnival ? c.createLinearGradient(0,y-59,0,y+53) : null;
    if (wisp) {
      wisp.addColorStop(0,"#ffffff");
      wisp.addColorStop(1,"#caecff");
    }
    for (let k = -3; k <= 3; k++)
      disc(
        wisp ?? (night ? "#a782ed18" : id === 1 ? "#ffdec84d" : "#ffffff70"),
        x + k * 27,
        y,
        48,
        12 + (3 - Math.abs(k)) * rand() * 13,
      );
  }
  const x = harvest ? 204 : ((910 + venue * 657) % 3760) + 110,
    y = harvest ? 628 : [446, 610, 400, 512][id];
  for (let r = 110; r > 30; r -= 6) disc("#fff8c20a", x, y, r);
  disc(harvest ? "#ffecbb" : night ? "#f6eaff" : "#fff7bf", x, y, harvest ? 43 : id === 1 ? 52 : 29);
  if (harvest) {
    disc("#ffdb9a", x - 14, y - 7, 11);
    disc("#ffdb9a", x + 14, y + 11, 7);
    disc("#ffdb9a", x + 3, y + 23, 4);
  } else if (night) disc("#432c79", x - 11, y - 8, 25);
  if (carnival) {
    // Three cloud shelves wrap beneath the floating raceway. The overhead
    // clouds above are shared with the rest of the sunny circuits.
    for (const [y, top, base] of [[790,"#dafaff","#abd9fb"],[836,"#fffaff","#97cdfa"],
      [948,"#edf9ff","#b7ccfe"]]) {
      const cloud=c.createLinearGradient(0,y-111,0,y+76);
      cloud.addColorStop(0,top);
      cloud.addColorStop(1,base);
      rect(cloud,0,y,w,h-y);
      for(let x=0;x<w;x+=87){
        const r=40+rand()*60;
        disc(cloud,x,y,1.7*r,r*.53);
        disc(cloud,x+r*.41,y-23,r*.71,r*.67);
      }
    }
  } else if (harvest) {
    for (let layer = 0; layer < 2; layer++) {
      const tint = layer ? "#542d72" : "#874884";
      for (let x = 0; x < w; x += 33) {
        const y = 755 + layer * 22 + 11 * Math.sin(16 * Math.PI * x / w + layer);
        disc(tint, x, y, 55, 29);
        if (rand() < .45) {
          rect(tint, x, y-35, 36, 34);
          for (let i = 0; i <= 18; i++) rect(tint, x+i, y-35-i, 36-i*2, 2);
          for (let i = 0; i < 3; i++) rect("#ffcc85",x+5+i*11,y-28,4,6);
        }
      }
    }
  } else if (horizons[venue]) {
    horizons[venue](c, { rect, disc, rand, w, h });
  } else for (let layer = 0; layer < 3; layer++) {
    const color = [
      ["#98cfc6", "#68b799", "#488c64"],
      ["#d68669", "#c45c45", "#8d4038"],
      ["#99bcd3", "#7899b6", "#526f91"],
      ["#635093", "#352b6a", "#201b4b"],
    ][id][layer];
    for (let u = 0; u < w; ) {
      const angle = (u / w) * Math.PI * 2;
      const hill = Math.sin(angle * 8 + layer) + Math.sin(angle * 20);
      if (id < 2) {
        const b = id
          ? 740 + layer * 20 + hill * 12
          : 770 + layer * 14 + hill * 8;
        if (id) {
          const r = 40 + rand() * 140;
          const top = b - 24 - Math.floor(rand() * 4) * 17;
          c.fillStyle = color;
          c.beginPath();
          c.moveTo(u - 35, 820);
          c.lineTo(u + 18, top);
          c.lineTo(u + r * 0.7, top);
          c.lineTo(u + r + 20, 820);
          c.fill();
          rect("#fbae6744", u + 18, top, r * 0.7 - 18, 6);
          u += r * 0.8;
        } else {
          rect(color, u, b, 15, 880 - b);
          disc(color, u, b, 46, 22 + rand() * 9);
          u += 14;
        }
      } else {
        const width = 23 + rand() * 49,
          top = Math.floor(
            742 + layer * 28 - (night ? 185 : 66) * rand() + hill * 16,
          );
        rect(color, u, top, width + 1, 860 - top);
        if (rand() < 0.4) {
          rect(color, u + 6, top - 12, width - 12, 12);
          rect(color, u + 13, top - 38, 2, 29);
          disc("#ff647e", u + 14, top - 38, 2);
        }
        for (let i = u + 5; i < u + width - 4; i += 8)
          for (let t = top + 6; t < 791; t += 11)
            if (rand() < 0.4)
              rect(
                night ? (rand() < 0.5 ? "#ffe990" : "#ce9bff") : "#dbf8ff99",
                i,
                t,
                4,
                6,
              );
        u += width;
      }
    }
  }
  // Fade the far skyline into the same haze as the track geometry.
  c.globalCompositeOperation = "destination-in";
  const fade = c.createLinearGradient(0, 720, 0, 816);
  fade.addColorStop(0, "#fff");
  fade.addColorStop(0.74, "#ffffffbd");
  fade.addColorStop(1, "#fff0");
  if (!carnival) rect(fade, 0, 0, w, h);
  const tex = new T.CanvasTexture(canvas);
  tex.generateMipmaps = false;
  tex.minFilter = T.LinearFilter;
  tex.colorSpace = T.SRGBColorSpace;
  tex.wrapS = T.RepeatWrapping;
  return tex;
}
const dark = 0x252139,
  cream = 0xfff1cc,
  red = 0xf33948,
  gold = 0xffbe19,
  aqua = 0x16d3c6;
export function cattle(a, i) {
  for (let j = 0; j < 3; j++) {
    const b = group(a, 2 * Math.sin(i + j), 0, j * 4 - 4);
    b.rotation.y = Math.sin(i + j) * 1.3;
    const hide = (i + j) % 2 ? 0x512f24 : cream;
    ball(b, hide, 0, 1.32, 0, 1.35, 0.74, 0.69);
    ball(b, dark, 0.65, 1.51, 0, 0.61, 0.65, 0.69);
    ball(b, hide, 1.3, 1.89, 0, 0.61, 0.59, 0.56);
    ball(b, 0xf7a592, 1.72, 1.67, 0, 0.36, 0.27, 0.43);
    for (const s of [-1, 1]) {
      ball(b, dark, 1.73, 2, 0.31 * s, 0.084);
      ball(b, hide, 1.29, 2.22, 0.58 * s, 0.17, 0.12, 0.31);
      for (const x of [-0.77, 0.77])
        box(b, hide, x, 0.53, 0.36 * s, 0.33, 1, 0.32);
    }
  }
}
export function market(a, s, i, night) {
  a = group(a);
  a.userData.breakable = "stall";
  const tint = [red, aqua, gold, 0xb565ff][i % 4];
  box(a, tint, 0, 0.81, 0, 2.6, 1.6, 4.6);
  box(a, cream, 0, 1.61, 0, 2.8, 0.18, 4.9);
  for (const z of [-2, 2]) box(a, dark, 0, 2.3, z, 0.14, 2, 0.14);
  for (let j = -4; j <= 4; j++) {
    const color = j % 2 ? tint : cream;
    for (const side of [-1, 1])
      box(a, color, side * 0.86, 3.4, j * 0.62, 1.99, 0.16, 0.63).rotation.z =
        -side * 0.48;
    box(a, color, s * 1.7, 2.83, j * 0.62, 0.13, 0.44, 0.63);
    if (night) box(a, gold, 0, 1.94, j * 0.39, 0.61, 0.54, 0.31);
    else
      ball(
        a,
        [red, gold, 0x77cf46][Math.floor((j + 4) / 3)],
        s * 0.24,
        1.92,
        j * 0.48,
        0.35,
      );
  }
}
export function taxi(a) {
  box(a, gold, 0, 0.84, 0, 2.3, 0.96, 5.2);
  box(a, 0x28435f, 0, 1.66, 0.23, 2, 0.86, 3.1);
  box(a, gold, 0, 2.11, 0.23, 2.12, 0.15, 3.26);
  box(a, cream, 0, 2.4, 0.24, 1.35, 0.5, 0.43);
  for (const s of [-1, 1]) {
    box(a, gold, s, 1.62, 0.24, 0.1, 0.84, 0.13);
    box(a, red, 0.83 * s, 0.93, -2.61, 0.52, 0.32, 0.08);
    for (const z of [-1.57, 1.57])
      ball(a, dark, 1.06 * s, 0.51, z, 0.25, 0.5, 0.5);
    for (let j = 0; j < 9; j++)
      box(
        a,
        dark,
        s * 1.16,
        1.02 + (j % 2) * 0.24,
        j * 0.24 - 1,
        0.06,
        0.24,
        0.24,
      );
  }
}
export function spectators(a, i, round = ball) {
  a.userData.spectators = i;
  for (let j = -3; j <= 3; j++) {
    const b = group(a, 0.32 * Math.sin(j), 0, j * 1.28),
      shirt = [red, gold, aqua, 0x7a52f1, 0x33af50][(i + j + 5) % 5],
      skin = [0xfac280, 0x9f5435, 0xfdd2ad][(i + j + 3) % 3];
    b.scale.setScalar(0.87 + 0.16 * Math.cos(i + j));
    box(b, dark, 0, 0.46, 0, 0.52, 0.92, 0.49);
    round(b, shirt, 0, 1.15, 0, 0.48, 0.64, 0.47);
    round(b, skin, 0, 1.99, 0, 0.54);
    round(b, shirt, 0, 2.27, 0, 0.58, 0.32, 0.58);
    for (const t of [-1, 1]) {
      round(b, dark, 0.5, 2, 0.18 * t, 0.066);
      box(b, shirt, 0, 1.58, 0.69 * t, 0.23, 1.18, 0.26).rotation.x = 0.68 * t;
      round(b, skin, 0, 2.05, 0.99 * t, 0.19);
    }
  }
}
export function dress(route, id, at, sign, reserved) {
  const { length, cuts, frame } = route;
  const roads = [];
  for (let d = 0; d < length; d += 5) roads.push(route.point(d));
  for (const cut of cuts) roads.push(...cut.path.getPoints(56));
  function free(d, x, r) {
    const p = frame(d, x).pos;
    p.y = 0;
    return !roads.some((q) => q.distanceToSquared(p) < (r + 8.7) ** 2);
  }
  const cities = id >= 2;
  // Fill the outer shoulder along bypasses, keeping the merge areas clear.
  for (const cut of cuts) {
    for (let i = 1; i < 18; i++) {
      const d = cut.start + (cut.span * i) / 18;
      const s = cut.side;
      const p = frame(d, s * 17, cut).pos;
      p.y = 0;
      if (roads.some((q) => q.distanceToSquared(p) < 14 ** 2)) continue;
      const a = at(d, s * 17, cut);
      if (id === 2) {
        // Alternating stacks of corrugated freight containers and yard lights.
        const h = i % 3 === 0 ? 2 : 1;
        for (let j = 0; j < h; j++) {
          const tint = [0x346597, 0xc44a32, 0x426e6e, 0xf7ae22][(i + j) % 4];
          box(a, tint, 0, 1.95 + j * 3.9, 0, 5, 3.9, 8.7);
          for (let z = -4; z < 4.2; z += 0.66)
            box(a, 0x494c63, s * 2.53, 1.98 + j * 3.9, z, 0.13, 3.65, 0.1);
        }
        if (i % 4 === 0) {
          box(a, dark, 3 * s, 6, 0, 0.18, 12, 0.18);
          box(a, cream, 3 * s, 12, 0, 1.5, 1, 3.4);
        }
      } else if (id === 0) {
        for (let j = -2; j < 3; j++) {
          const b = group(a, j * 0.49, 0, j * 2);
          box(b, 0x3d872e, 0, 1.5, 0, 0.13, 3, 0.13);
          for (let k = 0; k < 8; k++)
            ball(
              b,
              gold,
              0.51 * Math.cos(k * 0.7854),
              3 + 0.51 * Math.sin(k * 0.7854),
              0,
              0.31,
              0.3,
              0.14,
            );
          ball(b, 0x682e1d, 0, 3, -0.11, 0.45, 0.45, 0.2);
        }
      } else {
        const autumn = id === 1;
        box(a, 0x64352a, 0, 2.6, 0, 0.72, 5.2, 0.72);
        for (let j = 0; j < 3; j++)
          ball(
            a,
            autumn
              ? [0xc54424, 0xf7871c, gold][j]
              : [0x175448, 0x28714a, 0x82b334][j],
            0,
            4.8 + 1.6 * j,
            0,
            3.6 - j * 0.7,
            2.45,
            3.6 - j * 0.7,
          );
      }
    }
  }
  // Suspended festival lights in town and fairground pennants in the countryside.
  for (let d = 47, i = 0; d < length - 24; d += cities ? 88 : 177, i++) {
    if (reserved?.(d, 0)) continue;
    if (!free(d, 10.4, 1) || !free(d, -10.4, 1)) continue;
    const a = at(d);
    for (const s of [-1, 1]) box(a, dark, 10.35 * s, 5.65, 0, 0.16, 11.3, 0.16);
    for (let j = -10; j <= 10; j++) {
      const y = 9.1 + j * j * 0.019;
      box(a, dark, j, y, 0, 1.13, 0.073, 0.073).rotation.z = j * 0.038;
      const tint = [red, gold, cream, aqua][(j + 10 + i) % 4];
      if (cities) {
        ball(a, id === 3 ? tint : 0xffed95, j, y - 0.23, 0, 0.17, 0.24, 0.17);
      } else {
        box(a, tint, j, y - 0.29, 0, 0.81, 0.54, 0.07);
        box(a, tint, j, y - 0.6, 0, 0.53, 0.53, 0.07).rotation.z = Math.PI / 4;
      }
    }
  }
  for (let i = 0, d = 23; d < length; d += cities ? 23 : 32, i++) {
    const s = i % 2 ? 1 : -1;
    if (
      !reserved?.(d, s) &&
      free(d, s * 11.8, 2.8)
    ) {
      const a = at(d, 11.8 * s);
      if (i % 5 === 0) {
        a.rotation.y += (s * Math.PI) / 2;
        spectators(a, i);
      } else if (id === 3 && i % 3) taxi(a);
      else if (cities || (id === 1 && d < 515)) market(a, s, i, id === 3);
      else {
        const stack = group(a);
        stack.userData.breakable = "hay";
        for (let k = 0; k < 3; k++) {
          const b = group(stack, 0, k === 2 ? 1.55 : 0, k === 2 ? 0 : k ? 1 : -1);
          box(b, 0xffbf31, 0, 0.79, 0, 2.4, 1.53, 1.86);
          for (const x of [-0.72, 0.72])
            box(b, 0xba6828, x, 0.79, 0, 0.095, 1.56, 1.89);
        }
      }
    }
    if (cities) {
      // A second row of warehouse roofs and apartment blocks closes gaps at junctions.
      for (const side of [-1, 1]) {
        if (!free(d, side * 63, 18)) continue;
        const b = at(d, side * 63);
        const h = id === 3 ? 26 + (i % 5) * 5 : 9 + (i % 4) * 2.5;
        box(
          b,
          [0x99544d, 0xb36942, 0x754951][i % 3],
          0,
          h / 2,
          0,
          19,
          h,
          22,
        ).userData.surface = "brick";
        box(b, dark, 0, h, 0, 20, 0.72, 23);
        for (let y = 3; y < h - 1; y += 4)
          for (let z = -9; z < 10; z += 3)
            box(
              b,
              id === 3 && (z + y + i) % 3 ? 0xffcd75 : 0x223959,
              side * 9.55,
              y,
              z,
              0.19,
              2.24,
              1.81,
            );
        if (id === 2 && i % 5 === 0)
          sign(b, "OLD TOWN", 0, h - 2, -11.1, 16, 3, "#87351f");
      }
      continue;
    }
    for (const side of [-1, 1]) {
      if (reserved?.(d, side)) continue;
      if (!free(d, side * 46, 20)) continue;
      const a = at(d, side * 46);
      if (id === 0) {
        for (let k = -8; k <= 8; k++)
          box(
            a,
            k % 2 ? 0xe4a622 : 0xffd448,
            k * 1.64,
            0.53,
            0,
            1.46,
            1.25,
            32.3,
          );
        if (i % 4 === 0) {
          for (const z of [-4, 4]) {
            const silo = group(a, 0, 0, z);
            cyl(silo, 0xabbcd0, 0, 8, 0, 3.8, 16);
            cyl(silo, 0x637b95, 0, 17, 0, 4, 2, "y", 0.25);
            for (let y = 2; y <= 16; y += 3)
              cyl(silo, cream, 0, y, 0, 3.85, 0.18);
          }
        }
      } else {
        if (i % 3 === 0) {
          for (let j = 0; j < 4; j++)
            box(
              a,
              [0x983c26, 0xbf5433, 0xe08850, 0x92a64b][j],
              0,
              2 + 4 * j,
              0,
              31 - 4 * j,
              4.15,
              31 - j * 3,
            );
        } else cattle(a, i);
      }
    }
  }
}
