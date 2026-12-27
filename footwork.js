// Running, jumping, sliding and rolling for anyone out of the kart. All of it
// advances on the fixed race tick from the same input bits in every game.
// kart-party.js moves the runner and foot-poses.js draws the result.

// Metres and seconds. The run builds by itself while the driver keeps moving.
export const JOG = 9, RUN = 14, RUN_UP = .5;
export const SLIDE = 36 / 60, ROLL = 28 / 60, GUARD = .35;
export const SLIDE_REFILL = 1, ROLL_REFILL = 84 / 60;
// Held, a jump clears a parked kart. Let go early for a hop.
export const LEAP = 2.4;
const gravity = 30, kick = Math.sqrt(2 * gravity * LEAP), letGo = 5;
const rollLength = 6.6;
// How long a press made a moment too early still counts.
const patience = .25;

// The same one-tick presses as in the kart. Both side hops at once is a slide,
// the trick modifier without a hop is a roll.
export const JUMP = 1, SLIDE_PRESS = 6, ROLL_PRESS = 16;
export const pressed = action => (action & 6) === SLIDE_PRESS ? "slide"
  : action & 7 ? "jump" : action & ROLL_PRESS ? "roll" : null;

// Out of the kart and on their own two feet. Pilots and anyone under a
// parachute are out as well, but aircraft.js moves those.
export const afoot = r => !!r.onFoot && !r.flying && !r.falling;

const feet = r => r.foot ??= {
  across: 0, along: 0, pace: 0, phase: 0,
  air: false, lift: 0, cut: false, big: false, landed: 9, impact: 0,
  move: null, age: 0, from: 0, dirX: 0, dirD: 1,
  slideIn: 0, rollIn: 0, next: null, wait: 0, swerve: 0, cue: null, dodged: false,
};

// The first part of a dodge roll, when paint and items miss.
export const dodging = r => r.foot?.move === "roll" && r.foot.age < GUARD - 1e-6;
export const sliding = r => r.foot?.move === "slide";
export const rolling = r => r.foot?.move === "roll";
export const leaping = r => !!r.foot?.air;
// Paint flies at chest height, so it passes over anyone lying down.
export const evading = r => dodging(r) || sliding(r) && r.foot.age < SLIDE - .08;
export const footSpeed = r => r.foot ? Math.hypot(r.foot.across, r.foot.along) : 0;
// From 0, just used, to 1, ready again.
export const slideReady = r => 1 - (r.foot?.slideIn ?? 0) / SLIDE_REFILL;
export const rollReady = r => 1 - (r.foot?.rollIn ?? 0) / ROLL_REFILL;

// Boosts turn into quick feet. They add to the run instead of multiplying it.
const shoes = r => 1 + .6 * ((r.sprint?.pace ?? 1) - 1);

function ask(f, move) {
  f.next = move;
  f.wait = patience;
}

// A computer driver rolls away from paint, to the given side.
export function startle(r, side) {
  const f = feet(r);
  if (f.air || f.move || f.rollIn > 0) return;
  ask(f, "roll");
  f.swerve = side;
}

function begin(r, f, move, side, forward) {
  const push = Math.hypot(side, forward), speed = footSpeed(r);
  f.next = null;
  f.move = move;
  f.age = 0;
  f.cue = move;
  f.dodged = false;
  // A slide carries on the way the driver was going. A roll goes where they
  // push. Either one goes up the road when there is nothing to go by.
  if (move === "slide" && speed > 3) {
    f.dirX = f.across / speed;
    f.dirD = f.along / speed;
  } else if (push > .2) {
    f.dirX = side / push;
    f.dirD = forward / push;
  } else {
    f.dirX = 0;
    f.dirD = 1;
  }
  if (move === "slide") {
    f.from = Math.min(24, Math.max(17, speed + 5)) * Math.max(1, .8 * shoes(r));
    f.slideIn = SLIDE_REFILL;
  } else {
    if (f.swerve) {
      const x = f.dirX + 1.4 * f.swerve, n = Math.hypot(x, f.dirD);
      f.dirX = x / n;
      f.dirD /= n;
      f.swerve = 0;
    }
    f.rollIn = ROLL_REFILL;
  }
}

function spring(f) {
  f.air = true;
  f.cut = f.big = false;
  // Uphill on a ramp the climb adds to the jump.
  f.lift += kick;
  f.move = f.next = null;
  f.cue = "jump";
}

// Push off, tumble over the shoulder and plant the feet. A slide spends its
// quick start on friction.
function glide(r, f, side, dt) {
  const roll = f.move === "roll", u = Math.min(1, f.age / (roll ? ROLL : SLIDE));
  let speed;
  if (roll) speed = rollLength / ROLL * (1.3 - .6 * u) * shoes(r);
  else {
    speed = 5 + (f.from - 5) * (1 - u) * (1 - .5 * u);
    // Lean to bend the slide a little.
    const x = f.dirX + side * f.dirD * dt, d = f.dirD - side * f.dirX * dt, n = Math.hypot(x, d);
    f.dirX = x / n;
    f.dirD = d / n;
  }
  f.across = f.dirX * speed;
  f.along = f.dirD * speed;
}

