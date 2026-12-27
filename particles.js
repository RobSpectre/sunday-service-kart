import { chassisOf } from "./costumes.js";
import { turboPulse } from "./dynamics.js";
import * as T from "three";

const { clamp, damp } = T.MathUtils;
const V = T.Vector3;
const levels = [0xe2e6ff, 0x00cbff, 0xff8726, 0xff36cc, 0xffea21];
export const smoke = 1;
const tread = 0,
  star = 2,
  spark = 3,
  glow = 4,
  wind = 5;
// Where the metal meets the rail in each grind, as a share of the way out
// to a back wheel. A minus sign is the front of the kart.
const scrapes = { 40: [0.6, 1], 41: [0.3, 0], 42: [0.5, -0.9], 43: [0.6, -1] };
const tail = [1.46, 1.82, 1.81, 1.67, 2.36, 1.93];

// Two streams of instanced quads per vehicle. Tyre marks span actual ground
// contacts. The other quads face the camera and stretch along their motion.
export function stream(scene, additive, capacity) {
  const geo = new T.InstancedBufferGeometry();
  geo.setAttribute(
    "position",
    new T.Float32BufferAttribute([-1, -1, 0, 1, -1, 0, -1, 1, 0, 1, 1, 0], 3),
  );
  geo.setIndex([0, 1, 2, 1, 3, 2]);
  const data = new T.InstancedInterleavedBuffer(
    new Float32Array(capacity * 16),
    16,
  ).setUsage(T.DynamicDrawUsage);
  ["origin", "direction", "shape", "tint"].forEach((name, i) =>
    geo.setAttribute(name, new T.InterleavedBufferAttribute(data, 4, i * 4)),
  );
  const material = new T.ShaderMaterial({
    transparent: true,
    depthWrite: false,
    side: T.DoubleSide,
    forceSinglePass: true,
    blending: additive ? T.AdditiveBlending : T.NormalBlending,
    vertexShader: `
    attribute vec4 origin, direction, shape, tint;
    varying vec2 q;
    varying float mode;
    varying vec4 ink;
    void main() {
      q=position.xy; mode=origin.w; ink=tint;
      vec4 center=viewMatrix*vec4(origin.xyz,1.);
      if(mode==1.) ink.a*=smoothstep(1.8,6.5,-center.z);
      if(mode==5.) {
        // Slipstream lines run towards the margins, away from the racing line.
        vec2 axis=normalize(origin.xy);
        vec2 p=origin.xy+axis*shape.y*q.y+vec2(axis.y,-axis.x)*shape.x*q.x;
        gl_Position=vec4(p,-.8,1.);
        return;
      }
      if(mode==0.) {
        vec3 across=normalize(vec3(direction.z,0.,-direction.x));
        vec3 p=origin.xyz+direction.xyz*q.y+across*q.x*shape.x;
        center=viewMatrix*vec4(p,1.);
      } else {
        vec3 speed=mat3(viewMatrix)*direction.xyz;
        vec2 axis=length(speed.xy)>0.0001 ? normalize(speed.xy) : vec2(cos(shape.z),sin(shape.z));
        center.xy+=vec2(axis.y,-axis.x)*q.x*shape.x+axis*q.y*(shape.y+length(speed.xy)*shape.w);
      }
      gl_Position=projectionMatrix*center;
    }`,
    fragmentShader: `
    varying vec2 q;
    varying float mode;
    varying vec4 ink;
    float hash(vec2 p) {
      vec3 p3=fract(vec3(p.xyx)*.1031);
      p3+=dot(p3,p3.yzx+33.33);
      return fract((p3.x+p3.y)*p3.z);
    }
    float noise(vec2 p) {
      vec2 i=floor(p), f=fract(p);
      f=f*f*(3.-2.*f);
      return mix(mix(hash(i),hash(i+vec2(1.,0.)),f.x),
        mix(hash(i+vec2(0.,1.)),hash(i+1.),f.x),f.y);
    }
    void main(){
      float r2=dot(q,q);
      float a=ink.a;
      vec3 rgb=ink.rgb;
      if(mode==0.) {
        float x=abs(q.x);
        a*=(1.-smoothstep(.7,1.,x))*(.65+.35*smoothstep(.02,.14,abs(x-.37)));
      } else if(mode==1.) {
        float billow=.66*noise(q*3.)+.34*noise(q*6.7);
        a*=(1.-smoothstep(.04,.93,r2+.52*(billow-.5)))*(.42+.58*billow);
      } else if(mode==2.) {
        float ray=min(abs(q.x),abs(q.y));
        a*=max(.4*exp(-4.*r2),(1.-smoothstep(.015,.17,ray))*(1.-smoothstep(.02,.95,r2)));
      } else if(mode==3.||mode==5.) {
        a*=(.71*exp(-10.*q.x*q.x)+.29*exp(-3.*q.x*q.x))*(1.-smoothstep(.05,1.,q.y*q.y));
      } else {
        a*=(exp(-4.5*r2)+.16*exp(-1.9*r2))*(1.-smoothstep(.65,1.,r2));
      }
      gl_FragColor=vec4(rgb,a);
      #include <colorspace_fragment>
    }`,
  });
  const mesh = new T.Mesh(geo, material);
  mesh.name = additive ? "Ignition" : "Road contact";
  mesh.renderOrder = additive ? 4 : 3;
  mesh.frustumCulled = false;
  mesh.visible = false;
  geo.instanceCount = 0;
  scene.add(mesh);
  const c = new T.Color();
  let n = 0;
  return {
    put(mode, p, dir, w, h, color, alpha, angle = 0, stretch = 0) {
      if (n === capacity || alpha <= 0) return;
      c.setHex(color);
      const a = data.array;
      let i = 16 * n++;
      a[i++] = p.x;
      a[i++] = p.y;
      a[i++] = p.z;
      a[i++] = mode;
      a[i++] = dir?.x || 0;
      a[i++] = dir?.y || 0;
      a[i++] = dir?.z || 0;
      i++;
      a[i++] = w;
      a[i++] = h;
      a[i++] = angle;
      a[i++] = stretch;
      a[i++] = c.r;
      a[i++] = c.g;
      a[i++] = c.b;
      a[i] = alpha;
    },
    commit() {
      mesh.visible = n > 0;
      geo.instanceCount = n;
      if (n) {
        data.clearUpdateRanges();
        data.addUpdateRange(0, n * 16);
        data.needsUpdate = true;
      }
      n = 0;
    },
    dispose() {
      mesh.removeFromParent();
      geo.dispose();
      material.dispose();
    },
  };
}

