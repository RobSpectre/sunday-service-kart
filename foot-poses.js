import * as T from "three";
import { JOG, ROLL, RUN, SLIDE, strideRate } from "./footwork.js";

// Runner poses, drawn from footwork.js. Nothing here feeds back into the race.
const { lerp, smoothstep, clamp } = T.MathUtils;
const turn = 2 * Math.PI;
const hips = .78, sideOn = .75;
const angle = (from, to, t) => from + Math.atan2(Math.sin(to - from), Math.cos(to - from)) * t;
const pivot = new T.Vector3(), up = new T.Vector3(0, 1, 0), grip = new T.Quaternion();
// An arm on the sights sits just above level.
const level = new T.Quaternion().setFromAxisAngle(new T.Vector3(1, 0, 0), -.06), raise = level.clone().invert();

// One set of joints per pose, blended as plain numbers. Left is +x in the
// frame of the driver, who faces +z. Negative thighs swing forward.
const joints = ["pitch", "bank", "height", "pivot", "ahead", "squash", "nod",
  "thighA", "shinA", "spreadA", "thighB", "shinB", "spreadB", "twist",
  "armA", "outA", "reachA", "armB", "outB", "reachB"];
const pose = set => ({ ...Object.fromEntries(joints.map(j => [j, 0])), height: hips, pivot: hips, reachA: 1, reachB: 1, ...set });
const poses = {
  stand: pose({ shinA: .05, spreadA: .06, shinB: .05, spreadB: .06, outA: .12, outB: .12 }),
  hop: pose({ spreadA: .16, spreadB: .16, outA: 1.38, outB: 1.38, reachA: 1.12, reachB: 1.12 }),
  plane: pose({ pitch: 1.28, height: hips + .45, nod: -.95,
    thighA: .12, shinA: .12, spreadA: .1, thighB: .3, shinB: .5, spreadB: .1,
    armA: .1, outA: 1.42, reachA: 1.35, armB: .1, outB: 1.42, reachB: 1.35 }),
  somersault: pose({ height: 1.35, pivot: 1.5, nod: .7,
    thighA: -2, shinA: 2.2, spreadA: .12, thighB: -2, shinB: 2.2, spreadB: .12,
    armA: .7, outA: -.45, reachA: .85, armB: .7, outB: -.45, reachB: .85 }),
  star: pose({ nod: -.25, spreadA: .95, spreadB: .95,
    armA: -.5, outA: 1.45, reachA: 1.25, armB: -.5, outB: 1.45, reachB: 1.25 }),
  // Heel first with one knee up, braced on the hand behind.
  slide: pose({ bank: .14, height: .42, ahead: .34, nod: .86,
    thighA: .02, shinA: .04, spreadA: .05, thighB: -1.02, shinB: 1.5, spreadB: .16,
    armA: -.35, outA: .75, reachA: 1.05, armB: 3.2, outB: .42, reachB: 1.12 }),
  // Chin in, knees up, once round over the shoulder.
  roll: pose({ pivot: 1.5, nod: .75,
    thighA: -2.05, shinA: 2.3, spreadA: .12, thighB: -1.9, shinB: 2.2, spreadB: .12,
    armA: .75, outA: -.55, reachA: .8, armB: .75, outB: -.55, reachB: .8 }),
};
const showOffs = [poses.plane, poses.somersault, poses.star];
const base = pose(), move = pose();
// Whole turns on top of the pose.
let spinPitch = 0, spinYaw = 0;
function copy(to, from) {
  for (const j of joints) to[j] = from[j];
}
function blend(to, amount) {
  for (const j of joints) base[j] = lerp(base[j], to[j], amount);
}

function stand(r, time) {
  const breath = Math.sin(time * 3 + r.id * 1.9);
  copy(base, poses.stand);
  base.height += .012 * breath;
  base.armA = base.armB = 1.06 + .05 * breath;
}

