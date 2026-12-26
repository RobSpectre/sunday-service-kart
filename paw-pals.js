import * as T from "three";
import toys from "./UnityClient/Assets/Resources/PawPals.json" with { type: "json" };
import { group, part, box } from "./model-parts.js";
import { pawRadius } from "./high-five.js";
import { aimPalm, armTurns, bodySize, bodyTurn, driverFive, encore, hitStop, palm, palPose, palSize, podium } from "./pal-moves.js";

// Eight pieces for each pal, then the shared toys.
export const pieces = 8;
export const shared = { duck: 24, ears: 25, crown: 26, print: 27, lit: 28, burst: 29, rays: 30, confetti: 31 };
const { smoothstep, lerp } = T.MathUtils;
const up = new T.Vector3(0, 1, 0), wide = new T.Vector3(1.65, 1.65, 1.8);

// A tapered capsule, so an arm runs into its shoulder and its paw.
function limb(x1, y1, z1, r1, x2, y2, z2, r2) {
  const a = new T.Vector3(x1, y1, z1), axis = new T.Vector3(x2, y2, z2).sub(a), length = axis.length();
  const profile = [];
  for (let i = 0; i <= 4; i++) {
    const t = i * Math.PI / 8;
    profile.push(new T.Vector2(r1 * Math.sin(t), -r1 * Math.cos(t)));
  }
  for (let i = 0; i <= 4; i++) {
    const t = i * Math.PI / 8;
    profile.push(new T.Vector2(r2 * Math.cos(t), length + r2 * Math.sin(t)));
  }
  return new T.LatheGeometry(profile, 12)
    .applyQuaternion(new T.Quaternion().setFromUnitVectors(up, axis.normalize()))
    .translate(a.x, a.y, a.z);
}

// A flat badge or pennant, drawn as a fan around its middle.
function cutout([z, depth, ...outline]) {
  const n = outline.length / 2, position = [];
  let cx = 0, cy = 0;
  for (let i = 0; i < n; i++) { cx += outline[2*i] / n; cy += outline[2*i+1] / n; }
  for (let i = 0; i < n; i++) {
    const j = (i + 1) % n, [x, y, u, v] = [outline[2*i], outline[2*i+1], outline[2*j], outline[2*j+1]];
    const f = z + depth / 2, b = z - depth / 2;
    position.push(cx, cy, f, u, v, f, x, y, f, cx, cy, b, x, y, b, u, v, b,
      x, y, f, u, v, f, u, v, b, x, y, f, u, v, b, x, y, b);
  }
  const g = new T.BufferGeometry();
  g.setAttribute("position", new T.Float32BufferAttribute(position, 3));
  g.computeVertexNormals();
  return g;
}

// The desktop toy builder reads this same palette. An oval is a centre,
// three radii and a tilt in degrees; a limb is two centres with a radius
// each; a block is a centre, a size and its bevel.
export function toyModel(index) {
  const root = group();
  const figure = toys.figures[index];
  root.name = figure.name;
  const each = (list = [], n, draw) => {
    for (let i = 0; i < list.length; i += n) draw(...list.slice(i, i + n));
  };
  for (const { color, ovals, limbs, blocks, poly } of figure.parts) {
    const tint = parseInt(color, 16);
    each(ovals, 7, (x, y, z, w, h, d, tilt) => {
      const big = w >= .33;
      const shape = part(root, tint, new T.SphereGeometry(1, big ? 28 : 12, big ? 20 : 8), x, y, z);
      shape.scale.set(w, h, d);
      shape.rotation.z = T.MathUtils.degToRad(tilt);
    });
    each(limbs, 8, (...ends) => part(root, tint, limb(...ends), 0, 0, 0));
    each(blocks, 7, (x, y, z, w, h, d, bevel) => box(root, tint, x, y, z, w, h, d, bevel));
    if (poly) part(root, tint, cutout(poly), 0, 0, 0);
  }
  return root;
}

// Hats were modelled for the duck. Seat them on a pal's larger head.
const hat = { y: .02, size: .82 };
const at = index => toys.figures[index].at ?? [0, 0, 0];
const steps = 9;