function run(r, f, side, forward, dt) {
  const push = Math.hypot(side, forward), n = Math.max(1, push);
  const x = side / n, d = forward / n;
  if (push < .05) f.pace = Math.max(0, f.pace - 4 * dt);
  // Turning right round starts the run-up again.
  else if (f.across * x + f.along * d < 0) f.pace = 0;
  else if (!f.air) f.pace = push > .7 ? Math.min(1, f.pace + dt / RUN_UP) : Math.max(0, f.pace - 2 * dt);
  const speed = (JOG + (RUN - JOG) * f.pace) * shoes(r);
  // Quick on the ground, floaty in the air. A jump keeps going by itself.
  const grip = (!f.air ? 130 : push < .05 ? 7 : 30) * dt;
  const dx = x * speed - f.across, dd = d * speed - f.along, gap = Math.hypot(dx, dd);
  const k = gap > grip ? grip / gap : 1;
  f.across += dx * k;
  f.along += dd * k;
}

// A ramp is something to run up and leap from, but never a wall.
export function rampHeight(r, route) {
  if (r.cut || r.exploring || !route.pads) return 0;
  for (const p of route.pads) {
    if (p.type === "crate" || Math.abs(r.x - p.x) > (p.type === "rail" ? 1.3 : 2.6)) continue;
    const on = r.d - p.d;
    if (on > 0 && on < 6) return r.height > .16 * on - .4 ? .16 * on : 0;
  }
  return 0;
}

function rise(r, f, ramp, held, dt) {
  if (!f.air) {
    if (ramp >= r.height - .3) {
      f.lift = ramp ? Math.max(0, .16 * f.along) : 0;
      r.height = ramp;
      return;
    }
    // Run off the end of a ramp.
    f.air = f.cut = true;
    f.big = false;
    if (f.move === "slide") f.move = null;
  }
  if (!held) f.cut = true;
  // Held this long, it is the big one. Only the pose needs to know.
  if (!f.cut && f.lift < 7) f.big = true;
  const before = f.lift;
  f.lift -= gravity * (f.cut && f.lift > 0 ? letGo : 1) * dt;
  r.height += (before + f.lift) / 2 * dt;
  if (r.height > ramp || f.lift > 0) return;
  r.height = ramp;
  f.impact = -f.lift;
  f.lift = f.landed = 0;
  f.air = false;
  f.cue = "land";
}

// One tick on foot. Returns metres across and along for kart-party.js to walk.
const moved = [0, 0];
export function stepFeet(r, dt, side, forward, action = 0, held = false, ramp = 0) {
  const f = feet(r), move = pressed(action);
  f.cue = null;
  f.landed += dt;
  f.slideIn = Math.max(0, f.slideIn - dt);
  f.rollIn = Math.max(0, f.rollIn - dt);
  if (f.move) {
    f.age += dt;
    if (f.age >= (f.move === "roll" ? ROLL : SLIDE) - 1e-6) {
      // Come out of a roll already running. A slide has to pick up again.
      f.pace = f.move === "roll" ? 1 : 0;
      f.move = null;
      f.landed = 0;
      f.impact = 6;
    }
  }
  if (move) {
    if (move === "roll") f.swerve = 0;
    ask(f, move);
  }
  if (f.next) {
    // A press in the air waits for the ground. Jump gets out of a slide, and
    // so does a roll. A roll always finishes.
    if (!f.air && f.move !== "roll") {
      if (f.next === "jump") spring(f);
      else if (f.next === "slide" ? !f.move && !f.slideIn : !f.rollIn) begin(r, f, f.next, side, forward);
    }
    if (f.next && !(f.air && f.next !== "jump") && (f.wait -= dt) <= 0) f.next = null;
  }
  if (f.move) glide(r, f, side, dt);
  else run(r, f, side, forward, dt);
  rise(r, f, ramp, held, dt);
  moved[0] = f.across * dt;
  moved[1] = f.along * dt;
  const meters = Math.hypot(moved[0], moved[1]);
  // Longer strides at full speed, so the legs never blur.
  if (!f.air && !f.move) f.phase += meters * strideRate(f);
  return moved;
}
export const strideRate = f => 1.48 - .5 * Math.min(1, Math.max(0, (Math.hypot(f.across, f.along) - JOG) / (RUN - JOG)));

// Across the line the race takes over, but whoever is in the air still lands
// and whoever is rolling still gets up.
export function coast(r, dt) {
  const f = feet(r);
  f.next = null;
  stepFeet(r, dt, 0, 1);
}

// How a shot was dodged, once for each move.
export function dodged(r) {
  if (!evading(r) || r.foot.dodged) return null;
  r.foot.dodged = true;
  return r.foot.move === "roll" ? "Dodged!" : "Slid under!";
}
