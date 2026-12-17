// Riverwalk. The approach to the sculpture is a profile view, looking along
// the local +Z axis of the track. All measurements below are in metres.
import * as T from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";
import { beam, loft } from "./landmark-parts.js";
import { group, cyl, luminous } from "./scenery-parts.js";

// Collect the cut, folded and curved plates into one draw. Leave actual holes
// between the feather tips and around the flowing fringe, even at a distance.
function sculpture(parent) {
  const steel = [];
  const dark = 0x3d2225, rust = 0x71372a, copper = 0x95503a, umber = 0x532928;
  function plate(shape, tint, depth, z = 0, bevel = 0.016) {
    const g = new T.ExtrudeGeometry(shape, {
      depth, bevelSize: bevel, bevelThickness: bevel,
      bevelEnabled: bevel > 0, bevelSegments: 1, curveSegments: bevel ? 10 : 4,
    });
    g.translate(0, 0, z - depth * 0.5);
    const positions = g.attributes.position;
    const paint = new T.Color(tint);
    const colors = new T.BufferAttribute(new Float32Array(positions.count * 3), 3);
    for (let i = 0; i < positions.count; i++) {
      // A warmer edge on the bevels catches the late sunlight.
      const t = Math.abs(g.attributes.normal.getZ(i));
      const glow = 1 + 0.54 * Math.sin(Math.PI * t);
      colors.setXYZ(i, glow * paint.r, glow * paint.g, glow * paint.b);
    }
    g.setAttribute("color", colors);
    steel.push(g);
    return g;
  }

  // A single weight-bearing curve flares out at the feet. The narrower sheet
  // inset on either side leaves a raised seam up the length of the figure.
  const leg = new T.Shape();
  leg.moveTo(-1.93, 0);
  leg.bezierCurveTo(0.02, 0.75, -0.36, 3.01, -1.45, 5.95);
  leg.lineTo(0.02, 6.13);
  leg.bezierCurveTo(0.87, 4.54, 0.79, 2.13, 0.56, 0);
  leg.lineTo(-1.93, 0);
  plate(leg, dark, 1.11);
  for (const side of [-1, 1]) {
    const fold = new T.Shape();
    fold.moveTo(-1.75, 0.01);
    fold.bezierCurveTo(0.24, 0.98, -0.26, 3.21, -1.24, 5.97);
    fold.lineTo(-0.28, 5.83);
    fold.bezierCurveTo(0.55, 3.61, 0.37, 1.86, 0.27, 0.01);
    plate(fold, umber, 0.033, side * 0.59);
  }
  const shirt = new T.Shape();
  shirt.moveTo(-1.68, 5.24);
  shirt.bezierCurveTo(-1.76, 7.22, -0.84, 8.28, -0.83, 8.98);
  shirt.quadraticCurveTo(-0.85, 9.62, -1.41, 10.13);
  shirt.lineTo(-0.59, 10.73);
  shirt.lineTo(1.21, 10.39);
  shirt.bezierCurveTo(-0.09, 9.3, -0.31, 7.5, 0.89, 5.17);
  for (let j = 1; j < 17; j++) {
    const t = j / 17;
    shirt.lineTo(0.89 - 2.57 * t, 5.21 + (j % 2) * 0.29 + 0.23 * Math.sin(Math.PI * t));
  }
  plate(shirt, rust, 1.56);
  const neck = new T.Shape();
  neck.moveTo(-0.7, 10.42);
  neck.lineTo(0.08, 10.82);
  neck.lineTo(-0.03, 11.04);
  neck.lineTo(0.35, 11.26);
  neck.lineTo(0.28, 11.38);
  neck.lineTo(0.59, 11.41);
  neck.lineTo(0.56, 11.47);
  neck.quadraticCurveTo(1.14, 11.84, 1.45, 11.85);
  neck.quadraticCurveTo(2.02, 11.59, 1.37, 10.56);
  neck.lineTo(0.78, 10.09);
  plate(neck, umber, 0.93, 0, 0.026);

  const arm = new T.Shape();
  arm.moveTo(-0.24, 9.73);
  arm.quadraticCurveTo(-0.81, 9.46, -1.95, 11.09);
  arm.quadraticCurveTo(-2.11, 11.28, -1.85, 11.55);
  arm.lineTo(-1.14, 12.32);
  arm.lineTo(-1.77, 12.69);
  arm.lineTo(-1.19, 13.24);
  arm.quadraticCurveTo(-1.45, 12.62, -0.73, 12.45);
  arm.quadraticCurveTo(-0.79, 12.27, -1.39, 11.39);
  arm.lineTo(0.08, 10.58);
  for (const side of [-1, 1]) {
    plate(arm, rust, 0.42, side * 0.64);
    const shoulder = new T.Shape();
    shoulder.moveTo(0.66, 10.32);
    shoulder.lineTo(-1.37, 11.37);
    shoulder.lineTo(-1.69, 11.17);
    shoulder.quadraticCurveTo(-0.93, 10.29, -0.73, 9.63);
    plate(shoulder, umber, 0.04, side * 0.87);
  }

  // The fan runs back from the upturned head. Each vane has a scalloped
  // outer cap connected only by the central quill, making a thin arc of sky.
  const count = 12, step = Math.PI / count;
  for (let j = 0; j < count; j++) {
    const theta = (j + 0.5) * step - Math.PI / 2 - 0.09;
    function feather(r, offset) {
      const a = theta + offset * step;
      return [1.22 + 1.98 * r * Math.cos(a), 10.68 + 2.48 * r * Math.sin(a)];
    }
    const leaf = new T.Shape();
    leaf.moveTo(...feather(0.28, -0.5));
    leaf.lineTo(...feather(0.78, -0.5));
    leaf.lineTo(...feather(0.78, 0.5));
    leaf.lineTo(...feather(0.28, 0.5));
    const cap = new T.Shape();
    cap.moveTo(...feather(0.84, -0.49));
    cap.quadraticCurveTo(...feather(0.94, -0.44), ...feather(1, 0));
    cap.quadraticCurveTo(...feather(0.94, 0.44), ...feather(0.84, 0.49));
    const quill = new T.Shape();
    quill.moveTo(...feather(0.32, -0.065));
    quill.lineTo(...feather(1.08, -0.012));
    quill.lineTo(...feather(1.08, 0.012));
    quill.lineTo(...feather(0.32, 0.065));
    for (const g of [
      plate(leaf, j % 2 ? umber : rust, 0.13, 0, 0),
      plate(cap, j % 2 ? rust : copper, 0.13, 0, 0),
      plate(quill, dark, 0.17, 0, 0),
    ]) {
      // The fan curls away from the cheek as it broadens.
      const p = g.attributes.position;
      for (let i = 0; i < p.count; i++) {
        const x = p.getX(i) - 1.22, y = p.getY(i) - 10.68;
        p.setZ(i, p.getZ(i) - 0.11 * x * x + 0.065 * y * y);
      }
      g.computeVertexNormals();
    }
  }
  // Ribbons along the leggings, shirt front and sleeves. Curve the rods in
  // groups to suggest the wind instead of giving them a sawtooth profile.
  function fringe(n, point) {
    for (let i = 0; i < n; i++) {
      const [x, y, dx, dy, z] = point(i / n);
      const tip = new T.Shape();
      tip.moveTo(x, y);
      tip.quadraticCurveTo(x + dx * 0.66, y + dy * 0.23, x + dx, y + dy);
      tip.lineTo(x + dx, y + dy + 0.032);
      tip.quadraticCurveTo(x + dx * 0.66, y + dy * 0.23 + 0.043, x, y + 0.049);
      plate(tip, i % 3 ? umber : rust, 0.048, z, 0);
    }
  }
  for (const s of [-1, 1]) {
    fringe(48, t => [
      0.32 + 0.35 * Math.sin(t * 3.82), 0.15 + 5.39 * t,
      0.52 + 0.25 * Math.sin(t * 15), -0.49 + 0.23 * Math.sin(t * 27), s * 0.48,
    ]);
    fringe(19, t => [
      -0.67 - (t - 0.47) ** 2 * 1.48, 7.95 + t * 1.97,
      -0.59 + 0.21 * Math.cos(7 * t), -0.56 - 0.12 * Math.sin(t * 12), s * 0.66,
    ]);
    fringe(21, t => [
      -1.87 + t * 1.28, 11.3 - t * 1.77,
      -0.78 + 0.14 * Math.sin(t * 21), 0.23 - t * 1.02, s * 0.76,
    ]);
  }
  const mesh = new T.Mesh(mergeGeometries(steel), new T.MeshStandardMaterial({
    vertexColors: true, roughness: 0.69, metalness: 0.28,
  }));
  mesh.name = "Keeper of the Plains";
  parent.add(mesh);
}

