import { MathUtils, Vector3 } from "three";
import { drawItem, items, prizeKey, takeItem, MALLET, BALLOON, BARREL, PAD, STORM } from "./pickups.js";
import { boxFull, pickupRows, touching } from "./roadside-pickups.js";
import { drivingFrame } from "./free-drive.js";
import { itemEffects, moveProp } from "./item-effects.js";
import { moveRearItem } from "./rear-items.js";
import { boost } from "./driving.js";
import { advance } from "./routes.js";
import { names } from "./models.js";
import { stain, stopped } from "./kart-party.js";
import { canThrow, itemThrow, onApproach, throwKart } from "./crash.js";
import { ranking } from "./race-finish.js";

const { clamp } = MathUtils;
// A hop takes a crate along. Only a real jump sails over it.
export const crateReach = 1.6;
// Homing items never bother with these. A crash on the run-up to a star hoop
// would leave too little road to reach it.
function protectedKart(r, time) {
  return onApproach(r) || r.exploring || r.onFoot || stopped(r) ||
    r.shield > time || r.safeUntil > time || r.finished != null;
}

// Kart items throw rivals through the air. Only washable paint changes HP.
// Keep both slots with the driver through a kart swap.
function crash(r, type, time, push) {
  r.coins = Math.max(0, r.coins - 2);
  r.impact = time;
  r.impactItem = type;
  throwKart(r, time, itemThrow[type], push);
}

