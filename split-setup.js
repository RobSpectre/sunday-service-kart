import { availableDevices, defaultDevices } from "./split-input.js";
import { names, colors, cars } from "./models.js";
import { cups, venues } from "./catalog.js";
import "./split-setup.css";

export function courseOptions(where) {
  return cups
    .map(
      (c) =>
        '<optgroup label="' +
        c.name +
        ' Cup">' +
        c.tracks
          .map(
            (i) =>
              '<option value="' +
              i +
              '" ' +
              (where === i ? "selected" : "") +
              ">" +
              venues[i] +
              "</option>",
          )
          .join("") +
        "</optgroup>",
    )
    .join("");
}

const hint = (id) =>
  id === "wasd"
    ? "Space · Hop   F · Use   E · Drop"
    : id === "arrows"
      ? "R Shift · Hop   Enter · Use   Comma · Drop"
      : id
        ? "Xbox layout"
        : "Press a controller button";

function swap(slots, i, value) {
  const other = slots.indexOf(value);
  if (other >= 0) slots[other] = slots[i];
  slots[i] = value;
}

// Transfer the seat choices to the room server on a static Pages build.
// Never open sockets or reserve seats from URL parameters alone.
export function splitLink(url, setup, code) {
  url.searchParams.set("split", setup.drivers.join(""));
  url.searchParams.set("devices", setup.devices.join(","));
  url.searchParams.set("track", setup.where);
  if (code) url.searchParams.set("room", code);
  return url.href;
}
export function splitFromLink(params) {
  const str = params.get("split");
  if (!/^[0-5]{2,4}$/.test(str) || new Set(str).size !== str.length) return;
  const where = Number(params.get("track"));
  const devices = (params.get("devices") || "").split(",");
  return {
    drivers: Array.from(str, Number),
    devices:
      devices.length === str.length &&
      new Set(devices).size === str.length &&
      devices.every((id) => /^(wasd|arrows|pad:\d+)$/.test(id))
        ? devices
        : [],
    where: Number.isInteger(where) && venues[where] ? where : 0,
  };
}

export function splitSetup({
  show,
  artwork,
  saved,
  code,
  message,
  race,
  online,
  back,
  where,
  who,
  transferred,
}) {
  const pick = (s) => document.querySelector(s);
  const drivers = saved?.drivers.slice() ?? [who, (who + 1) % names.length];
  let count = drivers.length;
  let assigned = !!saved?.devices.length;
  let devices = assigned ? saved.devices.slice() : defaultDevices(count);
  where = saved?.where ?? where;
  show(
    "Split screen",
    `
    <section id="crew">
      <div class="crew-head">
        <select aria-label="Local players" id="localCount">
          ${[2, 3, 4].map((n) => `<option value="${n}" ${n === count ? "selected" : ""}>${n} players</option>`).join("")}
        </select>
        <div class="crew-course"><div class="shot"></div><select aria-label="Course" id="localCourse">${courseOptions(where)}</select></div>
      </div>
      <div id="localSeats"></div>
      <div id="crewNote" role="status"></div>
      <div class="crew-go">
        <button id="localRace">Race here ▶</button>
        <button id="localHost">Host online</button>
        <form><input id="localCode" autocomplete="off" aria-label="Room code" placeholder="Code" maxlength="4" required pattern="[a-fA-F0-9]{4}"><button>Join</button></form>
      </div>
    </section>`,
    { Back: back },
  );
  const root = pick("#crew");
  const seats = pick("#localSeats");
  const room = pick("#localCode");
  room.value = code || "";
  function course() {
    where = Number(pick("#localCourse").value);
    artwork(pick(".crew-course"), where);
  }
  pick("#localCourse").onchange = course;
  course();
  let signature;
  function refresh() {
    const sources = availableDevices();
    const ids = sources.map((x) => x.id);
    signature = ids.join();
    if (!assigned) devices = ids.slice(0, count);
    const occupied = devices.filter((id) => ids.includes(id));
    const free = ids.filter((id) => !occupied.includes(id));
    for (let i = 0; i < count; i++)
      if (!ids.includes(devices[i])) devices[i] = free.shift();
    while (seats.children.length > count) seats.lastElementChild.remove();
    for (let i = 0; i < count; i++) {
      let el = seats.children[i];
      if (!el) {
        el = document.createElement("article");
        el.innerHTML = `<strong>P${i + 1}</strong><div></div>
          <select aria-label="P${i + 1} driver">${names.map((name, j) => `<option value="${j}">${name}</option>`).join("")}</select>
          <span></span><select aria-label="P${i + 1} controls"></select><small></small>`;
        seats.append(el);
        const [driver, device] = el.querySelectorAll("select");
        driver.onchange = () => {
          swap(drivers, i, Number(driver.value));
          refresh();
        };
        device.onchange = () => {
          if (device.value) {
            assigned = true;
            swap(devices, i, device.value);
          }
          refresh();
        };
      }
      const id = drivers[i];
      const [driver, device] = el.querySelectorAll("select");
      driver.value = id;
      el.style.setProperty(
        "--color",
        "#" + colors[id].toString(16).padStart(6, "0"),
      );
      const image = el.querySelector("div");
      if (image.dataset.id !== String(id)) {
        image.replaceChildren(
          pick("#drivers").children[id].querySelector("img").cloneNode(),
        );
        image.dataset.id = id;
      }
      el.querySelector("span").textContent = cars[id];
      device.innerHTML =
        (!devices[i] ? '<option value="">Connect pad</option>' : "") +
        sources
          .map(({ id, label }) => `<option value="${id}">${label}</option>`)
          .join("");
      device.value = devices[i] || "";
      el.querySelector("small").textContent = hint(devices[i]);
    }
    const missing = count - devices.filter(Boolean).length;
    pick("#crewNote").textContent =
      message ||
      (missing
        ? `Connect ${missing} more controller${missing === 1 ? "" : "s"} and press a button on each.`
        : room.value
          ? "The host picks the course when you join."
          : transferred
            ? "Ready on the room server. Host or join below."
            : "Share a keyboard or press a button on each controller.");
    for (const b of root.querySelectorAll("button")) b.disabled = !!missing;
  }
  pick("#localCount").onchange = (e) => {
    count = Number(e.target.value);
    while (drivers.length < count)
      drivers.push(names.findIndex((_, i) => !drivers.includes(i)));
    drivers.length = count;
    devices.length = count;
    message = "";
    refresh();
  };
  refresh();
  // Some browsers expose the second pad only after its first button press.
  const monitor = setInterval(() => {
    if (!root.isConnected || !root.closest("dialog[open]"))
      return clearInterval(monitor);
    if (
      availableDevices()
        .map((x) => x.id)
        .join() !== signature
    )
      refresh();
  }, 300);
  function launch(local, code) {
    refresh();
    if (devices.some((id) => !id)) return;
    const controls = devices
      .map(
        (id, i) =>
          `P${i + 1} · ${availableDevices().find((d) => d.id === id).label} · ${hint(id)}`,
      )
      .join("<br>");
    const config = { drivers, devices, where, controls };
    if (local) race(config);
    else online(config, code);
  }
  pick("#localRace").onclick = () => launch(true);
  pick("#localHost").onclick = () => launch(false);
  room.form.onsubmit = (e) => {
    e.preventDefault();
    launch(false, room.value.toUpperCase());
  };
  if (room.value) room.form.querySelector("button").focus();
  else if (transferred) pick("#localHost").focus();
}
