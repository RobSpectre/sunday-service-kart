import * as T from "three";
import { RoundedBoxGeometry } from "three/examples/jsm/geometries/RoundedBoxGeometry.js";

export function group(parent, x = 0, y = 0, z = 0) {
  let g = new T.Group();
  parent?.add(g);
  g.position.set(x, y, z);
  return g;
}
const mats = new Map();
export function part(g, c, geo, x, y, z) {
  if (!mats.has(c))
    mats.set(c, new T.MeshStandardMaterial({ color: c, roughness: 0.58 }));
  let m = new T.Mesh(geo, mats.get(c));
  g.add(m);
  m.position.set(x, y, z);
  return m;
}
export function box(g, c, x, y, z, w, h, d, r = 0) {
  return part(
    g,
    c,
    r
      ? new RoundedBoxGeometry(w, h, d, r < 0.035 ? 1 : 3, r)
      : new T.BoxGeometry(w, h, d),
    x,
    y,
    z,
  );
}
export function ball(g, c, x, y, z, w, h = w, d = w) {
  let m = part(
    g,
    c,
    new T.SphereGeometry(1, w < 0.18 ? 16 : 32, w < 0.18 ? 10 : 22),
    x,
    y,
    z,
  );
  m.scale.set(w, h, d);
  return m;
}
export function cyl(g, c, x, y, z, r, h, axis = "y", top = r) {
  let m = part(
    g,
    c,
    new T.CylinderGeometry(top, r, h, r < 0.09 ? 12 : 32),
    x,
    y,
    z,
  );
  if (axis === "x") m.rotation.z = Math.PI / 2;
  if (axis === "z") m.rotation.x = Math.PI / 2;
  return m;
}
export function ring(g, c, x, y, z, r, t) {
  return part(g, c, new T.TorusGeometry(r, t, 8, 32), x, y, z);
}
export function line(g, color, r, points) {
  const path = new T.CatmullRomCurve3(points.map((v) => new T.Vector3(...v)));
  return part(
    g,
    color,
    new T.TubeGeometry(path, points.length * 4, r, 8),
    0,
    0,
    0,
  );
}

// A bevel catches the key light on small patches, lapels and helmet trim.
export function patch(g, color, x, y, z, points, depth = .024) {
  const shape = new T.Shape(points.map(([u,v]) => new T.Vector2(u,v)));
  const geo = new T.ExtrudeGeometry(shape, {
    depth, bevelEnabled: true, bevelSize: .008, bevelThickness: .007, bevelSegments: 2,
  });
  return part(g, color, geo, x, y, z);
}