export function kartItems(scene, route, racers, players, seed, say, beep) {
  const { frame, wrap, length } = route;
  const me = players[0], objects = [];
  for (const r of racers) r.fate = seed;
  const loot = itemEffects(scene, route, me, false, players);
  let issued = 0, nextStorm = 20, flights = null;
  const { boxes } = pickupRows(route);
  const crates = (route.pads ?? []).filter(p => p.type === "crate").flatMap(({ d }) =>
    [-4, 0, 4].map(x => ({ d, x, cut: null, pos: frame(d, x).pos })));
  const placing = r => 1 + racers.filter(other => ranking(other, r) < 0).length;
  // Only for the last 40% of the field.
  function drawStorm(r, place, time) {
    if (issued >= 2 || time < nextStorm || r.recent?.includes(STORM) ||
        5 * (place - 1) < 3 * (racers.length - 1) ||
        racers.some(k => k.finished == null && (k.item === STORM || k.reserve?.item === STORM)) ||
        objects.some(o => o.type === STORM)) return false;
    // The desktop catch-up draw has a different phase for every driver.
    return (r.drawCount ?? 0) % 3 === prizeKey(seed, r.id, -1) % 3;
  }
  function deal(r, time, seat) {
    const place = placing(r), storm = drawStorm(r, place, time);
    if (!drawItem(r, seed, time, { place, racers: racers.length, storm })) return false;
    if (storm) issued++;
    if (!r.reserve) r.useAt = time + 1.8 + seat * .54;
    return true;
  }

  function pick(r, d, time, seat) {
    if (r.onFoot || stopped(r) || r.cut || r.rail || r.finished != null ||
        r.air > 0 && r.height > crateReach || r.reserve || Math.abs(r.x) >= 5.8) return false;
    if (!deal(r, time, seat)) return false;
    r.crate = { d, x: Math.round(r.x / 4) * 4 };
    return true;
  }

  // On foot, touch a roadside box or any road crate. Each refills in three
  // seconds, separately for every driver.
  function forage(r, time, seat) {
    if (!r.onFoot || r.air || r.finished != null || r.reserve || stopped(r)) return false;
    const taken = (r.boxes ??= new Map());
    const box = [...boxes, ...crates].find(row => touching(r, row) && boxFull(r, row, time));
    if (!box || !deal(r, time, seat)) return false;
    taken.set(box, time);
    if (crates.includes(box)) r.crate = { d: box.d, x: box.x };
    return true;
  }

  // A walker can throw any way they look, from anywhere off the road.
  function launchFrom(r) {
    if (!r.onFoot) return { d: r.d, x: r.x };
    const aim = r.cpu ? 0 : r.aim ?? 0;
    if (!r.exploring) return { d: r.d, x: r.x, aim };
    const { pos, f, side } = frame(r.d, 0, r.cut), here = drivingFrame(route, r);
    const dx = r.exploring.x - pos.x, dz = r.exploring.z - pos.z;
    const heading = Math.atan2(f.dot(here.side), f.dot(here.f));
    return { d: r.d + (dx * f.x + dz * f.z) * (r.cut?.ratio ?? 1), x: dx * side.x + dz * side.z, aim: aim - heading };
  }

  // Boosts turn into quick feet, and a shield still stops paint.
  function speedShoes(r, type, time) {
    const seconds = type === 3 ? 5 : type === 5 ? 4 : type === 9 ? 1.8 : type === 10 ? 8 : 0;
    if (!seconds) return false;
    r.sprint = { until: time + seconds, pace: type === 9 ? 2.2 : type === 10 ? 1.4 : 1.9 };
    if (type === 5) r.shield = time + 5;
    if (type === 10) r.magnet = time + 7;
    return true;
  }

  function use(r, time, discard = false) {
    if ((r.exploring && !r.onFoot) || stopped(r) || r.finished != null) return;
    const type = takeItem(r, time, discard);
    if (type == null) return;
    if (discard) {
      if (r === me) say("Dropped " + items[type], 350);
      return;
    }
    if (r.item != null) r.useAt = time + 1.13;
    loot.activate(r, type, time);
    if (players.includes(r)) beep(560 + type * 24, .12);
    if (r.onFoot && speedShoes(r, type, time)) return;
    const from = launchFrom(r);
    if (type === MALLET) {
      burst({ type, owner: r, d: from.d, x: from.x, cut: r.cut }, time, 7.6);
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
      r.bellCenter = drivingFrame(route, r).pos;
      const nearby = (o) =>
        r.cut === o.cut &&
        Math.abs(wrap(o.d - r.d + length / 2) - length / 2) <
          23 * (r.cut?.ratio || 1);
      for (let i = objects.length - 1; i >= 0; i--)
        if (nearby(objects[i])) clearObject(i);
      for (const target of racers) {
        if (target === r || !nearby(target) || !canThrow(target, time)) continue;
        crash(target, type, time, away(r, target));
        if (target === me) say("Cowbell!", 217);
      }
      return;
    }
    if (type === 3 || type === 5) {
      if (type === 5) r.shield = time + 5;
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
        d: from.d,
        x: from.x,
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
      if (r.onFoot && type !== 1 && type !== PAD && type !== STORM) {
        // Homing toys only need to know which way along the road to go.
        const straight = type === 0 || type === BALLOON || type === BARREL;
        obj.along = straight ? Math.cos(from.aim) : Math.cos(from.aim) < 0 ? -1 : 1;
        obj.across = straight ? Math.sin(from.aim) : 0;
      }
      if (type === 1 || type === PAD) {
        if (type === PAD) obj.expiry = time + 38;
        const offset = r.cut
          ? Math.min(route.wrap(r.d) - r.cut.start, 3 * r.cut.ratio)
          : 3;
        if (r.onFoot) {
          obj.d -= Math.cos(from.aim) * offset;
          obj.x -= Math.sin(from.aim) * 3;
        } else obj.d -= offset;
      }
      moveProp(obj, time, route);
      objects.push(obj);
    }
  }
  // A backward throw stops at the mouth of a shortcut.
  function travel(o, meters) {
    const along = meters * (o.along ?? 1);
    o.x += meters * (o.across ?? 0);
    if (along >= 0) advance(route, o, along, false);
    else o.d = Math.max(o.cut?.start ?? -Infinity, o.d + along * (o.cut?.ratio ?? 1));
  }
  function clearObject(index) {
    const { model } = objects.splice(index, 1)[0];
    model.removeFromParent();
  }
  const gap = (o, r) => Math.hypot((r.d - o.d) / (o.cut?.ratio || 1), r.x - o.x);
  function near(o, r, time, radius) {
    return r !== o.owner && r.cut === o.cut && canThrow(r, time) && gap(o, r) <= radius;
  }
  // Blasts throw everyone away from the middle.
  const away = (o, r) => ({ side: clamp((r.x - o.x) / 2.5, -1, 1), along: Math.sign(r.d - o.d) || 1 });
  function burst(o, time, radius) {
    loot.wave(o, radius, time);
    for (const r of racers) if (near(o, r, time, radius)) {
      crash(r, o.type, time, away(o, r));
      // Mallets and storms are dry. Paint is thickest near the middle.
      if (o.type === BALLOON || o.type === BARREL || o.type === PAD)
        stain(r, o.owner, o.model.position.clone(), gap(o, r) <= radius * .45 ? .62 : .38);
      if (r === me) say(items[o.type] + "!", 213);
    }
  }
  // A paint balloon that was dropped from the air lands as a thrown one does.
  function splat(owner, d, x, { x: px, y, z }, time) {
    burst({ type: BALLOON, owner, d, x, cut: null, model: { position: new Vector3(px, y, z) } }, time, 8);
  }
  function areaItem(o, time, dt) {
    const pad = o.type === PAD, storm = o.type === STORM, balloon = o.type === BALLOON;
    if (storm) {
      const lead = racers.filter(r => (r.flying || !r.onFoot && !r.exploring) && r.finished == null)
        .sort(ranking)[0];
      if (!lead) return true;
      o.lead = lead;
      o.d = lead.d;
      o.x = lead.x;
      o.cut = lead.cut;
    } else if (!pad) travel(o, o.speed * dt);
    moveProp(o, time, route);
    // A storm cloud is the one thing that reaches a leader who is flying.
    if (storm && o.lead.flying) {
      o.model.position.add(drivingFrame(route, o.lead).pos).sub(frame(o.d, o.x).pos);
      if (time >= o.expiry) flights?.hit(o.lead.craft, o.owner, { driver: 0, kart: 75 }, null, time);
    }
    if (pad && time >= o.expiry) return true;
    if (pad && time - o.start < .6) return false;
    if (time < o.expiry && (storm || !racers.some(r => near(o, r, time, balloon ? 2.7 : 3.35)))) return false;
    burst(o, time, pad ? 16 : storm ? 10 : balloon ? 12 : 14);
    return true;
  }
  function step(time, dt) {
    for (const r of racers) if (r.sprint?.until <= time) r.sprint = null;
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
              const gap = wrap((r.d - o.d) * Math.sign(o.along ?? 1));
              if (gap < nearest) {
                nearest = gap;
                goal = r.x;
              }
            }
          const reach = dt * (o.type === 4 ? 27 : 12);
          o.x += clamp(goal - o.x, -reach, reach);
        }
        travel(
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
        );
      }
      for (const r of racers) {
        if (r === o.owner || o.struck.has(r) || r.cut !== o.cut || !canThrow(r, time)) continue;
        const delta = wrap(r.d - o.d + length / 2) - length / 2;
        if (
          Math.abs(delta) < 2.2 &&
          Math.abs(r.x - o.x) <
            (mud ? 3.35 : o.type === 8 ? 2.76 : o.type === 7 ? 1.57 : 2.02)
        ) {
          // Off to the far side of whatever arrived, and over backwards when
          // it came from in front.
          const back = o.type === 11 || o.type === 12 || (o.along ?? 1) < 0;
          crash(r, o.type, time, { side: clamp((r.x - o.x) / 1.2 + (o.lane || 0) * .4, -1, 1), along: back ? -1 : 1 });
          o.struck.add(r);
          if (o.type !== 8) o.expiry = 0;
          if (r === me || o.owner === me)
            say(
              r === me ? items[o.type] + "!" : names[r.id] + " went flying!",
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
    pick, forage, use, step, splat,
    set flights(sky) { flights = sky; },
    draw: time => loot.draw(time, racers, objects),
    drawCrates: loot.drawCrates,
    dispose() {
      while (objects.length) clearObject(objects.length - 1);
      loot.dispose();
    },
  };
}
