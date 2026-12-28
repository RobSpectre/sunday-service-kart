import { keyName } from "./keyboard.js";
import { names } from "./models.js";
import { nearbyKart, kartOffset } from "./kart-party.js";
import { itemReel, items } from "./pickups.js";
import { flightHelp, flightPanel, flightStatus } from "./aircraft-hud.js";

export const paintHelp = () => "<p>Drive through ? blocks for items. Tap to use one or hold under balloons to pop them. Press "+keyName("KeyX")+" or click the left stick to drop an item.</p>" +
  "<p>"+keyName("KeyE")+" or LB hops out or into a nearby kart. Walk with WASD, arrows or the left stick. Roadside stands have blasters and more ? blocks for anyone on foot. Press "+keyName("KeyX")+" on the keyboard or click the left stick to throw an item. Aim with the mouse or right stick. Follow the dots to the ring, then hold the action button or click to paint.</p>" +
  "<p>When a hit sends you flying, tap hop just as the wheels come down for a nice save.</p>" +
  "<p>At zero driver or kart HP, run back after you land. "+keyName("KeyR")+" or View calls a spare only on a normal walk. In split play, the arrows seat uses "+keyName("Comma")+" for the kart, "+keyName("Backspace")+" to reset and "+keyName("Semicolon")+" to drop or throw.</p>" + flightHelp;

export function actionHUD(button, beep) {
  let reel;
  return (r, time, key, drop) => {
    if (!r.ejection && !r.flying && !r.falling && (!r.onFoot || (r.item != null && !r.marker && !r.returning))) {
      reel ??= itemReel(button, (cue, i) => {
        if (cue === "lock") beep?.(900, .11);
        else if (i % 3 === 0) beep?.(400 + i * 20, .035);
      });
      reel(r, time, false, key, drop, true);
      return;
    }
    reel = null;
    const text = r.falling ? "Wheeee!" : r.ejection ? "Boing!" : r.returning ? "Run back!" : !r.marker && !r.flying
      ? "Find a blaster" : "Paint" + (key ? " · " + key : "") + " • " + r.tags;
    if (button.textContent !== text) {
      button.textContent = button.title = text;
      button.setAttribute?.("aria-label", text);
      if (button.dataset) button.dataset.state = "walking";
    }
  };
}

export function paintStatus(r, time) {
  if (r.ejection) return r.ejection.flying ? "Wheeee!" : "Whoa!";
  if (!r.driverHP) return "Paint break! " + Math.ceil(r.timeoutUntil - time);
  if (!r.onFoot && !r.kart.hp) return "Repairing! " + Math.ceil(r.kart.repairUntil - time);
  if (time < r.noteUntil) return r.kartNote;
  return flightStatus(r, time);
}

export function paintHUD(root, r, racers, switchKart, useItem, sky) {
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
    return (hp, title, word = name) => {
      hp = Math.ceil(hp);
      const text = word + "   " + hp;
      if (el.textContent !== text) {
        el.textContent = text;
        el.style.setProperty?.("--hp", hp + "%");
        el.setAttribute?.("aria-valuenow", hp);
        el.setAttribute?.("aria-label", word + (word === "Fuel" ? "" : " HP"));
        el.classList?.toggle("low", word !== name && hp < 26);
      }
      if (el.title !== title) el.title = title;
    };
  });
  const swap = document.createElement(switchKart ? "button" : "b");
  swap.className = "paint-swap";
  if (switchKart) swap.onclick = switchKart;
  panel.append?.(swap);
  // The prize behind a blaster, whose paint has the action button.
  const prize = document.createElement(useItem ? "button" : "b");
  prize.className = "paint-prize";
  prize.hidden = true;
  if (useItem) prize.onclick = useItem;
  panel.append?.(prize);
  root.append(panel);
  function put(element, value) { if (element.textContent !== value) element.textContent = value; }
  // In the air the panel belongs to the aircraft: paint, fuel, balloon, exit.
  function aloft(time, key, throwKey) {
    const { name, tint, hp, fuel, loaded, filling } = flightPanel(r, time);
    if (label.textContent !== name) {
      label.textContent = name;
      label.style.setProperty?.("--tint", "#" + tint.toString(16).padStart(6, "0"));
    }
    meters[0](hp, name, "Plane");
    meters[1](fuel, "Fuel", "Fuel");
    prize.hidden = false;
    put(prize, loaded ? (throwKey ? throwKey + " · " : "") + "Balloon" : "Filling…");
    prize.style.setProperty?.("--icon", "var(--loot14)");
    prize.style.setProperty?.("opacity", loaded ? 1 : .45 + .4 * filling);
    put(swap, (key ? key + " · " : "") + "Jump out");
  }
  let flew = false;
  function update(time, key, throwKey) {
    if (r.flying) {
      flew = true;
      return aloft(time, key, throwKey);
    }
    if (flew) {
      flew = false;
      prize.textContent = "";
      prize.style.setProperty?.("opacity", 1);
    }
    const carried = r.onFoot && r.marker && !r.ejection && r.item != null;
    prize.hidden = !carried;
    if (carried) {
      const rolling = time < r.ready;
      const text = rolling ? "Rolling…" : (throwKey ? throwKey + " · " : "") + items[r.item] +
        (r.item === 9 ? " ×" + r.peppers : "");
      if (prize.textContent !== text) {
        prize.textContent = text;
        prize.style.setProperty?.("--icon", rolling ? "none" : `var(--loot${r.item})`);
      }
    }
    const name = r.falling ? "Parachute" : r.returning ? "Your kart" : !r.onFoot ? names[r.kart.id] + "'s kart" :
      r.marker ? r.marker.name + " paint" : "Look off-road";
    if (label.textContent !== name) {
      label.textContent = name;
      label.style.setProperty?.("--tint", "#" + (r.marker?.color ?? 0xffdf31).toString(16).padStart(6, "0"));
    }
    meters[0](r.driverHP, names[r.id]);
    meters[1](r.kart.hp, names[r.kart.id] + "'s kart");
    const other = r.onFoot && nearbyKart(r, racers, time);
    const craft = r.onFoot && sky?.near(r);
    const action = r.falling ? "Hold on!" : r.ejection ? "Bounce!" : craft ? "Fly it!" : !r.onFoot ? "Exit" : other === r ? "Enter" :
      other ? "Take " + names[other.id] : "Call kart";
    let hint = key && !r.falling ? key + " · " + action : action;
    if (r.returning && !other) {
      const [dx, dz] = kartOffset(r);
      const arrow = "↑↗→↘↓↙←↖"[Math.round(Math.atan2(dx, dz) * 4 / Math.PI) & 7];
      hint = r.ejection ? action : arrow + " " + Math.ceil(Math.hypot(dx, dz)) + " m";
    }
    if (swap.textContent !== hint) swap.textContent = hint;
  }
  return { update, dispose() { panel.remove(); } };
}
