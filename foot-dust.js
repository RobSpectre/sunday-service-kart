import * as T from "three";
import { smoke, stream } from "./particles.js";
import { afoot, footSpeed, JOG } from "./footwork.js";

// Little puffs behind running feet, a long cloud behind a slide and a ring
// where somebody lands. One draw call for the whole field, and none at all
// while everybody is driving. Uses its own random numbers, never the race's.
const count = 160;

export function footDust(scene, route, racers) {
  const puffs = Array.from({ length: count }, () => ({ p: new T.Vector3(), v: new T.Vector3(), age: 1, life: 0, size: 0, tint: 0, thick: 0 }));
  const at = new T.Vector3(), f = new T.Vector3(), side = new T.Vector3();
  const seen = new Map(racers.map(r => [r, { step: 0, foot: 1, owed: 0, air: false, move: null }]));
  let clouds, cursor = 0, seed = 7, alive = false;
  const rand = () => (seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0) / 4294967296;

  function puff(tint, life, size, thick, across, along, up) {
    const a = puffs[cursor];
    cursor = (cursor + 1) % count;
    a.p.copy(at);
    a.v.copy(side).multiplyScalar(across).addScaledVector(f, along);
    a.v.y += up;
    Object.assign(a, { age: 0, life, size, tint, thick, spin: rand() * 6.28 });
    alive = true;
  }

  function kick(r, dt) {
    const s = seen.get(r), k = r.foot, ground = r.shown?.ground;
    if (!afoot(r) || !k || !ground || r.ejection) {
      s.air = false;
      s.move = null;
      return;
    }
    f.copy(ground.f);
    side.copy(ground.side);
    const loose = r.exploring ? !r.exploring.paved : Math.abs(r.x) > (r.cut ? 3.35 : 6.65) ||
      r.surface === "dirt" || r.surface === "gravel";
    const tint = loose ? 0xe2b67c : 0xdfe6f2, speed = footSpeed(r);
    const x = speed ? k.across / speed : 0, d = speed ? k.along / speed : 1;
    const place = (back, out) => at.copy(r.base.position).addScaledVector(side, -x * back + d * out)
      .addScaledVector(f, -d * back - x * out);
    if (k.air !== s.air || k.move !== s.move) {
      const landed = s.air && !k.air, n = landed ? 5 + Math.round(k.impact * .5) : k.move || k.air ? 7 : 3;
      for (let i = 0; i < n; i++) {
        const a = turnOf(i / n), out = landed ? 2 + k.impact * .22 : 2.2;
        place(0, 0);
        at.y += r.shown.height * (k.air ? 0 : 1) + .12;
        puff(tint, .34 + .2 * rand(), .3 + .16 * rand(), .5, Math.sin(a) * out, Math.cos(a) * out - (landed ? 0 : 2 * d), .7 + rand());
      }
      s.air = k.air;
      s.move = k.move;
    }
    if (k.air) return;
    if (k.move) {
      s.owed += dt * (k.move === "slide" ? 60 : 26);
      for (; s.owed >= 1; s.owed--) {
        place(.2 + .5 * rand(), .5 * (rand() - .5));
        at.y += r.shown.height + .14;
        puff(tint, .42 + .3 * rand(), .28 + .24 * rand(), .55, (x * .3 + 1.6 * (rand() - .5)) * speed * .3, d * speed * .3, .8 + 1.2 * rand());
      }
      return;
    }
    // One puff for each footfall, bigger at a full run.
    const step = Math.floor(k.phase / Math.PI + .5);
    if (step === s.step || speed < 3) return;
    s.step = step;
    s.foot *= -1;
    const fast = Math.max(0, (speed - JOG) / 5);
    for (let i = 0; i < 1 + Math.round(fast * 2); i++) {
      place(.35, .23 * s.foot);
      at.y += r.shown.height + .1;
      puff(tint, .28 + .2 * rand(), .17 + .13 * fast + .1 * rand(), .3 + .16 * fast, (rand() - .5) * 1.6, -d * (1 + rand()), .7 + rand());
    }
  }

  return {
    draw(time, dt) {
      if (dt > 0) for (const r of racers) kick(r, Math.min(dt, .1));
      if (!alive) return;
      clouds ??= stream(scene, false, count);
      alive = false;
      for (const a of puffs) {
        if (a.age >= a.life) continue;
        a.age += dt;
        if (a.age >= a.life) continue;
        alive = true;
        const u = a.age / a.life, drag = Math.exp(-3.5 * dt);
        a.v.multiplyScalar(drag);
        a.p.addScaledVector(a.v, dt);
        const size = a.size * (.55 + 1.5 * Math.sqrt(u));
        clouds.put(smoke, a.p, null, size, size, a.tint, a.thick * (1 - u) * (1 - .5 * u), a.spin);
      }
      clouds.commit();
    },
    dispose() { clouds?.dispose(); clouds = null; alive = false; },
  };
}
const turnOf = u => 2 * Math.PI * u;
