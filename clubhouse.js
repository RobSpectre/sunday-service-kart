import { buddyNames } from "./buddies.js";
import { firstBuild, pieces } from "./block-party.js";
import { profile, setBuild, setPet, bestStars, bestFives, hasCrown, buildCode } from "./party-profile.js";
import { crew, regulars, names, colors } from "./models.js";
import { localCups as cups, localVenues as venues, playground, grandPrix } from "./catalog.js";
import "./clubhouse.css";

const $ = selector => document.querySelector(selector);
const roster = [...crew, ...regulars];
const themes = ["#31dfb9", "#ff689e", "#a68aff", "#ffd62e"];
const advice = ["Drive up the ramp and fly through the star.", "Hold the item button under a balloon or pop it on foot.", "Pick either gate for a burst of speed."];
const color = id => "#" + colors[id].toString(16).padStart(6, "0");
const count = () => cups.flatMap(c => c.tracks).reduce((n, track) => n + bestStars(track), 0);

export function refreshClub(image, where) {
  $("#club img").src = image("Station", 3);
  $("#totalStars").textContent = count();
  const stars = $("#courseStars");
  if (stars) stars.textContent = profile.enabled ? `★ ${bestStars(where)}/6` : "Classic";
  for (const b of $(".lineup").children) {
    const id = profile.buddies[Number(b.value)];
    let pet = b.querySelector(".mini-pet");
    if (id < 0) {
      pet?.remove();
      continue;
    }
    if (!pet) {
      pet = new Image();
      pet.className = "mini-pet";
      pet.alt = "";
      b.append(pet);
    }
    pet.src = image("Buddy", id);
  }
}

