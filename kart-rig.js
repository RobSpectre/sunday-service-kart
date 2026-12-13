import * as T from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";

// Keep the moving joints separate from the fixed parts of each kart.
function bake(root, paint = null) {
  const bins = new Map();
  root.updateMatrixWorld();
  root.traverse((m) => {
    if (!m.isMesh) return;
    const geo = m.geometry.index
      ? m.geometry.toNonIndexed()
      : m.geometry.clone();
    geo.applyMatrix4(m.matrixWorld);
    const material = paint || m.material;
    if (paint) {
      const count = geo.attributes.position.count;
      const colors = new T.BufferAttribute(new Float32Array(count * 3), 3);
      const { r, g, b } = m.material.color;
      for (let i = 0; i < count; i++) colors.setXYZ(i, r, g, b);
      geo.setAttribute("color", colors);
    }
    if (!bins.has(material)) bins.set(material, []);
    bins.get(material).push(geo);
  });
  root.clear();
  for (let [mat, list] of bins)
    root.add(new T.Mesh(mergeGeometries(list), mat));
}
export function kartRig(source, id, paint) {
  const m = source.clone();
  m.visible = true;
  // Keep the neck as a pivot when merging the rest of the racer.
  const head = m.getObjectByName("head");
  const pivot = head.getWorldPosition(new T.Vector3());
  head.removeFromParent();
  head.rotation.set(0, 0, 0);
  head.position.set(0, 0, 0);
  bake(head);
  head.position.copy(pivot);
  const wheels = m.children.filter((o) => o.name === "wheel");
  const arms = m.children.filter((o) => o.name === "arm");
  for (const part of [...wheels, ...arms]) {
    const origin = part.position.clone();
    part.removeFromParent();
    part.position.set(0, 0, 0);
    bake(part, paint);
    part.position.copy(origin);
  }
  bake(m);
  m.add(head, ...wheels, ...arms);
  m.scale.setScalar(id === 0 ? 0.84 : 1);
  return { m, head, neck: pivot, arms, wheels };
}
