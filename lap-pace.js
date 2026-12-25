import { read, save } from "./championship.js";

export const validTime = value => Number.isFinite(value) && value > 0 && value < 36000;

// Keep the original lap-time key compatible with previous versions. Pair
// all checkpoints with one finishing time, never mix sectors from other runs.
export function lapPace(key) {
  const old = read(key);
  const best = validTime(old) ? old : null;
  const record = read(key + ".pace");
  const previous = best && Array.isArray(record) && record.length === 4 &&
    record[3] === best && record.every((t,i) => validTime(t) && (!i || t > record[i-1]))
    ? record : null;
  const marks = [];
  return {
    best,
    check(progress, time) {
      if (marks.length >= 3 || !(progress >= (marks.length+1)/4) || !validTime(time)) return;
      const index = marks.push(time)-1;
      if (previous) return time - previous[index];
    },
    finish(time) {
      if (!validTime(time) || best && time >= best) return;
      save(key, time);
      save(key + ".pace", marks.length === 3 ? [...marks, time] : null);
    },
  };
}

export function gapText(delta, finish = false) {
  if (Math.abs(delta) < .005) return "On pace!";
  return Math.abs(delta).toFixed(2) + "s " + (delta > 0 ? "to best" : finish ? "faster!" : "ahead!");
}
