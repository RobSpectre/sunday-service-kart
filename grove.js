// Roadside crowns are single, vertex-painted prototypes. The offsets of the
// branches and the lobes agree, including when the tree is stretched or spun.
import * as T from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";
import { group, cyl, foliage } from "./scenery-parts.js";
import { beam, loft } from "./landmark-parts.js";

const bark = 0x674330;
const branchCount = 10;
function branch(i) {
  const t = i / branchCount, a = i * 2.4;
  const r = (1.74 - t * 1.01) * (0.87 + 0.16 * Math.sin(a * 3));
  return [r * Math.cos(a), 4.26 + t * 4.58, r * Math.sin(a)];
}

let crown, cedar;
function canopy() {
  if (crown) return crown;
  const clusters = [];
  const shadow = new T.Color(0x354c6a), sun = new T.Color(0xfff7c5);
  function lobe(x, y, z, w, h, phase, large) {
    const g = new T.SphereGeometry(1, large ? 8 : 6, large ? 6 : 4);
    const p = g.attributes.position;
    const colors = new T.BufferAttribute(new Float32Array(3 * p.count), 3);
    for (let i = 0; i < p.count; i++) {
      const u = p.getX(i), v = p.getY(i), k = p.getZ(i);
      const noise = Math.cos(phase + u * 7 - v * 12 + k * 3.4);
      const radius = 1 + 0.17 * noise;
      const height = y + radius * v * h;
      const color = shadow.clone().lerp(sun, T.MathUtils.clamp(
        0.18 + (height - 3.1) * 0.085 + 0.21 * v + 0.071 * noise, 0, 1,
      ));
      colors.setXYZ(i, color.r, color.g, color.b);
      p.setXYZ(i, x + radius * u * w, height, z + radius * k * w);
    }
    g.setAttribute("color", colors);
    clusters.push(g);
  }
  lobe(0, 7.02, 0, 1.67, 3.35, 0, true);
  for (let i = 0; i < branchCount; i++) {
    const [x, y, z] = branch(i);
    const width = 1.17 + Math.sin(i * 5) * 0.18;
    lobe(x, y, z, width, 1.69, i, true);
    lobe(x * 1.58, y + 0.37, z * 1.58, width * 0.53, 0.88, i, false);
    if (i % 2) lobe(x * 1.52, y - 0.15, z * 1.52, width * 0.37, 0.67, i, false);
  }
  crown = mergeGeometries(clusters);
  return crown;
}

export function poplar(a, x, z, i, broad = false) {
  const b = group(a, x, 0, z);
  b.rotation.y = 1.61 * i;
  const s = 1 + 0.16 * Math.cos(i * 1.7);
  b.scale.setScalar(s);
  const spread = broad ? 1.29 : 0.86;
  cyl(b, bark, 0, 2.92, 0, 0.48, 6.6, "y", 0.15);
  for (let j = 0; j < branchCount; j++) {
    const [dx, y, dz] = branch(j);
    beam(b, bark, 0, y * 0.47, 0, spread * dx, y, spread * dz, j < 6 ? 0.26 : 0.17);
  }
  const paint = [0x8ebc42, 0x53a455, 0xa1bd38, 0x429d61, 0x78b04c, 0xcd972e];
  foliage(b, paint[Math.abs(i) % paint.length], canopy(), 0, 0, 0, spread, 1, spread);
}

function fronds() {
  if (cedar) return cedar;
  const tiers = [];
  for (let i = 0; i < 5; i++) {
    const r = 2.76 - i * 0.34, y = 2.42 + i * 1.26;
    const g = loft([
      [y, 0, 0, 0.01, 0.01, 0x14403f],
      [y - 0.17, 0, 0, r, r, 0x225342],
      [y + 0.52, 0, 0, 0.78 * r, 0.78 * r, 0x448354],
      [y + 1.63, 0, 0, 0.51 * r, 0.51 * r, 0x469350],
      [y + 3.36, 0, 0, 0.02, 0.02, 0x9ebd60],
    ], 22);
    const p = g.attributes.position;
    for (let k = 22; k < 88; k++) {
      const t = (88 - k) / 66, v = Math.sin(i + k * 11);
      const s = 1 + 0.19 * t * v;
      p.setXYZ(k, p.getX(k) * s, p.getY(k) - t * (k % 2 ? 0.31 : -0.25) + v * 0.18, p.getZ(k) * s);
    }
    g.rotateY(i * 0.73);
    g.computeVertexNormals();
    tiers.push(g);
  }
  cedar = mergeGeometries(tiers);
  return cedar;
}

export function pine(a, x, z, i = 0) {
  const b = group(a, x, 0, z);
  b.rotation.y = i;
  b.scale.setScalar(1 + 0.21 * Math.cos(i * 0.7));
  cyl(b, bark, 0, 2, 0, 0.45, 4.7, "y", 0.29);
  foliage(b, i % 3 ? 0xffffff : 0xa5daff, fronds(), 0, 0, 0, 1, 1, 1);
}
