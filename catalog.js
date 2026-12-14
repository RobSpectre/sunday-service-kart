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
export const circuits = venues.map((name, id) => {
  const cup = cups.findIndex((c) => c.tracks.includes(id));
  return {
    id,
    name,
    cup,
    place: cups[cup].state,
    round: cups[cup].tracks.indexOf(id),
  };
});

// Leave 15 metres clear for a shortcut entrance. Keep the shorter grind
// on approaches such as Sharon's opening straight.
export function padLength(d, rail, cuts) {
  const blocked = size => cuts.some(c => d + size > c.start - 15 && d < c.start + 15);
  const size = rail ? (blocked(69) ? 37 : 69) : 7;
  return blocked(size) ? 0 : size;
}
