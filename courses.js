import { bridges } from "./elevation.js";
import { riverChannel, riverCrossing } from "./river.js";
import { channels, riverSurface } from "./east-river.js";
import { airWorks } from "./air-works.js";
import { makeTerrain, ribbon, fitRoadside, alignAnchors } from "./terrain.js";
import { sharonRoad } from "./sharon-road.js";
import { sharonLandmarks, sharonParcel } from "./sharon-landmarks.js";
import { dress } from "./scenery.js";
import { surface } from "./detail.js";
import * as T from "three";
import { courseCurve } from "./routes.js";
export { courseCurve };
import { group, box, cyl, ball, batch, luminous } from "./scenery-parts.js";
import { palettes } from "./lighting-presets.js";
import { landscapeTrack } from "./track-worlds.js";
import { venues, localVenues, cloudCarnival, pumpkinParade, isGrandPrix, racePads } from "./catalog.js";
import { placeStations, RAMP } from "./block-party.js";
import { clearStands } from "./roadside-pickups.js";
import { placeAircraft } from "./aircraft-spots.js";
import { placePals } from "./high-five.js";
import { dressStreets } from "./street-kits.js";
const V = T.Vector3,
  white = 0xfff6dd,
  ink = 0x17223a;
export { venues };
export function courseMap(id) {
  const { length, point, map, cuts } = courseCurve(id);
  const path =
    "M" +
    Array.from({ length: 500 }, (_, i) =>
      map(point((i * length) / 500))
        .map((x) => x.toFixed(1))
        .join(","),
    ).join("L") +
    "Z";
  return `<svg viewBox="-156 -153 312 306" aria-label="Circuit layout">
 <g fill="none" stroke-linejoin="round">
 <path d="${path}" stroke="#081333" stroke-width="19" transform="translate(0 4)"/>
 <path d="${path}" stroke="white" stroke-width="17"/>
 <path d="${path}" stroke="#152348" stroke-width="13"/>
 <path d="${path}" stroke="white" stroke-width="1.6" stroke-dasharray="6 5"/>
 ${cuts
   .map(
     (c) =>
       `<path d="M${c.path
         .getPoints(32)
         .map((p) => map(p).join(","))
         .join("L")}" stroke="#0cedcf" stroke-width="6"/>`,
   )
   .join("")}
 </g>
 <circle r="9" fill="#ffda15" stroke="#07153a" stroke-width="3"><animateMotion path="${path}" dur="7s" repeatCount="indefinite"/></circle></svg>`;
}
export function circuit(scene, id, trial = false, plan = null, flying = false) {
  const route = courseCurve(id),
    { length, frame, streets, cuts, landmarks } = route,
    world = group(scene),
    allPads = racePads(id, route, trial);
  const stations = placeStations({ ...route, pads: allPads }, plan);
  // Browser karts cover more ground per second than the desktop 50cc karts.
  // Leave enough runway to land before another jump. Filter before meshing
  // so both the geometry and the simulation see exactly the same course.
  const pads = allPads.filter(p => p.type === "crate" || !stations.some(s =>
    s.type === RAMP && s.d > p.d - 85 && s.d < p.d + p.size + 85));
  // A warning board must not hide a pal in the run-up or the celebration.
  const pals = placePals({ ...route, pads, stations }, id);
  const furniture = group();
  const bridge = bridges[id];
  const river = channels[id] ?? (bridge && riverChannel(route, bridge));
  const onBridge = (d) =>
    bridge && Math.abs(route.wrap(d) - bridge.center) < bridge.half;
  let parent = world,
    dressing = false;
  function at(d, x = 0, cut = null) {
    // Keep the cut-out riverbanks free of buildings, fields and street furniture.
    if (
      dressing &&
      bridge &&
      Math.abs(route.wrap(d) - bridge.center) < bridge.half + 17
    )
      return group();
    return fitRoadside(group(parent), frame(d, x, cut));
  }
  const city = id >= 2;
  const carnival = id === cloudCarnival;
  const autumn = id === pumpkinParade;
  const circuitDay = isGrandPrix(id);
  const { sky, sun: keylight, ground, night, road, curb } = palettes[id];
  scene.background = new T.Color(sky);
  scene.fog = new T.Fog(sky, carnival ? 140 : circuitDay ? 120 : autumn ? 96 : id === 7 ? 30 : 75, carnival || circuitDay ? 280 : id === 7 ? 138 : 202);
  scene.add(
    new T.HemisphereLight(
      id === 7 ? 0xcbd9ff : night ? 0xd1d9ff : 0xfffaff,
      carnival ? 0xb3dafe : autumn ? 0xffaca5 : id === 10 ? 0xec95ff : 0xb5aeb3,
      carnival ? 2.21 : autumn ? 1.98 : night ? 1.6 : 1.91,
    ),
  );
  const sun = new T.DirectionalLight(keylight, autumn ? 1.58 : night ? 1.1 : 2);
  sun.position.set(-30, 50, 20);
  scene.add(sun);
  if (!carnival) makeTerrain(
    world,
    route,
    new T.MeshLambertMaterial({ color: ground, map: surface("grass"), vertexColors: autumn || !route.native }),
    river,
    autumn ? [[1.26, 1, .72], [.74, .95, .86]] :
      route.native ? null : [[1.16, 1.04, .84], [.84, .98, .92]],
  );
  if (channels[id]) riverSurface(world, river);
  const signs = new Map();
  function sign(a, text, x, y, z, w, h, color = "#126046", angle = 0, paint) {
    const key = text + color;
    if (!signs.has(key)) {
      const cv = document.createElement("canvas"),
        c = cv.getContext("2d");
      if (!c.fillText) return;
      const width = text === "?" ? 128 : text.length > 15 ? 768 : 512;
      cv.width = paint ? 1024 : width;
      cv.height = paint ? 256 : 128;
      if (paint) {
        c.scale(2, 2);
        paint(c, text);
      } else {
        c.fillStyle = color;
        c.fillRect(0, 0, width, 128);
        c.strokeStyle = "#ffffffce";
        c.lineWidth = 4;
        c.strokeRect(6, 6, width - 12, 116);
        c.fillStyle = "#fffced";
        c.textAlign = "center";
        c.textBaseline = "middle";
        c.font = [0, 1, 4, 5, 12].includes(id)
          ? '400 74px "Alfa Slab One", serif'
          : "400 76px Bungee, sans-serif";
        c.fillText(text, width / 2, 68, width - 25);
      }
      const map = new T.CanvasTexture(cv);
      map.colorSpace = T.SRGBColorSpace;
      map.anisotropy = 4;
      signs.set(key, new T.MeshBasicMaterial({ map }));
    }
    const mesh = new T.Mesh(new T.PlaneGeometry(w, h), signs.get(key));
    mesh.position.set(x, y, z);
    mesh.rotation.y = Math.PI + angle;
    a.add(mesh);
  }
  function tree(a, x, z) {
    for (let j = 0; j < 7; j++)
      ball(
        a,
        [0x32823a, 0x4ba528, 0x80b839][j % 3],
        x + 2.3 * Math.sin(j * 2.4),
        4.8 + j * 0.38,
        z + 2.3 * Math.cos(j * 2.4),
        1.67,
        1.54,
        1.52,
      );
    cyl(a, 0x724831, x, 2, z, 0.34, 5);
    for (let n = 0; n < 3; n++)
      ball(
        a,
        [0x197944, 0x52a42d, 0x8fc52e][n],
        x + n * 0.34,
        4 + n * 1.42,
        z,
        3.4 - n * 0.6,
      );
  }
  function block(a, s, j, h, label) {
    // Only small, unnamed storefronts can collapse. The district's
    // landmarks, taller builds and surrounding scenery stay anchored.
    if (!label && h <= 12) {
      a = group(a);
      a.userData.breakable = "shop";
    }
    const wall = [0xad5441, 0x813c39, 0xce865d, 0x715b70][j % 4];
    box(a, wall, 0, h / 2, 0, 14, h, 18).userData.surface = "brick";
    for (const z of [-8.7, 8.7])
      box(a, 0xe1b990, s * 7.07, h / 2, z, 0.46, h, 0.46);
    for (const y of [3.54, h - 0.44])
      box(a, 0xe1b990, s * 7.06, y, 0, 0.38, 0.22, 18);
    for (let z = -7.6; z < 8; z += 1.6)
      box(a, white, s * 8, 3.2, z, 2.04, 0.53, 0.59);
    for (let y = 5; y < h - 1; y += 3.4)
      for (let z = -7; z <= 7; z += 3.5) {
        box(
          a,
          (j + Math.floor(y + z)) % 3 ? 0x273650 : 0xffc763,
          7.04 * s,
          y,
          z,
          0.16,
          2,
          1.75,
        );
        box(a, ink, s * 7.16, y, z, 0.1, 2, 0.085);
        box(a, ink, s * 7.16, y + 0.21, z, 0.1, 0.086, 1.74);
        box(a, 0xedd3a3, 7.13 * s, y - 1.1, z, 0.4, 0.17, 2);
      }
    box(a, ink, 0, h, 0, 14.7, 0.57, 18.3);
    box(a, [0xe93744, 0x05adab, 0xffb521][j % 3], 7.9 * s, 3.2, 0, 2, 0.5, 16);
    for (let z of [-5, 0, 5])
      box(a, 0x213753, 7.04 * s, 1.49, z, 0.15, 2.98, 4);
    for (const z of [-5, 0, 5]) {
      box(a, 0x73adc2, 7.13 * s, 1.75, z, 0.12, 1.94, 3.54);
      for (const dz of [-1.6, 0, 1.6])
        box(a, ink, 7.22 * s, 1.44, z + dz, 0.1, 2.75, 0.107);
      box(a, ink, 7.24 * s, 2.16, z, 0.12, 0.1, 3.5);
      box(a, 0xedd3a3, 7.24 * s, 0.54, z, 0.31, 0.19, 4.17);
    }
    if (night) {
      for (let y = 4; y < h - 1; y += 3.4) {
        box(a, ink, 8 * s, y, 0, 2, 0.13, 6);
        box(a, ink, 9 * s, y + 1, 0, 0.11, 0.15, 6);
        box(a, ink, 9 * s, y + 1.6, 0, 0.16, 0.2, 6.6).rotation.x = 0.57;
      }
      if (j % 3 === 0) {
        cyl(a, 0x754533, 0, h + 3, 0, 2.6, 5);
        cyl(a, ink, 0, h + 6, 0, 3, 2, "y", 0.12);
      }
    }
    if (label)
      sign(
        a,
        label,
        8.4 * s,
        4.15,
        0,
        12,
        2.1,
        ["#90203e", "#074465", "#702188"][j % 3],
        -s * 1.29,
      );
  }
  // Intersections have a continuous road surface and striped racing curbs.
  const n = Math.ceil(length / 2);
  const sharonSurface = id === 0 ? sharonRoad(world, route) : null;
  const surfaceAt = (d, cut) => {
    if (cut) return id === 0 ? "timber" : id === 1 ? "dirt" : "asphalt";
    if (onBridge(d)) return [0, 5].includes(id) ? "timber" : "concrete";
    if (sharonSurface) return sharonSurface(route.wrap(d));
    if (
      (id === 1 && route.wrap(d) < 730) ||
      (id === 2 && route.sector(d).street.name === "N Rock Island")
    )
      return "brick";
    return id === 7 || id === 8 || id === 9 ? "concrete" : "asphalt";
  };
  if (!sharonSurface) {
    const brickTone = new T.Color(0xb55c4e),
      roadTone = new T.Color(road);
    const strip = ribbon(route, 0, length, {
      colorAt: (d) => (surfaceAt(d) === "brick" ? brickTone : roadTone),
    });
    world.add(
      new T.Mesh(
        strip,
        new T.MeshLambertMaterial({
          map: surface(
            id === 7
              ? "tiles"
              : id === 8
                ? "runway"
                : id === 9
                  ? "stone"
                  : id === 10
                    ? "neon"
                    : "road",
          ),
          vertexColors: true,
          side: T.DoubleSide,
        }),
      ),
    );
  }
  for (let j = 0; j < n; j++) {
    const d = (length * j) / n;
    if (onBridge(d)) continue;
    const a = at(d);
    if (surfaceAt(d) === "brick") {
      for (const t of [-0.8, -0.3, 0.2, 0.7])
        box(a, 0x774035, 0, 0.001, t, 14, 0.003, 0.036);
      for (let x = -6; x < 7; x++)
        box(
          a,
          0x774035,
          x,
          0.002,
          x % 2 === 0 ? 0.45 : -0.55,
          0.04,
          0.003,
          0.5,
        );
    }
    const finish = sharonSurface?.(d);
    const edge =
      finish === "dirt"
        ? 0x854428
        : finish === "gravel" || finish === "blend"
          ? 0xd96624
          : curb;
    for (const s of [-1, 1])
      box(
        a,
        j % 2 ? white : edge,
        s * 7.21,
        j % 2 ? 0.013 : 0.008,
        0,
        0.64,
        0.044,
        j % 2 ? 2.02 : 3.31,
      );
    if (id === 8) {
      if (j % 44 === 10)
        for (const side of [-1, 1])
          for (const stripe of [3, 4, 5, 6])
            box(a, white, side * stripe, 0.011, 0, 0.52, 0.017, 6.2);
      for (const s of [-1, 1])
        box(a, 0xffc728, s * 0.19, 0.012, 0, 0.14, 0.018, 2.1);
      if (j % 10 === 0)
        for (const s of [-1, 1])
          luminous(box(a, 0x15f7ff, s * 7.86, 0.13, 0, 0.23, 0.18, 0.63));
    } else if (j % 4 === 2 && id !== 7 && id !== 0)
      box(a, id === 10 ? 0xffce48 : white, 0, 0.012, 0, 0.15, 0.018, 2.51);
    if (j % 3 === 2 && id === 10)
      for (const s of [-1, 1])
        luminous(
          box(
            a,
            s === 1 ? 0x00dfff : 0xfc24ce,
            s * 6.73,
            0.01,
            0,
            0.07,
            0.02,
            2.7,
          ),
        );
  }
  dressing = true;
  for (const [k, st] of streets.entries()) {
    const len = st.end - st.start;
    const offset = (t) => st.start + t;
    const crossing = st.cross.map(([d]) => d - 4);
    for (const d of crossing) {
      const a = at(offset(d));
      for (let lane = -40; lane <= 40; lane += 8)
        box(at(offset(d), lane), 0x646275, 0, -0.079, 0, 8.06, 0.111, 11);
      for (let j = -6; j <= 6; j++)
        box(a, white, j, 0.022, -6, 0.49, 0.018, 1.9);
    }
    if (id < 4)
      for (let d = 32; d < len - 25; d += 20)
        for (const s of [-1, 1]) {
          const idx = Math.floor(d / 20) + k + (s > 0 ? 3 : 0),
            dist = offset(d);
          if (id === 0 && sharonParcel(dist, s)) continue;
          if (
            cuts.some(
              (c) => dist > c.start - 33 && dist < c.end + 33 && s === c.side,
            )
          )
            continue;
          if (
            landmarks.some(
              (l) => Math.abs(dist - l.d) < 55 || route.length - dist < 55,
            )
          )
            continue;
          const park =
            night && s === 1 && ((k >= 1 && k <= 3) || (k === 4 && d < 224));
          if (!park && crossing.some((x) => Math.abs(d - x) < 12)) continue;
          const a = at(dist, s * 22);
          if ((city || (id === 1 && k === 0)) && !park)
            box(
              a,
              night ? 0x706481 : 0xc0a995,
              10.14 * s,
              -0.04,
              0,
              7.4,
              0.21,
              20,
            );
          if (park) {
            box(a, 0x488637, -s * 12, 0.1, 0, 40, 0.25, 21);
            for (let z = -8; z < 10; z += 4) {
              const gate = group(a, 10.6 * s, 0, z);
              gate.userData.breakable = "rail";
              box(gate, ink, 0, 1, 0, 0.15, 0.17, 4);
              for (const post of [-1, 1]) box(gate, ink, 0, 0.8, post, 0.1, 1.8, 0.1);
            }
            tree(a, 7, 0);
            tree(a, -4, 6);
            if (idx % 4 === 0)
              sign(a, "TOMPKINS SQ PARK", 11, 3.15, 0, 9, 2, "#116044", -0.85);
          } else if (city) {
            if (id === 2 && k === 6 && d > 39 && d < 116 && s === 1) continue;
            if (id === 2 && k === 0 && d < 65) continue;
            if (id === 2 && k === 5 && s === 1) {
              box(a, 0x625b57, 0, 2, 0, 14, 4, 20);
              for (const x of [-3, 3]) box(a, ink, x, 4.5, 0, 0.2, 1, 20);
            } else {
              const label = night
                ? k === 0
                  ? idx % 2
                    ? [
                        "VINYL",
                        "DELI",
                        "PIEROGI",
                        "RAMEN",
                        "KARAOKE",
                        "VINTAGE",
                        "PIZZA",
                        "BOBA",
                        "COMICS",
                        "SUSHI",
                        "RECORDS",
                      ][Math.floor(idx / 2) % 11]
                    : null
                  : idx % 7 === 0
                    ? "PIZZA"
                    : null
                : k === 2 && d > 145
                  ? "OLD TOWN SQUARE"
                  : null;
              block(
                a,
                s,
                idx,
                night ? 17 + (idx % 5) * 3 : 9 + (idx % 4) * 3,
                label,
              );
            }
          } else if (
            (id === 0 ? k >= 4 && k <= 7 : k === 0 && d < 550) ||
            (id === 1 && k === 1 && d > 395)
          ) {
            block(
              a,
              s,
              idx,
              6 + (idx % 2) * 3,
              id === 0 && s === 1 && d === 52 ? "SHARON" : null,
            );
          } else if (id === 1 && k === 1 && s === -1 && d < 325) {
            box(a, 0x874125, 6 * s, 2.1, 0, 1, 4.2, 20);
            for (let z = -9; z < 11; z++)
              box(a, 0xab6032, 6.6 * s, 2.3, z, 0.47, 4.6, 0.75);
            if (idx % 4 === 1) {
              box(a, 0x783723, 5 * s, 4, 0, 6, 8, 6);
              cyl(a, ink, 5 * s, 9, 0, 5, 2, "y", 0.12);
            }
          } else if (idx % 4 === 0) {
            box(a, id ? 0xe8cc95 : 0xb93627, 0, 3, 0, 11, 6, 14);
            for (const side of [-1, 1])
              box(a, ink, 0, 7, side * 3.87, 12, 0.5, 9.5).rotation.x =
                side * 0.51;
            box(a, white, 5.53 * s, 2.68, 0, 0.16, 5.4, 5.5);
            box(a, 0x974f30, 5.65 * s, 2.51, 0, 0.15, 5, 4.91);
          } else {
            tree(a, 0, 0);
            if (idx % 3 === 0) cyl(a, 0xffbe26, s * 5, 1, 6, 1.1, 2, "z");
            if (!city && idx % 5 === 0)
              box(
                a,
                id ? 0xa35337 : 0xeebd25,
                -s * 21,
                1,
                0,
                32,
                id ? 15 : 2,
                48,
              );
          }
          const pole = at(dist, s * 10);
          if (city || (id === 1 && k === 0)) {
            box(pole, ink, 0, 3, 0, 0.16, 6, 0.16);
            box(pole, 0xffec9b, 0, 6, 0, 0.75, 1, 0.75);
            box(pole, ink, 0, 6.55, 0, 0.92, 0.2, 0.92);
          } else {
            for (let z = -10; z < 10; z += 5) {
              const panel = group(pole, 0, 0, z + 2.5);
              panel.userData.breakable = "wood";
              for (const h of [0.52, 1.22])
                box(panel, 0xab7046, 0, h, 0, 0.21, 0.18, 5);
              box(panel, 0x83492e, 0, 0.81, -2.5, 0.22, 1.86, 0.22);
            }
          }
        }
    if (Math.abs(frame(st.end - 32).f.dot(frame(st.end + 32).side)) < 0.33)
      continue;
    const dir = st.next.sign === "RIGHT" ? 1 : -1;
    for (const distance of [55, 39, 26]) {
      const d = st.end - distance, a = at(d, dir * -9.5);
      // The stripes lie on the slope. The board stands upright.
      const paint = circuitDay ? at(d, dir * -9.5) : a;
      if (circuitDay) delete a.userData.slope;
      for (const s of [-1, 1])
        box(paint, 0xff6145, s * 5.6 - dir * 9.5, 0.019, 0, 2.52, 0.024, 0.7);
      if (pals.some(p => p.x * dir < 0 && d > p.d - 48 && d < p.d + 40)) continue;
      // A cliff this close would swallow the board. The desktop's verge is wider.
      const wide = frame(0).pos.distanceTo(frame(0, 8.24).pos) > 10 ? 15 : 11;
      if (circuitDay && frame(d, dir * -wide).pos.y - frame(d).pos.y >= 2) continue;
      // Stop the post under the board, clear of its lettering.
      const post = route.native ? 3 : 2.1;
      box(a, ink, 0, post / 2, 0, 0.14, post, 0.14);
      sign(
        a,
        distance === 55 ? (carnival || autumn ? "TURN" : "BRAKE") : dir > 0 ? ">>>" : "<<<",
        0,
        3,
        0,
        4.2,
        1.9,
        carnival ? "#6525b1" : autumn ? "#622762" : "#d22a2a",
      );
    }
  }
  // The fork has a separate racing surface, sharing tangents at both joins.
  for (const cut of cuts) {
    const n = Math.ceil(cut.path.getLength() / 2);
    if (!sharonSurface) {
      const path = ribbon(route, cut.start, cut.end, {
        left: -4.6,
        right: 4.6,
        cut,
        lift: 0.033,
      });
      world.add(
        new T.Mesh(
          path,
          new T.MeshLambertMaterial({
            color: id < 2 ? 0xb8844a : 0x374754,
            map: surface("road"),
            side: T.DoubleSide,
          }),
        ),
      );
    }
    for (let j = 0; j < n; j++) {
      const a = at(cut.start + ((j + 0.5) * cut.span) / n, 0, cut);
      for (const x of [-4.42, 4.42])
        box(a, j % 3 ? 0x0af5cd : white, x, 0.048, 0, 0.38, 0.032, 2.07);
      if (j % 6 === 1)
        for (const s of [-1, 1])
          box(a, 0x54ffdf, s * 0.81, 0.062, 0, 2, 0.024, 0.38).rotation.y =
            s * 0.53;
      // Keep both mouths clear. The middle of each bypass has its own scenery.
      const progress = (j + 0.5) / n;
      if (progress < 0.29 || progress > 0.71) continue;
      const bay = j % 4 === 0;
      for (const s of [-1, 1]) {
        switch (cut.name) {
          case "Hayloft":
            box(a, 0xb63025, s * 6, 4, 0, 0.45, 8, 2.2);
            box(a, ink, s * 3.3, 9.38, 0, 7.55, 0.35, 2.3).rotation.z =
              -s * 0.43;
            if (bay) {
              box(a, white, s * 5.7, 4, 0, 0.3, 8, 0.35);
              box(a, white, 0, 7.82, 0, 12, 0.28, 0.35);
              box(a, 0xffc248, s * 5.16, 0.86, 0, 1.25, 1.7, 3.2).userData.breakable = "hay";
            }
            break;
          case "Creek bed": {
            box(a, 0x28aec8, s * 10, -0.05, 0, 11, 0.06, 2.43);
            const panel = group(a, s * 4.79);
            panel.userData.breakable = "wood";
            box(panel, 0x884326, 0, 1, 0, 0.16, 0.19, 2.25);
            if (j % 2 === 0)
              box(panel, 0x622f18, 0, 0.59, 0, 0.23, 1.4, 0.23);
            break;
          }
          case "Mill run":
            if (j % 7 === 0) {
              cyl(a, 0xddd0ae, s * 11, 7, 0, 5, 14);
              cyl(a, 0x736362, s * 11, 15, 0, 5, 2, "y", 0.46);
            }
            break;
          case "Stockade pass":
            for (const z of [-0.66, 0, 0.66])
              cyl(a, 0x945431, s * 6, 2, z, 0.37, 4.1);
            box(a, 0x603421, s * 5.6, 2.76, 0, 0.22, 0.3, 2.19);
            break;
          case "Freight yard":
            if (bay) {
              box(a, s > 0 ? 0xcc4522 : 0x137e98, s * 7, 2, 0, 3.1, 4, 7.73);
              for (let k = -3; k <= 3; k++)
                box(a, ink, s * 5.46, 2, k, 0.13, 3.74, 0.12);
            }
            break;
          case "Viaduct":
            if (bay) box(a, 0x665962, s * 6, 3.4, 0, 1, 6.8, 1);
            box(a, 0x484456, s * 4, 7, 0, 8, 1, 2.35);
            box(a, 0xffdf75, s * 4, 6.45, 0, 0.21, 0.1, 2.2);
            break;
          case "Park path": {
            if (bay) tree(a, s * 8, 0);
            const panel = group(a, s * 5.5);
            panel.userData.breakable = "rail";
            box(panel, ink, 0, 0.96, 0, 0.12, 0.12, 2.1);
            if (j % 2 === 0) box(panel, ink, 0, 0.54, 0, 0.12, 1.12, 0.12);
            break;
          }
          case "Back alley":
            box(a, 0x592f47, s * 8, 9, 0, 4, 18, 2.32).userData.surface =
              "brick";
            if (bay) {
              box(
                a,
                s > 0 ? 0xff279d : 0x23ddff,
                s * 5.96,
                5.2,
                0,
                0.25,
                6,
                0.53,
              );
              for (let y = 9; y <= 15; y += 3)
                box(a, 0xffc66d, s * 5.94, y, 0, 0.22, 1.8, 2);
            }
        }
      }
    }
    const a = at(cut.start - 12, cut.side * 8.9);
    box(a, ink, 0, 2, 0, 0.19, 4, 0.19);
    sign(a, cut.side > 0 ? "CUT  >>>" : "<<<  CUT", 0, 4, 0, 6, 1.9, "#008272");
  }
  if (id === 0) {
    sharonLandmarks(at, sign, world);
    for (const j of [0, 4]) {
      const label = j
        ? import.meta.env?.VITE_SOUTH_SIGN || "SOUTH BARN"
        : import.meta.env?.VITE_HOME_SIGN || "TRAFFAS";
      const yard = at(landmarks[j].d, 16);
      box(yard, 0xb32d25, 0, 3.9, 0, 11, 7.8, 16);
      for (const side of [-1, 1]) {
        box(yard, ink, side * 3, 9, 0, 7.3, 0.48, 17).rotation.z = -side * 0.48;
        box(yard, white, 0, 3.4, -8.17, 0.27, 8, 0.2).rotation.z = side * 0.73;
      }
      sign(yard, label, 0, 7.8, -8.3, 11, 2.2, "#952022");
      // Road-facing sliding doors, clerestory and ribbed metal grain bins.
      for (const s of [-1, 1]) {
        box(yard, 0x92271a, 5.54, 2.85, s * 1.81, 0.13, 5.7, 3.58);
        box(yard, white, 5.63, 2.85, s * 3.62, 0.15, 5.7, 0.21);
        box(yard, white, 5.67, 2.85, 0, 0.15, 6.74, 0.21).rotation.x = s * 0.91;
        for (const z of [4.7, 6.6]) {
          box(yard, white, 5.58, 3.91, s * z, 0.17, 1.93, 1.48);
          box(yard, 0x31546a, 5.71, 3.91, s * z, 0.14, 1.69, 1.2);
        }
      }
      box(yard, white, 5.61, 5.8, 0, 0.2, 0.26, 15.9);
      sign(yard, label, 5.66, 6.85, 0, 10, 1.71, "#70201d", -1.57);
      const field = at(landmarks[j].d + 15, -28);
      field.rotation.y += Math.PI;
      for (let x = -23; x <= 11; x += 1.8)
        box(field, x % 3 < 1 ? 0xf1ac22 : 0xfcd435, x, 0.69, 0, 1.61, 1.42, 51);
      for (let z = -24; z <= 24; z += 4) {
        box(field, white, 16.4, 0.93, z, 0.21, 2, 0.22);
        for (const h of [0.66, 1.44])
          box(field, white, 16.4, h, z, 0.19, 0.19, 4.12);
      }
      for (const z of [-12, 0, 5, 16])
        cyl(field, 0xf2b838, 13.6, 1.21, z, 1.25, 2.84, "z");
      const mill = at(landmarks[j].d + 32, -22);
      for (const s of [-1, 1]) {
        box(mill, ink, s * 0.94, 6.5, 0, 0.19, 13, 0.23).rotation.z = s * 0.118;
        for (let y = 1; y < 12; y += 2)
          box(mill, ink, 0, y, 0, 3.54 - y * 0.24, 0.14, 0.15);
      }
      for (let k = 0; k < 14; k++) {
        const spoke = group(mill, 0, 13, -0.33);
        spoke.rotation.z = (k * Math.PI) / 7;
        box(spoke, ink, 0, 1.86, 0, 0.09, 3.7, 0.16);
        box(
          spoke,
          k % 2 ? white : 0xd92f18,
          0,
          3.2,
          0,
          1.02,
          2.19,
          0.16,
        ).rotation.y = 0.46;
      }
      cyl(mill, ink, 0, 13, -0.41, 0.52, 0.36, "z");
      for (let z = 12; z <= 21; z += 9) {
        cyl(yard, 0xa2b7c4, 0, 6, z, 4, 12);
        for (let h = 1; h <= 12; h += 2)
          cyl(yard, 0x678590, 0, h, z, 4.08, 0.14);
        cyl(yard, white, 0, 13.4, z, 4.3, 3, "y", 0.1);
      }
    }
    const school = at(landmarks[2].d, -21);
    box(school, 0xa04733, 0, 5, 0, 17, 10, 31);
    box(school, white, 0, 10, 0, 18, 0.59, 32);
    for (let z = -12; z <= 12; z += 3)
      for (let h of [3, 7]) box(school, 0x294b6a, -8.6, h, z, 0.2, 2, 1.9);
    sign(school, "SHARON HIGH", 0, 8, -15.6, 15, 3, "#153582");
    sign(school, "SHARON HIGH", -8.75, 9, 0, 16, 2, "#153582", 1.57);
    const church = at(landmarks[3].d, -18);
    box(church, 0xeec98d, 0, 4, 0, 11, 8, 23);
    for (const s of [-1, 1])
      box(church, ink, s * 3, 9.7, 0, 7.6, 0.54, 24).rotation.z = -s * 0.6;
    for (let z = -7; z <= 8; z += 4)
      box(church, 0x416ba0, -5.56, 4, z, 0.2, 5, 1.65);
    box(church, white, 0, 7, -10, 5, 14, 5);
    cyl(church, 0x37465a, 0, 18, -10, 4, 9, "y", 0.09).userData.shape = "spire";
    box(church, ink, 0, 23, -10, 0.29, 3.6, 0.3);
    box(church, ink, 0, 23.5, -10, 2.1, 0.31, 0.31);
    sign(church, "ST. BONIFACE", 0, 7, -12.65, 11, 2.2, "#244d6b");
    const lift = at(landmarks[1].d, 18);
    for (let z = -9; z <= 9; z += 6) cyl(lift, 0xeadcc3, 0, 12, z, 3, 24);
    box(lift, white, 0, 24, 0, 5, 3, 25);
    box(lift, 0xbdb8b3, 0, 16, -9, 7, 32, 7);
    sign(lift, "FARMERS CO-OP", 1, 22, -12.7, 13, 3.3, "#993b29");
    const tower = at(landmarks[1].d, -31);
    for (const x of [-2, 2])
      for (const z of [-2, 2]) cyl(tower, white, x, 10, z, 0.29, 20);
    ball(tower, white, 0, 21, 0, 5, 4, 5);
    sign(tower, "SHARON", 0, 21, -5, 8, 2);
  } else if (id === 1) {
    const fort = at(streets[1].start + 208, -13);
    sign(fort, "STOCKADE MUSEUM", 0, 5, 0, 13, 2.5, "#64301d", 1.06);
    const cottage = at(streets[1].start + 281, -11);
    box(cottage, white, 0, 2, 0, 5, 4, 10);
    box(cottage, ink, 0, 4, 0, 6, 0.6, 11);
    sign(cottage, "CARRY NATION HOME", 0, 4.6, -5, 8, 1.6, "#245267");
    sign(at(180, 12), "MEDICINE LODGE", 0, 4, 0, 10, 2, "#9a3924", -0.78);
  } else if (id === 2) {
    const terminal = at(streets[6].start + 81, 25);
    box(terminal, 0xe9cea1, 0, 7, 0, 14, 14, 61);
    for (let z = -24; z <= 24; z += 8) {
      box(terminal, 0x304958, 7.11, 5, z, 0.26, 9, 5);
      cyl(terminal, white, 8, 6, z + 3, 0.6, 12);
    }
    box(terminal, white, 7, 13, 0, 5, 1.4, 62);
    sign(terminal, "UNION STATION", 9.6, 12, 0, 23, 3, "#543721", -1.57);
    const museum = at(-11, -22);
    block(museum, -1, 3, 13, "WORLD TREASURES");
    for (let j = 0; j < 4; j++) {
      const stall = at(-17 + j * 6, 14);
      box(stall, white, 0, 1, 0, 4, 2, 5);
      box(stall, j % 2 ? white : 0xf74132, 0, 3, 0, 5, 0.65, 6);
    }
    sign(
      at(streets[2].end - 44, 11),
      "OLD TOWN SQUARE",
      0,
      6,
      0,
      12,
      2.5,
      "#81203c",
      -0.92,
    );
  } else if (id === 3) {
    for (const k of [0, 2, 4, 7]) {
      const stop = at(streets[k].start + 52, -11);
      box(stop, ink, 0, 1, 0, 2, 2, 7);
      ball(stop, 0x2bf571, 0, 2.35, -3, 0.4);
      sign(stop, "SUBWAY", 0, 3.2, 0, 8, 2, "#171725", 0.63);
    }
  }
  if (!city)
    for (let j = 0; j < 32; j++) {
      const cloud = at((j * length) / 32, -69);
      for (let n = -1; n <= 1; n++)
        ball(cloud, white, 9 * n, 23 + 5 * (j % 5), 0, 11, n === 0 ? 7 : 4, 7);
    }
  const gate = at(0);
  for (const s of [-1, 1]) {
    const accent = id === 10 ? 0xff1fa5 : id === 7 ? 0x70ffe0 : 0xffbb11;
    box(gate, ink, s * 8.7, 4, 0, 1.3, 8.2, 1.2);
    luminous(box(gate, accent, s * 8.7, 4, -0.63, 0.52, 7, 0.13));
    for (let i = 1; i <= 3; i++)
      box(gate, ink, s * 8.7, i * 0.91, -0.74, 1.4, 0.28, 0.12).rotation.z =
        -s * 0.47;
    for (let i = 0; i < 4; i++)
      luminous(
        ball(
          gate,
          i === 3 ? 0x25ed9b : 0xff4035,
          s * 8.7,
          4.6 + i * 0.82,
          -0.9,
          0.34,
        ),
      );
  }
  box(gate, ink, 0, 7.3, 0.36, 18.7, 2.55, 1);
  for (let i = 0; i < 2; i++)
    luminous(box(gate, 0xffcc23, 0, 6 + i * 2.6, -0.12, 18.6, 0.12, 0.18));
  for (const s of [-1, 1]) box(gate, ink, 8 * s, 3.54, 0, 0.53, 7.4, 0.58);
  for (let j = -8; j < 8; j++)
    for (let r = 0; r < 2; r++) {
      const c = (j + r) % 2 ? ink : white;
      box(gate, c, j + 0.5, 6.8 + r, 0, 1, 1, 0.36);
      box(gate, c, j + 0.5, 0.042, r, 1, 0.04, 1);
    }
  sign(
    gate,
    id === 0 ? "TRAFFAS FARM" : localVenues[id].toUpperCase(),
    0,
    7.3,
    -0.25,
    id === 11 || carnival || autumn || circuitDay ? 14 : 11.5,
    2.3,
    carnival ? "#6826ad" : autumn ? "#763087" : id === 7 ? "#3c1455" : id === 10 ? "#9b0f68" : "#173278",
  );
  if (id < 4) dress(route, id, at, sign, id === 0 ? sharonParcel : undefined);
  else landscapeTrack({ route: { ...route, stations }, id, at, world, sign, block, tree });

  dressing = false;
  if (bridge) riverCrossing({ id, route, at, world, sign, bridge }, river);
  if ([2, 6, 7, 8].includes(id)) airWorks({ id, route, at, sign });

  if (!route.native && !carnival && !autumn)
    dressStreets({ route, id, at, world, stations, onBridge,
      reserved: id === 0 ? sharonParcel : undefined });

  parent = furniture;
  for (const { d, x, type, size } of pads) {
    if (type === "crate") continue;
    const rail = type === "rail", a = at(d, x);
    box(
      a,
      rail ? 0x14cddd : 0xff7711,
      0,
      0.49,
      3,
      rail ? 2.4 : 5,
      0.16,
      6.08,
    ).rotation.x = -0.157;
    for (let k = 0; k < 3; k++)
      for (const s of [-1, 1]) {
        const chev = group(a, 0, 0.32 + k * 0.256, 1 + k * 1.6);
        chev.rotation.x = -0.157;
        box(chev, white, s * 0.43, 0, 0, 1.08, 0.062, 0.211).rotation.y =
          s * 0.49;
      }
    if (rail)
      for (let t = 6; t < size; t += 2) {
        const railPost = at(d + t, x);
        box(railPost, 0x12ebfc, 0, 0.96, 0, 1.15, 0.26, 2.2);
        if (t % 6 === 0) box(railPost, ink, 0, 0.51, 0, 0.34, 1, 0.35);
      }
  }
  alignAnchors(furniture);
  alignAnchors(world);
  if (plan) clearStands(world, { ...route, stations });
  // Measure the scenery while it is still in single pieces.
  const airfield = flying ? placeAircraft(world, route, id, stations, pals) : null;
  batch(furniture, surface);
  batch(world, surface);
  world.add(furniture);
  // Open water, for anyone on foot. Karts keep to the deck.
  const wet = river && ((x, z) => {
    const ground = route.height(x, z);
    return river.bed(x, z, ground) < ground - 1.2;
  });
  return { ...route, frame, pads, stations, world, furniture, surfaceAt, bridge, airfield, wet };
}
