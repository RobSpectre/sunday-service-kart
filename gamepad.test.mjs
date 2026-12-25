import assert from "node:assert/strict";
import {
  installGamepad,
  padState,
  padActive,
  padConnected,
  getLayout,
  setLayout,
  stickPressure,
} from "./gamepad.js";
import { read } from "./championship.js";

function xbox(index = 0) {
  const pad = {
    mapping: "standard",
    id: "Xbox Wireless Controller",
    connected: true,
    index,
    buttons: Array.from({ length: 17 }, () => ({ pressed: false, value: 0 })),
    axes: [0, 0, 0, 0],
    press(...indices) {
      this.buttons.forEach((b, i) => {
        b.pressed = indices.includes(i);
        b.value = Number(b.pressed);
      });
      return this;
    },
  };
  return pad;
}

const pad = xbox();
const storage = new Map();
Object.defineProperty(globalThis, "localStorage", {
  configurable: true,
  value: {
    getItem(key) {
      return storage.get(key) ?? null;
    },
    setItem(key, value) {
      storage.set(key, value);
    },
  },
});
assert.equal(getLayout(), "position");
for (const [layout, controls] of Object.entries({
  position: [
    "ArrowDown",
    "ArrowUp",
    "ArrowUp",
    "KeyQ",
    "KeyE",
    "Space",
    "KeyF",
    "Space",
  ],
  letters: [
    "ArrowUp",
    "ArrowDown",
    "KeyQ",
    "ArrowUp",
    "KeyE",
    "Space",
    "KeyF",
    "Space",
  ],
  classic: [
    "Space",
    "KeyF",
    "KeyQ",
    "KeyV",
    "KeyE",
    "ShiftRight",
    "ArrowDown",
    "ArrowUp",
  ],
})) {
  assert.deepEqual([...padState(pad.press(1), false, layout).keys], ["Enter"]);
  assert.deepEqual([...padState(pad.press(0), false, layout).keys], ["Escape"]);
  assert.deepEqual([...padState(pad.press(8), false, layout).keys], ["KeyC"]);
  assert.deepEqual([...padState(pad.press(12), true, layout).keys], ["KeyQ"]);
  assert.deepEqual([...padState(pad.press(12), false, layout).keys], ["ArrowUp"]);
  for (const [i, key] of controls.entries())
    assert.deepEqual([...padState(pad.press(i), true, layout).keys], [key]);
}
pad.press(1, 5, 4, 9, 11, 8);
pad.axes[0] = -0.56;
const race = padState(pad, true);
assert.deepEqual(
  [...race.keys],
  ["ArrowLeft", "ArrowUp", "Space", "KeyE", "KeyV", "KeyR", "KeyP"],
);
assert.ok(race.pressure > 0.35 && race.pressure < 0.7);
assert.deepEqual([...padState(pad.press(15), true).keys], ["ArrowRight"]);
pad.axes[0] = -0.13;
pad.press();
pad.buttons[7].value = 0.3;
assert.deepEqual([...padState(pad, true).keys], ["Space"]);
assert.equal(padState(pad, false).keys.size, 0);
for (const [x, y, code] of [
  [-0.36, 0.1, "ArrowLeft"],
  [0.37, 0, "ArrowRight"],
  [0.02, -0.38, "ArrowUp"],
  [-0.15, 0.33, "ArrowDown"],
]) {
  pad.axes = [x, y, 0, 0];
  assert.deepEqual([...padState(pad, false).keys], [code]);
}
assert.deepEqual([...padState(pad.press(15), false).keys], ["ArrowRight"]);
pad.axes = [0.12, -0.11, 0, 0];
assert.equal(padState(pad.press(), false).keys.size, 0);

// Exercise the real polling loop with a controlled frame clock and two pads.
let frame,
  now = performance.now(),
  pads = [],
  focused = true,
  dialog,
  settings = 0,
  resumes = 0;
let loading = false;
const events = [],
  states = [];
const main = { dataset: { screen: "title" } },
  track = { classList: { contains: () => false } };
const control = {
  focus() {
    document.activeElement = this;
  },
  getClientRects: () => [1],
};
const resume = {
  ...control,
  click() {
    resumes++;
    dialog = null;
  },
};
const range = {
  ...control,
  type: "range",
  valueAsNumber: 50,
  dispatchEvent() {},
};
const select = {
  ...control,
  tagName: "SELECT",
  length: 3,
  selectedIndex: 0,
  dispatchEvent() {},
};
const menu = {
  querySelector: () => resume,
  querySelectorAll: () => [select, range, resume],
  dispatchEvent(e) {
    if (e.type === "cancel") dialog = null;
  },
};
globalThis.window = new EventTarget();
globalThis.KeyboardEvent = class extends Event {
  constructor(type, data) {
    super(type, data);
    this.code = data.code;
  }
};
globalThis.document = {
  hasFocus: () => focused,
  body: window,
  querySelector(s) {
    return {
      "dialog[open]": dialog,
      "#race:not([hidden])": main.dataset.screen === "race" ? track : null,
      "#loading:not([hidden])": loading,
      main,
      "#controller": {
        click() {
          settings++;
          dialog = menu;
        },
      },
    }[s];
  },
};
globalThis.requestAnimationFrame = (fn) => {
  frame = fn;
  return 1;
};
globalThis.cancelAnimationFrame = () => {
  frame = null;
};
Object.defineProperty(globalThis, "navigator", {
  value: { getGamepads: () => pads },
  configurable: true,
});
window.addEventListener("padchange", (e) => states.push(e.detail));
for (const type of ["keydown", "keyup"])
  window.addEventListener(type, (e) => {
    events.push((e.type === "keydown" ? "+" : "-") + e.code);
    if (e.type === "keydown" && e.code === "KeyP") dialog = menu;
  });