function promontory(base) {
  // A solid tapered core under the crag. Individual chipped ledges are
  // decorative, so the collision exporter only sees the trunk.
  cyl(base, 0x746056, 0, 4.28, 0, 5.01, 9.46, "y", 3.6);
  const colors = [0x917262, 0xc6a58a, 0xbb8d66, 0xd5b596, 0xa3816a];
  const rock = new T.DodecahedronGeometry(1, 1);
  const p = rock.attributes.position;
  for (let i = 0; i < p.count; i++) {
    const x = p.getX(i), y = p.getY(i), z = p.getZ(i);
    const chip = 1 + 0.09 * Math.sin(12 * x + 13 * y - 11 * z);
    p.setXYZ(i, chip * x, Math.min(0.72, chip * y), z * chip);
  }
  rock.computeVertexNormals();
  const stones = new T.InstancedMesh(rock, new T.MeshLambertMaterial(), 85);
  const m = new T.Object3D();
  for (let i = 0; i < stones.count; i++) {
    const tier = Math.floor(i / 17), phase = i * 2 * Math.PI / 17 + 0.56 * tier;
    const size = 1 - 0.085 * tier;
    const r = (6.7 - tier) + 0.47 * Math.cos(17 * i);
    m.position.set(r * Math.sin(phase), 0.36 + tier * 1.86, r * Math.cos(phase));
    m.scale.set(2.31 * size, tier === 4 ? 1.56 : 2.08 + Math.sin(5 * i) * 0.41, 1.91);
    m.rotation.set(tier === 4 ? 0.07 : 0.36, phase, Math.sin(i) * 0.13, "YXZ");
    m.updateMatrix();
    stones.setMatrixAt(i, m.matrix);
    stones.setColorAt(i, new T.Color(colors[(i * 3 + tier) % colors.length]));
  }
  base.add(stones);
  // Crown the cliff with a narrow shelf under the steel.
  cyl(base, 0xcfa583, 0, 8.87, 0, 3.15, 0.55, "y", 2.87);
}

