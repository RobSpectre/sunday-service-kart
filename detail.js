import { palettes } from "./lighting-presets.js";
import { cloudCarnival, pumpkinParade } from "./catalog.js";
import { panorama } from "./scenery.js";
import * as T from "three";
const cache = new Map();
// Mipmapped, tileable neutral albedo. Instanced objects tint it with their own paint.
export function surface(style) {
  if (!style) return null;
  if (cache.has(style)) return cache.get(style);
  const canvas = document.createElement("canvas");
  canvas.width = canvas.height = 1024;
  const ctx = canvas.getContext("2d");
  if (!ctx.createImageData) return null;
  let seed = 92;
  function rand() {
    seed = (Math.imul(1664525, seed) + 1013904223) >>> 0;
    return seed / 4294967296;
  }
  const data = ctx.createImageData(1024, 1024);
  for (let i = 0; i < data.data.length; i += 4) {
    const v = style === "brick" ? 235 + rand() * 20 : 183 + rand() * 72;
    data.data.set([v, v, v, 255], i);
  }
  ctx.putImageData(data, 0, 0);
  if (style === "brick") {
    for (let y = 0; y < 1024; y += 16)
      for (let x = y % 32 ? -32 : 0; x < 1024; x += 64) {
        ctx.fillStyle = "rgba(0,0,0," + (rand() * 0.14 + 0.02) + ")";
        ctx.fillRect(x, y, 64, 16);
        ctx.strokeStyle = "#0000004d";
        ctx.lineWidth = 2;
        ctx.strokeRect(x, y, 64, 16);
        ctx.fillStyle = "#ffffff77";
        ctx.fillRect(x + 1, y + 1, 62, 1);
      }
  } else if (style === "marquee" || style === "specter") {
    ctx.fillStyle = "#000";
    ctx.fillRect(0, 0, 1024, 1024);
    const glow =
      style === "marquee" ? ["#ff23ac", "#00d3ff"] : ["#63ece7", "#cc90fd"];
    for (let i = 0; i < 2; i++) {
      const g = ctx.createLinearGradient(i * 1024, 0, 452 + i * 120, 0);
      g.addColorStop(0, glow[i]);
      g.addColorStop(0.41, glow[i] + "35");
      g.addColorStop(1, "#0000");
      ctx.fillStyle = g;
      ctx.fillRect(0, 0, 1024, 1024);
    }
    for (let i = 0; i < 4800; i++) {
      const shade = rand() < 0.55 ? "#0503067c" : "#03051c37";
      ctx.fillStyle = shade;
      ctx.fillRect(
        rand() * 1024,
        rand() * 1024,
        1 + rand() * 11,
        1 + rand() * 113,
      );
    }
  } else if (style === "water") {
    ctx.fillStyle = "#b6dbea";
    ctx.fillRect(0, 0, 1024, 1024);
    for (let j = 0; j < 700; j++) {
      ctx.fillStyle = j % 4 === 0 ? "#ffffffcb" : "#73b5d4b2";
      ctx.fillRect(
        rand() * 1024,
        rand() * 1024,
        10 + rand() * 77,
        1 + rand() * 6,
      );
    }
  } else if (
    ["road", "neon", "runway", "tiles", "stone", "boards"].includes(style)
  ) {
    if (style === "tiles" || style === "stone" || style === "boards") {
      const step = style === "tiles" ? 80 : style === "stone" ? 64 : 42;
      for (let x = 0; x < 1024; x += step) {
        for (let y = 0; y < 1024; y += step) {
          ctx.fillStyle = (x + y) % (2 * step) ? "#ffffff24" : "#210e5717";
          ctx.fillRect(x, y, step, step);
          ctx.strokeStyle = "#14093644";
          ctx.lineWidth = 1;
          ctx.strokeRect(x, y, step, step);
        }
      }
    }
    if (style === "runway") {
      ctx.strokeStyle = "#35261664";
      ctx.lineWidth = 2;
      for (let j = 0; j < 4; j++)
        for (let k = 0; k < 4; k++) ctx.strokeRect(j * 256, k * 256, 256, 256);
    }
    if (style === "neon" || style === "tiles") {
      for (let j = 0; j < 300; j++) {
        ctx.fillStyle = j % 3 === 1 ? "#ffbcfc77" : "#b1edff80";
        const x = rand() ** 3 * 280;
        ctx.fillRect(
          j % 2 ? x : 1024 - x,
          rand() * 1024,
          1 + rand() * 14,
          5 + rand() * 68,
        );
      }
    }
    for (const x of [70, 251, 375, 649, 773, 954]) {
      const g = ctx.createLinearGradient(x - 62, 0, x + 62, 0);
      g.addColorStop(0, "#0000");
      g.addColorStop(0.5, "#00000028");
      g.addColorStop(1, "#0000");
      ctx.fillStyle = g;
      ctx.fillRect(x - 62, 0, 124, 1024);
    }
    for (let i = 0; i < 2100; i++) {
      ctx.fillStyle = i % 2 ? "#0002" : "#fff6";
      ctx.fillRect(
        rand() * 1024,
        rand() * 1024,
        1 + rand() * 2,
        1 + rand() * 4,
      );
    }
  }
  const tex = new T.CanvasTexture(canvas);
  tex.wrapS = tex.wrapT = T.RepeatWrapping;
  tex.anisotropy = 8;
  if (style === "grass") tex.repeat.set(250, 250);
  cache.set(style, tex);
  return tex;
}

