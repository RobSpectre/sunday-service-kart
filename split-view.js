import { fiveKick } from "./pal-moves.js";
import { MathUtils, PerspectiveCamera, Vector2, Vector3, Vector4 } from "three";
import { colors, names, MPS_PER_MPH } from "./models.js";
import { driftMeter } from "./driving.js";
import { turboPulse, way } from "./dynamics.js";
import { actionHUD, paintHUD, paintStatus } from "./paint-hud.js";
import { footMoves } from "./foot-hud.js";
import { afoot, footSpeed } from "./footwork.js";
import { footCamera } from "./foot-aim.js";
import { flightCamera } from "./aircraft-view.js";
import { flightHint, parkedHint } from "./aircraft-hud.js";
import { pedalHint } from "./controls.js";
import { landingSoon } from "./crash.js";
import { crashPull, followHeight } from "./crash-view.js";
import { chaseDirection, inView, lookAhead, trailSpeed, travelView } from "./motion.js";
import { starStrip } from "./party-hud.js";
import { trickHUD } from "./trick-hud.js";
import { drivingNotice, raceLaps } from "./race-finish.js";
import { ordinal } from "./starting-grid.js";

const { clamp, damp } = MathUtils;
const paint = (r) => "#" + colors[r.id].toString(16).padStart(6, "0");
function text(element, value) {
  if (element.textContent !== value) element.textContent = value;
}

// Each seat has its own spring history, even when two karts trade places.
function chaseCamera(far) {
  const camera = new PerspectiveCamera(60, 1, 0.08, far);
  const heading = new Vector3(),
    forward = new Vector3(),
    target = new Vector3();
  const trail = {};
  let surge = 0,
    rise = 0,
    offset = 0,
    pitch = 0,
    look = 0;
  return function aim(r, route, ground, aspect, dt, time) {
    const shown = r.shown ?? r;
    const view = travelView(trail, r, ground, dt);
    const { pos, f, side, grade, facing } = view;
    const ahead = lookAhead(trail, r, view, route, shown);
    const age = time - (r.landed ?? -10);
    const landing =
      age < 0.24 && r.boost - time <= 0.23 && !(r.turboEnd > time);
    const boost =
      time >= 0 && r.boost > time && !r.braking && !landing
        ? 1 + 0.31 * turboPulse(r, time)
        : 0;
    const speed = trailSpeed(trail, r, dt);
    surge = damp(surge, boost, boost > surge ? 16 : 6, dt);
    rise = followHeight(rise, r, dt);
    const pull = crashPull(trail, r, dt);
    offset = damp(
      offset,
      way(r) * r.lateral * 0.06 + r.yaw * 0.84,
      8,
      dt,
    );
    pitch = damp(pitch, grade * 0.52 + ahead.grade * 0.23, 7, dt);
    look = damp(
      look,
      clamp(ahead.f.dot(side) * 3 + r.heading * 2.4, -2.3, 2.3),
      6,
      dt,
    );
    chaseDirection(heading, f, dt);
    forward.copy(f).lerp(heading, 0.52).normalize();

    const sign = r.rear ? -1 : 1;
    const zoom = [0, 2.2, -1.42][r.view] ?? 0;
    // Narrow panes need more road on both sides during a drift.
    const narrow = clamp((1.2 - aspect) / 0.5, 0, 1);
    const sway = 1 - 0.47 * narrow;
    const back = 7.45 + 1.55 * narrow + zoom + surge * 0.45 + trail.stretch + 2.6 * pull;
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
      rise * 0.64 +
      0.8 * pull;
    target
      .copy(pos)
      .addScaledVector(f, sign * 6.7)
      .addScaledVector(
        side,
        (r.exploring ? 0 : -r.x * facing * (0.24 - narrow * 0.18)) + sign * (look + r.yaw * 0.74) * sway,
      );
    target.y += 0.81 + rise * 0.72 + sign * pitch * 6.7;
    camera.lookAt(target);
    camera.rotateZ(-r.yaw * 0.031 - look * 0.012);
    camera.aspect = aspect;
    camera.fov =
      57 + speed ** 2 * 10 + surge * 8.4 + Math.abs(r.yaw) * 1.6 + 3 * narrow;
    camera.updateProjectionMatrix();
    if (r.flying || r.falling) flightCamera(camera, r, trail, dt, r.rear, route);
    else {
      trail.flight = null;
      if (r.onFoot) footCamera(camera, r, r.rear);
    }
    fiveKick(camera, r, time);
    return { camera, view };
  };
}

