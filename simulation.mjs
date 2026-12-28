import { play } from "./race.js";
import { gridSize } from "./starting-grid.js";
import { vehicle, names } from "./models.js";
import { cloudCarnival, pumpkinParade, localCups } from "./catalog.js";
import { Group } from "three";
import assert from "node:assert/strict";
// Use one virtual clock for play(), pause/resume and the frame callback.
// Counting model setup time in the first frame moved a high-five input by a
// physics tick on slower CI machines, despite the identical driving script.
let time = 0;
Object.defineProperty(performance, "now", {value: () => time});
// Repeatable rival speeds for the steering and pickup regression.
let seed = 42;
const random = () =>
  (seed = (Math.imul(1664525, seed) + 1013904223) >>> 0) / 4294967296;
const listeners = {},
  hud = {},
  paws = process.argv.includes("--paws"),
  labels = {
    "#hud": hud,
    "#partyStars": { setAttribute(key, value) { if (key === "data-tip") this.tip = value; } },
    "#pauseAssist": { append(button) { listeners.assist = button; } },
  };
globalThis.window = { addEventListener: (key, fn) => (listeners[key] = fn) };
globalThis.document = {
  querySelector: (sel) => (labels[sel] ??= { append() {} }),
  querySelectorAll: () => [],
  createElement: type => type === "button" ? { classList: new Set(), setAttribute() {} } : ({
    style: {},
    remove() {},
    getContext: () => ({
      clearRect() {},
      stroke() {},
      beginPath() {},
      arc() {},
      fill() {},
    }),
  }),
};
globalThis.Path2D = class {
  lineTo() {}
  closePath() {}
};
Object.assign(globalThis, {
  devicePixelRatio: 1,
  innerWidth: 1000,
  innerHeight: 650,
  cancelAnimationFrame() {},
  requestAnimationFrame: (fn) => (listeners.frame = fn),
});
const models = Array.from({ length: names.length }, (_, i) => vehicle(i));
for (const model of models)
  model.traverse((obj) => {
    if (obj.isMesh)
      assert.ok(
        obj.geometry.attributes.position.array.every(Number.isFinite),
        obj.geometry.type,
      );
  });
assert.deepEqual(names.slice(6), ["Callan", "Gavin", "Brian", "Nolan", "Ada", "Zelda"]);
let tags = 0, reference;
const compareRates = process.argv.includes("--rates");
const cc = Number(process.argv.find(arg => arg.startsWith("--cc="))?.slice(5) ?? 50);
assert.ok([50,100,200].includes(cc));
// Keep the old seeded race order and try both play styles on the bonus courses.
const tracks = localCups.flatMap(c => c.tracks).sort((a, b) => a - b);
const laps = compareRates
  ? [15, 30, 60, 90, 120, 144].map(hz=>({where:cloudCarnival,paint:true,hz}))
  : paws ? tracks.map(where=>({where,paint:true})) :
  tracks.flatMap(where => where === cloudCarnival || where === pumpkinParade
  ? [{ where, paint: false }, { where, paint: true }]
  : [{ where, paint: where % 2 === 1 }]);
for (const { where, paint, hz } of laps) {
  if (hz) seed=42;
  let result;
  const switches = [];
  const who = 6 + where % 4;
  const game = play({
    renderer: { render() {}, setSize() {}, setPixelRatio() {} },
    random, who, where, models, cc,
    shade: new Group(),
    beep() {},
    show(title, html, actions) { listeners.resume = actions.Resume; },
    onSteering: (seat, on) => switches.push([seat, on]),
    onFinish: (finish) => (result = finish),
  });
  // Hold from the first light for a normal start, then let steering assist
  // guide the kart. Pause clears inputs, so resume the throttle as well.
  const gas = () => listeners.keydown({ type: "keydown", code: "KeyW", preventDefault() {} });
  gas();
  if (paint) listeners.keydown({ type: "keydown", code: "ControlLeft", preventDefault() {} });
  const tryPause = where === cloudCarnival && !paint;
  let response=0, held="";
  const seenLaps = new Set();
  for (let j = 0; j < (hz ? hz*390 : 9500) && !result; j++) {
    if (tryPause && (j === 74 || j === 82)) {
      labels["#pause"].onclick();
      listeners.assist.onclick();
      listeners.resume();
      gas();
    }
    if (paws) {
      const tip=labels["#partyStars"].tip || "";
      if (tip.includes("High five")) {
        if (!held && ++response>=4) {
          held=tip.startsWith("◀")?"ArrowLeft":"ArrowRight";
          listeners.keydown({type:"keydown",code:held,preventDefault(){}});
        }
      } else {
        if (held) listeners.keyup({type:"keyup",code:held,preventDefault(){}});
        held="";
        response=0;
      }
    }
    listeners.frame((time += hz ? 1000/hz : paws ? 100 : 175));
    const lap = hud.innerHTML?.match(/Lap (\d)\/3/);
    if (lap) seenLaps.add(lap[1]);
  }
  if (tryPause) assert.deepEqual(switches, [[0, false], [0, true]]);
  assert.deepEqual([...seenLaps], ["1","2","3"]);
  assert.ok(result?.time > 0 && hud.innerHTML.includes("Lap 3/3"));
  assert.ok(hud.innerHTML.includes(cc + "cc"));
  assert.equal(new Set(result.ids).size, gridSize);
  assert.ok(names.slice(6, 10).every(name => result.order.includes(name)));
  assert.equal(result.ids[result.place - 1], who);
  if (!paint) assert.equal(result.tags, 0);
  if (paws) {
    assert.equal(result.scores[0].highFives,3,"High-five cues on course "+where);
    assert.equal(result.stars,6,"High five costs a star on course "+where);
    console.log(where, result.scores[0].highFives, "paws");
  }
  else {
    assert.equal(result.stars, paint ? 6 : 4, "Star count on course " + where);
    assert.equal(result.scores[0].mask, paint ? 0b111111 : 0b101101, "Missed station on course " + where);
  }
  tags += result.tags;
  if (hz) {
    const {driverTime,ids,scores,coins} = result;
    const race = {driverTime,ids,scores,coins};
    reference ??= race;
    assert.deepEqual(race,reference,"Race outcome changed at "+hz+" Hz");
    console.log(hz+" Hz");
  }
  console.log(where, names[who], result.time.toFixed(2), result.tags, "tags", result.stars, "stars");
  for (let j = 0; j < 10; j++) listeners.frame((time += 100));
  assert.ok(labels["#podium"].innerHTML.includes(result.order[0] + " wins!"));
  game.dispose();
}
assert.equal(tags, 0, "Holding the action button in a kart never fires paint");