// Lean in, lift the knees and pump the arms, more of each as the run builds.
function run(speed, phase, along, across, armed) {
  const go = clamp(speed / 6, 0, 1), fast = clamp((speed - JOG) / (RUN - JOG), 0, 1);
  const s = Math.sin(phase), c = Math.cos(phase);
  const swing = .82 + .36 * fast, lean = .13 + .2 * fast;
  const heel = .32 + 1.42 * (.55 + .45 * fast);
  move.pitch = lean * along;
  move.bank = lean * .8 * across;
  move.height = hips + .02 + (.13 + .09 * fast) * s * s - .04 * fast;
  move.pivot = hips;
  move.ahead = .1 * fast;
  move.squash = 0;
  move.nod = -.75 * lean * along + .05 * s * s;
  move.thighA = -swing * s - .18 * fast - lean;
  move.thighB = swing * s - .18 * fast - lean;
  move.shinA = .22 + heel * Math.max(0, c);
  move.shinB = .22 + heel * Math.max(0, -c);
  move.spreadA = move.spreadB = 0;
  move.twist = .16 * s;
  move.armA = armed ? -.06 - lean : .86 + (.72 + .3 * fast) * s;
  move.armB = .86 - (.72 + .3 * fast) * s;
  move.outA = armed ? 0 : .1;
  move.outB = .1;
  move.reachA = 1;
  move.reachB = 1 - .1 * fast;
  blend(move, go);
}

// A hop tucks the knees with both arms out. Hold on for the big one and every
// driver has their own: an aeroplane, a somersault or a twirling star.
function leap(r, f, height, lift) {
  const rise = clamp(lift / 12, -1, 1), top = 1 - Math.abs(rise);
  copy(move, poses.hop);
  move.pitch = .06 - .14 * rise;
  move.squash = -.09 * Math.max(0, rise);
  move.nod = -.1 - .18 * rise;
  move.thighA = -.75 - .5 * top;
  move.shinA = .9 + .5 * top;
  move.thighB = -.35 - .5 * top;
  move.shinB = 1.1 + .5 * top;
  move.armA = move.armB = -.35 * top;
  blend(move, smoothstep(height, 0, .7));
  if (f.big) {
    const own = showOffs[r.id % 3], round = turn * smoothstep(-lift, -7, 9);
    if (own === poses.somersault) spinPitch = round;
    if (own === poses.star) spinYaw = round;
    blend(own, smoothstep(-lift, -7, -3) * (1 - smoothstep(-lift, 6, 11)));
  }
}

function slide(u) {
  copy(move, poses.slide);
  move.pitch = -1.02 + .05 * Math.sin(u * 26) * (1 - u);
}

function roll(u) {
  const over = Math.sin(Math.PI * u);
  copy(move, poses.roll);
  move.bank = -.42 * over;
  move.height = .98 + .26 * over;
}

