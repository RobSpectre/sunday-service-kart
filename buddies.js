import * as T from "three";
import { buddyModel, buddyNames } from "./buddy-art.js";
export { buddyNames };

// Camera layers 27–30 are private to the four seats. A parade uses layer
// zero again so the whole crew can celebrate in a single shot.
const { clamp, smoothstep, degToRad } = T.MathUtils;
const { sin, cos, PI } = Math;
const cycle = PI * 2;

// This is a visual attachment. It never changes collision, scoring or input.
// Call after aiming the owner's camera, or without a camera on the parade lap.
export function createBuddy(racer, id) {
  if (!Number.isInteger(id) || id < 0 || id >= buddyNames.length) return null;
  const model = buddyModel(id);
  const joint = name => model.getObjectByName(name);
  const left = joint("wingL"), right = joint("wingR"), tail = joint("tail");
  const eyes = joint("eyes"), happy = joint("happy"), flash = joint("glints");
  const normal = new T.Vector3(), view = new T.Vector3(), inv = new T.Quaternion();
  const seat = racer.count ?? 0;
  const delay = id * 1.37 + seat * .61;
  const amplitude = [.43, .31, .42, .105][id];
  const tempo = [1.18, .86, .96, .73][id];
  const scale = [.56, .56, .62, .65][id];
  let last, previous = 0, airborne = false, layer, side = 1;
  let collected = -10, lifted = -10, beat = delay;
  racer.base.add(model);
  flash.visible = happy.visible = false;

  function update(time, stars = 0, camera) {
    const parade = racer.parade != null;
    const finish = parade || racer.finished != null;
    const pace = clamp((racer.v ?? 0) / 45, 0, 1);
    const nowAir = racer.air > 0;
    const dt = last == null ? 0 : clamp(time - last, 0, .1);
    last = time;
    if (stars > previous) collected = time;
    if (nowAir && !airborne) lifted = time;
    previous = stars;
    airborne = nowAir;

    const targetLayer = !parade && camera ? 27 + seat : 0;
    if (layer !== targetLayer) {
      layer = targetLayer;
      model.traverse(node => node.layers.set(layer));
    }
    camera?.layers.enable(layer);

    // Use race time throughout so pausing preserves the pose. Integrating the
    // wing phase avoids a phase jump while the kart is picking up speed.
    const pulse = sin(PI * clamp((time - collected) / .91, 0, 1));
    const hop = smoothstep(time - lifted, 0, .68);
    const cue = parade && racer.victory?.pet;
    const joy = cue ? cue[4] * .01 : finish ? .74 + .26*sin(7*time + delay) : pulse;
    const sway = sin(3.66*time + delay);
    beat += dt * tempo * (7 + 8*pace + 6*joy);
    const flap = .045 + amplitude * sin(beat) + (cue ? degToRad(cue[3]) : joy * .33);
    const bank = .08*sway - .11*(racer.turn || 0);
    const dance = finish && !cue ? .19*sin(8*time + delay) : 0;
    left.rotation.set(0, -.13*cos(beat), -flap + dance);
    right.rotation.set(0, .13*cos(beat), flap + dance);
    tail.rotation.set(.25*cos(beat*.49), .43*sway, dance);
    if (id === 3) tail.scale.setScalar(.89 + .14*sin(beat) + .21*joy);
    flash.visible = joy > .12;
    flash.scale.setScalar(.69 + .45*joy);
    flash.rotation.z = .31*sin(time*5.5 + delay);
    happy.visible = joy > .62;
    eyes.visible = !happy.visible;
    eyes.scale.y = 1 - .94 * Math.max(0, cos(time*1.71 + delay))**240;

    // Fly beside the driver, with a small trailing offset. Work in a flat
    // camera frame to keep the buddy upright through flips and steep banks.
    const height = 1.77 + (racer.height || 0) + .102*sway + .236*joy + .23*sin(hop*PI)
      + (cue ? cue[1] * .01 : 0);
    // Beside the wings of an aircraft instead of inside them.
    const wide = racer.flying ? 1 : 0;
    const trail = .31 + .36*pace;
    let size = scale, room = 1;
    if (camera && !parade) {
      normal.set(0,0,1).applyQuaternion(camera.quaternion);
      normal.y = 0;
      normal.normalize();
      view.copy(racer.base.position).sub(camera.position);
      view.y += height;
      view.applyQuaternion(inv.copy(camera.quaternion).invert());
      const half = (-view.z - trail) * Math.tan(degToRad(camera.fov)/2);
      const edge = half * camera.aspect;
      // On a narrow phone, tuck the pet onto the side with room. Hysteresis
      // avoids side swapping as the camera settles back on the centre line.
      if (side*view.x > .41 && edge - side*view.x < 2.24) side *= -1;
      // Leave space for the wide wings and star glints throughout a roll.
      // Bring the pet closer as well as shrinking it on a narrow screen.
      room = clamp((edge - side*view.x - 1.48) / 1.46, 0, 1);
      size *= room * smoothstep(half, 1.21, 2.84);
    } else {
      side = 1;
      normal.set(0,0,parade ? 1 : -1).applyQuaternion(racer.base.quaternion);
      normal.y = 0;
      normal.normalize();
    }
    model.visible = size > .055;
    const offset = side * (1.48 + room*(.34 + .073*cos(time*2 + delay) + .095*joy)
      + (cue ? cue[0] * .01 : 0));
    const beside = offset + side*wide*2.9;
    model.position.set(normal.x*trail + normal.z*beside, height + wide*2.2, normal.z*trail - normal.x*beside);
    inv.copy(racer.base.quaternion).invert();
    model.position.applyQuaternion(inv);
    model.rotation.set(-.227 + .061*sway - .115*joy,
      Math.atan2(normal.x,normal.z) - side*(.324 + .156*cos(2*time + delay)),
      bank + dance + side*cycle*hop + (cue ? degToRad(cue[2]) : 0), "YXZ");
    model.quaternion.premultiply(inv);
    model.scale.setScalar(size * (1 + .117*joy));
  }
  function dispose() {
    model.removeFromParent();
    let material;
    model.traverse(node => {
      if (!node.isMesh) return;
      node.geometry.dispose();
      material = node.material;
    });
    material.dispose();
  }
  return { model, update, dispose };
}
