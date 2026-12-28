import assert from "node:assert/strict";
import { installGamepad, setLayout } from "../gamepad.js";
import {
  availableDevices,
  defaultDevices,
  createSplitInput,
} from "../split-input.js";

const neutral = { mask: 0, pressure: 0, actions: 0, rear: false, view: false };
const input = (state) => ({ ...neutral, ...state });
let pads = [],
  locked = false;
Object.defineProperty(globalThis, "localStorage", {
  configurable: true,
  value: { setItem() {} },
});
Object.defineProperty(globalThis, "navigator", {
  configurable: true,
  value: {
    getGamepads() {
      if (locked) throw new Error("Access denied");
      return pads;
    },
  },
});
function controller(index) {
  return {
    index,
    id: "Xbox Wireless Controller",
    mapping: "standard",
    connected: true,
    axes: [0, 0],
    buttons: Array.from({ length: 17 }, () => ({ pressed: false, value: 0 })),
    press(...ids) {
      for (const [i, b] of this.buttons.entries()) {
        b.pressed = ids.includes(i);
        b.value = Number(b.pressed);
      }
      return this;
    },
  };
}

const primary = controller(0),
  second = controller(2);
assert.deepEqual(defaultDevices(4), ["wasd", "arrows"]);
pads = [primary, null, second, { ...controller(3), mapping: "", id: "wheel" }];
assert.deepEqual(defaultDevices(4), ["pad:0", "pad:2", "wasd", "arrows"]);
assert.deepEqual(defaultDevices(2), ["pad:0", "pad:2"]);
assert.equal(availableDevices()[1].label, "Controller 3");
second.mapping = "";
assert.equal(defaultDevices(2)[1], "pad:2", "Xbox fallback mapping");
locked = true;
assert.deepEqual(defaultDevices(2), ["wasd", "arrows"]);
locked = false;
assert.throws(() => createSplitInput(["wasd", "wasd"]), /different input/);

globalThis.window = new EventTarget();
globalThis.KeyboardEvent = class extends Event {
  constructor(type, data) {
    super(type, { ...data, cancelable: true });
    this.code = data.code;
    this.repeat = data.repeat;
  }
};
function key(code, type = "keydown", repeat = false) {
  const event = new KeyboardEvent(type, { code, repeat });
  window.dispatchEvent(event);
  return event.defaultPrevented;
}
const up = (code) => key(code, "keyup");
let frame,
  dialog = null,
  race = true;
globalThis.requestAnimationFrame = (fn) => {
  frame = fn;
  return 1;
};
globalThis.cancelAnimationFrame = () => (frame = null);
globalThis.document = {
  hasFocus: () => true,
  body: window,
  querySelector: (sel) =>
    ({
      "dialog[open]": dialog,
      "#race:not([hidden])": race && { classList: { contains: () => false } },
      main: { dataset: { screen: "driver" } },
    })[sel],
};
const emitted = [];
window.addEventListener("keydown", (e) => emitted.push(e.code));
const stop = installGamepad();
let pauseSeat;
let pauses = 0,
  music = 0;
const game = createSplitInput(["wasd", "arrows", "pad:2", "pad:0"], {
  pause(seat) {
    pauseSeat = seat;
    pauses++;
    game.suspend(true);
  },
  music() {
    music++;
  },
});
const idle = [neutral, neutral, neutral, neutral];

// Four simultaneous seats. Digital input must override an analog stick only
// on its own controller, and each jump captures its own direction and brake.
for (const k of [
  "KeyW",
  "KeyA",
  "Space",
  "KeyQ",
  "KeyV",
  "KeyE",
  "ArrowDown",
  "ArrowRight",
  "ShiftRight",
  "Period",
  "Backspace",
])
  assert.ok(key(k));
second.axes[0] = -0.59;
second.press(1, 5, 4, 12, 11);
primary.axes[0] = -1;
primary.press(15, 0, 7, 8);
emitted.length = 0;
frame(10);
assert.deepEqual(emitted, [], "No synthetic race keys escape to another seat");
assert.deepEqual(game.poll(), [
  input({ mask: 21, pressure: 255, actions: 34, view: true, rear: true }),
  input({ mask: 26, pressure: 255, actions: 148, view: true }),
  input({ mask: 21, pressure: 143, actions: 34, view: true, rear: true }),
  input({ mask: 26, pressure: 255, actions: 148 }),
]);
key("Space", "keydown", true);
key("Enter");
up("Enter");
key("Slash");
assert.deepEqual(game.poll(), [
  input({ mask: 21, pressure: 255, rear: true }),
  input({ mask: 26, pressure: 255, actions: 64, rear: true }),
  input({ mask: 21, pressure: 143, rear: true }),
  input({ mask: 26, pressure: 255 }),
]);

