import { colors, names } from "./models.js";

const size = 224;
const ink = "#061633";
const gold = "#ffdf12";
const circle = Math.PI * 2;
// A dozen rivals still leave the road visible between them.
export const localPin = 17, rivalPin = 9.5;

// Keep the player on the exact driving line. Separate the other badges
// with a soft pull back to their pins, so a pass doesn't reshuffle a whole pack.
export function spreadBadges(pins, dt) {
  const pull = Math.exp(-13 * dt);
  // Break ties on the starting grid with the golden angle. Otherwise twelve
  // nearly collinear markers could spread into a long string of icons.
  const goldenAngle = 2.4;
  for (let i = 0; i < pins.length; i++) {
    const p = pins[i];
    p.x = p.u + (p.dx || 0) * pull;
    p.y = p.v + (p.dy || 0) * pull;
    if (
      i &&
      p.dx == null &&
      Math.hypot(p.u - pins[0].u, p.v - pins[0].v) < 10
    ) {
      p.x += 4 * Math.cos(i * goldenAngle);
      p.y += 4 * Math.sin(i * goldenAngle);
    }
  }
  for (let pass = 0; pass < 32; pass++) {
    let settled = true;
    for (let i = 1; i < pins.length; i++) {
      const p = pins[i];
      for (let j = 0; j < i; j++) {
        const q = pins[j];
        const x = p.x - q.x,
          y = p.y - q.y;
        const distance = Math.hypot(x, y);
        const push = p.r + q.r + 1 - distance;
        if (push <= 0.05) continue;
        const step = j ? push / 2 : push;
        const sx = step * (distance ? x / distance : Math.cos(i * goldenAngle));
        const sy = step * (distance ? y / distance : Math.sin(i * goldenAngle));
        p.x += sx;
        p.y += sy;
        if (j) {
          q.x -= sx;
          q.y -= sy;
        }
        settled = false;
      }
    }
    for (let i = 1; i < pins.length; i++) {
      const p = pins[i];
      const edge = p.r + 1;
      p.x = Math.min(size - edge, Math.max(edge, p.x));
      p.y = Math.min(size - edge, Math.max(edge, p.y));
    }
    if (settled) break;
  }
  for (const p of pins) {
    p.dx = p.x - p.u;
    p.dy = p.y - p.v;
  }
}

function surface(side) {
  const canvas = document.createElement("canvas");
  canvas.width = canvas.height = side * 2;
  const ctx = canvas.getContext("2d");
  ctx.scale?.(2, 2);
  ctx.lineCap = ctx.lineJoin = "round";
  return ctx;
}

function stroke(ctx, path, color, width) {
  ctx.strokeStyle = color;
  ctx.lineWidth = width;
  ctx.stroke(path);
}

function backdrop(route, project) {
  const ctx = surface(size);
  const road = new Path2D();
  for (let d = 0; d < route.length; d += 4)
    road.lineTo(...project(route.point(d)));
  road.closePath();
  stroke(ctx, road, ink, 10);
  stroke(ctx, road, "#e5f4ff", 6.5);
  for (const { path } of route.cuts) {
    const branch = new Path2D();
    for (const p of path.getPoints(30)) branch.lineTo(...project(p));
    stroke(ctx, branch, ink, 7);
    stroke(ctx, branch, "#21f6c7", 4);
  }
  const { pos, f } = route.frame(0);
  ctx.translate(...project(pos));
  ctx.rotate(Math.atan2(f.z, f.x));
  ctx.fillStyle = ink;
  ctx.fillRect(-5, -9, 10, 18);
  ctx.fillStyle = "white";
  for (let row = 0; row < 4; row++)
    ctx.fillRect(((row % 2) - 1) * 4, -8 + 4 * row, 4, 4);
  return ctx.canvas;
}

