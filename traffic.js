import * as T from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";
import { alignKart, paceScale } from "./dynamics.js";
import { ball, box, cyl, group } from "./models.js";

// Average speed, spacing in metres, fleet. Service vehicles stay small on
// pedestrian routes. The mall has only floor crews, even in the parking lot.
const fleets = {
  2: [21, 340, "pickup", "courier"],
  3: [19, 284, "taxi", "courier"],
  6: [16, 430, "parks", "pickup"],
  7: [12, 630, "janitor"],
  8: [19, 445, "ground crew", "pickup"],
  9: [16, 388, "parks", "taxi"],
  10: [21, 250, "taxi", "taxi", "courier"],
  11: [20, 360, "courier", "pickup"],
};
const colors = {
  taxi: 0xffbf06,
  pickup: 0xe63636,
  courier: 0x8062e8,
  parks: 0x22b76b,
  janitor: 0x30c9df,
  "ground crew": 0xff7e0e,
};
const ink = 0x151836,
  cream = 0xfff7e1,
  glass = 0x264c71,
  chrome = 0xc4e1ee;
const sides = [-1, 1];

// Bake each body once per race. Cars of the same type share one geometry,
// while wheels, brake lights and indicators remain independently animated.
function bake(root, material) {
  root.updateMatrixWorld();
  const parts = [];
  root.traverse((o) => {
    if (!o.isMesh) return;
    const geo = o.geometry.index ? o.geometry.toNonIndexed() : o.geometry;
    geo.applyMatrix4(o.matrixWorld);
    const n = geo.attributes.position.count;
    const tint = new T.BufferAttribute(new Float32Array(n * 3), 3);
    const { r, g, b } = o.material.color;
    for (let i = 0; i < n; i++) tint.setXYZ(i, r, g, b);
    geo.setAttribute("color", tint);
    parts.push(geo);
  });
  return new T.Mesh(mergeGeometries(parts), material);
}

function bodywork(kind, material) {
  const a = group(),
    paint = colors[kind];
  const taxi = kind === "taxi",
    van = kind === "courier";
  const service = !taxi && !van && kind !== "pickup";
  box(a, ink, 0, 0.54, 0, 2.18, 0.37, 4.64, 0.15);
  box(a, paint, 0, 0.97, 0, 2.23, 1.04, 4.53, 0.24);
  box(a, chrome, 0, 0.6, -2.28, 2.12, 0.18, 0.21, 0.07);
  box(a, ink, 0, 0.97, -2.25, 1.99, 0.49, 0.1, 0.04);
  box(a, cream, 0, 0.98, -2.32, 0.63, 0.28, 0.04, 0.018);
  box(a, ink, 0, 0.87, 2.25, 1.15, 0.42, 0.08, 0.03);
  for (const s of sides) {
    box(a, cream, s * 0.8, 1.09, 2.23, 0.47, 0.31, 0.12, 0.055);
    box(a, 0xa81c37, s * 0.76, 1.03, -2.31, 0.38, 0.3, 0.045, 0.021);
    box(a, ink, s * 1.15, 1.59, 1.17, 0.3, 0.18, 0.18, 0.06);
    box(a, chrome, s * 1.15, 1.6, 1.09, 0.22, 0.11, 0.04);
    box(a, cream, s * 1.113, 1.09, 0, 0.04, 0.24, 3.95);
    for (const z of [-1.44, 1.44])
      cyl(a, ink, s * 1.05, 0.48, z, 0.555, 0.18, "x");
  }
  // Sloping windscreens, a split rear window, and side glazing.
  const center = taxi ? -0.12 : 0.86,
    depth = taxi ? 2.64 : 1.44;
  box(a, glass, 0, 1.78, center, 1.96, 1.02, depth, 0.23);
  box(a, paint, 0, 2.248, center, 2, 0.18, depth, 0.088);
  for (const s of sides) {
    box(a, paint, s * 0.957, 1.8, center, 0.093, 0.9, 0.14);
    box(
      a,
      0x5384ad,
      0,
      1.81,
      center + s * depth * 0.5,
      1.63,
      0.64,
      0.05,
      0.02,
    ).rotation.x = -s * 0.26;
    if (taxi)
      for (let i = 0; i < 16; i++)
        box(
          a,
          ink,
          s * 1.14,
          1.03 + 0.12 * (i % 2),
          0.235 * i - 1.76,
          0.024,
          0.13,
          0.22,
        );
  }
  if (taxi) {
    box(a, ink, 0, 2.4, 0, 1.29, 0.44, 0.38, 0.09);
    box(a, cream, 0, 2.42, 0, 1.19, 0.32, 0.4, 0.04);
    // Checker roof sign, readable in both chase and rear view.
    for (let j = -2; j <= 2; j++)
      box(
        a,
        ink,
        0.21 * j,
        2.42 + 0.058 * (j % 2 ? 1 : -1),
        0,
        0.18,
        0.13,
        0.414,
      );
  } else if (van) {
    box(a, paint, 0, 1.96, -0.94, 2.23, 1.88, 2.57, 0.17);
    for (const s of sides) {
      box(a, cream, 0.524 * s, 2, -2.227, 1.014, 1.38, 0.04, 0.019);
      box(a, ink, 0.133 * s, 1.87, -2.27, 0.063, 0.31, 0.07);
      box(a, cream, s * 1.11, 1.96, -1, 0.041, 0.49, 1.78).rotation.x = -0.24;
    }
    for (const s of sides)
      box(a, paint, 0, 2.38, -2.262, 0.81, 0.1, 0.05).rotation.z = 0.48 * s;
  } else {
    box(a, ink, 0, 1.485, -1.05, 1.94, 0.08, 2.07);
    for (const s of sides)
      box(a, paint, s * 0.98, 1.56, -1, 0.21, 0.35, 2.22, 0.075);
    if (service) {
      // Small utility flatbeds carry a warning beacon and equipment cases.
      cyl(a, ink, 0, 2.38, 0.86, 0.24, 0.17);
      cyl(a, 0xffb601, 0, 2.58, 0.86, 0.19, 0.29);
      box(a, cream, 0, 1.86, -0.65, 1.69, 0.68, 1.1, 0.12);
      for (const s of sides)
        cyl(a, 0xff6824, s * 0.55, 1.91, -1.65, 0.34, 0.86, "y", 0.074);
    } else {
      box(a, 0x47bff1, -0.37, 1.82, -1.2, 1.04, 0.62, 1.52, 0.1);
      box(a, cream, -0.37, 2.115, -1.2, 1.08, 0.14, 1.55, 0.05);
      for (const z of [-0.61, -1.54]) {
        ball(a, 0x69ac44, 0.58, 1.78, z, 0.37, 0.38, 0.48);
        box(a, 0xb67430, 0.58, 1.616, z, 0.82, 0.25, 0.94, 0.04);
      }
    }
  }
  return bake(a, material);
}

