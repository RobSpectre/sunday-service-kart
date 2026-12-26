// Rebuild with "node tools/unity-solids.mjs" without touching the art packs.
// Use the actual SSK1 instance transforms, including the widened verge,
// terrain shear, rotated storefronts, and Three -> Unity reflection.
import { existsSync, readFileSync, writeFileSync } from "node:fs";
import { createHash } from "node:crypto";
import { gunzipSync } from "node:zlib";
import { pathToFileURL } from "node:url";
import assert from "node:assert/strict";
import { localDesktopCircuits } from "../catalog.js";

const assets = new URL("../UnityClient/Assets/StreamingAssets/KartArt/", import.meta.url);
const file = (name) => new URL(name, assets);

function* instances(archive, out, joints, bluffs) {
  const raw = gunzipSync(archive);
  let at = 0;
  const u32 = () => raw.readUInt32LE((at += 4) - 4);
  assert.equal(u32(), 0x314b5353, "Expected SSK1 art");
  // A destructible part owns one labelled joint and one oriented hull.
  // Store the render joint alongside its hull so a broken railcar never
  // needs a floating point lookup, even where neighbouring cars touch.
  for (let id = 0, n = u32(); id < n; id++) {
    const length = u32();
    const [, type, angle, width, height, depth] = raw.toString("utf8", at, at + length).split(" ");
    at += length;
    const train = type === "boxcar" || type === "wagon";
    if (train || type === "stall" || type === "shop") {
      const x = raw.readFloatLE(at), y = raw.readFloatLE(at + 4), z = raw.readFloatLE(at + 8);
      const tag = train ? 2 : type === "shop" ? 1 : 3;
      // Match the chassis, leaving the thin rails and projecting trim out.
      const w = type === "boxcar" ? 2.16 : type === "stall" ? 1.3 : width / 1000;
      const d = type === "stall" ? 2.3 : depth / 1000;
      const box = [x, z, w, d, angle / 1000, y - height / 1000 - .2, y + height / 1000, tag];
      out.push(box);
      joints.set(box, id);
    }
    at += 12;
  }
  // Material labels, flags and seven floats.
  for (let n = u32(); n--; ) {
    const length = u32();
    at += length + 32;
  }
  const shape = [];
  for (let n = u32(); n--; ) {
    const vertices = u32(),
      indices = u32();
    // Gyp Hills' eroded mesas use custom lofts. Keep each prototype
    // once and pair it with the transforms below, just like the art.
    const sides = vertices === 48 * 23 ? 48 : vertices === 16 * 12 ? 16 : 0;
    if (sides && indices === (vertices - sides) * 6) {
      const mesh = { sides, xyz: [], matrices: [] };
      for (let i = 0; i < vertices; i++)
        for (let j = 0; j < 3; j++)
          mesh.xyz.push(+raw.readFloatLE(at + i * 36 + j * 4).toFixed(5));
      shape.push(mesh);
      bluffs.push(mesh);
    } else shape.push(
      vertices === 24 && indices === 36
        ? "box"
        : vertices >= 52 && (vertices - 4) * 2 === indices
          ? "round"
          : null,
    );
    at += vertices * 36 + indices * 4;
  }
  for (let batch = u32(); batch--; ) {
    at += 4; // material
    const joint = u32();
    at += 8; // combined vertex/index totals
    const count = u32();
    if (joint !== 0) {
      // breakaway props have their own gameplay
      at += count * 56;
      continue;
    }
    for (let i = 0; i < count; i++, at += 56) {
      const kind = shape[raw.readUInt32LE(at)];
      if (!kind) continue;
      if (kind.matrices) {
        for (let j = 0; j < 12; j++) kind.matrices.push(+raw.readFloatLE(at + 8 + 4 * j).toFixed(5));
        continue;
      }
      const h = Math.abs(raw.readFloatLE(at + 28));
      if (h < 0.9) continue;
      const a = Array.from({ length: 12 }, (_, j) => raw.readFloatLE(at + 8 + 4 * j));
      // No tilted braces or horizontal cylinders.
      if (Math.hypot(a[1], a[9]) > 0.01) continue;
      const w = Math.hypot(a[0], a[8]),
        d = Math.hypot(a[2], a[10]);
      if (Math.min(w, d) < 0.24) continue;
      yield {
        kind,
        color: raw.readUInt32LE(at + 4),
        x: a[3],
        y: a[7],
        z: a[11],
        w,
        h,
        d,
        yaw: Math.atan2(-a[8], a[0]),
        rise: (Math.abs(a[4]) + Math.abs(a[6])) / 2,
      };
    }
  }
  assert.equal(at, raw.length, "Unexpected SSK1 layout");
}

