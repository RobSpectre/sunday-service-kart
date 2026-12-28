import { physicalKey } from "./keyboard.js";
import { afoot, JUMP, ROLL_PRESS, SLIDE_PRESS } from "./footwork.js";
import {
  connectedPads,
  guardMenuPad,
  isControllerEvent,
  padState,
  setDirectGamepads,
} from "./gamepad.js";
import { stickAxes } from "./foot-aim.js";

// Translate two non-overlapping keyboard layouts to the same action names as
// padState. Right Shift belongs exclusively to the arrow-key player.
const layouts = {
  wasd: {
    KeyW: "ArrowUp",
    KeyS: "ArrowDown",
    KeyA: "ArrowLeft",
    KeyD: "ArrowRight",
    Space: "Space",
    ShiftLeft: "ShiftLeft",
    KeyC: "KeyC",
    KeyE: "KeyE",
    KeyF: "KeyF",
    KeyG: "KeyG",
    KeyX: "KeyX",
    KeyQ: "KeyQ",
    KeyV: "KeyV",
    KeyR: "KeyR",
  },
  arrows: {
    ArrowUp: "ArrowUp",
    ArrowDown: "ArrowDown",
    ArrowLeft: "ArrowLeft",
    ArrowRight: "ArrowRight",
    ShiftRight: "Space",
    Enter: "KeyF",
    Semicolon: "KeyX",
    Quote: "Slide",
    Insert: "Slide",
    BracketLeft: "Roll",
    Comma: "KeyE",
    Slash: "KeyQ",
    Period: "KeyV",
    Backspace: "KeyR",
  },
};

export function availableDevices() {
  return [
    ...connectedPads().map((pad) => ({
      id: "pad:" + pad.index,
      label: "Controller " + (pad.index + 1),
    })),
    { id: "wasd", label: "Keyboard · WASD" },
    { id: "arrows", label: "Keyboard · Arrows" },
  ];
}

export function defaultDevices(count) {
  return availableDevices()
    .slice(0, count)
    .map(({ id }) => id);
}

const direction = (keys) =>
  Number(keys.has("ArrowRight")) - Number(keys.has("ArrowLeft"));

// One move per tick on foot, and the last press wins.
function move(seat, bits) {
  seat.actions = seat.actions & ~23 | bits;
}

// Capture brake and steering when the hop is pressed, even if the player
// releases the keys before the next physics tick. Bits match race.js.
function press(seat, code, keys) {
  if (code === "Space" && seat.walking) move(seat, JUMP);
  else if (code === "Space") {
    const side = direction(keys);
    seat.actions |= (side < 0 ? 2 : side > 0 ? 4 : 1) | (keys.has("ArrowDown") ? 16 : 0);
  } else if (seat.walking && (code === "Slide" || code === "KeyC")) move(seat, SLIDE_PRESS);
  else if (seat.walking && (code === "Roll" || code === "KeyG" && seat.layout)) move(seat, ROLL_PRESS);
  else if (code === "KeyF") seat.actions |= 64;
  else if (code === "KeyE") seat.actions |= 32;
  else if (code === "KeyR") seat.actions |= 128;
  else if ((code === "KeyG" && !seat.layout) || code === "KeyX") seat.actions |= 256;
  else if (code === "KeyV") seat.view = true;
}

function take(seat) {
  const keys = seat.keys;
  const side = direction(keys);
  const hold =
    keys.has("Space") || !seat.walking && (
    keys.has("ShiftLeft") ||
    keys.has("ShiftRight") ||
    keys.has("KeyC"));
  const frame = {
    ...(seat.axes && (seat.axes.aim != null || seat.axes.walk) ? seat.axes : {}),
    mask:
      (keys.has("ArrowUp") ? 1 : 0) |
      (keys.has("ArrowDown") ? 2 : 0) |
      (side < 0 ? 4 : side > 0 ? 8 : 0) |
      (hold ? 16 : 0),
    pressure: side ? Math.round(seat.pressure * 255) : 0,
    actions: seat.actions | (keys.has("KeyF") ? 64 : 0),
    rear: keys.has("KeyQ"),
    view: seat.view,
  };
  seat.actions = 0;
  seat.view = false;
  return frame;
}

