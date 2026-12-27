import { palTip } from "./high-five.js";
import { RAMP, POP, hasStar } from "./block-party.js";

// Empty stars mark missed blocks, including if the driver takes a shortcut.
// The current block gets an outline. Everyone's own six stars are visible.
export function starStrip(root, r) {
  if (!r.stations.length) {
    root.hidden = true;
    return () => {};
  }
  root.hidden = false;
  let mask = -1, current = -1, hint;
  return (time, key, rear = false) => {
    const s = r.nextStation;
    if (mask !== r.starMask || current !== s) {
      current = s;
      mask = r.starMask;
      const stars = r.stations.map(station => {
        const state = hasStar(r, station) ? "won" : station === s ? "next" : "";
        return `<i class="${state}"></i>`;
      }).join("");
      root.innerHTML = `<span aria-hidden="true">${stars}</span><b>${r.stars}/6</b>`;
      root.setAttribute?.("aria-label", r.stars + " of 6 stars");
    }
    let tip = "";
    if (time - r.starAt < 0.88) tip = r.stars === 6 ? "All six stars!" : "+1 star!";
    else if (!rear && s && !r.cut && s.d - r.d < 132 && r.d < s.d)
      tip = r.falling ? "" : r.flying ? s.type === RAMP ? "Fly through the hoop!" : "" : s.type === RAMP ? "Take the ramp!" : s.type === POP
        ? `Hold ${key} to pop!` : "Pick a gate!";
    const highFive = r.flying || r.falling ? "" : palTip(r, time, rear);
    if (highFive && (!tip || time - r.fiveAt < 1.12 ||
        (time - r.starAt >= .22 && r.pals[r.palIndex]?.d < (s?.d ?? Infinity)))) tip = highFive;
    if (tip !== hint) {
      hint = tip;
      root.setAttribute?.("data-tip", tip);
      root.classList?.toggle("reward", (!highFive && time - r.starAt < 0.88) || time - r.fiveAt < 1.12);
    }
  };
}
