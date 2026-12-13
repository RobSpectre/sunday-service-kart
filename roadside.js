import { alignKart } from "./dynamics.js";
import { crossing } from "./crossings.js";
import { streetTraffic } from "./traffic.js";
import { temperanceCalls } from "./temperance.js";
import * as T from "three";
import { ball, box, cyl, group } from "./models.js";

const ink = 0x192039,
  cream = 0xfff7dd,
  red = 0xe1192c,
  skin = 0xffb578;
function placard(root, text, w, h, color) {
  const cv = document.createElement("canvas"),
    ctx = cv.getContext("2d");
  if (!ctx.fillText) return;
  cv.width = 512;
  cv.height = 192;
  ctx.fillStyle = color;
  ctx.fillRect(0, 0, 512, 192);
  ctx.strokeStyle = "#fffded";
  ctx.lineWidth = 9;
  ctx.strokeRect(6, 6, 500, 180);
  ctx.fillStyle = "#fff";
  ctx.font = "400 78px Bungee, sans-serif";
  ctx.textBaseline = "middle";
  ctx.textAlign = "center";
  const lines = text.split("|");
  lines.forEach((s, i) =>
    ctx.fillText(s, 256, 96 + 84 * (i - (lines.length - 1) * 0.5), 476),
  );
  const map = new T.CanvasTexture(cv);
  map.colorSpace = T.SRGBColorSpace;
  const mesh = new T.Mesh(
    new T.PlaneGeometry(w, h),
    new T.MeshBasicMaterial({ map, side: T.DoubleSide }),
  );
  mesh.rotation.y = Math.PI;
  root.add(mesh);
}
function pedestrian(root, id, i) {
  const pivot = group(root),
    body = group(pivot),
    legs = [],
    arms = [];
  const coat =
    id === 3
      ? red
      : id === 1
        ? 0x32234c
        : id === 2
          ? ink
          : [0xfc921e, 0x18a793, 0x1d60bc][i];
  const face = [skin, 0xc88052, 0xffc28a][i];
  const head = group(body, 0, 1.76);
  ball(body, coat, 0, 1.06, 0, 0.44, 0.55, 0.32);
  if (id === 1) cyl(body, coat, 0, 0.64, 0, 0.58, 0.89, "y", 0.32);
  for (const s of [-1, 1]) {
    const leg = group(pivot, 0.18 * s, 0.73);
    cyl(leg, ink, 0, -0.28, 0, 0.137, 0.56);
    ball(leg, 0x282232, 0, -0.59, -0.069, 0.159, 0.14, 0.24);
    legs.push(leg);
    const arm = group(body, 0.39 * s, 1.34);
    arm.rotation.z = s * 0.38;
    cyl(arm, coat, 0, -0.255, 0, 0.127, 0.51);
    ball(arm, face, 0, -0.56, 0, 0.142);
    arms.push(arm);
    ball(head, ink, s * 0.16, 0.042, -0.426, 0.054, 0.087, 0.04);
    ball(head, ink, s * 0.166, 0.172, -0.41, 0.112, 0.027, 0.023).rotation.z =
      s * 0.27;
  }
  ball(head, face, 0, 0.038, 0, 0.498, 0.495, 0.457);
  ball(head, 0x551b26, 0, -0.17, -0.417, 0.115, 0.082, 0.042);
  ball(head, ink, 0, 0.31, 0.078, 0.512, 0.304, 0.461);
  if (id === 0) {
    ball(head, coat, 0, 0.38, 0, 0.54, 0.252, 0.51);
    ball(head, coat, 0, 0.308, -0.33, 0.5, 0.055, 0.37);
    const banner = group(body, 0.6, 2.72, 0);
    box(banner, 0x674423, 0, -0.72, 0.06, 0.075, 1.44, 0.075);
    placard(
      banner,
      ["NO DATA|CENTERS", "SAVE OUR|WATER", "FARMS NOT|SERVERS"][i],
      1.94,
      1.15,
      ["#c72832", "#2366ac", "#16723f"][i],
    );
  } else if (id === 1) {
    ball(head, 0x15112c, 0, 0.21, 0.24, 0.665, 0.652, 0.61);
    ball(head, ink, 0, 0.39, 0, 0.753, 0.085, 0.68);
    for (const s of [-1, 1])
      ball(head, cream, 0.24 * s, -0.44, -0.201, 0.254, 0.15, 0.148);
    box(body, cream, 0, 0.969, -0.324, 0.081, 0.33, 0.041);
    box(body, cream, 0, 1.025, -0.324, 0.229, 0.068, 0.042);
  } else if (id === 3) {
    ball(head, cream, 0, -0.272, -0.183, 0.471, 0.369, 0.342);
    ball(head, 0x58263b, 0, -0.18, -0.497, 0.141, 0.096, 0.061);
    cyl(head, cream, 0, 0.322, 0, 0.55, 0.16);
    cyl(head, red, 0, 0.664, 0, 0.528, 0.614, "y", 0.033);
    ball(head, cream, 0, 0.993, 0, 0.154);
    cyl(body, ink, 0, 0.919, 0, 0.451, 0.129);
    box(body, 0xffc61a, 0, 0.919, -0.454, 0.172, 0.138, 0.04);
  } else box(head, ink, 0, 0.063, -0.422, 0.843, 0.147, 0.075, 0.036);
  pivot.scale.setScalar(id === 1 ? 1.6 : 1.2);
  return (x, z, t, pose) => {
    pivot.position.set(-x, 0, z);
    const stride = Math.sin(t * (id === 0 ? 12 : 6) + i);
    body.position.y = 0.098 * Math.abs(stride);
    body.rotation.z = stride * 0.11;
    head.rotation.y = stride * 0.31;
    legs[0].rotation.x = stride * 0.69;
    legs[1].rotation.x = -stride * 0.69;
    arms[0].rotation.x = -stride * 0.9;
    arms[1].rotation.x = id === 0 ? 2.48 : id === 1 ? pose * 2.8 : stride * 0.9;
    body.rotation.x = id === 3 ? -pose * 0.68 : 0;
  };
}
function vignette(scene, id, clinic) {
  const root = group(scene),
    crowd = [],
    props = group(root);
  const n = id === 0 ? 3 : id === 3 ? 2 : 1;
  for (let i = 0; i < n; i++) crowd.push(pedestrian(root, id, i));
  if (id === 1) {
    // An exaggerated, tumbling cartoon token.
    box(props, 0x834927, 0, 0, 0, 0.134, 1.61, 0.155, 0.05);
    box(props, 0xb9d9fa, 0.154, 0.53, 0, 0.89, 0.558, 0.213, 0.087);
    box(props, cream, 0.553, 0.53, 0, 0.114, 0.69, 0.232, 0.04);
    const sign = group(root, 0, 4.84, 0);
    placard(sign, "WATER|ONLY!", 4, 1.73, "#77173d");
    sign.name = "slogan";
  } else if (id === 3) {
    for (let k = 0; k < 14; k++)
      ball(
        props,
        k % 2 ? 0x97ca14 : 0xc7dd19,
        Math.sin(k * 3) * 0.98,
        0.057,
        Math.cos(k * 5) * 0.61,
        1.24,
        0.074,
        0.86,
      );
    for (let k = 0; k < 10; k++) ball(props, 0xb8e82c, 0, 1, 0, 0.121);
  } else if (id === 2) {
    const flash = group(root);
    flash.name = "flash";
    for (let i = 0; i < 9; i++)
      box(
        flash,
        i % 2 ? 0xff7021 : 0xffe837,
        0,
        0,
        0,
        0.31,
        3.21,
        0.26,
      ).rotation.z = i * 0.35;
    if (clinic) {
      const sign = group(root, 0, 3.7, 0);
      sign.name = "clinic";
      placard(sign, "+ CLINIC", 4.5, 1.38, "#038681");
      for (let j = 0; j < 11; j++)
        ball(
          props,
          j % 2 ? 0x564c69 : 0x93899c,
          Math.sin(8 * j) * 1.33,
          j * 0.304,
          Math.cos(j) * 0.92,
          1.12,
        );
    } else {
      box(props, 0x2a2144, 0, 0.75, 0, 4.53, 0.94, 2.05, 0.27);
      box(props, 0x211c36, 0.12, 1.51, 0, 2.88, 0.84, 1.98, 0.246);
      box(props, 0x539bbd, 0, 1.53, -0.977, 2.6, 0.62, 0.105, 0.05);
      for (const s of [-1, 1]) {
        cyl(props, ink, s * 1.45, 0.474, -0.93, 0.51, 0.28, "z");
        cyl(props, 0xced8df, s * 1.45, 0.474, -1.102, 0.26, 0.055, "z");
      }
    }
  }
  return { root, crowd, props };
}
export function roadside(
  scene,
  where,
  route,
  racers,
  say,
  voice,
  viewer = racers[0],
  viewers = [viewer],
) {
  const { length, frame, streets } = route,
    warning = document.querySelector("#warning");
  const spots = [];
  // Keep events away from the apex of a corner. Stagger them along long blocks.
  for (const [index, st] of streets.entries()) {
    // Leave the parking lot to the floor crews. Ghosts cross the racing
    // line just inside the mall, at the food court and at the fountain.
    if (where === 7 && ![3, 5, 7].includes(index)) continue;
    const span = st.end - st.start;
    if (span < 143) continue;
    const count = Math.max(1, Math.floor(span / 220));
    for (let j = 0; j < count; j++) {
      const d = st.start + (span * (j + 0.57)) / count;
      spots.push({
        d,
        side: spots.length % 2 ? 1 : -1,
        clinic: where === 2 && spots.length % 2 === 1,
      });
    }
  }
  if (where >= 4 && spots.length === 0)
    spots.push({ d: length * 0.62, side: 1 });
  // A single animated crossing cannot be at two different bends at once.
  // Reuse one actor group per simultaneously visible site.
  const kinds = [];
  function actor(clinic) {
    const group = {
      clinic,
      ...(where >= 4 ? crossing(scene, where) : vignette(scene, where, clinic)),
    };
    kinds.push(group);
    return group;
  }
  actor(false);
  if (where === 2) actor(true);
  const wrap = (d) => (((d % length) + length * 1.5) % length) - length / 2;
  const calls = where === 1 ? temperanceCalls(voice) : null;
  const traffic = streetTraffic(
    scene,
    where,
    route,
    racers,
    viewer,
    say,
    viewers,
  );
  function tick(t) {
    let text = traffic?.tick(t) || "";
    for (const { root } of kinds) root.visible = false;
    if (t < 0) {
      warning.textContent = "";
      if (calls && warning.dataset) delete warning.dataset.speech;
      return;
    }
    for (const [index, event] of spots.entries()) {
      const { d, side, clinic } = event,
        gap = wrap(d - viewer.d);
      const show = viewers.some((r) => {
        const distance = wrap(d - r.d) * (r.rear ? -1 : 1);
        return distance > -12 && distance < 108;
      });
      if (!show && !racers.some((r) => Math.abs(wrap(d - r.d)) < 10)) continue;
      const { root, crowd, props, move, label, period } =
        kinds.find((k) => k.clinic === clinic && (!show || !k.root.visible)) ??
        actor(clinic);
      const u =
        (t / (period ?? (where === 0 ? 4.7 : where === 1 ? 2.55 : 3.85)) +
          index * 0.271) %
        1;
      const pulse = Math.sin(u * Math.PI);
      const lane = side * (1 - 2 * u) * 11;
      if (show) {
        root.visible = true;
        const ground = frame(d);
        root.position.copy(ground.pos);
        alignKart(root, ground, 0);
        if (!viewer.cut && gap > 0 && gap < 61) {
          text =
            label ??
            [
              "Data center protest",
              "Temperance patrol",
              clinic ? "Clinic blast · Smoke" : "Drive-by!",
              "SantaCon crossing",
            ][where];
          if (calls && viewer.finished == null)
            calls.approach(t, viewer.d / length);
        }
      }
      function hazard(x, z, w, label, ground = false) {
        for (const r of racers) {
          if (
            r.cut ||
            r.shield > t ||
            r.hit > t ||
            r.wall ||
            r.rail ||
            r.height > (ground ? 0.27 : 1.26) ||
            Math.abs(wrap(d + z - r.d)) > 1.98 ||
            Math.abs(r.x - x) > w
          )
            continue;
          r.v *= 0.52;
          r.hit = t + 0.83;
          r.boost = 0;
          r.level = r.slide = r.charge = 0;
          if (r === viewer) say(label, 180);
        }
      }
      if (move) {
        move(t, u, side, show, hazard);
        continue;
      }
      if (where === 0) {
        crowd.forEach((move, i) => {
          const x = lane + (i - 1) * 1.84;
          if (show) move(x, i * 1.48, t, 0);
          hazard(x, i * 1.48, 1.4, "Road blocked!");
        });
      } else if (where === 1) {
        const x = side * (9 - 18 * u),
          y = 0.73 + 2.05 * pulse - 1.34 * u;
        if (show) {
          crowd[0](side * 9, 0, t, 1 - pulse);
          root.getObjectByName("slogan").position.x = -side * 8;
          props.position.set(-x, y, 0);
          props.rotation.z = t * 10;
        }
        if (y < 2.12) hazard(x, 0, 1.65, "Temperance tantrum!");
      } else if (where === 2) {
        const x = clinic ? side * 4.1 : lane;
        if (show) {
          const fx = root.getObjectByName("flash");
          crowd[0](
            clinic ? side * (10 - 3 * pulse) : lane,
            clinic ? -1 : -0.99,
            t,
            pulse,
          );
          props.position.set(-x, 0, 0);
          fx.position.set(-x, 1.91, -1.27);
          fx.scale.setScalar(0.62 + 0.3 * Math.sin(9 * t));
          if (clinic) {
            root.getObjectByName("clinic").position.x = -side * 10;
            fx.visible = u < 0.2;
            props.scale.setScalar(0.79 + 0.34 * pulse);
            props.rotation.y = t * 0.62;
          } else fx.visible = u > 0.18 && u < 0.76;
        }
        hazard(x, 0, clinic ? 3.3 : 2.8, clinic ? "Smoke cloud!" : "Detour!");
      } else {
        const x = side * 3.15;
        crowd.forEach((move, i) => {
          const person = i ? lane : x + side * (1 - pulse) * 7;
          if (show) move(person, i ? 2.5 : 0, t, i ? 0 : pulse);
          hazard(person, i ? 2.5 : 0, 1.35, "Santa crossing!");
        });
        if (show) {
          props.position.set(-x, 0, -1.76);
          props.children.slice(14).forEach((p, k) => {
            const f = (k * 0.1 + t * 2.4) % 1;
            p.visible = pulse > 0.76;
            p.position.set(
              -side * (1 - pulse) * 7 + (k % 3) * 0.08,
              1.73 * (1 - f * f),
              0.79 - f,
            );
          });
        }
        hazard(x, -1.76, 2.43, "Santa spill!", true);
      }
    }
    const caption = calls?.caption(t);
    if (calls && warning.dataset) warning.dataset.speech = String(!!caption);
    warning.textContent = caption || text;
  }
  function dispose() {
    traffic?.dispose();
    voice?.pause();
    warning.textContent = "";
    if (calls && warning.dataset) delete warning.dataset.speech;
    for (const { root } of kinds)
      root.traverse((o) => {
        o.geometry?.dispose();
        if (o.userData.owned) o.material.dispose();
        if (o.material?.map) {
          o.material.map.dispose();
          o.material.dispose();
        }
      });
  }
  return { tick, dispose };
}
