import { MathUtils, PerspectiveCamera, Vector2, Vector3, Vector4 } from "three";
import { colors, names, MPS_PER_MPH } from "./models.js";
import { driftMeter } from "./driving.js";
import { turboPulse } from "./dynamics.js";
import { itemReel } from "./pickups.js";
import { clock } from "./championship.js";

const { clamp, damp } = MathUtils;
const suffix = ["", "st", "nd", "rd", "th", "th", "th"];
const paint = (r) => "#" + colors[r.id].toString(16).padStart(6, "0");
function text(element, value) {
  if (element.textContent !== value) element.textContent = value;
}

// Each seat has its own spring history, even when two karts trade places.
function chaseCamera() {
  const camera = new PerspectiveCamera(60, 1, 0.08, 210);
  const heading = new Vector3(),
    forward = new Vector3(),
    target = new Vector3();
  let speed = 0,
    surge = 0,
    rise = 0,
    offset = 0,
    pitch = 0,
    look = 0;
  return function aim(r, route, ground, aspect, dt, time) {
    const { pos, f, side, grade } = ground;
    const ahead = route.frame(r.d + Math.min(22, r.v * 0.46), r.x, r.cut);
    const age = time - (r.landed ?? -10);
    const landing =
      age < 0.24 && r.boost - time <= 0.23 && !(r.turboEnd > time);
    const boost =
      time >= 0 && r.boost > time && !r.braking && !landing
        ? 1 + 0.31 * turboPulse(r, time)
        : 0;
    speed = damp(speed, Math.min(1, r.v / 38), 5, dt);
    surge = damp(surge, boost, boost > surge ? 16 : 6, dt);
    rise = damp(rise, r.height, 10, dt);
    offset = damp(
      offset,
      r.lateral * 0.082 + r.yaw * 0.84 + (r.wall?.side || 0) * 2.7,
      8,
      dt,
    );
    pitch = damp(pitch, grade * 0.52 + ahead.grade * 0.23, 7, dt);
    look = damp(
      look,
      clamp(ahead.f.dot(side) * 2.4 + r.heading * 2, -1.9, 1.9),
      7,
      dt,
    );
    if (!heading.lengthSq()) heading.copy(f);
    heading.lerp(f, 1 - Math.exp(-11 * dt)).normalize();
    forward.copy(f).lerp(heading, 0.52).normalize();

    const sign = r.rear ? -1 : 1;
    const zoom = [0, 2.2, -1.42][r.view] ?? 0;
    // Narrow panes need more road on both sides during a drift or wall ride.
    const narrow = clamp((1.2 - aspect) / 0.5, 0, 1);
    const sway = 1 - 0.47 * narrow;
    const back = 7.45 + 1.55 * narrow + zoom + surge * 0.45;
    const kick =
      age > 0 && age < 0.38 ? Math.sin(age * 19) * Math.exp(-age * 9) : 0;
    camera.position
      .copy(pos)
      .addScaledVector(forward, -sign * back)
      .addScaledVector(side, -sway * offset);
    camera.position.y +=
      4.65 -
      sign * pitch * back -
      Math.min(0.23, (r.impactSpeed ?? 0) * 0.012) * kick +
      zoom * 0.55 -
      0.52 * speed -
      0.29 * Math.abs(r.yaw) +
      rise * 0.64;
    target
      .copy(pos)
      .addScaledVector(f, sign * 6.7)
      .addScaledVector(
        side,
        -r.x * (0.24 - narrow * 0.18) + sign * (look + r.yaw * 0.74) * sway,
      );
    target.y += 0.81 + rise * 0.72 + sign * pitch * 6.7;
    camera.lookAt(target);
    camera.rotateZ(-r.yaw * 0.031 - r.turn * 0.009);
    camera.aspect = aspect;
    camera.fov =
      59 + speed * 5 + surge * 8.4 + Math.abs(r.yaw) * 1.6 + 3 * narrow;
    camera.updateProjectionMatrix();
    return camera;
  };
}

