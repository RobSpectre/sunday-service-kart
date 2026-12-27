import * as T from "three";
import { chassisOf } from "../costumes.js";
import { character, chassis, livery, portrait, driverPortraits } from "./unity-art-drivers.js";
import { buddyModel } from "../buddy-art.js";
import { stationModel } from "../station-art.js";
import { circuit } from "../courses.js";
import { cloudCarnival, pumpkinParade, isGrandPrix } from "../catalog.js";
import { crateEffects } from "../crate-effects.js";
import { rewards } from "../rewards.js";
import { surface } from "../detail.js";
import { shoulders } from "./unity-art-roads.js";
import { courseFurniture, fixtureJoint } from "./unity-breakables.js";
import { aircraftArt } from "./unity-art-aircraft.js";

export async function prepare() {
  await Promise.all(
    [
      ["Bungee", "bungee", 400],
      ["Alfa Slab One", "alfa-slab-one", 400],
      ["Barlow", "barlow", 800],
      ["Barlow Condensed", "barlow-condensed", 900],
      ["Luckiest Guy", "luckiest-guy", 400],
    ].map(async ([name, id, weight]) => {
      const font = new FontFace(
        name,
        "url(/node_modules/@fontsource/" +
          id +
          "/files/" +
          id +
          "-latin-" +
          weight +
          "-normal.woff2)",
        { weight: String(weight) },
      );
      document.fonts.add(await font.load());
    }),
  );
}

function item(id) {
  // Extract one instance of the browser game's question crate or coin.
  const scene = new T.Scene();
  const route = {
    pads: [{ type: "crate", d: 0 }],
    frame: () => ({ pos: new T.Vector3(), yaw: 0 }),
    length: 0,
    cuts: [],
  };
  if (id === 13) crateEffects(scene, route, {});
  else if (id === 15) rewards(scene, route, {}, () => {});
  else throw Error("Unknown pickup " + id);
  const { geometry, material } = scene.children[0];
  return new T.Mesh(geometry, material);
}

const maps = new WeakMap();
function texture(map) {
  if (!map) return "";
  if (!maps.has(map)) {
    const image = map.image;
    // Keep alpha, the tiny letterforms on placards, and face artwork lossless.
    const grain =
      image.width >= 1024 &&
      (map.wrapT === T.RepeatWrapping || map.colorSpace !== T.SRGBColorSpace);
    const data = image.toDataURL(grain ? "image/jpeg" : "image/png", 0.96);
    maps.set(map, window.saveArtTexture(data.slice(data.indexOf(",") + 1)));
  }
  return maps.get(map);
}

function base64(bytes) {
  if (bytes.toBase64) return bytes.toBase64();
  let s = "";
  for (let i = 0; i < bytes.length; i += 16384)
    s += String.fromCharCode(...bytes.subarray(i, i + 16384));
  return btoa(s);
}

// Packed sRGB vertex colors retain detail in very dark paint.
const rgb = (c) => c.getHex(T.SRGBColorSpace);
function geometryBuffers(g) {
  if (!g.attributes.normal) g.computeVertexNormals();
  const { position: p, normal: n, uv, color: c } = g.attributes;
  const words = new Float32Array(9 * p.count),
    bits = new Uint32Array(words.buffer);
  const color = new T.Color();
  for (let i = 0; i < p.count; i++) {
    const k = i * 9;
    words[k] = p.getX(i);
    words[k + 1] = p.getY(i);
    words[k + 2] = p.getZ(i);
    words[k + 3] = n.getX(i);
    words[k + 4] = n.getY(i);
    words[k + 5] = n.getZ(i);
    words[k + 6] = uv?.getX(i) ?? 0;
    words[k + 7] = uv?.getY(i) ?? 0;
    bits[k + 8] = c ? rgb(color.fromBufferAttribute(c, i)) : 0xffffff;
  }
  if (!words.every(Number.isFinite)) throw Error("Invalid vertex on " + g.type);
  const indices = g.index
    ? Uint32Array.from(g.index.array)
    : Uint32Array.from({ length: p.count }, (_, i) => i);
  if (indices.length % 3 || indices.some((i) => i >= p.count))
    throw Error("Invalid triangle list");
  return [new Uint32Array([p.count, indices.length]), words, indices];
}

const joints = new Set(["seat", "head", "arm", "elbow", "thigh", "shin", "shoe", "wheel"]);

