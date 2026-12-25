import { names } from "./models.js";
import { nearbyKart } from "./kart-party.js";

export const paintHelp = "<p>Collect paint markers from boxes. Driver and kart each have 100 HP. At zero, take a quick break or get a repair!</p>" +
  "<p>Tap E or LB to get out. Hold jump to run. Tap E or LB beside a kart to take it. R or View calls your spare. The split arrows seat uses comma and Backspace.</p>";

export function paintStatus(r, time) {
  if (!r.driverHP) return "Paint break! " + Math.ceil(r.timeoutUntil - time);
  if (!r.onFoot && !r.kart.hp) return "Repairing! " + Math.ceil(r.kart.repairUntil - time);
  if (time < r.noteUntil) return r.kartNote;
  return "";
}

export function paintHUD(root, r, racers, switchKart) {
  const panel = document.createElement("div");
  panel.className = "paint-panel";
  const label = document.createElement("strong");
  panel.append?.(label);
  const meters = ["Driver", "Kart"].map(name => {
    const el = document.createElement("span");
    panel.append?.(el);
    el.className = "paint-meter";
    el.setAttribute?.("role", "meter");
    el.setAttribute?.("aria-label", name + " HP");
    el.setAttribute?.("aria-valuemax", "100");
    return (hp, title) => {
      const text = name + "   " + hp;
      if (el.textContent !== text) {
        el.textContent = text;
        el.style.setProperty?.("--hp", hp + "%");
        el.setAttribute?.("aria-valuenow", hp);
      }
      if (el.title !== title) el.title = title;
    };
  });
  const swap = document.createElement(switchKart ? "button" : "b");
  swap.className = "paint-swap";
  if (switchKart) swap.onclick = switchKart;
  panel.append?.(swap);
  root.append(panel);
  function update(time, key) {
    const name = r.marker ? r.marker.name + " paint" : "Find a marker";
    if (label.textContent !== name) {
      label.textContent = name;
      label.style.setProperty?.("--tint", "#" + (r.marker?.color ?? 0xffdf31).toString(16).padStart(6, "0"));
    }
    meters[0](r.driverHP, names[r.id]);
    meters[1](r.kart.hp, names[r.kart.id] + "'s kart");
    const other = r.onFoot && nearbyKart(r, racers, time);
    const action = !r.onFoot ? "Exit" : other === r ? "Enter" :
      other ? "Take " + names[other.id] : "Call kart";
    const hint = key ? key + " · " + action : action;
    if (swap.textContent !== hint) swap.textContent = hint;
  }
  return { update, dispose() { panel.remove(); } };
}
