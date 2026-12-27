// How the aircraft look: the models with their pilots, the strips they wait
// on, paint in the air, smoke, confetti and parachutes, and the camera behind
// a pilot. Everything is read from aircraft.js, and nothing is sent back.
import * as T from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";
import { colors } from "./models.js";
import { BIPLANE, GYROCOPTER } from "./aircraft-spots.js";
import { loopTime, rollTime } from "./aircraft.js";
import { aircraftRig, airfieldRig, hangPose, parachuteRig, pilotPose, scarfRig, seatPilot, unseatPilot } from "./aircraft-models.js";
import { aircraftCoat } from "./paint-coat.js";

const { clamp, damp, lerp, smoothstep } = T.MathUtils, tau = 2 * Math.PI;
const party = [0xff3278, 0x11cffa, 0xffde29, 0x24ffd4, 0x8b57ff, 0xff8715];
const white = 0xfffdf3, smokeGrey = 0xb9c2d0;
const gone = 1.35;

// A big arrow that bobs over a parked aircraft and says "this one". Both
// arrows are one draw, and they turn so that they read from everywhere.
function signpost(scene, count) {
  const head = grow => new T.ConeGeometry(1.1 + grow * 1.7, 1.3 + grow * 2, 4).rotateX(Math.PI).translate(0, .65 - grow * .25, 0);
  const shaft = grow => new T.BoxGeometry(.72 + grow * 2, 1.3 + grow * 2, .72 + grow * 2).translate(0, 1.9, 0);
  // The dark edge is a larger arrow turned inside out behind the bright one.
  const parts = [paintPart(head(0), 0xffdf24), paintPart(shaft(0), 0xff9d1c), ...[head(.14), shaft(.14)].map(g => {
    g.index.array.reverse();
    return paintPart(g, 0x14264f);
  })];
  const mesh = new T.InstancedMesh(mergeGeometries(parts), new T.MeshBasicMaterial({ vertexColors: true }), count), m = new T.Matrix4();
  mesh.name = "aircraft-arrow";
  mesh.frustumCulled = false;
  scene.add(mesh);
  return {
    begin() { mesh.count = 0; },
    put(x, y, z, turn, size) {
      m.makeRotationY(turn).scale(eyeSize.setScalar(size)).setPosition(x, y, z);
      mesh.setMatrixAt(mesh.count++, m);
    },
    end() {
      mesh.visible = mesh.count > 0;
      mesh.instanceMatrix.needsUpdate = mesh.visible;
    },
    dispose() { mesh.removeFromParent(); mesh.geometry.dispose(); mesh.material.dispose(); mesh.dispose(); },
  };
}
const eyeSize = new T.Vector3();
function paintPart(g, color) {
  const { count } = g.attributes.position, tint = new T.Color(color), list = new Float32Array(count * 3);
  for (let i = 0; i < count; i++) tint.toArray(list, 3 * i);
  g.deleteAttribute("uv");
  return g.setAttribute("color", new T.BufferAttribute(list, 3));
}

// One mesh for all the loose drops, puffs and scraps of paper in the air.
function specks(scene, count, geometry, material) {
  const mesh = new T.InstancedMesh(geometry, material, count), list = [];
  const tint = new T.Color(), m = new T.Matrix4(), q = new T.Quaternion(), e = new T.Euler(0, 0, 0, "YXZ"), at = new T.Vector3(), size = new T.Vector3();
  mesh.instanceMatrix.setUsage(T.DynamicDrawUsage);
  mesh.setColorAt(0, tint.set(white));
  mesh.frustumCulled = false;
  mesh.count = 0;
  mesh.visible = false;
  mesh.name = "aircraft-paint";
  scene.add(mesh);
  let n = 0;
  return {
    list,
    add(s) { if (list.length < count - 30) list.push(s); },
    begin() { n = 0; },
    put(x, y, z, w, h, d, color, turn = 0, yaw = turn * 1.7, roll = turn * .6) {
      if (n === count) return;
      at.set(x, y, z);
      size.set(w, h, d);
      m.compose(at, q.setFromEuler(e.set(turn, yaw, roll)), size);
      mesh.setMatrixAt(n, m);
      mesh.setColorAt(n++, tint.set(color));
    },
    end() {
      mesh.count = n;
      mesh.visible = n > 0;
      if (!n) return;
      mesh.instanceMatrix.needsUpdate = mesh.instanceColor.needsUpdate = true;
    },
    dispose() { mesh.removeFromParent(); mesh.dispose(); },
  };
}

