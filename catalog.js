// IDs are shared with the network protocol and saved times. Display order is independent.
export const cups = [
  {
    name: "Barber County",
    state: "Kansas",
    color: "#ffbf24",
    tracks: [0, 4, 5, 1],
  },
  {
    name: "Air Capitol",
    state: "Wichita, KS",
    color: "#1febff",
    tracks: [2, 6, 7, 8],
  },
  {
    name: "New York",
    state: "New York, NY",
    color: "#ff69ba",
    tracks: [3, 9, 10, 11],
  },
];
export const venues = [
  "Sharon",
  "Medicine Lodge",
  "Old Town",
  "East Village",
  "Kiowa",
  "Sun City",
  "Riverwalk",
  "Towne West Mall",
  "Boeing Plant",
  "Battery Park",
  "Times Square",
  "Williamsburg Waterfront",
];
// Desktop adds a fifth round to each cup. Preserve the browser's menu,
// championship lengths, saved times and protocol range.
export const desktopVenues = [...venues, "Gyp Hills", "Hutchinson", "Two Bridges"];
export const desktopCups = cups.map((c, index) => ({
  ...c,
  tracks: [...c.tracks, venues.length + index],
}));
function listCircuits(names, groups) {
  return names.map((name, id) => {
    const cup = groups.findIndex((c) => c.tracks.includes(id));
    return {
      id,
      name,
      cup,
      place: id === 13 ? "Hutchinson, KS" : groups[cup].state,
      round: groups[cup].tracks.indexOf(id),
    };
  });
}
export const circuits = listCircuits(venues, cups);
export const desktopCircuits = listCircuits(desktopVenues, desktopCups);

// Leave 15 metres clear for a shortcut entrance. Keep the shorter grind
// on approaches such as Sharon's opening straight.
export function padLength(d, rail, cuts, course, street) {
  // Keep control through the Lake City slalom and Columbus Park's double bend.
  if ((course === 12 && street === 8) || (course === 14 && street === 11)) return 0;
  const blocked = size => cuts.some(c => d + size > c.start - 15 && d < c.start + 15);
  // Give the driver time to land and turn after Old Town's first
  // shortcut and before the second Williamsburg shortcut entrance.
  const tight = (course === 2 && street === 2) || (course === 11 && street === 7 && d > 3000)
    || (course === 13 && street === 5);
  const size = rail ? (blocked(69) || tight ? 37 : 69) : 7;
  return blocked(size) ? 0 : size;
}

// These three launches point across a bend. Leave a clean centre line
// and put the ramp on the inside, away from the outer wall on landing.
export function padLane(course, street, index, rail) {
  if (rail) return 4;
  if (index === 2) {
    if (course === 8 && street === 1) return -6;
    if ((course === 8 && street === 9) || (course === 10 && street === 3)) return 6;
  }
  return -2;
}
