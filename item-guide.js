import { Color } from "three";
import { BIPLANE, GYROCOPTER } from "./aircraft-spots.js";
import guide from "./UnityClient/Assets/Resources/ItemGuide.json" with { type: "json" };
import { markers, markerGeometry } from "./paint-markers.js";
import { itemIcons, MALLET, BALLOON, BARREL, PAD, STORM } from "./pickups.js";

const [race, blasters, equipment, collectibles] = guide.sections;
const sprite = { 16: MALLET, 18: BALLOON, 19: STORM, 21: BARREL, 22: PAD };

// The lightweight game has its own tuning, aircraft and stand names.
const raceText = {
  1: "Drops a mud trap behind you. It can trip a chasing kart for up to 23 seconds.",
  2: "Rolls toward the nearest rival ahead and knocks them sideways.",
  5: "Gives five seconds of speed and protection. Use it to get through a crowded section.",
  10: "Pulls in nearby coins for seven seconds. Collect them to improve acceleration.",
};
const markerText = {
  0: "A steady paint shot. Keep it trained on a kart for four close hits.",
  1: "Hold fire for rapid, light shots. Track a moving target up close.",
  2: "Three paintballs fan out at once. Cover a wide lane or catch a swerving rival.",
  3: "Sends a stream of fast shots down a straight. Keep a rival in sight at medium range.",
  4: "One direct hit can knock out a full-health kart. Take time to line it up.",
  7: "A quick electrical paint shot. Especially strong against drivers on foot.",
  12: "The fastest paintball in the lineup. Aim down a long straight between shots.",
  13: "Pours out the fastest stream of light hits. Sweep across a crowd.",
  14: "Heavy paint shots shove targets backward. Two direct hits can knock out a kart.",
  15: "Fires three shots in a quick burst. Aim again between bursts.",
  16: "A fast, powerful single shot. Catch an exposed driver between turns.",
  17: "Fires large paintballs with a quick recovery. Keep shooting to cover a lane.",
  18: "Fast purple shots push rivals off their line. Aim ahead of a turning kart.",
};

const sections = [
  { ...race, entries: race.entries.map(e => ({ ...e, art: sprite[e.id] ?? e.id,
    kind: e.id === 2 ? "Tracking shot" : e.kind, description: raceText[e.id] ?? e.description })) },
  { ...blasters, tip: "Hop out and walk to a stand. The small label shows the equivalent blaster in the full game.",
    entries: markers.map(marker => ({
      marker, name: marker.name, description: markerText[marker.id],
      kind: blasters.entries.find(e => e.id === marker.id)?.name ?? "Browser only",
    })) },
  { ...equipment, tip: "Race aircraft carry their own weapons. Lasers and anti-air gear are in the full desktop and WebGL game.",
    entries: [
      { aircraft: BIPLANE, name: "Wing guns", kind: "Biplane", marker: markers.find(m => m.id === 13),
        description: "Fire a rapid stream of paint from both wings. Point the nose toward a rival." },
      { aircraft: GYROCOPTER, name: "Air cannon", kind: "Gyrocopter", marker: markers.find(m => m.id === 14),
        description: "Launch heavy paint shots from the air. Give your target a little lead." },
      ...equipment.entries.map(e => e.id === 20 ? { ...e, art: BALLOON } : e),
    ] },
  { ...collectibles, tip: "Collect coins and follow the paw prints on the course. Crown Chase is in the full game.",
    entries: collectibles.entries.map(e => e.id === 0 ? { ...e, kind: "Acceleration",
      description: "Each coin helps you accelerate 0.5% faster. Carry up to ten for a 5% bonus." } : e) },
];

// Draw side views of the actual stand models without a second WebGL context.
function drawMarker(canvas, marker) {
  const mesh = markerGeometry(marker);
  mesh.computeBoundingBox();
  const { min, max } = mesh.boundingBox;
  const { position, color } = mesh.attributes;
  const index = mesh.index.array;
  canvas.width = 216;
  canvas.height = 148;
  const ctx = canvas.getContext("2d");
  const scale = Math.min(211 / (max.x - min.x), 143 / (max.y - min.y));
  ctx.translate(108, 74);
  ctx.scale(scale, -scale);
  ctx.translate(-(min.x + max.x) / 2, -(min.y + max.y) / 2);
  const faces = [];
  for (let i = 0; i < index.length; i += 3) {
    const a = index[i], b = index[i+1], c = index[i+2];
    faces.push({ a, b, c, depth: position.getZ(a) + position.getZ(b) + position.getZ(c) });
  }
  const tint = new Color();
  ctx.lineWidth = 1 / scale;
  for (const { a, b, c } of faces.sort((u, v) => u.depth - v.depth)) {
    ctx.fillStyle = ctx.strokeStyle = tint.fromBufferAttribute(color, a).getStyle();
    ctx.beginPath();
    for (const i of [a,b,c]) ctx.lineTo(position.getX(i), position.getY(i));
    ctx.closePath();
    ctx.fill();
    ctx.stroke();
  }
  mesh.dispose();
}