function updateGuide(el, r, route, time, ground) {
  let cue = "",
    side = 0;
  if (r.rear) cue = "rear";
  else if (!r.cut && time >= 0 && r.finished == null) {
    const fork = route.cuts.find((c) => route.wrap(c.start - r.d) < 83);
    const wall =
      !r.wall &&
      !r.air &&
      !r.rail &&
      route.walls.find((w) => route.wrap(w.start - r.d) < 68);
    if (fork || wall) {
      cue = fork ? "fork" : "wall";
      side = (fork || wall).side;
    } else {
      side = ground.side.dot(route.frame(r.d + 44).f);
      if (Math.abs(side) > 0.57) cue = "bend";
    }
  }
  if (el.dataset.cue !== cue) el.dataset.cue = cue;
  el.classList.toggle("left", !!cue && side < 0);
}

function updateCharge(el, r, time) {
  let label = "",
    level = 1,
    fill = 0;
  if (time >= -1 && time < 0) {
    label = r.armed ? "Ready!" : r.pedalAt != null ? "Tap gas" : "Gas now!";
    level = r.armed ? 4 : 1;
    fill = r.armed ? 1 : 1 + time;
  } else if (r.wall) {
    label = "Wall";
    level = 3;
    fill = r.wallPower;
  } else if (r.slide) {
    label = r.level === 4 ? "Release!" : "Drift";
    level = r.level;
    fill = driftMeter(r.charge);
  } else if (r.chain && !r.hopping) {
    label = r.trickName + (r.chain > 1 ? " ×" + r.chain : "");
  } else if (r.turboEnd > time && r.boost > time) {
    label = "Turbo";
    fill = (r.turboEnd - time) / (r.turboEnd - r.turboStart);
    level = r.turboLevel;
  } else if (r.draft > 0) {
    label = "Draft";
    fill = r.draft;
  }
  text(el, label);
  if (label) {
    if (el.dataset.level !== String(level)) el.dataset.level = level;
    el.style.setProperty("--fill", clamp(fill, 0, 1));
  }
}

function playerHUD(root, r, index, route, cue) {
  const pane = document.createElement("section");
  pane.className = "sv-pane";
  pane.style.setProperty("--paint", paint(r));
  pane.innerHTML = `
    <div class="sv-tag"><b>P${index + 1}</b><span>${names[r.id]}</span></div>
    <div class="sv-coins"></div>
    <div class="sv-item" role="img"></div>
    <div class="sv-guide">
      <svg viewBox="0 0 60 50" aria-hidden="true">
        <path class="fork" d="M12 44V6M12 34L34 12H48M32 5H54V28"/>
        <path class="bend" d="M10 44V31Q10 21 22 21H50M35 6L50 21L35 36"/>
        <path class="wall" d="M7 44Q32 38 31 15M18 21L33 9L42 25M54 6V44"/>
      </svg>
    </div>
    <div class="sv-rank"><strong></strong><sup></sup><span></span></div>
    <div class="sv-speed"><strong></strong> mph</div>
    <div class="sv-charge"></div>
    <div class="sv-call"></div>`;
  root.append(pane);
  const find = (s) => pane.querySelector(s);
  const rank = find(".sv-rank strong"),
    ordinal = find("sup"),
    lap = find(".sv-rank span");
  const coins = find(".sv-coins"),
    speed = find(".sv-speed strong");
  const charge = find(".sv-charge"),
    call = find(".sv-call"),
    guide = find(".sv-guide");
  const reel = itemReel(find(".sv-item"), cue);
  return (ground, time, place, deadline, waiting) => {
    text(rank, String(place));
    text(ordinal, suffix[place]);
    text(lap, "Lap " + clamp(Math.floor(r.d / route.length) + 1, 1, 3) + "/3");
    text(coins, String(r.coins).padStart(2, "0"));
    text(speed, String(Math.round(r.v / MPS_PER_MPH)));
    pane.classList.toggle("leading", place === 1);
    pane.classList.toggle("boosting", time > 0 && r.boost > time && !r.braking);
    pane.classList.toggle(
      "offroad",
      !r.wall && !r.air && Math.abs(r.x) > (r.cut ? 3.35 : 6.65),
    );
    reel(r, time, false, r.itemKey ?? "");
    updateGuide(guide, r, route, time, ground);
    if (waiting || r.finished != null) text(charge, "");
    else updateCharge(charge, r, time);
    const seconds = Number.isFinite(deadline)
      ? Math.max(0, Math.ceil(deadline - time))
      : null;
    call.classList.toggle("start", !waiting && time < 0.72);
    text(
      call,
      waiting
        ? "Waiting for racers…"
        : time < 0
          ? String(Math.ceil(-time))
          : time < 0.72
            ? "Go!"
            : r.finished != null
              ? "Finish! " + clock(r.finished)
              : seconds != null
                ? "Final sprint · " + seconds + "s"
                : "",
    );
  };
}

