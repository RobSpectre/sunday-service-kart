// Run the browser race and both local split cameras without a server or GPU.
import assert from "node:assert/strict";
import { Group } from "three";
import { play } from "./race.js";
import { vehicle, names } from "./models.js";
import { cloudCarnival } from "./catalog.js";

const panels = [];
function element() {
  const children = [], selectors = new Map();
  return {
    children, dataset: {}, style: { setProperty() {} }, isConnected: true,
    classList: { add() {}, remove() {}, toggle() {} },
    setAttribute() {}, remove() { this.isConnected = false; },
    querySelector(selector) {
      if (selector === "#map") return null;
      if (!selectors.has(selector)) selectors.set(selector, element());
      return selectors.get(selector);
    },
    append(child) {
      if (child.className === "paint-panel") panels.push(child);
      children.push(child);
    },
    getContext() {
      // Only the panorama needs a raster context in this simulation.
      const ctx = { clearRect() {}, stroke() {}, beginPath() {}, arc() {}, fill() {} };
      if (this.width === 4096) Object.assign(ctx, {
        ellipse() {}, lineTo() {}, moveTo() {}, fillRect() {},
        createLinearGradient: () => ({ addColorStop() {} }),
      });
      return ctx;
    },
  };
}
let frame, now = 0;
Object.defineProperty(performance, "now", { value: () => now });
Object.assign(globalThis, {
  innerWidth: 1000, innerHeight: 640, devicePixelRatio: 1,
  Path2D: class { lineTo() {} closePath() {} },
  requestAnimationFrame(fn) { frame = fn; return 1; },
  cancelAnimationFrame() {},
  document: { ...element(), createElement: element, querySelectorAll: () => [] },
  window: new EventTarget(),
});
const models = names.map((_, id) => vehicle(id));
function key(code, type = "keydown") {
  window.dispatchEvent(Object.assign(new Event(type, { cancelable: true }), { code }));
}
function tap(code) {
  key(code);
  key(code, "keyup");
}
const renderer = {
  shadowMap: { enabled: false },
  render() {}, setViewport() {}, setScissor() {}, setScissorTest() {},
  getViewport() {}, getScissor() {}, getScissorTest() { return false; },
  getSize(out) { out.set(1000, 640); },
};

function lap(hz, split) {
  panels.length = 0;
  const game = play({
    renderer, models, where: cloudCarnival, who: 6,
    split: split ? { drivers: [6,7], devices: ["wasd", "arrows"], controls: () => "" } : undefined,
    plan: null, random: () => .25, shade: new Group(), beep() {},
  });
  assert.equal(panels.length, split ? 2 : 1);

  function run(seconds) {
    for (let i = 0; i < Math.round(hz * seconds); i++) frame(now += 1000/hz);
  }
  const hint = i => panels[i].children[3].textContent;
  if (split) key("ArrowDown");
  tap("KeyE");
  run(3.1);
  assert.match(hint(0), /Exit/, "A countdown tap does not dismount");
  key("KeyE");
  key("KeyD");
  run(.15);
  key("KeyD", "keyup");
  key("KeyE", "keyup");
  assert.doesNotMatch(hint(0), /Exit/, "Held E triggers only once across ticks");
  if (split) {
    assert.match(hint(0), /Take Gavin/);
    tap("KeyE");
    run(.1);
    assert.match(hint(0), /Exit/);
    assert.doesNotMatch(hint(1), /Exit/);
    assert.equal(panels[0].children[2].title, "Gavin's kart");
    run(1.6);
    assert.match(hint(1), /Exit/, "Displaced driver receives a spare");
    tap("Comma");
    run(.1);
    assert.doesNotMatch(hint(1), /Exit/);
    tap("Backspace");
    key("ArrowDown", "keyup");
    run(.1);
    assert.match(hint(1), /Exit/);
  } else {
    panels[0].children[3].onclick();
    run(.1);
    assert.match(hint(0), /Exit/, "Touch can re-enter");
  }
  const result = panels.map(panel => panel.children.map(child => [child.textContent, child.title]));
  game.dispose();
  return result;
}

lap(60, false);
assert.deepEqual(lap(20, true), lap(120, true));
console.log("Solo, touch, split kart swaps, spare recovery and fixed-tick input passed.");
