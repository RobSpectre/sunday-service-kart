import { ball, box, cyl, group } from "./models.js";
import * as T from "three";

const navy = 0x172347,
  cream = 0xfffbe5,
  gold = 0xffb21d;
function shadow(root, w, d) {
  const mesh = ball(root, navy, 0, 0.088, 0, w, 0.025, d);
  mesh.material = new T.MeshBasicMaterial({
    color: 0x100a24,
    transparent: true,
    opacity: 0.36,
    depthWrite: false,
  });
  mesh.userData.owned = true;
}

function hay(root) {
  root.scale.setScalar(1.46);
  shadow(root, 1.24, 1.13);
  const wheel = group(root, 0, 1.22, 0);
  for (let i = 0; i < 24; i++) {
    const strip = group(wheel);
    strip.rotation.z = (i * Math.PI) / 12;
    box(
      strip,
      i % 3 === 0 ? 0xe47c13 : i % 2 ? 0xffb713 : 0xffd846,
      0,
      1.13,
      0,
      0.36,
      0.18,
      2.15,
    );
  }
  cyl(wheel, 0xffc522, 0, 0, 0, 1.16, 2.18, "z");
  for (const s of [-1, 1]) {
    cyl(wheel, 0x723512, 0, 0, s * 0.67, 1.235, 0.14, "z");
    for (let j = 0; j < 5; j++)
      cyl(
        wheel,
        j % 2 ? 0xffbc35 : 0xe49115,
        0,
        0,
        s * (1.09 + j * 0.019),
        1 - j * 0.19,
        0.035,
        "z",
      );
  }
  return (time, u, side) => {
    wheel.rotation.z = (-22 * side * u) / 1.22;
    wheel.position.y = 1.25 + 0.15 * Math.abs(Math.sin(time * 7));
  };
}

function bison(root) {
  shadow(root, 1.91, 0.93);
  const body = group(root);
  const leather = 0x7c462a,
    fur = 0x4c2c27;
  ball(body, leather, -0.3, 1.53, 0, 1.41, 0.98, 0.81);
  ball(body, fur, 0.5, 1.98, 0, 1.09, 1.25, 0.97);
  const head = group(body, 1.38, 1.75, 0);
  ball(head, fur, 0, 0.05, 0, 0.91, 0.94, 0.89);
  ball(head, 0x9c6552, 0.69, -0.35, 0, 0.53, 0.36, 0.55);
  const legs = [];
  for (const s of [-1, 1]) {
    for (const x of [-1.12, 0.89]) {
      const leg = group(body, x, 1.25, s * 0.53);
      legs.push(leg);
      cyl(leg, fur, 0, -0.42, 0, 0.21, 0.93, "y", 0.31);
      cyl(leg, navy, 0, -0.96, 0, 0.25, 0.36);
    }
    ball(head, 0x262036, 1.13, -0.37, 0.23 * s, 0.07);
    ball(head, cream, 0.57, 0.12, 0.58 * s, 0.194);
    ball(head, navy, 0.65, 0.1, 0.67 * s, 0.114);
    ball(head, fur, 0.57, 0.32, 0.6 * s, 0.24, 0.082, 0.2).rotation.z = -0.32;
    ball(head, cream, 0.03, 0.4, 0.81 * s, 0.24, 0.23, 0.41);
    cyl(head, cream, 0.03, 0.72, 1.02 * s, 0.235, 0.82, "y", 0.032).rotation.x =
      s * 0.27;
  }
  const plume = group(body, -1.66, 1.58, 0);
  cyl(plume, fur, 0, -0.38, 0, 0.072, 0.91);
  ball(plume, fur, 0, -0.87, 0, 0.17, 0.25, 0.19);
  return (time, u, side) => {
    body.rotation.y = side === 1 ? 0 : Math.PI;
    head.rotation.z = 0.18 * Math.sin(time * 5);
    plume.rotation.z = -0.6 + 0.41 * Math.sin(time * 8);
    body.position.y = 0.13 * Math.abs(Math.sin(time * 8));
    legs.forEach(
      (leg, i) =>
        (leg.rotation.z =
          Math.sin(time * 8) * (i === 0 || i === 3 ? 1 : -1) * 0.57),
    );
  };
}

