import { read, save } from "./championship.js";
import { stickAxes } from "./foot-aim.js";

const presets = ["position", "letters", "classic"];
const saved = typeof window === "undefined" ? null : read("controller");
let layout = presets.includes(saved) ? saved : "position";
let steering = 1,
  active = false,
  connected = false;
export const stickPressure = () => steering;
let axes;
export const footSticks = () => axes;
export const getLayout = () => layout;
export const padActive = () => active;
export const padConnected = () => connected;
// Out of the kart some buttons belong to the feet. race.js says when.
let walking = false;
export function setWalking(on) { walking = !!on; }

function notify() {
  if (typeof window !== "undefined")
    window.dispatchEvent(
      new CustomEvent("padchange", { detail: { active, connected, layout } }),
    );
}
function status(inUse, present = connected) {
  if (active === inUse && connected === present) return;
  active = inUse;
  connected = present;
  notify();
}
export function setLayout(next) {
  if (!presets.includes(next) || layout === next) return;
  layout = next;
  save("controller", layout);
  notify();
}

// W3C standard gamepad button indices. Keep the four stick directions in
// their own bits so changing screens can suppress a held *physical* control
// even when the two screens bind it to different actions.
const bit = (i) => 1 << i;
const stickLeft = 16,
  stickRight = 17,
  stickUp = 18,
  stickDown = 19;
// Register a nudge early, then hold that direction until the stick returns
// towards centre. Favour the current axis near diagonals to avoid extra moves.
function menuStick(x, y, previous) {
  const horizontal = bit(x < 0 ? stickLeft : stickRight);
  const vertical = bit(y < 0 ? stickUp : stickDown);
  const ax = Math.abs(x),
    ay = Math.abs(y);
  const engage = 0.3,
    release = 0.18,
    bias = 0.12;
  if (previous & horizontal && ax > release && ay <= ax + bias)
    return horizontal;
  if (previous & vertical && ay > release && ax <= ay + bias) return vertical;
  if (Math.max(ax, ay) < engage) return 0;
  return ax >= ay ? horizontal : vertical;
}
function buttons(pad, race, previous = 0) {
  let mask = 0;
  for (let i = 0; i < 16; i++) {
    const b = pad.buttons[i];
    if (b?.pressed || b?.value > (i === 6 || i === 7 ? 0.23 : 0.5))
      mask |= bit(i);
  }
  const [x = 0, y = 0] = pad.axes;
  if (race) {
    if (Math.abs(x) > 0.18) mask |= bit(x < 0 ? stickLeft : stickRight);
  } else if (!(mask & 0xf000)) {
    // Menu directions are exclusive. A deliberate D-pad press wins.
    mask |= menuStick(x, y, previous);
  }
  return mask;
}

// On foot the left stick walks, so the pedals can jump, slide and roll as in
// the desktop game. A jumps, X slides and Y looks back in every layout. B
// rolls, except where it paints and the brake trigger has to.
const footRoll = preset => preset === "classic" ? 6 : 1;
// A pedal still held while hopping out is not a move.
export const footMask = preset => bit(0) | bit(2) | bit(footRoll(preset));

function bindings(pad, mask, race, preset, onFoot = false) {
  const keys = new Set();
  const down = (i) => mask & bit(i);
  function bind(code, yes) {
    if (yes) keys.add(code);
  }
  const digital = down(14) || down(15);
  bind("ArrowLeft", digital ? down(14) : down(stickLeft));
  bind("ArrowRight", digital ? down(15) : down(stickRight));
  // Insert direction, throttle and braking before the jump edge. A single
  // poll can then contain everything needed for a side hop or backflip.
  if (!race) {
    bind("ArrowUp", down(12) || down(stickUp));
    bind("ArrowDown", down(13) || down(stickDown));
    // Every racing preset uses B to select and A to go back in menus.
    bind("Enter", down(1));
    bind("Escape", down(0));
    bind("KeyQ", down(4));
    bind("KeyE", down(5));
    bind("Settings", down(3));
    bind("KeyB", down(2));
    bind("KeyC", down(8));
    bind("Menu", down(9));
  } else {
    if (onFoot) {
      const classic = preset === "classic";
      bind("ArrowUp", classic && down(7));
      bind("ArrowDown", down(13));
      bind("Slide", down(2));
      bind("Roll", down(footRoll(preset)));
      bind("Space", down(0) || down(5) || !classic && down(7));
      bind("KeyF", down(classic ? 1 : 6));
      bind("KeyQ", down(12) || down(3));
    } else if (preset === "classic") {
      bind("ArrowUp", down(7));
      bind("ArrowDown", down(6) || down(13));
      bind("ShiftRight", down(5));
      bind("Space", down(0));
      bind("KeyF", down(1));
      bind("KeyQ", down(2) || down(12));
      bind("KeyV", down(3));
    } else {
      const letters = preset === "letters";
      bind("ArrowUp", letters ? down(0) || down(3) : down(1) || down(2));
      bind("ArrowDown", down(letters ? 1 : 0));
      bind("KeyQ", down(letters ? 2 : 3) || down(12));
      bind("Space", down(5) || down(7));
      bind("KeyF", down(6));
    }
    bind("KeyE", down(4));
    bind("KeyG", down(10));
    bind("KeyV", down(11));
    bind("KeyR", down(8));
    bind("KeyP", down(9));
  }
  const analog = race && !digital && (down(stickLeft) || down(stickRight));
  const travel = (Math.abs(pad.axes[0]) - 0.18) / 0.82;
  return { keys, pressure: analog ? Math.min(1, 0.12 + 0.88 * travel) : 1 };
}

