import * as T from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";

// Keep original UVs and sculpted faces. Small on-screen rivals only need
// every other ring of high-resolution spheres, plus both edges of each seam.
function simplifySphere(g) {
  const { widthSegments: w, heightSegments: h } = g.parameters;
  if (w < 16 || h < 10 || !g.index) return;
  const index = [], stride = w + 1;
  for (let y = 0; y < h; y += 2) {
    const bottom = Math.min(y + 2, h);
    for (let x = 0; x < w; x += 2) {
      const right = Math.min(x + 2, w);
      const a = y * stride + right, b = y * stride + x;
      const c = bottom * stride + x, d = bottom * stride + right;
      if (y || g.parameters.thetaStart) index.push(a, b, d);
      if (bottom < h || g.parameters.thetaStart + g.parameters.thetaLength < Math.PI) index.push(b, c, d);
    }
  }
  g.setIndex(index);
}

// Keep the moving joints separate from the fixed parts of each kart.
function bake(root, paint, light, preserve = true) {
  const bins = new Map();
  root.updateMatrixWorld();
  root.traverse((m) => {
    if (!m.isMesh) return;
    const geo = m.geometry.clone();
    if (light && geo.type === "SphereGeometry") simplifySphere(geo);
    const count = geo.attributes.position.count;
    if (!geo.index) {
      const indices = count > 65535 ? new Uint32Array(count) : new Uint16Array(count);
      for (let i = 0; i < count; i++) indices[i] = i;
      geo.setIndex(new T.BufferAttribute(indices, 1));
    }
    geo.applyMatrix4(m.matrixWorld);
    const special = preserve && (m.material.map || m.material.vertexColors || m.material.transparent ||
      !m.material.isMeshStandardMaterial || m.material.side !== T.FrontSide ||
      m.material.metalness > 0 || m.material.emissive.getHex() !== 0);
    const material = special || !paint ? m.material : paint;
    if (material === paint) {
      geo.deleteAttribute("uv");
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
export function kartRig(source, id, paint, light = false) {
  const m = source.clone();
  m.visible = true;
  // Keep the neck as a pivot when merging the rest of the racer.
  const head = m.getObjectByName("head");
  const pivot = head.getWorldPosition(new T.Vector3());
  head.removeFromParent();
  head.rotation.set(0, 0, 0);
  head.position.set(0, 0, 0);
  bake(head, paint, light);
  head.position.copy(pivot);
  const wheels = m.children.filter((o) => o.name === "wheel");
  const arms = m.children.filter((o) => o.name === "arm");
  for (const part of [...wheels, ...arms]) {
    const origin = part.position.clone();
    part.removeFromParent();
    part.position.set(0, 0, 0);
    bake(part, paint, light, false);
    part.position.copy(origin);
  }
  bake(m, paint, light);
  m.add(head, ...wheels, ...arms);
  m.scale.setScalar(id === 0 ? 0.84 : 1);
  return { m, head, neck: pivot, arms, wheels };
}
