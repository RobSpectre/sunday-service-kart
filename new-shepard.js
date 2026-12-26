import * as T from "three";

// Wrap the paint around the rocket, including both flanks. The lathed parts
// use +Z for the nose and share the same centerline as the exhaust effect.
const center = 0.88;
const white = 0xf6fbff,
  booster = 0x0955c6,
  navy = 0x112544,
  silver = 0xa3b5ce;

function wrap(width, height, paint) {
  const canvas = document.createElement("canvas");
  canvas.width = width;
  canvas.height = height;
  const c = canvas.getContext("2d");
  if (!c.createLinearGradient) return null;
  c.fillStyle = "#f6fbff";
  c.fillRect(0, 0, width, height);
  paint(c);
  const map = new T.CanvasTexture(canvas);
  map.colorSpace = T.SRGBColorSpace;
  map.wrapS = T.RepeatWrapping;
  map.anisotropy = 8;
  return map;
}

export function livery(c) {
  for (const side of [-1, 1]) {
    c.save();
    c.translate(side === 1 ? 512 : 1536, 601);
    c.rotate((side * Math.PI) / 2);
    c.fillStyle = "#004ca7";
    c.textAlign = "center";
    c.font = "bold 97px sans-serif";
    c.fillText("B L U E   O R I G I N", 0, 115, 806);
    // Both feather tips point toward the nose.
    c.scale(-side, 1);
    c.translate(-48, -60);
    c.rotate(-0.082);
    const color = c.createLinearGradient(-510, 0, 510, 0);
    color.addColorStop(0, "#142f83");
    color.addColorStop(0.55, "#075ad3");
    color.addColorStop(1, "#00abef");
    c.fillStyle = color;
    c.fill(new Path2D("M-526 25 Q-190 -25 505 -4 Q-160 -10 -508 38Z"));
    for (let i = 0; i < 26; i++) {
      const t = i / 26,
        x = -423 + i * 33,
        y = 10 * (1 - t) ** 2 - 3;
      const spread = Math.sin(Math.PI * (t * 0.93 + 0.07));
      for (const s of [-1, 1]) {
        const h = s * (s === 1 ? 86 : 127) * Math.pow(spread, 0.75);
        const sweep = 94 - 46 * t;
        c.beginPath();
        c.moveTo(x, y + 6 * s);
        c.quadraticCurveTo(x + sweep * 0.65, y + h * 0.4, x + sweep, y + h);
        c.lineTo(x + sweep + 24, y + h + 3 * s);
        c.quadraticCurveTo(
          x + sweep * 0.65 + 26,
          y + h * 0.4,
          x + 31,
          y + 7 * s,
        );
        c.fill();
      }
    }
    c.restore();
  }
}

// Ada flies her own colours: a comet and stars down each flank.
export function comet(c) {
  const star = (x, y, r, color) => {
    c.beginPath();
    for (let i = 0; i < 10; i++) {
      const a = i * Math.PI / 5, k = i % 2 ? r * .46 : r;
      c.lineTo(x + k * Math.sin(a), y - k * Math.cos(a));
    }
    c.fillStyle = color;
    c.fill();
  };
  c.fillStyle = "#ff7a1f";
  c.fillRect(0, 1190, 2048, 90);
  c.fillStyle = "#ffd23b";
  c.fillRect(0, 1168, 2048, 22);
  for (const side of [-1, 1]) {
    c.save();
    c.translate(side === 1 ? 512 : 1536, 601);
    c.rotate((side * Math.PI) / 2);
    c.textAlign = "center";
    c.font = "400 176px Bungee, sans-serif";
    c.lineJoin = "round";
    c.lineWidth = 26;
    c.strokeStyle = "#2b1c5c";
    c.strokeText("ADA", 0, 178, 760);
    c.fillStyle = "#ff4fcf";
    c.fillText("ADA", 0, 178, 760);
    c.scale(-side, 1);
    c.translate(-20, -76);
    const tail = c.createLinearGradient(-540, 0, 420, 0);
    tail.addColorStop(0, "#7b3df0");
    tail.addColorStop(.5, "#e0309f");
    tail.addColorStop(1, "#ff7ade");
    c.fillStyle = tail;
    c.fill(new Path2D("M-560 -72 Q-60 -120 420 -92 Q520 -70 420 34 Q-20 62 -520 26 Q-300 6 -430 -8 Q-260 -26 -560 -72Z"));
    star(424, -30, 132, "#2b1c5c");
    star(424, -30, 106, "#ffd23b");
    for (const [x, y, r] of [[-330, -170, 30], [-90, -196, 40], [150, -186, 27], [-470, 92, 26], [560, 116, 32]])
      star(x, y, r, "#ff4fcf");
    c.restore();
  }
}

