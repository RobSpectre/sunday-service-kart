// Six staggered pairs. Early seats share the back rows, so a family starts
// together with the field ahead. Every nose waits behind the line. Both
// columns sit where a child who only holds the gas still meets the centre
// ramps and the outer turbo lanes. Keep SimGrid.cs in step.
export const gridSize = 12;
const front = 3, row = 5.4, step = 1.8, column = 2.6;
// Room for the whole grid and a walk around its last row.
export const gridDepth = 38;

export function gridSlot(seat, count = gridSize) {
  const rows = Math.floor((count - 1) / 2) - Math.floor(seat / 2);
  return {
    d: -front - row * rows - step * (1 - seat % 2),
    x: seat % 2 ? column : -column,
  };
}

// Finishers coast under the arch side by side, all on the pavement.
export const finishLane = seat => (seat % 2 ? 1 : -1) * (.65 + .98 * Math.floor(seat / 2));

// The quickest visitors line up at the front, so the field stretches out on
// lap one instead of squeezing into the first bend. One rival starts right
// beside the family and keeps up with a good driver.
export function rivalPace(seat, humans, count, tempo) {
  if (seat === humans) return .968 + .044 * tempo;
  const ahead = count > humans + 1 ? (seat - humans) / (count - humans - 1) : 1;
  return .815 + .085 * ahead + .044 * tempo;
}

export const ordinal = n => n % 100 > 10 && n % 100 < 14 ? "th" : ["th", "st", "nd", "rd"][n % 10] ?? "th";
