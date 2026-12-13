import { chromium } from "playwright";
import assert from "node:assert/strict";
const url = process.env.URL || "http://127.0.0.1:8080/";
const b = await chromium.launch({
  executablePath: "/usr/bin/google-chrome",
  args: [
    "--no-sandbox",
    "--enable-unsafe-swiftshader",
    "--disable-background-timer-throttling",
    "--disable-renderer-backgrounding",
  ],
});
try {
  const pages = [],
    errors = [];
  for (let i = 0; i < 2; i++) {
    const p = await b.newPage({ viewport: { width: 860, height: 580 } });
    p.on("pageerror", (e) => {
      errors.push(e);
      console.log(e);
    });
    p.on("console", (m) => {
      if (m.type() === "error") console.log(m.text().slice(0, 500));
    });
    pages.push(p);
  }
  const [a, c] = pages;
  // Join a keyboard driver from a second browser using the real gamepad poll.
  await c.addInitScript(() => {
    const pad = {
      connected: true,
      id: "Xbox Wireless Controller",
      index: 0,
      mapping: "standard",
      axes: [0, 0, 0, 0],
      buttons: Array.from({ length: 17 }, () => ({ pressed: false, value: 0 })),
    };
    window.drive = (x) => {
      pad.buttons[1] = { pressed: true, value: 1 };
      pad.axes[0] = x;
    };
    Object.defineProperty(navigator, "getGamepads", { value: () => [pad] });
  });
  const pressures = new Set();
  a.on("websocket", (socket) => {
    socket.on("framereceived", ({ payload }) => {
      const frame = JSON.parse(payload);
      if (Array.isArray(frame) && (frame[1] & 9) === 9)
        pressures.add(frame[1] >>> 15);
    });
  });
  await Promise.all(pages.map((p) => p.goto(url)));
  for (const p of pages) await p.keyboard.press("Escape");
  await a.screenshot({ path: "/tmp/online.jpg" });
  for (const p of pages) await p.click("#online");
  await a.click("#create");
  await a.waitForSelector("#invite");
  const code = (await a.locator("dialog h2").innerText()).split(" ").at(-1);
  console.log("Room", code);
  await c.fill("#code", code);
  await c.click("form button");
  await c.locator(".seats button").nth(2).click();
  await a.waitForFunction(
    () => document.querySelectorAll(".seats button")[2].disabled,
  );
  await a.screenshot({ path: "/tmp/lobby.jpg" });
  await a.selectOption(".lobby select", { value: "10" });
  await c.waitForFunction(
    () => document.querySelector(".lobby select").value === "10",
  );
  await a.click("#launch");
  await Promise.all(
    pages.map(async (p, i) => {
      await p.waitForSelector("#race canvas:not(#map)", { timeout: 60000 });
      await p.waitForSelector("#loading", { state: "hidden" });
      if (i) {
        await p.bringToFront();
        await p.waitForFunction(() =>
          document.querySelector("#controller.connected"),
        );
        await p.evaluate(() =>
          requestAnimationFrame(() =>
            requestAnimationFrame(() => window.drive(0.35)),
          ),
        );
        await p.waitForFunction(() =>
          document.querySelector("#hop").textContent.includes("RB"),
        );
        for (let n = 0; !pressures.size && n < 200; n++)
          await p.waitForTimeout(50);
        await p.evaluate(() => window.drive(0.65));
      } else await p.keyboard.down("w");
      await p.waitForFunction(
        () => parseInt(document.querySelector("#speed").textContent) > 20,
        null,
        { timeout: 90000 },
      );
      await p.screenshot({ path: "/tmp/online" + i + ".jpg" });
      console.log(i, await p.locator("#speed").innerText());
    }),
  );
  assert.ok(
    pressures.size >= 2 && [...pressures].every((n) => n > 0 && n < 255),
    "Expected two distinct partial steering inputs on the other client",
  );
  console.log("Analog steering reached the keyboard player", [...pressures]);
  await c.close();
  await a.keyboard.press("Escape");
  await a.fill("#musicVolume", "31");
  await a.fill("#effectsVolume", "74");
  const saved = await a.evaluate(() =>
    JSON.parse(localStorage.getItem("ssk.v2.audio")),
  );
  assert.equal(saved.music, 0.31);
  assert.equal(saved.effects, 0.74);
  await a.getByText("Leave room").click();
  assert.equal(errors.length, 0);
} finally {
  await b.close();
}
