import * as T from "three";
import { surface } from "./detail.js";
import { box, group } from "./scenery-parts.js";
import { trackKit } from "./gp-kit.js";
import { monaco, spa, shanghai, suzuka, interlagos } from "./grand-prix-routes.js";
import { monacoWorld } from "./gp-monaco.js";
import { spaWorld } from "./gp-spa.js";
import { shanghaiWorld } from "./gp-shanghai.js";
import { suzukaWorld } from "./gp-suzuka.js";
import { interlagosWorld } from "./gp-interlagos.js";

const worlds = {
  [monaco]: monacoWorld, [spa]: spaWorld, [shanghai]: shanghaiWorld, [suzuka]: suzukaWorld, [interlagos]: interlagosWorld,
};

// Shirts, flags and grandstand trim. Each world can still pass its own paint.
const colors = {
  [monaco]: [0xe2293b, 0xfffaf0, 0x3a8fd0, 0xffc247],
  [spa]: [0xffcf2e, 0xe5303c, 0x2b303c, 0xfffaf0],
  [shanghai]: [0xd8261f, 0xffc52e, 0xfffaf0, 0x35a7ff],
  [suzuka]: [0xe5303c, 0xfffaf0, 0x2f6fd0, 0xff9ec2],
  [interlagos]: [0x22a052, 0xffd42e, 0x2864c8, 0xfffaf0],
};

export function grandPrixWorld({ world, route, id, at, sign, clear }) {
  for (const water of route.waters()) waterSheet(world, water);
  if (route.deck) overpass(world, route);
  const kit = trackKit({ world, route, at, sign, clear, colors: colors[id] });
  worlds[id]({ world, route, at, sign, clear, kit });
  kit.finish();
}

// The ground falls away beneath each level sheet, so its shore is the land's.
function waterSheet(world, { x, z, w, h, level, lake }) {
  const nx = Math.ceil(w / 64), nz = Math.ceil(h / 64);
  const sheet = lake ? new T.CircleGeometry(w, 40) : new T.PlaneGeometry(2 * w, 2 * h, nx, nz);
  sheet.rotateX(-Math.PI / 2);
  const { position, uv } = sheet.attributes;
  for (let i = 0; i < position.count; i++) uv.setXY(i, position.getX(i) / 23, position.getZ(i) / 31);
  const mesh = new T.Mesh(sheet, new T.MeshBasicMaterial({
    color: lake ? 0x5fb2c4 : 0x2f9fd0, map: surface("water"), side: T.DoubleSide,
  }));
  mesh.position.set(x, level, z);
  world.add(mesh);
}

// Concrete spans over the lower road. Supports stand clear of its shoulders
// and the parapets stop well short of blocking the view from the deck.
function overpass(world, route) {
  const { deck, frame, point, height } = route, edge = 15.1, depth = 1.15;
  const concrete = new T.MeshLambertMaterial({ map: surface("stone"), color: 0xc9cbd0, side: T.DoubleSide });
  const xyz = [], uv = [], index = [];
  const start = deck.center - deck.half - 12, rows = Math.ceil((2 * deck.half + 24) / 3);
  for (let i = 0; i <= rows; i++) {
    const { pos, side } = frame(start + i * 3);
    const y = pos.y - .07;
    for (const [x, drop] of [[-edge, 0], [edge, 0], [edge, depth], [-edge, depth], [-edge, 0]]) {
      xyz.push(pos.x + side.x * x, y - drop, pos.z + side.z * x);
      uv.push(x / 9, i * .36 + drop / 9);
    }
    if (i) for (let j = 0; j < 4; j++) {
      const b = i * 5 + j, a = b - 5;
      index.push(a, b, a + 1, a + 1, b, b + 1);
    }
  }
  const slab = new T.BufferGeometry();
  slab.setAttribute("position", new T.Float32BufferAttribute(xyz, 3));
  slab.setAttribute("uv", new T.Float32BufferAttribute(uv, 2));
  slab.setIndex(index);
  slab.computeVertexNormals();
  world.add(new T.Mesh(slab, concrete));
  // Pillars follow the lower road, so nothing narrows the racing line.
  const lower = deck.under;
  for (const s of [-1, 1]) for (const along of [-10.5, 0, 10.5]) {
    const base = frame(lower + along, 0), x = s * 16.4;
    const p = base.pos.clone().addScaledVector(base.side, x);
    const top = frame(deck.center).pos.y - depth, foot = height(p.x, p.z) - .6;
    if (top - foot < 1) continue;
    const a = group(world, p.x, 0, p.z);
    a.rotation.y = base.yaw;
    box(a, 0xb7bac1, 0, (top + foot) / 2, 0, 1.5, top - foot, 1.5);
    box(a, 0xd9dbe0, 0, top - .45, 0, 2.3, .9, 2.3);
  }
  const p = point(deck.center);
  if (height(p.x, p.z) > frame(deck.center).pos.y - 7) throw Error("Low bridge");
}
