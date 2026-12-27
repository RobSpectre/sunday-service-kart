import { MathUtils } from "three";
import { give } from "./kart-ratings.js";
const { clamp } = MathUtils;

// Convert speed ratings into course metres once at each integration boundary.
// Input, race clocks, effects and pickup durations continue in real seconds.
export const paceScale = 0.9;

// Race progress uses horizontal metres, but the speedometer measures speed
// along the surface. Convert once per step, including the gradient of a cut.
export function followRoad(r, ground) {
  r.floor = ground.pos.y;
  r.grade = ground.grade;
  r.cross = ground.cross;
  r.run = 1 / Math.hypot(1, ground.grade);
}

// Speed is always positive. This is the way it carries the kart along the
// course, or past its own nose when it is out in a field.
export const way = r => r.reverse ? -1 : 1;

// Hard off the line, then a long pull to the same top speed. The average
// over the whole range matches a constant push.
export const punch = fraction => 1.6 - 0.98 * clamp(fraction, 0, 1);

export function shift(r, reverse) {
  r.reverse = reverse;
  r.slide = r.charge = r.level = 0;
}

// One pedal always slows the kart, the other drives it. Which is which
// depends on the way it is rolling. Both together hold it still.
export function drive(r, time, dt, gas, brake, limiter, accel, brakes) {
  if (!r.v && !gas !== !brake && !brake === !!r.reverse && !r.air && !r.rail) shift(r, !!brake);
  const power = r.reverse ? brake && !gas : gas && !brake;
  brake = !!(r.reverse ? gas : brake);
  gas = !!power;
  r.braking = brake;
  if (r.air && !r.hopping) return;
  const slope = way(r) * (r.grade || 0) * (r.run ?? 1);
  const pull = r.slide ? 2.5 + 1.5 * r.level : 0;
  const push = accel * punch(r.v / (r.topSpeed || limiter)) * (1 + 0.005 * (r.coins || 0)) + pull;
  const turbo = r.boost > time && !brake;
  const thrust = turbo
    ? Math.max(push, 30 + 1.35 * (r.boostSpeed - r.topSpeed))
    : push;
  const coasting = 4 + r.v * 0.091;
  const input = brake ? -brakes : gas || turbo ? thrust : -coasting;
  // Gravity changes the pull uphill and the braking distance downhill. The
  // limiter still applies, including any speed earned by charging a drift.
  const force = !gas && !turbo && !r.v ? 0 : input - 9.81 * slope;
  const before = r.v;
  const cap = Math.max(limiter, before - dt * (brake ? brakes : 29));
  r.v = clamp(before + force * dt, 0, cap);
  r.acceleration = (r.v - before) / dt;
}

// The camera waits for a committed change of direction. A dab of the brake,
// or rocking against a wall, never turns the view around.
export function watchDirection(r) {
  if (r.onFoot) r.backing = false;
  if (r.onFoot || !!r.reverse === !!r.backing || r.braking) r.swing = 0;
  else if (r.v > 2 && (r.swing = (r.swing || 0) + 1) >= (r.backing ? 12 : 24)) {
    r.backing = !!r.reverse;
    r.swing = 0;
  }
}

// One shared envelope for the lens, exhaust and engine on a drift release.
export function turboPulse(r, time) {
  const age = time - r.turboStart;
  return r.turboEnd > time &&
    r.boost > time &&
    !r.braking &&
    age >= 0 &&
    age < 0.44
    ? Math.sin((age * Math.PI) / 0.44) * (r.turboLevel / 4)
    : 0;
}

function roadVelocity(r) {
  return (
    paceScale * ((r.grade || 0) * way(r) * r.v * (r.run ?? 1) + (r.cross || 0) * (r.lateral || 0))
  );
}

// Tie the lateral hop to the same clock as the vertical launch. The
// projected touchdown time can still change with the ground underneath.
export const hopDuration = 0.28;
export function launchArc(r, time, hop, roll = false, shape = {}) {
  // Solve the initial impulse for each intended airtime. Raising gravity
  // alone would make the kart jump higher for the same duration.
  const {
    span = roll ? 0.62 : hop ? hopDuration : 0.84,
    lift = hop ? 0 : 1,
    gravity = hop && !roll ? 54 : 38,
  } = shape;
  const kick = (gravity * span) / 2 - lift / span;
  r.arc = {
    span,
    floor: r.floor ?? 0,
    tangent: roadVelocity(r),
    lift,
    kick,
    gravity,
  };
  r.air = span;
  r.jump = time;
  r.height = lift;
  r.driftLanding = false;
  r.hopping = hop;
  r.verticalSpeed = kick;
}

