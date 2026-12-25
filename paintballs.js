import * as T from "three";
import { colors } from "./models.js";
import { aimAtBalloon, collectStar, POP } from "./block-party.js";
import { markerGeometry, markers } from "./paint-markers.js";
import { splash, startKart, stopped } from "./kart-party.js";
import { drivingFrame } from "./free-drive.js";

// One stand on alternating verges. Leave room to collect a blaster and
// line up a shot before each Paint Pop, even on an all-balloon build.
export function markerRows(route) {
  const stops = (route.stations ?? []).filter(s => s.type === POP).map(s => s.d - 37);
  for (let d = 26; d < route.length - 40; d += 220) {
    if (stops.every(other => Math.abs(other - d) >= 95)) stops.push(d);
  }
  // An outside lane on this stretch may be the middle of a shortcut or
  // the opposite side of a hairpin. Test the entire road once per build.
  const lanes = [];
  if (route.point) {
    for (let d=0; d<route.length; d+=2)
      lanes.push({at:route.point(d), limit:10.6**2});
    for (const cut of route.cuts ?? []) {
      const n=Math.ceil(cut.path.getLength()/2);
      for (let i=0; i<=n; i++)
        lanes.push({at:cut.path.getPointAt(i/n), limit:6.5**2});
    }
  }
  const rows=[];
  for (const stop of stops.sort((a,b)=>a-b)) {
    // Search both verges, then upstream so a nearby balloon remains in reach.
    search: for (let offset=0; offset<=20; offset+=2) {
      const d=stop-offset;
      for (const side of [1,-1]) {
        const x=(rows.length%2 ? -11 : 11)*side;
        const p=route.frame(d,x).pos;
        if (lanes.some(({at,limit}) => (p.x-at.x)**2+(p.z-at.z)**2 < limit)) continue;
        rows.push({d,x,marker:markers[rows.length%markers.length]});
        break search;
      }
    }
  }
  return rows;
}

