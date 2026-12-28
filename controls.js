import { keyName } from "./keyboard.js";
import { getLayout, setLayout, padConnected, padActive } from "./gamepad.js";
const presets = {
  position: ["B / X", "A", "RB / RT", "LT", "LB", "Y / D-pad ↑"],
  letters: ["A / Y", "B", "RB / RT", "LT", "LB", "X / D-pad ↑"],
  classic: ["RT", "LT", "A", "B", "LB", "X / D-pad ↑"],
};
export const padKeys = () => presets[getLayout()];
// Jump, slide and roll while out of the kart. The same in both games.
export const footKeys = () => ["A", "X", getLayout() === "classic" ? "LT" : "B"];

export function footHelp() {
  const [jump, slide, roll] = footKeys();
  return `<p><b>On foot</b> you run faster and faster. Press ${keyName("Space")} or ${jump} to jump, and hold it to leap over a kart.</p>
    <p>Press ${keyName("KeyC")}, or ${slide} on a controller, to slide. You can slide under paint or right into a kart. Press ${keyName("KeyG")}, or ${roll} on a controller, to roll out of the way.</p>
    <p>In split play, the arrows seat jumps with ${keyName("ShiftRight")}, slides with ${keyName("Quote")} and rolls with ${keyName("BracketLeft")}.</p>`;
}

export const trickHelp = `<p>In the air, tap jump for a flip or hold it for a grab. Let go before you land!
    Steer or brake to pick another trick. Do tricks one after another for a combo.</p>
    <p>Land with jump held for a wheelie. When your star is full, press brake and jump in the air.</p>`;

export function pedalHelp() {
  const [gas, brake, , , , rear] = padKeys();
  return `<p><b>Gas</b> · Hold ${keyName("KeyW")}, ${keyName("ArrowUp")}, ${gas} on a pad or Gas on screen.
    Press when <b>2</b> appears and hold through GO for a rocket start!</p>
    <p><b>Brake</b> · ${keyName("KeyS")}, ${keyName("ArrowDown")}, ${brake} on a pad or Brake. Release gas to coast.
    Hold ${keyName("KeyQ")}, ${rear} on a pad or Rear to look back.</p>`;
}

export function pedalHint(r, time, key) {
  if (r.onFoot || r.finished != null || r.ejection || r.crash) return "";
  if (time < -2) return r.gasDown ? "Release for boost" : key + " on 2";
  if (time < 0) {
    if (r.armed) return "Ready! Keep holding";
    if (r.gasDown) return "Normal start";
    return "Hold " + key + (time < -1 ? " now!" : " to go");
  }
  if (time < .84 && r.launch != null) return "Rocket start!";
  return time > .84 && r.v < .1 && !r.braking && !r.exploring ? "Hold " + key + " to go" : "";
}
const labels = [
  "Accelerate",
  "Brake · Fly down",
  "Jump · Drift · Trick · Fly up",
  "Paint",
  "Exit · Enter · Take kart or plane",
  "Look back",
  "On foot · Jump",
  "On foot · Slide",
  "On foot · Dodge roll",
];
export function refreshController() {
  document.body.classList.toggle("using-pad", padActive());
  const connected = padConnected();
  const icon = document.querySelector("#controller");
  icon.classList.toggle("connected", connected);
  icon.title = connected
    ? "Controller connected · Y for layout"
    : "Controller layout";
  const select = document.querySelector("#padLayout");
  if (!select) return;
  select.value = getLayout();
  const status = document.querySelector("#padStatus");
  if (status)
    status.textContent = connected
      ? "Connected"
      : "Press a button on your controller to connect";
  const keys = presets[getLayout()];
  const actions = document.querySelector("#padActions");
  if (actions)
    actions.innerHTML = [...keys, ...footKeys()]
      .map(
        (key, i) =>
          `<div><span>${labels[i]}</span><strong>${key
            .split(" / ")
            .map((k) => `<kbd class="pad-${k}">${k}</kbd>`)
            .join(" ")}</strong></div>`,
      )
      .join("");
  const short = document.querySelector("#padGuide");
  if (short)
    short.textContent = keys
      .map((k, i) => k + " " + ["gas", "brake", "jump", "paint", "kart", "look back"][i])
      .join(" · ") + ". On foot " + footKeys()
      .map((k, i) => k + " " + ["jump", "slide", "roll"][i]).join(" · ");
}

export function controllerPanel(dialog, full) {
  const panel = document.createElement("section");
  panel.className = "pad-panel" + (full ? " full" : "");
  panel.innerHTML = `
    <label for="padLayout">${full ? "Layout" : "Controller"}</label>
    <select id="padLayout">
      <option value="position">Kart positions</option>
      <option value="letters">Match letters</option>
      <option value="classic">Trigger throttle</option>
    </select>
    ${
      full
        ? `<div id="padStatus" role="status"></div>
      <div id="padActions"></div>
      <p>Steer with the left stick or D-pad. Hold jump and steer as you land to drift.</p>
      ${trickHelp}
      <p>On foot, walk with the left stick and aim with the right one.</p>
      <p>Menu pauses. View resets the kart. Click the right stick to cycle cameras.</p>
      <p>Navigate with the left stick or D-pad. B selects, A goes back and Y opens this guide. LB and RB change mode.</p>`
        : '<p id="padGuide"></p>'
    }`;
  dialog.querySelector("div").prepend(panel);
  const select = panel.querySelector("select");
  select.onchange = () => setLayout(select.value);
  refreshController();
}
