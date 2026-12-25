import * as T from "three";
import { colors } from "./models.js";
import { boost } from "./driving.js";
import { aimAtBalloon, collectStar } from "./block-party.js";

// One front-facing paint marker per kart. The ball stays on its road, including
// at a fork. A tag helps the painter without interrupting anyone else's race.
export function paintballs(scene, route, racers, me, say) {
  const shots = [], splashes = [];
  const geometry = new T.SphereGeometry(1, 12, 8);
  const paints = new Map();
  const shine = new T.MeshBasicMaterial({ color: 0xffffff });
  for (const r of racers) {
    paints.set(r, new T.MeshBasicMaterial({ color: colors[r.id] }));
    r.tags = 0;
    r.paintReady = 0;
  }

  function drop(group, material, radius) {
    const m = new T.Mesh(geometry, material);
    m.scale.setScalar(radius);
    group.add(m);
    return m;
  }

  function shoot(owner, time) {
    if (time < owner.paintReady || owner.finished != null) return;
    owner.paintReady = time + (owner.cpu ? 2.4 : 0.45);
    const ball = drop(scene, paints.get(owner), 0.39);
    drop(ball, shine, 0.28).position.set(0.32, 0.58, -0.7);
    shots.push({
      owner, ball, d: owner.d, x: owner.x, cut: owner.cut,
      speed: owner.v + 66, age: 0, balloon: aimAtBalloon(owner),
    });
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
      if (r.cpu && time > 1.5 + r.count * 0.4 && (aimAtBalloon(r) || racers.some(other =>
        other.cut === r.cut && other.d > r.d && other.d - r.d < 24))) shoot(r, time);
    }
    for (let i = shots.length - 1; i >= 0; i--) {
      const s = shots[i];
      s.age += dt;
      const previous = s.d;
      s.d += s.speed * dt;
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
      let target, gap = 38;
      for (const r of racers) {
        if (r === s.owner || r.cut !== s.cut || r.finished != null || r.d < previous - 1.5) continue;
        if (r.d - s.d < gap && Math.abs(r.x - s.x) < 5.5) {
          gap = r.d - s.d;
          target = r;
        }
      }
      if (target) s.x += T.MathUtils.clamp(target.x - s.x, -18 * dt, 18 * dt);
      s.ball.position.copy(route.frame(s.d, s.x, s.cut).pos);
      s.ball.position.y += 1.4 + 0.75 * Math.sin(Math.PI * s.age / 0.85);
      const tag = target && gap <= 1.7 && Math.abs(target.x - s.x) <= 2.4 && target.height < 2.5;
      if (tag) {
        s.owner.tags++;
        boost(s.owner, time, 43, 0.7, 2);
        if (s.owner === me) say("Splash boost!", 830);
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
  function draw(viewer) {
    for (const { group, size } of splashes) {
      const distance = group.position.distanceTo(viewer.base.position);
      group.quaternion.copy(viewer.base.quaternion);
      group.scale.setScalar(size * (.38 + .62 * T.MathUtils.smoothstep(distance, 2, 12)));
    }
  }
  function dispose() {
    for (const { ball } of shots) scene.remove(ball);
    for (const { group } of splashes) scene.remove(group);
    geometry.dispose();
    for (const material of paints.values()) material.dispose();
    shine.dispose();
  }
  return { shoot, step, draw, dispose };
}
