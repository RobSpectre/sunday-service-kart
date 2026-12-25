import { read, save } from "./championship.js";
import { firstBuild, validBuild } from "./block-party.js";

const preference = (key, fallback, validate) => {
  const stored = read("party." + key);
  return validate(stored) ? stored : fallback;
};
const choice = n => Number.isInteger(n) && n >= -1 && n < 4;
const clean = n => Number.isInteger(n) && n >= 0 && n <= 6;

// Save steering per seat, pets per driver, and the family's best star score
// per course. Racing as someone else should never change a player's controls.
export function loadProfile() {
  const seat = preference("assist", [], Array.isArray);
  const pet = preference("buddies", [], Array.isArray);
  return {
    assist: Array.from({ length: 4 }, (_, i) => seat[i] !== false),
    buddies: Array.from({ length: 10 }, (_, i) =>
      choice(pet[i]) ? pet[i] : i >= 6 ? i - 6 : i % 4),
    enabled: read("party.blocks") !== false,
    build: preference("build", firstBuild, validBuild).slice(),
  };
}

export const profile = loadProfile();

export function setAssist(seat, on) {
  profile.assist[seat] = on;
  save("party.assist", profile.assist);
}

export function setPet(driver, id) {
  if (!choice(id)) return;
  profile.buddies[driver] = id;
  save("party.buddies", profile.buddies);
}

export function setBuild(build, enabled = true) {
  if (!validBuild(build)) return;
  profile.enabled = enabled;
  profile.build = build.slice();
  save("party.build", profile.build);
  save("party.blocks", enabled);
}

export const buildCode = plan => plan.map(type => type + 1).join("");
export const lapKey = (where, plan) =>
  "party.lap." + where + (plan ? "." + buildCode(plan) : "");
export const bestStars = course => preference("stars." + course, 0, clean);

export function recordStars(course, scores) {
  const before = bestStars(course);
  const best = Math.max(before, ...scores.map(s => s.stars).filter(clean));
  if (best > before) save("party.stars." + course, best);
  return best - before;
}
