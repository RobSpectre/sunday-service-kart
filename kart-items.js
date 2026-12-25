import { MathUtils } from "three";
import { drawItem, items, takeItem, MALLET, BALLOON, BARREL, PAD, STORM } from "./pickups.js";
import { itemEffects, moveProp } from "./item-effects.js";
import { moveRearItem } from "./rear-items.js";
import { boost } from "./driving.js";
import { advance } from "./routes.js";
import { names } from "./models.js";
import { stopped } from "./kart-party.js";
import { RAMP } from "./block-party.js";
import { ranking } from "./race-finish.js";

const { clamp } = MathUtils;
function protectedKart(r, time) {
  // A spin on the run-up leaves too little speed to reach the star hoop.
  const approach = r.nextStation?.type === RAMP && r.nextStation.d - r.d < 40;
  return approach || r.exploring || r.onFoot || stopped(r) ||
    r.shield > time || r.safeUntil > time || r.finished != null;
}

// Kart items spin and slow rivals as in the original race. Only washable
// paint changes HP. Keep both slots with the driver through a kart swap.
function spin(r, type, time, duration, keep) {
  r.coins = Math.max(0, r.coins - 2);
  r.hit = time + duration;
  r.impact = time;
  r.impactItem = type;
  r.boost = 0;
  r.v *= keep;
}

