// Race props, shared by all viewports. Geometry is batched once per kind of
// moving part. Drawing a seat only changes transforms and per-seat visibility.
import * as T from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";
import { group, part, box, ball, cyl, ring, line } from "./model-parts.js";
import { buildPals } from "./paw-pals.js";
import { stationModel } from "./station-art.js";
import { RAMP, POP, GATES, balloonLane, hasStar } from "./block-party.js";

const ink = 0x0c1c50, paper = 0xfffdf3, pink = 0xff3278, blue = 0x11cffa;
const mint = 0x24ffd4, violet = 0x8b57ff, mango = 0xff8715, gold = 0xffde29;
const colors = [pink, blue, violet];
const tau = Math.PI * 2, both = [-1, 1];
const { clamp, smoothstep } = T.MathUtils;

// Baked highlights keep small details readable against bright skies as
// well as at night. Reserve dynamic lighting and shadows for the karts.
function batch(parts, shade = 0.39) {
  parts.updateMatrixWorld(true);
  const meshes = [];
  parts.traverse(obj => {
    if (!obj.isMesh) return;
    const g = obj.geometry.index ? obj.geometry.toNonIndexed() : obj.geometry;
    g.applyMatrix4(obj.matrixWorld);
    g.deleteAttribute("uv");
    const n = g.attributes.normal, c = obj.material.color;
    const rgb = new T.BufferAttribute(new Float32Array(n.count * 3), 3);
    for (let i = 0; i < n.count; i++) {
      const light = 1 - shade + shade * Math.max(-1, -0.39 * n.getX(i) + 0.67 * n.getY(i) + 0.63 * n.getZ(i));
      const spec = light > 0.93 ? (light - 0.93) * 1.45 : 0;
      rgb.setXYZ(i, c.r * light + spec, c.g * light + spec, c.b * light + spec);
    }
    g.setAttribute("color", rgb);
    meshes.push(g);
  });
  return mergeGeometries(meshes);
}

function marquee() {
  const g = group();
  ring(g, 0xbb5411, 0, 0, -0.09, 4.12, 0.46);
  ring(g, gold, 0, 0, 0.08, 4.12, 0.39);
  ring(g, 0xfff79c, 0, 0, 0.03, 3.76, 0.075);
  for (let i = 0; i < 32; i++) {
    const a = tau * i / 32;
    part(g, paper, new T.SphereGeometry(0.129, 8, 6),
      Math.cos(a) * 4.12, Math.sin(a) * 4.12, 0.46);
  }
  return g;
}

function rampRow(k) {
  const g = group();
  for (let col = 0; col < 4; col++) {
    const x = (col - 1.5) * 3.2;
    box(g, ink, x, -0.38, 0, 3.19, 0.68, 1.52, 0.075);
    box(g, [pink, mango, mint, blue][k], x, -0.12, 0, 3.16, 0.34, 1.47, 0.13);
    if (col === 0 || col === 3) {
      const s = Math.sign(x);
      box(g, ink, x + s * 1.44, 0.072, 0, 0.34, 0.24, 1.49, 0.061);
      box(g, paper, x + s * 1.44, 0.2, 0, 0.18, 0.032, 1.08);
    }
  }
  for (const x of [-3.16, 0, 3.16])
    for (const s of both)
      box(g, paper, x + s * 0.52, 0.08, 0, 1.28, 0.075, 0.34).rotation.y = -s * 0.51;
  return g;
}

function balloon(slot) {
  const g = group();
  const c = colors[slot];
  ball(g, c, 0, 0, 0, 1.62, 1.87, 1.62);
  cyl(g, c, 0, -1.98, 0, 0.26, 0.37, "y", 0.08);
  const gloss = ball(g, paper, -0.61, 1.03, 1.17, 0.14, 0.31, 0.13);
  gloss.rotation.set(-0.48, -0.27, -0.48);
  ball(g, paper, -0.93, 0.55, 1.26, 0.078);
  const twine = [[0,-2,0],[0.18,-2.32,0.07],[-0.12,-3.12,-0.19],[0,-4.47,0]];
  line(g, paper, 0.025, twine);
  return g;
}

