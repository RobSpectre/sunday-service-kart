import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { Scene } from "three";
import { courseCurve } from "./routes.js";
import { roadside } from "./roadside.js";
import { lines, temperanceCalls, temperanceVoice } from "./temperance.js";

const clips = {};
for (const [name] of lines) {
  const path = `./temperance/${name}.mp3`;
  clips[path] = readFileSync(new URL(path, import.meta.url)).toString("base64");
}
assert.equal(new Set(Object.values(clips)).size, lines.length);

// Drive the real encounters at race speed, including one shortcut. The
// selected driver's progress controls the quips even during online races.
const warning = { dataset: {} };
Object.defineProperty(globalThis, "localStorage", {
  value: { getItem: () => null, setItem() {} },
  configurable: true,
});
globalThis.document = {
  querySelector: () => warning,
  createElement: () => ({ getContext: () => ({}) }),
};
let time,
  paused = 0;
const heard = [];
const voice = temperanceVoice(
  {
    voice(url) {
      return {
        async play() {
          heard.push({ time, url });
        },
        pause() {
          paused++;
        },
      };
    },
  },
  clips,
);
const route = courseCurve(1);
const { length } = route;
for (let race = 0; race < 3; race++) {
  const viewer = { d: 0, shield: Infinity };
  const rival = { d: 0, shield: Infinity };
  const actors = roadside(
    new Scene(),
    1,
    route,
    [rival, viewer],
    () => {},
    voice,
    viewer,
  );
  const laps = [];
  for (let step = 0; step < (3 * length) / 2; step++) {
    time = step / 35;
    viewer.d = step * 2;
    rival.d = viewer.d + 300;
    viewer.cut = race === 0 && viewer.d < 500;
    const old = heard.length;
    actors.tick(time);
    assert.equal(
      warning.dataset.speech,
      String(warning.textContent.startsWith("“")),
    );
    if (heard.length === old) continue;
    assert.ok(!viewer.cut);
    const lap = Math.floor(viewer.d / length);
    laps.push(lap);
    const [name, caption] = lines[old];
    assert.equal(heard.at(-1).url, clips[`./temperance/${name}.mp3`]);
    assert.equal(warning.textContent, `“${caption}”`);
    if (lap) assert.ok(time - heard.at(-2).time >= 30);
  }
  assert.deepEqual(laps, [0, 1, 2]);
  actors.tick(-1);
  assert.equal(warning.textContent, "");
  assert.equal(warning.dataset.speech, undefined);
  actors.dispose();
}
assert.equal(paused, 3);
assert.equal(new Set(heard.map(({ url }) => url)).size, lines.length);

const silent = temperanceCalls(null);
silent.approach(0, 0.8);
assert.equal(silent.caption(1.8), `“${lines[0][1]}”`);
assert.equal(silent.caption(2.2), "");
silent.approach(12, 1.5);
assert.equal(silent.caption(12), "", "Too close to the previous lap's call");
silent.approach(31, 1.9);
assert.equal(silent.caption(31), `“${lines[1][1]}”`);
console.log(
  "Nine Medicine Lodge voice clips, one per lap, 30s cooldown and captions passed.",
);