export function aircraftView(scene, route, sky, racers, players, rigs, shade, light, beep = () => {}) {
  if (!sky.crafts.length) return { fit() {}, pose() {}, draw() {}, sight() {}, dispose() {} };
  const { air } = sky, ball = new T.SphereGeometry(1, 10, 7), gloss = new T.MeshBasicMaterial();
  const paint = specks(scene, 420, ball, gloss), arrows = signpost(scene, sky.crafts.length);
  let seed = 11, done = false;
  const random = () => (seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0) / 4294967296;
  const inkOf = r => colors[r?.id] ?? white;
  const turned = new T.Vector3(), eye = new T.Vector3(), cameras = new Map();
  // Nothing loose may cover the picture, so bits shrink close to a camera.
  function room(s) {
    let near = Infinity;
    for (const at of cameras.values()) near = Math.min(near, Math.hypot(at.x - s.x, at.y - s.y, at.z - s.z));
    return smoothstep(near, 5, 17);
  }

  const planes = sky.crafts.map(c => {
    const { spot, kind } = c, rig = aircraftRig(kind, light), scarf = scarfRig(light, rig.points.scarf), chute = parachuteRig(light);
    const { pos, yaw } = spot.at, s = Math.sin(yaw), k = Math.cos(yaw);
    const field = airfieldRig(kind, light, (x, z) => route.height(pos.x + k * x + s * z, pos.z - s * x + k * z) - spot.y);
    field.root.position.set(pos.x, spot.y, pos.z);
    field.root.rotation.y = yaw;
    rig.root.rotation.order = "YXZ";
    rig.seat.add(scarf.root);
    scarf.root.visible = false;
    chute.root.visible = false;
    const shadow = shade.clone();
    shadow.position.set(0, 0, 0);
    shadow.scale.multiplyScalar(kind === BIPLANE ? 2.1 : 1.8);
    const under = new T.Group();
    under.add(shadow);
    for (const [root, name] of [[rig.root, "aircraft"], [field.root, "airfield"], [chute.root, "parachute"], [under, "aircraft-shadow"]]) {
      root.name = name;
      // The course was lit before these arrived. See detail.js.
      root.traverse(o => { if (o.isMesh && !o.material.transparent && !o.material.isMeshBasicMaterial) o.receiveShadow = true; });
      scene.add(root);
    }
    const coat = aircraftCoat(rig, light);
    coat.show(true);
    return { c, rig, scarf, chute, field, under, coat, pilot: null, jumper: null, spin: c.index * 1.3, pace: 0,
      bank: 0, nose: 0, stick: 0, smoke: 0, popped: true, warm: 2 };
  });

  // ---- Little bits in the air ---------------------------------------------

  function burst(x, y, z, count, { color, speed = 8, size = .3, life = .6, up = 3, fall = 14, flat = false, grow = 0 }) {
    for (let i = 0; i < count; i++) {
      const a = random() * tau, b = random() * 2 - 1, f = speed * (.45 + .55 * random()), r = Math.sqrt(1 - b * b);
      paint.add({ x, y, z, vx: Math.cos(a) * r * f, vy: b * f * .8 + up, vz: Math.sin(a) * r * f, fall, size: size * (.55 + .7 * random()),
        color: Array.isArray(color) ? color[i % color.length] : color, age: 0, life: life * (.6 + .6 * random()), flat, grow, turn: random() * tau });
    }
  }
  const confetti = (x, y, z, r) => {
    burst(x, y + 1.8, z, 46, { color: [...party, inkOf(r)], speed: 13, size: .34, life: 1.5, up: 5, fall: 11, flat: true });
    burst(x, y + 1.8, z, 16, { color: inkOf(r), speed: 9, size: .75, life: .7, up: 2 });
  };
  const shown = {
    shot: e => burst(e.x, e.y, e.z, 2, { color: [white, inkOf(e.r)], speed: 2.4, size: e.kind === GYROCOPTER ? .5 : .3, life: .16, up: 0, fall: 0 }),
    splat: e => burst(e.x, e.y + .2, e.z, light ? 5 : 9, { color: inkOf(e.r), speed: 5 * e.size, size: .3 * e.size, life: .42, up: 3 }),
    burst: e => {
      burst(e.x, e.y + .4, e.z, 34, { color: [inkOf(e.r), inkOf(e.r), white], speed: 13, size: .62, life: .75, up: 6, fall: 20 });
      burst(e.x, e.y + .3, e.z, 14, { color: inkOf(e.r), speed: 11, size: 1.1, life: .5, up: 0, fall: 3 });
    },
    bump: e => burst(e.x, e.y, e.z, 12, { color: [white, smokeGrey], speed: 6, size: .7, life: .5, up: 1, fall: 0 }),
    cough: e => burst(e.x, e.y + 2, e.z, 12, { color: smokeGrey, speed: 3, size: .8, life: .9, up: 2, fall: -2 }),
    start: e => burst(e.x, e.y + .3, e.z, 16, { color: [white, 0xd8c9a3], speed: 8, size: .6, life: .7, up: .5, fall: 0 }),
    back: e => burst(e.x, e.y + 1.4, e.z, 26, { color: [...party, white], speed: 9, size: .32, life: .9, up: 4, fall: 9, flat: true }),
    hit: (e, time) => planes[e.craft].coat.hit(coatPoint(planes[e.craft], e), time),
  };
  // Pitch and length of what players hear from their own aircraft. Other
  // aircraft stay silent, so a busy sky never turns into noise.
  const tones = { start: [392, .22], roll: [660, .14], loop: [784, .24], drop: [294, .12], bump: [165, .12], cough: [131, .16], jump: [587, .18], hit: [220, .07] };
  let shotAt = -1;
  function sound(e, time) {
    if (!players.includes(e.r)) return;
    if (e.type !== "shot") return tones[e.type] && beep(...tones[e.type]);
    // The biplane fires faster than anyone wants to hear.
    if (time >= shotAt && time < shotAt + .16) return;
    shotAt = time;
    beep(e.kind === GYROCOPTER ? 247 : 330, .04);
  }
  // Where paint landed, as a direction in the frame of the model.
  function coatPoint({ rig }, e) {
    rig.root.updateWorldMatrix(true, false);
    turned.set(e.x, e.y, e.z);
    rig.root.worldToLocal(turned);
    turned.y -= 1.9;
    turned.normalize();
    return { paint: e.paint, dose: e.dose, x: turned.x || .01, y: turned.y, z: turned.z };
  }

  // ---- Pilots --------------------------------------------------------------

  // Move a driver between the kart and the cockpit before anything is posed.
  function fit(r) {
    const plane = r.flying ? planes[r.aircraft] : null, home = plane ? plane.rig.seat : r.m;
    if (!r.rider || r.rider.parent === home) return;
    if (plane) {
      seatPilot(plane.rig, r);
      plane.pilot = r;
      plane.rig.tint(inkOf(r));
      plane.scarf.tint(inkOf(r));
      plane.pace = plane.bank = plane.nose = 0;
    } else {
      unseatPilot(r.m, r);
      r.fitted = null;
    }
  }
  function pose(r, seen, time) {
    const blob = r.base.children[1];
    if (r.flying) {
      const { c, stick } = planes[r.aircraft];
      if (blob) blob.visible = false;
      pilotPose(r, time, stick, clamp(c.climb / 12, -1, 1), clamp(1 - Math.abs(time - c.since - 1.1) / .5, 0, 1));
      // Watch the target with the turning gun.
      if (c.kind === GYROCOPTER) r.head.rotation.y += clamp(.55 * c.gunYaw, -1, 1);
      for (const leg of r.legs) leg.visible = false;
      r.m.position.set(0, 0, 0);
      r.m.rotation.set(0, 0, 0);
      return;
    }
    // Hanging from the canopy: hands on the lines, legs dangling.
    const { start, span } = r.falling, age = time - start, near = clamp(age / span, 0, 1), swing = Math.sin(age * 5);
    r.m.position.set(0, .1, 0);
    r.m.rotation.set(-.16 - .1 * swing, 0, .16 * Math.sin(age * 3.4));
    hangPose(r, time);
    if (blob) {
      const floor = air.land(seen.exploring.x, seen.exploring.z);
      blob.visible = near < .97;
      blob.position.y = .1 + Math.max(floor, route.frame(r.falling.to, r.falling.x).pos.y) - seen.ground.pos.y;
    }
  }
  function tidy(r) {
    const blob = r.base.children[1];
    if (r.aloft && blob) {
      blob.visible = true;
      blob.position.y = .094;
    }
    r.aloft = false;
  }

  // ---- The aircraft --------------------------------------------------------

  const ease = t => t * t * (3 - 2 * t);
  function place(p, x, y, z, pitch, yaw, roll) {
    const { root } = p.rig, { pivot } = p.rig.points;
    root.rotation.set(pitch, yaw, roll);
    turned.set(0, pivot, 0).applyEuler(root.rotation);
    root.position.set(x - turned.x, y + pivot - turned.y, z - turned.z);
  }
  function floorBelow(x, y, z) {
    const k = air.exact(x, z), g = air.land(x, z);
    return k.over > g + 2 && k.over < y + .5 ? k.over : k.base > g && k.base < y + .5 ? k.base : g;
  }
  function drawPlane(p, time, dt) {
    const { c, rig, scarf } = p, r = c.pilot;
    const at = r?.shown?.exploring ?? c, { x, z, yaw } = at, y = at.y ?? c.y;
    let away = Infinity;
    for (const viewer of players) away = Math.min(away, Math.hypot(viewer.base.position.x - x, viewer.base.position.z - z));
    const home = c.spot.at.pos;
    let field = Infinity;
    for (const viewer of players) field = Math.min(field, Math.hypot(viewer.base.position.x - home.x, viewer.base.position.z - home.z));
    p.field.root.visible = field < 260;
    p.field.show(field);
    if (field < 90) p.field.pose(time);
    rig.show(away);
    // The first pictures behind the lights compile everything.
    if (p.warm > 0 && !--p.warm) p.coat.show(false);

    let visible = c.state !== "gone" || c.lost && time - c.lost.time < gone;
    rig.root.visible = visible && away < 300 || p.warm > 0;
    p.under.visible = visible && away < (r ? 200 : 60);
    scarf.root.visible = !!r && away < 70;
    if (c.state === "gone") {
      if (visible) lose(p, time, dt);
      else if (!p.popped) {
        p.popped = true;
        const s = rig.root.position;
        confetti(s.x, s.y, s.z, p.last);
        p.coat.coat.length = 0;
        p.coat.show(false);
      }
      return;
    }
    p.popped = false;
    p.last = r ?? p.last;
    const speed = c.v, busy = r ? 1 : 0;
    p.pace = damp(p.pace, busy, 2.6, dt);
    p.spin += dt * (r ? 6 + 32 * p.pace : .5);
    if (!r) {
      const { park } = rig, grow = clamp((time - (c.backAt ?? -9)) / .45, 0, 1);
      rig.root.position.set(x, y + park.y, z);
      rig.root.rotation.set(park.pitch, yaw, 0);
      rig.root.scale.setScalar(grow < 1 ? .2 + .8 * ease(grow) + .12 * Math.sin(Math.PI * grow) : 1);
      rig.pose({ spin: p.spin, pace: 0, roll: 0, loaded: true });
      p.under.position.set(x, y + .1, z);
      p.under.rotation.y = yaw;
      if (away > 9 && away < 220) arrows.put(x, y + 5.4 + .45 * Math.sin(time * 3.4), z, time * 1.1, clamp(away / 45, 1, 2.2));
      p.pilot = null;
      return;
    }
    rig.root.scale.setScalar(1);
    const age = time - c.since, off = c.kind === BIPLANE ? smoothstep(age, .35, .9) : 1;
    p.stick = damp(p.stick, clamp(c.turn / 1.7, -1, 1), 9, dt);
    p.bank = damp(p.bank, p.stick * (c.kind === BIPLANE ? .72 : .5), 7, dt);
    const climb = Math.atan2(c.climb, Math.max(18, speed));
    p.nose = damp(p.nose, c.kind === BIPLANE ? climb * .85 : climb * .3 - .13 * clamp(speed / 50, 0, 1), 7, dt);
    let pitch = lerp(rig.park.pitch, -p.nose, off), turn = yaw, roll = p.bank * off, up = lerp(rig.park.y, 0, off), forward = 0;
    if (c.kind === GYROCOPTER) up += .05 * Math.sin(time * 3.1);
    const u = clamp((time - c.rollAt) / rollTime, 0, 1), o = clamp((time - c.loopAt) / loopTime, 0, 1);
    if (u < 1) {
      if (c.kind === BIPLANE) roll += c.rollSide * tau * ease(u);
      else turn -= c.rollSide * tau * ease(u);
      up += .5 * Math.sin(Math.PI * u);
    }
    if (o < 1) {
      const a = tau * ease(o);
      pitch -= a;
      up += 4.4 * (1 - Math.cos(a));
      forward = 3.1 * Math.sin(a) + 7 * Math.sin(Math.PI * o);
    }
    place(p, x + Math.sin(yaw) * forward, y + up, z + Math.cos(yaw) * forward, pitch, turn, roll);
    const loaded = time >= c.nextDrop;
    rig.pose({ spin: p.spin, pace: p.pace, roll: r.travel * (1 - off), x: p.stick, y: clamp(c.vy / 12, -1, 1), yaw: -c.gunYaw, pitch: c.gunPitch, loaded });
    if (scarf.root.visible) scarf.wave(time, clamp(.25 + speed / 45, 0, 1), -.35 * p.stick);
    p.under.position.set(x, floorBelow(x, y, z) + .12, z);
    p.under.rotation.y = turn;
    if (c.hp < 45 || time - c.hitAt < .25 || c.fuel < 3) {
      p.smoke += dt * (c.hp < 22 ? 26 : 15);
      for (; p.smoke > 1; p.smoke--) {
        const s = rig.smoke[Math.floor(random() * rig.smoke.length)];
        turned.copy(s).applyMatrix4(rig.root.matrixWorld);
        const color = c.fuel < 3 || random() < .4 ? smokeGrey : inkOf(c.painter ?? r);
        paint.add({ x: turned.x, y: turned.y, z: turned.z, vx: random() * 2 - 1, vy: 1 + random() * 2, vz: random() * 2 - 1, fall: -1, size: .42, color, age: 0, life: .95, grow: 1.2, turn: 0 });
      }
    }
  }
  // Without a pilot it flies off and pops. Shot down, it spirals first.
  function lose(p, time, dt) {
    const { lost } = p.c, { rig } = p, t = time - lost.time, shot = lost.how === "shot";
    p.spin += dt * 30 * (1 - t / gone * .7);
    p.pilot = null;
    if (shot) {
      // On ahead of its pilot and a little to one side, where it can be seen.
      const a = t * 8, w = 2.6 * Math.min(1, t * 2), far = lost.v * .8 * t + 6 * Math.min(1, t * 3), off = 8 * lost.side * Math.min(1, t * 1.4);
      const s = Math.sin(lost.yaw), k = Math.cos(lost.yaw), px = lost.x + s * far - k * off + w * Math.cos(a), pz = lost.z + k * far + s * off + w * Math.sin(a);
      place(p, px, Math.max(floorBelow(px, lost.y, pz) + .8, lost.y - 2 * t - 4 * t * t), pz, .4 + .5 * t, lost.yaw + a * .8, .9 * Math.sin(a * 1.3));
      p.smoke += dt * 40;
      for (; p.smoke > 1; p.smoke--) paint.add({ x: rig.root.position.x, y: rig.root.position.y + 1.5, z: rig.root.position.z, vx: random() * 3 - 1.5, vy: 2, vz: random() * 3 - 1.5,
        fall: -1, size: .6, color: random() < .5 ? smokeGrey : inkOf(p.c.painter), age: 0, life: 1, grow: 1.4, turn: 0 });
    } else place(p, lost.x + Math.sin(lost.yaw) * lost.v * t, lost.y + 5 * t * t, lost.z + Math.cos(lost.yaw) * lost.v * t,
      -.5 * Math.min(1, t * 1.6), lost.yaw, .3 * Math.sin(t * 7));
    rig.pose({ spin: p.spin, pace: 1 - .5 * t / gone, loaded: false });
    const s = rig.root.position;
    p.under.position.set(s.x, floorBelow(s.x, s.y, s.z) + .12, s.z);
  }
  function drawChute(p, time) {
    const r = p.jumper, { chute } = p;
    if (!r?.falling) {
      if (r) p.jumper = null;
      chute.root.visible = false;
      return;
    }
    const age = time - r.falling.start, u = age / r.falling.span;
    chute.root.position.copy(r.base.position);
    chute.root.position.y += 1.87;
    chute.root.rotation.y = r.shown.ground.yaw;
    chute.pose(clamp((age - .12) / .4, 0, 1) * (1 - .55 * smoothstep(u, .93, 1)), -.1 + .08 * Math.sin(age * 5), .14 * Math.sin(age * 3.4));
  }

  function draw(time, dt) {
    for (const r of racers) {
      if (r.flying || r.falling) r.aloft = true;
      else if (r.aloft) tidy(r);
    }
    for (const e of sky.events) {
      if (e.type === "jump") {
        const p = planes.find(p => p.last === e.r || p.pilot === e.r);
        if (p) { p.jumper = e.r; p.chute.tint(inkOf(e.r)); }
      }
      if (e.type === "back") planes[e.craft].c.backAt = time;
      shown[e.type]?.(e, time);
      sound(e, time);
    }
    sky.events.length = 0;
    arrows.begin();
    for (const p of planes) {
      drawPlane(p, time, dt);
      drawChute(p, time);
      p.coat.draw(time);
    }
    arrows.end();
    paint.begin();
    // Long drops with a bright heart, so they can be followed at this speed.
    for (const s of sky.rounds) if (s.live) {
      const yaw = Math.atan2(s.vx, s.vz), pitch = -Math.atan2(s.vy, Math.hypot(s.vx, s.vz)), w = s.size * 1.35;
      paint.put(s.x, s.y, s.z, w, w, s.kind === BIPLANE ? w * 4.2 : w * 1.7, inkOf(s.owner), pitch, yaw, 0);
      paint.put(s.x, s.y + w * .55, s.z, w * .5, w * .6, w * 1.3, white, pitch, yaw, 0);
    }
    for (const o of sky.drops) {
      const wobble = .1 * Math.sin((time - o.start) * 18);
      paint.put(o.x, o.y, o.z, .8 - wobble, .95 + wobble, .8 - wobble, inkOf(o.owner));
      paint.put(o.x + .3, o.y + .45, o.z + .3, .16, .2, .16, white);
    }
    const { list } = paint;
    for (let i = list.length - 1; i >= 0; i--) {
      const s = list[i], u = (s.age += dt) / s.life;
      if (u >= 1) { list[i] = list.at(-1); list.pop(); continue; }
      s.vy -= s.fall * dt;
      if (s.flat) { const drag = Math.exp(-2.4 * dt); s.vx *= drag; s.vz *= drag; s.vy = Math.max(s.vy, -3.2); }
      s.x += s.vx * dt;
      s.y += s.vy * dt;
      s.z += s.vz * dt;
      const size = room(s) * s.size * (1 + s.grow * u) * (s.flat ? Math.min(1, 3 - 3 * u) : 1 - u * u);
      paint.put(s.x, s.y, s.z, size, s.flat ? size * .16 : size, size, s.color, s.flat ? s.turn + s.age * 9 : 0);
    }
    paint.end();
  }

  // ---- The sight -----------------------------------------------------------

  const ring = new T.Mesh(new T.RingGeometry(.74, 1, 32), new T.MeshBasicMaterial({ color: white, depthTest: false, depthWrite: false, transparent: true }));
  const dot = new T.Mesh(new T.CircleGeometry(.2, 16), ring.material);
  ring.add(dot);
  ring.name = "aircraft-sight";
  ring.renderOrder = 10;
  ring.visible = false;
  scene.add(ring);
  // One ring for whichever pilot this viewport belongs to.
  function sight(viewer, camera) {
    if (!cameras.has(viewer)) cameras.set(viewer, new T.Vector3());
    cameras.get(viewer).copy(camera.position);
    const c = viewer.flying && viewer.craft;
    ring.visible = !!c && !done;
    if (!c) return;
    const { rig } = planes[c.index], target = c.mark, yaw = c.yaw + c.gunYaw, flat = Math.cos(c.gunPitch);
    let far = target ? Math.min(target.far, 70) : 45;
    rig.muzzle(0, eye).applyMatrix4(rig.root.matrixWorld);
    if (c.kind === BIPLANE) eye.set(c.x, c.y + 2.8, c.z);
    ring.position.set(eye.x + Math.sin(yaw) * flat * far, eye.y + Math.sin(c.gunPitch) * far, eye.z + Math.cos(yaw) * flat * far);
    ring.position.y = Math.max(ring.position.y, air.land(ring.position.x, ring.position.z) + .6);
    ring.material.color.setHex(target ? 0xffde39 : white);
    ring.quaternion.copy(camera.quaternion);
    ring.scale.setScalar(.024 * camera.position.distanceTo(ring.position) * (target ? 1.25 : 1));
  }

  return {
    fit, pose, draw, sight,
    dispose() {
      if (done) return;
      done = true;
      for (const r of racers) {
        if (r.rider && r.rider.parent !== r.m) {
          unseatPilot(r.m, r);
          r.fitted = null;
        }
        tidy(r);
      }
      for (const p of planes) {
        for (const o of [p.rig.root, p.field.root, p.chute.root, p.under]) o.removeFromParent();
        for (const o of [p.coat, p.rig, p.field, p.chute, p.scarf]) o.dispose();
      }
      ring.removeFromParent();
      ring.geometry.dispose();
      dot.geometry.dispose();
      ring.material.dispose();
      paint.dispose();
      arrows.dispose();
      ball.dispose();
      gloss.dispose();
    },
  };
}

