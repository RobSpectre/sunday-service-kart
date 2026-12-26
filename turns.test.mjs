import assert from "node:assert/strict";
import { familyRound, awardResults } from "./turns.js";

const drivers = [6,7,8,9];
for (const ids of [[], [3], [4,4], [1,2,3,4,5], [0,12], [null,0]]) {
  assert.throws(() => familyRound({drivers:ids}), RangeError);
}
let seed = 0;
const round = familyRound({drivers, where:20}, () => ++seed/10);
drivers.reverse();
assert.deepEqual(round.drivers, [6,7,8,9]);
round.finish({id:9});
assert.equal(round.seat,0);
for (const [i,id] of round.drivers.entries()) {
  assert.equal(round.seat,i);
  assert.deepEqual(Array.from({length:6}, round.pace()), [0.1,0.2,0.3,0.4,0.5,0.6]);
  const score = {id, time:[46.801,46.803,47.1,48][i], tags:[4,1,9,9][i], stars:[4,5,6,4][i]};
  round.finish(score);
  round.finish(score);
  assert.equal(round.seat,i+1);
}
assert.deepEqual(awardResults(round.results).map(r=>[r.fast,r.paint,r.star]), [
  [true,false,false],[true,false,false],[false,true,true],[false,true,false],
]);
assert.deepEqual(awardResults([{time:39,tags:0,stars:0}]).map(r=>[r.fast,r.paint,r.star]), [[true,false,false]]);
round.replay();
assert.equal(round.seat,0);
assert.equal(round.pace()(),0.1);
console.log("Take turns order, retries, fair pacing and shared awards passed.");
