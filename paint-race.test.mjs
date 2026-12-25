// Run the browser race and both local split cameras without a server or GPU.
import assert from "node:assert/strict";
import { Group } from "three";
import { play } from "./race.js";
import { vehicle, names } from "./models.js";
import { cloudCarnival } from "./catalog.js";
import { aimBits, readAim, readPressure } from "./foot-aim.js";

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

// Reproduce a remote player's stick aim without a socket. The extra bits
// must never leak into steering, a jump, or the compatibility signal.
for (let i = 0; i < 128; i++) {
  const bits = aimBits(i * Math.PI / 64) | 1 << 23 | 91 << 15 | 4;
  assert.ok(bits >= 0 && bits < 2**31);
  assert.equal(bits & (1 << 14), 0);
  assert.equal(readPressure(bits), 91 / 255);
  assert.equal(readAim(bits), i * Math.PI / 64);
}
{
  const queue = Array.from({length: 192}, (_, tick) => {
    const board = tick === 184 ? 32 << 5 : 0;
    return [board, board | (1 << 14) | aimBits(-Math.PI / 2) | (64 << 15) | 8];
  });
  let packet, scene;
  const canvas = new EventTarget();
  const game = play({
    renderer: { ...renderer, domElement: canvas, render(s) { scene = s; } },
    network: { grid: [6,7], seed: 42, queue, input(bits) { packet = bits; } },
    grid: [6,7,8,9,1,2], models, where: cloudCarnival, who: 6,
    plan: null, random: () => .25, shade: new Group(), beep() {},
  });
  for (let i = 0; i < 6; i++) frame(now += 100);
  const riders = [];
  scene.traverse(o => { if (o.name === "rider") riders.push(o.parent); });
  assert.equal(riders[1].rotation.y, -Math.PI * 1.5, "Remote player aims left while moving right");
  canvas.dispatchEvent(Object.assign(new Event("pointermove"), {clientX: 765, clientY: 392}));
  key("KeyS");
  frame(now += 20);
  assert.ok(Math.sin(readAim(packet)) > .9, "Mouse controls the outgoing heading");
  assert.equal(packet & 31, 2, "Independent backward movement");
  assert.equal(packet & (1 << 14), 0);
  game.dispose();
}
console.log("Solo, touch, split kart swaps, spare recovery and fixed-tick input passed.");
