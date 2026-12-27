// The trick book both games share. Ids, names, inputs and points match the
// desktop game. `turn` is whole turns about the kart's own axes: over the
// tail is -x, left side up is +z. `lean` comes and goes on the way round.
const list = [
  // Flips, by the press alone: jump with nothing, left, right.
  [1, "Shove-It", 125, [0, 1, 0], [0.12, 0, 0.3], 0.46],
  [2, "Kickflip", 175, [0, 0, 1], [-0.32, 0.1, 0], 0.46],
  [3, "Heelflip", 175, [0, 0, -1], [-0.32, -0.1, 0], 0.46],
  // The same three with the brake.
  [4, "Backflip", 200, [-1, 0, 0], [0, 0.2, 0.08], 0.56],
  [5, "Corkscrew", 325, [0, 1, 1], [-0.44, 0, 0], 0.6],
  [6, "Rodeo", 350, [-1, -1, 0], [0, 0, -0.62], 0.6],
  // What they turn into with a second and a third press.
  [7, "Double Kickflip", 300, [0, 0, 2], [-0.3, 0.14, 0], 0.5],
  [8, "Triple Kickflip", 450, [0, 0, 3], [-0.26, 0.2, 0], 0.6],
  [9, "Double Heelflip", 300, [0, 0, -2], [-0.3, -0.14, 0], 0.5],
  [10, "Triple Heelflip", 450, [0, 0, -3], [-0.26, -0.2, 0], 0.6],
  [11, "Big Spin", 250, [0, 2, 0], [-0.3, 0, 0.26], 0.56],
  [12, "Monster Spin", 400, [0, 3, 0], [0.34, 0, -0.3], 0.7],
  [13, "360 Flip", 375, [0, 1, 1], [-0.4, 0, 0.1], 0.5],
  [14, "Laser Flip", 375, [0, -1, -1], [-0.4, 0, 0.1], 0.5],
  [15, "Varial Flip", 300, [0, 0, 1], [-0.2, 1.9, 0], 0.5],
  [16, "Varial Heel", 300, [0, 0, -1], [-0.2, -1.9, 0], 0.5],
  [17, "Hardflip", 325, [1, 0, 1], [0, -0.5, 0], 0.54],
  [18, "Inward Heel", 325, [1, 0, -1], [0, 0.5, 0], 0.54],
  [19, "Double Backflip", 450, [-2, 0, 0], [0, -0.2, 0.1], 0.66],
  [20, "Triple Backflip", 650, [-3, 0, 0], [0, 0.3, 0.1], 0.84],
  [21, "Double Cork", 525, [0, 2, 2], [-0.5, 0, 0], 0.72],
  [22, "Double Rodeo", 550, [-2, -2, 0], [0, 0, -0.7], 0.72],
  [23, "Flair", 350, [-1, 1, 0], [0, 0, 0.5], 0.56],
  [26, "Nightmare Flip", 425, [0, 1, 2], [-0.4, 0, 0], 0.58],
  [27, "Double Laser", 500, [0, -2, -2], [-0.4, 0, 0.1], 0.66],
  // Out of a turbo hop or a charged jump with the wheel turned.
  [24, "Barrel Roll Left", 225, [0, 0, 1], [0, 0, 0], 0.54],
  [25, "Barrel Roll Right", 225, [0, 0, -1], [0, 0, 0], 0.54],
  [30, "Nose Grab", 100], [31, "Melon", 100], [32, "Indy", 100],
  [33, "Tail Grab", 125], [34, "Method", 175], [35, "Stalefish", 175],
  [40, "50-50", 100], [41, "Boardslide", 150], [42, "Smith Grind", 150], [43, "Nosegrind", 175],
  [50, "Manual", 100], [51, "Power Slide", 100],
  // One move that belongs to each driver, whatever they are driving.
  [60, "Hay Maker", 1000], [61, "Mud Flapper", 1000], [62, "Sunday Driver", 1000],
  [63, "Power Nap", 1000], [64, "Escape Pod", 1000], [65, "Curly Fries", 1000],
  [66, "Pixel Glide", 1000], [67, "Broom Broom", 1000], [68, "Leaf Tornado", 1000],
  [69, "Robot Dance", 1000], [70, "Zoomies", 1000], [71, "Belly Rub", 1000],
];
export const tricks = [];
for (const [id, name, points, turn = null, lean = null, time = 1.1] of list)
  tricks[id] = { id, name, points, turn, lean, time };

// Six commands: nothing, left, right, then the same with the brake.
export const command = (side, brake) => (brake ? 3 : 0) + (side < 0 ? 1 : side > 0 ? 2 : 0);
export const flips = [1, 2, 3, 4, 5, 6];
export const grabs = [30, 31, 32, 33, 34, 35];
export const grinds = [40, 41, 42, 43, 43, 43];
export const manual = 50, powerSlide = 51, whole = 13, rolls = [24, 25];
export const signature = driver => 60 + driver;

// The flip before, then the command. Anything else starts over with the
// ordinary flip for that press.
const after = [];
for (const [from, press, to] of [
  [2, 1, 7], [7, 1, 8], [3, 2, 9], [9, 2, 10], [1, 0, 11], [11, 0, 12],
  [1, 1, 13], [1, 2, 14], [2, 0, 15], [3, 0, 16], [2, 2, 17], [3, 1, 18],
  [4, 3, 19], [19, 3, 20], [5, 4, 21], [6, 5, 22], [4, 0, 23], [15, 1, 26], [14, 2, 27],
]) (after[from] ??= [])[press] = to;
export const nextFlip = (before, press) => after[before]?.[press] ?? flips[press];
export const followUps = after;