function runningGear(paint, lamps) {
  const wheel = group(),
    brake = group(),
    arrow = group();
  cyl(wheel, ink, 0, 0, 0, 0.467, 0.34, "x");
  cyl(wheel, chrome, 0, 0, 0, 0.31, 0.35, "x");
  cyl(wheel, ink, 0, 0, 0, 0.22, 0.36, "x");
  for (const angle of [0, Math.PI / 3, -Math.PI / 3])
    box(wheel, chrome, 0, 0, 0, 0.37, 0.063, 0.47).rotation.x = angle;
  for (const s of sides) {
    box(brake, 0xff252e, s * 0.76, 1.03, -2.342, 0.39, 0.31, 0.03);
    box(brake, 0xffab84, s * 0.76, 1.075, -2.363, 0.29, 0.067, 0.02);
    for (const x of [0.54, 0.86])
      box(
        arrow,
        0xffd52d,
        x,
        1.34 + s * 0.135,
        -2.34,
        0.39,
        0.12,
        0.05,
      ).rotation.z = -s * 0.76;
  }
  box(brake, 0xff2735, 0, 1.38, -2.26, 0.73, 0.092, 0.037);
  const shade = new T.Mesh(
    new T.CircleGeometry(1, 24),
    new T.MeshBasicMaterial({
      color: 0x130c23,
      transparent: true,
      opacity: 0.38,
      depthWrite: false,
    }),
  );
  shade.rotation.x = -Math.PI / 2;
  shade.scale.set(1.35, 2.45, 1);
  shade.position.y = 0.07;
  return {
    wheel: bake(wheel, paint),
    brake: bake(brake, lamps),
    arrow: bake(arrow, lamps),
    shade,
  };
}

// A periodic change of lane and its derivative give real lateral speed.
// The brake dip is integrated analytically so skipping an invisible car's
// render frames never changes the traffic seen by a second player.
export function trafficPose(car, t) {
  const { period, start, speed, offset, side } = car;
  const phase = (t + offset) / period;
  const direction = Math.floor(phase) % 2 ? -side : side;
  const seconds = (phase % 1) * period;
  const u = T.MathUtils.clamp((seconds - 1.15) / 1.48, 0, 1);
  const angle = (2 * Math.PI * (seconds - 1.55)) / period;
  const amp = 0.39 * speed;
  car.x = direction * (2 * u * u * (3 - 2 * u) - 1) * 3.23;
  car.lateral = (direction * 6.46 * 6 * u * (1 - u)) / 1.48;
  car.signal = seconds < 2.63 ? direction : 0;
  car.braking = seconds > 0.72 && seconds < 1.86;
  car.v = paceScale * (speed - amp * Math.cos(angle));
  car.d = start + paceScale * (t * speed - (amp * Math.sin(angle) * period) / (2 * Math.PI));
  return car;
}