export function paintballs(scene, route, racers, me, say) {
  const shots = [], splashes = [];
  const rows = markerRows(route);
  const signGroup = new T.Group();
  const signs = [], held = new Map(), meshes = new Map();
  const enamel = new T.MeshLambertMaterial({ vertexColors: true });
  function mesh(marker) {
    if (!meshes.has(marker)) meshes.set(marker, markerGeometry(marker));
    return meshes.get(marker);
  }
  const halo = new T.RingGeometry(1.36, 1.6, 32).rotateX(-Math.PI / 2);
  const plinth = new T.CylinderGeometry(2.55, 2.32, .54, 32);
  const blue = new T.MeshLambertMaterial({ color: 0x2360ce });
  const mint = new T.MeshBasicMaterial({ color: 0x5fffea, side: T.DoubleSide });
  for (const row of rows) {
    const { x, d, marker } = row;
    const { pos, yaw } = route.frame(d, x);
    const sign = new T.Mesh(mesh(marker), enamel);
    sign.position.copy(pos);
    sign.scale.setScalar(.97);
    const ring = new T.Mesh(halo, mint);
    ring.position.copy(pos);
    ring.position.y += .2;
    // The sky course has no grass beneath the verge. The wide stand
    // meets the edge of the track so walkers have a visible landing area.
    const base = new T.Mesh(plinth, blue);
    base.position.copy(pos);
    base.position.y -= .21;
    signGroup.add(sign, ring, base);
    signs.push({ sign, ring, base, row, y: pos.y, yaw });
  }
  const geometry = new T.SphereGeometry(1, 12, 8);
  const paints = new Map();
  const shine = new T.MeshBasicMaterial({ color: 0xffffff });
  const sight = new T.Group();
  for (let i = 0; i < 4; i++) drop(sight, mint, .07 + i * .021).position.z = 1.5 + i * .55;
  const tip = new T.Mesh(new T.ConeGeometry(.31, .68, 8), shine);
  tip.rotation.x = Math.PI / 2;
  tip.position.z = 3.74;
  sight.add(tip);
  signGroup.add(sight);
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

  function pick(r, time) {
    if (!r.onFoot || r.returning || (r.cut && !r.exploring) || r.air || r.rail ||
        r.finished != null || stopped(r)) return false;
    const row = r.exploring
      ? signs.find(({ ring }) => Math.hypot(r.exploring.x - ring.position.x, r.exploring.z - ring.position.z) <= 2)?.row
      : rows.find(p => Math.abs(r.d - p.d) <= 2 && Math.hypot(r.d - p.d, r.x - p.x) <= 2);
    if (!row || r.stand === row) return false;
    const { marker } = row;
    r.stand = row;
    r.marker = marker;
    r.burstLeft = 0;
    if (r === me) say(marker.name + " paint!", 810);
    return true;
  }

  function drop(group, material, radius) {
    const m = new T.Mesh(geometry, material);
    m.scale.setScalar(radius);
    group.add(m);
    return m;
  }

  function launch(owner, marker, balloon, side = 0, tagged = null) {
    const angle = owner.aim + side * .155;
    const frame = drivingFrame(route, owner);
    const ball = drop(scene, paints.get(owner), marker.size ?? .39);
    ball.position.copy(frame.pos);
    const dir = frame.f.clone().multiplyScalar(Math.cos(angle)).addScaledVector(frame.side, Math.sin(angle));
    drop(ball, shine, 0.28).position.set(0.32, 0.58, -0.7);
    shots.push({
      owner, ball, d: owner.d, cut: owner.cut,
      speed: marker.speed, age: 0, marker, balloon, tagged,
      dir,
    });
  }

  function shoot(owner, time) {
    if (!owner.onFoot || owner.returning || !owner.marker || time < 0 ||
        time + 1e-9 < owner.paintReady || owner.finished != null || stopped(owner)) return;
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
      if (!r.onFoot || r.returning || stopped(r) || r.finished != null) {
        r.burstLeft = 0;
        continue;
      }
      if (r.burstLeft && time + 1e-9 >= r.nextBurst) {
        launch(r, r.marker, aimAtBalloon(r));
        r.burstLeft--;
        r.nextBurst += .05;
      }
      if (r.cpu && aimAtBalloon(r)) shoot(r, time);
    }
    for (let i = shots.length - 1; i >= 0; i--) {
      const s = shots[i];
      s.age += dt;
      // A rising paintball follows the curve of the road to the nearest
      // balloon. Other drivers cannot take this player's target away.
      if (s.balloon) {
        s.d += s.speed * dt;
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
      // Sweep straight through world space, even across a bend or out on
      // the grass. Walking, boarding or changing aim cannot steer this shot.
      const distance = s.speed * dt, p = s.ball.position;
      let target, nearest = Infinity;
      for (const r of racers) {
        if (r === s.owner || r.cut !== s.cut || r.finished != null || r.shield > time ||
            stopped(r) || r.safeUntil > time || s.tagged?.has(r) || r.height >= 2.5) continue;
        const at = drivingFrame(route, r).pos;
        const x = at.x - p.x, z = at.z - p.z;
        const t = T.MathUtils.clamp(x * s.dir.x + z * s.dir.z, 0, distance);
        if (t < nearest && Math.hypot(x - t * s.dir.x, z - t * s.dir.z) <= (r.onFoot ? 1.1 : 2)) {
          nearest = t;
          target = r;
        }
      }
      p.addScaledVector(s.dir, distance);
      p.y = route.height(p.x, p.z) + 1.4 + .75 * Math.sin(Math.PI * s.age / .85);
      const tag = target && splash(target, s.marker, time);
      if (tag) {
        s.tagged?.add(target);
        s.owner.tags++;
        if (s.owner === me) say("Splash!", 830);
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
        group.position.copy(drivingFrame(route, target).pos);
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
    if (!signGroup.parent) scene.add(signGroup);
    sight.visible = viewer.onFoot && !!viewer.marker && !viewer.returning && !stopped(viewer);
    if (sight.visible) {
      sight.position.copy(viewer.base.position);
      sight.position.y += 1.4;
      sight.quaternion.copy(viewer.base.quaternion);
      sight.rotateY(-viewer.aim);
    }
    for (const { sign, ring, base, row, y, yaw } of signs) {
      const { d, x } = row;
      base.visible = viewer.exploring ? viewer.base.position.distanceToSquared(ring.position) < 145 ** 2 : Math.abs(viewer.d - d) < 145;
      sign.visible = ring.visible = viewer.stand !== row && base.visible;
      if (!sign.visible) continue;
      sign.position.y = y + 1.65 + .14 * Math.sin(time * 3 + x);
      sign.rotation.set(0, yaw + .42 * Math.sin(time * 2 + d), .16);
    }
    for (const [r, { prop, bubbles }] of held) {
      if (r.marker) prop.geometry = mesh(r.marker);
      prop.scale.setScalar(.54);
      prop.position.set(.41, r.neck.y - .43, .92);
      // A quick bubble wash circles the driver or chassis during a break.
      // Derive all positions from the race clock so every camera agrees.
      bubbles.visible = stopped(r);
      prop.visible = r.onFoot && !!r.marker && !r.returning && !bubbles.visible;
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
    tip.geometry.dispose();
    plinth.dispose();
    blue.dispose();
    halo.dispose();
    mint.dispose();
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