function updateGuide(el, r, route, time, ground) {
  let cue = "",
    side = 0;
  if (r.rear) cue = "rear";
  else if (!r.cut && !r.exploring && time >= 0 && r.finished == null) {
    const fork = route.cuts.find((c) => route.wrap(c.start - r.d) < 83);
    if (fork) {
      cue = "fork";
      side = fork.side;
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
  if (r.slide) {
    label = r.level === 4 ? "Release!" : "Drift";
    level = r.level;
    fill = driftMeter(r.charge);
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

function playerHUD(root, r, index, route, racers, sky, beep) {
  const pane = document.createElement("section");
  pane.className = "sv-pane";
  pane.style.setProperty("--paint", paint(r));
  pane.innerHTML = `
    <div class="sv-tag"><b>P${index + 1}</b><span>${names[r.id]}</span></div>
    <div class="sv-coins"></div>
    <div class="star-strip" role="img"></div>
    <div class="sv-item" role="img"></div>
    <div class="sv-guide">
      <svg viewBox="0 0 60 50" aria-hidden="true">
        <path class="fork" d="M12 44V6M12 34L34 12H48M32 5H54V28"/>
        <path class="bend" d="M10 44V31Q10 21 22 21H50M35 6L50 21L35 36"/>
      </svg>
    </div>
    <div class="sv-rank"><strong></strong><sup></sup><span></span></div>
    <div class="sv-speed"><strong></strong> mph</div>
    <div class="sv-charge"></div>
    <div class="sv-pedal"></div>
    <div class="sv-call"></div>`;
  root.append(pane);
  const find = (s) => pane.querySelector(s);
  const rank = find(".sv-rank strong"),
    suffix = find("sup"),
    lap = find(".sv-rank span");
  const coins = find(".sv-coins"),
    speed = find(".sv-speed strong");
  const charge = find(".sv-charge"),
    pedal = find(".sv-pedal"),
    call = find(".sv-call"),
    guide = find(".sv-guide");
  const action = actionHUD(find(".sv-item"));
  const panel = paintHUD(pane, r, racers, undefined, undefined, sky);
  const stars = starStrip(find(".star-strip"), r);
  const moves = footMoves(pane, r, null, ["Jump", "Slide", "Roll"]);
  const tricks = trickHUD(pane, r, beep);
  return (ground, time, place) => {
    text(rank, String(place));
    text(suffix, ordinal(place));
    text(lap, `Lap ${r.lap}/${raceLaps} · ${r.cc}cc`);
    text(coins, String(r.coins).padStart(2, "0"));
    text(speed, String(Math.round((afoot(r) ? footSpeed(r) : r.v) / MPS_PER_MPH)));
    pane.classList.toggle("leading", place === 1);
    pane.classList.toggle("boosting", time > 0 && r.boost > time && !r.braking);
    pane.classList.toggle(
      "offroad",
      !r.air && !r.flying && !r.falling && (r.exploring ? !r.exploring.paved : Math.abs(r.x) > (r.cut ? 3.35 : 6.65)),
    );
    const throwKey = afoot(r) ? r.throwKey : r.dropKey;
    action(r, time, r.itemKey, throwKey);
    panel.update(time, r.swapKey, throwKey);
    moves.update(...r.footKeys);
    stars(time, r.itemKey, r.rear);
    tricks.update(time);
    updateGuide(guide, r, route, time, ground);
    if (r.finished != null) text(charge, "");
    else updateCharge(charge, r, time);
    call.classList.toggle("start", time < 0.72);
    text(pedal, landingSoon(r) ? "Save it! · " + r.hopKey :
      flightHint(r, time, { gas: r.gasKey, down: r.brakeKey, up: r.hopKey, fire: r.itemKey, drop: r.dropKey }) ||
      pedalHint(r, time, r.gasKey) || parkedHint(r, sky, r.swapKey));
    text(call, time < 0 ? String(Math.ceil(-time))
      : time < 0.72 ? "Go!"
      : (!r.returning && drivingNotice(r, r.resetKey, time)) || paintStatus(r, time));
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
  far = 210,
  renderer,
  scene,
  route,
  racers,
  players,
  lighting,
  ranking,
  radar,
  drawCrates,
  drawPaint,
  drawZelda,
  playground,
  sky,
  beep,
}) {
  const race = document.querySelector("#race");
  const map = race.querySelector("#map");
  const root = document.createElement("div");
  root.className = "sv-deck";
  const views = players.map((r, i) => ({
    racer: r,
    aim: chaseCamera(far),
    hud: playerHUD(root, r, i, route, racers, sky, beep),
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
    atPointer(x, y) {
      const cols = root.dataset.layout === "rows" ? 1 : 2;
      const rows = root.dataset.layout === "columns" ? 1 : 2;
      const seat = Math.floor(y * rows) * cols + Math.floor(x * cols);
      const pane = views[seat];
      if (pane?.camera) return { cam: pane.camera, r: pane.racer, x: x * cols % 1, y: y * rows % 1 };
    },
    draw(dt, time) {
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
          const ground = r.shown?.ground ?? route.frame(r.d, r.x, r.cut);
          const { camera: cam, view: seen } = view.aim(r, route, ground, width / height, dt, time);
          view.camera = cam;
          r.buddy?.update(time, r.stars, cam);
          view.hud(ground, time, order.indexOf(r) + 1);
          if (!i && board) radar?.draw(dt, seen.f);
          const x = (i % cols) * width;
          const y = (rows - 1 - Math.floor(i / cols)) * height;
          renderer.setViewport(x, y, width, height);
          renderer.setScissor(x, y, width, height);
          for (const other of racers) {
            const gap =
              route.wrap(other.d - r.d + route.length / 2) - route.length / 2;
            // Keep a tall rival directly behind from filling the chase camera.
            const behind = Math.abs(other.x - r.x) < 2.5 ? -0.9 : -3.3;
            other.base.visible = other === r || inView(r, gap, seen.facing, r.rear, behind);
          }
          playground?.draw(r, time, r.rear);
          drawCrates(time, racers, r, seen.f);
          drawPaint(r, time, cam);
          drawZelda(time,r);
          lighting(ground.pos, seen.f);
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