// ---- The camera ------------------------------------------------------------

const target = new T.Vector3(), wish = new T.Vector3();
// A little farther back and higher than behind a kart, so the road below
// stays in the picture. It swings after the nose, and the horizon stays level
// through every bank, roll and loop.
export function flightCamera(cam, r, state, dt, rear, route) {
  const { pos, f } = r.shown.ground, gyro = r.craft?.kind === GYROCOPTER, falling = !!r.falling;
  const s = state.flight ??= { f: f.clone().setY(0).normalize(), y: pos.y, back: 10, up: 8, low: 0, blend: 0, from: cam.position.clone(), aim: null };
  s.f.lerp(f, 1 - Math.exp(-5.5 * dt)).setY(0).normalize();
  if (s.f.dot(f) < -.2) s.f.copy(f);
  s.y = damp(s.y, pos.y, 7, dt);
  s.y = clamp(s.y, pos.y - 3, pos.y + 3);
  const speed = clamp(r.v / 60, 0, 1.2);
  s.back = damp(s.back, falling ? 14.5 : (gyro ? 13.6 : 14.6) + 1.2 * speed, falling ? 5 : 3, dt);
  s.up = damp(s.up, falling ? 3.4 : gyro ? 8.2 : 8.4, falling ? 5 : 3, dt);
  s.low = damp(s.low, falling ? 0 : clamp((s.y - r.floorBelow) * .3, 0, 5), 2.5, dt);
  s.blend = Math.min(1, s.blend + dt / .7);
  const sign = rear ? -1 : 1, narrow = cam.aspect < .85 ? 1.22 : 1;
  wish.copy(pos).addScaledVector(s.f, -sign * s.back * narrow);
  wish.y = s.y + s.up * narrow;
  // Under a bridge or in a tunnel the camera ducks as well.
  const roof = route.airfield?.air.exact(wish.x, wish.z);
  if (roof && roof.under < Infinity && pos.y < roof.under) wish.y = Math.min(wish.y, roof.under - .7);
  const u = s.blend * s.blend * (3 - 2 * s.blend);
  cam.position.lerpVectors(s.from, wish, u);
  target.copy(pos).addScaledVector(s.f, sign * (falling ? 3 : 24));
  target.y = s.y + (falling ? 2.4 : 1.4 - s.low);
  cam.up.set(0, 1, 0);
  cam.lookAt(target);
  cam.fov = 60 + 7 * speed;
  cam.updateProjectionMatrix();
  cam.updateMatrixWorld();
}
