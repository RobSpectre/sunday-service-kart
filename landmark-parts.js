import * as T from "three";
import { box } from "./scenery-parts.js";

export function beam(a, color, x, y, z, xx, yy, zz, width) {
  const v = new T.Vector3(xx - x, yy - y, zz - z);
  const m = box(a, color, (x + xx) / 2, (y + yy) / 2, (z + zz) / 2,
    width, width, v.length());
  m.quaternion.setFromUnitVectors(new T.Vector3(0, 0, 1), v.normalize());
  return m;
}

// A stack of elliptical sections, [y, x, z, rx, rz, color]. Each ring has
// its own color, so a single instance can carry the whole gradient.
export function loft(rows, sides = 18) {
  const xyz = [], colors = [], triangles = [];
  for (const [j, [y, x, z, rx, rz, color]] of rows.entries()) {
    const paint = new T.Color(color);
    for (let i = 0; i < sides; i++) {
      const a = i * Math.PI * 2 / sides;
      xyz.push(x + rx * Math.cos(a), y, z + rz * Math.sin(a));
      colors.push(paint.r, paint.g, paint.b);
      if (!j) continue;
      const u = j * sides + i, v = j * sides + (i + 1) % sides;
      triangles.push(u - sides, u, v, u - sides, v, v - sides);
    }
  }
  const g = new T.BufferGeometry();
  g.setAttribute("position", new T.Float32BufferAttribute(xyz, 3));
  g.setAttribute("color", new T.Float32BufferAttribute(colors, 3));
  g.setIndex(triangles);
  g.computeVertexNormals();
  return g;
}

// Each building is modelled with its entrance on -Z. The circuit's frame has
// +Z along the track and -X to the right of the driver.
export function frontage(a, side) {
  const facade = new T.Group();
  facade.rotation.y = -side * Math.PI / 2;
  a.add(facade);
  return facade;
}

// Ribbed glass roof. The floor of the arc can lift at one end to make a
// curved pavilion, or stay level for a rectangular warehouse.
export function vault(a, width, depth, spring, rise, lift, tint, ribs) {
  const frame = new T.Color(tint);
  const xyz = [], colors = [], indices = [];
  const steps = 18;
  const point = (u, v) => {
    const t = v * Math.PI;
    return [(u - 0.5) * width, spring + Math.sin(t) * rise + lift * u * u, -Math.cos(t) * depth / 2];
  };
  for (let row = 0; row <= ribs; row++) {
    const u = row / ribs;
    for (let j = 0; j <= steps; j++) {
      const p = point(u, j / steps);
      xyz.push(...p);
      const gleam = 0.33 + Math.sin(0.55 + j * 0.31) ** 2 * 0.53;
      colors.push(frame.r * gleam, frame.g * gleam, frame.b * gleam);
      if (!j) continue;
      const i = row * (steps + 1) + j;
      if (row) indices.push(i - steps - 2, i - 1, i, i - steps - 2, i, i - steps - 1);
      beam(a, 0x45526b, ...point(u, (j - 1) / steps), ...p, 0.14);
      if (row && j % 3 === 0)
        beam(a, 0x637187, ...point((row - 1) / ribs, j / steps), ...p, 0.095);
    }
  }
  for (const u of [0, 1]) {
    const center = xyz.length / 3, edge = u * ribs * (steps + 1);
    xyz.push((u - 0.5) * width, spring + lift * u, 0);
    colors.push(frame.r * 0.26, frame.g * 0.26, frame.b * 0.26);
    for (let j = 0; j < steps; j++) {
      const k = edge + j;
      indices.push(center, k, k + 1);
      if (j % 2 === 1) {
        const p = point(u, j / steps);
        beam(a, 0x45526b, p[0], spring + lift * u, p[2], ...p, 0.14);
      }
    }
  }
  const g = new T.BufferGeometry();
  g.setAttribute("position", new T.Float32BufferAttribute(xyz, 3));
  g.setAttribute("color", new T.Float32BufferAttribute(colors, 3));
  g.setIndex(indices);
  g.computeVertexNormals();
  a.add(new T.Mesh(g, new T.MeshStandardMaterial({
    side: T.DoubleSide, roughness: 0.42, metalness: 0.21, vertexColors: true,
  })));
}