function gate(slot) {
  const g = group();
  const c = slot ? violet : blue, deep = slot ? 0x4d20b4 : 0x0069d8;
  // Cantilever both arches. The middle is a playable lane too.
  const side = slot ? 1 : -1, x = side * 4.07;
  box(g, ink, x, 3.12, 0, 1.14, 7.34, 1.62, 0.15);
  for (let j = 0; j < 5; ++j) {
    box(g, j & 1 ? deep : c, x, 0.74 + j * 1.25, 0, 1.38, 1.19, 1.96, 0.14);
    box(g, paper, x, 0.74 + j * 1.25, 1.001, 0.18, 0.99, 0.043);
  }
  box(g, ink, 0, 6.72, 0, 8.36, 1.63, 1.91, 0.32);
  box(g, c, 0, 6.83, 0.1, 8.31, 1.55, 2, 0.26);
  box(g, deep, 0, 6.82, 1.11, 7.88, 1.19, 0.13, 0.058);
  for (const s of both)
    for (let j = 0; j < 3; j++) {
      const p = s * (1.62 + 0.82 * j);
      box(g, mint, p, 6.82, 1.222, 0.39, 0.81, 0.132).rotation.z = -s * 0.36;
    }
  return g;
}

function floorArrow() {
  const g = group();
  for (const s of both) {
    box(g, ink, s * 1.32, 0.04, 0, 3.7, 0.11, 1.04).rotation.y = -s * 0.54;
    box(g, mint, s * 1.32, 0.12, 0, 3.28, 0.1, 0.68).rotation.y = -s * 0.54;
  }
  return g;
}

