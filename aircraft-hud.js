// Words, meters and map pins for the aircraft. Text only, so the solo view,
// the shared screen and the tests can all use it.
import { BIPLANE, aircraftNames } from "./aircraft-spots.js";
import { balloonTime, fullFuel } from "./aircraft.js";

export const flightHelp = `<p><b>Fly!</b> A biplane or a gyrocopter waits beside most courses. Hop out, walk up to it and press E or LB. Hold gas and it follows the road by itself.
  Jump goes up and brake goes down. Use the item button to paint and G or the left stick click to drop a paint balloon.</p>
  <p>Steer and tap jump to dodge paint. Hold brake and tap jump for a loop in the biplane. Press E or LB again to float down to your kart.</p>`;

// What the buttons do, one thing at a time, while the first flight is new.
// Buttons on a touch screen have their own names, so those come without keys.
export function flightHint(r, time, keys) {
  if (!r.flying || r.flights > 2) return "";
  const age = time - r.craft.since;
  if (age < 2.6) return "Hold " + (keys?.gas ?? "Gas") + " to fly";
  if (age < 5.2) return keys ? keys.up + " up · " + keys.down + " down" : "Go up with Climb!";
  if (age < 8) return keys ? keys.fire + " to paint · " + keys.drop + " to drop a balloon" : "Paint karts and drop balloons!";
  return "";
}
// A word for somebody who stands beside a parked aircraft or drives past it.
export function parkedHint(r, sky, key) {
  const beside = r.onFoot && sky.near(r);
  const say = text => key ? key + " · " + text : text;
  if (beside) return say(boardLabel(beside));
  if (r.onFoot || r.exploring || r.finished != null || r.v > 21 || r.returning || r.cut || r.crash) return "";
  const c = sky.crafts.find(c => c.state === "parked" && Math.abs(c.spot.d - r.d) < 20);
  return c ? say("Hop out for the " + aircraftNames[c.kind].toLowerCase()) : "";
}
export function flightStatus(r, time) {
  if (time < r.overheadUntil) return r.overhead;
  const c = r.flying && r.craft;
  if (!c) return "";
  if (c.away) return "Fly back to the road!";
  return c.fuel < 6 && c.fuel > 4 ? "Fuel is low!" : "";
}
export const boardLabel = c => "Take the " + aircraftNames[c.kind].toLowerCase();

// What the paint panel shows in the air instead of driver and kart.
export function flightPanel(r, time) {
  const { kind, hp, fuel, nextDrop } = r.craft, wait = Math.max(0, nextDrop - time);
  return {
    name: aircraftNames[kind], tint: kind === BIPLANE ? 0xffdf31 : 0x5df2ff,
    hp, fuel: Math.ceil(100 * fuel / fullFuel),
    loaded: wait <= 0, filling: 1 - wait / balloonTime,
  };
}