export function kartItems(scene, route, racers, players, seed, say, beep) {
  const { frame, wrap, length } = route;
  const me = players[0], objects = [];
  const loot = itemEffects(scene, route, me, false, players);
  let issued = 0, nextStorm = 20;
  function drawStorm(r, time) {
    if (issued >= 2 || time < nextStorm || r.lastItem === STORM ||
        racers.filter(other => ranking(other, r) < 0).length < 3 ||
        racers.some(k => k.finished == null && (k.item === STORM || k.reserve?.item === STORM)) ||
        objects.some(o => o.type === STORM)) return false;
    // The desktop catch-up draw has a different phase for every driver.
    let key = seed ^ Math.imul(r.id + 1, 0x9e3779b9) ^ Math.imul(-1, 0xb5297a4d);
    key = Math.imul(key ^ key >>> 16, 0x85ebca6b);
    key = Math.imul(key ^ key >>> 13, 0xc2b2ae35);
    return (r.drawCount ?? 0) % 3 === ((key ^ key >>> 16) >>> 0) % 3;
  }

  function pick(r, d, time, seat) {
    if (r.onFoot || stopped(r) || r.cut || r.air || r.rail || r.finished != null ||
        r.reserve || Math.abs(r.x) >= 5.8) return false;
    const storm = drawStorm(r, time);
    if (!drawItem(r, seed, time, storm)) return false;
    if (storm) issued++;
    r.crate = { d, x: Math.round(r.x / 4) * 4 };
    if (!r.reserve) r.useAt = time + 1.8 + seat * .54;
    return true;
  }

  function use(r, time, discard = false) {
    if (r.onFoot || r.exploring || stopped(r) || r.finished != null) return;
    const type = takeItem(r, time, discard);
    if (type == null) return;
    if (discard) {
      if (r === me) say("Dropped " + items[type], 350);
      return;
    }
    if (r.item != null) r.useAt = time + 1.13;
    loot.activate(r, type, time);
    if (players.includes(r)) beep(560 + type * 24, .12);
    if (type === MALLET) {
      burst({ type, owner: r, d: r.d, x: r.x, cut: r.cut }, time, 7.6, .79, .43);
      return;
    }
    if (type === 9) {
      boost(r, time, 50, 0.96);
      return;
    }
    if (type === 10) {
      r.magnet = time + 7;
      return;
    }
    if (type === 6) {
      r.bellTime = time;
      r.bellCenter = frame(r.d, r.x, r.cut).pos;
      const nearby = (o) =>
        r.cut === o.cut &&
        Math.abs(wrap(o.d - r.d + length / 2) - length / 2) <
          23 * (r.cut?.ratio || 1);
      for (let i = objects.length - 1; i >= 0; i--)
        if (nearby(objects[i])) clearObject(i);
      for (const target of racers) {
        if (
          target === r ||
          !nearby(target) ||
          protectedKart(target, time) ||
          target.air
        )
          continue;
        spin(target, type, time, .74, .57);
        if (target === me) say("Cowbell!", 217);
      }
      return;
    }
    if (type === 3 || type === 5) {
      if (type === 5) {
        r.shield = time + 5;
        r.hit = 0;
      }
      boost(r, time, type === 5 ? 57 : 53, type === 5 ? 5 : 2.45);
      if (r === me) say(type === 5 ? "Invincible!" : "Cider boost!");
      return;
    }
    for (const lane of type === 7 ? [-1, 0, 1] : [0]) {
      const model = loot.model(type === 1 ? "puddle" : type);
      scene.add(model);
      const obj = {
        model,
        type,
        owner: r,
        cut: r.cut,
        d: r.d,
        x: r.x,
        lane,
        start: time,
        struck: new Set(),
        expiry: time + (type === 1 ? 23 : type === 7 ? 3.5 : 5),
      };
      if (type === BALLOON || type === BARREL) {
        obj.speed = r.v + (type === BARREL ? 25 : 19);
        obj.expiry = time + (type === BARREL ? 1.04 : .92);
      } else if (type === STORM) {
        nextStorm = time + 45;
        obj.expiry = time + 2.85;
        obj.origin = frame(r.d, r.x, r.cut).pos;
      }
      if (type === 1 || type === PAD) {
        if (type === PAD) obj.expiry = time + 38;
        const offset = r.cut
          ? Math.min(route.wrap(r.d) - r.cut.start, 3 * r.cut.ratio)
          : 3;
        obj.d -= offset;
      }
      moveProp(obj, time, route);
      objects.push(obj);
    }
  }
  function clearObject(index) {
    const { model } = objects.splice(index, 1)[0];
    model.removeFromParent();
  }
  function near(o, r, time, radius) {
    return r !== o.owner && r.cut === o.cut && !protectedKart(r, time) &&
      !r.air && !r.rail && !r.ramp && !(r.hit > time) &&
      Math.hypot((r.d - o.d) / (o.cut?.ratio || 1), r.x - o.x) <= radius;
  }
  function burst(o, time, radius, duration, keep) {
    loot.wave(o, radius, time);
    for (const r of racers) if (near(o, r, time, radius)) {
      spin(r, o.type, time, duration, keep);
      if (r === me) say(items[o.type] + "!", 213);
    }
  }
  function areaItem(o, time, dt) {
    const pad = o.type === PAD, storm = o.type === STORM, balloon = o.type === BALLOON;
    if (storm) {
      const lead = racers.filter(r => !r.onFoot && !r.exploring && r.finished == null)
        .sort(ranking)[0];
      if (!lead) return true;
      o.d = lead.d;
      o.x = lead.x;
      o.cut = lead.cut;
    } else if (!pad) advance(route, o, o.speed * dt, false);
    moveProp(o, time, route);
    if (pad && time >= o.expiry) return true;
    if (pad && time - o.start < .6) return false;
    if (time < o.expiry && (storm || !racers.some(r => near(o, r, time, balloon ? 2.7 : 3.35)))) return false;
    burst(o, time, pad ? 16 : storm ? 10 : balloon ? 12 : 14,
      storm ? 1.28 : balloon ? .92 : .8, storm ? .16 : .32);
    return true;
  }
  function step(time, dt) {
    for (let j = objects.length - 1; j >= 0; j--) {
      const o = objects[j],
        mud = o.type === 1;
      if (o.type >= BALLOON) {
        if (areaItem(o, time, dt)) clearObject(j);
        continue;
      }
      if (o.type === 11 || o.type === 12) {
        moveRearItem(o, racers, route, time, dt);
      } else if (!mud) {
        if (o.type === 7 || o.type === 8) {
          const limit = o.cut ? 3.7 : 6.7;
          if (o.type === 8)
            o.x = limit * 0.83 * Math.sin((time - o.start) * 4.6);
          else o.x = clamp(o.x + o.lane * dt * 7.4, -limit, limit);
        }
        if (o.type === 2 || o.type === 4) {
          let nearest = Infinity,
            goal = o.x;
          for (const r of racers)
            if (r !== o.owner && r.cut === o.cut && !protectedKart(r, time)) {
              const gap = wrap(r.d - o.d);
              if (gap < nearest) {
                nearest = gap;
                goal = r.x;
              }
            }
          const reach = dt * (o.type === 4 ? 27 : 12);
          o.x += clamp(goal - o.x, -reach, reach);
        }
        advance(
          route,
          o,
          dt *
            (o.type === 4
              ? 114
              : o.type === 7
                ? 117
                : o.type === 8
                  ? 108
                  : o.type === 0
                    ? 101
                    : 94),
          false,
        );
      }
      for (const r of racers) {
        if (
          r === o.owner ||
          o.struck.has(r) ||
          r.hit > time ||
          r.cut !== o.cut ||
          protectedKart(r, time) ||
          r.air > 0 ||
          r.rail
        )
          continue;
        const delta = wrap(r.d - o.d + length / 2) - length / 2;
        if (
          Math.abs(delta) < 2.2 &&
          Math.abs(r.x - o.x) <
            (mud ? 3.35 : o.type === 8 ? 2.76 : o.type === 7 ? 1.57 : 2.02)
        ) {
          spin(r, o.type, time, mud ? 1.7 : 1.18, .32);
          o.struck.add(r);
          if (o.type !== 8) o.expiry = 0;
          if (r === me || o.owner === me)
            say(
              r === me ? items[o.type] + " spin!" : names[r.id] + " stalled!",
              156,
            );
          if (o.type !== 8) break;
        }
      }
      if (time >= o.expiry) {
        clearObject(j);
        continue;
      }
      moveProp(o, time, route);
    }
  }

  return {
    pick, use, step,
    draw: time => loot.draw(time, racers, objects),
    drawCrates: loot.drawCrates,
    dispose() {
      while (objects.length) clearObject(objects.length - 1);
      loot.dispose();
    },
  };
}
