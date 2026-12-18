// Exercise the real menu, physics, storage, podium and rematch in Chrome.
// Run five game seconds per frame during races, keeping the 60 Hz physics step.
// Skip repetitive WebGL work in software rendering, except for the final podium.
import { createServer } from "vite";
import assert from "node:assert/strict";
import { chromium } from "playwright";
const server = await createServer({
  configFile: false,
  server: { host: "127.0.0.1", port: 0, hmr: false, watch: null },
  plugins: [
    {
      name: "fast-solo-test",
      enforce: "pre",
      transform(source, id) {
        if (!id.endsWith("/race.js")) return;
        return source
          .replace("let dt = frameDt;", "let dt = window.running ? 5 : 0;")
          .replaceAll(
            "renderer.render(scene, cam);",
            "if(done && cup?.complete && !window.captured){renderer.render(scene,cam);window.captured=true}",
          )
          .replace(
            "draw(frameDt);\n      if (net || split ? complete",
            "draw(frameDt);if(trial&&best&&time>0&&time<40&&document.querySelector('#split').textContent)window.ghostSeen=true;\n      if (net || split ? complete",
          );
      },
    },
  ],
});
await server.listen();
const b = await chromium.launch({
  executablePath: "/usr/bin/google-chrome",
  args: ["--no-sandbox", "--enable-unsafe-swiftshader"],
});
try {
  const page = await b.newPage({ viewport: { width: 1120, height: 700 } });
  const errors = [];
  page.on("pageerror", (e) => {
    console.log(e);
    errors.push(e);
  });
  page.on("console", (m) => {
    if (m.type() === "error") console.log(m.text().slice(0, 200));
  });
  page.setDefaultTimeout(60000);
  await page.goto(server.resolvedUrls.local[0]);
  const click = async (s) => page.locator(s).evaluate((b) => b.click());
  await click("#enter");
  await click("#modes button:nth-child(2)");
  await click("#start");
  await click("#cups button:nth-child(2)");
  await page.waitForTimeout(500);
  await page.screenshot({ path: "/tmp/aircup.jpg" });
  async function drive(btn) {
    await click(btn);
    await page.waitForFunction(
      () =>
        document.querySelector("#loading").hidden &&
        document.querySelector("#race:not(.parade)"),
    );
    await page.keyboard.down("w");
    if (
      !(await page.evaluate(
        () =>
          JSON.parse(localStorage.getItem("ssk.v2.solo.assists"))
            ?.smartSteering,
      ))
    )
      await page.keyboard.press("h");
    await page.evaluate(() => (window.running = true));
    await page.waitForSelector("#rematch");
    console.log(await page.locator("#podium").innerText());
    await page.evaluate(() => (window.running = false));
    await page.keyboard.up("w");
  }
  for (let round = 0; round < 4; round++) {
    await drive(round ? "#rematch" : "#start");
    assert.equal(await page.locator(".standings small").count(), 6);
    const scores = await page.locator(".standings small").allInnerTexts();
    assert.equal(
      scores.reduce((sum, s) => sum + Number(s.match(/(\d+) PTS/i)[1]), 0),
      27 * (round + 1),
    );
  }
  await page.waitForTimeout(800);
  await page.screenshot({ path: "/tmp/cup-finish.jpg" });
  await click("#select");
  await click("#modes button:nth-child(3)");
  await click("#start");
  await click("#cups button:nth-child(3)");
  await click("#tracks button:nth-child(11)");
  await page.waitForTimeout(500);
  await page.screenshot({ path: "/tmp/timetrial.jpg" });
  await drive("#start");
  assert.ok(
    await page.evaluate(
      () =>
        JSON.parse(localStorage.getItem("ssk.v2.trial.pace90.10")).frames.length >
        3000,
    ),
  );
  await drive("#rematch");
  assert.ok(
    await page.evaluate(() => window.ghostSeen),
    "Ghost did not show a split",
  );
  assert.equal(errors.length, 0);
  console.log("Grand Prix and Time Trial replay passed.");
} finally {
  await b.close();
  await server.close();
}
