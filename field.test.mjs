import { play } from "./race.js";
import { gridSize } from "./starting-grid.js";
import { vehicle, names } from "./models.js";
import { localCups } from "./catalog.js";
import { Group } from "three";
import assert from "node:assert/strict";
import { spawn } from "node:child_process";
import { fileURLToPath } from "node:url";

// Hand every seat to the computer, as a room does when nobody is left. The
// race then only ends once all twelve karts have crossed the line.
let time = 0;
Object.defineProperty(performance, "now", { value: () => time });
const listeners = {}, labels = {};
globalThis.window = { addEventListener: (key, fn) => (listeners[key] = fn) };
globalThis.document = {
  querySelector: sel => (labels[sel] ??= { append() {}, setAttribute() {}, replaceWith() {} }),
  querySelectorAll: () => [],
  createElement: () => ({ style: {}, remove() {}, append() {}, setAttribute() {},
    getContext: () => ({ clearRect() {}, stroke() {}, beginPath() {}, arc() {}, fill() {} }) }),
};
globalThis.Path2D = class { lineTo() {} closePath() {} };
Object.assign(globalThis, {
  devicePixelRatio: 1, innerWidth: 1000, innerHeight: 650,
  cancelAnimationFrame() {},
  requestAnimationFrame: fn => (listeners.frame = fn),
});
const tracks = process.argv.slice(2).map(Number);
if (!tracks.length) {
  // Share the courses between a few processes.
  const all = localCups.flatMap(c => c.tracks), shares = 5;
  const codes = await Promise.all(Array.from({ length: shares }, (_, k) => new Promise(done =>
    spawn(process.execPath, [fileURLToPath(import.meta.url), ...all.filter((_, i) => i % shares === k)],
      { stdio: "inherit" }).on("exit", done))));
  assert.deepEqual(codes, codes.map(() => 0));
  console.log("All twelve karts finish every course.");
}
const models = tracks.length ? names.map((_, i) => vehicle(i)) : [];
const idle = Array(gridSize).fill(-1);
for (const where of tracks) {
  const cc = [50, 100, 200][where % 3];
  let seed = 7 + where, result;
  const random = () => (seed = (Math.imul(1664525, seed) + 1013904223) >>> 0) / 4294967296;
  const queue = [];
  const game = play({
    renderer: { render() {}, setSize() {}, setPixelRatio() {} },
    random, who: 6, where, models, cc, shade: new Group(), beep() {}, show() {},
    network: { grid: [6], cc, seed: 90 + where, queue, input() {}, finish(rows) { this.rows=rows; }, hosting: () => "" },
    onFinish: finish => (result = finish),
  });
  for (let i = 0; i < 900 && !result; i++) {
    while (queue.length < 60) queue.push([...idle]);
    listeners.frame((time += 180));
  }
  assert.ok(result, "Somebody never finished course " + where + ": " + labels["#hud"].innerHTML);
  for (let i = 0; i < 3; i++) listeners.frame((time += 100));
  const rows = labels["#podium"].innerHTML;
  assert.equal(new Set(result.ids).size, gridSize);
  assert.ok(!rows.includes("% of race"), "All twelve have a time on course " + where);
  const times = [...rows.matchAll(/<small>(\d+):([\d.]+)<\/small>/g)].map(m => m[1] * 60 + +m[2]);
  assert.equal(times.length, gridSize);
  assert.deepEqual(times, times.toSorted((a, b) => a - b));
  const spread = times.at(-1) - times[0];
  assert.ok(spread > 1 && spread < 100, "Spread of " + spread + " s on course " + where);
  console.log(where, cc + "cc", times[0].toFixed(1), "to", times.at(-1).toFixed(1));
  game.dispose();
}
