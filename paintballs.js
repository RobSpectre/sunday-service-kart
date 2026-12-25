import * as T from "three";
import { colors } from "./models.js";
import { boost } from "./driving.js";
import { aimAtBalloon, collectStar } from "./block-party.js";
import { markerGeometry, markers } from "./paint-markers.js";
import { splash, startKart, stopped } from "./kart-party.js";

// Three choices per crate row. The middle lane cycles through the full set,
// even on an assisted lap. Signs and pickups use the same immutable table.
export function markerRows(pads) {
  return pads.filter(p => p.type === "crate").map(({ d }, i) => ({
    d, lanes: [-4, 0, 4].map((x, j) => ({
      x, marker: markers[1 + (i + j * 4) % (markers.length - 1)],
    })),
  }));
}

export function paintballs(scene, route, racers, me, say) {
  const shots = [], splashes = [];
  const rows = markerRows(route.pads ?? []);
  // A visible first stand gives every driver a chance before the first
  // balloon. Like the later crate rows it can be missed by steering around it.
  if (route.length) rows.unshift({d:18,lanes:[-4,0,4].map(x=>({x,marker:markers[0]}))});
  const signGroup = new T.Group();
  const signs = [], held = new Map(), meshes = new Map();
  const enamel = new T.MeshLambertMaterial({ vertexColors: true });
  function mesh(marker) {
    if (!meshes.has(marker)) meshes.set(marker, markerGeometry(marker));
    return meshes.get(marker);
  }
  for (const { d, lanes } of rows) for (const { x, marker } of lanes) {
    const { pos, yaw } = route.frame(d, x);
    const sign = new T.Mesh(mesh(marker), enamel);
    sign.position.copy(pos);
    sign.scale.setScalar(.97);
    signGroup.add(sign);
    signs.push({ sign, d, x, y: pos.y, yaw });
  }
  const geometry = new T.SphereGeometry(1, 12, 8);
  const paints = new Map();
  const shine = new T.MeshBasicMaterial({ color: 0xffffff });
  for (const r of racers) {
    paints.set(r, new T.MeshBasicMaterial({ color: colors[r.id] }));
    startKart(r);
    r.tags = 0;
    r.paintReady = 0;
    r.marker = null;
    r.burstLeft = 0;
    if (r.m) {
      const prop = new T.Mesh(mesh(markers[0]), enamel);
      prop.visible = false;
      prop.rotation.y = -Math.PI / 2;
      const bubbles = new T.Group();
      for (let i = 0; i < 8; i++) {
        const bubble = drop(bubbles, paints.get(r), .12 + .055 * (i % 3));
        drop(bubble, shine, .31).position.set(.32, .58, -.7);
      }
      bubbles.visible = false;
      r.m.add(prop, bubbles);
      held.set(r, { prop, bubbles });
    }
  }

  function pick(r, d, time) {
    if (r.cut || r.air || r.rail || r.finished != null || stopped(r)) return false;
    const row = rows.find(row => row.d === d);
    if (!row || Math.abs(r.x) >= 5.8) return false;
    const { x, marker } = row.lanes[1 + Math.round(r.x / 4)];
    r.crate = { d, x };
    r.picked = time;
    r.marker = marker;
    r.burstLeft = 0;
    if (d !== 18 && !r.onFoot) boost(r, time, 45, 1.2, 3);
    if (r === me) say(marker.name + " paint!");
    return true;
  }

  function drop(group, material, radius) {
    const m = new T.Mesh(geometry, material);
    m.scale.setScalar(radius);
    group.add(m);
    return m;
  }

  function launch(owner, marker, balloon, side = 0, tagged = null) {
    const ball = drop(scene, paints.get(owner), marker.size ?? .39);
    drop(ball, shine, 0.28).position.set(0.32, 0.58, -0.7);
    shots.push({
      owner, ball, d: owner.d, x: owner.x, cut: owner.cut,
      speed: owner.v + marker.speed, age: 0, marker, balloon, side, tagged,
    });
  }

  function shoot(owner, time) {
    if (!owner.marker || time < 0 || time + 1e-9 < owner.paintReady || owner.finished != null || stopped(owner)) return;
    const { marker } = owner;
    owner.paintReady = time + (owner.cpu ? 2.4 : marker.ticks / 60);
    const balloon = aimAtBalloon(owner);
    if (marker.spread && !balloon) {
      const tagged = new Set();
      for (const side of [-1, 1, 0]) launch(owner, marker, null, side, tagged);
    } else launch(owner, marker, balloon);
    if (marker.burst && !balloon) {
      owner.burstLeft = 2;
      owner.nextBurst = time + .05;
    }
  }

  function burst(shot, target) {
    const group = new T.Group();
    scene.add(group);
    group.position.copy(shot.ball.position);
    const material = paints.get(shot.owner);
    drop(group, material, 0.65);
    for (let i = 0; i < 14; i++) {
      const angle = i * Math.PI * 2 / 14;
      const p = drop(group, material, i % 2 ? 0.21 : 0.36);
      p.position.set(Math.cos(angle), Math.sin(angle), Math.cos(3 * angle) * 0.45);
    }
    splashes.push({ group, age: 0, target });
    scene.remove(shot.ball);
  }

  function step(time, dt) {
    for (const r of racers) {
      if (stopped(r) || r.finished != null) {
        r.burstLeft = 0;
        continue;
      }
      if (r.burstLeft && time + 1e-9 >= r.nextBurst) {
        launch(r, r.marker, aimAtBalloon(r));
        r.burstLeft--;
        r.nextBurst += .05;
      }
      if (r.cpu && time > 1.5 + r.count * 0.4 && (aimAtBalloon(r) || racers.some(other =>
        other.cut === r.cut && other.finished == null && other.d > r.d && other.d - r.d < 24))) shoot(r, time);
    }
    for (let i = shots.length - 1; i >= 0; i--) {
      const s = shots[i];
      s.age += dt;
      const previous = s.d;
      s.d += s.speed * dt * (s.cut?.ratio ?? 1);
      // A rising paintball follows the curve of the road to the nearest
      // balloon. Other drivers cannot take this player's target away.
      if (s.balloon) {
        const { station, slot, distance, x, from } = s.balloon;
        const u = Math.min(1, s.age * s.speed / distance);
        s.ball.position.copy(route.frame(Math.min(s.d, station.d), from + u * (x - from)).pos);
        s.ball.position.y += 1.4 + 3.1 * u + 2.2 * u * (1 - u);
        if (u === 1) {
          collectStar(s.owner, station, slot, time);
          burst(s, null);
          shots.splice(i, 1);
        }
        continue;
      }
      s.x += s.side * 10 * dt;
      let target, gap = 38;
      for (const r of racers) {
        if (r === s.owner || r.cut !== s.cut || r.finished != null || r.d < previous - 1.5 ||
            stopped(r) || r.safeUntil > time || s.tagged?.has(r) || r.height >= 2.5) continue;
        if (r.d - s.d < gap && Math.abs(r.x - s.x) < (s.side ? 2.4 : 5.5)) {
          gap = r.d - s.d;
          target = r;
        }
      }
      if (target && !s.side) s.x += T.MathUtils.clamp(target.x - s.x, -18 * dt, 18 * dt);
      s.ball.position.copy(route.frame(s.d, s.x, s.cut).pos);
      s.ball.position.y += 1.4 + 0.75 * Math.sin(Math.PI * s.age / 0.85);
      const tag = target && gap <= 1.7 && Math.abs(target.x - s.x) <= 2.4 &&
        splash(target, s.marker, time);
      if (tag) {
        s.tagged?.add(target);
        s.owner.tags++;
        const boostable = !s.owner.onFoot && !stopped(s.owner) && s.owner.finished == null;
        if (boostable) boost(s.owner, time, 43, 0.7, 2);
        if (s.owner === me) say(boostable ? "Splash boost!" : "Splash!", 830);
      }
      if (tag || s.age >= 0.85) {
        burst(s, tag ? target : null);
        shots.splice(i, 1);
      }
    }
    for (let i = splashes.length - 1; i >= 0; i--) {
      const splash = splashes[i];
      const { group, target } = splash;
      const u = Math.min(1, (splash.age += dt) / 0.43);
      if (target) {
        group.position.copy(route.frame(target.d, target.x, target.cut).pos);
        group.position.y += target.height + 1.35;
      }
      splash.size = (1 - u) * (1 + 6 * u);
      if (u === 1) {
        scene.remove(group);
        splashes.splice(i, 1);
      }
    }
  }

  // Scale from each camera, especially for a tag on the viewer's own
  // bumper. A passing cloud of paint should never fill a whole viewport.
  function draw(viewer, time = 0) {
    if (signs.length && !signGroup.parent) scene.add(signGroup);
    for (const { sign, d, x, y, yaw } of signs) {
      sign.visible = Math.abs(viewer.d - d) < 145 &&
        !(viewer.crate?.d === d && viewer.crate.x === x && time - viewer.picked < 1);
      if (!sign.visible) continue;
      sign.position.y = y + 3.38 + .14 * Math.sin(time * 3 + x);
      sign.rotation.set(0, yaw + .42 * Math.sin(time * 2 + d), .16);
    }
    for (const [r, { prop, bubbles }] of held) {
      if (r.marker) prop.geometry = mesh(r.marker);
      prop.scale.setScalar(r.onFoot ? .54 : .68);
      prop.position.set(r.onFoot ? .48 : 1.05, r.neck.y - (r.onFoot ? .68 : .29),
        r.onFoot ? .92 : .39);
      // A quick bubble wash circles the driver or chassis during a break.
      // Derive all positions from the race clock so every camera agrees.
      bubbles.visible = stopped(r);
      prop.visible = !!r.marker && !bubbles.visible;
      if (bubbles.visible) {
        const radius = r.onFoot ? 1.05 : 1.63;
        bubbles.children.forEach((bubble, i) => {
          const a = i * Math.PI / 4 + time * 4;
          const lift = (time * 1.4 + i * .375) % 1;
          bubble.position.set(Math.cos(a) * radius, .5 + lift * 2.7, Math.sin(a) * radius);
        });
      }
    }
    for (const { group, size } of splashes) {
      const distance = group.position.distanceTo(viewer.base.position);
      group.quaternion.copy(viewer.base.quaternion);
      group.scale.setScalar(size * (.38 + .62 * T.MathUtils.smoothstep(distance, 2, 12)));
    }
  }
  function dispose() {
    signGroup.removeFromParent();
    for (const { prop, bubbles } of held.values()) {
      prop.removeFromParent();
      bubbles.removeFromParent();
    }
    for (const g of meshes.values()) g.dispose();
    enamel.dispose();
    for (const { ball } of shots) scene.remove(ball);
    for (const { group } of splashes) scene.remove(group);
    geometry.dispose();
    for (const material of paints.values()) material.dispose();
    shine.dispose();
  }
  return { shoot, pick, step, draw, dispose };
}
