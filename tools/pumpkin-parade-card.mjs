// Rebuild only the Pumpkin Parade menu image.
import { renderCourseCard } from "./course-card.mjs";

await renderCourseCard("PumpkinParade", async () => {
  const { pumpkinCard } = await import("/tools/pumpkin-parade-card.js");
  return pumpkinCard();
});