export function padState(pad, race, preset = layout, onFoot = false) {
  return bindings(pad, buttons(pad, race), race, preset, onFoot);
}

function dialogAction(dialog, code) {
  if (dialog.id === "itemGuide") {
    const key = code === "Menu" ? "Escape" : code === "Enter" ? "ArrowRight" : code;
    dialog.dispatchEvent(new KeyboardEvent("keydown", { code: key }));
    return;
  }
  if (code === "Escape") {
    dialog.dispatchEvent(new Event("cancel", { cancelable: true }));
    return;
  }
  if (code === "Menu") {
    dialog.querySelector("footer button")?.click();
    return;
  }
  const choices = Array.from(
    dialog.querySelectorAll(
      "button:enabled,input:enabled,select:enabled,a[href]",
    ),
  ).filter((c) => c.getClientRects().length);
  if (!choices.length) return;
  const index = choices.indexOf(document.activeElement);
  const control = choices[index];
  if (code === "Enter") {
    if (!control) choices[0].focus();
    else if (control.type === "range" || control.tagName === "SELECT")
      choices[(index + 1) % choices.length].focus();
    else if (control.tagName === "INPUT" && control.type === "text")
      control.form?.requestSubmit();
    else control.click();
    return;
  }
  if (!code.startsWith("Arrow") && code !== "KeyQ" && code !== "KeyE") return;
  const dx =
    code === "ArrowRight" || code === "ArrowDown" || code === "KeyE" ? 1 : -1;
  const horizontal = code === "ArrowLeft" || code === "ArrowRight";
  if (horizontal && control?.type === "range") {
    control.valueAsNumber = Math.max(
      Number(control.min || 0),
      Math.min(Number(control.max || 100), control.valueAsNumber + dx * 5),
    );
    control.dispatchEvent(new Event("input", { bubbles: true }));
    control.dispatchEvent(new Event("change", { bubbles: true }));
  } else if (horizontal && control?.tagName === "SELECT" && control.length) {
    control.selectedIndex =
      (control.selectedIndex + control.length + dx) % control.length;
    control.dispatchEvent(new Event("change", { bubbles: true }));
  } else
    choices[
      index === -1 ? 0 : (index + dx + choices.length) % choices.length
    ].focus();
}

const controllerEvents = new WeakSet();
export const isControllerEvent = (event) => controllerEvents.has(event);
function emit(code, type, dialog) {
  if (dialog) {
    if (type === "keydown") dialogAction(dialog, code);
    return;
  }
  if (code === "Settings") {
    if (type === "keydown") document.querySelector("#controller")?.click();
    return;
  }
  if (code === "Menu") code = "Enter";
  const key = code.startsWith("Key")
    ? code.slice(-1).toLowerCase()
    : code === "Space"
      ? " "
      : code;
  const event = new KeyboardEvent(type, {
    code,
    key,
    bubbles: true,
    cancelable: true,
  });
  controllerEvents.add(event);
  document.body.dispatchEvent(event);
}

function usable(p) {
  return (
    p?.connected &&
    (p.mapping === "standard" ||
      (!p.mapping &&
        /xbox|xinput/i.test(p.id) &&
        p.axes.length >= 2 &&
        p.buttons.length >= 16))
  );
}

export function connectedPads() {
  try {
    return Array.from(navigator.getGamepads()).filter(usable);
  } catch {
    // The API may be missing or forbidden by the browser's permissions policy.
    return [];
  }
}

// During local multiplayer each seat reads its own physical pad directly.
// On return to a menu, no held accelerator should act as a B confirmation,
// even if a *different* pad was the one that paused the race.
let direct = false, beforeMenu;
const menuGuard = new Map();
export function guardMenuPad(pad) {
  const held = buttons(pad, true) | buttons(pad, false);
  if (held) menuGuard.set(pad.index, held);
}
export function setDirectGamepads(enabled, reconnect) {
  beforeMenu = reconnect;
  if (enabled === direct) return;
  direct = enabled;
  menuGuard.clear();
  if (!direct) for (const pad of connectedPads()) guardMenuPad(pad);
}

