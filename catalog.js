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
export const cloudCarnival = 20;
export const pumpkinParade = 21;
export const monaco = 22, spa = 23, shanghai = 24, suzuka = 25, interlagos = 26;
export const isGrandPrix = id => id >= monaco && id <= interlagos;
const places = {
  13: "Hutchinson, KS", 15: "England", 16: "Russia", 17: "Czechia", 18: "China", 19: "Japan",
  [cloudCarnival]: "In the clouds",
  [pumpkinParade]: "Maple Hollow, KS",
  22: "Monte Carlo, Monaco", 23: "Stavelot, Belgium", 24: "Shanghai, China",
  25: "Suzuka, Japan", 26: "São Paulo, Brazil",
};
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

// Local bonus courses don't change the IDs or cup sizes sent to older rooms.
// Browser menus iterate localCups. The eight desktop-only IDs between 11
// and Cloud Carnival retain their original slots in the name lookup.
export const playground = { name: "Playground", state: "Bonus courses", color: "#76d9ff", tracks: [cloudCarnival, pumpkinParade] };
export const grandPrix = { name: "Grand Prix", state: "World tour", color: "#ff5a4e", tracks: [22, 23, 24, 25, 26] };
export const localVenues = [...desktopVenues, "Cloud Carnival", "Pumpkin Parade",
  "Monaco", "Spa-Francorchamps", "Shanghai", "Suzuka", "Interlagos"];
export const localCups = [...cups, playground, grandPrix];
export const localCircuits = [
  ...desktopCircuits,
  ...[playground, grandPrix].flatMap((group, i) => group.tracks.map((id, round) =>
    ({ id, name: localVenues[id], cup: cups.length + i, place: places[id], round }))),
];
// The new rounds are in Barber County and Air Capitol respectively.
const extraRounds = [pumpkinParade, cloudCarnival];
export const localDesktopCups = [...desktopCups.map((cup, i) =>
  i < extraRounds.length ? { ...cup, tracks: [...cup.tracks, extraRounds[i]] } : cup), grandPrix];
export const localDesktopCircuits = listCircuits(localVenues, localDesktopCups);

// Leave 15 metres clear for a shortcut entrance. Keep the shorter grind
// on approaches such as Sharon's opening straight.
export function padLength(d, rail, cuts, course, street) {
  // Keep the six broad approaches free for every Block Party layout.
  if (course === pumpkinParade && [3, 4, 6, 8].includes(street)) return 0;
  if (course === cloudCarnival) {
    if ([2, 4, 6, 8].includes(street)) return 0;
    if ((street === 0 && d > 100) || (street === 9 && d > 3000)) return 0;
  }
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

// Boxes sit about every 170 m. Launches need a long straight on both sides
// and leave room for a Block Party station in every sixth of the lap.
export function grandPrixPads(route, trial = false) {
  const { length, frame, cuts, wrap, deck } = route, pads = [];
  const bend = (from, to) => {
    let left = 0, right = 0;
    const f = frame(from).f;
    for (let d = from + 8; d <= to; d += 8) {
      const g = frame(d).f, turn = Math.atan2(f.x * g.z - f.z * g.x, f.dot(g));
      left = Math.min(left, turn);
      right = Math.max(right, turn);
    }
    return right - left;
  };
  const forked = (from, to) => cuts.some(c => to > c.start - 20 && from < c.end + 20);
  const bridged = (from, to) => deck && [deck.center, deck.under].some(d => to > d - 90 && from < d + 90);
  const station = d => Math.abs((d / length * 6) % 1 - .5) * length / 6;
  if (!trial) for (let d = 60, last = -200; d < length - 60; d += 6) {
    if (d - last < 168 || forked(d, d) || bend(d - 18, d + 18) > .42) continue;
    pads.push({ d, type: "crate" });
    last = d;
  }
  const launches = [];
  for (let d = 150, last = -400; d < length - 220; d += 6) {
    const rail = launches.length % 2 === 0, size = rail ? 69 : 7;
    const end = d + size;
    if (d - last < 300 || forked(d - 20, end + 60) || bridged(d, end) ||
        station(d) < 118 || station(end) < 118 || Math.floor(station(d)) > length / 12 ||
        pads.some(p => p.d > d - 26 && p.d < end + 44) ||
        bend(d - 24, end + 84) > (rail ? .13 : .16)) continue;
    // Nobody jumps into a braking zone or off the lip of a hill.
    if (Math.abs(frame(d - 10).grade - frame(end + 30).grade) > .06) continue;
    launches.push({ d, x: rail ? 4 : -2, type: rail ? "rail" : "jump", size });
    last = d;
  }
  return [...pads, ...launches].sort((a, b) => a.d - b.d).map(p => ({ ...p, d: wrap(p.d) }));
}

// Shared by the interactive browser route and the desktop export. Distances
// are measured from the gate, 45 m into the first sector of later courses.
export function racePads(id, route, trial = false) {
  if (isGrandPrix(id)) return grandPrixPads(route, trial);
  const pads = [];
  for (const [j, st] of route.streets.entries()) {
    const front = !j && id >= 4 ? -st.start - 45 : 0;
    const length = st.end - st.start - front;
    for (let t = !id && !j ? 15 : 60; !trial && t < length - 65; t += 182)
      pads.push({ d: st.start + front + t, type: "crate" });
    for (let u = 0; u < length - 182; u += 182) {
      const d = st.start + front + (!id && !j ? 39 : 84) + u;
      const rail = (j + u / 182) % 2 === 0 && length - u > 210;
      const size = padLength(d, rail, route.cuts, id, j);
      if (size) pads.push({ d, x: padLane(id, j, u / 182, rail), type: rail ? "rail" : "jump", size });
    }
  }
  return pads;
}
