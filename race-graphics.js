// Render budgets never affect physics or HUD coordinates. A phone rotating or
// a laptop changing monitors can change both the CSS size and the pixel ratio.
import { read, save } from "./championship.js";

const modes = ["Auto", "Performance", "Balanced", "Quality"];
const settings = {
  Performance: { pixels: 1280 * 720, density: 1, shadow: 0 },
  Balanced: { pixels: 1920 * 1080, density: 1.75, shadow: 1024 },
  Quality: { pixels: 2560 * 1440, density: 2.5, shadow: 2048 },
};

export function graphicsMode() {
  const stored = read("party.graphics");
  return modes.includes(stored) ? stored : "Auto";
}

export function graphicsButton(button, change = () => {}) {
  const refresh = () => { button.textContent = "Graphics · " + graphicsMode(); };
  refresh();
  button.onclick = () => {
    save("party.graphics", modes[(modes.indexOf(graphicsMode()) + 1) % modes.length]);
    refresh();
    change();
  };
}

export function graphicsTier(mode, { cores, memory, edge, touch }, seats) {
  if (settings[mode]) return mode;
  if (cores <= 4 || memory <= 4 || edge <= 4096 || seats > 2) return "Performance";
  return cores >= 8 && !touch && seats === 1 && edge >= 8192 ? "Quality" : "Balanced";
}

export function hardware(renderer) {
  const gl = renderer?.getContext?.();
  return {
    cores: globalThis.navigator?.hardwareConcurrency || 0,
    memory: globalThis.navigator?.deviceMemory || Infinity,
    touch: !!window.matchMedia?.("(pointer: coarse)").matches,
    edge: gl ? Math.min(gl.getParameter(gl.MAX_RENDERBUFFER_SIZE),
      gl.getParameter(gl.MAX_TEXTURE_SIZE), ...gl.getParameter(gl.MAX_VIEWPORT_DIMS)) : Infinity,
  };
}

export function renderBudget(tier, seats, width, height, dpr, edge, step = 0) {
  const { pixels, density, shadow } = settings[tier];
  const cap = seats === 1 ? pixels : Math.min(pixels, 1920 * 1080);
  const maximum = Math.min(density, Math.max(1, dpr || 1), Math.sqrt(cap / (width * height)),
    edge / Math.max(width, height));
  // Preserve at least 480 x 270 per quadrant on a large split screen.
  const floor = Math.min(maximum, Math.sqrt((seats > 1 ? 960*540 : 640*360) / (width * height)));
  let limit = 0;
  while (limit < 5 && maximum * .82 ** limit > floor) limit++;
  // Solo shadows can still be disabled after the size stops shrinking.
  if (shadow && seats === 1) limit = Math.max(limit, 3);
  return {
    limit,
    ratio: Math.max(floor, maximum * .82 ** step),
    shadow: seats > 1 || step >= 3 ? 0 : Math.min(edge, step ? 512 : 2048, shadow),
  };
}

// Ignore shader warmup, individual hitches, resizes and tab switches. Only
// sustained pressure should lower quality. Restore it more slowly to avoid
// repeatedly reallocating the drawing buffer around a frame-rate boundary.
export function adaptiveResolution() {
  let step = 0, limit = 5, elapsed = 0, frames = 0, late = 0, spare = 0;
  function reset() { elapsed = frames = late = spare = 0; }
  return {
    get step() { return step; },
    setLimit(value) {
      limit = value;
      step = Math.min(step, limit);
    },
    reset,
    sample(ms) {
      if (!(ms > 0) || ms > 500) { reset(); return false; }
      frames++;
      elapsed += ms;
      if (ms > 36) late++;
      if (elapsed < 1400 || frames < 12) return false;
      const before = step;
      const overloaded = late >= frames * .5;
      spare = !late && elapsed / frames < 19 ? spare + 1 : 0;
      if (overloaded && step < limit) step++;
      if (spare >= 6 && step > 0) step--;
      elapsed = frames = late = 0;
      if (step === before) return false;
      reset();
      return true;
    },
  };
}