// The fourth panel in a three-player race belongs to the whole room.
function standings(root, racers, players, map) {
  const board = document.createElement("aside");
  board.className = "sv-board";
  const order = document.createElement("ol");
  const rows = new Map();
  for (const r of racers) {
    const row = document.createElement("li");
    const seat = players.indexOf(r);
    row.style.setProperty("--paint", paint(r));
    row.innerHTML = `<b></b><span>${names[r.id]}</span>${seat >= 0 ? `<em>P${seat + 1}</em>` : ""}`;
    rows.set(r, row);
    order.append(row);
  }
  if (map) board.append(map);
  board.append(order);
  root.append(board);
  return (ranking) =>
    ranking.forEach((r, i) => {
      const row = rows.get(r);
      if (row.style.order === String(i)) return;
      row.style.order = i;
      text(row.firstChild, String(i + 1));
    });
}

export function splitView({
  renderer,
  scene,
  route,
  racers,
  players,
  lighting,
  ranking,
  radar,
  drawCrates,
  itemCue,
}) {
  const race = document.querySelector("#race");
  const map = race.querySelector("#map");
  const root = document.createElement("div");
  root.className = "sv-deck";
  // Reuse the inline art from the solo item reel for every independent roll.
  const art = race.querySelector("#item").style;
  for (const key of art)
    if (key.startsWith("--loot"))
      root.style.setProperty(key, art.getPropertyValue(key));
  const views = players.map((r, i) => ({
    racer: r,
    aim: chaseCamera(),
    hud: playerHUD(root, r, i, route, !i && itemCue ? itemCue : () => {}),
  }));
  const board =
    players.length === 3 ? standings(root, racers, players, map) : null;
  race.append(root);
  race.classList.add("split-play");
  const size = new Vector2(),
    viewport = new Vector4(),
    scissor = new Vector4();
  const order = racers.slice();
  // The single dynamic shadow camera follows one driver. Keep each kart's
  // contact shadow, avoiding a full shadow-map redraw for every seat.
  const shadows = renderer.shadowMap.enabled;
  renderer.shadowMap.enabled = false;
  return {
    draw(dt, time, deadline, waiting = false) {
      renderer.getSize(size);
      const cols = players.length > 2 || size.x >= 1.4 * size.y ? 2 : 1;
      const rows = players.length > 2 || cols === 1 ? 2 : 1;
      const layout = rows === 1 ? "columns" : cols === 1 ? "rows" : "grid";
      if (root.dataset.layout !== layout) root.dataset.layout = layout;
      const width = size.x / cols,
        height = size.y / rows;
      order.sort(ranking);
      board?.(order);
      renderer.getViewport(viewport);
      renderer.getScissor(scissor);
      const clipped = renderer.getScissorTest();
      renderer.setScissorTest(true);
      try {
        for (const [i, view] of views.entries()) {
          const r = view.racer;
          const ground = route.frame(r.d, r.x, r.cut);
          const cam = view.aim(r, route, ground, width / height, dt, time);
          view.hud(ground, time, order.indexOf(r) + 1, deadline, waiting);
          if (!i && board) radar?.draw(dt, ground.f);
          const x = (i % cols) * width;
          const y = (rows - 1 - Math.floor(i / cols)) * height;
          renderer.setViewport(x, y, width, height);
          renderer.setScissor(x, y, width, height);
          for (const other of racers) {
            const gap =
              route.wrap(other.d - r.d + route.length / 2) - route.length / 2;
            const ahead = r.rear ? -gap : gap;
            // Keep a tall rival directly behind from filling the chase camera.
            const behind = Math.abs(other.x - r.x) < 2.5 ? -0.9 : -3.3;
            other.base.visible = ahead >= behind && ahead < 135;
          }
          drawCrates(time, racers, r, ground.f);
          lighting(ground.pos, ground.f);
          renderer.render(scene, cam);
        }
      } finally {
        for (const r of racers) r.base.visible = true;
        renderer.setViewport(viewport);
        renderer.setScissor(scissor);
        renderer.setScissorTest(clipped);
      }
    },
    dispose() {
      if (!root.isConnected) return;
      if (map && root.contains(map)) race.append(map);
      root.remove();
      race.classList.remove("split-play");
      renderer.shadowMap.enabled = shadows;
    },
  };
}
