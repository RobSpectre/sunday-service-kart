import * as T from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";
import { runningLeg } from "./models.js";
import { chassisOf } from "./costumes.js";
import { alignKart } from "./dynamics.js";
import { drivingFrame } from "./free-drive.js";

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
export function kartRig(source, id, paint, light = false, detachable = false) {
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
  const rider = detachable && m.getObjectByName("rider");
  const legs = rider ? [-1,1].map(side => runningLeg(id, side)) : [];
  for (const part of [...wheels, ...arms, ...legs, ...(rider ? [rider] : [])]) {
    const origin = part.position.clone();
    part.removeFromParent();
    part.position.set(0, 0, 0);
    bake(part, paint, light, part === rider);
    part.position.copy(origin);
  }
  bake(m, paint, light);
  m.scale.setScalar(chassisOf(id) === 0 ? 0.84 : 1);
  if (!rider) {
    m.add(head, ...wheels, ...arms);
    return { m, head, neck: pivot, arms, wheels };
  }
  const chassis = new T.Group();
  chassis.add(...m.children, ...wheels);
  m.add(chassis, rider, head, ...arms, ...legs);
  for (const leg of legs) leg.visible = false;
  const seat = rider.position.clone();
  return { m, head, neck: pivot, arms, wheels, legs, rider, chassis, seat,
    neckOffset: pivot.clone().sub(seat) };
}

// Move the actual shell and axles, leaving each player's head, suit, arms
// and camera on their own race node. A parked shell lives in world space.
export function fitKart(r, rig, scene, route) {
  if (r.fitted === rig && r.standing === r.onFoot) return;
  r.fitted = rig;
  r.standing = r.onFoot;
  const { chassis, wheels, seat } = rig;
  const scale = chassisOf(r.kart.id) === 0 ? .84 : 1;
  if (r.onFoot) {
    const ground = drivingFrame(route, r.kart);
    scene.add(chassis);
    chassis.position.copy(ground.pos);
    chassis.position.y += .085;
    alignKart(chassis, ground, 0);
    chassis.scale.setScalar(scale);
    r.rider.position.set(0, 1.77, 0);
  } else {
    r.m.add(chassis);
    chassis.position.set(0, 0, 0);
    chassis.rotation.set(0, 0, 0);
    chassis.scale.setScalar(1);
    r.rider.position.copy(seat);
  }
  r.m.scale.setScalar(r.onFoot ? 1 : scale);
  r.neck.copy(r.rider.position).add(r.neckOffset);
  r.wheels = r.onFoot ? [] : wheels;
  for (const arm of r.arms) {
    arm.position.y = r.rider.position.y - .56;
    arm.position.z = r.rider.position.z;
  }
  for (const leg of r.legs) {
    leg.visible = r.onFoot;
    leg.position.y = .78;
  }
}

export function runningPose(r, shown) {
  const swing = r.walking ? Math.sin(shown.travel * 1.48) : 0;
  // The base and camera keep following the road. Rotate the whole rider,
  // including both hands and the marker, independently of the stride.
  r.m.rotation.set(0, -r.aim, 0);
  r.m.position.set(0, .04 + .13 * Math.abs(swing), 0);
  for (const leg of r.legs)
    leg.rotation.set(Math.sign(leg.position.x) * swing * .77, 0, 0);
  for (const arm of r.arms) {
    arm.scale.z = 1;
    arm.rotation.set(arm.position.x < 0 ? 1.02 - .62 * swing : r.marker ? -.06 : 1.02 + .62 * swing, 0, 0);
  }
}

const pivot = new T.Vector3();
export function tumblePose(r, shown, time) {
  const e = r.ejection;
  if (!e.flying) {
    const u = T.MathUtils.smoothstep(time - e.start, 0, .32);
    r.m.rotation.set(0, e.side * u * 2 * Math.PI, .21 * Math.sin(Math.PI * u));
    return;
  }
  // Roll around the belly, leaving the contact shadow on the ground.
  const loose = e.bounced ? T.MathUtils.smoothstep(e.vy, -4, 4) : 1;
  const pitch = e.pitch - (1 - loose) * (e.pitch - Math.round(e.pitch / (2 * Math.PI)) * 2 * Math.PI);
  r.m.rotation.set(pitch, .5 * e.side * loose, .52 * Math.sin(e.pitch) * loose, "YXZ");
  pivot.set(0, 1.38, 0).applyQuaternion(r.m.quaternion);
  r.m.position.set(-pivot.x, 1.44 + shown.height - pivot.y, -pivot.z);
  for (const [i, limb] of [...r.arms, ...r.legs].entries()) {
    const sign = i % 2 ? 1 : -1;
    limb.scale.z = 1;
    limb.rotation.set((i < 2 ? .72 : 0) + loose * e.joints[i].angle,
      i < 2 ? sign * 1.13 * loose : 0, sign * .53 * loose);
  }
  r.head.rotation.z = loose * .32 * Math.sin(e.pitch * 2);
}