// Use the front slot's reveal time. The hidden roll and any spare are private.
export function guideEntry({ player, time } = {}) {
  if (!player) return;
  let section, entry;
  if (player.flying && player.craft) {
    section = 2;
    entry = sections[section].entries.find(e => e.aircraft === player.craft.kind);
  } else if (player.onFoot && player.marker) {
    section = 1;
    entry = sections[section].entries.find(e => e.marker.id === player.marker.id);
  } else if (player.item != null && time >= player.ready) {
    section = 0;
    entry = sections[section].entries.find(e => e.art === player.item);
  }
  if (entry) return { section, index: sections[section].entries.indexOf(entry), entry,
    status: section === 0 ? "HELD" : "EQUIPPED" };
}

export function openItemGuide(context) {
  const current = guideEntry(context);
  const panel = document.createElement("dialog");
  panel.id = "itemGuide";
  panel.setAttribute("aria-labelledby", "itemGuideTitle");
  panel.innerHTML = `<header><h2 id="itemGuideTitle">Item guide</h2><button>Close</button></header>
    <div class="guide-tabs" role="group" aria-label="Item categories">${sections.map(s => `<button>${s.title}</button>`).join("")}</div>
    <p></p><div aria-live="polite" aria-atomic="true"><ul></ul></div>
    <footer><button aria-label="Previous page">◀ Prev</button><b></b><button aria-label="Next page">Next ▶</button></footer>`;
  itemIcons(panel);
  const list = panel.querySelector("ul");
  const tabs = [...panel.querySelectorAll(".guide-tabs button")];
  const [prev, next] = panel.querySelectorAll("footer button");
  const narrow = matchMedia("(max-width: 660px)");
  const short = matchMedia("(max-height: 535px)");
  const pageSize = () => narrow.matches ? 3 : short.matches ? 4 : 6;
  let size = pageSize(), section = current?.section ?? 0;
  const firstPage = () => section === current?.section ? Math.floor(current.index / size) : 0;
  let page = firstPage();
  const pages = () => Math.ceil(sections[section].entries.length / size);
  function show() {
    const { title, tip, entries } = sections[section];
    tabs.forEach((tab, i) => tab.setAttribute("aria-pressed", String(i === section)));
    panel.querySelector("p").textContent = tip;
    panel.querySelector("footer b").textContent = (page + 1) + " / " + pages();
    list.setAttribute("aria-label", title + ", page " + (page + 1) + " of " + pages());
    list.replaceChildren();
    for (const e of entries.slice(page * size, (page + 1) * size)) {
      const row = document.createElement("li");
      const title = document.createElement("h3");
      const tag = document.createElement("small");
      tag.textContent = e.kind;
      title.append(e.name, tag);
      if (e === current?.entry) {
        row.setAttribute("aria-current", "true");
        const label = document.createElement("strong");
        label.textContent = current.status;
        title.append(label);
      }
      if (e.art != null || e.marker) {
        const icon = document.createElement(e.marker ? "canvas" : "i");
        icon.setAttribute("aria-hidden", "true");
        if (e.marker) drawMarker(icon, e.marker);
        else icon.style.backgroundImage = "var(--loot" + e.art + ")";
        row.append(icon);
      }
      const words = document.createElement("div");
      words.append(title, e.description);
      row.append(words);
      list.append(row);
    }
    panel.scrollTop = 0;
    list.querySelector("[aria-current]")?.scrollIntoView({ block: "nearest" });
  }
  function choose(i) {
    section = (i + sections.length) % sections.length;
    page = firstPage();
    show();
  }
  function flip(step) {
    page += step;
    if (page >= pages()) {
      section = (section + 1) % sections.length;
      page = 0;
    }
    if (page < 0) {
      section = (section + sections.length - 1) % sections.length;
      page = pages() - 1;
    }
    show();
  }
  tabs.forEach((tab, i) => tab.onclick = () => choose(i));
  prev.onclick = () => flip(-1);
  next.onclick = () => flip(1);
  panel.querySelector("header button").onclick = () => panel.close();
  panel.onkeydown = event => {
    event.stopPropagation();
    if (event.altKey || event.metaKey || event.ctrlKey) return;
    switch (event.code) {
      case "ArrowLeft": flip(-1); break;
      case "ArrowRight": flip(1); break;
      case "ArrowUp": case "KeyQ": choose(section-1); break;
      case "ArrowDown": case "KeyE": choose(section+1); break;
      case "Escape": case "KeyI": case "KeyP": if (!event.repeat) panel.close(); break;
      default: return;
    }
    event.preventDefault();
  };
  const resize = () => {
    const anchor = section === current?.section && page === firstPage() ? current.index : page * size;
    size = pageSize();
    page = Math.floor(anchor / size);
    show();
  };
  for (const query of [short, narrow]) query.onchange = resize;
  panel.oncancel = () => panel.close();
  panel.onclose = () => {
    for (const query of [short, narrow]) query.onchange = null;
    panel.remove();
  };
  document.body.append(panel);
  panel.showModal();
  show();
}
