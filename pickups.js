export { itemIcons } from "./item-art.js";

export const items = [
  "Puzzle cube",
  "Mud pail",
  "Tumbleweed",
  "Hot cider",
  "Rooster",
  "Lucky shoe",
  "Cowbell",
  "Corn volley",
  "Twister",
  "Fire peppers",
  "Farm magnet",
  "Prickly Pear",
  "Pumpkin Bounce",
  "Bouncy mallet",
  "Paint balloon",
  "Paint barrel",
  "Splash pad",
  "Storm chaser",
];
// Dense browser sprite indices. The last prize is a race-wide catch-up draw.
export const MALLET = 13, BALLOON = 14, BARREL = 15, PAD = 16, STORM = 17;
export const spinTime = 1.05;

// Give each driver a separate permutation. Only advancing the simulation
// draws an item. Rendering at a different rate cannot change the result.
export function drawItem(r, seed, time, storm = false) {
  if (r.reserve) return false;
  if (!r.pool?.length) {
    const pool = Array.from({length: STORM}, (_, i) => i);
    let state =
      (seed +
        Math.imul(r.id + 1, 1664525) +
        Math.imul((r.drawCount ?? 0) + 1, 1013904223)) >>>
      0;
    for (let j = pool.length - 1; j > 0; j--) {
      state = (Math.imul(1664525, state) + 1013904223) >>> 0;
      const k = Math.floor((state / 4294967296) * (j + 1));
      [pool[k], pool[j]] = [pool[j], pool[k]];
    }
    if (pool.at(-1) === r.lastItem)
      [pool[0], pool[pool.length - 1]] = [pool.at(-1), pool[0]];
    r.pool = pool;
  }
  r.drawCount = (r.drawCount ?? 0) + 1;
  r.picked = time;
  const item = (r.lastItem = storm ? STORM : r.pool.pop());
  const roll = { item, rolled: time, ready: time + spinTime, peppers: item === 9 ? 3 : 0 };
  if (r.item == null) Object.assign(r, roll);
  else r.reserve = roll;
  return true;
}

// A spare rolls independently. Promotion never rerolls it or resets its timer.
export function takeItem(r, time, discard = false) {
  const id = r.item;
  if (time < 0 || id == null || time < r.ready) return null;
  if (r.ciders > 0 && --r.ciders > 0) return id;
  if (!discard && id === 9 && --r.peppers > 0) return id;
  if (r.reserve) {
    Object.assign(r, r.reserve);
    r.reserve = null;
  } else {
    r.item = null;
    r.peppers = 0;
  }
  return id;
}

export function itemReel(button, cue) {
  const dom = button.ownerDocument;
  let label, strip, screen, frame, spare;
  if (dom) {
    button.innerHTML =
      '<span class="reel-frame" aria-hidden="true"><span class="reel-screen"><span class="reel-strip"></span></span></span><span class="loot-name"></span><span class="reel-reserve" aria-hidden="true" hidden></span>';
    label = button.querySelector(".loot-name");
    strip = button.querySelector(".reel-strip");
    screen = button.querySelector(".reel-screen");
    frame = button.querySelector(".reel-frame");
    spare = button.querySelector(".reel-reserve");
  }
  let lastRoll,
    stage = -1,
    previous = "",
    symbol = -1,
    priorState;
  const art = (i) => '<i style="background-image:var(--loot' + i + ')"></i>';
  return (r, time, trial, binding = "F", drop = "E", party = false) => {
    const id = r.item;
    const rolling = id != null && time < r.ready;
    const temp = r.shield > time && time > 0 ? 5 : r.magnet > time ? 10 : null;
    const active = temp != null && id == null;
    const state = rolling
      ? "rolling"
      : id != null
        ? "ready"
        : active
          ? "active"
          : "empty";
    const shown = id ?? temp ?? items.length;
    const count = trial ? r.ciders : id === 9 ? r.peppers : null;
    const reverse = id === 11 || id === 12;
    const text = rolling
      ? "Rolling…"
      : id != null
        ? items[id] +
          (count ? " ×" + count : "") +
          (reverse ? party ? " ▼" : " · fires backward" : "") +
          (binding ? " · " + binding : "")
        : active
          ? items[temp] +
            " · " +
            Math.ceil((temp === 5 ? r.shield : r.magnet) - time) +
            "s"
          : party ? "Item" + (binding ? " · " + binding : "") : "No item";
    if (previous !== text) {
      (label ?? button).textContent = text;
      previous = text;
    }
    const next = r.reserve;
    const spinning = next && time < next.ready;
    const hint = text + (id != null ? " · " + drop + " drop" : "") +
      (next ? " · Next " + (spinning ? "rolling…" : items[next.item]) : "");
    if (button.title !== hint) {
      button.setAttribute?.("aria-label", hint);
      button.title = hint;
      if (spare) {
        spare.hidden = !next;
        spare.innerHTML = !next ? "" : spinning ? "?" : art(next.item);
      }
    }
    if (button.dataset) {
      button.dataset.item = rolling ? "" : (id ?? temp ?? "");
      button.dataset.binding =
        state === "ready" ? binding : active ? text.split(" · ").pop() : "";
      button.dataset.count =
        !rolling && reverse ? "▼" : count && !rolling ? "×" + count : "";
      button.dataset.state = state;
    }
    // The party button also pops balloons, even with an empty slot.
    button.disabled = !party && (rolling || id == null);
    if (!strip) return;
    if (active) {
      const left = temp === 5 ? (r.shield - time) / 5 : (r.magnet - time) / 7;
      frame.style?.setProperty("--time", Math.min(1, left) + "turn");
    }
    if (rolling) {
      if (r.rolled !== lastRoll) {
        lastRoll = r.rolled;
        stage = -1;
        strip.innerHTML =
          Array.from({ length: 14 }, (_, k) =>
            art((id + 5 * k + 2) % items.length),
          ).join("") +
          art(id) +
          art((id + 1) % items.length);
      }
      // Progress follows the race clock, so pausing also stops the reel.
      const t = Math.max(0, 1 - (r.ready - time) / spinTime);
      const turns =
        14 * (1 - (1 - t) ** 1.95) +
        0.14 * Math.sin((Math.PI * Math.max(0, t - 0.76)) / 0.24);
      strip.style.transform = "translateY(" + -turns * 100 + "%)";
      if (stage !== Math.floor(turns)) {
        stage = Math.floor(turns);
        cue("spin", stage);
      }
    } else if (symbol !== shown || priorState === "rolling") {
      strip.innerHTML = art(shown);
      strip.style.transform = "";
      if (priorState === "rolling") {
        cue("lock", id);
        frame.animate?.(
          [
            { transform: "scale(.81) rotate(-7deg)" },
            { transform: "scale(1.22) rotate(4deg)", offset: 0.32 },
            { transform: "scale(.95) rotate(-2deg)", offset: 0.67 },
            { transform: "none" },
          ],
          { duration: 340, easing: "ease-out" },
        );
        screen.animate?.(
          [{ filter: "brightness(2.15)" }, { filter: "brightness(1)" }],
          { duration: 260 },
        );
      }
    }
    priorState = state;
    symbol = shown;
  };
}
