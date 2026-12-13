import { ribbon } from "./terrain.js";
import * as T from "three";

// Surface changes follow the course's control points, even when the bends move.
export function sharonRoad(world, route) {
  const { streets, cuts, length } = route;
  const stages = [
    [0, "dirt"],
    [cuts[0].end + 10, "blend"],
    [cuts[0].end + 26, "gravel"],
    [streets[3].start, "asphalt"],
    [streets[4].start - 104, "concrete"], // Grain elevator loading apron
    [streets[4].start + 112, "asphalt"],
    [streets[6].end - 236, "brick"], // St. Boniface
    [streets[7].end, "asphalt"],
    [streets[9].start - 50, "gravel"],
    [cuts[1].end + 10, "blend"],
    [cuts[1].end + 26, "dirt"],
  ];
  const materials = new Map();
  function section(type, start, end, cut = null, reverse = false) {
    const distance = (end - start) / (cut?.ratio || 1);
    const width = cut ? 9.2 : 15.18;
    const road = ribbon(route, start, end, {
      left: -width / 2,
      right: width / 2,
      cut,
      lift: cut ? 0.033 : -0.001,
      reverse,
      repeats: Math.round(distance / width),
    });
    if (!materials.has(type))
      materials.set(
        type,
        new T.MeshLambertMaterial({ map: paint(type), side: T.DoubleSide }),
      );
    world.add(new T.Mesh(road, materials.get(type)));
  }
  stages.forEach(([d, type], i) =>
    section(
      type,
      d,
      stages[i + 1]?.[0] ?? length,
      null,
      type === "blend" && stages[i + 1][1] === "dirt",
    ),
  );
  for (const cut of cuts) section("timber", cut.start, cut.end, cut);
  return (d) => stages.findLast(([start]) => d >= start)[1];
}