function step(elapsed = 16) {
  events.length = 0;
  frame((now += elapsed));
  return [...events];
}
let lost = 0;
const stop = installGamepad(() => lost++);
assert.equal(padConnected(), false);
pads = [null, pad.press()];
step();
assert.ok(padConnected() && !padActive());
pad.axes[0] = 0.37;
assert.deepEqual(step(), ["+ArrowRight"]);
pad.axes[0] = 0.26;
assert.deepEqual(
  step(),
  [],
  "Small variations must not release a held direction",
);
pad.axes = [0.47, 0.51, 0, 0];
assert.deepEqual(step(), [], "Diagonal wobble must not skip a menu item");
assert.deepEqual(step(400), ["+ArrowRight"]);
pad.axes[1] = 0.72;
assert.deepEqual(step(), ["-ArrowRight", "+ArrowDown"]);
pad.axes = [0.1, 0.14, 0, 0];
assert.deepEqual(step(), ["-ArrowDown"]);
assert.deepEqual(step(800), []);
pad.press(1);
assert.deepEqual(step(), ["+Enter"]);
assert.ok(padActive());
main.dataset.screen = "driver";
assert.deepEqual(step(), ["-Enter"]);
assert.deepEqual(step(750), []);
pad.press(15);
assert.deepEqual(step(), ["+ArrowRight"]);
assert.deepEqual(step(390), ["+ArrowRight"]);
pad.press(3);
step();
assert.equal(settings, 1);
step();
select.focus();
pad.press(15);
step();
assert.equal(select.selectedIndex, 1);
pad.press(13);
step();
assert.equal(document.activeElement, range);
pad.press(15);
step();
assert.equal(range.valueAsNumber, 55);
pad.press(13);
step();
assert.equal(document.activeElement, resume, "Vertical input exits the slider");
pad.press(0);
step();
assert.equal(dialog, null);
assert.equal(resumes, 0, "A cancels instead of selecting the focused button");
pad.press(1);
assert.deepEqual(step(), ["+Enter"]);
loading = true;
step();
loading = false;
main.dataset.screen = "race";
assert.deepEqual(step(), [], "B held while loading must not accelerate");
pad.press();
step();
pad.axes[0] = 0.55;
pad.press(1, 7);
assert.deepEqual(step(), ["+ArrowRight", "+ArrowUp", "+Space"]);
assert.ok(stickPressure() < 1 && stickPressure() > 0);
assert.deepEqual(step(900), [], "No race action autorepeat");
pad.press(1, 7, 9);
assert.deepEqual(step(), ["+KeyP"]);
step();
assert.equal(resumes, 0, "Holding Menu should not unpause");
pad.press(1, 7);
step();
pad.press(1, 7, 9);
step();
assert.equal(resumes, 1);
assert.deepEqual(step(), [], "Held triggers stay neutral through resume");
pad.axes[0] = 0;
pad.press();
step();
setLayout("letters");
assert.equal(read("controller"), "letters");
assert.equal(storage.get("ssk.v2.controller"), '"letters"');
assert.equal((await import("./gamepad.js?reload")).getLayout(), "letters");
pad.press(0);
assert.deepEqual(step(), ["+ArrowUp"]);
setLayout("classic");
assert.deepEqual(step(), ["-ArrowUp"], "No accidental hop after remapping");
setLayout("bad");
assert.equal(getLayout(), "classic");
pad.press(7);
assert.deepEqual(step(), ["+ArrowUp"]);
focused = false;
assert.deepEqual(step(), ["-ArrowUp"]);
focused = true;
assert.deepEqual(step(), []);
pad.press(5);
step();
events.length = 0;
window.dispatchEvent(
  Object.assign(new Event("gamepaddisconnected"), { gamepad: pad }),
);
assert.deepEqual(events, ["-ShiftRight"]);
assert.equal(lost,1,"Unplugging the active controller pauses the race");
assert.ok(!padActive() && !padConnected());
assert.equal(stickPressure(), 1);
pads = [xbox(), xbox(1).press(7)];
assert.deepEqual(step(), ["+ArrowUp"]);
window.dispatchEvent(new KeyboardEvent("keydown", { code: "KeyW" }));
assert.equal(padActive(), false);
pads[1].press(7, 0);
assert.deepEqual(step(), ["+Space"]);
assert.ok(padActive());
pads = [];
assert.deepEqual(step(), ["-ArrowUp", "-Space"]);
assert.equal(lost,2,"Polling detects a controller loss without an unplug event");
const extended = xbox();
extended.mapping = "";
extended.axes = [0, -0.4, 0, 0, -1, -1];
main.dataset.screen = "title";
pads = [extended];
assert.deepEqual(
  step(),
  ["+ArrowUp"],
  "Extra Xbox axes must not disable navigation",
);
pads = [];
assert.deepEqual(step(), ["-ArrowUp"]);
assert.deepEqual(states.at(-1), {
  active: false,
  connected: false,
  layout: "classic",
});
stop();
assert.equal(frame, null);
Object.defineProperty(globalThis, "navigator", {
  value: {
    getGamepads() {
      throw new Error("Permission denied");
    },
  },
});
const disabled = installGamepad();
assert.equal(padConnected(), false);
disabled();
console.log(
  "Xbox presets, analog steering, hotplug, input focus, dialogs and held-button guards passed.",
);
