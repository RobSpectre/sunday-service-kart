// Rebuild only the Cloud Carnival menu image.
import { renderCourseCard } from "./course-card.mjs";

await renderCourseCard("CloudCarnival", async () => {
  const { carnivalCard } = await import("/tools/cloud-carnival-card.js");
  return carnivalCard();
});