export async function convert(kind, id) {
  if (kind === "station") return portrait(stationModel(id), id, "Station");
  const world = kind === "course";
  const painted = kind === "livery";
  const car = kind === "vehicle" || painted;
  const driver = kind === "driver";
  const buddy = kind === "buddy";
  const aircraft = kind === "aircraft";
  const posed = car || driver || buddy || aircraft;
  const route = world && circuit(new T.Scene(), id);
  if (world) shoulders(route, id);
  if (world && id !== cloudCarnival && id !== pumpkinParade) courseFurniture(route, id);
  const root = world
    ? route.world
    : painted ? livery(id) : car ? chassis(id) : driver ? character(id) : buddy ? buddyModel(id) : aircraft ? aircraftArt(id) : item(id);
  // Position flyover planes, ghosts and the stage equalizer in a valid pose.
  if (world) root.userData.animate?.(3.75, { distanceToSquared: () => 0 });
  root.updateMatrixWorld(true);

  // Unity world space flips Z. The car's local +Z must remain forward, so
  // also rotate the car 180 degrees about Y, equivalent to reflecting X.
  const scale = car && (painted ? chassisOf(id) : id) === 0 ? 0.84 : 1;
  const basis = new T.Matrix4().makeScale(
    posed ? -scale : 1,
    scale,
    posed ? scale : -1,
  );
  const origins = [{ name: "Body", p: new T.Vector3() }];
  const materials = [],
    geos = [],
    batches = [];
  const shapes = new Map(),
    styles = new Map(),
    cells = new Map();
  let count = 0,
    triangles = 0;
  const mat4 = new T.Matrix4(),
    matrix = new T.Matrix4(),
    color = new T.Color();
  const water = world ? surface("water") : null;
  // The Grand Prix circuits hang many signs and lay fine terrain tiles. Larger
  // cells for those, and 32-bit tiles for their props, keep the draws down.
  const grandPrix = world && isGrandPrix(id);
  const limit = grandPrix ? 160000 : 65000;
  function style(m) {
    const tex = m.map;
    const emission = m.emissive?.getHex() ? m.emissiveIntensity : 0;
    const gloss = m.isMeshLambertMaterial
      ? 0
      : m.isMeshPhongMaterial
        ? 0.5
        : 1 - (m.roughness ?? 1);
    const flags =
      (m.isMeshBasicMaterial ? 1 : 0) |
      (m.side === T.DoubleSide ? 2 : 0) |
      (tex?.wrapS === T.RepeatWrapping ? 4 : 0) |
      (tex?.wrapT === T.RepeatWrapping ? 8 : 0) |
      (tex && tex.colorSpace !== T.SRGBColorSpace ? 16 : 0) |
      (tex && tex === water ? 32 : 0) |
      (m.userData?.beacon === "blue" ? 64 : 0) |
      (m.userData?.beacon === "red" ? 128 : 0) |
      (m.name === "tint" ? 256 : 0);
    const key = [
      flags,
      tex?.id,
      gloss,
      m.metalness,
      emission,
      m.emissive?.getHex(),
    ].join(":");
    if (!styles.has(key)) {
      styles.set(key, materials.length);
      materials.push({
        map: tex,
        flags,
        values: [
          tex?.repeat.x ?? 1,
          tex?.repeat.y ?? 1,
          gloss,
          m.metalness ?? 0,
          ...(m.emissive?.toArray() ?? [0, 0, 0]).map((x) => x * emission),
        ],
      });
    }
    return styles.get(key);
  }
  function visit(o, joint) {
    if (!o.visible) return;
    if (world && o.userData.breakable) {
      joint = origins.length;
      origins.push(fixtureJoint(o));
    }
    if (world && o.userData.motion) {
      joint = origins.length;
      const p = new T.Vector3().setFromMatrixPosition(o.matrixWorld).applyMatrix4(basis);
      const axis = new T.Vector3(0, 0, 1).transformDirection(o.matrixWorld).transformDirection(basis);
      const name = ["Scenic", o.userData.motion, ...axis.toArray().map(v => Math.round(v * 1000))].join(" ");
      origins.push({ name, p });
    }
    if ((posed && joints.has(o.name)) || ((kind === "item" || buddy || aircraft) && o.name && o !== root)) {
      joint = origins.length;
      const p = new T.Vector3()
        .setFromMatrixPosition(o.matrixWorld)
        .applyMatrix4(basis);
      origins.push({ name: o.name, p });
    }
    if (o.isMesh) {
      const g = o.geometry,
        m = o.material;
      if (Array.isArray(m))
        throw Error("Unhandled material group on " + o.name);
      const material = style(m);
      if (!shapes.has(g)) {
        shapes.set(g, geos.length);
        geos.push(g);
      }
      const geometry = shapes.get(g),
        p = origins[joint].p;
      const size = grandPrix && (m.map || m.side === T.DoubleSide) ? 192 : 96;
      const verts = g.attributes.position.count,
        indices = g.index?.count ?? verts;
      for (let i = 0; i < (o.isInstancedMesh ? o.count : 1); i++) {
        matrix.multiplyMatrices(basis, o.matrixWorld);
        if (o.isInstancedMesh) {
          o.getMatrixAt(i, mat4);
          matrix.multiply(mat4);
        }
        const a = matrix.elements;
        // Current circuits fit within 2 km per axis. Check world positions
        // before subtracting joint origins so a misplaced prop (e.g. an RGB
        // value passed as a coordinate) cannot inflate Unity's scene bounds.
        if (world && Math.max(Math.abs(a[12]), Math.abs(a[13]), Math.abs(a[14])) > 4000)
          throw Error(`Course ${id} ${o.name || g.type}[${i}] out of bounds at ${a.slice(12, 15)}`);
        a[12] -= p.x;
        a[13] -= p.y;
        a[14] -= p.z;
        if (!a.every(Number.isFinite))
          throw Error("Nonfinite instance transform");
        if (o.instanceColor) o.getColorAt(i, color);
        else color.setHex(0xffffff);
        color.multiply(m.color);
        const cell = world && joint === 0
          ? [Math.floor(a[12] / size), Math.floor(a[14] / size)].join("/")
          : "";
        const key = [cell, material, joint].join(":");
        let batch = cells.get(key);
        if (!batch || batch.verts + verts > limit) {
          batch = { material, joint, verts: 0, indices: 0, instances: [] };
          batches.push(batch);
          cells.set(key, batch);
        }
        batch.verts += verts;
        batch.indices += indices;
        batch.instances.push([
          geometry,
          rgb(color),
          a[0],
          a[4],
          a[8],
          a[12],
          a[1],
          a[5],
          a[9],
          a[13],
          a[2],
          a[6],
          a[10],
          a[14],
        ]);
        count++;
        triangles += indices / 3;
      }
    }
    for (const c of o.children) visit(c, joint);
  }
  visit(root, 0);
  const parts = [];
  const u32 = (...vals) => parts.push(new Uint32Array(vals));
  const f32 = (...vals) => parts.push(new Float32Array(vals));
  const text = (s) => {
    const b = new TextEncoder().encode(s);
    u32(b.length);
    parts.push(b);
  };
  // SSK1 archive. A prototype appears once even when used thousands of times.
  u32(0x314b5353, origins.length);
  for (const { name, p } of origins) {
    text(name);
    f32(p.x, p.y, p.z);
  }
  u32(materials.length);
  for (const { map, flags, values } of materials) {
    text(await texture(map));
    u32(flags);
    f32(...values);
  }
  u32(geos.length);
  for (const geo of geos) parts.push(...geometryBuffers(geo));
  u32(batches.length);
  for (const b of batches) {
    u32(b.material, b.joint, b.verts, b.indices, b.instances.length);
    const data = new Float32Array(b.instances.length * 14),
      bits = new Uint32Array(data.buffer);
    b.instances.forEach((row, i) => {
      data.set(row, i * 14);
      bits[i * 14] = row[0];
      bits[i * 14 + 1] = row[1];
    });
    parts.push(data);
  }
  const raw = new Uint8Array(await new Blob(parts).arrayBuffer());
  for (let i = 0; i < raw.length; i += 1048576)
    await window.sendArtBytes(base64(raw.subarray(i, i + 1048576)));
  if (car) await portrait(root, id, painted ? "Livery" : "Kart");
  if (driver) await driverPortraits(id);
  if (buddy) {
    root.getObjectByName("happy").removeFromParent();
    root.getObjectByName("glints").removeFromParent();
    root.getObjectByName("wingL").rotation.z = -.22;
    root.getObjectByName("wingR").rotation.z = .22;
    await portrait(root,id,"Buddy");
  }
  return {
    joints: origins.length,
    materials: materials.length,
    meshes: geos.length,
    batches: batches.length,
    instances: count,
    triangles,
  };
}