function softShadow() {
  const geometry = new T.CircleGeometry(1, 20).rotateX(-Math.PI / 2);
  const alpha = new Float32Array(geometry.attributes.position.count * 4);
  alpha[3] = 1;
  geometry.setAttribute("color", new T.BufferAttribute(alpha, 4));
  return new T.Mesh(geometry, new T.MeshBasicMaterial({
    vertexColors: true, transparent: true, depthWrite: false, opacity: .62,
  }));
}

export function buildPals(root, pals, bunny, { anchor, settle, piece }, crowned) {
  const toy = (parent, id) => {
    const mesh = piece(parent, "toy" + id, () => toyModel(id), .27);
    mesh.userData.toy = id;
    return mesh;
  };
  const joint = (parent, id) => {
    const node = toy(parent, id);
    node.position.set(...at(id));
    return node;
  };
  const shade = softShadow();
  const drop = (parent, x, z) => {
    const patch = shade.clone();
    parent.add(patch);
    patch.position.y = .07;
    patch.scale.set(x, 1, z);
    return patch;
  };

  // Where each driver's raised glove is, for the palm that meets it.
  const gloves = new Map();
  const target = new T.Vector3(), offset = new T.Vector3(), flat = new T.Vector3();
  const turn = new T.Quaternion(), middle = new T.Vector3();

  const visitors = pals.map(p => {
    const sign = Math.sign(p.x), kit = p.friend * pieces, move = toys.moves[p.friend];
    const lane = p.stand ?? p.x + 3.3 * sign, ledge = p.ledge ?? 0;
    const stand = anchor(p.d, lane, 0, true);
    const crate = toy(stand, kit + 6);
    crate.scale.set(sign * palSize, palSize, palSize);
    drop(crate, 1.25, 1.2).position.y = .05;
    const pennant = joint(crate, kit + 7);

    // The pal can leave the stand, so its anchor follows the road again.
    const place = anchor(p.d, lane, 0);
    place.scale.x = sign;
    const shadow = drop(place, 1.25, 1.05);
    const body = toy(place, kit);
    const head = joint(body, kit + 1);
    if (bunny || crowned) {
      const top = toy(head, bunny ? shared.ears : shared.crown);
      top.position.y = hat.y;
      top.scale.setScalar(hat.size);
    }
    const arms = [true, false].map(inner => {
      const arm = joint(body, kit + 2), fore = joint(arm, kit + 3);
      if (!inner) { arm.position.x *= -1; arm.scale.x = -1; }
      return { inner, arm, fore };
    });
    const legs = [1, -1].map(side => {
      const leg = joint(body, kit + 4);
      leg.position.x *= side;
      return leg;
    });
    const tail = joint(body, kit + 5);
    const burst = toy(place, shared.burst), rays = toy(place, shared.rays);
    const paws = Array.from({ length: 6 }, () => toy(place, shared.confetti));

    // Paw prints lead from the middle of the road to the pal's lane.
    const trail = Array.from({ length: steps }, (_, i) => {
      const gap = 5 + (steps - 1 - i) * 6.4, u = i / (steps - 1);
      const x = p.x * (.16 + .84 * smoothstep(u, 0, .85)) + (i % 2 ? .62 : -.62);
      const base = anchor(p.d - gap, x, .06, true);
      const dim = toy(base, shared.print), lit = toy(base, shared.lit);
      lit.position.y = .02;
      return { base, dim, lit, gap };
    });

    return (r, time, rear, parade) => {
      // Follow the kart as it is drawn, between two ticks of the race.
      const d = r.shown?.d ?? r.d, x = r.shown?.x ?? r.x;
      const gap = p.d - d, met = r.palIndex === p.index + 1 ? time - r.fiveAt : -1;
      const hit = met >= 0 && met < (rear ? 9 : encore + hitStop) ? met : -1;
      const cheer = hit >= 0 && !rear;
      const near = rear ? gap <= 0 && gap > -110 : gap < 160 && gap > -5;
      stand.visible = !parade && !r.cut && near;
      place.visible = !parade && !r.cut && (near || cheer);
      for (const { base, dim, lit, gap: before } of trail) {
        const left = gap - before;
        base.visible = !parade && !r.cut && !rear && r.palIndex <= p.index && left > -7 && left < 118;
        if (!base.visible) continue;
        // Each print lights as the kart nears. Until then a glint runs ahead.
        const wave = 1 - Math.abs(((time * 1.15 + before / 58) % 1) - .5) * 5;
        const lift = Math.max(smoothstep(-left, -17, -9), wave);
        const grow = smoothstep(-left, -118, -98) * smoothstep(left, -7, -2);
        lit.visible = lift > 0;
        dim.visible = lift < .55;
        dim.scale.set(.84 * grow, 1, 1.5 * grow);
        const pop = grow * (.7 + .22 * Math.min(1, lift));
        lit.scale.set(pop, 1, 1.7 * pop);
      }
      if (!place.visible) return;

      // Step aside for a kart on the shoulder, as the dogs do.
      const close = Math.abs(x - p.x) <= pawRadius + .4 && r.height <= 4;
      const room = Math.max(0, Math.abs(x) + 2.25 - Math.abs(lane)) * (x * sign > 0 ? 1 : 0) *
        smoothstep(-Math.abs(gap), -26, -8);
      crate.position.x = sign * room;
      pennant.rotation.y = .3 * Math.sin(time * 5.3 + p.index) - .25;

      const { pose, reach, air } = palPose(move, p.index, { time, gap, speed: r.v, hit, close, rear });
      const outside = sign * (cheer ? Math.max(ledge ? 8.35 : 6.9, Math.abs(x) + (ledge ? 0 : 2.7)) : Math.abs(lane) + room);
      settle(place, cheer ? d + pose[0] : p.d, lerp(lane, outside, cheer ? smoothstep(hit, .1, .4) : 1), 0);
      place.scale.set(sign, 1, 1);
      place.updateWorldMatrix(true, false);
      bodyTurn(pose, turn);
      body.quaternion.copy(turn);
      bodySize(pose, body.scale);
      flat.set(-pose[1], podium + pose[2], 0);
      if (cheer) flat.y = pose[2] + lerp(podium, ledge, smoothstep(hit, .3, .7));
      // Turn about the middle of the body in the air, and the feet on the stand.
      middle.set(0, 1.15 * palSize * air, 0);
      flat.add(middle).sub(middle.applyQuaternion(turn));
      const meet = gloves.get(r);
      if (reach > 0 && meet) {
        place.worldToLocal(target.copy(meet));
        if (!cheer) target.z = Math.min(0, target.z);
        aimPalm(pose, at(kit + 2), target.y, reach);
        palm(pose, at(kit + 2), offset);
        flat.lerp(offset.subVectors(target, offset), reach);
      }
      body.position.copy(flat);
      // On the stand, then on the road once the pal takes off.
      const high = Math.max(0, flat.y - podium);
      shadow.visible = cheer && hit > .07;
      shadow.position.set(flat.x, .07 + ledge, flat.z);
      shadow.scale.set(1, 1, .85).multiplyScalar(1.25 - .14 * Math.min(4, high));

      head.rotation.set(pose[8] * Math.PI / 180, pose[7] * Math.PI / 180, pose[9] * Math.PI / 180, "YXZ");
      for (const { inner, arm, fore } of arms) {
        armTurns(pose, inner, arm.quaternion, fore.quaternion);
        // The outer arm is a mirrored copy of the inner one.
        if (!inner) fore.quaternion.z *= -1;
      }
      for (const [i, leg] of legs.entries()) {
        const kick = pose[16] * Math.PI / 180;
        leg.rotation.set(kick * (i ? .5 : -.7), 0, (i ? 1 : -1) * -kick * .45);
      }
      tail.rotation.set(0, .5 * Math.sin(time * (gap < 60 ? 17 : 8)), 0);

      const pop = hit >= 0 && !rear ? hit / .3 : 1;
      burst.visible = rays.visible = pop < 1 && !!meet;
      if (burst.visible) {
        place.worldToLocal(target.copy(meet));
        const size = pop < .2 ? .55 + 2.6 * pop : 1.07 - .3 * (pop - .2);
        burst.position.copy(target);
        burst.position.z += .5;
        burst.rotation.z = p.friend + pop * .5;
        burst.scale.setScalar(size * (1 - smoothstep(pop, .55, 1)));
        rays.position.copy(burst.position);
        rays.rotation.z = -p.friend - pop * .3;
        rays.scale.setScalar(.7 + 1.5 * pop);
        rays.scale.multiplyScalar(1 - smoothstep(pop, .7, 1) * .9);
      }
      const drift = hit >= 0 && !rear ? (hit - hitStop) / .8 : 1;
      for (const [i, print] of paws.entries()) {
        print.visible = drift >= 0 && drift < 1 && !!meet;
        if (!print.visible) continue;
        const a = i * 1.05 + .5 + p.friend, out = 2.9 * (1 - (1 - drift) ** 2);
        place.worldToLocal(print.position.copy(meet));
        print.position.x += Math.cos(a) * out;
        print.position.y += Math.sin(a) * out * .8 + 1.2 * drift - 2.4 * drift * drift;
        print.position.z += .7 + drift;
        print.rotation.set(.4 * Math.sin(a), 2.6 * drift * (i % 2 ? 1 : -1), a - 1.57 + drift);
        print.scale.setScalar(.72 * smoothstep(drift, 0, .12) * (1 - smoothstep(drift, .6, 1)));
      }
    };
  });

  // A perfect lap brings a little flock into the finish parade. Before
  // the flag they fly in formation with just the seat that earned them.
  const ducks = Array.from({length: 3}, () => toy(root, shared.duck));
  const hats = ducks.map(duck => toy(duck, shared.crown));
  function draw(r, time, rear, parade = false) {
    for (const visit of visitors) visit(r, time, rear, parade);
    const active = r && r.highFives === 3 && (!rear || parade);
    for (let i = 0; i < ducks.length; i++) {
      const duck = ducks[i];
      duck.visible = !!active;
      if (!active) continue;
      hats[i].visible = r.stars === 6;
      const phase = 5.8 * time - i * .94;
      const u = smoothstep(time - r.fiveAt - i * .13, 0, .45);
      const angle = parade ? time * 2 + i * 2.094 : .64 + i * .94;
      duck.position.set(Math.sin(angle) * 2.64, 1.18 + .28 * Math.sin(phase),
        Math.cos(angle) * 2.16);
      duck.position.applyQuaternion(r.base.quaternion).add(r.base.position);
      duck.position.y += r.height;
      duck.rotation.set(0, r.base.rotation.y + (parade ? 0 : Math.PI) + .26 * Math.sin(phase),
        .23 * Math.cos(phase), "YXZ");
      duck.scale.setScalar(.43 * (parade ? 1 : u));
    }
  }

  // Runs once per racer after the driver has been posed, before any view.
  function greet(r, time) {
    const { side, reach, out, up } = driverFive(r, time);
    for (const a of r.arms) a.scale.x = a.scale.y = 1;
    if (!reach || r.ejection || r.onFoot && r.marker) return;
    const arm = r.arms.find(a => a.position.x * side < 0);
    if (!arm) return;
    const s = Math.sign(arm.position.x), rad = Math.PI / 180;
    arm.quaternion.slerp(turn.setFromEuler(new T.Euler(-up * rad, s * out * rad, 0, "YXZ")), reach);
    // A cartoon reach, so dark sleeves clear the helmet from behind.
    arm.scale.lerp(wide, reach);
    arm.updateWorldMatrix(true, false);
    if (!gloves.has(r)) gloves.set(r, new T.Vector3());
    gloves.get(r).set(0, .05, .84).applyMatrix4(arm.matrixWorld);
  }
  function dispose() {
    shade.geometry.dispose();
    shade.material.dispose();
  }
  return { draw, greet, glove: r => gloves.get(r), dispose };
}