const textures = new Map();
function paint(type) {
  if (textures.has(type)) return textures.get(type);
  const canvas = document.createElement("canvas");
  const size = (canvas.width = canvas.height = 768);
  const ctx = canvas.getContext("2d");
  if (!ctx.createImageData) return null;
  let state = 627;
  const random = () => {
    state = (Math.imul(state, 1664525) + 1013904223) >>> 0;
    return state / 4294967296;
  };
  function rect(color, x, y, w, h) {
    ctx.fillStyle = color;
    ctx.fillRect(x, y, w, h);
  }
  function band(x, r, color) {
    const g = ctx.createLinearGradient(x - r, 0, x + r, 0);
    g.addColorStop(0, "#0000");
    g.addColorStop(0.5, color);
    g.addColorStop(1, "#0000");
    rect(g, x - r, 0, 2 * r, size);
  }
  const loose = type === "dirt" || type === "gravel";
  if (type === "blend") {
    // One reversible tile lets the gravel work its way into the farm soil.
    ctx.drawImage(paint("dirt").image, 0, 0);
    const grade = ctx.createLinearGradient(0, 0, 0, size);
    grade.addColorStop(0.09, "#0000");
    grade.addColorStop(0.91, "#000");
    ctx.globalCompositeOperation = "destination-in";
    rect(grade, 0, 0, size, size);
    ctx.globalCompositeOperation = "destination-over";
    ctx.drawImage(paint("gravel").image, 0, 0);
  } else if (loose) {
    const red = type === "dirt";
    rect(red ? "#c87940" : "#b9a589", 0, 0, size, size);
    // Two lanes of pressed wheel tracks, still visible in the distance.
    for (const x of [160, 264, 504, 608]) {
      band(x, 85, "#ffdf9c82");
      band(x, 30, "#72321863");
      band(x - 13, 9, "#63382147");
      band(x + 13, 9, "#63382147");
      if (red) {
        for (let y = 0; y < size; y += 12) {
          ctx.fillStyle = "#6424053c";
          ctx.beginPath();
          ctx.moveTo(x - 15, y + 1);
          ctx.lineTo(x, y + 7);
          ctx.lineTo(x + 15, y + 1);
          ctx.lineTo(x + 15, y + 5);
          ctx.lineTo(x, y + 11);
          ctx.lineTo(x - 15, y + 5);
          ctx.fill();
        }
      }
    }
    for (let i = 0; i < (red ? 1350 : 6000); i++) {
      const x = random() * size,
        y = random() * size;
      const w = 1 + random() ** 3 * (red ? 6 : 8);
      rect("#563a2860", x, y, w, w * 0.8);
      rect(i % 3 ? "#ffecd67a" : "#96745255", x - 1, y - 1, w, w * 0.55);
    }
    // Looser shoulders have a scattering of straw and stone chips.
    for (let i = 0; i < 650; i++) {
      const x = (i % 2 ? 0 : size) + (i % 2 ? 1 : -1) * random() * 120;
      const y = random() * size;
      rect(
        i % 3 ? "#48220d33" : "#ffe3a675",
        x,
        y,
        2 + random() * 4,
        random() * (red ? 25 : 10),
      );
    }
  } else if (type === "asphalt") {
    rect("#474956", 0, 0, size, size);
    for (const x of [374, 387]) rect("#ffbf37", x, 0, 7, size);
    for (const x of [54, 708]) rect("#fff8dd", x, 0, 6, size);
  } else if (type === "concrete") {
    rect("#78756e", 0, 0, size, size);
    for (let x = 0; x < size; x += 256)
      for (let y = 0; y < size; y += 192) {
        rect(random() > 0.5 ? "#aba59c" : "#afa99c", x + 1, y + 1, 253, 189);
        rect("#ffecc991", x + 2, y + 2, 250, 2);
        for (const s of [8, 244])
          for (const t of [8, 180]) rect("#665f58", x + s, y + t, 4, 4);
      }
    for (const x of [48, 700]) {
      rect("#423e3d", x, 0, 20, size);
      for (let y = -32; y < size; y += 32) {
        ctx.fillStyle = "#ffc340";
        ctx.beginPath();
        ctx.moveTo(x, y);
        ctx.lineTo(x + 20, y + 12);
        ctx.lineTo(x + 20, y + 28);
        ctx.lineTo(x, y + 16);
        ctx.fill();
      }
    }
  } else if (type === "brick") {
    rect("#824335", 0, 0, size, size);
    const colors = ["#ae5441", "#bf6351", "#bb5b43", "#aa4d3d", "#be6549"];
    for (let y = 0; y < size; y += 24)
      for (let x = y % 48 ? -24 : 0; x < size; x += 48) {
        rect(
          colors[Math.floor(random() * colors.length)],
          x + 1,
          y + 1,
          46,
          22,
        );
        rect("#ffe2c36e", x + 1, y + 1, 45, 2);
        rect("#75302c55", x + 1, y + 21, 46, 2);
      }
    for (const x of [53, 694]) rect("#ffc47799", x, 0, 21, size);
  } else {
    rect("#603418", 0, 0, size, size);
    for (let y = 0; y < size; y += 32) {
      rect(random() > 0.5 ? "#b57a43" : "#bd844f", 0, y + 2, size, 29);
      rect("#ffcf86", 0, y + 2, size, 2);
      for (let i = 0; i < 64; i++)
        rect(
          i % 2 ? "#ffd78345" : "#6728003d",
          random() * size,
          y + random() * 32,
          random() * 150,
          1,
        );
      for (const x of [50, 230, 534, 714]) rect("#613827", x, y + 14, 5, 5);
    }
  }
  if (type !== "blend") {
    if (!loose) for (const x of [160, 264, 504, 608]) band(x, 65, "#110e1720");
    for (const x of [24, 744]) band(x, 82, "#32142670");
    const pixels = ctx.getImageData(0, 0, size, size);
    const data = pixels.data;
    for (let i = 0; i < data.length; i += 4) {
      const grit = (random() - 0.5) * (loose ? 34 : 20);
      data[i] += grit;
      data[i + 1] += grit;
      data[i + 2] += grit;
    }
    ctx.putImageData(pixels, 0, 0);
  }
  const texture = new T.CanvasTexture(canvas);
  texture.colorSpace = T.SRGBColorSpace;
  if (type !== "blend") texture.wrapT = T.RepeatWrapping;
  texture.anisotropy = 8;
  textures.set(type, texture);
  return texture;
}
