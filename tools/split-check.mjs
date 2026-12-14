// Exercise the actual production client, matching the check for single-seat rooms.
import { chromium } from "playwright";
import assert from "node:assert/strict";
const base = process.env.URL || "http://127.0.0.1:8080/";
const browser = await chromium.launch({
  executablePath: "/usr/bin/google-chrome",
  args: [
    "--enable-unsafe-swiftshader",
    "--disable-background-timer-throttling",
    "--disable-renderer-backgrounding",
    "--no-sandbox",
  ],
});
const errors = [];
async function open(pads, search = "") {
  const p = await browser.newPage({
    viewport: { width: 1080, height: 640 },
    reducedMotion: "reduce",
  });
  p.setDefaultTimeout(90000);
  p.on("pageerror", (e) => {
    errors.push(e.message);
    console.error(e);
  });
  await p.addInitScript((n) => {
    window.pads = Array.from({ length: n }, (_, index) => ({
      connected: true,
      index,
      mapping: "standard",
      id: "Xbox Controller",
      axes: [0, 0, 0, 0],
      buttons: Array.from({ length: 17 }, () => ({ pressed: false, value: 0 })),
    }));
    Object.defineProperty(navigator, "getGamepads", {
      value: () => window.pads,
    });
  }, pads);
  await p.goto(new URL(search, base).href, { waitUntil: "domcontentloaded" });
  return p;
}
const waitForSpeed = (p, count) =>
  p.waitForFunction((n) => {
    const values = [...document.querySelectorAll(".sv-speed strong")].map(
      (el) => Number(el.textContent),
    );
    return values.length === n && values.every((speed) => speed > 5);
  }, count);
async function accelerate(p) {
  await p.evaluate(() => {
    for (const pad of window.pads) pad.buttons[1] = { pressed: true, value: 1 };
  });
  await p.keyboard.down("w");
  await p.keyboard.down("ArrowUp");
}
try {
  const host = await open(2);
  await host.waitForSelector("#enter");
  await host.click("#splitScreen");
  await host.selectOption("#localCount", "4");
  await host.selectOption("#localCourse", "2");
  await host.selectOption('[aria-label="P1 driver"]', "3");
  await host.screenshot({ path: "/tmp/ssk-crew.png" });
  assert.deepEqual(
    await host
      .locator("#localSeats select:first-of-type")
      .evaluateAll((els) => els.map((el) => el.value)),
    ["3", "1", "2", "0"],
  );
  await host.click("#localHost");
  await host.waitForSelector("#invite");
  const code = (await host.locator("dialog h2").textContent()).split(" ").pop();
  assert.match(code, /^[0-9A-F]{4}$/);
  assert.equal(await host.locator(".seats .mine").count(), 4);
  assert.equal(await host.inputValue("#roomCourse"), "2");
  const guest = await open(0, "?room=" + code);
  await guest.click("#onlineSplit");
  assert.equal(await guest.inputValue("#localCode"), code);
  await guest.click("#crew form button");
  await host.waitForFunction(
    () => document.querySelectorAll(".seats button:disabled").length === 6,
  );
  assert.equal(await guest.locator(".seats .mine").count(), 2);
  await host.selectOption("#roomCourse", "0");
  await guest.waitForFunction(
    () => document.querySelector("#roomCourse")?.value === "0",
  );
  console.log(
    "Four host drivers and two guests share six seats. Course changes synchronized.",
  );
  await host.click("#launch");
  await Promise.all(
    [host, guest].map(async (p) => {
      await p.waitForSelector(".sv-pane");
      await accelerate(p);
    }),
  );
  await Promise.all([waitForSpeed(host, 4), waitForSpeed(guest, 2)]);
  await host.screenshot({ path: "/tmp/ssk-four.png" });
  await guest.screenshot({ path: "/tmp/ssk-two.png" });
  console.log("All six drivers accelerating in Chrome on a shared grid.");
  await host.keyboard.press("Escape");
  await host.getByRole("button", { name: "Leave room" }).click();
  await guest.keyboard.press("Escape");
  await guest.getByRole("button", { name: "Leave room" }).click();
  await guest.close();
  await host.click("#splitScreen");
  await host.selectOption("#localCount", "3");
  await host.click("#localRace");
  await host.waitForSelector(".sv-board #map");
  await host.keyboard.press("p");
  await host.getByRole("button", { name: "Resume" }).click();
  await host.keyboard.press("Escape");
  await host.getByRole("button", { name: "Exit race" }).click();
  await host.waitForSelector("#crew");
  assert.equal(await host.locator(".sv-deck").count(), 0);
  await host.keyboard.press("Escape");
  await host.click("#enter");
  await host.waitForSelector('main[data-screen="driver"]');
  assert.deepEqual(errors, []);
  console.log(
    "Three-player local map, pause, resume, exit and solo garage passed.",
  );
} finally {
  await browser.close();
}
