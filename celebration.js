import * as T from "three";
import { clock as formatTime } from "./championship.js";
import { venues } from "./catalog.js";
import { pose } from "./motion.js";
import { paceScale } from "./dynamics.js";
import { names, colors } from "./models.js";

const $ = (s) => document.querySelector(s);
const ordinal = (n) => n + (["", "st", "nd", "rd"][n] || "th");
// Keep the racing scene alive. The grid reforms behind the winner after
// a short camera cut. Positions in the parade never change the results.
export function parade({
  scene,
  cam,
  route,
  lighting,
  order,
  me,
  players = [me],
  time,
  start,
  home,
  track,
  cup,
  best,
  trial,
}) {
  const split = players.length > 1;
  const final = cup?.complete;
  const standings = cup?.standings.map((row) =>
    order.find((r) => r.id === row.id),
  );
  if (final) order = standings;
  const winner = order[0],
    rank = order.indexOf(me) + 1;
  const root = $("#race"),
    card = $("#podium");
  root.className = "parade";
  const record = !best || time < best;
  const title = trial
    ? record
      ? "New record!"
      : "Finish!"
    : final
      ? names[winner.id] + " takes the cup!"
      : names[winner.id] + " wins!";
  const subtitle = cup
    ? cup.name +
      " Cup · " +
      (final ? "Final standings" : "Race " + (cup.round + 1) + " / 4")
    : trial
      ? "Time trial"
      : "Sunday Service Kart";
  const rows = (standings ?? order)
    .map(
      (r, j) =>
        `<span class="${players.includes(r) ? "you" : ""}" style="--livery:#${colors[r.id].toString(16).padStart(6, "0")}"><i>${j + 1}</i> ${names[r.id]}${split && players.includes(r) ? "<small> P" + (players.indexOf(r) + 1) + (r.finished == null ? " · DNF" : "") + "</small>" : ""}${cup ? "<small> +" + cup.standings[j].gain + " · " + cup.standings[j].total + " pts</small>" : ""}</span>`,
    )
    .join("");
  const newBest = record && !trial && best ? " · NEW PB" : "";
  card.innerHTML = `<div class="laurels"><small>★ &nbsp;${subtitle}&nbsp; ★</small><b>${title}</b></div>
  <div class="finishing"><div class="result">${split ? players.length + " players" : trial ? (best ? "PB " + formatTime(best) : "First run") : ordinal(rank) + (final ? " overall" : " place")} <i>◆</i> ${formatTime(time)}${newBest} <span>♫ ${track}</span></div>
  <div class="standings">${trial ? "" : rows}</div>
  <div class="again"><button id="rematch">${cup ? (final ? "Race cup again" : "Next › " + venues[cup.tracks[cup.round + 1]]) : "Race again"}</button><button id="select">Change setup</button></div></div>`;
  $("#rematch").onclick = start;
  $("#select").onclick = home;
  const bits = new T.InstancedMesh(
    new T.BoxGeometry(0.11, 0.23, 0.018),
    new T.MeshBasicMaterial(),
    240,
  );
  bits.frustumCulled = false;
  const dummy = new T.Object3D();
  for (let j = 0; j < bits.count; j++)
    bits.setColorAt(
      j,
      new T.Color([0xffce0d, 0x0bfff2, 0xff4064, 0xffffff, 0x964bff][j % 5]),
    );
  scene.add(bits);
  for (const r of order) {
    Object.assign(r, {
      turn: 0,
      yaw: 0,
      heading: 0,
      air: 0,
      stunts: null,
      slide: 0,
      hit: 0,
      boost: 0,
      hopping: false,
      spin: 0,
      height: 0,
      ramp: null,
      rail: null,
      sideHop: 0,
      bank: 0,
      thrust: 0,
      pitch: 0,
      bump: 0,
      chain: 0,
      landed: -10,
      acceleration: 0,
      sideForce: 0,
      cheer: -10,
    });
    r.base.visible = true;
    r.aura.visible = false;
    r.base.traverse((o) => {
      if (o.isInstancedMesh) o.visible = false;
    });
    if (r.label) r.label.hidden = true;
  }
  let elapsed = 0;
  function draw(dt) {
    elapsed += dt;
    const d = 19 + elapsed * 27 * paceScale;
    const portrait = cam.aspect < 0.91;
    const { pos, f, side } = route.frame(d);
    for (const [j, r] of order.entries()) {
      const row = Math.ceil(j / 2);
      const lane = j === 0 ? 0 : (j % 2 ? 1 : -1) * (portrait ? 1.97 : 3.14);
      const x = lane + 0.32 * Math.sin(elapsed * 1.75 + j * 1.34);
      const p = route.frame(d - row * 4.5, x);
      r.v = 27;
      r.travel += r.v * dt * paceScale;
      r.base.position.copy(p.pos);
      r.turn = Math.cos(elapsed * 1.75 + j * 1.34) * 0.21;
      r.parade = elapsed;
      r.winner = j === 0;
      pose(r, time + elapsed, dt, p);
    }
    const swing = Math.sin(elapsed * 0.64) * (portrait ? 2 : 5.1);
    cam.position
      .copy(pos)
      .addScaledVector(f, portrait ? 9.6 : 6.1)
      .addScaledVector(side, swing);
    cam.position.y =
      route.height(cam.position.x, cam.position.z) +
      3.65 +
      0.95 * (1 + Math.sin(0.76 * elapsed));
    cam.lookAt(
      pos
        .clone()
        .addScaledVector(f, -1.8)
        .add(new T.Vector3(0, 0.81, 0)),
    );
    cam.fov = portrait ? 58 : 53;
    cam.updateProjectionMatrix();
    lighting(pos, f);
    for (let j = 0; j < bits.count; j++) {
      const phase = (j * 0.618 + elapsed * (0.22 + (j % 5) * 0.024)) % 1;
      dummy.position
        .copy(pos)
        .addScaledVector(f, 2.8 - (j % 23) * 0.87)
        .addScaledVector(
          side,
          Math.sin(j * 4.42) * 7.4 + Math.sin(j + elapsed * 3) * 0.86,
        );
      dummy.position.y += 9 - 9.3 * phase;
      dummy.rotation.set(j + elapsed * 6, j * 2 + elapsed * 4, phase * 10);
      dummy.updateMatrix();
      bits.setMatrixAt(j, dummy.matrix);
    }
    bits.instanceMatrix.needsUpdate = true;
  }
  return {
    draw,
    dispose() {
      root.className = "";
      card.innerHTML = "";
      bits.removeFromParent();
      bits.geometry.dispose();
      bits.material.dispose();
      bits.dispose();
    },
  };
}