export function integrateArc(r, time) {
  const t = Math.max(0, time - r.jump);
  const { floor, tangent, lift, kick, gravity } = r.arc;
  // A steep flyover can fall away by more than a kart's entire jump.
  // Retain the takeoff tangent but soften the effect of changes in grade,
  // keeping crests exciting without swallowing the next corner or trick.
  const relief = 0.42;
  const deviation = floor + tangent * t - (r.floor ?? 0);
  const clearance = lift + (kick - 0.5 * gravity * t) * t + relief * deviation;
  r.verticalSpeed = kick - gravity * t + relief * (tangent - roadVelocity(r));
  r.height = Math.max(0, clearance);
  if (t > 0 && clearance <= 1e-6 && r.verticalSpeed < 0) {
    r.air = 0;
    r.impactSpeed = -r.verticalSpeed;
    r.verticalSpeed = 0;
    r.arc = null;
    return;
  }
  // Predict time to contact with the current tangent for the trick window.
  const vy = r.verticalSpeed;
  r.air = Math.max(
    0.001,
    (vy + Math.sqrt(vy * vy + 2 * gravity * r.height)) / gravity,
  );
}

// The lighter kart rocks harder on its springs.
function rock(r, impulse) {
  const bump = clamp(impulse * 0.032, -0.2, 0.2);
  if (Math.abs(r.bump || 0) < Math.abs(bump)) r.bump = bump;
}

// An elliptical contact patch lets the corners of two karts brush past
// instead of pushing them sideways at full force on a nose-to-tail tap.
export function contact(a, b, dt) {
  const gap = (a.d - b.d) / (a.cut?.ratio ?? 1);
  const lateral = a.x - b.x;
  const q = (lateral / 2.12) ** 2 + (gap / 3.26) ** 2;
  if (q >= 1) return;
  const side = Math.sign(lateral) || (a.id < b.id ? -1 : 1);
  const overlap = 2.12 * Math.sqrt(1 - (gap / 3.26) ** 2) - Math.abs(lateral);
  const amount = 1 - Math.exp(-18 * dt);
  const shift = side * overlap * amount * 0.5;
  const limit = a.cut ? 4 : 8.2, mine = give(a, b), yours = 2 - mine;
  a.x = clamp(a.x + shift * mine, -limit, limit);
  b.x = clamp(b.x - shift * yours, -limit, limit);
  const closing = Math.max(0, side * (b.lateral - a.lateral));
  const impulse = side * Math.min(4.5, closing * 0.54 + Math.abs(shift) * 2.8);
  // The more uneven the pair, the harder the light one is thrown.
  const hit = impulse * (1 + 1.2 * Math.abs(mine - 1));
  a.lateral += hit * mine;
  b.lateral -= hit * yours;
  rock(a, hit * mine);
  rock(b, -hit * yours);
  const closingSpeed = (way(b) * b.v - way(a) * a.v) * Math.sign(gap);
  if (closingSpeed > 0 && Math.abs(gap) > 1.6) {
    const transfer =
      Math.min(3.5, closingSpeed * 0.2) * amount * Math.sign(gap);
    a.v = clamp(a.v + way(a) * transfer * mine, 0, Math.max(a.v, a.topSpeed));
    b.v = clamp(b.v - way(b) * transfer * yours, 0, Math.max(b.v, b.topSpeed));
  }
}

// THREE's local +Z points down the road. The car can aim off-axis in a
// drift, so rotate the ground normal into that heading before pitch/roll.
export function alignKart(node, ground, steer, roll = 0) {
  const c = Math.cos(steer),
    s = Math.sin(steer);
  const grade = (ground.grade ?? 0) * c + (ground.cross ?? 0) * s;
  const bank = (ground.grade ?? 0) * s - (ground.cross ?? 0) * c;
  node.rotation.set(
    -Math.atan(grade),
    ground.yaw - steer,
    Math.atan2(bank, Math.hypot(1, grade)) + roll,
    "YXZ",
  );
}
