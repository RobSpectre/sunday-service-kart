import { openingWorld } from "./opening-world.js";
import {
  startOpeningMusic,
  openingReady,
  engine,
  callTitle,
  stopOpeningSound,
  menuMusic,
} from "./sound.js";
import "./opening.css";

// The first two cuts and the wipe are on the beats of Honk If You're Early.
// Start the title choreography on its own clock so a slow first frame never
// eats into the announcer's call.
const reveal = 5.905;
export function openingSequence(title, renderer, models, shade) {
  const layer = title.querySelector("#opening"),
    canvas = renderer.domElement,
    skip = title.querySelector("#skipIntro"),
    replay = title.querySelector("#replayIntro");
  let world, frame, epoch, cardTime;
  function release() {
    world?.dispose();
    world = null;
    if (canvas.parentNode === layer) canvas.remove();
  }
  function dismiss() {
    if (!title.dataset.intro) return;
    cancelAnimationFrame(frame);
    release();
    stopOpeningSound();
    delete title.dataset.intro;
    layer.style.removeProperty("--wipe");
    menuMusic(true);
  }
  function animate(now) {
    const t = Math.max(0, (now - epoch) / 1000);
    if (t < reveal) {
      world.shot(t);
      const slide = Math.max(0, 1 - Math.abs(3.06 - t) / 0.7);
      if (t > 0.85) engine(Math.min(83, 12 + t * 11), slide * 0.51, t > 4.28);
      const progress = Math.max(0, (t - reveal + 0.38) / 0.38);
      layer.style.setProperty("--wipe", progress * 127 - 116 + "%");
    } else if (world) {
      release();
      engine(null);
      title.dataset.intro = "card";
      cardTime = now;
      callTitle();
    } else if (now - cardTime >= 2180) {
      dismiss();
      return;
    }
    frame = requestAnimationFrame(animate);
  }
  function start() {
    title.dataset.intro = "running";
    startOpeningMusic();
    epoch = performance.now();
    frame = requestAnimationFrame(animate);
  }
  function open(repeat = false) {
    if (title.dataset.intro && title.dataset.intro !== "loading") return;
    document.activeElement?.blur();
    title.dataset.intro = "ready";
    try {
      world = openingWorld(renderer, models, shade);
      layer.prepend(canvas);
      world.shot(0);
    } catch (error) {
      console.warn("Skipping the opening sequence", error);
      dismiss();
      return;
    }
    if (repeat || openingReady()) start();
  }
  window.addEventListener("resize", () => {
    if (title.dataset.intro === "ready") world?.shot(0);
  });
  document.addEventListener("visibilitychange", () => {
    if (document.hidden && ["running", "card"].includes(title.dataset.intro))
      dismiss();
  });
  replay.onclick = (event) => {
    event.stopPropagation();
    open(true);
  };
  layer.onclick = (event) => {
    event.stopPropagation();
    if (title.dataset.intro === "ready" && !skip.contains(event.target))
      start();
    else dismiss();
  };
  window.addEventListener(
    "keydown",
    (event) => {
      if (
        title.parentElement.dataset.screen !== "title" ||
        document.querySelector(
          "dialog[open], #race:not([hidden]), #loading:not([hidden])",
        ) ||
        event.ctrlKey ||
        event.altKey ||
        event.metaKey
      )
        return;
      const state = title.dataset.intro;
      if (!state) {
        if (event.code === "KeyR" && !event.repeat) open(true);
        return;
      }
      if (
        event.code.startsWith("Arrow") ||
        ["KeyW", "KeyA", "KeyS", "KeyD"].includes(event.code)
      ) {
        dismiss();
        return;
      }
      if (
        !["Enter", "Space", "Escape"].includes(event.code) ||
        event.target.closest("nav")
      )
        return;
      event.stopImmediatePropagation();
      event.preventDefault();
      if (event.repeat) return;
      if (state === "ready" && event.code !== "Escape" && event.target !== skip)
        start();
      else dismiss();
    },
    true,
  );
  return { open, dismiss };
}