function badge(portrait, local, tint) {
  const ctx = surface(64);
  function disc(r, color) {
    ctx.fillStyle = color;
    ctx.beginPath();
    ctx.arc(32, 32, r, 0, circle);
    ctx.fill();
  }
  disc(32, ink);
  disc(28, local ? gold : "white");
  disc(local ? 23 : 25, tint);
  ctx.clip();
  // Reuse the transparent portraits already rendered in the garage.
  function draw() {
    const span = portrait.naturalWidth * 0.78;
    ctx.drawImage(
      portrait,
      (portrait.naturalWidth - span) / 2,
      portrait.naturalHeight * 0.46 - span / 2,
      span,
      span,
      7,
      7,
      50,
      50,
    );
  }
  if (portrait.complete && portrait.naturalWidth) draw();
  else portrait.addEventListener("load", draw, { once: true });
  return ctx.canvas;
}

// Little wings where an aircraft waits.
const wings = "M -8 -2.6 L 8 -2.6 L 8 .8 L 1.7 .8 L 1.2 4.6 L 3.6 4.6 L 3.6 6.6 L -3.6 6.6 L -3.6 4.6 L -1.2 4.6 L -1.7 .8 L -8 .8 Z";

export function minimap(route, racers, me) {
  const ctx = surface(size);
  // The deterministic Node simulations have no raster surface.
  if (!ctx.drawImage) return { draw() {}, dispose() {} };
  ctx.canvas.id = "map";
  ctx.canvas.setAttribute(
    "aria-label",
    "Course map · " + names[me.id] + " in gold",
  );
  document.querySelector("#race").append(ctx.canvas);
  const project = (p) => {
    const [x, y] = route.map(p);
    return [size / 2 + x * 0.66, size / 2 + y * 0.66];
  };
  const track = backdrop(route, project);
  const arrow = new Path2D("M 13 -5 L 22 0 L 13 5 Z");
  const plane = new Path2D(wings);
  let crafts = [];
  const portraits = document.querySelectorAll("#drivers img");
  const pins = [me, ...racers.filter((r) => r !== me)].map((r, i) => {
    const tint = "#" + colors[r.id].toString(16).padStart(6, "0");
    return {
      r: i ? rivalPin : localPin,
      driver: r,
      art: badge(portraits[r.id], !i, tint),
      tint,
    };
  });
  return {
    draw(dt, forward) {
      ctx.clearRect(0, 0, size, size);
      ctx.drawImage(track, 0, 0, size, size);
      for (const c of crafts) {
        if (c.state !== "parked") continue;
        ctx.save();
        ctx.translate(...project(c.spot.at.pos));
        stroke(ctx, plane, ink, 4);
        ctx.fillStyle = "#ff5a3c";
        ctx.fill(plane);
        ctx.restore();
      }
      for (const p of pins) [p.u, p.v] = project(p.driver.base.position);
      spreadBadges(pins, dt);
      for (const p of pins) {
        if (Math.hypot(p.dx, p.dy) <= p.r) continue;
        const link = new Path2D();
        link.moveTo(p.u, p.v);
        link.lineTo(p.x, p.y);
        stroke(ctx, link, ink, 4);
        stroke(ctx, link, p.tint, 2);
        ctx.beginPath();
        ctx.arc(p.u, p.v, 2.7, 0, circle);
        ctx.fillStyle = p.tint;
        ctx.fill();
        ctx.lineWidth = 1.3;
        ctx.strokeStyle = ink;
        ctx.stroke();
      }
      for (let i = pins.length - 1; i >= 0; i--) {
        const { art, x, y, r } = pins[i];
        ctx.drawImage(art, x - r, y - r, 2 * r, 2 * r);
      }
      ctx.save();
      ctx.translate(pins[0].x, pins[0].y);
      ctx.rotate(Math.atan2(forward.z, forward.x));
      stroke(ctx, arrow, ink, 3);
      ctx.fillStyle = gold;
      ctx.fill(arrow);
      ctx.restore();
    },
    set flights(sky) { crafts = sky.crafts; },
    dispose() {
      ctx.canvas.remove();
    },
  };
}
