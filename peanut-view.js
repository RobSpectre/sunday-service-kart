import * as T from "three";
import { alignKart } from "./dynamics.js";
import { makePeanut, makeToasty } from "./toasty-art.js";
import { windup } from "./peanut-challenge.js";

export function peanutView(scene, route, challenge) {
  const { site } = challenge;
  const group = new T.Group();
  const { root, pose } = makeToasty();
  const shoulder = route.frame(site.d, site.x);
  root.position.copy(shoulder.pos);
  root.position.y += .08;
  // The route's positive lateral axis is screen right. Look left and
  // upstream, towards approaching drivers, with both feet on the shoulder.
  alignKart(root, shoulder, -Math.PI + .62);
  group.add(root);
  scene.add(group);
  group.visible = false;
  // Match the last held pose at release, including the body's idle sway.
  const held = root.getObjectByName("Peanut");
  const origins = new WeakMap();
  function origin(attempt) {
    if (!origins.has(attempt)) {
      pose(attempt.release, 0);
      const start = held ? held.getWorldPosition(new T.Vector3())
        : root.localToWorld(new T.Vector3(-.46, 2.8, 1.36));
      origins.set(attempt, start);
    }
    return origins.get(attempt);
  }
  const ink = new T.MeshBasicMaterial({ color: 0x251740 });
  const honey = new T.MeshBasicMaterial({ color: 0xffdb32 });
  const rim = new T.RingGeometry(1.02, 1.49, 40).rotateX(-Math.PI / 2);
  const band = new T.RingGeometry(1.13, 1.39, 40).rotateX(-Math.PI / 2);
  const nuts = site.targets.map((target, i) => {
    const ground = route.frame(target.d, target.x);
    const ring = new T.Mesh(rim, ink);
    ring.position.copy(ground.pos);
    ring.position.y += .075;
    alignKart(ring, ground, 0);
    const stripe = new T.Mesh(band, honey);
    stripe.position.y = .014;
    ring.add(stripe);
    const nut = makePeanut();
    group.add(ring, nut);
    const end = ground.pos.clone();
    end.y += .26;
    return { target, ring, nut, end, yaw: ground.yaw + i * 1.17 };
  });

  // The same small pool is repositioned for each viewport. No rendering
  // decision changes a throw time, collision or race result.
  function draw(viewer, time) {
    const attempt = challenge.attempt(viewer);
    const gap = site.d - viewer.d;
    group.visible = !viewer.cut && gap > -40 && gap < 190 && viewer.finished == null;
    if (!group.visible) return;
    const age = attempt ? time - attempt.release : -windup - 1;
    const launch = attempt && origin(attempt);
    pose(time, age);
    for (const { target, ring, nut, end, yaw } of nuts) {
      ring.visible = !!attempt && !attempt.passed && attempt.hit == null && !viewer.onFoot;
      nut.visible = ring.visible && age >= target.delay;
      if (!ring.visible) continue;
      ring.scale.setScalar(1 + .06 * Math.sin(12 * age));
      if (!nut.visible) continue;
      const u = Math.min(1, (age - target.delay) / target.flight);
      nut.position.lerpVectors(launch, end, u);
      nut.position.y += 9 * u * (1 - u);
      nut.scale.setScalar(.7 + .3 * Math.min(1, 4 * u));
      nut.rotation.set(2 * Math.PI * u, yaw, 4 * Math.PI * u, "YXZ");
    }
  }
  function dispose() {
    group.removeFromParent();
    const resources = new Set();
    group.traverse(o => {
      if (o.geometry) resources.add(o.geometry);
      if (o.material) for (const m of [o.material].flat()) resources.add(m);
    });
    for (const resource of resources) resource.dispose();
  }
  return { draw, dispose };
}
