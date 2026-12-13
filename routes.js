import { elevation } from "./elevation.js";
import * as T from "three";
import { cupRoutes } from "./cup-routes.js";
import roads from "./roads.json" with { type: "json" };
const V = T.Vector3;
// Map-inspired control points in metres, with fictional field loops.
const farm = [
  [-584, 1218],
  [-747, 1060],
  [-374, 787],
  [-367, 388],
  [-65, 275],
  [-229, 65],
  [-304, -141],
  [25, -315],
  [166, -214],
  [139, 309],
  [-66, 692],
  [40, 1032],
  [-29, 1223],
  [-340, 1301],
];
export const stops = [
  "Traffas Farm",
  "Grain Elevator",
  "Sharon High",
  "St. Boniface",
  "South Barn",
  "Traffas Farm",
];
// Fraction down each map block, lateral offset. Leave stretches clear for
// acceleration and alternate long sweepers with quick direction changes.
const lines = [
  {
    0: [[0.45, -5]],
    1: [
      [0.39, -44],
      [0.74, 32],
    ],
    2: [[0.53, 44]],
    4: [[0.46, 48]],
    8: [
      [0.38, -36],
      [0.72, 39],
    ],
    10: [[0.47, -70]],
    12: [[0.48, -40]],
  },
  {
    0: [
      [0.31, 0],
      [0.53, -66],
      [0.74, 38],
    ],
    1: [
      [0.36, 0],
      [0.63, 78],
      [0.86, -27],
    ],
    2: [
      [0.26, -71],
      [0.49, 29],
      [0.78, -45],
    ],
    3: [[0.44, 58]],
    5: [[0.43, -41]],
  },
  {
    1: [[0.53, 13]],
    2: [[0.48, 8]],
    3: [
      [0.39, 20],
      [0.74, -33],
    ],
    5: [
      [0.27, 0],
      [0.48, -59],
      [0.66, 32],
      [0.83, -27],
    ],
    7: [[0.47, 29]],
  },
  {
    0: [
      [0.42, 37],
      [0.74, -14],
    ],
    2: [[0.53, -46]],
    3: [[0.45, -32]],
    4: [
      [0.32, 51],
      [0.71, -34],
    ],
    5: [[0.55, 32]],
    6: [[0.44, -36]],
  },
];
const splits = [
  [
    [1, "Hayloft"],
    [10, "Creek bed"],
  ],
  [
    [1, "Mill run"],
    [3, "Stockade pass"],
  ],
  [
    [2, "Freight yard"],
    [5, "Viaduct"],
  ],
  [
    [3, "Park path"],
    [6, "Back alley"],
  ],
];
export function courseCurve(id) {
  const spec = cupRoutes[id];
  const streets = spec
    ? spec.sectors.map(([x, z, name, water]) => ({
        p: new V(x, 0, z),
        water,
        name,
        cross: [],
      }))
    : (id ? roads[id] : farm.map((p) => ({ points: [p], cross: [] }))).map(
        ({ points, cross, name }) => ({
          p: new V(points[0][0], 0, points[0][1]),
          cross,
          name,
        }),
      );
  const controls = [];
  for (const [j, st] of streets.entries()) {
    st.next = streets[(j + 1) % streets.length];
    const span = st.next.p.clone().sub(st.p),
      side = new V(-span.z, 0, span.x).normalize();
    if (spec) {
      // Three control points round each junction, maintaining stable curvature
      // independent of the length of the next straight.
      const prev = streets[(j + streets.length - 1) % streets.length].p;
      const approach = prev.clone().sub(st.p);
      const inset = Math.min(76, 0.3 * span.length(), 0.3 * approach.length());
      const a = approach.normalize().multiplyScalar(inset),
        b = span.clone().normalize().multiplyScalar(inset);
      controls.push(st.p.clone().add(a));
      st.index = controls.length;
      controls.push(
        st.p.clone().addScaledVector(a, 0.24).addScaledVector(b, 0.24),
      );
      controls.push(st.p.clone().add(b));
    } else {
      st.index = controls.length;
      controls.push(st.p);
    }
    for (const [t, x] of (spec?.shape ?? lines[id] ?? {})[j] || [])
      controls.push(
        st.p.clone().addScaledVector(span, t).addScaledVector(side, x),
      );
  }
  // Sample each spline span at equal parameter intervals to locate sector boundaries.
  const samples = 64,
    curve = new T.CatmullRomCurve3(controls, true);
  curve.arcLengthDivisions = controls.length * samples;
  const arc = curve.getLengths(),
    length = arc.at(-1),
    start = spec ? 110 : id ? 45 : 0;
  const wrap = (d) => ((d % length) + length) % length;
  const point = (d) => curve.getPointAt(wrap(d + start) / length);
  for (const st of streets) st.start = arc[st.index * samples] - start;
  for (const [index, st] of streets.entries()) {
    st.end = st.next.start + (st.next === streets[0] ? length : 0);
    if (spec?.crossings?.[index]) {
      st.cross = spec.crossings[index].map(([t, name]) => [
        t * (st.end - st.start),
        name,
      ]);
    }
    const a = point(st.start - 30),
      b = point(st.start),
      c = point(st.start + 30);
    const u = b.clone().sub(a).normalize(),
      v = c.sub(b).normalize();
    st.sign = u.cross(v).y < 0 ? "RIGHT" : "LEFT";
  }
  const bounds = new T.Box3().setFromPoints(curve.getPoints(500)),
    center = bounds.getCenter(new V()),
    size = bounds.getSize(new V()),
    scale = 252 / Math.max(size.x, size.z);
  const map = (p) => [(p.x - center.x) * scale, (p.z - center.z) * scale];
  function sector(distance) {
    const d = wrap(distance + start) - start;
    const street = streets.find((r) => r.end > d) || streets.at(-1);
    return { street, left: street.end - d };
  }
  const height = elevation(id, point, bounds);
  function frame(d, x = 0, cut = null) {
    const sample = cut
      ? (t) =>
          cut.path.getPointAt(
            T.MathUtils.clamp((wrap(t) - cut.start) / cut.span, 0, 1),
          )
      : point;
    const pos = sample(d),
      f = sample(d + 0.9)
        .sub(sample(d - 0.9))
        .normalize(),
      side = new V(-f.z, 0, f.x);
    const result = {
      pos: pos.addScaledVector(side, x),
      grade: 0,
      cross: 0,
      f,
      side,
      yaw: Math.atan2(f.x, f.z),
    };
    pos.y = height(pos.x, pos.z, result);
    return result;
  }
  const cuts = (spec?.cuts ?? splits[id]).map(([k, name]) => {
    const st = streets[k],
      mid = st.start;
    const start = mid - Math.min(126, (mid - streets[k - 1].start) * 0.62),
      end = mid + Math.min(119, (st.end - mid) * 0.62);
    const side =
      Math.sign(frame(start).side.dot(point(end).sub(point(start)))) || 1;
    const lane = side * 4.4;
    const a = frame(start, lane),
      b = frame(end, lane);
    // Keep the shortcut spline and lap distances in the horizontal map plane.
    a.pos.y = b.pos.y = 0;
    const handle = Math.min(36, a.pos.distanceTo(b.pos) * 0.28);
    const path = new T.CubicBezierCurve3(
      a.pos,
      a.pos.clone().addScaledVector(a.f, handle),
      b.pos.clone().addScaledVector(b.f, -handle),
      b.pos,
    );
    return {
      name,
      start,
      end,
      side,
      lane,
      path,
      span: end - start,
      ratio: (end - start) / path.getLength(),
    };
  });
  const landmarks = spec
    ? spec.marks.map(([k, t, name, side]) => ({
        name,
        side,
        d: wrap(streets[k].start + t * (streets[k].end - streets[k].start)),
      }))
    : id
      ? []
      : [0, 4, 6, 7, 12].map((k, j) => ({
          d: streets[k].start,
          name: stops[j],
        }));
  // Signed start distances select the right (+) or left (-) shoulder.
  const walls = spec
    ? placeWalls(length, frame, cuts, landmarks)
    : [
        [-90, 620, -1160, 1540, -2060, 2820, 3200, -4220],
        [-80, 460, -840, 1260, -1640, -2020, 2480, -2860],
        [140, -580, 1140, -1520, 2040],
        [-80, -580, 1220, -1600, 1980],
      ][id].map((d) => ({
        side: Math.sign(d),
        start: Math.abs(d),
        end: Math.abs(d) + 150,
      }));
  return {
    length,
    point,
    height,
    streets,
    map,
    sector,
    frame,
    cuts,
    landmarks,
    wrap,
    walls,
  };
}

