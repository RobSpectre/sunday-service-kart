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

// Power of each prize in dense order, from a peel to drop behind you (0) to
// the comeback prizes (4). A storm chaser is a 4 as well. The desktop game
// has the same two tables in SimPrizes.cs. Change both.
export const power = [
  1, // Puzzle cube
  0, // Mud pail
  2, // Tumbleweed
  1, // Hot cider
  3, // Rooster
  4, // Lucky shoe
  1, // Cowbell
  3, // Corn volley
  3, // Twister
  4, // Fire peppers
  0, // Farm magnet
  0, // Prickly Pear
  0, // Pumpkin Bounce
  2, // Bouncy mallet
  2, // Paint balloon
  3, // Paint barrel
  2, // Splash pad
];
// Chance of each prize at the front, the middle and the back of the field,
// by power. Places in between blend the two nearest rows.
export const odds = [
  [10, 6, 0, 0,  0],
  [ 5, 6, 8, 5,  2],
  [ 1, 1, 4, 9, 16],
];
// Whole numbers only, so both games and every machine agree.
const COWBELL = 6;
export function prizeWeight(item, place, racers, lap = 1) {
  let span = racers - 1, at = 2 * (place - 1);
  if (span <= 0) span = at = 1;
  const [lead, middle, last] = odds.map(row => row[power[item]]);
  const weight = at <= span ? lead * (span - at) + middle * at
    : middle * (2 * span - at) + last * (at - span);
  // Keep the half-weight bell exact, including in two-player races.
  if (item === COWBELL) return lap >= 2 ? weight : 0;
  return weight * 2;
}

// Mix the seed, driver and draw number. Only advancing the simulation draws
// an item. Rendering at a different rate cannot change the result.
export function prizeKey(seed, id, draw) {
  let key = seed ^ Math.imul(id + 1, 0x9e3779b9) ^ Math.imul(draw, 0xb5297a4d);
  key = Math.imul(key ^ key >>> 16, 0x85ebca6b);
  key = Math.imul(key ^ key >>> 13, 0xc2b2ae35);
  return (key ^ key >>> 16) >>> 0;
}

export function drawItem(r, seed, time, { place = 1, racers = 1, storm = false } = {}) {
  if (r.reserve) return false;
  // Skip the last three prizes, whoever is in front.
  const draw = r.drawCount ?? 0, recent = (r.recent ??= []);
  let item = STORM;
  if (!storm) {
    const weights = power.map((_, i) => recent.includes(i) ? 0 : prizeWeight(i, place, racers, r.lap));
    let roll = Math.floor(prizeKey(seed, r.id, -2 - draw) * weights.reduce((a, b) => a + b) / 4294967296);
    item = weights.findIndex(weight => (roll -= weight) < 0);
  }
  recent[draw % 3] = item;
  r.drawCount = draw + 1;
  r.picked = time;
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
        const face = i => art(i === COWBELL && !(r.lap >= 2) ? i + 1 : i);
        strip.innerHTML =
          Array.from({ length: 14 }, (_, k) =>
            face((id + 5 * k + 2) % items.length),
          ).join("") +
          art(id) +
          face((id + 1) % items.length);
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
