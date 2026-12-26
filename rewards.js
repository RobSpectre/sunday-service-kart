import * as T from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";
import { boost } from "./driving.js";
import { way } from "./dynamics.js";

// Only a fresh press during the second light counts. Keep the start of
// this uninterrupted hold, so holding through 3 or tapping on 1 won't arm.
export function preload(r, gas, time, brake = false) {
  if (!gas || brake) r.armed = false;
  else if (!r.gasDown) r.armed = time >= -2 && time < -1;
  r.gasDown = gas;
}

export function launch(r, gas, time) {
  const ready = r.armed && gas;
  r.armed = false;
  if (!ready) return false;
  boost(r, time, 49, 1.27);
  r.launch = time;
  return true;
}

// Follow the actual racing line. Drivers on a parallel shortcut cannot draft
// through the intervening buildings. A brief gap will drain the meter.
export function draft(r, racers, dt, time) {
  if (
    r.v < 14 ||
    r.boost > time ||
    r.hit > time ||
    r.air ||
    r.rail ||
    r.finished != null || r.exploring
  ) {
    r.draft = 0;
    return false;
  }
  const inWake = racers.some((lead) => {
    if (
      lead === r ||
      lead.cut !== r.cut || way(lead) !== way(r) ||
      lead.v < 15 ||
      lead.air ||
      lead.finished != null || lead.exploring
    )
      return false;
    const distance = way(r) * (lead.d - r.d) / (r.cut?.ratio || 1);
    return (
      distance > 3.1 &&
      distance < 30 &&
      Math.abs(lead.x - r.x) < 1.65 + distance * 0.032
    );
  });
  r.draft = Math.max(0, (r.draft || 0) + dt * (inWake ? 1 : -2.4));
  if (r.draft < 1) return false;
  r.draft = 0;
  boost(r, time, 51, 1.15);
  r.slipEnd = time + 1.15;
  return true;
}

export function coinsAlong(route) {
  const tokens = [];
  function add(d, x, cut = null) {
    const { pos, yaw } = route.frame(d, x, cut);
    tokens.push({ pos, yaw, x, d, cut, next: -Infinity });
  }
  for (
    let centre = 123, i = 0;
    centre < route.length - 45;
    centre += 155, i++
  ) {
    const { side } = route.frame(centre - 19);
    const bend = side.dot(route.frame(centre + 18).f);
    const line =
      Math.abs(bend) > 0.07 ? Math.sign(bend) * 3.65 : [0, -3.8, 3.8][i % 3];
    for (let j = -1; j <= 1; j++) {
      const d = centre + j * 15;
      if (
        route.pads.some(
          (p) =>
            Math.abs(p.d - d) < 8 ||
            (p.size && d >= p.d && d < p.d + p.size + 3),
        )
      )
        continue;
      add(d, line * (j === 0 ? 1 : 0.84));
    }
  }
  for (const cut of route.cuts) {
    for (let j = -1; j <= 1; j++)
      add(
        (cut.start + cut.end) / 2 +
          j * Math.min(16 * cut.ratio, cut.span * 0.25),
        0,
        cut,
      );
  }
  return tokens;
}

export function collect(r, tokens, route, old, time) {
  if ((r.air && r.height > 1.7) || r.finished != null) return false;
  if (r.onFoot) {
    // A walker picks up coins by touch, or reaches further with a magnet.
    const reach = r.magnet > time ? 14 : 1.7;
    const token = !r.exploring && tokens.find(t => t.next <= time && t.cut === r.cut &&
      Math.abs(t.x - r.x) < reach && Math.abs(t.d - r.d) < reach * (r.cut?.ratio ?? 1));
    if (!token) return false;
    token.next = time + 4;
    r.coins = Math.min(10, (r.coins || 0) + 1);
    r.gleam = time;
    return true;
  }
  const delta = Math.abs(r.d - old);
  if (!delta) return false;
  for (const token of tokens) {
    if (
      token.next > time ||
      token.cut !== r.cut ||
      ((r.magnet <= time || r.magnet == null) && Math.abs(token.x - r.x) > 1.85)
    )
      continue;
    const gap = route.wrap(r.d > old ? token.d - old : old - token.d);
    if (gap === 0 || gap > delta) continue;
    token.next = time + 4;
    r.coins = Math.min(10, (r.coins || 0) + 1);
    r.gleam = time;
    if (r.magnet > time) boost(r, time, 44, 0.39);
    if (!r.rail && r.hit <= time)
      r.v = Math.min(Math.max(r.topSpeed, r.v), r.v + 1.7);
    return true;
  }
  return false;
}