// Unplug the first pad. The other should never change seats.
pads[0] = null;
assert.deepEqual(game.poll().slice(2), [
  input({ mask: 21, pressure: 143, rear: true }),
  neutral,
]);
pads[0] = primary;
game.clear();
assert.deepEqual(
  game.poll(),
  idle,
  "Held gamepad inputs stay blocked on reset",
);
for (const pad of [primary, second]) {
  pad.press();
  pad.axes[0] = 0;
}
assert.deepEqual(game.poll(), idle);
for (const k of ["KeyD", "KeyS", "Space", "KeyR", "ArrowLeft", "ShiftRight"])
  key(k);
for (const k of ["KeyD", "KeyS", "Space", "KeyR", "ArrowLeft", "ShiftRight"])
  up(k);
assert.deepEqual(game.poll(), [
  input({ actions: 148 }),
  input({ actions: 2 }),
  neutral,
  neutral,
]);
assert.deepEqual(game.poll(), idle, "Quick taps are consumed once");
second.axes = [-.59, -.9, 1, 0];
primary.axes = [0, 0, 0, 1];
assert.deepEqual(game.poll().slice(2), [
  input({mask: 4, pressure: 143, walk: 1, aim: Math.PI / 2}),
  input({aim: Math.PI, walk: 0}),
]);
for (const pad of [primary, second]) pad.axes = [0, 0, 0, 0];
assert.ok(!key("KeyF"));
key("ControlLeft");
key("Comma");
second.press(6);
assert.deepEqual(game.poll().map((s) => s.actions), [64, 32, 64, 0]);
assert.deepEqual(game.poll().map((s) => s.actions), [64, 0, 64, 0], "Held paint repeats independently on keyboard and pad");
up("ControlLeft");
up("Comma");
second.press();
key("KeyM");
key("KeyM", "keydown", true);
assert.equal(music, 1);

// Either controller can pause while the other keeps B and steering held.
// Neither B nor Menu should also activate the first dialog button.
primary.press(1, 15);
second.press(1, 9);
assert.deepEqual(game.poll(), idle);
assert.equal(pauses, 1);
assert.equal(pauseSeat, 2, "The second controller belongs to the third seat");
let resumes = 0;
const resume = {
  getClientRects: () => [1],
  click() {
    resumes++;
    game.suspend(false);
    dialog = null;
  },
};
document.activeElement = resume;
dialog = {
  querySelector: () => resume,
  querySelectorAll: () => [resume],
};
frame(20);
assert.equal(resumes, 0);
assert.ok(!key("ArrowDown"));
second.press();
frame(30);
second.press(1);
frame(40);
assert.equal(resumes, 1, "B from the other seat can select Resume");
assert.deepEqual(game.poll(), idle, "Resume does not accelerate either kart");
frame(50);
second.press();
primary.press();
game.poll();
primary.press(1);
assert.equal(game.poll()[3].mask, 1);

key("ArrowRight");
key("KeyP");
assert.equal(pauses, 2);
assert.equal(pauseSeat, 1, "Shared pause follows the latest keyboard seat");
assert.deepEqual(game.poll(), idle);
setLayout("classic");
game.suspend(false);
assert.deepEqual(game.poll(), idle, "Changing layout while paused is safe");
primary.press();
game.poll();
primary.press(7, 0, 5, 4, 11, 12);
assert.deepEqual(
  game.poll()[3],
  input({
    mask: 17,
    actions: 33,
    view: true,
    rear: true,
  }),
);
locked = true;
assert.deepEqual(game.poll(), idle, "Lost access releases the controller");
locked = false;
primary.press();
key("KeyW");
window.dispatchEvent(new Event("blur"));
assert.equal(pauses, 3);
assert.deepEqual(game.poll(), idle);
game.suspend(false);
key("Escape");
assert.equal(pauses, 4);
game.suspend(false);
game.dispose();
game.dispose();
assert.ok(!key("KeyW"));
key("KeyM");
window.dispatchEvent(new Event("blur"));
assert.equal(music, 1);
assert.equal(pauses, 4);
assert.deepEqual(game.poll(), idle);

let lost = 0, replacement;
setLayout("position");
const pair=createSplitInput(["pad:0","pad:2"],{
  disconnect() { lost++; pair.suspend(); },
  rebind(i,id) { replacement=[i,id]; },
});
pads=[null,null,second.press(9)];
pair.poll();
assert.equal(lost,1);
assert.equal(pair.missing(),1, "The remaining pad must never jump seats");
assert.equal(replacement,undefined);
pads.push(controller(3).press(9));
assert.equal(pair.missing(),0);
assert.deepEqual(replacement,[0,"pad:3"]);
pair.suspend(false);
assert.deepEqual(pair.poll(),[neutral,neutral]);
pads[3].press(1);
second.press(0);
assert.deepEqual(pair.poll().map(s=>s.mask),[1,2]);
pair.dispose();
pads=[primary.press(),null,second.press()];

race = false;
emitted.length = 0;
frame(60);
second.press(1);
frame(70);
assert.deepEqual(emitted, ["Enter"], "Menus regain the shared pad handler");
stop();
console.log(
  "Split keyboard, multi-pad, packed controls, pause handoff and cleanup passed.",
);