// Scenery batches and individual landmarks share geometry and materials.
// Sign canvases belong to the course. Tiled surfaces (including water on
// unlit river meshes) and the farm's road textures are reused across races.
export function disposeCourse(world) {
  const geometry = new Set(), materials = new Set(), signs = new Set();
  const surfaces = new Set(cache.values());
  world.traverse((o) => {
    if (o.isInstancedMesh) o.dispose();
    if (o.geometry) geometry.add(o.geometry);
    if (Array.isArray(o.material)) {
      for (const material of o.material) materials.add(material);
    } else if (o.material) materials.add(o.material);
  });
  for (const material of materials) {
    const map = material.map;
    if (material.isMeshBasicMaterial && map?.isCanvasTexture && !surfaces.has(map))
      signs.add(map);
    material.dispose();
  }
  for (const map of signs) map.dispose();
  for (const shape of geometry) shape.dispose();
}

export function detail(scene, renderer, where, world) {
  if (!renderer.shadowMap) return () => {};
  const exposure = where === 10 ? 0.29 : where === 7 ? 0.11 : 0;
  const reflections = exposure
    ? surface(where === 7 ? "specter" : "marquee")
    : null;
  if (reflections) {
    const tarmac = world.children.find(
      (o) => o.isMesh && !o.isInstancedMesh && o.material.vertexColors,
    );
    if (tarmac) {
      tarmac.material.emissiveMap = reflections;
      tarmac.material.emissive.setHex(0xffffff);
      tarmac.material.emissiveIntensity = exposure;
    }
  }
  const sun = scene.children.find((o) => o.isDirectionalLight);
  renderer.shadowMap.type = T.PCFSoftShadowMap;
  sun.shadow.autoUpdate = false;
  Object.assign(sun.shadow.camera, {
    left: -38,
    right: 38,
    bottom: -38,
    top: 38,
    near: 0.2,
    far: 170,
  });
  sun.shadow.camera.updateProjectionMatrix();
  sun.shadow.normalBias = 0.045;
  sun.shadow.bias = -0.00035;
  const offset = new T.Vector3(-39, 68, -26);
  scene.add(sun.target);
  scene.traverse((o) => {
    if (!o.isMesh || o.material.transparent || o.material.isMeshBasicMaterial)
      return;
    o.receiveShadow = true;
  });
  world.traverse((o) => {
    if (
      o.isMesh &&
      !o.material.isMeshBasicMaterial &&
      o.geometry.type !== "BufferGeometry" &&
      o.geometry.type !== "PlaneGeometry"
    )
      o.castShadow = true;
  });
  let last = new T.Vector3(10000, 0, 0);
  const sky = new T.Mesh(
    new T.SphereGeometry(179, 40, 24),
    new T.ShaderMaterial({
      side: T.BackSide,
      depthWrite: false,
      uniforms: {
        horizon: { value: panorama(where) },
        bottom: { value: scene.fog.color },
        top: {
          value: new T.Color(palettes[where].zenith),
        },
      },
      vertexShader:
        "varying vec3 dir;void main(){dir=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.0);}",
      fragmentShader: `varying vec3 dir;uniform vec3 bottom,top;uniform sampler2D horizon;
   void main(){vec3 v=normalize(dir);float a=clamp(v.y*1.65,0.,1.);
   vec3 rgb=mix(bottom,top,smoothstep(0.,1.,a));
   float halo=pow(max(0.,dot(v,normalize(vec3(-.69,.43,-.6)))),20.);
   vec4 band=texture2D(horizon,vec2(atan(v.z,v.x)/6.2831853+.5,.23+asin(v.y)*.637));
   gl_FragColor=vec4(mix(rgb+halo*vec3(.52,.38,.16),band.rgb,band.a),1.);
   #include <colorspace_fragment>
   }`,
    }),
  );
  sky.renderOrder = -1;
  scene.add(sky);
  const weather = atmosphere(scene, where);
  function lighting(position, direction) {
    if (!position) {
      weather();
      sun.shadow.dispose();
      sky.geometry.dispose();
      sky.material.uniforms.horizon.value.dispose();
      sky.material.dispose();
      renderer.shadowMap.enabled = false;
      return;
    }
    const time = performance.now() / 1000;
    weather(time, position);
    world.userData.animate?.(time, position);
    if ([0, 1, 4, 5, 6, 9, 11].includes(where))
      surface("water").offset.set(0.015 * Math.cos(time), 0.05 * time);
    sky.position.copy(position);
    if (position.distanceToSquared(last) < 60) return;
    last.copy(position);
    sun.shadow.needsUpdate = true;
    sun.target.position.copy(position).addScaledVector(direction, 19);
    sun.position.copy(sun.target.position).add(offset);
  }
  lighting.shadows = size => {
    const shadow = sun.shadow;
    renderer.shadowMap.enabled = sun.castShadow = !!size;
    if (!size) {
      shadow.map?.dispose();
      shadow.map = null;
      return;
    }
    shadow.mapSize.set(size, size);
    shadow.map?.setSize(size, size);
    shadow.needsUpdate = true;
  };
  return lighting;
}