export function streetTraffic(
  scene,
  where,
  route,
  racers,
  viewer,
  say,
  viewers = [viewer],
) {
  const fleet = fleets[where];
  if (!fleet) return;
  const [speed, spacing, ...types] = fleet;
  const { length, frame } = route;
  const count = Math.round(length / spacing);
  const paint = new T.MeshLambertMaterial({ vertexColors: true });
  const lamps = new T.MeshBasicMaterial({ vertexColors: true });
  const models = new Map(
    [...new Set(types)].map((kind) => [kind, bodywork(kind, paint)]),
  );
  const gear = runningGear(paint, lamps);
  const root = group(scene);
  root.name = "Street traffic";
  const cars = Array.from({ length: count }, (_, i) => {
    const kind = types[i % types.length];
    const base = group(root),
      body = group(base),
      wheels = [];
    const scale = ["pickup", "taxi", "courier"].includes(kind) ? 1 : 0.76;
    base.name = kind;
    base.scale.setScalar(scale);
    base.add(gear.shade.clone());
    const arrow = gear.arrow.clone(),
      brake = gear.brake.clone();
    body.add(models.get(kind).clone(), arrow, brake);
    for (const side of sides)
      for (const z of [-1.44, 1.44]) {
        const wheel = gear.wheel.clone();
        wheel.position.set(side * 1.09, 0.48, z);
        wheels.push(wheel);
        base.add(wheel);
      }
    return {
      base,
      body,
      wheels,
      arrow,
      brake,
      scale,
      speed,
      touching: new Set(),
      side: i % 2 ? 1 : -1,
      start: ((i + 0.51) * length) / count,
      period: 4.9 + 0.46 * (i % 4),
      offset: i * 1.763,
    };
  });
  const wrap = (d) => (((d % length) + length * 1.5) % length) - length / 2;
  function tick(t) {
    root.visible = t >= 0;
    if (!root.visible) return "";
    let warning = "";
    for (const car of cars) {
      const { base, body, scale, arrow, brake, wheels, touching } = trafficPose(
        car,
        t,
      );
      const gap = wrap(car.d - viewer.d);
      base.visible = viewers.some((r) => Math.abs(wrap(car.d - r.d)) < 211);
      if (base.visible) {
        const ground = frame(car.d, car.x);
        base.position.copy(ground.pos);
        alignKart(base, ground, Math.atan2(car.lateral, car.v));
        body.position.y = 0.02 * Math.sin(car.d * 1.1);
        body.rotation.z = car.lateral * 0.011;
        body.rotation.x = car.braking ? 0.041 : 0;
        for (const wheel of wheels) wheel.rotation.x = car.d / (scale * 0.467);
        brake.visible = car.braking;
        arrow.visible = !!car.signal && (t + car.offset) % 0.36 < 0.245;
        arrow.scale.x = -car.signal;
        if (
          !viewer.cut &&
          gap > 0 &&
          gap < 56 &&
          Math.abs(viewer.x - car.x) < 3.6
        )
          warning = car.signal ? "Lane change" : "Slow traffic";
      }
      for (const r of racers) {
        const dz = wrap(car.d - r.d),
          dx = r.x - car.x;
        if (Math.abs(dz) > 7 || Math.abs(dx) > 3.2) {
          touching.delete(r);
          continue;
        }
        if (
          touching.has(r) ||
          r.cut ||
          r.rail ||
          r.height > 1.24 ||
          r.hit > t ||
          r.shield > t ||
          r.finished != null
        )
          continue;
        if (
          (dx / (0.95 + 1.1 * scale)) ** 2 +
            (dz / (1.42 + 2.31 * scale)) ** 2 >=
          1
        )
          continue;
        touching.add(r);
        // A sideswipe pushes the kart clear. A direct rear-end costs more
        // momentum but never stacks with a spin or pins a slow kart in place.
        const side = Math.sign(dx) || -Math.sign(car.x) || 1;
        const loss =
          Math.max(0, r.v - car.v) *
          (0.18 + 0.23 * Math.max(0, 1 - Math.abs(dx)));
        r.v -= loss;
        r.lateral = (r.lateral || 0) + side * 5.4;
        r.bump = side * 0.23;
        if (r === viewer) say("Fender bender!", 147);
      }
    }
    return warning;
  }
  function dispose() {
    root.removeFromParent();
    for (const part of [...models.values(), ...Object.values(gear)])
      part.geometry.dispose();
    paint.dispose();
    lamps.dispose();
    gear.shade.material.dispose();
  }
  return { tick, dispose };
}
