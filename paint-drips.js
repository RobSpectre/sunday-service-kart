import * as T from "three";
import { colors } from "./models.js";
import { drivingFrame } from "./free-drive.js";

const { clamp } = T.MathUtils;
const gravity = 13, dry = 6.5;

// A splotch with rounded lobes, flat on the road.
function splotch() {
  const shape = [];
  for (let i = 0; i < 26; i++) {
    const a = i * Math.PI / 13;
    const r = .78 + .15 * Math.sin(3 * a + .4) + .1 * Math.sin(5 * a + 1.7);
    shape.push(new T.Vector2(Math.cos(a) * r, Math.sin(a) * r));
  }
  return new T.ShapeGeometry(new T.Shape(shape), 1).rotateX(-Math.PI / 2);
}

// Drops falling off the painted karts, and the spots they leave behind. Two
// draw calls for the whole field. A ring of slots reuses the oldest.
export function paintDrips(scene, route, light) {
  const count = light ? 48 : 110;
  const falling = new T.InstancedMesh(new T.SphereGeometry(1, 8, 6),
    new T.MeshLambertMaterial({ emissive: 0x222222 }), count);
  const spots = new T.InstancedMesh(splotch(), new T.MeshStandardMaterial({
    roughness: .2, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2,
  }), count * 2);
  const drops = [], marks = [], due = new Map();
  const matrix = new T.Matrix4(), turn = new T.Quaternion(), size = new T.Vector3();
  const color = new T.Color(), up = new T.Vector3(0, 1, 0), spin = new T.Quaternion();
  let serial = 0, last = -Infinity;
  // A repeatable scatter. Drawing never touches the race's random stream.
  const scatter = n => { const v = Math.sin(n * 91.7 + 4.1) * 43758.5453; return v - Math.floor(v); };
  for (const mesh of [falling, spots]) {
    mesh.frustumCulled = false;
    mesh.receiveShadow = mesh === spots;
    mesh.count = 0;
    mesh.setColorAt(0, color);
  }

  function shed(r, coat, time, viewers) {
    if (!coat.length || time < 0) return;
    let next = due.get(r) ?? 0;
    if (time < next || !viewers.some(v => v.base.position.distanceToSquared(r.base.position) < 80 ** 2)) return;
    let wet = 0;
    for (const l of coat) wet += l.amount * (1 - clamp((time - l.at) / l.life, 0, 1) ** 2);
    // A soaked kart sheds twice as fast as one with a single splat.
    due.set(r, Math.max(next, time - .1) + (light ? .16 : .085) / clamp(wet, .3, 1.4));
    const n = ++serial, layer = coat[Math.floor(scatter(n) * coat.length)];
    const edge = scatter(n + .3) * 2 - 1, side = scatter(n + .6) < .5 ? -1 : 1;
    const at = r.onFoot ? new T.Vector3(edge * .34, .75, side * .26)
      : n % 2 ? new T.Vector3(side * .93, .34, edge * 1.35) : new T.Vector3(edge * .8, .36, -1.5);
    r.m.localToWorld(at);
    const ground = drivingFrame(route, r);
    const carry = r.onFoot ? 0 : (r.v || 0) * .45;
    drops.push({ at, vx: ground.f.x * carry, vz: ground.f.z * carry, from: time, paint: layer.paint,
      size: .035 + .03 * scatter(n + .9), seed: n, floor: ground.pos.y - r.height });
    if (drops.length > count) drops.shift();
  }

  function draw(time) {
    if (time < last) drops.length = marks.length = 0;
    last = time;
    let n = 0;
    for (let i = drops.length - 1; i >= 0; i--) {
      const d = drops[i], age = time - d.from;
      const y = d.at.y - gravity * age * age / 2;
      if (y > d.floor + .04) continue;
      drops.splice(i, 1);
      const x = d.at.x + d.vx * age, z = d.at.z + d.vz * age;
      marks.push({ x, y: Math.max(d.floor, route.height?.(x, z) ?? d.floor) + .102, z, ...d, from: time });
      if (marks.length > count * 2) marks.shift();
    }
    for (const d of drops) {
      const age = time - d.from;
      // Stretch into a bead as it speeds up.
      size.set(d.size, d.size * (1 + age * 4), d.size);
      matrix.compose(new T.Vector3(d.at.x + d.vx * age, d.at.y - gravity * age * age / 2, d.at.z + d.vz * age), turn, size);
      falling.setMatrixAt(n, matrix);
      falling.setColorAt(n++, color.setHex(colors[d.paint] ?? 0xffffff));
    }
    falling.count = n;
    n = 0;
    for (let i = marks.length - 1; i >= 0; i--) {
      const m = marks[i], age = time - m.from;
      if (age > dry) { marks.splice(i, 1); continue; }
      const s = m.size * 4.6 * Math.min(1, .5 + age * 6) * Math.min(1, (dry - age) / 1.6);
      size.set(s * (.8 + .5 * scatter(m.seed + .2)), 1, s);
      matrix.compose(new T.Vector3(m.x, m.y, m.z), spin.setFromAxisAngle(up, m.seed * 2.4), size);
      spots.setMatrixAt(n, matrix);
      spots.setColorAt(n++, color.setHex(colors[m.paint] ?? 0xffffff));
    }
    spots.count = n;
    for (const mesh of [falling, spots]) {
      if (mesh.count && !mesh.parent) scene.add(mesh);
      mesh.visible = mesh.count > 0;
      if (!mesh.count) continue;
      mesh.instanceMatrix.needsUpdate = mesh.instanceColor.needsUpdate = true;
    }
  }
  return { shed, draw, falling, spots,
    dispose() {
      for (const mesh of [falling, spots]) {
        mesh.removeFromParent();
        mesh.geometry.dispose();
        mesh.material.dispose();
        mesh.dispose();
      }
    } };
}
