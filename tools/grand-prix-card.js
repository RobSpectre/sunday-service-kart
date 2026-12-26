import * as T from "three";
import { circuit } from "/courses.js";
import { detail } from "/detail.js";

const faces = [["Bungee", "bungee", 400], ["Alfa Slab One", "alfa-slab-one", 400]];

export async function grandPrixCard({ id, from, to, fov }) {
  // The boards beside the road are painted with the menu lettering.
  for (const [family, file, weight] of faces) {
    const face = new FontFace(family, `url(/node_modules/@fontsource/${file}/files/${file}-latin-${weight}-normal.woff2)`);
    document.fonts.add(await face.load());
  }
  const renderer = new T.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
  renderer.setSize(1920, 1080, false);
  const scene = new T.Scene();
  const route = circuit(scene, id);
  const light = detail(scene, renderer, id, route.world);
  const camera = new T.PerspectiveCamera(fov, 16 / 9, .1, 420);
  const [eye, aim] = [from, to].map(([d, lane, up]) => {
    const { pos } = route.frame(d, lane);
    pos.y += up;
    return pos;
  });
  camera.position.copy(eye);
  camera.lookAt(aim);
  light?.(route.frame(from[0]).pos, aim.clone().sub(eye).normalize());
  route.world.userData.animate?.(3, camera.position);
  renderer.render(scene, camera);
  const card = document.createElement("canvas");
  card.width = 960;
  card.height = 540;
  const ctx = card.getContext("2d");
  ctx.imageSmoothingQuality = "high";
  ctx.drawImage(renderer.domElement, 0, 0, 960, 540);
  renderer.dispose();
  return card.toDataURL("image/png").split(",")[1];
}
