import { openingWorld } from "./opening-world.js";
import { vehicle } from "./models.js";

export function opening(getRenderer, shade) {
  if (matchMedia("(prefers-reduced-motion: reduce)").matches) return;
  const layer = document.createElement("section");
  layer.id = "party-intro";
  layer.innerHTML = '<button type="button">Skip intro</button>';
  const title = document.querySelector(".party-head").cloneNode(true);
  title.hidden = true;
  layer.append(title);
  const main = document.querySelector("main");
  main.hidden = true;
  document.body.append(layer);
  const events = new AbortController();
  let world, canvas, frame, begin;
  function done() {
    events.abort();
    cancelAnimationFrame(frame);
    world?.dispose();
    canvas?.remove();
    layer.remove();
    main.hidden = false;
  }
  window.addEventListener("keydown", e=>{
    if(e.ctrlKey || e.metaKey || e.altKey) return;
    e.preventDefault();e.stopImmediatePropagation();done();
  },{capture:true, signal:events.signal});
  layer.onclick = done;
  function draw(now) {
    try {
      if (!world) {
        const renderer = getRenderer();
        canvas = renderer.domElement;
        layer.prepend(canvas);
        world = openingWorld(renderer,[6,7,8,1,9,5].map(id=>vehicle(id)),shade);
        // The first picture prepares every material. On a slow computer
        // that takes seconds, so start the ride's clock once it is up.
        world.shot(0);
        frame=requestAnimationFrame(now=>{ begin=now; draw(now); });
        return;
      }
      const t=Math.max(0,(now-begin)/1000);
      if (t>7.9) return done();
      if (t>5.9) title.hidden=false;
      else world.shot(t);
      frame=requestAnimationFrame(draw);
    } catch { done(); }
  }
  frame=requestAnimationFrame(draw);
}