// A moving world-space volume wraps behind the camera. Each paper strip
// falls independently of the player's steering.
function atmosphere(scene, id) {
  const blossom = id === 25;
  const paper = blossom || id === 10 || id === cloudCarnival,
    ghost = id === 7 || id === pumpkinParade;
  if (!paper && !ghost && ![4, 5, 6, 9, 11].includes(id)) return () => {};
  const colors = blossom ? [0xffb3ca, 0xffd9e5, 0xff94b6] : id === pumpkinParade ? [0xfff2a4, 0xffd566, 0xffac58] : paper
    ? [0xff2694, 0x26fcff, 0xffdf47, 0xf2eaff]
    : ghost
      ? [0x7fffe6, 0x8ad4ff, 0xeb8cff]
      : [0xffc526, 0xee7722, 0xa9e235];
  const count = blossom ? 210 : id === cloudCarnival ? 155 : paper ? 550 : ghost ? 190 : 104;
  const mesh = new T.InstancedMesh(
    ghost ? new T.OctahedronGeometry(0.045) : new T.PlaneGeometry(0.087, 0.21),
    new T.MeshBasicMaterial({ side: T.DoubleSide }),
    count,
  );
  mesh.frustumCulled = false;
  const obj = new T.Object3D(),
    tint = new T.Color();
  for (let j = 0; j < count; j++)
    mesh.setColorAt(j, tint.set(colors[j % colors.length]));
  scene.add(mesh);
  const wrap = (n, size) => (n / size - Math.floor(n / size)) * size;
  return (t, p) => {
    if (!p) {
      mesh.geometry.dispose();
      mesh.material.dispose();
      mesh.dispose();
      return;
    }
    for (let j = 0; j < count; j++) {
      const phase = 6.28 * j * 0.618 + 2.3 * t;
      obj.position.set(
        p.x -
          42 +
          wrap(j * 18.431 + Math.sin(phase) * 1.31 + t * 0.53 - p.x, 84),
        ghost
          ? 3.2 + 1.2 * Math.sin(phase) + (j % 7) * 0.82
          : 0.25 + wrap(j * 4.09 - t * (0.87 + 0.31 * (j % 4)), 14),
        p.z - 42 + wrap(j * 64.567 + Math.cos(phase) + t * 0.6 - p.z, 84),
      );
      obj.position.y += p.y;
      obj.scale.setScalar(
        Math.min(1, Math.max(0, (obj.position.distanceTo(p) - 8) / 5)) *
          (ghost ? 1.0 + 0.62 * Math.cos(phase) : 1),
      );
      obj.rotation.set(phase, phase * 0.5, j + 0.52 * phase);
      obj.updateMatrix();
      mesh.setMatrixAt(j, obj.matrix);
    }
    mesh.instanceMatrix.needsUpdate = true;
  };
}
