// Rebuild the Grand Prix menu images from the courses themselves.
// Pass course IDs to redraw only those.
import { renderCourseCard } from "./course-card.mjs";
import { interlagos, monaco, shanghai, spa, suzuka } from "../catalog.js";

// Station and lane of the camera, its height, then what it looks at.
const cards = {
  [monaco]: { name: "Monaco", from: [2640, -3, 6.5], to: [2790, 6, 5], fov: 58 },
  [spa]: { name: "Spa", from: [690, 2, 6], to: [860, 0, 7], fov: 50 },
  [shanghai]: { name: "Shanghai", from: [5175, -4, 5], to: [5290, 1, 13], fov: 60 },
  [suzuka]: { name: "Suzuka", from: [5240, 4, 5], to: [5345, -14, 11], fov: 60 },
  [interlagos]: { name: "Interlagos", from: [4330, -5, 5.5], to: [4470, 6, 9], fov: 60 },
};
const only = process.argv.slice(2).map(Number);
for (const [id, { name, ...view }] of Object.entries(cards)) {
  if (only.length && !only.includes(Number(id))) continue;
  await renderCourseCard(name, async spec => {
    const { grandPrixCard } = await import("/tools/grand-prix-card.js");
    return grandPrixCard(spec);
  }, { id: Number(id), ...view });
}
