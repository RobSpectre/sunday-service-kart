import * as T from "three";
import { alignKart } from "./dynamics.js";
import { crateEffects } from "./crate-effects.js";
import { itemModels } from "./item-models.js";
import { MALLET, BALLOON, BARREL, PAD, STORM } from "./pickups.js";

const tau = Math.PI * 2;
const { clamp } = T.MathUtils;
const ivory = 0xfffbe9,
  amber = 0xffb21a,
  aqua = 0x66faff;
const colors = [
  0xffdb36, 0xa9582b, 0xf0a139, 0xff972c, 0xfff7ce, 0xffdc24, 0xffbd32,
  0xffec48, 0x82eaff, 0xff4313, 0x4bdeff, 0x7cf848, 0xff7613,
  0xff404b, 0xff3697, 0x26cffe, 0x83fa41, 0xadabff,
];
const accents = [
  amber,
  0x54201c,
  0x9dc633,
  0xff4646,
  0xf8493e,
  0x4dffaf,
  ivory,
  0x74ed37,
  0x9472ff,
  0xffcf21,
  0xff503e,
  0xff508e,
  0xffef8b,
  aqua, 0xfffc93, amber, aqua, 0xffdf20,
];
const sides = [-1, 1];
const rear = (type) => type === 11 || type === 12;
function bounce(type, age) {
  const phase = (age * (type === 11 ? 3.41 : 1.97)) % 1;
  return 4 * phase * (1 - phase);
}

function flap(body, time) {
  for (const wing of body.children) {
    wing.rotation.z = wing.userData.side * (0.92 + 0.95 * Math.sin(time * 28));
    wing.rotation.x = -0.22 + 0.29 * Math.cos(time * 28);
  }
}

// Sample each launched item at physics ticks. Even fast-moving cobs leave
// a short wake that follows the actual launch arc, banking and homing path.
function trace(body, age) {
  const points = (body.userData.trail ??= []);
  if (body.userData.age === age) return;
  body.userData.age = age;
  const p = points.length === 7 ? points.pop() : new T.Vector3();
  points.unshift(p.copy(body.position));
}

