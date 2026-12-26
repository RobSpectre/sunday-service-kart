import * as T from "three";
import { group, box, ball, cyl, batch } from "./scenery-parts.js";
import { kartRig } from "./kart-rig.js";
import { makeZelda, zeldaSize } from "./sharon-animals.js";
const tau = 2 * Math.PI,
  { sin, cos } = Math;
const { lerp, clamp, smoothstep } = T.MathUtils;
const trim = 0xfaf5d8,
  roof = 0x253554,
  barn = 0xe7382b;

// A short stretch of the farm, built separately from the full simulation.
// The camera can get right down to paw level on the shoulder.
function farm(scene) {
  const world = group(scene);
  let seed = 291;
  const rand = () =>
    (seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0) / 4294967296;
  const dirt = document.createElement("canvas");
  dirt.width = 1024;
  dirt.height = 1024;
  const c = dirt.getContext("2d");
  c.fillStyle = "#df9558";
  c.fillRect(0, 0, 1024, 1024);
  for (let j = 0; j < 270; j++) {
    const x = rand() * 1024;
    c.fillStyle = j % 2 ? "#85421b10" : "#ffdc9218";
    c.fillRect(x, 0, 24 * rand(), 1024);
  }
  for (let j = 0; j < 27000; j++) {
    c.fillStyle = ["#71341040", "#ffeab53a", "#fffcce30"][j % 3];
    c.fillRect(1024 * rand(), 1024 * rand(), 1 + rand() * 5, 1 + rand() * 7);
  }
  for (let x of [122, 239, 405, 552, 727, 884]) {
    c.fillStyle = "#843e2144";
    c.fillRect(x, 0, 29, 1024);
    for (let j = 0; j < 64; j++) {
      c.fillStyle = "#633b255e";
      c.fillRect(x, 16 * j, 29, 4);
    }
  }
  const texture = new T.CanvasTexture(dirt);
  texture.colorSpace = T.SRGBColorSpace;
  texture.wrapT = T.RepeatWrapping;
  texture.repeat.set(1, 16);
  texture.anisotropy = 8;
  box(world, 0x9cc83a, 0, -0.11, 30, 220, 0.18, 270);
  const road = new T.Mesh(
    new T.PlaneGeometry(14, 224).rotateX(-Math.PI / 2),
    new T.MeshLambertMaterial({ map: texture }),
  );
  road.position.z = 28;
  scene.add(road);
  for (const side of [-1, 1]) {
    // Leave a clear tracking lane beside Zelda, even for the portrait lens.
    const offset = side === 1 ? 5.15 : 0;
    for (let j = -31; j < 69; j++) {
      box(
        world,
        j % 2 ? barn : trim,
        side * 6.96,
        0.032,
        j * 2,
        0.45,
        0.064,
        2,
      );
      const x = side * (9.45 + rand() * 1.35) + offset,
        z = j * 2;
      box(world, 0xffcb34, x, 0.24, z, 1.3, 0.64, 2.12);
      for (let k = 0; k < 3; k++)
        box(
          world,
          j % 2 ? 0xffdb47 : 0xe7950d,
          x + rand() - 0.5,
          0.54,
          z + rand(),
          0.12,
          0.5 + rand(),
          0.15,
        ).rotation.z = rand() * 0.39;
      if (j % 2 === 0) {
        box(world, 0x924422, side * 11 + offset, 0.86, z, 0.24, 1.91, 0.24);
        for (let h of [0.65, 1.3])
          box(world, 0xffda9d, side * 11 + offset, h, z + 2, 0.19, 0.23, 4);
      }
      if (j % 3 === 0) {
        const tree = group(world, side * (17 + rand() * 31), 0, z);
        const height = 3 + rand() * 4;
        cyl(tree, 0x8d4625, 0, height * 0.4, 0, 0.47, height * 0.8);
        for (let k = 0; k < 4; k++)
          ball(
            tree,
            [0x2b8d44, 0x54ad2f, 0x83c532, 0xaed633][k],
            sin(k * 2) * 1.25,
            height + k * 0.5,
            cos(k * 2) * 2,
            2.55,
            2.2,
            2.5,
          );
      }
    }
    for (let j = 0; j < 22; j++) {
      const x = side * (28 + rand() * 44),
        z = rand() * 190 - 55;
      ball(
        world,
        0xfdf8eb,
        x,
        11 + rand() * 8,
        z,
        9 + rand() * 12,
        2 + rand() * 2.3,
        7,
      );
      ball(world, 0xfffcf6, x - 3, 15 + rand() * 8, z, 5 + rand() * 7, 3.85, 4);
      ball(world, 0x5fb574, x * 1.7, -0.4, z, 20, 7 + rand() * 6, 23);
    }
    for (let j = 0; j < 7; j++) {
      const z = j * 22 - 26;
      const g = group(world, side * 12 + offset, 0, z);
      cyl(g, roof, 0, 3, 0, 0.065, 6);
      const flag = box(
        g,
        j % 2 ? 0x008dcd : 0xf63941,
        0,
        4.45,
        -0.77,
        0.13,
        2.85,
        1.55,
      );
      flag.rotation.x = 0.12;
      for (let n = 0; n < 3; n++)
        for (let m = 0; m < 3; m++)
          if ((n + m) % 2 === 0)
            box(g, trim, 0, 5.21 + n * 0.32, -0.42 * m - 0.3, 0.145, 0.31, 0.4);
    }
  }
  for (let [x, z] of [
    [-22, 7],
    [-17, 44],
    [18, 62],
    [-17, 96],
  ]) {
    const a = group(world, x, 0, z);
    a.rotation.y = Math.sign(-x) * 1.15;
    box(a, barn, 0, 3.3, 0, 12, 6.6, 14);
    for (const s of [-1, 1]) {
      const b = box(a, roof, s * 3.1, 7.9, 0, 7.46, 0.56, 15);
      b.rotation.z = -s * 0.51;
      box(a, trim, s * 5.8, 3.3, 7, 0.36, 6.6, 0.25);
      box(a, trim, s * 2.65, 2.38, 7.04, 0.25, 4.76, 0.29);
      box(a, trim, 0, 2.38, 7.08, 0.26, 6.94, 0.3).rotation.z = s * 0.83;
      box(a, barn, s * 1.48, 7.23, 0, 3.3, 1.6, 14);
    }
    box(a, trim, 0, 5.98, 7, 12, 0.37, 0.34);
    box(a, trim, 0, 4.83, 7, 5.76, 0.27, 0.36);
    box(a, 0x522321, 0, 2.33, 7, 5.09, 4.6, 0.13);
    cyl(a, 0xbbced3, -9, 4.75, 1, 2.84, 9.5);
    for (let i = 1; i < 9; i++) cyl(a, 0x6a8195, -9, i, 1, 2.87, 0.09);
    cyl(a, 0xcd332b, -9, 10.45, 1, 2.96, 2, "y", 0.32);
  }
  for (let j = 0; j < 4; j++) {
    const z = (j === 0 ? -5 : 12) + j * 32;
    for (const s of [-1, 1]) cyl(world, roof, s * 11.7, 4, z, 0.125, 8);
    for (let k = -12; k <= 12; k++) {
      const y = 6 + 0.009 * k * k;
      const flag = group(world, k * 0.92, y, z);
      cyl(
        flag,
        [0xff3637, 0x03b6e4, 0xffde25, 0xfef5df][(k + 12 + j) % 4],
        0,
        0,
        0,
        0.495,
        1.04,
        "y",
        0.02,
      ).rotation.z = Math.PI;
      box(flag, roof, 0, 0.54, 0, 0.98, 0.063, 0.063).rotation.z = k * 0.018;
    }
  }
  // Small clusters along the verge give the low shot a sense of speed.
  for (let j = 0; j < 136; j++) {
    const x = 9.7 + 3.7 * rand(),
      z = -29 + rand() * 67;
    for (let i = 0; i < 4; i++)
      box(
        world,
        i % 2 ? 0x6fae35 : 0xd3df36,
        x + i * 0.12,
        0.05,
        z,
        0.084,
        0.25 + rand() * 0.15,
        0.09,
      ).rotation.z = (1.5 - i) * 0.37;
    if (j % 3 === 1) {
      const flower = group(world, x + 0.22, 0.26, z);
      for (let i = 0; i < 5; i++)
        ball(
          flower,
          0xfff6e8,
          0.1 * sin((i * tau) / 5),
          0.092 * cos((i * tau) / 5),
          0,
          0.068,
          0.066,
          0.034,
        );
      ball(flower, 0xffb21b, 0, 0, 0.028, 0.069);
    }
  }
  batch(world, () => null);
  const sky = new T.Mesh(
    new T.SphereGeometry(170, 36, 18),
    new T.ShaderMaterial({
      side: T.BackSide,
      depthWrite: false,
      vertexShader:
        "varying vec3 v;void main(){v=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}",
      fragmentShader: `varying vec3 v;
      void main(){
        vec3 n=normalize(v);
        float h=clamp(n.y,0.,1.);
        vec3 c=mix(vec3(1.,.79,.42),vec3(.15,.65,1.),smoothstep(0.,.31,h));
        c=mix(c,vec3(.016,.14,.84),smoothstep(.17,.78,h));
        float f=max(dot(n,normalize(vec3(-.52,.32,-1.))),0.);
        c+=vec3(1.,.58,.18)*pow(f,36.)+vec3(1.,.93,.6)*pow(f,620.);
        gl_FragColor=vec4(c,1.);
        #include <colorspace_fragment>
      }`,
    }),
  );
  sky.renderOrder = -1;
  scene.add(sky);
  return sky;
}