// d is main-line progress for lap counting. Scale progress only for the
// distance actually spent inside a cut, keeping physical speed unchanged.
export function advance(route, r, meters, allowCut = true) {
  const local = route.wrap(r.d);
  if (r.cut) {
    const remaining = (r.cut.end - local) / r.cut.ratio;
    if (meters < remaining) {
      r.d += meters * r.cut.ratio;
      return;
    }
    r.d += r.cut.end - local + meters - remaining;
    r.x += r.cut.lane;
    r.cut = null;
  } else {
    const cut =
      allowCut &&
      route.cuts.find(
        (c) =>
          local < c.start && local + meters >= c.start && r.x * c.side >= 2.5,
      );
    r.d += meters;
    if (cut) {
      r.d += (local + meters - cut.start) * (cut.ratio - 1);
      r.x -= cut.lane;
      r.cut = cut;
    }
  }
}

// A rider should see a wall far enough ahead to line up a hop, with clear
// space to jump off before a branch. Avoid blocking sightlines to landmarks.
function placeWalls(length, frame, cuts, landmarks) {
  const walls = [];
  for (let i = 0; i < length / 460; i++) {
    const slot = 80 + i * 460;
    for (
      let start = slot;
      start < slot + 330 && start + 150 < length - 45;
      start += 10
    ) {
      if (cuts.some((c) => start < c.end + 14 && start + 150 > c.start - 90))
        continue;
      if (landmarks.some((l) => start < l.d + 30 && start + 150 > l.d - 30))
        continue;
      if (start - (walls.at(-1)?.end ?? -200) < 175) continue;
      const f = frame(start).f;
      if ([45, 95, 150].some((n) => f.dot(frame(start + n).f) < 0.58)) continue;
      walls.push({ side: walls.length % 2 ? 1 : -1, start, end: start + 150 });
      break;
    }
  }
  return walls;
}