function birds(root, geese) {
  const flock = [];
  for (let i = 0; i < 3; i++) {
    const groupBird = group(root, 0, 0, (i - 1) * 1.48);
    const b = group(groupBird);
    const color = geese ? 0xfaefd3 : 0x7277a4;
    shadow(groupBird, 0.84, 0.53);
    ball(b, color, 0, 0.58, 0, 0.84, 0.48, 0.47);
    const neck = group(b, 0.49, 0.72, 0);
    const h = geese ? 0.69 : 0.38;
    cyl(neck, geese ? navy : 0x2c8775, 0, h * 0.5, 0, 0.185, h);
    ball(neck, navy, 0.084, h, 0, 0.39, 0.39, 0.37);
    ball(neck, gold, 0.47, h - 0.05, 0, 0.27, 0.095, 0.17);
    const wings = [];
    for (const s of [-1, 1]) {
      const wing = group(b, 0, 0.7, 0.36 * s);
      wings.push(wing);
      ball(
        wing,
        geese ? 0x8e7258 : 0x434567,
        -0.17,
        0,
        0.34 * s,
        0.64,
        0.11,
        0.61,
      );
      ball(neck, cream, 0.19, h + 0.07, 0.314 * s, 0.097);
      ball(neck, navy, 0.23, h + 0.065, 0.374 * s, 0.054);
      ball(b, gold, -0.11, 0.04, 0.17 * s, 0.2, 0.066, 0.13);
    }
    flock.push({ groupBird, b, neck, wings });
  }
  return (time, u, side) => {
    flock.forEach(({ groupBird, b, neck, wings }, i) => {
      const phase = time * 9 + 2.3 * i;
      groupBird.position.x = side * (1 - i) * 1.26;
      b.rotation.y = side === 1 ? 0 : Math.PI;
      b.position.y = 0.16 + 0.24 * Math.abs(Math.sin(phase));
      neck.rotation.z = 0.21 * Math.cos(phase);
      wings[0].rotation.x = 0.9 + 0.7 * Math.sin(phase);
      wings[1].rotation.x = -wings[0].rotation.x;
    });
  };
}

function specter(root) {
  const body = group(root);
  shadow(root, 1.38, 1.38);
  function mist(mesh) {
    mesh.material = new T.MeshBasicMaterial({
      color: 0x71fef1,
      transparent: true,
      opacity: 0.73,
      depthWrite: false,
    });
    mesh.userData.owned = true;
  }
  mist(ball(body, cream, 0, 0, 0, 1, 1.23, 0.97));
  for (let i = 0; i < 10; i++)
    mist(
      ball(
        body,
        cream,
        Math.cos(i * 0.6283) * 0.74,
        -0.79,
        Math.sin(i * 0.6283) * 0.74,
        0.31,
        0.54,
        0.31,
      ),
    );
  for (const s of [-1, 1]) {
    ball(body, navy, 0.32 * s, 0.19, -0.89, 0.15, 0.23, 0.12);
    mist(ball(body, cream, s * 1.09, -0.19, 0, 0.57, 0.27, 0.31));
  }
  ball(body, navy, 0, -0.33, -0.93, 0.22, 0.274, 0.091);
  return (time) => {
    body.position.y = 2.05 + 0.48 * Math.sin(time * 3.6);
    body.rotation.y = 0.39 * Math.sin(time * 3.48);
    body.rotation.z = 0.16 * Math.cos(time * 2.69);
  };
}