export function installGamepad(lostPad) {
  if (!navigator.getGamepads) return () => {};
  let owner = null,
    mode,
    lastLayout = layout,
    onFoot = false,
    held = 0,
    blocked = 0,
    frame;
  const pressed = new Map(),
    repeat = new Map();
  function release() {
    for (const [code, dialog] of pressed) emit(code, "keyup", dialog);
    pressed.clear();
    repeat.clear();
    steering = 1;
    axes = undefined;
  }
  function disconnect() {
    release();
    owner = null;
    blocked = held = 0;
    status(false, false);
  }
  function blur() {
    blocked |= held;
    release();
  }
  function keyboard(event) {
    if (!isControllerEvent(event)) status(false);
  }
  function unplug(event) {
    menuGuard.delete(event.gamepad.index);
    if (event.gamepad.index === owner) {
      if (mode === "race" && active && !direct) lostPad?.();
      disconnect();
    }
  }
  function poll(now) {
    // Keep watching idle ports. Some browsers populate getGamepads one frame
    // after gamepadconnected, and disabled APIs can throw SecurityError.
    frame = requestAnimationFrame(poll);
    if (direct) {
      if (mode !== "direct") {
        release();
        mode = "direct";
        owner = null;
        blocked = held = 0;
      }
      return;
    }
    const pads = connectedPads();
    // A button used to claim a vacant seat must never also activate
    // whatever happens to be highlighted in the pause menu.
    beforeMenu?.(pads);
    if (active && mode === "race" && owner != null && !pads.some(p => p.index === owner)) {
      lostPad?.();
      disconnect();
    }
    if (!pads.length) {
      menuGuard.clear();
      if (connected) disconnect();
      return;
    }
    const dialog = document.querySelector("#itemGuide[open]") || document.querySelector("dialog[open]");
    const loading = document.querySelector("#loading:not([hidden])");
    const race = document.querySelector("#race:not([hidden])");
    const racing =
      !!race && !race.classList.contains("parade") && !dialog && !loading;
    const screen = dialog
      ? dialog.querySelector("footer button") || dialog
      : loading
        ? "loading"
        : racing
          ? "race"
          : race
            ? "podium"
            : document.querySelector("main")?.dataset.screen;
    for (const [index, pending] of menuGuard) {
      const p = pads.find((p) => p.index === index);
      const stillDown = p && pending & (buttons(p, false) | buttons(p, true));
      if (stillDown) menuGuard.set(index, stillDown);
      else menuGuard.delete(index);
    }
    const readButtons = (p, prev) =>
      buttons(p, racing, prev) & ~(menuGuard.get(p.index) || 0);
    const old = pads.find((p) => p.index === owner);
    const inUse = (p, prev) => readButtons(p, prev) || (racing && stickAxes(p).aim != null);
    const pad =
      (old && inUse(old, held)
        ? old
        : pads.find((p) => inUse(p))) ||
      old ||
      pads[0];
    if (owner !== pad.index) {
      release();
      blocked = held = 0;
      owner = pad.index;
    }
    if (screen !== mode || lastLayout !== layout) {
      release();
      blocked |= held;
      mode = screen;
      lastLayout = layout;
    }
    const prev = held;
    held = readButtons(pad, prev);
    if (onFoot !== walking) {
      onFoot = walking;
      if (onFoot) blocked |= prev & footMask(layout);
    }
    blocked &= held;
    if (!document.hasFocus() || loading) {
      blur();
      status(active, true);
      return;
    }
    const { keys, pressure } = bindings(pad, held & ~blocked, racing, layout, onFoot);
    steering = pressure;
    axes = racing ? stickAxes(pad) : undefined;
    status(active || axes?.aim != null || !!(held & ~prev & ~blocked), true);
    for (const [code, originalDialog] of pressed)
      if (!keys.has(code)) {
        emit(code, "keyup", originalDialog);
        pressed.delete(code);
        repeat.delete(code);
      }
    for (const code of keys) {
      const heldDown = pressed.has(code);
      if (heldDown && (!repeat.has(code) || now < repeat.get(code))) continue;
      if (!racing && code.startsWith("Arrow"))
        repeat.set(code, now + (heldDown ? 130 : 380));
      if (code === "Settings" && race) continue;
      pressed.set(code, dialog);
      emit(code, "keydown", dialog);
      // Do not also activate a button on the newly opened screen.
      if (
        code === "Enter" ||
        code === "Menu" ||
        code === "Escape" ||
        code === "Settings"
      )
        break;
    }
  }
  window.addEventListener("blur", blur);
  window.addEventListener("gamepaddisconnected", unplug);
  window.addEventListener("keydown", keyboard);
  window.addEventListener("pointerdown", keyboard);
  poll(performance.now());
  return () => {
    cancelAnimationFrame(frame);
    window.removeEventListener("blur", blur);
    window.removeEventListener("gamepaddisconnected", unplug);
    window.removeEventListener("keydown", keyboard);
    window.removeEventListener("pointerdown", keyboard);
    disconnect();
  };
}
