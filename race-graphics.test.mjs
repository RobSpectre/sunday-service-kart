import assert from "node:assert/strict";
import { graphicsTier, renderBudget, adaptiveResolution } from "./race-graphics.js";
const fast = { cores: 12, memory: 8, edge: 16384 };
for (const hardware of [{cores: 2}, {memory: 2}, {edge: 4096}])
  assert.equal(graphicsTier("Auto", {...fast, ...hardware}, 1), "Performance");
assert.equal(graphicsTier("Auto", fast, 1), "Quality");
assert.equal(graphicsTier("Auto", {...fast, touch: true}, 1), "Balanced");
assert.equal(graphicsTier("Auto", fast, 2), "Balanced");
assert.equal(graphicsTier("Auto", fast, 4), "Performance");
assert.equal(graphicsTier("Balanced", fast, 1), "Balanced");
for (const [width, height, dpr] of [[320,568,3], [1366,768,1], [1920,1080,2], [3840,2160,1], [7680,4320,2], [12000,512,1]]) {
  for (const [tier, budget] of [["Performance",921600], ["Balanced",2073600], ["Quality",3686400]]) {
    for (const seats of [1,2,3,4]) {
      let last = Infinity;
      for (let step = 0; step < 6; step++) {
        const { ratio, shadow } = renderBudget(tier,seats,width,height,dpr,4096,step);
        assert.ok(ratio > 0 && ratio <= last && ratio <= dpr);
        assert.ok(Math.max(width,height)*ratio <= 4096);
        assert.ok(width*height*ratio*ratio <= budget + 0.01);
        if (seats > 1 || tier === "Performance") assert.equal(shadow, 0);
        last = ratio;
      }
    }
  }
}
const auto = adaptiveResolution();
const feed = (n, ms) => { for (let i=0;i<n;i++) auto.sample(ms); };
feed(25, 34); feed(2, 410); feed(120, 16); feed(1, 2500);
assert.equal(auto.step, 0);
feed(60, 50);
assert.equal(auto.step, 2);
auto.reset();
feed(500, 16);
assert.equal(auto.step, 2);
feed(45, 16);
assert.equal(auto.step, 1);
feed(1000, 45);
assert.equal(auto.step, 5);
const split = renderBudget("Performance", 4, 1920, 1080, 1, 8192, auto.step);
assert.equal(split.ratio, .5);
auto.setLimit(split.limit);
feed(1000, 45);
assert.equal(auto.step, 2);
auto.setLimit(renderBudget("Performance", 4, 640, 360, 1, 4096).limit);
feed(1000, 45);
assert.equal(auto.step, 0);
console.log("Resolution budgets, split-screen, sustained pressure and recovery passed.");