const near = (x, value) => Math.abs(x - value) < 0.015;
function collect(id, archive, joints, bluffs) {
  const out = [];
  for (const { kind, color, x, y, z, w, h, d, yaw, rise } of instances(archive, out, joints, bluffs)) {
    const low = y - h / 2 - rise,
      high = y + h / 2 + rise;
    const add = (tag, rx = w / 2, rz = d / 2, bottom = low, top = high) =>
      out.push([x, z, rx, rz, yaw, bottom, top, tag]);

    if (kind === "round") {
      // Grain elevators, storage tanks, cliffs and observation towers.
      // One trunk for each stack of six concentric Sun City rock layers.
      const hill = id === 5 && near(w, 16);
      if (!hill && !(h >= 2.6 && w >= .52)) continue;
      const top = hill ? y + 4 * h : high;
      const floor = low - rise;
      const tag = hill || w < 1.3 || h < 7 ? 3 : 1;
      add(tag, 0.92 * w, 0.54 * d, floor, top);
      add(tag, 0.54 * w, 0.92 * d, floor, top);
      continue;
    }

    if (id === 2) {
      // Old Town's freight deck is banked. Its piers remain separate.
      if (color === 0x394c59 && near(h, 0.93) && near(d, 4.18)) {
        add(2);
        continue;
      }
      if (w > 14 && w < 15 && (near(d, 3.22) || near(d, 3.25))) {
        add(2, w / 2, 1.7, low - (near(h, 2.25) ? 1.1 : 1.26), high + 0.22);
        continue;
      }
      if (color === 0xbe3625 && near(h, 2.03)) {
        add(2);
        continue;
      }
    }

    // Structural cores, not floor slabs, crops, awnings, signs or windows.
    // Keep narrow solid uprights of the factory, garage and bridge, including
    // Sharon's open construction bays. Divider panels and hay were skipped
    // with the non-root joints above.
    if (id === 0 && color === 0xeebd25) continue;
    if (near(w, 2.3) && near(d, 5.2) && near(h, 0.96)) {
      add(3, w / 2, d / 2, low - 0.36, high + 0.8); // parked cab
    } else if (h >= 2 && Math.min(w, d) >= 1.8 && w * d >= 9) {
      add(h >= 3.75 && w * d >= 30 ? 1 : 3);
    } else if (
      // Independent metal siding, brick walls and support columns.
      (h >= 1.2 && Math.max(w,d) >= 2.6 && Math.min(w,d) >= .35 && Math.min(w,d) < 1.4) ||
      (h >= 3 && Math.min(w,d) >= .46) ||
      (id === 1 && color === 0x874125) ||
      (id === 0 && (color === 0x924839 || (near(d, 0.76) && near(h, 10.9))))
    ) {
      add(3);
    }
  }
  return out;
}

// Keep the racing line, both forks and the space under flyovers clear.
// Check the exported paths in Unity coordinates, including between samples.
function clearRoads(route, [x, z, rx, rz, theta, bottom, top]) {
  const c = Math.cos(theta),
    s = Math.sin(theta);
  const limit = rx + rz + 16;
  for (const line of [route, ...route.Cuts]) {
    const edge = line === route ? 9 + 2.3 : 4.25 + 1.32;
    for (let i = 1; i < line.Path.length; i++) {
      const a = line.Path[i - 1];
      if (Math.abs(a.X - x) > limit || Math.abs(a.Z - z) > limit) continue;
      const b = line.Path[i];
      for (let t = 0; t <= 1; t += 0.25) {
        const y = a.Y + (b.Y - a.Y) * t;
        if (bottom > y + 2.5 || top < y) continue;
        const dx = a.X + (b.X - a.X) * t - x,
          dz = a.Z + (b.Z - a.Z) * t - z;
        const u = Math.max(0, Math.abs(c * dx - s * dz) - rx);
        const v = Math.max(0, Math.abs(s * dx + c * dz) - rz);
        if (u * u + v * v < edge * edge) return false;
      }
    }
  }
  return true;
}