export function openClub({ show, image, artwork, who, onDone, beep }) {
  let tab = 0, driver = who, piece = 0;
  show("Clubhouse", `
    <section id="clubRoom">
      <div class="club-tabs" aria-label="Clubhouse activities">
        <button>Build a race</button>
        <button>Buddies</button>
        <button>Star book</button>
      </div>
      <div id="clubStage"></div>
    </section>`, { Done: onDone });
  const tabs = [...document.querySelectorAll(".club-tabs button")];
  const stage = $("#clubStage");
  function focusTab(i) {
    tab = i;
    tabs.forEach((b, j) => b.setAttribute("aria-pressed", String(j === i)));
    [builder, buddies, book][tab]();
  }
  tabs.forEach((b, i) => {
    b.onclick = () => { beep(); focusTab(i); };
  });

  function builder() {
    stage.innerHTML = `
      <div id="buildTrack">
        <p>Tap a block to swap it, or type a code using 1, 2 and 3.</p>
        <div id="slots"></div>
        <p class="club-hint" role="status"></p>
        <div class="build-actions">
          <button id="shuffle">Mix it up!</button>
          <button id="resetBuild">Reset blocks</button>
          <button id="blockSwitch"></button>
        </div>
        <div id="buildRecipe"></div>
      </div>`;
    const slots = $("#slots");
    const toggler = $("#blockSwitch");
    // Use the same six numbers as the desktop game. The first number
    // starts at the front unless the player has selected a specific block.
    $("#clubRoom").onkeydown = event => {
      if (tab !== 0 || event.repeat || event.ctrlKey || event.metaKey || event.altKey) return;
      if (!/^[123]$/.test(event.key)) return;
      event.preventDefault();
      const next = profile.build.slice();
      if (!slots.contains(document.activeElement)) piece = 0;
      next[piece] = Number(event.key) - 1;
      setBuild(next);
      slots.children[(piece + 1) % next.length].focus();
      beep();
    };
    function redraw() {
      const enabled = profile.enabled;
      $("#buildTrack").classList.toggle("off", !enabled);
      const type = profile.build[piece];
      $("#buildTrack .club-hint").textContent = enabled
        ? pieces[type] + " · " + advice[type] : "Classic lap. Pick any block to turn the activities back on.";
      $("#buildRecipe").textContent = enabled
        ? "Build code   " + buildCode(profile.build).replace(/^(...)/, "$1 – ") : "Blocks saved for later";
      toggler.textContent = enabled ? "Blocks on" : "Blocks off";
      toggler.setAttribute("aria-pressed", String(enabled));
      profile.build.forEach((type, i) => {
        const b = slots.children[i];
        const number = String(i + 1).padStart(2, "0");
        b.style.setProperty("--block-color", themes[type]);
        b.setAttribute("aria-label", `Block ${i + 1}, ${pieces[type]}, change to ${pieces[(type+1)%3]}`);
        b.classList.toggle("chosen", i === piece);
        if (b.dataset.type === String(type)) return;
        b.dataset.type = type;
        b.innerHTML = `<small>${number}</small><img alt="" src="${image("Station",type)}"><span>${pieces[type]}</span><b>${type + 1}</b>`;
      });
    }
    profile.build.forEach((_, i) => {
      const b = document.createElement("button");
      b.onclick = () => {
        const next = profile.build.slice();
        if (profile.enabled) next[i] = (next[i] + 1) % pieces.length;
        setBuild(next);
        piece = i;
        redraw();
        beep();
      };
      b.onfocus = () => { piece = i; redraw(); };
      slots.append(b);
    });
    $("#shuffle").onclick = () => {
      // Include every game in a random mix. Hand-built layouts can repeat
      // any single piece, including six ramps or six chances to paint.
      const mix = firstBuild.slice();
      for (let i = mix.length - 1; i > 0; i--) {
        const j = Math.floor(Math.random() * (i + 1));
        [mix[i], mix[j]] = [mix[j], mix[i]];
      }
      if (buildCode(mix) === buildCode(profile.build)) mix.push(mix.shift());
      setBuild(mix); piece = 0; redraw(); beep();
    };
    $("#resetBuild").onclick = () => { setBuild(firstBuild); piece = 0; redraw(); beep(); };
    toggler.onclick = () => { setBuild(profile.build, !profile.enabled); redraw(); beep(); };
    redraw();
  }

  function buddies() {
    stage.innerHTML = `
      <div id="buddyShop">
        <div id="buddyPreview">
          <div><img alt="" class="preview-driver"><img alt="" class="preview-pet"></div>
          <select aria-label="Choose a driver for a buddy">${roster.map(id =>
            `<option value="${id}">${names[id]}</option>`).join("")}</select>
        </div>
        <div id="petChoices">
          <p class="club-hint" role="status"></p>
          <div>${buddyNames.map((name, i) =>
            `<button value="${i}"><img alt="" src="${image("Buddy", i)}"><span>${name}</span></button>`).join("")}</div>
          <button id="noBuddy" value="-1">No buddy</button>
        </div>
      </div>`;
    const select = $("#buddyPreview select");
    select.value = driver;
    const choices = [...stage.querySelectorAll("#petChoices button")];
    function redraw() {
      const id = profile.buddies[driver];
      $("#buddyPreview").style.setProperty("--driver", color(driver));
      $(".preview-driver").src = image("Build",driver);
      $(".preview-pet").hidden = id < 0;
      if (id >= 0) $(".preview-pet").src = image("Buddy",id);
      $("#petChoices .club-hint").textContent = id < 0 ? names[driver] + " rides solo" : names[driver] + " & " + buddyNames[id];
      choices.forEach(b => b.setAttribute("aria-pressed", String(Number(b.value) === id)));
    }
    select.onchange = () => { driver = Number(select.value); redraw(); };
    choices.forEach(b => {
      b.onclick = () => { setPet(driver, Number(b.value)); redraw(); beep(); };
    });
    redraw();
  }

  function book() {
    const total = cups.reduce((n, cup) => n + cup.tracks.length * 6, 0);
    stage.innerHTML = `
      <div id="starBook">
        <p class="club-hint">Team best &nbsp; ★ ${count()} / ${total}</p>
        ${[playground, ...cups.filter(cup => cup !== playground)].map(cup =>
        `<div class="${cup === playground ? "bonus" : cup === grandPrix ? "tour" : ""}"><h3 style="color:${cup.color}">${cup.name}</h3>${cup.tracks.map(id =>
          `<button value="${id}" class="${bestStars(id) === 6 ? "complete" : ""}${hasCrown(id) ? " crowned" : ""}">
            <div class="shot"></div><span>${venues[id]}</span><small>★ ${bestStars(id)}/6<em>${bestFives(id)}/3</em></small>
          </button>`).join("")}</div>`).join("")}</div>
      <p>Earn a crown with six stars and three high fives in one race!</p>`;
    for (const b of stage.querySelectorAll("button")) {
      artwork(b.querySelector(".shot"), Number(b.value));
      b.onclick = () => {
        beep();
        if (!profile.enabled) setBuild(profile.build);
        $("dialog").close();
        onDone(Number(b.value));
      };
    }
  }
  focusTab(0);
  tabs[0].focus();
}
