import { alignKart } from "./dynamics.js";
import * as T from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";

// Ten poses a second, quantized in track coordinates so a run fits comfortably
// in local storage. Remember the branch as well as progress along the circuit.
const stride = 6;
function ghostVehicle(model, id) {
  const meshes = [];
  model.updateMatrixWorld(true);
  model.traverse((o) => {
    if (!o.isMesh) return;
    const g = o.geometry.index ? o.geometry.toNonIndexed() : o.geometry.clone();
    g.applyMatrix4(o.matrixWorld);
    // The unlit ghost uses one tint across fabric, hair, glass and paint.
    // Keep only the common position stream when merging those surfaces.
    g.deleteAttribute("uv");
    g.deleteAttribute("color");
    g.deleteAttribute("normal");
    meshes.push(g);
  });
  const material = new T.MeshBasicMaterial({
    color: 0x58ffff,
    transparent: true,
    opacity: 0.27,
    depthWrite: false,
  });
  const mesh = new T.Mesh(mergeGeometries(meshes), material);
  for (const m of meshes) m.dispose();
  mesh.scale.setScalar(id === 0 ? 0.84 : 1);
  return mesh;
}
export function timeTrial(models, previous, display) {
  const frames = [];
  const past = previous?.frames;
  let ghost,
    cursor = 0;
  return {
    frames,
    sample(t, r) {
      if (
        t < 0 ||
        frames.length / stride > t * 10 ||
        frames.length > stride * 9000
      )
        return;
      frames.push(
        Math.round(r.d * 10),
        Math.round(r.x * 100),
        Math.round(r.height * 100),
        Math.round((r.heading + 0.74 * r.yaw) * 100),
        Math.round((r.wall ? 1.32 * r.wallBank : r.yaw * 0.16) * 100),
        r.cut ? Math.round(r.cut.start) : -1,
      );
    },
    draw(t, route, scene, me) {
      if (!past?.length || t < 0) return;
      if (!ghost) {
        ghost = ghostVehicle(models[previous.who], previous.who);
        scene.add(ghost);
      }
      const at = Math.floor(t * 10) * stride;
      ghost.visible = at + stride < past.length;
      if (!ghost.visible) return;
      const mix = (offset) =>
        T.MathUtils.lerp(
          past[at + offset],
          past[at + stride + offset],
          t * 10 - at / stride,
        );
      const d = mix(0) * 0.1,
        x = mix(1) * 0.01;
      const cut =
        past[at + 5] < 0
          ? null
          : route.cuts.find((c) => Math.round(c.start) === past[at + 5]);
      const frame = route.frame(d, x, cut);
      ghost.position.copy(frame.pos);
      ghost.position.y += mix(2) * 0.01 + 0.09;
      alignKart(ghost, frame, mix(3) * 0.01, -mix(4) * 0.01);
      ghost.visible = d - me.d > -3 && d - me.d < 145;
      ghost.material.opacity = Math.min(
        0.27,
        Math.hypot(d - me.d, x - me.x) * 0.055,
      );
      while (cursor + stride < past.length && past[cursor + stride] < me.d * 10)
        cursor += stride;
      if (cursor + stride >= past.length || me.d < 0) return;
      const span = Math.max(1, past[cursor + stride] - past[cursor]);
      const delta =
        t - (cursor / stride + (me.d * 10 - past[cursor]) / span) * 0.1;
      display.textContent =
        (delta > 0 ? "+" : "−") + Math.abs(delta).toFixed(2);
      display.className = delta > 0 ? "behind" : "ahead";
    },
    dispose() {
      if (ghost) {
        ghost.removeFromParent();
        ghost.geometry.dispose();
        ghost.material.dispose();
      }
      display.textContent = "";
    },
  };
}