function fireRing(base) {
  cyl(base, 0x5e5756, 0, -0.12, 0, 10.8, 0.78);
  const pool = cyl(base, 0x5bbed5, 0, 0.29, 0, 10.48, 0.13);
  pool.userData.surface = "water";
  const fire = loft([
    [0, 0, 0, 0.96, 0.96, 0xffe752], [0.17, 0, 0, 1, 1, 0xffffac],
    [0.41, 0.19, 0, 0.64, 0.51, 0xffb318], [0.58, 0.02, 0.08, 0.42, 0.28, 0xff7f11],
    [0.78, 0.1, 0, 0.22, 0.19, 0xff5719], [1, 0.67, 0, 0.01, 0.01, 0xff390d],
  ], 12);
  const glow = new T.MeshBasicMaterial({ vertexColors: true });
  for (let i = -2; i <= 2; i++) {
    const phi = i * 0.64;
    const pit = group(base, 9.28 * Math.sin(phi), 0.3, 9.28 * Math.cos(phi));
    pit.rotation.y = phi;
    cyl(pit, 0x352629, 0, 0.66, 0, 0.38, 1.32);
    cyl(pit, 0x8c422d, 0, 1.56, 0, 0.51, 0.83, "y", 1.32);
    cyl(pit, 0x36262b, 0, 1.96, 0, 1.42, 0.21);
    luminous(cyl(pit, 0xff8c30, 0, 2.08, 0, 1.28, 0.1));
    const flames = new T.InstancedMesh(fire, glow, 9);
    const m = new T.Object3D();
    for (let j = 0; j < flames.count; j++) {
      const angle = j * Math.PI / 4;
      const h = j ? 1.51 + 0.72 * Math.cos(i * 11 + j * 5) : 3.2 + Math.cos(i * 3);
      const r = j ? 0.73 : 0;
      m.position.set(r * Math.sin(angle), 2.07, r * Math.cos(angle));
      m.rotation.set(0.16 * Math.cos(angle), 0, -0.19 - 0.19 * Math.sin(angle));
      m.scale.set(j ? 0.48 : 0.69, h, j ? 0.48 : 0.69);
      m.updateMatrix();
      flames.setMatrixAt(j, m.matrix);
    }
    pit.add(flames);
  }
}

export function keeper(a) {
  const base = group(a);
  base.rotation.y = Math.PI - 0.42;
  promontory(base);
  fireRing(base);
  sculpture(group(base, 0, 9.14, 0));
}

// A bow-shaped cable-stayed crossing. Use the actual kerb frames, including
// the wider desktop shoulder and the banked descent on the far side.
export function keeperBridge(world, route, d) {
  const stone = 0xe8ded4, steel = 0x314a6a, gold = 0xffce71;
  const tower = route.frame(d).pos;
  const crown = tower.clone().add(new T.Vector3(0, 31.6, 0));
  function join(a, b, width, color) {
    return beam(world, color, a.x, a.y, a.z, b.x, b.y, b.z, width);
  }
  for (const s of [-1, 1]) {
    const shoulder = s * 8.24;
    const foot = route.frame(d, shoulder).pos;
    const edge = (t) => foot.clone().lerp(crown, t * t).setY(foot.y + (crown.y - foot.y) * t);
    cyl(world, steel, foot.x, foot.y + 1.28, foot.z, 1.14, 2.96, "y", 0.94);
    for (let i = 0; i < 18; i++) {
      const l = i / 18, r = (i + 1) / 18;
      join(edge(l), edge(r), 1.6 - l * 0.98, stone);
      const strip = t => edge(t).addScaledVector(route.frame(d).f, -0.81 + t * 0.49);
      luminous(join(strip(l), strip(r), 0.12, gold));
    }
    for (const dir of [-1, 1]) {
      let previous = route.frame(d, shoulder).pos;
      for (let i = 1; i <= 8; i++) {
        const next = route.frame(d + dir * 4.9 * i, shoulder).pos;
        const top = edge(0.64 + i * 0.028);
        const anchor = next.clone().add(new T.Vector3(0, 1.14, 0));
        join(top, anchor, 0.091, steel);
        join(next, anchor, 0.21, steel);
        for (const h of [0.26, 1.05]) {
          const shift = new T.Vector3(0, h, 0);
          join(previous.clone().add(shift), next.clone().add(shift), h < 1 ? 0.53 : 0.23, steel);
        }
        luminous(cyl(world, gold, anchor.x, anchor.y, anchor.z, 0.26, 0.44));
        previous = next;
      }
    }
  }
}