export function openingWorld(renderer, models, shade) {
  const scene = new T.Scene(),
    cam = new T.PerspectiveCamera(46, 1, 0.09, 235);
  scene.fog = new T.FogExp2(0xffdeb2, 0.0125);
  const key = new T.DirectionalLight(0xfff2c9, 2.4),
    rim = new T.DirectionalLight(0xffbe65, 2.8);
  key.position.set(5, 8, 4);
  rim.position.set(-6, 4, -7);
  scene.add(key, rim, new T.HemisphereLight(0xf8fbff, 0xffbec4, 1.79));
  const sky = farm(scene);
  const paint = new T.MeshStandardMaterial({
    vertexColors: true,
    roughness: 0.45,
  });
  const drivers = models.map((source, id) => {
    const r = kartRig(source, [6,7,8,1,9,5][id], paint);
    const base = group(scene);
    const patch = shade.clone();
    patch.position.y = 0.082;
    base.add(patch, r.m);
    return { ...r, id, base, patch };
  });
  const dog = makeZelda(),
    foot = shade.clone();
  scene.add(dog.root, foot);
  dog.root.scale.setScalar(zeldaSize);
  foot.scale.set(0.38 * zeldaSize, 0.57 * zeldaSize, 1);
  const dust = new T.InstancedMesh(
    new T.IcosahedronGeometry(1, 1),
    new T.MeshBasicMaterial({
      color: 0xffdd91,
      opacity: 0.38,
      transparent: true,
      depthWrite: false,
    }),
    108,
  );
  const pen = new T.Object3D();
  dust.frustumCulled = false;
  scene.add(dust);
  const wind = new T.InstancedMesh(
    new T.BoxGeometry(),
    new T.MeshBasicMaterial({
      color: 0xfff5b4,
      opacity: 0.53,
      transparent: true,
      depthWrite: false,
    }),
    66,
  );
  wind.frustumCulled = false;
  scene.add(wind);
  const fire = group(scene);
  for (let j = 0; j < 3; j++) {
    const flame = new T.Mesh(
      new T.SphereGeometry(1, 12, 10),
      new T.MeshBasicMaterial({ color: [0xff9621, 0xfff02b, 0xffffff][j] }),
    );
    fire.add(flame);
  }
  let w = 0,
    h = 0;
  function shot(t) {
    const width = innerWidth,
      height = innerHeight;
    if (w !== width || h !== height) {
      w = width;
      h = height;
      renderer.setPixelRatio(
        Math.min(devicePixelRatio, 1.6, Math.sqrt(1750000 / (w * h))),
      );
      renderer.setSize(w, h, false);
      cam.aspect = w / h;
    }
    const narrow = cam.aspect < 1;
    const first = t < 2.255,
      middle = t >= 2.255 && t < 3.928;
    const now = Math.max(0, t);
    const speed = first ? 10.76 : middle ? 20 : 27;
    const center = first
      ? now * speed
      : middle
        ? 25 + (now - 2.255) * speed
        : 66 + (now - 3.928) * speed;
    const dz = first ? center : 24;
    const curve = smoothstep(t, 0.38, 2.255);
    dog.root.visible = foot.visible = first;
    if (first) {
      dog.root.position.set(8.08, 0, dz);
      // Shorter legs, quicker steps, so her feet still grip the road.
      dog.animate(t / zeldaSize);
      foot.position.set(8.08, 0.058, dz);
    }
    const jump = clamp((now - 4.22) / 1.59, 0, 1);
    const heightJump = 4 * jump * (1 - jump);
    const drift = sin(Math.PI * clamp((now - 2.28) / 1.62, 0, 1));
    const rocket = drivers[4];
    dust.count = 0;
    for (const r of drivers) {
      const { base, m, id, patch, head, neck, wheels, arms } = r;
      const hero = id === 4 && !first && !middle,
        wave = id === 0 && first;
      let x, z;
      if (first) {
        x = [4.14, -1.44, 1.56, -4.5, -1.53, 3.88][id];
        z = center + [-8 + now * 4.2, -14, -10, -18, -25, -20][id];
      } else if (middle) {
        const u = t - 2.255;
        x = [4.32, -4, -0.63, 2.24, -0.45, 3.05][id];
        z = center + [-9, 1.8 - u * 4, 0, -8 + u * 4.5, -14, -16 + u * 5][id];
        if (id === 2) x += 1.03 * drift;
      } else {
        x = [4.8, -4.6, -1.45, 1.91, 0.2, 4.32][id];
        z = center + [-9, -5, -1, -4, -7.6 + 10.35 * (t - 3.928), -15][id];
      }
      const jumpY = hero ? 3.6 * heightJump : 0;
      const yaw = middle
        ? (id === 2 ? 0.6 : -0.17) * drift
        : sin(t * 3 + id) * 0.065;
      base.position.set(x, 0, z);
      base.rotation.y = yaw;
      m.position.y = 0.065 + jumpY + 0.035 * sin(z * 1.35 + id);
      m.rotation.set(
        hero ? -0.46 * (1 - 2 * jump) * heightJump : 0.018 * sin(z * 0.93),
        0,
        hero ? tau * smoothstep(jump, 0.09, 0.87) : -0.15 * yaw,
        "YXZ",
      );
      if (hero) {
        const axis = new T.Vector3(0, 1.38, 0).applyEuler(m.rotation);
        m.position.x = -axis.x;
        m.position.y += 1.38 - axis.y;
      }
      patch.scale.setScalar(1 - (0.36 * jumpY) / 4);
      head.position.copy(neck);
      head.position.y += 0.048 * sin(9 * t + id);
      head.rotation.set(
        -0.085 - (0.13 * jumpY) / 4,
        wave ? 0.52 : -0.57 * yaw + 0.14 * sin(t * 4 + id),
        -0.08 * sin(t * 6 + id),
      );
      for (const wheel of wheels)
        wheel.rotation.set(
          z / 0.42,
          wheel.position.z > 0 ? -yaw * 0.76 : 0,
          0,
          "YXZ",
        );
      for (const arm of arms) {
        const s = Math.sign(arm.position.x),
          hello = hero
            ? heightJump
            : wave && s === 1
              ? curve * (0.91 + 0.1 * sin(t * 14))
              : 0;
        arm.rotation.set(
          -0.95 * hello,
          s * hello * (1.3 + 0.23 * sin(t * 13)),
          0,
          "YXZ",
        );
        arm.scale.z = 1 + 0.78 * hello;
      }
      if (jumpY < 0.38)
        for (let i = 0; i < 18; i++) {
          const a = (now * 2.2 + i / 18 + id * 0.15) % 1;
          const radius = (0.085 + 0.37 * a) * sin(a * Math.PI);
          pen.position.set(
            x + (i % 2 ? 1 : -1) * (1 + 0.65 * a) + sin(i * 22) * 0.3,
            0.24 + 1.33 * a * a,
            z - 1.55 - a * 5,
          );
          pen.scale.set(radius, radius, radius * 1.56);
          pen.updateMatrix();
          dust.setMatrixAt(dust.count++, pen.matrix);
        }
    }
    dust.instanceMatrix.needsUpdate = true;
    fire.visible = !first && !middle;
    if (fire.visible) {
      fire.position.copy(rocket.base.position);
      fire.position.y = 1.09 + heightJump * 3.42;
      fire.children.forEach((flame, j) => {
        const s = 0.47 - j * 0.11,
          size = (1.9 - j * 0.45) * (1 + 0.14 * sin(t * 68 + j));
        flame.scale.set(s, s, size);
        flame.position.z = -2.22 - size * 0.72;
      });
    }
    let roll = 0,
      fov;
    if (first) {
      const dist = narrow ? 1.52 : 1;
      cam.position.set(
        8.08 + dist * lerp(3.14, 1.94, curve),
        lerp(0.88, 2.65, curve),
        center + dist * lerp(3.26, 8.1, curve),
      );
      cam.lookAt(
        lerp(8.1, 5.47, curve),
        lerp(1.19, 1.51, curve),
        center + 0.36,
      );
      fov = 43 + 5 * curve;
      roll = 0.02 - 0.08 * curve;
    } else if (middle) {
      const u = (t - 2.255) / 1.673;
      cam.position.set(
        lerp(-5.14, 4.65, u),
        lerp(1.04, 2.55, u),
        center + (narrow ? 10.5 : 7.2) + 1.36 * sin(u * Math.PI),
      );
      cam.lookAt(-1.37 + u * 2.88, 1.45, center - 0.45);
      fov = 52 - 8 * drift;
      roll = -0.073 + 0.18 * u;
    } else {
      const u = clamp((t - 3.928) / 2.08, 0, 1);
      cam.position.set(
        lerp(-2.5, 0.8, u),
        lerp(5.7, 1.3, smoothstep(u, 0, 0.76)),
        center + (narrow ? 16.2 : 11.5) + 3.2 * u,
      );
      cam.lookAt(0, 1.51 + 3.22 * heightJump, center + lerp(-2.3, 10.6, u));
      fov = 55 + 10 * heightJump;
      roll = 0.055 - 0.13 * heightJump;
    }
    cam.fov = narrow ? Math.min(86, fov * 1.38) : fov;
    cam.rotation.z += roll;
    cam.updateProjectionMatrix();
    sky.position.copy(cam.position);
    wind.visible = !first;
    if (wind.visible) {
      for (let j = 0; j < wind.count; j++) {
        const angle = j * 2.4,
          r = 3.9 + ((j * 31) % 13) * 0.53;
        pen.position.set(
          r * cos(angle),
          2.6 + r * sin(angle),
          center - 21 + ((j * 7 + now * 46) % 35),
        );
        pen.scale.set(0.017, 0.017, 1.95 + sin(j));
        pen.updateMatrix();
        wind.setMatrixAt(j, pen.matrix);
      }
      wind.instanceMatrix.needsUpdate = true;
    }
    renderer.render(scene, cam);
  }
  function dispose() {
    dog.root.removeFromParent();
    dog.dispose();
    foot.removeFromParent();
    for (const { patch, m } of drivers) {
      patch.removeFromParent();
      m.removeFromParent();
      m.traverse((o) => o.geometry?.dispose());
    }
    paint.dispose();
    scene.traverse((o) => {
      if (o.isInstancedMesh) o.dispose();
      o.geometry?.dispose();
      o.material?.map?.dispose();
      o.material?.dispose();
    });
  }
  return { shot, dispose };
}
