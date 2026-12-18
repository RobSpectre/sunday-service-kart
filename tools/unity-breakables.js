// Keep removable panels intact through the native exporter's tile batching.
// The browser course keeps its cheap, static instance batches.
import * as T from "three";
import { group, box, cyl } from "../scenery-parts.js";

const shapes = new Map(), paints = new Map();
export function prepareBreakables(parent) {
  function visit(o, tagged) {
    tagged ||= o.userData.breakable;
    if (tagged && o.userData.shape) {
      const { shape, paint } = o.userData;
      if (!shapes.has(shape)) {
        if (shape !== "box" && shape !== "ball" && !shape.startsWith("ring"))
          throw new Error("Unknown breakable shape " + shape);
        const geometry = shape === "box" ? new T.BoxGeometry() :
          shape === "ball" ? new T.SphereGeometry(1, 16, 11) :
          new T.CylinderGeometry(+shape.slice(4), 1, 1, 16);
        geometry.computeBoundingBox();
        shapes.set(shape, geometry);
      }
      if (!paints.has(paint))
        paints.set(paint, new T.MeshLambertMaterial({ color: paint }));
      o.add(new T.Mesh(shapes.get(shape), paints.get(paint)));
      delete o.userData.shape;
    }
    for (const c of o.children) visit(c, tagged);
  }
  visit(parent, false);
}

// Measure the actual panel in its horizontal frame, including shear and slope.
// Encode heading and half sizes in milliradians/mm in the SSK1 joint name.
// This keeps collision geometry and artwork on the same version of the course.
export function fixtureJoint(o) {
  // Bridge girders are already oriented in world space.
  const m = (o.userData.girders ? o.children[0] : o).matrixWorld.elements;
  const angle = Math.atan2(m[8], m[10]);
  const local = new T.Matrix4().makeRotationY(-angle);
  const bounds = new T.Box3();
  function include(c) {
    if (c !== o && c.userData.breakable) return;
    // Measure a shop by its brick core. Awnings and projecting signs
    // should not keep a driver two metres away from the shopfront.
    if (c.isMesh && (o.userData.breakable !== "shop" || c.parent.userData.surface === "brick")) {
      const matrix = new T.Matrix4().multiplyMatrices(local, c.matrixWorld);
      bounds.union(c.geometry.boundingBox.clone().applyMatrix4(matrix));
    }
    for (const child of c.children) include(child);
  }
  include(o);
  if (bounds.isEmpty()) throw Error("Empty breakable panel");
  const p = bounds.getCenter(new T.Vector3()).applyMatrix4(local.invert());
  p.z *= -1;
  const half = bounds.getSize(new T.Vector3()).multiplyScalar(.5);
  const values = [Math.PI - angle, half.x, half.y, half.z];
  return { name: ["Break", o.userData.breakable, ...values.map(x => Math.round(x*1000))].join(" "), p };
}

// Portable race furniture sits off the paint, away from wall rides and forks.
// Sections are independent, so even a grazing impact opens a visible gap.
export function courseFurniture(route, id) {
  const fixtures = group(route.world);
  const dark = 0x192643, amber = 0xffb521, cream = 0xfff7df;
  const paint = [7, 10].includes(id) ? 0xfc318c : 0xff5024;
  for (let i = 0, d = 34; d < route.length - 27; ++i, d += 108 + (i % 3) * 19) {
    const side = i % 2 ? 1 : -1;
    if (route.walls.some(w => w.side === side && d > w.start-18 && d < w.end+18) ||
        route.cuts.some(c => c.side === side && d > c.start-20 && d < c.end+20) ||
        (route.bridge && Math.abs(d-route.bridge.center) < route.bridge.half+14)) continue;
    for (let j = -2; j <= 2; j++) {
      const f = route.frame(d+j*4);
      f.pos.addScaledVector(f.side, 11.5*side);
      f.pos.y = route.height(f.pos.x, f.pos.z);
      const base = group(fixtures);
      base.position.copy(f.pos);
      base.rotation.y = f.yaw;
      if (Math.abs(j) === 2) {
        base.userData.breakable = "cone";
        box(base, dark, 0,.10,0,.89,.2,.89);
        cyl(base, paint, 0,.71,0,.39,1.1,"y",.085);
        cyl(base, cream, 0,.77,0,.26,.21,"y",.2);
      } else {
        base.userData.breakable = "board";
        for (const end of [-1, 1]) {
          box(base, dark, 0,.10,1.51*end,1.03,.2,.55);
          box(base, dark, 0,.86,1.51*end,.22,1.44,.24);
          box(base, amber, 0,1.63,1.51*end,.24,.21,.21);
        }
        box(base, dark, 0,.54,0,.24,.19,3.6);
        box(base, cream, 0,1.08,0,.26,.75,3.82);
        for (let n = -3; n <= 3; n++)
          box(base, paint, 0,1.08,n*.513,.275,.69,.263).rotation.x = side*.44;
      }
    }
  }
  prepareBreakables(fixtures);
}
