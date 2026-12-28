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
// Desktop has three five-round US cups and one five-round international cup.
// The original browser menu, championship lengths and saved times stay intact.
export const desktopVenues = [
  ...venues, "Gyp Hills", "Hutchinson", "Two Bridges",
  "London", "St. Petersburg", "Prague", "Shenzhen", "Tokyo",
];
export const desktopCups = [
  ...cups.map((c, index) => ({
    ...c,
    tracks: [...c.tracks, venues.length + index],
  })),
  { name: "Cosmo", state: "International", color: "#8aff94", tracks: [15, 16, 17, 18, 19] },
];
const places = { 13: "Hutchinson, KS", 15: "England", 16: "Russia", 17: "Czechia", 18: "China", 19: "Japan" };
function listCircuits(names, groups) {
  return names.map((name, id) => {
    const cup = groups.findIndex((c) => c.tracks.includes(id));
    return {
      id,
      name,
      cup,
      place: places[id] ?? groups[cup].state,
      round: groups[cup].tracks.indexOf(id),
    };
  });
}
export const circuits = listCircuits(venues, cups);
export const desktopCircuits = listCircuits(desktopVenues, desktopCups);

// Paintball room schedules. Preserve the course IDs used by earlier rooms.
export const cloudCarnival = 20;
export const pumpkinParade = 21;
export const playground = { name: "Playground", state: "Bonus courses", color: "#76d9ff", tracks: [cloudCarnival, pumpkinParade] };
export const grandPrix = { name: "Grand Prix", state: "World tour", color: "#ff5a4e", tracks: [22, 23, 24, 25, 26] };
export const localCups = [...cups, playground, grandPrix];
// The new rounds are in Barber County and Air Capitol respectively.
const extraRounds = [pumpkinParade, cloudCarnival];
export const localDesktopCups = [...desktopCups.map((cup, i) =>
  i < extraRounds.length ? { ...cup, tracks: [...cup.tracks, extraRounds[i]] } : cup), grandPrix];

// Leave 15 metres clear for a shortcut entrance. Keep the shorter grind
// on approaches such as Sharon's opening straight.
export function padLength(d, rail, cuts, course, street) {
  // Leave the linked Tokyo bends clear. A rail on a short approach sends
  // the driver past the turn-in point while the rear is still in the air.
  if (course === 19 && street !== 0 && street !== 9) return 0;
  // Keep control through the Lake City slalom and Columbus Park's double bend.
  if ((course === 12 && street === 8) || (course === 14 && street === 11)) return 0;
  const blocked = size => cuts.some(c => d + size > c.start - 15 && d < c.start + 15);
  // Give the driver time to land and turn after Old Town's first
  // shortcut and before the second Williamsburg shortcut entrance.
  const tight = (course === 2 && street === 2) || (course === 11 && street === 7 && d > 3000)
    || (course === 13 && street === 5)
    || (course === 18 && d > 4600 && (d < 4800 || d > 5300))
    || (course === 7 && d > 1400 && d < 1500) || (course === 2 && d > 800 && d < 900);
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
