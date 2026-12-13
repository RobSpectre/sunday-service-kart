import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import { build } from "esbuild";
import { chromium } from "playwright";

const bundle = await build({
  entryPoints: ["music.js"],
  bundle: true,
  format: "iife",
  globalName: "music",
  write: false,
});
const browser = await chromium.launch({
  executablePath: "/usr/bin/google-chrome",
  args: ["--no-sandbox"],
});
try {
  const page = await browser.newPage();
  const errors = [];
  page.on("pageerror", (e) => errors.push(e.message));
  page.on("console", (m) => {
    if (["warning", "error"].includes(m.type())) errors.push(m.text());
  });
  await page.addScriptTag({ content: bundle.outputFiles[0].text });
  // Match the eager Vite glob. Send each file separately to limit peak memory.
  const ids = [...Array(12).keys(), "ny-finish"];
  for (const id of ids) {
    const path = `./soundtrack/${id}.mp3`;
    const url = "data:audio/mpeg;base64," + (await readFile(path, "base64"));
    await page.evaluate(
      ([path, url]) => ((window.album ??= {})[path] = url).length,
      [path, url],
    );
  }
  for (const id of [...ids, "dispose", "pause"]) {
    const result = await page.evaluate(async (id) => {
      const ctx = new OfflineAudioContext(2, 16000, 16000);
      const sources = [];
      const create = ctx.createBufferSource.bind(ctx);
      ctx.createBufferSource = () => {
        const source = create();
        const start = source.start.bind(source);
        source.start = (...args) => {
          sources.push(source);
          start(...args);
        };
        return source;
      };
      // Hold the real decoder's result until the player has changed state.
      const requests = [];
      const nativeFetch = window.fetch;
      window.fetch = (url) => {
        requests.push(Object.keys(album).find((key) => album[key] === url));
        return nativeFetch(url);
      };
      const decode = ctx.decodeAudioData.bind(ctx);
      const first = Promise.withResolvers(),
        release = Promise.withResolvers();
      const finaleReady = Promise.withResolvers();
      let latest;
      ctx.decodeAudioData = async (bytes) => {
        const decoded = await decode(bytes);
        latest = decoded;
        if (requests.length === 1) {
          first.resolve();
          await release.promise;
        } else finaleReady.resolve();
        return decoded;
      };
      const song = music
        .createMixer(ctx)
        .soundtrack(typeof id === "number" ? id : 3, album);
      song.play();
      const timeout = setTimeout(
        () => first.reject(Error("No MP3 decoded for " + id)),
        10000,
      );
      await first.promise;
      clearTimeout(timeout);
      const finale = id === "ny-finish";
      if (finale) {
        song.victory();
        const deadline = setTimeout(
          () => finaleReady.reject(Error("No victory MP3")),
          10000,
        );
        await finaleReady.promise;
        clearTimeout(deadline);
      } else if (id === "pause" || id === "dispose") song[id]();
      release.resolve();
      // Allow both the decode and the player's awaiting continuation to run.
      await new Promise((resolve) => setTimeout(resolve, 0));
      window.fetch = nativeFetch;
      const output = await ctx.startRendering();
      const level = output.getChannelData(0).some((x) => Math.abs(x) > 0.001);
      const matches =
        sources.length === 1 && sources[0].loop && sources[0].buffer === latest;
      return { requests, level, matches, started: sources.length };
    }, id);
    const cancelled = id === "dispose" || id === "pause";
    const keys = id === "ny-finish" ? [3, id] : [cancelled ? 3 : id];
    assert.deepEqual(
      result.requests,
      keys.map((k) => `./soundtrack/${k}.mp3`),
    );
    assert.equal(result.started, cancelled ? 0 : 1, String(id));
    assert.equal(result.level, !cancelled, String(id));
    assert.equal(result.matches, !cancelled, String(id));
  }
  assert.deepEqual(errors, []);
  console.log(
    "12 course MP3s, NY victory, superseded decode, pause and disposal passed.",
  );
} finally {
  await browser.close();
}