function traffic(root, id) {
  const cab = id === 10,
    tug = id === 8;
  const base = group(root);
  const paint = cab ? gold : tug ? 0xffffdf : 0xe45a27;
  const tyres = [];
  shadow(root, 2.39, 1.09);
  box(base, paint, 0, 0.95, 0, 4.6, 1.04, 2.13, 0.26);
  box(base, navy, 0, 0.58, 0, 4.73, 0.21, 2.13, 0.091);
  for (const s of [-1, 1]) {
    for (const x of [-1.45, 1.45]) {
      const pivot = group(base, x, 0.49, s * 1);
      tyres.push(pivot);
      cyl(pivot, navy, 0, 0, 0, 0.51, 0.41, "z");
      cyl(pivot, 0xcad9fa, 0, 0, s * 0.21, 0.31, 0.042, "z");
      box(pivot, navy, 0, 0, s * 0.24, 0.1, 0.48, 0.04);
    }
    box(base, 0xc43327, -2.3, 1.05, s * 0.69, 0.06, 0.28, 0.45, 0.028);
    box(base, cream, 2.29, 1.05, s * 0.69, 0.08, 0.28, 0.44, 0.035);
  }
  if (cab || tug) {
    const cockpit = group(base, cab ? -0.12 : 1.03, 1.73, 0);
    const width = cab ? 2.8 : 1.55;
    box(cockpit, navy, 0, 0, 0, width, 1.19, 1.91, 0.26);
    box(cockpit, paint, 0, 0.56, 0, width, 0.21, 1.98, 0.1);
    for (const s of [-1, 1]) {
      box(
        cockpit,
        0x326996,
        0,
        0.08,
        0.95 * s,
        width - 0.27,
        0.68,
        0.07,
        0.034,
      );
      box(cockpit, paint, 0.11, 0.08, 0.96 * s, 0.13, 0.81, 0.12);
      for (let j = 0; j < 13; j++)
        box(
          base,
          navy,
          (j - 6) * 0.26,
          1.02 + (j % 2) * 0.19,
          s * 1.064,
          0.21,
          0.18,
          0.043,
        );
    }
    if (cab) box(cockpit, cream, 0, 0.85, 0, 0.92, 0.41, 0.29, 0.063);
    else {
      cyl(cockpit, gold, 0, 0.83, 0, 0.201, 0.35);
      box(base, 0x3069ac, -0.96, 1.79, 0, 2.25, 0.88, 1.94, 0.121);
    }
  } else {
    // Stacked shipping crates on a waterfront flatbed.
    for (let j = 0; j < 3; j++) {
      const pallet = group(base, j - 1, 1.99, 0);
      box(pallet, 0xb37132, 0, 0, 0, 1.18, 1.31, 1.87, 0.062);
      for (const s of [-1, 1])
        box(pallet, cream, 0, 0, s * 0.95, 0.12, 1.5, 0.074).rotation.z = -0.67;
    }
  }
  return (time, u, side) => {
    base.rotation.y = side === 1 ? 0 : Math.PI;
    base.position.y = 0.04 * Math.sin(9 * time);
    for (const wheel of tyres) wheel.rotation.z = -44 * u;
  };
}

const variants = [
  ["Runaway bale", hay, 2.8, 12],
  ["Bison crossing", bison, 2.42, 5.2],
  ["Geese crossing", (r) => birds(r, true), 1.53, 4.85],
  ["Mall ghosts", specter, 1.81, 4.2],
  ["Airport tug", (r) => traffic(r, 8), 3.06, 3.57],
  ["Pigeon flock", (r) => birds(r, false), 1.42, 4.21],
  ["Yellow cab", (r) => traffic(r, 10), 3.15, 3.47],
  ["Freight cart", (r) => traffic(r, 11), 2.97, 4.66],
];
export function crossing(scene, id) {
  const root = group(scene),
    props = group(root);
  const [label, make, radius, period] = variants[id - 4];
  const animate = make(props);
  return {
    root,
    label,
    period,
    move(time, u, side, show, hazard) {
      const lane = side * 11 * (1 - 2 * u);
      if (show) {
        props.position.x = -lane;
        animate(time, u, side);
      }
      if (id === 6 || id === 9) {
        for (let i = -1; i <= 1; i++)
          hazard(lane + i * 1.26 * side, i * 1.48, radius, label, true);
      } else hazard(lane, 0, radius, label, id === 4);
    },
  };
}
