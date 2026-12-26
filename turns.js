import { names, colors } from "./models.js";
import { gridSize } from "./starting-grid.js";
import { localVenues } from "./catalog.js";
import { clock } from "./championship.js";
import { assistToggle } from "./assist-toggle.js";
import { profile, setAssist } from "./party-profile.js";

// Everyone gets the same run of pace variations, even after a restart.
// A turn advances only when the current local driver crosses the line.
export function familyRound({ drivers, where }, random = Math.random) {
  if (!Array.isArray(drivers) || drivers.length < 2 || drivers.length > 4 ||
      new Set(drivers).size !== drivers.length ||
      drivers.some(id => !Number.isInteger(id) || !names[id]))
    throw new RangeError("Choose two to four different drivers.");
  const results = [], pace = Array.from({ length: gridSize * 2 }, () => random());
  const order = drivers.slice();
  return {
    drivers: order, where, results,
    get seat() { return results.length; },
    pace() {
      let index = 0;
      return () => pace[index++ % pace.length];
    },
    finish(score) {
      if (results.length === order.length || score.id !== order[results.length]) return;
      results.push(score);
    },
    replay() { results.length = 0; },
  };
}

// Compare what the players actually see on screen. Equal laps to the
// hundredth, and shared top paint or star scores, all earn the same prize.
export function awardResults(results) {
  const fastest = Math.min(...results.map(r => Math.round(r.time * 100)));
  const paint = Math.max(...results.map(r => r.tags));
  const stars = Math.max(...results.map(r => r.stars));
  return results.map(r => ({
    ...r,
    fast: Math.round(r.time * 100) === fastest,
    paint: paint > 0 && r.tags === paint,
    star: stars > 0 && r.stars === stars,
  }));
}

export function showTurn({ show, round, image, go, home, beep }) {
  const { seat, drivers, results, where } = round;
  const $ = selector => document.querySelector(selector);
  const paint = id => "#" + colors[id].toString(16).padStart(6, "0");
  const done = seat === drivers.length;
  if (done) {
    const rows = awardResults(results).map(r => `
      <div class="turn-row" style="--driver:${paint(r.id)}">
        <img alt="" src="${image("Driver", r.id)}">
        <strong>${names[r.id]}</strong>
        <span>${r.fast ? '<img alt="Fastest race" src="' + image("Prize",0) + '">' : ""}${clock(r.time)}</span>
        <span>${r.paint ? '<img alt="Most tags" src="' + image("Prize",1) + '">' : ""}${r.tags}</span>
        ${profile.enabled ? '<span>' + (r.star ? '<img alt="Most stars" src="' + image("Station",3) + '">' : "") + r.stars + '/6</span>' : ""}
      </div>`).join("");
    show("Family results", `
      <section id="familyResults" class="${profile.enabled ? "" : "classic"}">
        <p>${localVenues[where]} · ${profile.cc}cc · ${drivers.length} players</p>
        <div class="turn-row turn-head"><span></span><span>Driver</span><span>Time</span><span>Tags</span>${profile.enabled ? "<span>Stars</span>" : ""}</div>
        ${rows}
      </section>`, {
      "Play again": () => { round.replay(); showTurn({ show, round, image, go, home, beep }); },
      "Main menu": home,
    });
  } else {
    const id = drivers[seat], buddy = profile.buddies[id];
    show("Player " + (seat + 1) + " of " + drivers.length, `
      <section id="passPad" style="--driver:${paint(id)}">
        <div>
          <img alt="" class="pass-driver" src="${image("Build", id)}">
          ${buddy < 0 ? "" : `<img alt="" class="pass-pet" src="${image("Buddy", buddy)}">`}
        </div>
        <aside>
          <strong>${names[id]}’s turn</strong>
          <p>${localVenues[where]} · ${profile.cc}cc · 3 laps</p>
          <p>${seat ? "Pass the controls, then press Race." : "Press Race when you're ready."}</p>
          <button id="turnAssist"></button>
        </aside>
      </section>`, { "Race!": go, "Main menu": home });
    assistToggle($("#turnAssist"), seat, profile.assist[seat], (i, on) => {
      setAssist(i, on); beep();
    });
  }
  $("dialog").oncancel = event => {
    event.preventDefault();
    $("dialog footer button:last-child").click();
  };
  $("dialog footer button").focus();
}
