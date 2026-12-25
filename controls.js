import { getLayout, setLayout, padConnected, padActive } from "./gamepad.js";
const presets = {
  position: ["B / X", "A", "RB / RT", "LT", "LB", "Y / D-pad ↑"],
  letters: ["A / Y", "B", "RB / RT", "LT", "LB", "X / D-pad ↑"],
  classic: ["RT", "LT", "A", "B", "LB", "X / D-pad ↑"],
};
const labels = [
  "Accelerate",
  "Brake",
  "Jump · Drift · Trick",
  "Paint",
  "Exit · Enter · Take kart",
  "Look back",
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
    actions.innerHTML = keys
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
      .join(" · ");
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
      <p>Steer with the left stick or D-pad. Hold jump and steer as you land to drift. Tap jump again in the air for a trick.</p>
      <p>Menu pauses. View resets the kart. Click the right stick to cycle cameras.</p>
      <p>Navigate with the left stick or D-pad. B selects, A goes back and Y opens this guide. LB and RB change mode.</p>`
        : '<p id="padGuide"></p>'
    }`;
  dialog.querySelector("div").prepend(panel);
  const select = panel.querySelector("select");
  select.onchange = () => setLayout(select.value);
  refreshController();
}