// The bevels, concentric bands and lightning bolt share one indexed draw call.
function stampedCoin() {
  const parts = [];
  function add(geometry, color, spin = 0) {
    const g = geometry.index ? geometry.toNonIndexed() : geometry;
    const c = new T.Color(color);
    const count = g.attributes.position.count;
    const attr = new T.BufferAttribute(new Float32Array(count * 3), 3);
    for (let i = 0; i < count; i++) attr.setXYZ(i, c.r, c.g, c.b);
    g.setAttribute("color", attr);
    if (spin) g.rotateY(spin);
    parts.push(g);
    if (geometry !== g) geometry.dispose();
  }
  add(
    new T.CylinderGeometry(0.79, 0.79, 0.19, 40).rotateX(Math.PI / 2),
    0xff9500,
  );
  const bolt = new T.Shape();
  bolt.moveTo(0.04, 0.465);
  bolt.lineTo(0.315, 0.465);
  bolt.lineTo(0.065, 0.115);
  bolt.lineTo(0.32, 0.115);
  bolt.lineTo(-0.125, -0.485);
  bolt.lineTo(-0.03, -0.08);
  bolt.lineTo(-0.3, -0.08);
  bolt.closePath();
  for (const side of [0, Math.PI]) {
    add(
      new T.TorusGeometry(0.706, 0.075, 8, 40).translate(0, 0, 0.086),
      0xffef58,
      side,
    );
    add(
      new T.TorusGeometry(0.562, 0.021, 6, 36).translate(0, 0, 0.098),
      0xce600e,
      side,
    );
    add(
      new T.ExtrudeGeometry(bolt, {
        depth: 0.043,
        bevelThickness: 0.013,
        bevelSize: 0.018,
        bevelSegments: 2,
      }).translate(0, 0, 0.11),
      0xffffa2,
      side,
    );
  }
  const geo = mergeGeometries(parts);
  parts.forEach((p) => p.dispose());
  return geo;
}

export function rewards(scene, route, me, beep, viewers = [me]) {
  const tokens = coinsAlong(route);
  const coins = new T.InstancedMesh(
    stampedCoin(),
    new T.MeshStandardMaterial({
      vertexColors: true,
      roughness: 0.26,
      metalness: 0.22,
      emissive: 0x923300,
      emissiveIntensity: 0.35,
    }),
    tokens.length,
  );
  const waves = new T.InstancedMesh(
    new T.TorusGeometry(1, 0.013, 5, 64).rotateX(Math.PI / 2),
    new T.MeshBasicMaterial({
      color: 0xffef7c,
      transparent: true,
      opacity: 0.79,
      depthWrite: false,
    }),
    18,
  );
  const assets = [coins, waves];
  for (const mesh of assets) {
    mesh.frustumCulled = false;
    mesh.instanceMatrix.setUsage(T.DynamicDrawUsage);
    scene.add(mesh);
  }
  const t = new T.Object3D();
  const up = new T.Vector3(0, 1, 0);
  const normal = new T.Vector3();
  function emit(mesh) {
    t.updateMatrix();
    mesh.setMatrixAt(mesh.count++, t.matrix);
  }
  function draw(time, racers) {
    for (const m of assets) m.count = 0;
    t.scale.setScalar(1);
    for (const token of tokens) {
      if (
        token.next > time ||
        !viewers.some(
          (r) => r.base.position.distanceToSquared(token.pos) <= 150 ** 2,
        )
      )
        continue;
      const beat = time * 3.5 + token.d * 0.074;
      t.position.copy(token.pos);
      for (const me of viewers) {
        if (!(me.magnet > time && token.cut === me.cut)) continue;
        const gap = route.wrap(token.d - me.d) / (me.cut?.ratio || 1);
        if (gap < 30) {
          const u = (1 - gap / 30) ** 2;
          t.position.lerp(me.base.position, u);
          t.position.y += Math.sin(u * Math.PI) * 1.8;
          break;
        }
      }
      t.position.y += 1.26 + 0.15 * Math.sin(beat);
      t.rotation.set(0.12, token.yaw + beat, 0.12, "YXZ");
      emit(coins);
    }
    t.rotation.set(0, 0, 0);
    for (const r of racers) {
      const u = (time - r.bellTime) / 0.58;
      if (!(u >= 0 && u < 1)) continue;
      // Keep the expanding bell waves tangent to the hillside at activation.
      if (route.height) {
        const { x, z } = r.bellCenter;
        normal.set(
          route.height(x - 1, z) - route.height(x + 1, z),
          2,
          route.height(x, z - 1) - route.height(x, z + 1),
        );
        t.quaternion.setFromUnitVectors(up, normal.normalize());
      }
      for (let i = 0; i < 3; i++) {
        const size = (u - i * 0.105) * 23;
        if (size < 0.1) continue;
        t.position.copy(r.bellCenter);
        t.position.y += 0.26 + i * 0.48;
        t.scale.set(size, 8 * (1 - u), size);
        emit(waves);
      }
    }
    for (const m of assets) {
      m.visible = m.count > 0;
      if (m.visible) m.instanceMatrix.needsUpdate = true;
    }
  }
  return {
    draw,
    pick(r, old, time) {
      if (collect(r, tokens, route, old, time) && viewers.includes(r))
        beep(880 * 2 ** ([0, 2, 4, 7, 9, 12][r.coins % 6] / 12), 0.12);
    },
    dispose() {
      for (const m of assets) {
        m.removeFromParent();
        m.dispose();
        m.material.dispose();
        m.geometry.dispose();
      }
    },
  };
}
