import * as T from "three";
import { ball, box, group, cyl } from "./scenery-parts.js";
import { ribbon } from "./terrain.js";
import { surface } from "./detail.js";
import { prairieBridge } from "./prairie-bridges.js";

// Riverbed and road use different heights at a bridge. Keep water level in
// world space, carve the terrain underneath and let the deck span the channel.
export function riverChannel(route, bridge) {
  const { pos, f, side } = route.frame(bridge.center);
  const level = pos.y - 4.3;
  const bend = (x) => 9 * Math.sin(x * 0.037) + 0.039 * x;
  const width = (x) => 21 + 3.6 * Math.sin(0.075 * x + 1.6);
  function bed(x, z, h) {
    const u = (x - pos.x) * side.x + (z - pos.z) * side.z;
    if (Math.abs(u) > 194) return h;
    const v = (x - pos.x) * f.x + (z - pos.z) * f.z;
    const edge = Math.abs(v - bend(u)) - width(u);
    const influence =
      (1 - T.MathUtils.smoothstep(edge, -7, 13)) *
      (1 - T.MathUtils.smoothstep(Math.abs(u), 164, 194));
    return T.MathUtils.lerp(h, level - 2.2, influence);
  }
  // Both the surface mesh and the native shoreline use these cross sections.
  const rows = Array.from({ length: 97 }, (_, i) => {
    const u = i * 4 - 192;
    return { u, middle: bend(u), span: width(u) + 10 };
  });
  return { pos, side, f, level, bend, width, bed, rows };
}

export function riverCrossing(context, river) {
  const { world, route, id, bridge, at } = context;
  const { pos, f, side, level, bend, width } = river;
  const { center, half } = bridge;
  const timbers = id === 0 || id === 5;
  const deck = ribbon(route, center - half, center + half, {
    left: -8.7,
    right: 8.7,
    lift: 0.008,
    repeats: timbers ? 12 : 5,
  });
  const surfaceMat = new T.MeshLambertMaterial({
    color: timbers ? 0xb47744 : 0x898784,
    map: surface(timbers ? "boards" : "stone"),
  });
  world.add(new T.Mesh(deck, surfaceMat));
  for (let i = -half; i <= half; i += 6) {
    const a = at(center + i);
    box(a, 0x4c4241, 0, 0.012, 0, 13.8, 0.018, 0.048);
    for (const s of [-1, 1]) {
      box(a, 0xfff6d5, 6.58 * s, 0.022, 0, 0.13, 0.022, 6.01);
      box(a, 0xf9b640, 7.84 * s, 0.046, 0, 1.18, 0.08, 6.01);
    }
  }
  // A level strip follows the river's meanders. The edges disappear under
  // the banks. World-space UVs keep reflections parallel to the current.
  const vertices = [],
    uv = [],
    idx = [];
  for (const [i, {u, middle, span}] of river.rows.entries()) {
    for (const s of [-1, 1]) {
      const v = middle + s * span;
      vertices.push(
        pos.x + u * side.x + v * f.x,
        level,
        pos.z + u * side.z + v * f.z,
      );
      uv.push(u / 21, v / 16);
    }
    if (i) {
      const b = i * 2;
      idx.push(b - 2, b, b - 1, b - 1, b, b + 1);
    }
  }
  const water = new T.BufferGeometry();
  water.setAttribute("position", new T.Float32BufferAttribute(vertices, 3));
  water.setAttribute("uv", new T.Float32BufferAttribute(uv, 2));
  water.setIndex(idx);
  water.computeVertexNormals();
  world.add(
    new T.Mesh(
      water,
      new T.MeshLambertMaterial({
        color: 0x35b4c5,
        map: surface("water"),
        side: T.DoubleSide,
      }),
    ),
  );
  for (let s of [-1, 1]) {
    for (let i = -24; i <= 24; i++) {
      if (Math.abs(i) < 2) continue;
      const u = i * 6.6,
        v = bend(u) + s * (width(u) + 6 + 2 * Math.sin(i * 7));
      const x = pos.x + side.x * u + f.x * v,
        z = pos.z + side.z * u + f.z * v;
      const h = river.bed(x, z, route.height(x, z) - 0.16);
      const g = group(world, x, h - 0.31, z);
      const radius = 1.3 + 0.58 * Math.sin(i * 2.4);
      ball(
        g,
        i % 2 ? 0xaea083 : 0xd0b98c,
        0,
        0,
        0,
        radius,
        0.65,
        radius * 0.82,
      );
      if (i % 3) {
        const size = 2.2 + Math.cos(i);
        cyl(g, 0x664433, 0, 2, 0, 0.3, 5);
        for (const j of [-1, 0, 1])
          ball(
            g,
            j === 0 ? 0x91ba38 : 0x478638,
            1.34 * j,
            4.3 + 0.72 * Math.cos(j * 3),
            j,
            size * 0.92,
            size * 1.25,
            size,
          );
      } else
        for (let k = -2; k <= 2; k++) {
          cyl(g, 0x9fba3c, k * 0.25, 1, 0, 0.065, 2.4).rotation.z = -0.12 * k;
          cyl(g, 0x875025, k * 0.48, 2.1, 0, 0.13, 0.51).rotation.z = -0.12 * k;
        }
    }
  }
  prairieBridge(context);
}