export function createSplitInput(deviceIds, { pause, music, disconnect, rebind } = {}) {
  if (new Set(deviceIds).size !== deviceIds.length)
    throw new Error("Choose a different input for each player.");
  const seats = deviceIds.map((id) => ({
    layout: layouts[id],
    index: id.startsWith("pad:") ? Number(id.slice(4)) : null,
    keys: new Set(),
    pressure: 1,
    actions: 0,
    view: false,
  }));
  const controllers = seats.filter((s) => s.index != null);
  const keyboards = seats.filter((s) => s.layout);
  // P and Escape are shared. Use the keyboard seat that most recently acted.
  let activeKeyboard = keyboards[0];
  let suspended = false,
    disposed = false;

  function clear() {
    const pads = controllers.length ? connectedPads() : [];
    for (const seat of seats) {
      seat.keys.clear();
      seat.actions = 0;
      seat.view = false;
      seat.pressure = 1;
      seat.axes = null;
      // A pad that just confirmed a menu choice may still be held.
      const pad = pads.find((p) => p.index === seat.index);
      seat.blocked = pad ? padState(pad, true).keys : new Set();
    }
  }

  function key(event) {
    if (suspended || disposed || isControllerEvent(event)) return;
    const down = event.type === "keydown";
    if (down && (event.altKey || event.metaKey)) return;
    const code = physicalKey(event.code,true) || (["Escape","KeyP","KeyM"].includes(event.code) ? event.code : "");
    if (code === "KeyP" || code === "Escape" || code === "KeyM") {
      event.preventDefault();
      // The regular race listener uses P to resume in the pause dialog.
      // Don't let a single press both open that dialog and dismiss it.
      event.stopImmediatePropagation();
      if (down && !event.repeat) {
        if (code === "KeyM") music?.();
        else pause?.(seats.indexOf(activeKeyboard));
      }
      return;
    }
    for (const seat of keyboards) {
      const action = seat.layout[code];
      if (!action) continue;
      event.preventDefault();
      if (!down) seat.keys.delete(action);
      else if (!event.repeat && !seat.keys.has(action)) {
        activeKeyboard = seat;
        seat.keys.add(action);
        press(seat, action, seat.keys);
      }
    }
  }

  // A replacement must be unassigned and explicitly activated. Two
  // identical controllers in different ports still belong to their seats.
  function missing(pads = connectedPads()) {
    let first = 0;
    for (const seat of controllers) {
      const current = pads.find(p => p.index === seat.index);
      if (current) {
        if (seat.offline && suspended) guardMenuPad(current);
        seat.offline = false;
        continue;
      }
      const next = pads.find(p => !controllers.some(s => s.index === p.index)
        && [0, 1, 9].some(i => p.buttons[i]?.pressed));
      const i = seats.indexOf(seat);
      if (seat.offline && next) {
        if (suspended) guardMenuPad(next);
        seat.index = next.index;
        seat.blocked = padState(next, true).keys;
        seat.offline = false;
        rebind?.(i, "pad:" + seat.index);
      } else {
        first ||= i + 1;
        seat.offline = true;
      }
    }
    return first;
  }

  // Each seat's keys change meaning while its driver is out of the kart.
  function poll(players) {
    const landed = players && seats.map((seat, i) => {
      const was = seat.walking;
      seat.walking = !!players[i] && afoot(players[i]);
      return seat.walking && !was;
    });
    if (!suspended && !disposed && controllers.length) {
      const pads = connectedPads();
      const lost = controllers.some(s => !s.offline && !pads.some(p => p.index === s.index));
      missing(pads);
      if (lost && disconnect) {
        disconnect();
        return seats.map(take);
      }
      let pausing;
      for (const seat of controllers) {
        // Use the browser port, never the position in a filtered list. When
        // a pad disconnects the remaining players stay in their own karts.
        const pad = pads.find((p) => p.index === seat.index);
        if (!pad) {
          seat.keys.clear();
          seat.axes = null;
          seat.blocked.clear();
          continue;
        }
        const { keys, pressure } = padState(pad, true, undefined, seat.walking);
        // A pedal still held while hopping out is not a move.
        if (landed?.[seats.indexOf(seat)])
          for (const code of ["Space", "Slide", "Roll"])
            if (keys.has(code) && !seat.keys.has(code)) seat.blocked.add(code);
        for (const code of seat.blocked)
          if (!keys.delete(code)) seat.blocked.delete(code);
        for (const code of keys) {
          if (seat.keys.has(code)) continue;
          if (code === "KeyP") pausing ??= seat;
          else press(seat, code, keys);
        }
        seat.keys = keys;
        seat.pressure = pressure;
        seat.axes = stickAxes(pad);
      }
      if (pausing) pause?.(seats.indexOf(pausing));
    }
    return seats.map(take);
  }

  // Yield the controller to the existing dialog and podium handlers.
  function suspend(value = true) {
    if (disposed || suspended === value) return;
    suspended = value;
    clear();
    setDirectGamepads(!suspended, suspended && controllers.length ? missing : undefined);
  }

  function blur() {
    if (suspended) return;
    clear();
    pause?.();
  }

  function dispose() {
    if (disposed) return;
    suspend();
    setDirectGamepads(false);
    disposed = true;
    window.removeEventListener("keydown", key, true);
    window.removeEventListener("keyup", key, true);
    window.removeEventListener("blur", blur);
  }

  clear();
  setDirectGamepads(true);
  window.addEventListener("keydown", key, true);
  window.addEventListener("keyup", key, true);
  window.addEventListener("blur", blur);
  return { poll, clear, suspend, dispose, missing };
}
