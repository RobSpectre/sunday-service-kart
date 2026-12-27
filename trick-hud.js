import { tricks } from "./trick-table.js";
import { comboScore, starFull } from "./tricks.js";

// The running line of tricks, the number that pops when it is banked and the
// star meter. One set for a single screen and one for every split pane.
const shown = 4;
const number = n => Math.floor(n).toLocaleString("en-US");
export const cheer = score => score >= 20000 ? "Legendary!" : score >= 9000 ? "Super!" :
  score >= 4000 ? "Sweet!" : score >= 1500 ? "Nice!" : "";
// Long lines keep the newest tricks, the ones the player is thinking about.
export function comboLine({ list }) {
  const names = list.slice(-shown).map(({ id }) => tricks[id].name).join(" + ");
  return list.length > shown ? "… + " + names : names;
}
export const comboTotal = combo => number(combo.sum) + (combo.kinds > 1 ? " × " + combo.kinds : "");
export const callText = ({ kind, score }) => kind === "bail" ? "Bail!" :
  kind === "sketchy" ? "Sketchy!" + (score ? " +" + number(score) : "") :
  "+" + number(score) + (cheer(score) ? " " + cheer(score) : "");
// One line for the results page. With several players the best one is named.
export function bestCombo(players) {
  const best = players.reduce((a, b) => (b.bestCombo?.score ?? 0) > (a.bestCombo?.score ?? 0) ? b : a), combo = best.bestCombo;
  if (!combo) return "";
  return `<span>Best combo ${number(combo.score)} · ${combo.count} ${combo.count > 1 ? "tricks" : "trick"}` +
    (players.length > 1 ? " · P" + (players.indexOf(best) + 1) : "") + "</span>";
}

export function trickHUD(root, r, beep) {
  const make = (tag, name) => Object.assign(document.createElement(tag), { className: name });
  const line = make("div", "trick-line"), names = make("b", ""), total = make("span", "");
  const pop = make("div", "trick-pop"), star = make("div", "star-move");
  const fill = make("i", ""), hint = make("b", "");
  line.append?.(names, total);
  star.append?.(fill, hint);
  star.setAttribute?.("role", "meter");
  star.setAttribute?.("aria-label", "Star move");
  root.append(line, pop, star);
  let sum = -1, length = -1, called, turns = 0, stars = -1;
  const label = (el, text) => { if (el.textContent !== text) el.textContent = text; };
  function update(time) {
    const { combo } = r;
    if ((combo?.sum ?? 0) !== sum || (combo?.list.length ?? 0) !== length) {
      sum = combo?.sum ?? 0;
      length = combo?.list.length ?? 0;
      label(names, combo ? comboLine(combo) : "");
      label(total, combo ? comboTotal(combo) : "");
      line.className = "trick-line" + (combo ? " running" : "") + (combo && comboScore(combo) >= 4000 ? " hot" : "");
    }
    const call = r.comboCall && time - r.comboCall.at < 1.25 ? r.comboCall : null;
    if (call !== called) {
      called = call;
      // Swap between two equal animations, so back to back calls both pop.
      pop.className = "trick-pop" + (call ? " " + call.kind + (++turns % 2 ? " odd" : "") + (cheer(call.score) ? " big" : "") : "");
      label(pop, call ? callText(call) : "");
      if (call?.kind === "bail") beep?.(196, 0.26);
      else if (call?.kind === "bank" && call.score >= 300) beep?.(cheer(call.score) ? 1319 : 988, 0.22);
    }
    const level = r.onFoot || r.finished != null ? 0 : Math.floor(40 * Math.min(1, (r.star ?? 0) / starFull)) / 40;
    if (level === stars) return;
    stars = level;
    star.hidden = !level;
    star.className = "star-move" + (level === 1 ? " ready" : "");
    star.style.setProperty?.("--fill", level);
    star.setAttribute?.("aria-valuenow", Math.round(100 * level));
    label(hint, level === 1 ? "Star move! Brake + Jump" : "");
  }
  return { update, dispose() { for (const el of [line, pop, star]) el.remove?.(); } };
}
