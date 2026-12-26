import * as T from "three";

// Only tile the corridor visible from the circuit. Each tile can be culled
// independently, and neighbours sample exactly the same edge vertices.
export function terrainTiles(route, tile) {
  const size = 128, visited = new Set();
  for (let d = 0; d < route.length; d += 48) {
    const p = route.point(d);
    const ix = Math.floor(p.x / size),
      iz = Math.floor(p.z / size);
    for (let x = ix - 2; x <= ix + 2; x++)
      for (let z = iz - 2; z <= iz + 2; z++) {
        const key = x + "/" + z;
        if (visited.has(key)) continue;
        visited.add(key);
        tile(x, z, size);
      }
  }
}

// Broad drifts of dry and lush turf, so open ground never reads as one flat
// sheet. World coordinates keep neighbouring tiles seamless.
function drift(x, z) {
  const wave = Math.sin(x * .043 + 1.7 * Math.sin(z * .021)) + Math.sin(z * .057 + 1.9 * Math.sin(x * .017)) +
    .7 * Math.sin(x * .13 + z * .09) + .5 * Math.sin(z * .21 - x * .17);
  return .5 + wave / 6.4;
}

export function makeTerrain(world, route, material, river, turf) {
  const grid = 32;
  terrainTiles(route, (tx, tz, size) => {
    const plane = new T.PlaneGeometry(size, size, grid, grid);
    plane.rotateX(-Math.PI / 2);
    const { position: p, uv } = plane.attributes;
    const cx = (tx + 0.5) * size,
      cz = (tz + 0.5) * size;
    for (let i = 0; i < p.count; i++) {
      const x = cx + p.getX(i),
        z = cz + p.getZ(i);
      const ground = route.height(x, z) - 0.16;
      p.setY(i, river ? river.bed(x, z, ground) : ground);
      uv.setXY(i, x / 5600, -z / 5600);
    }
    if (turf) {
      const rgb = new Float32Array(p.count * 3), [dry, lush] = turf;
      for (let i = 0; i < p.count; i++) {
        const k = drift(cx + p.getX(i), cz + p.getZ(i));
        for (let j = 0; j < 3; j++) rgb[3 * i + j] = dry[j] + (lush[j] - dry[j]) * k;
      }
      plane.setAttribute("color", new T.BufferAttribute(rgb, 3));
    }
    plane.computeVertexNormals();
    const ground = new T.Mesh(plane, material);
    ground.position.set(cx, 0, cz);
    world.add(ground);
  });
}

// A continuous road or river ribbon. Sample across as well as along the
// racing line, so off-camber curves, both shortcut joins and markings agree.
export function ribbon(
  route,
  start,
  end,
  {
    left = -7.59,
    right = 7.59,
    cut = null,
    lift = -0.001,
    reverse = false,
    colorAt,
    repeats,
    water = false,
  } = {},
) {
  const span = (end - start) / (cut?.ratio || 1);
  const rows = Math.ceil(span / (water ? 3 : 2));
  const columns = Math.ceil(Math.abs(right - left) / (water ? 5 : 2));
  const vertices = [],
    uv = [],
    colors = [],
    indices = [];
  for (let j = 0; j <= rows; j++) {
    const t = j / rows,
      d = start + t * (end - start);
    const { pos, side } = route.frame(d, 0, cut);
    const tint = colorAt?.(d);
    for (let i = 0; i <= columns; i++) {
      const u = i / columns;
      const offset = T.MathUtils.lerp(left, right, u);
      const x = pos.x + side.x * offset,
        z = pos.z + side.z * offset;
      vertices.push(x, (route.onDeck?.(d) && !cut ? route.roadHeight(d, x, z) : route.height(x, z)) + lift, z);
      if (water) uv.push(x / 23, z / 31);
      else uv.push(u, (reverse ? 1 - t : t) * (repeats ?? span / 15));
      if (tint) colors.push(tint.r, tint.g, tint.b);
      if (i && j) {
        const b = j * (columns + 1) + i,
          a = b - columns - 1;
        if (right > left) indices.push(a - 1, a, b - 1, b - 1, a, b);
        else indices.push(a - 1, b - 1, a, b - 1, b, a);
      }
    }
  }
  const geo = new T.BufferGeometry();
  if (water) geo.userData.rowSize = columns + 1;
  geo.setIndex(indices);
  geo.setAttribute("position", new T.Float32BufferAttribute(vertices, 3));
  geo.setAttribute("uv", new T.Float32BufferAttribute(uv, 2));
  if (colorAt)
    geo.setAttribute("color", new T.Float32BufferAttribute(colors, 3));
  geo.computeVertexNormals();
  return geo;
}

// Local +Z is forward, local -X is the rider's right. Shearing the base
// plane leaves vertical supports vertical even on a steep roadside.
export function fitRoadside(group, ground) {
  const { f, side, grade, cross } = ground;
  group.position.copy(ground.pos);
  group.rotation.y = ground.yaw;
  group.userData.slope = [
    grade * f.x + cross * side.x,
    grade * f.z + cross * side.z,
  ];
  return group;
}

export function alignAnchors(parent) {
  for (const anchor of parent.children) {
    if (!anchor.userData.slope) continue;
    // Apply after local scenery rotations and before batching the instances.
    const [dx, dz] = anchor.userData.slope;
    anchor.updateMatrix();
    const m = anchor.matrix.elements;
    for (let i = 0; i < 12; i += 4) m[i + 1] += dx * m[i] + dz * m[i + 2];
    anchor.matrixAutoUpdate = false;
  }
}
