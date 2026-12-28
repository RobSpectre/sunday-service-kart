import { localVenues } from "./catalog.js";
import * as T from "three";
import { clock as formatTime } from "./championship.js";
import { pose } from "./motion.js";
import { paceScale } from "./dynamics.js";
import { names, colors } from "./models.js";
import { gapText } from "./lap-pace.js";
import { raceLaps, raceDistance } from "./race-finish.js";
import { ordinal } from "./starting-grid.js";
import { dropTricks } from "./tricks.js";
import { bestCombo } from "./trick-hud.js";

const $ = (s) => document.querySelector(s);
// Keep the racing scene alive. The grid reforms behind the winner after
// a short camera cut. Positions in the parade never change the results.
export function parade({
  network,
  scene,
  playground,
  cam,
  route,
  lighting,
  order,
  me,
  players = [me],
  time,
  start,
  nextCourse,
  home,
  best,
  party,
  newStars = 0,
  replayLabel = "Race again",
}) {
  const split = players.length > 1;
  const winner = order[0],
    rank = order.indexOf(me) + 1;
  const root = $("#race"),
    card = $("#podium");
  root.className = "parade";
  const rows = order.map((r, j) => {
    const seat = players.indexOf(r);
    const color = colors[r.id].toString(16).padStart(6, "0");
    const score = network
      ? `<small>${r.tags} tags · ${r.stars} ★ · ${r.highFives} high fives${network.circuit?" · "+network.points[r.id]+" pts":""}</small>`
      : split && seat >= 0
      ? r.finished == null ? `<small>P${seat + 1} · Time's up</small>`
        : `<small>P${seat + 1}${party ? " · ★ " + r.stars + "/6" : ""} · ${r.tags} tags</small>` : "";
    const mark = r.finished != null ? formatTime(r.finished)
      : network ? r.progress+"% of race"
      : Math.max(0, Math.min(99, Math.floor(100 * raceDistance(r) / (raceLaps * route.length)))) + "% of race";
    return `<span class="${seat >= 0 ? "you" : ""}" style="--livery:#${color}"><i>${j + 1}</i> ${names[r.id]}<small>${mark}</small>${score}</span>`;
  }).join("");
  const newBest = best && me.finished != null ? " · " + gapText(me.finished - best, true) : "";
  const finishers = players.filter(r => r.finished != null);
  const stars = Math.max(0, ...finishers.map(r => r.stars));
  const note = newStars > 0 ? ` · +${newStars} for the star book!` : stars === 6 ? " · Perfect race!" : "";
  const champion = finishers.find(r => r.highFives === 3 && r.stars === 6);
  const pal = champion ?? finishers.reduce((a, b) => a.highFives > b.highFives ? a : b, finishers[0] ?? winner);
  const bonus = pal.highFives === 3 ? "Duck parade!" + (champion ? " Crown earned!" : "") : pal.highFives + "/3 high fives";
  const prize = party && finishers.length ? `<span>${split ? "Team best " : ""}★ ${stars}/6${note} · ${bonus}</span>` : "";
  const combo = bestCombo(players);
  const summary = split
    ? `${players.length} players <i>◆</i> ${finishers.reduce((sum, r) => sum + r.tags, 0)} paint tags ${prize} ${combo}`
    : me.finished == null ? "Time's up " + combo
    : `${rank}${ordinal(rank)} place <i>◆</i> ${formatTime(me.finished)}${newBest} · ${me.tags} paint tags ${prize} ${combo}`;
  card.innerHTML = `<div class="laurels"><small>★ Paintball Party · ${me.cc}cc ★</small><b>${names[winner.id]} wins!</b></div>
  <div class="finishing"><div class="result">${summary}</div>
  <div class="standings">${rows}</div>
  <div class="again"><button id="rematch">${replayLabel}</button>${nextCourse ? '<button id="nextCourse">Next course</button>' : ""}<button id="select">${nextCourse ? "Menu" : "Main menu"}</button></div></div>`;
  let countdown;
  if(network){
    if(network.circuit && network.lapMs>0)
      card.querySelector(".laurels small").textContent="Fastest lap +1 · "+names[network.fastest]+" · "+formatTime(network.lapMs/1000);
    countdown=document.createElement("span");
    countdown.className="next-count";
    $("#rematch").replaceWith(countdown);
    $("#select").textContent="Leave room";
  } else $("#rematch").onclick = start;
  if (nextCourse) $("#nextCourse").onclick = nextCourse;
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
      slide: 0,
      boost: 0,
      hopping: false,
      height: 0,
      ramp: null,
      rail: null,
      sideHop: 0,
      bank: 0,
      thrust: 0,
      pitch: 0,
      bump: 0,
      landed: -10,
      acceleration: 0,
      sideForce: 0,
      cheer: -10,
      reverse: false,
      backing: false,
    });
    dropTricks(r);
    r.base.visible = true;
    r.base.traverse((o) => {
      if (o.isInstancedMesh) o.visible = false;
    });
    if (r.label) r.label.hidden = true;
  }
  let elapsed = 0;
  function draw(dt) {
    if(countdown) {
      const left=Math.ceil((network.nextAt-performance.now())/1000);
      const text=(network.circuit ? "Circuit "+network.round+"/"+network.rounds+" · ":"")+localVenues[network.next]+(left>0?" in "+left+"s":"…");
      if(countdown.textContent!==text)countdown.textContent=text;
    }
    elapsed += dt;
    if (elapsed < .45 + dt) root.style?.setProperty("--finish-shade", Math.max(0, 1 - elapsed / .45));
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
      r.buddy?.update(time + elapsed, r.stars);
    }
    playground?.parade(pal, time + elapsed);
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
