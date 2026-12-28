import { afoot, rollReady, slideReady } from "./footwork.js";

// Jump, slide and roll for each keyboard seat. Controllers follow their layout.
import { keyName } from "./keyboard.js";
export const seatMoves = {
  get wasd(){return ["Space","KeyC","KeyG"].map(keyName);},
  get arrows(){return ["ShiftRight","Quote","BracketLeft"].map(keyName);}
};

const art = {
  Jump: '<path d="M4 13 12 5l8 8M4 21l8-8 8 8"/>',
  Slide: '<circle cx="5" cy="9" r="2.6" fill="currentColor" stroke="none"/><path d="m7 13 5 4h9M12 17l3-5 4 1"/>',
  Roll: '<path d="M19.4 9A8 8 0 1 0 20 13M20 4v5.4h-5.4"/>',
};

// Buttons for the feet, shown only while the driver is out of the kart. Each
// one fills up again after use. Touch players press them, everyone else reads
// which key to press.
export function footMoves(parent, r, press, names = ["Slide", "Roll"]) {
  const panel = document.createElement("div");
  panel.className = "foot-moves";
  panel.hidden = true;
  const moves = names.map(name => {
    const el = document.createElement(press ? "button" : "span");
    const key = document.createElement("kbd");
    el.className = "foot-move";
    el.innerHTML = `<svg viewBox="0 0 24 24" aria-hidden="true">${art[name]}</svg><b>${name}</b>`;
    el.append?.(key);
    if (press) el.onpointerdown = e => {
      e.preventDefault?.();
      press(name === "Slide" ? 6 : 16);
    };
    panel.append?.(el);
    let text, fill = -1;
    return (binding, ready) => {
      if (text !== binding) {
        text = key.textContent = binding;
        key.hidden = !binding;
      }
      // Whole steps, so a full button costs nothing to keep on screen.
      const step = Math.round(Math.min(1, ready) * 40) / 40;
      if (fill === step) return;
      if (step === 1 || fill === 1 || fill < 0) el.setAttribute?.("data-state", step === 1 ? "ready" : "refill");
      fill = step;
      el.style?.setProperty?.("--fill", step);
    };
  });
  parent.append(panel);
  return {
    update(...keys) {
      const shown = afoot(r) && !r.ejection && r.finished == null;
      if (panel.hidden === shown) panel.hidden = !shown;
      if (!shown) return;
      names.forEach((name, i) => moves[i](keys[i] ?? "",
        name === "Slide" ? slideReady(r) : name === "Roll" ? rollReady(r) : 1));
    },
    dispose() { panel.remove(); },
  };
}

// The same blips as the kart, pitched for small feet.
const cues = { jump: [430, .1], slide: [250, .2], roll: [330, .14], land: [170, .05] };
export function footCue(r, beep) {
  const cue = cues[r.foot?.cue];
  if (cue && !(r.foot.cue === "land" && r.foot.impact < 7)) beep(...cue);
}
