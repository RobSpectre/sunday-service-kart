import * as T from "three";

// A course has tens of thousands of parts. Keep transforms until the block is
// complete, then allocate one geometry for each shape shared by that block.
export function group(parent, x = 0, y = 0, z = 0) {
  const g = new T.Group();
  parent?.add(g);
  g.position.set(x, y, z);
  return g;
}
function part(parent, paint, shape, x, y, z, w, h, d) {
  const obj = new T.Object3D();
  obj.position.set(x, y, z);
  obj.scale.set(w, h, d);
  obj.userData = { shape, paint };
  parent.add(obj);
  return obj;
}
export function box(a, c, x, y, z, w, h, d) {
  return part(a, c, "box", x, y, z, w, h, d);
}
export function ball(a, c, x, y, z, r, h = r, d = r) {
  return part(a, c, "ball", x, y, z, r, h, d);
}
// A detailed, reusable botanical mesh has per-vertex shading as well as
// instance paint. Keep its geometry shared across the same 76 m cells.
export function foliage(a, c, prototype, x, y, z, w, h, d) {
  const plant = part(a, c, "foliage" + prototype.id, x, y, z, w, h, d);
  plant.userData.prototype = prototype;
  return plant;
}
export function cyl(a, c, x, y, z, r, h, axis = "y", top = r) {
  const obj = part(
    a,
    c,
    "ring" + Math.round((100 * top) / r) / 100,
    x,
    y,
    z,
    r,
    h,
    r,
  );
  if (axis === "x") obj.rotation.z = Math.PI / 2;
  if (axis === "z") obj.rotation.x = Math.PI / 2;
  return obj;
}
export function luminous(obj) {
  obj.userData.lit = true;
  return obj;
}
export function batch(world, surface) {
  const batches = new Map(),
    geometry = new Map(),
    materials = new Map();
  const tint = new T.Color();
  world.updateMatrixWorld();
  world.traverse((o) => {
    const { shape, surface, lit } = o.userData;
    if (!shape) return;
    const p = o.matrixWorld.elements,
      key = [
        Math.floor(p[12] / 76),
        Math.floor(p[14] / 76),
        shape,
        surface,
        lit,
      ].join("/");
    if (!batches.has(key)) batches.set(key, []);
    batches.get(key).push(o);
  });
  for (const list of batches.values()) {
    const { shape, surface: style, lit, prototype } = list[0].userData;
    if (prototype) geometry.set(shape, prototype);
    if (!geometry.has(shape)) {
      geometry.set(
        shape,
        shape === "box"
          ? new T.BoxGeometry()
          : shape === "ball"
            ? new T.SphereGeometry(1, 16, 11)
            : shape === "spire"
              ? new T.CylinderGeometry(0.02, 1, 1, 4, 1, false, Math.PI / 4)
              : new T.CylinderGeometry(+shape.slice(4), 1, 1, 24),
      );
    }
    const key = lit ? "light" : prototype ? "foliage" : style;
    if (!materials.has(key))
      materials.set(
        key,
        lit
          ? new T.MeshBasicMaterial()
          : new T.MeshLambertMaterial({ map: surface(style), vertexColors: !!prototype }),
      );
    const mesh = new T.InstancedMesh(
      geometry.get(shape),
      materials.get(key),
      list.length,
    );
    list.forEach((o, i) => {
      mesh.setMatrixAt(i, o.matrixWorld);
      mesh.setColorAt(i, tint.set(o.userData.paint));
      o.removeFromParent();
    });
    world.add(mesh);
  }
  const groups = [];
  world.traverse((o) => {
    if (o.isGroup) groups.push(o);
  });
  for (const o of groups.reverse())
    if (!o.children.length) o.removeFromParent();
}