export function moveProp(obj, time, route) {
  const { model, type, x, d, cut } = obj;
  const ground = route.frame(d, x, cut);
  const age = Math.max(0, time - obj.start);
  model.position.copy(ground.pos);
  alignKart(model, ground, 0);
  if (type === 1) {
    const u = Math.min(1, age / 0.31);
    const spread = 0.23 + 0.77 * u + 0.32 * Math.sin(Math.PI * u);
    model.position.y += 0.075;
    model.scale.set(spread, 1 + 1.9 * (1 - u), spread);
    return;
  }
  const pop = Math.min(1, age / 0.164);
  const size = 0.52 + 0.48 * pop + 0.22 * Math.sin(Math.PI * pop);
  model.scale.setScalar(size);
  if (type === PAD) {
    model.position.y += .24;
    model.scale.set(2.45 * size, size, 2.45 * size);
    return;
  } else if (type === BALLOON || type === BARREL) {
    model.position.y += Math.max(.75, 1.25 + age * (6.1 - 8 * age));
    model.rotateX(age * (type === BARREL ? 8 : 3));
  } else if (type === STORM) {
    const t = T.MathUtils.smoothstep(age, 0, 1.72);
    const dive = T.MathUtils.smoothstep((obj.expiry ?? obj.start + 2.85) - time, 0, .51);
    if (obj.origin) model.position.lerp(obj.origin, 1 - t);
    model.position.x += 3.7 * Math.cos(6 * age) * dive;
    model.position.z += 3.7 * Math.sin(6 * age) * dive;
    model.position.y += 1 + (5.1 + 14 * Math.sin(Math.PI * t)) * dive;
    model.rotateZ(.28 * Math.sin(9 * age));
  } else if (type === 4) {
    const stride = Math.abs(Math.sin(age * 12.6));
    model.position.y += 0.814 + 0.827 * stride;
    model.rotateZ(0.16 * Math.sin(age * 12.6));
    model.rotateX(-0.12 + 0.163 * Math.sin(age * 25.2));
    model.scale.y *= 0.89 + 0.17 * stride;
    flap(model, time);
  } else if (type === 8) {
    const s = size * (1 + 0.06 * Math.sin(age * 13));
    model.position.y += 1.62 * s;
    model.rotateZ(-0.158 * Math.cos(age * 4.6));
    model.rotateY(age * 11.5);
    model.scale.set(s, 1.048 * s, s);
  } else if (type === 7) {
    const lane = obj.lane ?? 0;
    const bounce = Math.abs(Math.sin(age * 8 + lane));
    model.position.y += 0.97 + 1.57 * bounce;
    model.rotateY(lane * 0.376);
    model.rotateX(age * 13.6 + lane);
    model.rotateZ(0.675 * Math.sin(age * 6 + lane));
  } else if (type === 2) {
    model.position.y += 1.08 + 0.413 * Math.abs(Math.sin(age * 9.3));
    model.rotateY(Math.PI + Math.sin(age * 5.2) * 0.497);
    model.rotateZ(0.163 * Math.sin(age * 11.4));
    model.rotateX(-age * 10.9);
  } else if (rear(type)) {
    // Both sculptures face -Z. The pear springs upright, while the pumpkin
    // tumbles once per bounce, showing its grin on every touchdown.
    const pear = type === 11;
    const lift = bounce(type, age);
    const squeeze = (1 - lift) ** 4;
    const tall = 1 + 0.083 * lift - 0.246 * squeeze;
    const wide = 1 / Math.sqrt(tall);
    model.scale.set(wide * size, tall * size, wide * size);
    model.position.y +=
      tall * size * (pear ? 1.052 : 0.85) + (pear ? 0.953 : 1.968) * lift;
    if (pear) {
      model.rotateY(0.25 * Math.sin(age * 8.62));
      model.rotateZ(0.184 * Math.cos(age * 12.9));
    } else {
      model.rotateX(-tau * age * 1.97);
      model.rotateZ(0.286 * Math.sin(age * 5.8));
    }
  } else {
    model.position.y += 1.027 + 0.158 * Math.abs(Math.sin(age * 12));
    model.rotateZ(0.09 * Math.sin(age * 18));
    model.rotateX(age * 17.5);
  }
  trace(model, age);
}

// Geometry batches are shared across held items, projectile wakes, active
// powers and impacts. No separate object/material per fleck of straw.
function effects(asset) {
  const groups = [],
    pen = new T.Object3D(),
    tint = new T.Color();
  function pool(geometry, capacity, options = {}) {
    const mesh = new T.InstancedMesh(
      geometry,
      new T.MeshBasicMaterial(options),
      capacity,
    );
    mesh.frustumCulled = false;
    mesh.instanceMatrix.setUsage(T.DynamicDrawUsage);
    mesh.setColorAt(0, tint);
    mesh.instanceColor.setUsage(T.DynamicDrawUsage);
    mesh.count = 0;
    groups.push(mesh);
    asset.add(mesh);
    return (color, x, y = x, z = x) => {
      if (mesh.count >= capacity || x <= 0) return;
      pen.scale.set(x, y, z);
      pen.updateMatrix();
      mesh.setColorAt(mesh.count, tint.setHex(color));
      mesh.setMatrixAt(mesh.count++, pen.matrix);
    };
  }
  const sprite = new T.Shape();
  for (let j = 0; j <= 8; j++) {
    const a = (tau * j) / 8,
      r = j % 2 ? 0.226 : 1;
    sprite[j ? "lineTo" : "moveTo"](r * Math.cos(a), r * Math.sin(a));
  }
  const star = pool(new T.ShapeGeometry(sprite), 156, { side: T.DoubleSide });
  const fleck = pool(new T.OctahedronGeometry(1), 420);
  const drop = pool(new T.SphereGeometry(1, 7, 5), 124);
  const pulse = pool(
    new T.TorusGeometry(1, 0.024, 4, 36).rotateX(Math.PI / 2),
    30,
    { transparent: true, opacity: 0.64, depthWrite: false },
  );
  const disk = new T.CircleGeometry(1, 22).rotateX(-Math.PI / 2);
  const alpha = new Float32Array(disk.attributes.position.count * 4).fill(1);
  for (let i = 1; i < alpha.length / 4; i++) alpha[4 * i + 3] = 0;
  disk.setAttribute("color", new T.BufferAttribute(alpha, 4));
  const shadow = pool(disk, 42, {
    vertexColors: true,
    transparent: true,
    depthWrite: false,
    opacity: 0.62,
  });
  return {
    pen,
    star,
    fleck,
    drop,
    pulse,
    shadow,
    begin() {
      for (const mesh of groups) mesh.count = 0;
    },
    end() {
      for (const mesh of groups) {
        mesh.visible = mesh.count > 0;
        if (!mesh.visible) continue;
        for (const buf of [mesh.instanceMatrix, mesh.instanceColor]) {
          buf.clearUpdateRanges();
          buf.addUpdateRange(0, mesh.count * buf.itemSize);
          buf.needsUpdate = true;
        }
      }
    },
    dispose() {
      for (const mesh of groups) {
        mesh.dispose();
        mesh.material.dispose();
        mesh.geometry.dispose();
      }
    },
  };
}

