import { cups } from "./catalog.js";
export const points = [15, 12, 10, 8, 7, 6, 5, 4, 3, 2, 1, 0];
export function clock(seconds) {
  const hundredths = Math.round(Math.max(0, seconds) * 100);
  return (
    Math.floor(hundredths / 6000) +
    ":" +
    String(Math.floor(hundredths / 100) % 60).padStart(2, "0") +
    "." +
    String(hundredths % 100).padStart(2, "0")
  );
}
// Earlier rounds are immutable. Ties go to the best finish in the latest race.
export function championship(index) {
  const { name, tracks } = cups[index];
  return {
    name,
    tracks,
    round: 0,
    standings: [],
    score(ids) {
      const prior = this.standings;
      this.standings = ids
        .map((id, i) => ({
          id,
          gain: points[i],
          total: (prior.find((row) => row.id === id)?.total || 0) + points[i],
        }))
        .sort((a, b) => b.total - a.total);
      this.complete = this.round === tracks.length - 1;
    },
  };
}
const memory = new Map();
export function read(key) {
  const name = "ssk.v2." + key;
  if (memory.has(name)) return memory.get(name);
  try {
    return JSON.parse(localStorage.getItem(name));
  } catch {
    return null;
  }
}
export function save(key, data) {
  const name = "ssk.v2." + key;
  memory.set(name, data);
  try {
    localStorage.setItem(name, JSON.stringify(data));
  } catch {
    /* Private browsing still keeps session records. */
  }
}
