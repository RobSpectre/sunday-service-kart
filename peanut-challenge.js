// Authored shoulder positions in course metres. These stretches are clear
// of forks, ramp lips, block stations and the finish on all six-block layouts.
const shoulders = new Map([[0, 2514], [10, 1555], [21, 1270]]);
export const windup = .85;
export const spinTime = .64;
export const shout = "Let him have it, boys!";

export function peanutSite(where) {
  const d = shoulders.get(where);
  if (d == null) return null;
  // Cover the assisted line on these bends. Leave the right lane wide open.
  const targets = [0, -2.55, -5.1].map((x, i) => ({
    d: d - 12 + 4 * i, x, delay: .045 * i, flight: .53 - .025 * i,
  }));
  return { d, x: 8.85, targets };
}

export function peanutChallenge(where, network, onShout) {
  const site = peanutSite(where);
  if (!site || (network && network.peanutEnabled !== true)) return null;
  // One windup and one opportunity per chassis. A takeover cannot reset
  // the obstacle, and a faster CPU cannot consume another player's volley.
  const attempts = new Map();
  let shouted = false;
  function step(r, oldD, oldX, time, local) {
    if (r.onFoot || r.finished != null || r.cut || r.d < site.d - 162 ||
        oldD > site.d || r.d < oldD || !r.driverHP || !r.kart.hp) return;
    let attempt = attempts.get(r.kart);
    if (!attempt) {
      // Leave time for the windup and flight even on a boosted approach.
      if (r.d > site.d || r.d < site.d - Math.min(162, Math.max(99, 36 + 1.42 * r.v))) return;
      attempt = { release: time + windup, hit: null, passed: false, warned: false };
      attempts.set(r.kart, attempt);
    }
    if (attempt.passed || attempt.hit != null) return;
    if (local && !attempt.warned) {
      attempt.warned = true;
      r.kartNote = shout;
      r.noteUntil = time + 1.65;
      if (!shouted) {
        shouted = true;
        onShout();
      }
    }
    if (r.d >= site.d) attempt.passed = true;
    if (r.air || r.ramp || r.rail || r.height > .3 || r.hit > time) return;
    for (const target of site.targets) {
      if (time < attempt.release + target.delay + target.flight) continue;
      // Sweep the whole tick, including steering, against the landed nut.
      // The longitudinal radius includes the nose and tail of the kart.
      const dx = (r.x - oldX) / 1.48, dz = (r.d - oldD) / 1.95;
      const x = (target.x - oldX) / 1.48, z = (target.d - oldD) / 1.95;
      const t = Math.min(1, Math.max(0, (x * dx + z * dz) / (dx * dx + dz * dz || 1)));
      if ((x - t * dx) ** 2 + (z - t * dz) ** 2 > 1) continue;
      attempt.hit = time;
      r.v *= .66;
      if (local) {
        r.kartNote = "Peanut spin!";
        r.noteUntil = time + .86;
      }
      break;
    }
  }
  function turn(r, time) {
    if (r.onFoot || r.finished != null) return 0;
    const hit = attempts.get(r.kart)?.hit;
    if (hit == null || time > hit + spinTime) return 0;
    const u = Math.max(0, Math.min(1, (time - hit) / spinTime));
    return Math.PI * 2 * u * u * (3 - 2 * u);
  }
  return { site, step, turn, attempt: r => attempts.get(r.kart) };
}
