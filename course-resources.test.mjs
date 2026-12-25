import assert from "node:assert/strict";
import * as T from "three";
import { disposeCourse } from "./detail.js";

// Identical sign faces can share an image across several meshes. The course
// owns its signs and geometry, while terrain maps survive for the next track.
const world = new T.Group();
const sign = new T.CanvasTexture({});
const terrain = new T.CanvasTexture({});
const shape = new T.BoxGeometry();
const wall = new T.MeshStandardMaterial();
const road = new T.MeshLambertMaterial({ map: terrain });
const face = new T.MeshBasicMaterial({ map: sign });
const back = new T.MeshBasicMaterial({ map: sign });
const posts = new T.InstancedMesh(shape, wall, 2);
world.add(
  posts,
  new T.Mesh(shape, [face, back, wall]),
  new T.Mesh(shape, road),
  new T.Mesh(shape, face),
);
const counts = new Map();
for (const resource of [sign, terrain, shape, wall, road, face, back, posts]) {
  counts.set(resource, 0);
  resource.addEventListener("dispose", () => counts.set(resource, counts.get(resource) + 1));
}
disposeCourse(world);
for (const [resource, count] of counts) {
  assert.equal(count, resource === terrain ? 0 : 1, resource.constructor.name);
}
console.log("Course cleanup releases shared resources once and keeps reusable terrain maps.");