export function runningPose(r, shown, dt = 0) {
  const f = r.foot, { m, head } = r;
  const seen = r.gait ??= { look: null, clock: 0 };
  seen.clock += dt;
  const armed = !!r.marker && !r.returning;
  const speed = f ? Math.hypot(f.across, f.along) : r.walking ? JOG : 0;
  // Interpolate between fixed ticks, as displayPose does for the position.
  const lag = shown.lag ?? 0;
  const heading = speed > 1 ? Math.atan2(f?.across ?? 0, f?.along ?? 1) : null;
  // Face the sights with a blaster or a prize in hand, or whenever somebody
  // aims. Otherwise face the way they run.
  const goal = armed || r.item != null || r.aim || heading == null && seen.look == null ? r.aim || 0 : heading ?? seen.look;
  seen.look = seen.look == null || r.aim ? goal : angle(seen.look, goal, 1 - Math.exp(-(armed ? 30 : 16) * dt));

  // Running away from the sights, the legs turn or go backwards.
  let legs = heading == null ? 0 : angle(0, heading - seen.look, 1), way = 1;
  if (Math.abs(legs) > 1.75) {
    legs = angle(0, legs + Math.PI, 1);
    way = -1;
  }
  stand(r, seen.clock);
  const phase = (f ? f.phase - (f.air || f.move ? 0 : lag * speed * strideRate(f)) : shown.travel * 1.48);
  const toward = heading == null ? 0 : heading - seen.look;
  if (speed > .3 && !f?.air) run(speed, way * phase, Math.cos(toward), Math.sin(toward), armed);
  spinPitch = spinYaw = 0;
  if (f?.air) leap(r, f, shown.height, f.lift + 30 * lag);
  let look = seen.look;
  if (f?.move) {
    const age = Math.max(0, f.age - lag), span = f.move === "roll" ? ROLL : SLIDE;
    const u = clamp(age / span, 0, 1);
    const ease = smoothstep(age, 0, .09) * (1 - smoothstep(age, span - .11, span));
    if (f.move === "roll") {
      roll(u);
      spinPitch = turn * smoothstep(u, .02, .96);
    } else slide(u);
    blend(move, ease);
    // Side-on in a slide, so the legs show past the head from behind.
    look = angle(look, Math.atan2(f.dirX, f.dirD) - (f.move === "slide" ? sideOn : 0), ease);
    legs *= 1 - ease;
  } else if (f && !f.air && f.landed < .24) {
    // Knees soak up the landing.
    const give = Math.sin(Math.PI * f.landed / .24) * Math.min(1, f.impact / 13);
    base.squash += .15 * give;
    base.height -= .16 * give;
    base.thighA -= .75 * give;
    base.thighB -= .75 * give;
    base.shinA += 1.3 * give;
    base.shinB += 1.3 * give;
    base.outA += .5 * give;
    base.outB += .5 * give;
  }
  r.runner = base;
  m.scale.set(1 + .5 * base.squash, 1 - base.squash, 1 + .5 * base.squash);
  m.rotation.set(base.pitch + spinPitch, -look + spinYaw, base.bank, "YXZ");
  pivot.set(0, base.pivot, 0).multiply(m.scale).applyQuaternion(m.quaternion);
  const c = Math.cos(look), s = Math.sin(look);
  m.position.set(-pivot.x - base.ahead * s, shown.height + base.height + .02 - pivot.y, -pivot.z + base.ahead * c);
  for (const leg of r.legs) {
    const a = leg.side > 0;
    leg.rotation.set(a ? base.thighA : base.thighB, -legs - base.twist, (a ? 1 : -1) * (a ? base.spreadA : base.spreadB), "YXZ");
    leg.shin.rotation.x = a ? base.shinA : base.shinB;
  }
  for (const arm of r.arms) {
    const a = arm.side > 0;
    arm.scale.z = a ? base.reachA : base.reachB;
    arm.rotation.set(a ? base.armA : base.armB, (a ? 1 : -1) * (a ? base.outA : base.outB), 0, "YXZ");
    // Whatever the rest of the body does, the blaster stays on the sights.
    if (a && armed && f?.move !== "roll")
      arm.quaternion.copy(m.quaternion).invert().multiply(grip.setFromAxisAngle(up, -seen.look)).multiply(level);
  }
  head.rotation.x += base.nod;
  if (f?.move === "roll") {
    const tuck = Math.sin(Math.PI * clamp(f.age / ROLL, 0, 1));
    head.position.y -= .24 * tuck;
    head.position.z += .16 * tuck;
  }
}

// The blaster follows the hand that holds it. Its barrel is modelled along x.
const barrel = new T.Quaternion().setFromAxisAngle(up, -Math.PI / 2);
export function steady(r, prop) {
  const arm = r.onFoot && r.runner && r.arms.find(a => a.side > 0);
  if (arm) {
    grip.copy(arm.quaternion).multiply(raise);
    prop.position.sub(arm.position).applyQuaternion(grip).add(arm.position);
    prop.quaternion.copy(grip).multiply(barrel);
  } else prop.quaternion.copy(barrel);
}
