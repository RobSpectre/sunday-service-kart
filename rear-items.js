// Follow the same branch as the shooter, then leave it at the entrance.
// Distance is measured on the road, including shortcuts that compress lap progress.
export function moveRearItem(item, racers, route, time, dt) {
  const speed = item.type === 11 ? 47 : 36;
  let step = dt * speed;
  if (item.cut) {
    const { start, ratio, lane } = item.cut;
    const left = Math.max(0, (route.wrap(item.d) - start) / ratio);
    // A pumpkin can still hit a shortcut wall on the frame it rejoins the
    // wide road. Resolve the two pieces in their own lane coordinates.
    const inside = Math.min(step, left);
    item.d -= inside * ratio;
    if (inside > 0) steer(item, racers, route, time, inside / speed);
    if (step + 1e-8 < left) return;
    item.x += lane;
    item.cut = null;
    step -= inside;
  }
  item.d -= step;
  steer(item, racers, route, time, step / speed);
}

function steer(item, racers, route, time, dt) {
  const edge = item.cut ? 3.3 : 6.4;
  // A kart riding the shoulder can launch from outside the playable lane.
  item.x = Math.max(-edge, Math.min(edge, item.x));
  if (item.type === 11) {
    let target = item.x,
      nearest = 165;
    for (const kart of racers) {
      if (
        kart === item.owner ||
        kart.cut !== item.cut ||
        kart.finished != null || kart.onFoot || kart.ejection || kart.safeUntil > time ||
        kart.shield > time
      )
        continue;
      const gap = route.wrap(item.d - kart.d) / (item.cut?.ratio || 1);
      if (gap < nearest) {
        nearest = gap;
        target = kart.x;
      }
    }
    item.x += Math.max(-dt * 14, Math.min(dt * 14, target - item.x));
  } else {
    // Roll diagonally towards the centre at launch and ricochet off each edge.
    item.side ??= item.x > 0 ? -1 : 1;
    item.x += item.side * 10.8 * dt;
    if (Math.abs(item.x) >= edge) {
      item.side = -Math.sign(item.x);
      item.x = -item.side * (edge * 2 - Math.abs(item.x));
    }
  }
  item.x = Math.max(-edge, Math.min(edge, item.x));
}