// A bounded ring, independent of game randomness and of the physics timestep.
// Every puff and spark retains its launch momentum as the driver steers away.
export function exhaust(r, scene = r.base.parent, route, local = true) {
  let chassis = r.id, body = chassisOf(chassis), rocket = body === 4;
  const root = scene || r.base;
  const light = stream(root, true, 256),
    road = stream(root, false, 384);
  let seed = r.id + 1;
  const rand = () =>
    (seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0) / 4294967296;
  const pool = Array.from({ length: 384 }, () => ({
    p: new V(),
    v: new V(),
    end: -Infinity,
  }));
  let cursor = 0;
  const current = new V(),
    prior = new V(),
    velocity = new V();
  const offset = new V(),
    across = new V(),
    up = new V(),
    back = new V(),
    direction = new V();
  const wheels = [-1, 1].map((s) => {
    const w = r.wheels?.find(({ position: p }) => p.z < 0 && p.x * s > 0);
    return {
      s,
      local: new V(w?.position.x ?? s * 0.81, 0, w?.position.z ?? -1.1),
      last: new V(),
      printFrom: new V(),
      point: new V(),
      smoke: 0,
      sparks: 0,
    };
  });
  let lastTime = -Infinity,
    connected = false,
    wasPrinting = false,
    landed,
    gleam;
  let lastLevel = 0,
    throttle = 0,
    residue = 0,
    airflow = 0,
    travel = 0,
    disposed = false;

  function spawn(mode, p, life, size, color, opacity, age = 0) {
    const a = pool[cursor];
    cursor = (cursor + 1) % pool.length;
    a.mode = mode;
    a.life = life;
    a.end = lastTime + life - age;
    a.size = size;
    a.color = color;
    a.opacity = opacity;
    a.spin = rand() * 6.28;
    a.p.copy(p);
    a.v.set(0, 0, 0);
    return a;
  }

  function plume(model, time, power, tone, dt) {
    // Stack a white-hot core inside a diffused coloured envelope. Follow
    // the actual nozzle through banks, barrel rolls and suspension travel.
    back.set(0, 0, -1).transformDirection(model.matrixWorld);
    const extent = (rocket ? 0.48 : 0) + (rocket ? 2.92 : 2.18) * power;
    const radius = (rocket ? 0.34 : 0.145) * (1 + 0.26 * power);
    const count = rocket ? 24 : 21;
    residue += dt * power * power * 58;
    const flecks = Math.floor(residue);
    residue -= flecks;
    for (let j = 0; j < (rocket ? 1 : 2); j++) {
      offset
        .set(
          rocket ? 0 : j ? 0.61 : -0.61,
          rocket ? 0.88 : 0.32,
          -tail[body] / model.scale.z,
        )
        .applyMatrix4(model.matrixWorld);
      for (let i = 0; i < count; i++) {
        const u = i / count;
        const phase = 42 * u - 27 * time;
        const ripple =
          1 + 0.09 * Math.sin(phase) + 0.045 * Math.sin(phase * 2.7);
        const size = radius * ripple * (1 - 0.66 * u);
        const heat =
          (1 - u * u) *
          (rocket ? 0.29 + power * 0.18 : Math.min(0.62, 1.42 * power));
        current
          .copy(offset)
          .addScaledVector(back, u * extent)
          .addScaledVector(across, 0.048 * u * u * Math.sin(phase * 0.51));
        light.put(
          glow,
          current,
          null,
          size * 2.15,
          size * 2.15,
          tone,
          heat * 0.56,
        );
        light.put(
          glow,
          current,
          null,
          size,
          size,
          rocket ? 0x77e9ff : 0xffddaa,
          heat,
        );
        if (u < 0.62)
          light.put(
            glow,
            current,
            null,
            size * 0.62,
            size * 0.62,
            0xffffff,
            heat * (1 - u),
          );
      }
      light.put(glow, offset, null, radius * 3, radius * 3, tone, 0.32);
      // Escaping flecks keep their world velocity after the nozzle turns.
      for (let i = 0; i < flecks; i++) {
        const age = dt * rand();
        const a = spawn(
          spark,
          offset,
          0.11 + rand() * 0.1,
          0.034,
          tone,
          0.84,
          age,
        );
        a.p.addScaledVector(velocity, -age).addScaledVector(back, 0.4);
        a.v
          .copy(velocity)
          .addScaledVector(back, 15 + rand() * 14)
          .addScaledVector(across, (rand() - 0.5) * 13)
          .addScaledVector(up, rand() * 6);
      }
    }
  }

  function slipstream(dt, boost, time) {
    const wake = time >= 0 && r.slipEnd > time;
    const power = wake ? 1 : boost ? 0.72 : r.draft || 0;
    airflow = damp(airflow, power, 10, dt);
    if (airflow < 0.03) return;
    travel += dt * (1.1 + r.v * 0.026);
    for (let i = 0; i < 36; i++) {
      const angle = i * 2.39996;
      const phase = (travel + i * 0.75487766) % 1;
      const x = Math.cos(angle),
        y = Math.sin(angle);
      const distance =
        (0.53 + 0.78 * phase * phase) / Math.max(Math.abs(x), Math.abs(y));
      current.set(x * distance, y * distance, 0);
      light.put(
        wind,
        current,
        null,
        0.0037,
        0.27 * phase * airflow,
        wake || r.draft ? 0x37caff : 0xcdfaff,
        airflow * phase * 0.57,
      );
    }
  }

  function spray(w, dt, slip, dust, grind, level, burst) {
    const s = w.s;
    const p = w.point;
    if (slip > 0 || dust) {
      // Distance controls how much material is displaced. Spread the
      // emissions along the last movement so slow frames don't leave gaps.
      w.smoke += dt * (r.v * (dust ? 0.92 : 0.25 + slip * 0.45) + slip * 18);
      while (w.smoke >= 1) {
        w.smoke--;
        const age = rand() * dt;
        current.lerpVectors(p, w.last, age / dt);
        const a = spawn(
          smoke,
          current,
          0.36 + 0.3 * rand() + slip * 0.46,
          0.52 + rand() * 0.32 + slip * 0.27,
          dust ? (r.surface === "gravel" ? 0xd9cdb8 : 0xebbc7e) : 0xe3e8f3,
          0.31 + slip * 0.27,
          age,
        );
        a.v
          .copy(velocity)
          .multiplyScalar(0.25 + 0.14 * rand())
          .addScaledVector(across, s * (1.9 + rand() * 3.6))
          .addScaledVector(up, 1.4 + 1.4 * rand());
      }
    }
    if (grind || level) {
      const color = levels[level];
      w.sparks += (80 + level * 31) * dt;
      while (w.sparks >= 1) {
        w.sparks--;
        const age = dt * rand();
        current.lerpVectors(p, w.last, age / dt);
        const a = spawn(
          spark,
          current,
          0.11 + 0.13 * rand(),
          0.032 + rand() * 0.042,
          rand() < 0.14 ? 0xfff7da : color,
          0.94,
          age,
        );
        a.v
          .copy(velocity)
          .multiplyScalar(0.36 + rand() * 0.38)
          .addScaledVector(across, s * (2 + 8 * rand()))
          .addScaledVector(up, 0.7 + rand() * 5.4);
      }
      const h = 0.6 + level * 0.1;
      current
        .copy(p)
        .addScaledVector(across, s * 0.14)
        .addScaledVector(up, 0.18);
      light.put(glow, current, null, h, h * 0.71, color, 0.68);
      light.put(
        star,
        current,
        null,
        h * 0.34,
        h * 0.34,
        0xfffee7,
        0.92,
        lastTime * 3,
      );
      if (burst)
        for (let i = 0; i < 9; i++) {
          const a = spawn(spark, p, 0.21, 0.08, color, 1);
          a.v
            .copy(velocity)
            .multiplyScalar(0.65)
            .addScaledVector(up, rand() * 8)
            .addScaledVector(across, (rand() - 0.5) * 20);
        }
    }
  }

  function drawPool(time) {
    for (const a of pool) {
      if (a.end <= time) continue;
      const fade = (a.end - time) / a.life;
      const age = a.life * (1 - fade);
      current.copy(a.p).addScaledVector(a.v, age);
      if (a.mode === tread) {
        road.put(
          tread,
          a.p,
          a.v,
          a.size,
          0,
          a.color,
          a.opacity * Math.min(1, fade * 2),
        );
      } else if (a.mode === smoke) {
        const size = a.size * (0.55 + Math.min(1.9, age * 3.4));
        road.put(
          smoke,
          current,
          null,
          size,
          size * 0.8,
          a.color,
          a.opacity * fade,
          a.spin + age * 1.7,
        );
      } else if (a.mode === star) {
        current.y -= 6 * age * age;
        const size = a.size * Math.sqrt(fade);
        light.put(
          star,
          current,
          null,
          size,
          size,
          a.color,
          fade,
          a.spin + age * 4,
        );
      } else {
        current.y -= 17 * age * age;
        direction.subVectors(a.v, velocity);
        direction.y -= 34 * age;
        const width = a.size * Math.sqrt(fade);
        light.put(
          spark,
          current,
          direction,
          width,
          width,
          a.color,
          a.opacity * Math.sqrt(fade),
          0,
          0.017 * fade,
        );
      }
    }
  }

  function emit(time, dt = 1 / 60) {
    if (disposed || time === lastTime) return;
    if (!r.onFoot && r.kart && r.kart.id !== chassis) {
      chassis = r.kart.id;
      body = chassisOf(chassis);
      rocket = body === 4;
      for (const w of wheels) {
        const hub = r.wheels.find(({ position: p }) => p.z < 0 && p.x * w.s > 0);
        w.local.set(hub?.position.x ?? w.s * .81, 0, hub?.position.z ?? -1.1);
      }
      lastTime = -Infinity;
    }
    const model = r.m || r.base;
    const dtRaw = time - lastTime;
    const reset =
      dtRaw > 0.16 ||
      dtRaw <= 0 ||
      r.onFoot || !r.base.visible ||
      prior.distanceToSquared(r.base.position) > 18 ** 2;
    if (reset) {
      connected = wasPrinting = false;
      airflow = throttle = lastLevel = 0;
      for (const a of pool) a.end = -Infinity;
      velocity.set(0, 0, 0);
    } else velocity.subVectors(r.base.position, prior).divideScalar(dtRaw);
    dt = reset ? clamp(dt, 1 / 240, 0.064) : dtRaw;
    prior.copy(r.base.position);
    lastTime = time;
    if (r.onFoot || !r.base.visible) {
      light.commit();
      road.commit();
      return;
    }
    model.updateWorldMatrix(true, false);
    across.set(1, 0, 0).applyQuaternion(r.base.quaternion);
    up.set(0, 1, 0).applyQuaternion(r.base.quaternion);
    const ground = !r.air && !r.rail && !r.ramp && time >= 0;
    const grind = r.rail;
    const level = r.rail ? 1 : ground && r.slide ? r.level || 0 : 0;
    const loose =
      r.surface === "dirt" ||
      r.surface === "gravel" ||
      r.surface === "blend" ||
      Math.abs(r.x) > (r.cut ? 4.6 : 7.59);
    // Hard cornering and a standing start can scrub tires without the drift
    // button. Coast on clean rubber as the steering and acceleration settle.
    let slip = 0;
    if (ground && r.v > 5) {
      const corner = clamp((Math.abs(r.sideForce || 0) - 10) / 45, 0, 0.68);
      slip = Math.max(
        corner > 0.12 ? corner : 0,
        r.slide ? 1 : 0,
        r.braking ? 0.77 : 0,
        r.v < 17 && r.acceleration > 6 ? 0.68 : 0,
        r.turboEnd > time && r.boost > time ? 0.54 : 0,
      );
    }
    const print = ground && r.v > 5 && (slip > 0 || loose);
    const landing =
      ground &&
      r.landed != null &&
      r.landed !== landed &&
      time - r.landed < 0.12;
    if (ground) landed = r.landed;
    for (const w of wheels) {
      const p = w.point.copy(w.local);
      if (grind) {
        const [across, along] = scrapes[r.rail.id] ?? scrapes[40];
        p.x *= across;
        p.z *= along;
      }
      p.applyMatrix4(model.matrixWorld);
      if (ground && (print || landing))
        p.y = (route?.height?.(p.x, p.z) ?? r.base.position.y) + 0.078;
      if (!connected) w.last.copy(p);
      // Sample tread by distance, so a high-refresh display doesn't fill
      // the entire pool at crawl speed. Never join across a hop or ramp.
      if (!wasPrinting) w.printFrom.copy(p);
      if (print && p.distanceToSquared(w.printFrom) > 0.36 ** 2) {
        current.lerpVectors(w.printFrom, p, 0.5);
        const mark = spawn(
          tread,
          current,
          1.22,
          body === 0 ? 0.155 : 0.129,
          0x191420,
          loose ? 0.21 : 0.48,
        );
        mark.v.subVectors(p, w.printFrom).multiplyScalar(0.505);
        w.printFrom.copy(p);
      }
      if (ground || grind)
        spray(
          w,
          dt,
          slip,
          loose && ground && r.v > 5,
          grind,
          level,
          level > lastLevel,
        );
      if (landing) {
        const force = clamp(Math.abs(r.impactSpeed ?? 7) / 17, 0.22, 1);
        for (let i = 0; i < 4 + 8 * force; i++) {
          const a = spawn(
            smoke,
            p,
            0.29 + rand() * 0.31,
            0.32 + 0.48 * force,
            loose ? 0xeaba83 : 0xe0e4ed,
            0.31 * force,
          );
          a.v
            .copy(velocity)
            .multiplyScalar(0.38 + rand() * 0.38)
            .addScaledVector(across, w.s * (2 + rand() * 8 * force))
            .addScaledVector(up, 1 + rand() * 4 * force);
        }
      }
      w.last.copy(p);
    }
    lastLevel = level;
    wasPrinting = print;
    connected = !!(ground || grind);
    if (r.gleam != null && r.gleam !== gleam && time - r.gleam < 0.15) {
      gleam = r.gleam;
      for (let i = 0; i < 18; i++) {
        const angle = i * 2.4;
        const a = spawn(
          star,
          prior,
          0.23 + 0.22 * rand(),
          0.13 + 0.15 * rand(),
          i % 3 ? 0xffb816 : 0xfffbd2,
          1,
        );
        a.p
          .addScaledVector(up, (r.height || 0) + 1.15)
          .addScaledVector(across, Math.cos(angle));
        a.v
          .copy(velocity)
          .multiplyScalar(0.76 + 0.15 * rand())
          .addScaledVector(across, Math.cos(angle) * 5)
          .addScaledVector(up, 3 + Math.sin(angle) * 5);
      }
    }
    const boost = time >= 0 && r.boost > time && !r.braking;
    const target = boost
      ? 1 + 0.28 * turboPulse(r, time)
      : rocket && !r.braking
        ? 0.54 * clamp(r.v / 60, 0, 1)
        : 0;
    throttle = damp(throttle, target, target > throttle ? 23 : 11, dt);
    if (rocket || throttle > 0.06) {
      const tone = rocket
        ? 0x197cff
        : r.slipEnd > time
          ? 0x09ebff
          : r.turboEnd > time
            ? levels[r.turboLevel]
            : 0xff650c;
      plume(model, time, throttle, tone, dt);
    }
    if (local) slipstream(dt, boost, time);
    drawPool(time);
    road.commit();
    light.commit();
  }
  emit.dispose = () => {
    if (disposed) return;
    disposed = true;
    light.dispose();
    road.dispose();
  };
  return emit;
}
