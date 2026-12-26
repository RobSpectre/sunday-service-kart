import { MathUtils } from "three";

// A dozen rivals share the full width of the road. Each weaves about its own
// part of the pavement instead of one racing line.
export const rivalLine = (d, style) =>
  .95 * (style % 5 - 2) + 1.9 * Math.sin(d * .014 + style * 3.77);

// Lean away from anyone alongside, so a pass or a crowded first bend spreads
// out before the bumpers meet. Make way for a faster player coming up behind,
// even one who only holds the gas.
export function elbowRoom(r, racers, lane, length) {
  for (const [seat, other] of racers.entries()) {
    if (other === r || other.exploring || other.onFoot || other.cut || other.finished != null) continue;
    const gap = MathUtils.euclideanModulo(other.d - r.d + length / 2, length) - length / 2;
    const yields = gap < -4.4 && gap > -15 && !other.cpu && other.v > r.v + 1;
    if (!yields && (gap < -4.4 || gap > 5.6)) continue;
    const side = r.x - other.x;
    if (Math.abs(side) > 2.9) continue;
    const right = side === 0 ? racers.indexOf(r) > seat : side > 0;
    lane = right ? Math.max(lane, other.x + 3.1) : Math.min(lane, other.x - 3.1);
  }
  return MathUtils.clamp(lane, -5.7, 5.7);
}
