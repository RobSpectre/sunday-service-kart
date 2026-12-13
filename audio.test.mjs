import assert from "node:assert/strict";
import { renderSong, songs } from "./music.js";

// Guard against clipped mixes, harsh pulse edges and large volume jumps
// between courses. The first-difference ratio measures high-frequency energy.
for (const [i, song] of songs.entries()) {
  for (const victory of [false, true]) {
    const pcm = renderSong(i, victory);
    let energy = 0,
      high = 0,
      peak = 0,
      prev = pcm.at(-1);
    for (const sample of pcm) {
      energy += sample ** 2;
      high += (sample - prev) ** 2;
      peak = Math.max(peak, Math.abs(sample));
      prev = sample;
    }
    const rms = Math.sqrt(energy / pcm.length);
    assert.ok(rms > 0.15 && rms < 0.22, song.title);
    assert.ok(peak < 0.9);
    assert.ok(Math.sqrt(high / energy) < 0.22);
  }
}
console.log(songs.length + " race arrangements and victory loops passed");

if (process.argv.includes("--browser")) {
  // Run the actual Web Audio graph against a deterministic playback clock.
  const { chromium } = await import("playwright");
  const { build } = await import("esbuild");
  const js = await build({
    entryPoints: ["music.js"],
    bundle: true,
    globalName: "synth",
    write: false,
    format: "iife",
  });
  const browser = await chromium.launch({
    executablePath: "/usr/bin/google-chrome",
    args: ["--no-sandbox"],
  });
  try {
    const page = await browser.newPage();
    await page.addScriptTag({ content: js.outputFiles[0].text });
    const { levels, track } = await page.evaluate(async () => {
      const rate = 44100;
      const ctx = new OfflineAudioContext(1, rate * 5, rate);
      const mix = synth.createMixer(ctx, { music: 0, effects: 1 });
      const song = mix.soundtrack(0);
      song.play();
      mix.engine(54);
      let track;
      const changes = [
        () => mix.set({ effects: 0 }),
        () => mix.set({ music: 1 }),
        () => mix.set({ muted: true }),
        () => mix.set({ muted: false }),
        () => song.toggle(),
        () => {
          track = song.victory();
        },
        () => song.toggle(),
        () => {
          song.dispose();
          mix.engine(null);
        },
      ];
      for (const [i, change] of changes.entries()) {
        ctx.suspend(0.5 * (i + 1)).then(() => {
          change();
          ctx.resume();
        });
      }
      const result = await ctx.startRendering();
      const pcm = result.getChannelData(0);
      const levels = [0, 1, 2, 3, 4, 5, 6, 7, 8].map((i) => {
        const block = pcm.subarray(
          rate * (i * 0.5 + 0.25),
          rate * (i * 0.5 + 0.48),
        );
        return Math.sqrt(block.reduce((s, y) => s + y * y, 0) / block.length);
      });
      return { levels, track };
    });
    assert.deepEqual(
      levels.map((level) => level > 0.001),
      [true, false, true, false, true, false, false, true, false],
    );
    assert.equal(track, songs[1].title);
    console.log(
      "Live levels, master mute, per-race mute and victory transition passed",
    );
    const cuePeaks = await page.evaluate(async () => {
      const events = [
        ["spin", 2],
        ["lock", 4],
        ...Array.from({ length: 13 }, (_, id) => ["use", id]),
      ];
      const measure = async ([event, id], effects) => {
        const ctx = new OfflineAudioContext(1, 22050, 22050);
        const mix = synth.createMixer(ctx, { music: 0, effects });
        mix.itemCue(event, id);
        const buffer = await ctx.startRendering();
        return buffer
          .getChannelData(0)
          .reduce((p, v) => Math.max(p, Math.abs(v)), 0);
      };
      const levels = [];
      for (const cue of events) levels.push(await measure(cue, 1));
      return { levels, muted: await measure(["use", 6], 0) };
    });
    assert.ok(cuePeaks.levels.every((n) => n > 0.02 && n < 0.5));
    assert.equal(cuePeaks.muted, 0);
    console.log("Reel, prize chime and thirteen item sounds passed.");
  } finally {
    await browser.close();
  }
}