function windows(c) {
  const sky = c.createLinearGradient(0, 72, 62, 340);
  sky.addColorStop(0, "#080f29");
  sky.addColorStop(0.48, "#163168");
  sky.addColorStop(0.653, "#116bb8");
  sky.addColorStop(0.69, "#72dafe");
  sky.addColorStop(0.71, "#132453");
  sky.addColorStop(1, "#011325");
  const pane = new Path2D(
    "M-73 78 Q0 60 73 78 Q101 82 96 119 L75 283 Q72 310 44 312 H-44 Q-72 310 -75 283 L-96 119 Q-101 82 -73 78Z",
  );
  for (let i = 0; i < 6; i++) {
    c.save();
    c.translate(128 + i * 256, 0);
    for (const [width, color] of [
      [32, "#a9bfd4"],
      [21, "#ecf9ff"],
      [13, "#101a2e"],
    ]) {
      c.lineWidth = width;
      c.strokeStyle = color;
      c.stroke(pane);
    }
    c.fillStyle = sky;
    c.fill(pane);
    c.clip(pane);
    c.fillStyle = "#ccefff38";
    c.fill(new Path2D("M-136 263L2 60H44L-94 263ZM-62 238L53 60H65L-50 238Z"));
    c.restore();
  }
}

// Horizontal, open-seat racer with a squat crew capsule, a single engine
// bell and swept stabilizers. Wheels and rider pivot in the vehicle root.
export function newShepard(g, blue = booster, art = livery, glow = 0x80faff) {
  const materials = new Map();
  function mesh(geometry, color, x = 0, y = center, z = 0) {
    if (!materials.has(color))
      materials.set(
        color,
        new T.MeshStandardMaterial({
          color,
          metalness: color === silver ? 0.5 : 0.12,
          roughness: color === silver ? 0.35 : 0.3,
        }),
      );
    const m = new T.Mesh(geometry, materials.get(color));
    m.position.set(x, y, z);
    g.add(m);
    return m;
  }
  function hull(color, ...profile) {
    const geometry = new T.LatheGeometry(
      profile.map(([z, r]) => new T.Vector2(r, z)),
      80,
    );
    mesh(geometry, color).rotation.x = Math.PI / 2;
  }
  function skin(start, end, r0, r1, map) {
    const shape = new T.CylinderGeometry(r1, r0, end - start, 120, 1, true);
    const m = mesh(shape, white, 0, center, (start + end) / 2);
    m.rotation.x = Math.PI / 2;
    if (map) m.material = new T.MeshStandardMaterial({ map, roughness: 0.32 });
  }
  function band(color, z, r, t) {
    mesh(new T.TorusGeometry(r, t, 10, 80), color, 0, center, z);
  }
  skin(-1.54, 0.98, 0.68, 0.68, wrap(2048, 1280, art));
  hull(blue, [0.955, 0.678], [0.98, 0.702], [1.02, 0.704], [1.075, 0.732]);
  hull(navy, [1.05, 0.724], [1.084, 0.758], [1.139, 0.771], [1.17, 0.745]);
  hull(
    white,
    [1.13, 0.76],
    [1.16, 0.794],
    [1.214, 0.81],
    [1.31, 0.805],
    [1.37, 0.79],
  );
  skin(1.37, 2.05, 0.79, 0.536, wrap(1536, 384, windows));
  hull(
    white,
    [2.05, 0.536],
    [2.113, 0.507],
    [2.178, 0.46],
    [2.235, 0.398],
    [2.28, 0.309],
    [2.305, 0.23],
    [2.317, 0],
  );
  band(silver, 1.26, 0.805, 0.009);
  band(blue, 2.185, 0.444, 0.022);
  hull(navy, [2.285, 0.262], [2.323, 0.256], [2.362, 0.22], [2.37, 0]);
  hull(blue, [2.353, 0.207], [2.386, 0.174], [2.411, 0.104], [2.42, 0]);
  band(silver, 2.362, 0.209, 0.012);

  // The neck of the engine is recessed inside the heat shield.
  hull(
    blue,
    [-1.99, 0.55],
    [-1.924, 0.625],
    [-1.819, 0.677],
    [-1.55, 0.7],
    [-1.512, 0.68],
  );
  hull(navy, [-2.044, 0.32], [-2.046, 0.507], [-2.013, 0.561], [-1.959, 0.591]);
  band(silver, -1.911, 0.63, 0.016);
  band(silver, -1.546, 0.692, 0.012);
  for (let k = 0; k < 20; k++) {
    const a = (k * Math.PI) / 10;
    const m = mesh(
      new T.BoxGeometry(0.106, 0.036, 0.221),
      navy,
      0.688 * Math.sin(a),
      center + 0.688 * Math.cos(a),
      -1.69,
    );
    m.rotation.set(0.09, 0, -a, "ZXY");
  }
  hull(
    silver,
    [-2.36, 0.387],
    [-2.296, 0.379],
    [-2.185, 0.326],
    [-2.087, 0.301],
    [-2.049, 0.317],
    [-2.02, 0.341],
  );
  hull(
    navy,
    [-2.13, 0],
    [-2.135, 0.193],
    [-2.271, 0.296],
    [-2.36, 0.343],
    [-2.36, 0.39],
  );
  band(navy, -2.325, 0.38, 0.022);
  band(silver, -2.358, 0.365, 0.018);
  const hot = new T.MeshBasicMaterial({ color: glow });
  const core = mesh(new T.CircleGeometry(0.218, 48), blue, 0, center, -2.17);
  core.rotation.y = Math.PI;
  core.material = hot;
  mesh(
    new T.TorusGeometry(0.43, 0.019, 8, 72),
    blue,
    0,
    center,
    -2.05,
  ).material = hot;

  // Swept fins sit above the axles so they clear the tires through a turn.
  for (const side of [-1, 1]) {
    function fin(color, points, thickness) {
      const shape = new T.Shape(points.map(([r, z]) => new T.Vector2(r, z)));
      const geometry = new T.ExtrudeGeometry(shape, {
        depth: thickness,
        bevelSize: 0.009,
        bevelThickness: 0.009,
        bevelSegments: 2,
      });
      geometry.translate(0, 0, -thickness / 2);
      const blade = mesh(geometry, color);
      blade.rotation.set(
        Math.PI / 2,
        0,
        side === 1 ? 0.8 : Math.PI - 0.8,
        "ZXY",
      );
    }
    fin(
      blue,
      [
        [0.55, -0.75],
        [1.5, -1.61],
        [1.59, -1.93],
        [0.55, -1.925],
      ],
      0.096,
    );
    fin(
      white,
      [
        [0.65, -0.91],
        [1.44, -1.62],
        [1.455, -1.7],
        [0.65, -1.27],
      ],
      0.102,
    );
    fin(
      silver,
      [
        [0.64, -1.927],
        [1.56, -1.932],
        [1.555, -1.96],
        [0.64, -1.96],
      ],
      0.094,
    );
  }
  for (const [z, y] of [
    [-1.23, 0.4],
    [1.13, 0.345],
  ]) {
    mesh(
      new T.CylinderGeometry(0.09, 0.09, 1.79, 24),
      navy,
      0,
      y,
      z,
    ).rotation.z = Math.PI / 2;
  }
  // The rim follows the curvature of the booster instead of clipping through.
  const rim = Array.from({ length: 48 }, (_, i) => {
    const t = (i * Math.PI) / 24,
      x = 0.47 * Math.sin(t);
    return new T.Vector3(
      x,
      center + Math.sqrt(0.68 ** 2 - x * x),
      0.04 + 0.66 * Math.cos(t),
    );
  });
  mesh(
    new T.TubeGeometry(new T.CatmullRomCurve3(rim, true), 72, 0.044, 10, true),
    navy,
    0,
    0,
  );
}