export function buildPlayground(scene, route, pals, crowned) {
  const root = group(scene);
  root.name = "Block Party";
  const geometries = new Map();
  const material = new T.MeshBasicMaterial({ vertexColors: true });
  const anchor = (d, lane, y, align = false) => settle(group(root), d, lane, y, align);
  function settle(pivot, d, lane, y, align = false) {
    const { pos, yaw, grade, cross } = route.frame(d, lane);
    pivot.position.set(pos.x, pos.y + y, pos.z);
    pivot.rotation.set(align ? Math.atan(grade) : 0, yaw + Math.PI,
      align ? Math.atan(cross) : 0, "YXZ");
    return pivot;
  }
  function piece(parent, key, make, shade) {
    if (!geometries.has(key)) geometries.set(key, batch(make(), shade));
    const part = new T.Mesh(geometries.get(key), material);
    parent.add(part);
    return part;
  }
  const bunny = route.stations.map(s => s.type + 1).join("") === "131313";
  const { draw: drawPals, greet, glove, dispose: disposePals } = buildPals(root, pals, bunny, { anchor, settle, piece }, crowned);
  const star = parent => piece(parent, "star", () => stationModel(3));
  const renderers = route.stations.map(s => {
    if (s.type === RAMP) {
      const rows = Array.from({ length: 4 }, (_, i) => {
        const z = 0.75 + i * 1.5;
        const base = anchor(s.d + z, 0, 0.16 * z, true);
        const tile = piece(base, "ramp" + i, () => rampRow(i));
        tile.rotation.x = Math.atan(0.16);
        return { base, tile };
      });
      const hoop = anchor(s.end, 0, 4.6);
      piece(hoop, "marquee", marquee).scale.set(1.68, 0.91, 1);
      const prize = star(hoop);
      prize.scale.setScalar(1.72);
      return (r, time, ahead, gap) => {
        hoop.visible = ahead && gap >= -19;
        if (hoop.visible) {
          prize.visible = !hasStar(r, s);
          prize.position.y = Math.sin(time * 4) * 0.22;
          prize.rotation.y = Math.sin(time * 2.7) * 0.41;
          prize.rotation.z = Math.sin(time * 2) * 0.095;
        }
        for (let i = 0; i < rows.length; i++) {
          const { base, tile } = rows[i];
          base.visible = ahead && gap > -13;
          if (!base.visible) continue;
          const build = 1 - smoothstep(gap + i * 5, 68, 123);
          tile.position.y = -2.1 * (1 - build) + 0.21 * Math.sin(build * Math.PI);
          tile.scale.x = 0.42 + 0.58 * build;
        }
      };
    }
    if (s.type === POP) {
      const targets = colors.map((_, i) => {
        const base = anchor(s.d, balloonLane(i), 4.5);
        const shell = piece(base, "balloon" + i, () => balloon(i));
        const em = star(shell);
        em.position.z = 1.5;
        em.scale.setScalar(0.93);
        return { base, shell };
      });
      return (r, time, ahead, gap) => {
        targets.forEach(({base, shell}, i) => {
          // A balloon that P1 popped is still waiting in P2's viewport.
          base.visible = ahead && gap > -0.3 && !(hasStar(r, s) && r.starSlot === i);
          if (!base.visible) return;
          shell.position.y = Math.sin(3 * time + i * 1.7) * 0.12;
          shell.rotation.z = Math.cos(2.2 * time + i * 0.74) * 0.10;
          shell.rotation.y = Math.cos(1.7 * time + i) * 0.15;
        });
      };
    }
    const lanes = [-4.2, 4.2].map((x, i) => {
      const base = anchor(s.d, x, 0);
      piece(base, "gate" + i, () => gate(i));
      const prize = star(base);
      prize.position.set(0, 6.91, 1.36);
      prize.scale.setScalar(1.35);
      const arrows = Array.from({ length: 3 }, (_, k) => {
        const tile = anchor(s.d - 1.7 - k * 2.6, x, 0.04, true);
        piece(tile, "arrow", floorArrow);
        return tile;
      });
      return { base, prize, arrows };
    });
    return (r, time, ahead, gap) => {
      lanes.forEach(({ base, prize, arrows }, i) => {
        base.visible = ahead && gap > -1;
        prize.rotation.z = 0.12 * Math.sin(time * 4 + i);
        arrows.forEach((arrow, j) => {
          arrow.visible = ahead && gap > -4;
          arrow.scale.x = 1 + 0.16 * Math.cos(time * 10 + j * 1.6);
        });
      });
    };
  });

  // A quick trail of gold and mint pieces sweeps away from the kart.
  // Use one set of particles, re-positioned before each camera draws.
  const spark = new T.OctahedronGeometry(1);
  const confetti = new T.InstancedMesh(spark, material, 36);
  confetti.frustumCulled = false;
  root.add(confetti);
  const dummy = new T.Object3D();
  for (let i = 0; i < confetti.count; i++)
    confetti.setColorAt(i, new T.Color([gold, mint, paper, pink, gold, blue][i % 6]));
  const color = new Float32Array(spark.attributes.position.count * 3).fill(1);
  spark.setAttribute("color", new T.BufferAttribute(color, 3));
  function draw(r, time, rear) {
    drawPals(r, time, rear);
    route.stations.forEach((s, i) => {
      const gap = s.d - r.d;
      // Hide gates once the player passes. Otherwise they can clip the
      // camera and fill a small panel while the kart is already clear.
      const ahead = !r.cut && (rear ? gap <= 0 && gap > -155 : gap > -24 && gap < 164);
      renderers[i](r, time, ahead, rear ? -gap : gap);
    });
    const u = (time - Math.max(r.starAt, r.fiveAt)) / 0.82;
    confetti.visible = u >= 0 && u < 1;
    if (!confetti.visible) return;
    if (r.fiveAt > r.starAt && glove(r)) confetti.position.copy(glove(r));
    else {
      confetti.position.copy(r.base.position);
      confetti.position.y += r.height + 1.1;
    }
    for (let i = 0; i < confetti.count; i++) {
      const t = i * 2.4;
      const radius = 1.35 + 5.8 * u * (0.59 + (i % 9) / 16);
      dummy.position.set(
        Math.cos(t) * radius,
        u * (5.5 + i % 8) - 10 * u * u + (i % 5) * 0.3,
        Math.sin(t) * radius,
      );
      dummy.rotation.set(u * 7 + t, t, 0.55 * t + 9 * u);
      dummy.scale.set(0.13, i % 3 ? 0.20 : 0.39, 0.1).multiplyScalar(1 - u);
      dummy.updateMatrix();
      confetti.setMatrixAt(i, dummy.matrix);
    }
    confetti.instanceMatrix.needsUpdate = true;
  }
  function dispose() {
    root.removeFromParent();
    disposePals();
    for (const geometry of geometries.values()) geometry.dispose();
    confetti.dispose();
    spark.dispose();
    material.dispose();
  }
  function parade(r, time) {
    if (confetti.visible) confetti.visible = false;
    for (const render of renderers) render(r, time, false, 0);
    drawPals(r, time, false, true);
  }
  return { draw, greet, parade, dispose };
}
