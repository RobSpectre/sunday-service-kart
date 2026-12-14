import * as T from "three";

// Paint the features in longitude/latitude so the smile wraps around the cheeks.
const paints = new Map();
export function face(id, skin, hair) {
  if (paints.has(id)) return paints.get(id);
  const canvas = document.createElement("canvas");
  const c = canvas.getContext("2d");
  if (!c.createLinearGradient)
    return new T.MeshStandardMaterial({ color: skin });
  canvas.width = 2048;
  canvas.height = 1024;
  const girl = id === 3 || id === 5,
    beard = id === 1 || id === 2;
  const ink = "#271329",
    locks = "#" + hair.toString(16).padStart(6, "0");
  function oval(x, y, w, h, fill, angle = 0) {
    c.beginPath();
    c.ellipse(x, y, w, h, angle, 0, Math.PI * 2);
    c.fillStyle = fill;
    c.fill();
  }
  function shape(path, color) {
    const p = new Path2D(path);
    c.fillStyle = color;
    c.fill(p);
    return p;
  }
  function gradient(y, h, ...colors) {
    const g = c.createLinearGradient(0, y, 0, y + h);
    colors.forEach((color, j) =>
      g.addColorStop(j / (colors.length - 1), color),
    );
    return g;
  }
  c.fillStyle = "#" + skin.toString(16);
  c.fillRect(0, 0, 2048, 1024);
  c.translate(512, 512);
  if (beard) {
    shape(
      "M-620 -60L-435 -60Q-373 155 -208 104Q-98 74 0 94Q106 74 208 104Q370 155 435 -60L620 -60V530H-620Z",
      locks,
    );
  }
  const iris = [
    "#24824d",
    "#bb5b21",
    "#1987c4",
    "#21ad97",
    "#4ea6d1",
    "#a5502e",
  ][id];
  for (const side of [-1, 1]) {
    c.save();
    c.scale(side, 1);
    const flush = c.createRadialGradient(232, 82, 2, 232, 82, 85);
    flush.addColorStop(0, "#ff664cc9");
    flush.addColorStop(1, "#fa533000");
    oval(232, 82, 86, 85, flush);
    if (id === 0 || id === 3)
      for (const [x, y] of [
        [198, 76],
        [235, 62],
        [256, 91],
      ])
        oval(x, y, 6, 6, "#b45133");
    c.translate(116, -30);
    c.rotate([0.09, 0.18, 0.11, -0.05, 0.01, -0.12][id]);
    if (id === 3) {
      c.scale(1.04, 0.93);
      oval(5, -20, 92, 113, gradient(-135, 224, "#281332", "#64406d", "#4f234500"), 0.17);
    }
    if (id === 5)
      shape(
        "M38 -86Q86 -84 109 -111Q105 -73 63 -50L106 -61Q98 -33 66 -27Z",
        ink,
      );
    oval(1, -6, 81, 108, ink);
    oval(0, 2, 77, 101, gradient(-94, 104, "#b5b8e4", "#ffffff"));
    const x = -15;
    oval(x, 2, 57, 87, ink);
    oval(x, 3, 51, 81, gradient(-80, 155, "#12112d", iris, iris));
    oval(x, -7, 35, 64, "#14102a");
    oval(x - side * 20, -48, 20, 25, "white");
    oval(x + side * 19, 32, 9, 11, "white");
    if (id === 3)
      shape(
        "M-80 -16 C-75 -106 -7 -149 54 -97 C78 -77 108 -82 146 -115 C133 -74 113 -46 82 -32 L79 12 C67 -85 -20 -145 -80 -16Z",
        "#190e29",
      );
    c.rotate([0.15, 0.18, 0.16, -0.12, 0.02, 0.04][id]);
    const brow = girl
      ? "M-72 -130Q-5 -189 82 -135Q2 -163 -72 -114Z"
      : "M-82 -156Q19 -184 90 -133Q33 -146 -65 -110Q-82 -110 -82 -156";
    shape(brow, locks);
    c.restore();
  }
  c.save();
  c.translate(0, [154, 156, 162, 145, 154, 152][id]);
  c.rotate([-0.075, 0.072, -0.14, 0, -0.1, 0.06][id]);
  c.scale(
    [1.08, 1.23, 1.06, 1.08, 1, 1.07][id],
    [1, 0.89, 0.62, 1.2, 0.78, 1][id],
  );
  const mouth = shape(
    "M-125 -30Q-119 -43 -85 -32Q0 -10 98 -39Q136 -52 121 -19Q75 82 0 82Q-79 82 -125 -30",
    id === 3 ? "#210e24" : "#47122b",
  );
  c.clip(mouth);
  oval(10, 90, 86, 49, id === 3 ? "#9e385d" : "#ff5372");
  shape("M-118 -32Q-4 2 119 -36L94 -2Q14 40 -97 -2Z", "#fffdf4");
  c.restore();
  const map = new T.CanvasTexture(canvas);
  map.colorSpace = T.SRGBColorSpace;
  map.anisotropy = 4;
  const mat = new T.MeshStandardMaterial({ map, roughness: 0.83 });
  paints.set(id, mat);
  return mat;
}