// An overpass needs a floor between its two roads and a wall along each
// edge. Short, level pieces follow the crest and the bend of the deck.
function overpass({ Path, Length, DeckCenter, DeckHalf }) {
  const boxes = [], step = Length / (Path.length - 1);
  if (!DeckHalf) return boxes;
  const first = Math.floor((DeckCenter - DeckHalf - 6) / step), last = Math.ceil((DeckCenter + DeckHalf + 6) / step);
  for (let i = first; i < last; i++) {
    const a = Path[i], b = Path[i + 1], x = (a.X + b.X) / 2, z = (a.Z + b.Z) / 2;
    const yaw = Math.atan2(b.X - a.X, b.Z - a.Z), low = Math.min(a.Y, b.Y), high = Math.max(a.Y, b.Y);
    const inside = Math.abs((i + .5) * step - DeckCenter) < DeckHalf - 8;
    if (inside) boxes.push([x, z, 15.1, step / 2 + .1, yaw, low - 1.2, low - .06, 3]);
    for (const s of [-1, 1])
      boxes.push([x + Math.cos(yaw) * s * 14.95, z - Math.sin(yaw) * s * 14.95, .3, step / 2 + .45, yaw, low - 1.2, high + 1.35, 3]);
  }
  return boxes;
}

export function writeSolids(id, archive, check = false) {
  const route = JSON.parse(readFileSync(file("../Routes/" + id + ".json"), "utf8"));
  const joints = new Map(), bluffs = [];
  const data = [...collect(id, archive, joints, bluffs), ...overpass(route)].filter((box) => {
    if (clearRoads(route, box)) return true;
    // Allow the widest kart to skim a corner. Inset at most half a metre
    // to keep every building, freight car, and structural wall represented.
    for (let n = 0; n < 5 && Math.min(box[2], box[3]) > 0.31; n++) {
      box[2] -= 0.1;
      box[3] -= 0.1;
      if (clearRoads(route, box)) return true;
    }
    // A decorative post beside the Riverwalk shortcut overlaps the fork.
    // A full building or train on the road is a course error.
    assert(box[7] === 3 && !joints.has(box), "Road blocked on course " + id + " by " + box);
    return false;
  });
  assert(
    data.some((s) => s[7] === 1),
    "Missing building cores on course " + id,
  );
  if (id === 4) assert(data.filter((s) => s[7] === 2).length >= 70, "Kiowa siding missing");
  if (id === 2) assert(data.filter((s) => s[7] === 2).length === 5, "Old Town freight missing");
  for (const s of data) assert(s.every(Number.isFinite) && s[2] > 0 && s[3] > 0 && s[5] < s[6]);
  const name = "solids" + id + ".json";
  const boxes = data.flat().map((n) => Math.round(n * 10000) / 10000);
  const parts = [];
  data.forEach((box, i) => {
    if (joints.has(box)) parts.push(i, joints.get(box));
  });
  if (id === 12) assert(bluffs.length && bluffs.every(b => b.matrices.length), "No Gyp Hills relief");
  const text = JSON.stringify({ boxes, parts, bluffs });
  if (check) assert.equal(readFileSync(file(name), "utf8"), text, "Stale " + name);
  else {
    writeFileSync(file(name), text);
    const guid = createHash("md5")
      .update("SSK/KartArt/" + name)
      .digest("hex");
    if (!existsSync(file(name + ".meta")))
      writeFileSync(
        file(name + ".meta"),
        `fileFormatVersion: 2
guid: ${guid}
DefaultImporter:
  externalObjects: {}
  userData:
  assetBundleName:
  assetBundleVariant:
`,
        { flag: "wx" },
      );
  }
  return data.length;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  for (const { id } of localDesktopCircuits) {
    const count = writeSolids(
      id,
      readFileSync(file("course" + id + ".kart")),
      process.argv.includes("--check"),
    );
    console.log("course" + id, count, "solids");
  }
}
