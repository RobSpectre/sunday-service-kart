import * as T from "three";
import { RoundedBoxGeometry } from "three/examples/jsm/geometries/RoundedBoxGeometry.js";
import { alignKart } from "./dynamics.js";

const tau = 2 * Math.PI;
export function texture(draw) {
  if (typeof document === "undefined") return null;
  const canvas = document.createElement("canvas");
  canvas.width = canvas.height = 512;
  const ctx = canvas.getContext("2d");
  if (!ctx?.roundRect) return null;
  draw(ctx);
  const map = new T.CanvasTexture(canvas);
  map.colorSpace = T.SRGBColorSpace;
  map.anisotropy = 4;
  return map;
}

// Enamel face, brass lip and hand-drawn punctuation. Each side stays readable
// under the varying track lighting, even on the night courses.
export function enamel(ctx) {
  const grad = (...colors) => {
    const g = ctx.createLinearGradient(0, 0, 0, 512);
    colors.forEach((c, i) => g.addColorStop(i / (colors.length - 1), c));
    return g;
  };
  function rim(inset, radius, paint) {
    ctx.beginPath();
    ctx.roundRect(inset, inset, 512 - 2 * inset, 512 - 2 * inset, radius);
    ctx.fillStyle = paint;
    ctx.fill();
  }
  ctx.fillStyle = "#c64a0c";
  ctx.fillRect(0, 0, 512, 512);
  rim(4, 51, grad("#fffede", "#ffda22", "#ff8c0b", "#a93812", "#fff274"));
  rim(22, 54, grad("#ffffbd", "#ffc026", "#e36708", "#ffed66"));
  rim(45, 73, grad("#983014", "#2b114b", "#f5ad32"));
  rim(58, 64, grad("#8affff", "#1bdeff", "#727aff", "#af74ff"));
  rim(68, 54, grad("#16feef", "#05b9fb", "#1657dd", "#4520ac", "#951bdb"));
  ctx.save();
  ctx.clip();
  ctx.translate(256, 264);
  for (let i = 0; i < 16; i++) {
    ctx.rotate(tau / 16);
    ctx.beginPath();
    ctx.moveTo(0, 0);
    ctx.lineTo(-24, 330);
    ctx.lineTo(27, 330);
    ctx.fillStyle = "#c8fdff32";
    ctx.fill();
  }
  ctx.restore();
  ctx.lineJoin = "round";
  ctx.lineCap = "round";
  const mark = new Path2D(
    "M133 190 C140 65 376 61 376 185 Q376 248 307 272 Q286 279 286 308 L214 308 Q205 244 260 223 Q294 210 293 189 C292 155 217 155 217 199Z M211 343 Q211 330 224 330 H273 Q286 330 286 343 V390 Q286 404 273 404 H224 Q211 404 211 390Z",
  );
  for (const [offset, width, color] of [
    [14, 34, "#12113f"],
    [0, 26, "#141f54"],
    [3, 7, "#ffa91b"],
  ]) {
    ctx.save();
    ctx.translate(0, offset);
    ctx.strokeStyle = color;
    ctx.lineWidth = width;
    ctx.stroke(mark);
    ctx.restore();
  }
  ctx.fillStyle = grad("#fffdd3", "#ffffff", "#fffddf", "#fff893", "#ffbe13");
  ctx.fill(mark);
  ctx.fillStyle = "#ffffff34";
  ctx.beginPath();
  ctx.moveTo(77, 172);
  ctx.quadraticCurveTo(76, 74, 170, 75);
  ctx.lineTo(417, 75);
  ctx.quadraticCurveTo(331, 170, 77, 201);
  ctx.fill();
  for (const x of [51, 461])
    for (const y of [51, 461]) {
      for (const [s, dx, dy, color] of [
        [21, 0, 3, "#af4914"],
        [16, 0, 0, "#ffdd33"],
        [9, -4, -5, "#fffce9"],
      ]) {
        ctx.beginPath();
        ctx.arc(x + dx, y + dy, s, 0, tau);
        ctx.fillStyle = color;
        ctx.fill();
      }
    }
}
function landing(ctx) {
  const g = ctx.createRadialGradient(256, 256, 2, 256, 256, 254);
  for (const [r, c] of [
    [0, "#060c3fba"],
    [0.44, "#13115895"],
    [0.6, "#21ccff76"],
    [0.68, "#13caff26"],
    [1, "#24ccff00"],
  ])
    g.addColorStop(r, c);
  ctx.fillStyle = g;
  ctx.fillRect(0, 0, 512, 512);
  for (let i = 0; i < 4; i++) {
    ctx.beginPath();
    ctx.arc(256, 256, 159, (i * tau) / 4 + 0.09, ((i + 1) * tau) / 4 - 0.09);
    ctx.lineWidth = 10;
    ctx.lineCap = "round";
    ctx.strokeStyle = "#abffff";
    ctx.stroke();
  }
}
function glint() {
  const star = new T.Shape();
  star.moveTo(0, 1);
  for (let i = 1; i <= 8; i++) {
    const a = (i * tau) / 8,
      r = i % 2 ? 0.29 : 1;
    star.lineTo(r * Math.sin(a), r * Math.cos(a));
  }
  return new T.ShapeGeometry(star);
}
export function crateEffects(scene, route, me, trial) {
  const boxes = [];
  if (!trial)
    for (const pad of route.pads) {
      if (pad.type !== "crate") continue;
      for (const x of [-4, 0, 4])
        boxes.push({ ...route.frame(pad.d, x), x, d: pad.d });
    }
  if (!boxes.length) return { draw() {}, dispose() {} };
  const batches = [];
  const pose = new T.Object3D(),
    tint = new T.Color();
  function batch(geo, material, capacity) {
    const mesh = new T.InstancedMesh(geo, material, capacity);
    mesh.instanceMatrix.setUsage(T.DynamicDrawUsage);
    mesh.frustumCulled = false;
    mesh.count = 0;
    batches.push(mesh);
    scene.add(mesh);
    return mesh;
  }
  const map = texture(enamel),
    pad = texture(landing);
  const fronts = batch(
    new RoundedBoxGeometry(2, 2, 2, 4, 0.22),
    new T.MeshPhongMaterial({
      map,
      emissiveMap: map,
      emissive: 0xaaaaff,
      shininess: 35,
      specular: 0x25222d,
      color: 0xafb3c0,
    }),
    boxes.length,
  );
  const shadows = batch(
    new T.PlaneGeometry(3.86, 3.86).rotateX(-Math.PI / 2),
    new T.MeshBasicMaterial({
      map: pad,
      transparent: true,
      depthWrite: false,
      polygonOffset: true,
      polygonOffsetFactor: -1,
    }),
    boxes.length,
  );
  const stars = batch(
    glint(),
    new T.MeshBasicMaterial({ side: T.DoubleSide }),
    boxes.length * 3 + 6 * 14,
  );
  const chips = batch(
    new T.OctahedronGeometry(1),
    new T.MeshBasicMaterial(),
    6 * 16,
  );
  const shards = [0xff941e, 0x35f7ff, 0xffed46, 0x635aff, 0xfffddd];
  function stamp(batch, color) {
    pose.updateMatrix();
    if (color != null) batch.setColorAt(batch.count, tint.setHex(color));
    batch.setMatrixAt(batch.count++, pose.matrix);
  }
  function draw(time, racers, viewer = me, forward) {
    for (const mesh of batches) mesh.count = 0;
    for (const b of boxes) {
      const here = viewer.base.position;
      const distance = b.pos.distanceToSquared(here);
      if (distance > 165 ** 2) continue;
      // Rebuild this small batch for each camera. Another local driver
      // can still collect the same crate even when it vanishes in this view.
      if (
        viewer.crate?.d === b.d &&
        viewer.crate.x === b.x &&
        time - (viewer.picked ?? viewer.rolled) < 1
      )
        continue;
      if (forward && distance < 14 ** 2) {
        const ahead =
          ((b.pos.x - here.x) * forward.x + (b.pos.z - here.z) * forward.z) *
          (viewer.rear ? -1 : 1);
        if (ahead < -0.6) continue;
      }
      const phase = time * 3.2 + b.d * 0.27 + b.x * 0.32;
      pose.position.copy(b.pos);
      pose.position.y += 0.064;
      alignKart(pose, b, time * 0.86);
      pose.scale.setScalar(1 + 0.05 * Math.sin(phase));
      stamp(shadows);
      pose.position.y += 1.38 + 0.13 * Math.sin(phase);
      pose.rotation.set(
        0.085 * Math.cos(phase),
        b.yaw + time * 0.94 + b.x * 0.088,
        0.108 * Math.sin(phase),
        "YXZ",
      );
      pose.scale.setScalar(1);
      stamp(fronts);
      for (let j = 0; j < 3; j++) {
        const a = phase * 0.75 + (tau * j) / 3;
        const s =
          0.045 + 0.119 * Math.pow(0.5 + 0.5 * Math.cos(2 * phase + 4 * j), 3);
        pose.position
          .set(
            Math.cos(a) * 1.48,
            1.52 + 1.15 * Math.sin(a * 1.5),
            Math.sin(a) * 1.48,
          )
          .add(b.pos);
        pose.scale.set(s, s * 1.5, s);
        pose.rotation.set(0, b.yaw, 0.18 * Math.cos(phase + j), "YXZ");
        stamp(stars, j === 1 ? 0x9bffff : 0xfffdd4);
      }
    }
    for (const r of racers) {
      const u = (time - (r.picked ?? r.rolled)) / 0.42;
      if (
        !(u >= 0 && u < 1) ||
        r.base.position.distanceToSquared(viewer.base.position) > 75 ** 2
      )
        continue;
      const t = 1 - (1 - u) ** 3;
      for (let j = 0; j < 26; j++) {
        const a = j * 2.4,
          spark = j % 2,
          f = 0.45 + t * (1.48 + (j % 4) * 0.48);
        const s = (spark ? 0.24 : 0.29) * (1 - u) ** 1.37;
        pose.position.set(
          Math.sin(a) * f,
          1.05 + Math.cos(a) * f * 0.52 + u * (2.5 + (j % 6) * 0.85 - 4 * u),
          1.15 - u * (3 + (j % 4)),
        );
        pose.position.applyQuaternion(r.base.quaternion).add(r.base.position);
        pose.rotation.set(
          spark ? 0 : 6 * u,
          r.base.rotation.y + (spark ? 0 : a + u * 7),
          a + u * 2,
          "YXZ",
        );
        pose.scale.set(0.82 * s, 1.5 * s, s * 0.5);
        stamp(
          spark ? stars : chips,
          spark ? 0xfffbea : shards[j % shards.length],
        );
      }
    }
    for (const mesh of batches) {
      mesh.visible = mesh.count > 0;
      mesh.instanceMatrix.needsUpdate = true;
      if (mesh.instanceColor) mesh.instanceColor.needsUpdate = true;
    }
  }
  function dispose() {
    map?.dispose();
    pad?.dispose();
    for (const mesh of batches) {
      mesh.removeFromParent();
      mesh.material.dispose();
      mesh.geometry.dispose();
      mesh.dispose();
    }
  }
  return { draw, dispose };
}
