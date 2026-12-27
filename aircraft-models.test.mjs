// The aircraft as both games draw them: sound geometry, named parts, a small
// far level, and the same points on the C# side.
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import * as T from "three";
import {
  BIPLANE, GYROCOPTER, aircraftModel, aircraftPark, aircraftPoints, aircraftRig, airfieldModel, airfieldRig, fieldSize,
  hangPose, parachuteModel, parachuteRig, pilotPose, scarfRig, seatPilot, unseatPilot,
} from "./aircraft-models.js";

function measure(root) {
  const box = new T.Box3(), names = new Set();
  let triangles = 0;
  root.updateMatrixWorld(true);
  root.traverse(o => {
    if (o.name && o !== root) names.add(o.name);
    if (!o.isMesh) return;
    const { position, normal } = o.geometry.attributes;
    for (const { array } of [position, normal]) assert.ok(array.every(Number.isFinite), "bad vertex in " + o.geometry.type);
    triangles += (o.geometry.index?.count ?? position.count) / 3;
    box.expandByObject(o);
  });
  return { box, names, triangles };
}
const draws = root => {
  let n = 0;
  root.traverseVisible(o => { if (o.isMesh) n++; });
  return n;
};

for (const kind of [BIPLANE, GYROCOPTER]) {
  const { span, height, length, muzzles, drop } = aircraftPoints[kind];
  const levels = [0, 1, 2].map(level => measure(aircraftModel(kind, level)));
  assert.ok(levels[0].triangles < 60000 && levels[1].triangles < 28000 && levels[2].triangles < 4500, levels.map(l => l.triangles).join());
  for (const name of ["seat", "prop", "rudder", "elevator", "wheels", "balloon", ...(kind ? ["rotor", "gun", "nosewheel"] : ["aileronL", "aileronR"])])
    for (const l of levels) assert.ok(l.names.has(name), name);
  for (const { box } of levels) {
    // The published sizes hold for every level, and the wheels touch the ground.
    const size = box.getSize(new T.Vector3());
    assert.ok(abs(box.min.y) < .06, "wheels at " + box.min.y);
    assert.ok(size.x <= span + .2 && size.x > span * .8 && box.max.y < height + .8 && size.z < length + .8, [...size].join());
  }

  const rig = aircraftRig(kind);
  rig.tint(0x24dfff);
  rig.pose({ spin: 1, rotor: 2, roll: .4, pace: 1, x: 1, y: -1, yaw: .4, pitch: -.3 });
  assert.ok(draws(rig.root) <= 16);
  rig.show(59);
  assert.equal(rig.distant, false);
  rig.show(61);
  assert.equal(rig.distant, true);
  rig.pose({ pace: 1 });
  assert.ok(draws(rig.root) <= 2, "two draws in the distance, blades at full speed");
  rig.show(55);
  assert.equal(rig.distant, true, "no flicker around the change");
  rig.show(51);
  assert.equal(rig.distant, false);
  // One aircraft at rest leaves the blades of the other alone.
  const other = aircraftRig(kind), clear = r => r.root.children.filter(o => o.isMesh && o.material.transparent).map(o => o.material.opacity);
  rig.pose({ pace: 1 });
  other.pose({ pace: 0 });
  assert.ok(clear(rig).length && clear(rig).every(v => v === 1));
  other.dispose();

  // A right turn points the rudder right (-X), raises the right aileron and lowers the left.
  rig.pose({ x: 1 });
  const edge = part => new T.Vector3(0, 0, -.3).applyEuler(part.rotation);
  assert.ok(edge(rig.parts.rudder).x < 0);
  if (kind === BIPLANE) assert.ok(edge(rig.parts.aileronR).y > 0 && edge(rig.parts.aileronL).y < 0);
  rig.pose({ y: 1 });
  assert.ok(edge(rig.parts.elevator).y > 0, "climbing raises the elevator");
  rig.pose({ yaw: .5, pitch: .4 });
  const shot = rig.muzzle(0);
  if (kind === GYROCOPTER) assert.ok(shot.x < -.4 && shot.y > .8, "the chin gun turns with the aim");
  else assert.deepEqual(rig.muzzle(0).toArray(), muzzles[0]);
  assert.ok(drop[1] < 1);

  // Standing on its wheels, nothing sinks into the ground.
  const { pitch, y } = aircraftPark[kind], parked = aircraftModel(kind, 1);
  parked.rotation.x = pitch;
  parked.position.y = y;
  const { box } = measure(parked);
  assert.ok(abs(box.min.y) < .07, "parked at " + box.min.y);

  // Both hands and the head go along, and come back.
  const m = new T.Group(), part = x => { const g = new T.Group(); g.position.x = x; m.add(g); return g; };
  const limb = x => Object.assign(part(x), { side: Math.sign(x), shin: new T.Group() });
  const pilot = { rider: part(0), head: part(0), arms: [limb(-.4), limb(.4)], legs: [limb(-.2), limb(.2)], neckOffset: new T.Vector3(0, .17, .03) };
  seatPilot(rig, pilot);
  pilotPose(pilot, 1, .5, .5, 1);
  assert.equal(pilot.rider.parent, rig.seat);
  assert.ok(pilot.legs.every(leg => !leg.visible));
  unseatPilot(m, pilot);
  hangPose(pilot, 1);
  assert.ok([pilot.rider, pilot.head, ...pilot.arms, ...pilot.legs].every(o => o.parent === m));
  assert.ok(pilot.legs.every(leg => leg.visible));
  rig.dispose();

  // The spot follows the ground and stays inside its published size.
  const flat = measure(airfieldModel(kind)), away = measure(airfieldModel(kind, 2));
  assert.ok(away.triangles < 1500 && flat.triangles < 9000);
  for (const { box } of [flat, away]) {
    const size = box.getSize(new T.Vector3());
    assert.ok(size.x <= fieldSize[kind][0] + 2 && size.z <= fieldSize[kind][1] + 1.5, [...size].join());
  }
  const slope = (x, z) => .1 * x - .05 * z, field = airfieldRig(kind, false, slope), plain = airfieldRig(kind);
  const [bent, level] = [field, plain].map(f => f.root.children[0].children.find(o => o.isMesh).geometry.attributes.position);
  for (let i = 0; i < bent.count; i += 97)
    assert.ok(abs(bent.getY(i) - level.getY(i) - slope(bent.getX(i), bent.getZ(i))) < 1e-5);
  field.pose(1);
  field.show(100);
  assert.equal(draws(field.root), 1, "one draw per spot in the distance");
  field.dispose();
  plain.dispose();
}