export function itemEffects(scene, route, me, trial, viewers = [me]) {
  const crates = crateEffects(scene, route, me, trial);
  const meshBank = itemModels(trial);
  const asset = new T.Group();
  scene.add(asset);
  const fx = effects(asset),
    { pen, star, fleck, drop, pulse, shadow } = fx;
  const waves = [], held = new Map(),
    active = new Map();
  const delta = new T.Vector3(),
    forward = new T.Vector3(0, 0, 1);
  // Put a decoration in a kart or projectile's local coordinate system.
  function at(root, x, y, z) {
    pen.position
      .set(x, y, z)
      .applyQuaternion(root.quaternion)
      .add(root.position);
    pen.quaternion.copy(root.quaternion);
  }
  function glint(r, x, y, z, size, angle, color = ivory) {
    at(r.base, x, y + r.height, z);
    pen.rotateZ(angle);
    star(color, size, size * 1.27, 1);
  }
  function display(r, time) {
    const slot = !r.onFoot && !r.ejection && r.item != null && !(time < r.ready) ? r.item : null;
    let body = held.get(r);
    if (body && slot !== body.userData.slot) {
      body.removeFromParent();
      held.delete(r);
      body = null;
    }
    if (slot === null) return;
    if (!body) {
      body = meshBank.model(slot);
      body.userData.slot = slot;
      asset.add(body);
      held.set(r, body);
    }
    body.visible = viewers.some(
      (v) => r.base.position.distanceToSquared(v.base.position) < 46 ** 2,
    );
    if (!body.visible) return;
    const phase = time * 3.82 + (r.id ?? 0);
    const pop = clamp((time - (r.ready ?? -99)) / 0.32, 0, 1);
    const bob = Math.sin(phase);
    const height = 1.48 + 0.109 * bob + 0.284 * Math.sin(pop * Math.PI);
    const side = 1.83 + 0.06 * Math.cos(phase);
    body.position
      .set(side, r.height + height, -0.526)
      .applyQuaternion(r.base.quaternion)
      .add(r.base.position);
    body.quaternion.copy(r.base.quaternion);
    const scale =
      (slot === 8 ? 0.354 : 0.603) * (viewers.includes(r) ? 1 : 0.747);
    body.scale.setScalar(
      scale * (1 - (1 - pop) ** 3 + 0.186 * Math.sin(pop * Math.PI)),
    );
    // Vary the pose, preserving the front of the label and face details.
    if (slot === 0) {
      body.rotateY(-0.724 + 0.137 * bob);
      body.rotateX(time * 1.94);
    } else if (slot === 4) {
      body.rotateY(Math.PI - 0.52 + 0.26 * bob);
      body.rotateZ(0.132 * bob);
      flap(body, time);
    } else if (slot === 8) {
      body.rotateY(time * 6.9);
      body.rotateZ(0.147);
    } else if (rear(slot)) {
      body.rotateZ((slot === 11 ? 0.191 : 0.29) * bob);
      body.rotateX(0.23 + 0.146 * Math.cos(phase));
      const spring = 0.092 * Math.sin(phase * 2);
      body.scale.y *= 1 + spring;
      body.scale.x *= 1 - spring * 0.68;
    } else {
      const lean =
        slot === 7 ? 0.564 : slot === 10 ? 0.611 : slot === 9 ? -0.181 : 0;
      body.rotateY(0.24 * Math.sin(phase * 0.72) + 0.177);
      body.rotateX(-0.163);
      body.rotateZ(
        lean +
          (slot === 6 ? 0.378 : 0.137) *
            Math.sin(phase + (slot === 6 ? time * 5 : 0)),
      );
    }
    if (!viewers.includes(r)) return;
    for (let j = 0; j < 4; j++) {
      const u = (time * 1.62 + j / 4) % 1;
      if (u < 0) continue;
      const a = j * 2.4 + time * 1.3;
      const radius = 0.617 + u * 0.14;
      const hot = slot === 3 || slot === 9;
      const y = hot ? u * 0.77 : Math.sin(a) * radius;
      const f = 0.115 * Math.sin(Math.PI * u);
      glint(
        r,
        side + Math.cos(a) * radius,
        height + y,
        -0.779 + 0.226 * Math.cos(a * 2),
        f,
        a,
        j % 2 ? colors[slot] : ivory,
      );
    }
  }

  // Effects track the use event rather than inventory changes. This covers
  // repeated pepper and cider uses even when the held model stays the same.
  function activate(r, type, time) {
    const prior = active.get(r);
    prior?.body?.removeFromParent();
    let body;
    if ([3, 5, 6, 9, 10, MALLET].includes(type)) {
      body = meshBank.model(type);
      asset.add(body);
    }
    active.set(r, { body, type, time });
  }
  function release(r, time) {
    const event = active.get(r);
    if (!event) return;
    const { type, body } = event;
    const u = (time - event.time) / 0.48;
    if (u >= 1) {
      body?.removeFromParent();
      active.delete(r);
      return;
    }
    if (body) {
      const lift = Math.sin(Math.PI * u);
      body.position
        .set(1.83 * (1 - u), r.height + 1.48 + 2.09 * lift, -0.49 + 2.8 * u)
        .applyQuaternion(r.base.quaternion)
        .add(r.base.position);
      body.quaternion.copy(r.base.quaternion);
      body.rotateZ(type === 6 ? Math.sin(19 * u) * 0.62 : 0.366 * lift);
      body.rotateY(type === 5 ? u * tau : 0.159 * lift);
      if (type === MALLET) body.rotateX(2.7 * u);
      body.scale.setScalar(0.604 * (1 - u ** 3) + 0.335 * lift);
    }
    for (let j = 0; j < 10; j++) {
      const a = (tau * j) / 10,
        rad = 0.48 + 1.012 * u;
      glint(
        r,
        1.83 + Math.cos(a) * rad,
        1.48 + Math.sin(a) * rad,
        -0.42 + u * (rear(type) ? -3.84 : 2),
        (1 - u) * 0.163,
        a,
        j % 2 ? colors[type] : ivory,
      );
    }
  }
  function impact(r, time) {
    const u = (time - r.impact) / 0.47;
    if (!(u >= 0 && u < 1)) return;
    const type = r.impactItem ?? 0;
    for (let j = 0; j < 26; j++) {
      const a = (tau * j) / 26;
      const rad = 1.14 + (1 - (1 - u) ** 2) * (1.61 + (j % 4) * 0.454);
      const k = 1 - u;
      at(
        r.base,
        Math.cos(a) * rad,
        r.height + 1.26 + Math.sin(a) * rad * 0.761 + 1.46 * u - 1.91 * u * u,
        (j % 3) - 1,
      );
      pen.rotateZ(a + u * (j % 2 ? 8 : -2.4));
      const tint = j % 3 ? colors[type] : accents[type];
      if (type === 11) {
        if (j % 3 === 0) drop(accents[type], 0.218 * k, 0.131 * k, 0.059 * k);
        else fleck(j % 2 ? ivory : tint, 0.331 * k, 0.082 * k, 0.091 * k);
      } else if (type === 12) drop(tint, 0.258 * k, 0.081 * k, 0.108 * k);
      else if (type === 1 || type === 7)
        drop(tint, 0.273 * k, 0.158 * k, 0.154 * k);
      else fleck(tint, (type === 4 ? 0.537 : 0.392) * k, 0.119 * k, 0.083 * k);
      if (j % 3 === 0) star(ivory, k * 0.297, k * 0.414, 1);
    }
  }
  function power(r, time) {
    if (time < 0) return;
    if (r.magnet > time) {
      for (let i = 0; i < 2; i++) {
        const u = (time * 1.84 + i * 0.5) % 1;
        at(r.base, 0, r.height + 0.141 + u * 0.971, 0);
        pulse(i ? aqua : 0xff5644, 2.66 - 1.53 * u, 1, 3.06 - 1.81 * u);
      }
      for (let j = 0; j < 8; j++) {
        const u = (time * 1.684 + j / 8) % 1,
          a = time * 4 + j * 2.4,
          rad = (1 - u) * 2.772 + 1.11;
        glint(
          r,
          Math.cos(a) * rad,
          u + 0.43,
          Math.sin(a) * rad,
          0.132 * Math.sin(Math.PI * u),
          a,
          j % 2 ? amber : aqua,
        );
      }
    }
    if (r.shield > time) {
      for (let j = 0; j < 10; j++) {
        const u = (time * 1.38 + j / 10) % 1;
        glint(
          r,
          j % 2 ? 1.22 : -1.22,
          0.466 + u * 1.96,
          -0.62 - u * 4,
          0.173 * (1 - u),
          u * 3,
          j % 3 ? amber : 0x38ffc1,
        );
      }
    }
  }
  function projectile(o, time) {
    const { model: body, type } = o;
    if (
      !viewers.some(
        (v) => body.position.distanceToSquared(v.base.position) <= 102 ** 2,
      )
    )
      return;
    const age = time - o.start;
    const ground = route.frame(o.d, o.x, o.cut);
    pen.position.copy(ground.pos);
    pen.position.y += 0.104;
    alignKart(pen, ground, 0);
    if (type === 1) {
      // Spatters fall into a glistening puddle which bubbles until expiry.
      for (let j = 0; j < 13; j++) {
        const a = (tau * j) / 13;
        const u = age < 0.58 ? age / 0.58 : (age * 0.85 + j * 0.21) % 1;
        const splash = age < 0.58;
        const r = splash ? 3.1 * u : 1.98;
        at(
          body,
          r * Math.cos(a),
          0.139 + (splash ? 1.11 : 0.113) * Math.sin(u * Math.PI),
          r * Math.sin(a) * 0.63,
        );
        const s = (splash ? 0.214 : 0.119) * Math.sin(u * Math.PI);
        drop(j % 2 ? 0x9f5836 : 0x53291b, s, s * 1.35, s);
      }
      return;
    }
    const size = type === 8 ? 2.17 : type === 7 ? 0.97 : 1.64;
    shadow(0x241335, size, 1, size * 0.92);
    if (rear(type)) {
      // The contact wave follows the floor, independent of the spring height.
      const air = bounce(type, age);
      if (air < 0.83) pulse(accents[type], 1 + air, 1, 1 + air);
      for (let j = 0; j < 6; j++) {
        const t = (age * 2.156 + j / 6) % 1;
        const a = j * 2.4 + age * 5.7;
        alignKart(pen, ground, 0);
        pen.position
          .set(
            Math.cos(a) * (0.89 + t),
            Math.sin(a) * (0.89 + t),
            0.46 + t * 2.61,
          )
          .applyQuaternion(pen.quaternion)
          .add(body.position);
        pen.rotateZ(a);
        const s = 0.16 * Math.sin(Math.PI * t);
        drop(type === 11 ? 0xff72be : 0xffef95, s, s * 0.54, s * 0.34);
      }
    }
    const points = body.userData.trail;
    if (points)
      for (let j = 1; j < points.length; j++) {
        const strength = 1 - j / points.length;
        delta.subVectors(points[j - 1], points[j]);
        const length = delta.length();
        if (length < 0.002 || length > 5) continue;
        pen.position.copy(points[j]).lerp(points[j - 1], 0.5);
        pen.quaternion.setFromUnitVectors(
          forward,
          delta.multiplyScalar(1 / length),
        );
        fleck(
          j % 2 ? colors[type] : ivory,
          0.166 * strength,
          0.14 * strength,
          0.8 * length,
        );
        pen.position.x += Math.sin(age * 15 + j * 1.69) * 0.74;
        pen.position.y += 0.45 * Math.cos(age * 17 + j);
        pen.rotateZ(age * 16 + j);
        fleck(
          j % 2 ? accents[type] : colors[type],
          0.094 * strength,
          0.23 * strength,
          0.34,
        );
      }
    if (type === 8) {
      for (let j = 0; j < 15; j++) {
        const a = age * 8.7 + j * 2.4,
          y = (j % 8) * 0.422,
          radius = 0.697 + y * 0.531;
        pen.position.copy(ground.pos);
        pen.position.x += Math.sin(a) * radius;
        pen.position.y += y + 0.21;
        pen.position.z += Math.cos(a) * radius;
        pen.rotation.set(0, a, age * 13 + j);
        fleck(j % 3 ? ivory : amber, 0.253, 0.099, 0.138);
      }
    }
    for (const player of viewers) warn(player, o, type, time, age);
  }
  function warn(me, o, type, time, age) {
    // Ground chevrons indicate the incoming item's direction and lane.
    if (
      o.owner === me ||
      me.onFoot || me.cut !== o.cut ||
      me.shield > time ||
      o.struck?.has(me)
    )
      return;
    const direction = rear(type) ? -1 : 1;
    const gap = route.wrap(direction * (me.d - o.d));
    if (gap <= 0 || gap >= 27 || Math.abs(me.x - o.x) > 4.4) return;
    for (let j = 0; j < 2; j++) {
      const u = (age * 3.65 + j * 0.5) % 1;
      for (const side of sides) {
        at(
          me.base,
          clamp(o.x - me.x, -2.85, 2.85) + side * 0.258,
          0.263,
          direction * (-4.13 + u * 1.68),
        );
        pen.rotateY(direction * side * 0.687);
        fleck(j ? 0xff313d : 0xffad17, 0.449, 0.054, 0.139);
      }
    }
  }
  function draw(time, racers, objects = []) {
    if (viewers.length === 1) crates.draw(time, racers);
    fx.begin();
    for (let i = waves.length - 1; i >= 0; i--) {
      const w = waves[i], u = (time - w.time) / .42;
      if (u >= 1) { waves.splice(i, 1); continue; }
      pen.position.copy(w.pos);
      pen.position.y += .28;
      pen.rotation.set(0, 0, 0);
      pulse(colors[w.type], w.radius * Math.sqrt(u), 1, w.radius * Math.sqrt(u));
    }
    for (const r of racers) {
      display(r, time);
      release(r, time);
      impact(r, time);
      power(r, time);
    }
    for (const o of objects) projectile(o, time);
    fx.end();
  }
  function dispose() {
    asset.removeFromParent();
    held.clear();
    active.clear();
    crates.dispose();
    fx.dispose();
    meshBank.dispose();
  }
  return {
    model: meshBank.model,
    activate,
    wave(o, radius, time) {
      waves.push({ time, type: o.type, radius, pos: route.frame(o.d, o.x, o.cut).pos });
    },
    draw,
    drawCrates: crates.draw,
    dispose,
  };
}
