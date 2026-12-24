import assert from "node:assert/strict";
import { Group, Vector3 } from "three";
import { paintballs } from "./paintballs.js";
import { crew, names, startingGrid } from "./models.js";

assert.deepEqual(crew.map(id => names[id]), ["Callan", "Gavin", "Brian", "Nolan"]);
for (const seats of [[6], [1, 9], [2, 0, 8], [9, 8, 7, 6]]) {
  const grid = startingGrid(seats);
  assert.deepEqual(grid.slice(0, seats.length), seats);
  assert.equal(new Set(grid).size, 6);
  assert.ok(crew.every(id => grid.includes(id)));
}

const scene = new Group();
const route = { frame: (d, x) => ({ pos: new Vector3(x, 0, d) }) };
const racer = (id, d) => ({
  id, d, base: new Group(), v: 22, x: 0, cut: null, height: 0, boost: 0, coins: 5,
});
const owner = racer(6, 0), other = racer(7, 15);
const match = paintballs(scene, route, [owner, other], owner, () => {});
const before = { ...other };
let tick = 0;
function advance(frames) {
  for (let i = 0; i < frames; ++i) match.step(++tick / 60, 1 / 60);
}

match.shoot(owner, 0);
advance(1);
assert.equal(owner.tags, 0, "A paintball has to reach the other kart first");
assert.ok(scene.children[0].position.z > 0);
match.shoot(owner, 0.1);
advance(25);
assert.equal(owner.tags, 1, "The cooldown prevents duplicate tags");
assert.ok(owner.boost > tick / 60 && owner.v > 22);
assert.deepEqual(other, before, "A splash must leave the other kart unchanged");

advance(1);
match.shoot(owner, tick / 60);
advance(60);
assert.equal(owner.tags, 2);
assert.equal(scene.children.length, 0, "Splashes clear after a tag");
for (const changes of [{ cut: 1 }, { cut: null, finished: 2 }]) {
  Object.assign(other, changes);
  match.shoot(owner, tick / 60);
  advance(90);
  assert.equal(owner.tags, 2, "Skip racers on another fork or across the finish");
  assert.equal(scene.children.length, 0, "Missed paintballs expire too");
}
owner.finished = tick / 60;
match.shoot(owner, owner.finished);
assert.equal(scene.children.length, 0);
match.dispose();
console.log("Costume grid, paintball flight, cooldown, boosts and harmless splashes passed.");