const chute = parachuteRig();
chute.pose(0);
assert.equal(chute.root.visible, false);
chute.pose(1, .1, .1);
assert.ok(chute.root.visible && measure(parachuteModel()).triangles < 4000);
const scarf = scarfRig();
for (const speed of [0, 1]) {
  scarf.wave(2, speed);
  scarf.root.children[1].geometry.computeBoundingBox();
  const { box } = measure(scarf.root);
  assert.ok(speed ? box.min.z < -1.4 : box.min.y < -1.2, "the scarf hangs at rest and streams in flight");
}

// KartArtAircraft.cs has X mirrored and must agree with the table above.
const source = readFileSync(new URL("./UnityClient/Assets/Scripts/KartArtAircraft.cs", import.meta.url), "utf8");
const numbers = name => {
  const line = source.match(new RegExp(name + " = \\{([\\s\\S]*?)\\};"))[1].replace(/Vector3/g, "");
  return line.match(/-?[\d.]+(?=f?\b)/g).map(Number);
};
const unity = p => p.flatMap(([x, y, z]) => [x ? -x : 0, y, z]);
// The desktop biplane has its lasers in pods under the wings. The browser
// edition keeps its paintball guns behind the propeller.
const pods = [[-2.45, 1.06, 2.3], [2.45, 1.06, 2.3]];
assert.deepEqual(numbers("MuzzlesAt"), unity(aircraftPoints.flatMap((p, kind) => [...(kind === BIPLANE ? pods : p.muzzles)].reverse())));
assert.deepEqual(numbers("DropAt"), unity(aircraftPoints.map(p => p.drop)));
assert.deepEqual(numbers("SmokeAt"), unity(aircraftPoints.map(p => p.smoke[0])));
const [, pivots, scarves] = source.match(/PivotAt = \{([^}]*)\}, ScarfLength = \{([^}]*)\}/);
assert.deepEqual(pivots.split(",").map(parseFloat), aircraftPoints.map(p => p.pivot));
assert.deepEqual(scarves.split(",").map(parseFloat), aircraftPoints.map(p => p.scarf));
function abs(v) { return Math.abs(v); }
console.log("Aircraft models passed.");
