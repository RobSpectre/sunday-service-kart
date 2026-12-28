// ClassSpeed and ClassLaunch from SimRace, with the extra steering lock
// and braking force from SimDriving. The original browser tuning is Sport.
export const engineClasses = [
  { cc: 50, name: "Cruise", speed: .578, launch: .75, turn: 1, brake: 1 },
  { cc: 100, name: "Sport", speed: .85, launch: 1, turn: 1, brake: 1 },
  { cc: 200, name: "Expert", speed: 1.02, launch: 1.14, turn: 1.18, brake: 1.16 },
];
export const engineClass = cc => engineClasses.find(c => c.cc === cc);
export const defaultCC = 50;
