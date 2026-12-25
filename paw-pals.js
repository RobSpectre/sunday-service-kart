import * as T from "three";
import toys from "./UnityClient/Assets/Resources/PawPals.json" with { type: "json" };
import { group, part } from "./model-parts.js";
import { pawRadius } from "./high-five.js";

// The desktop toy builder reads this same palette and set of ellipsoids.
// Each row is a centre, three radii and the tilt in degrees.
export function toyModel(index) {
  const root = group();
  const figure = toys.figures[index];
  root.name = figure.name;
  for (const { color, ovals } of figure.parts) {
    for (let i = 0; i < ovals.length; i += 7) {
      const [x, y, z, w, h, d, tilt] = ovals.slice(i, i + 7);
      const shape = new T.SphereGeometry(1, w >= .65 ? 16 : 10, w >= .65 ? 12 : 7);
      const ball = part(root, parseInt(color, 16), shape, x, y, z);
      ball.scale.set(w, h, d);
      ball.rotation.z = T.MathUtils.degToRad(tilt);
    }
  }
  return root;
}

function pawPad() {
  const root = group();
  for (const [r, tint, y] of [[1,0x101942,0], [.92,0x15ffdc,.045], [.78,0x1160aa,.09]]) {
    const disk = part(root, tint, new T.CylinderGeometry(r * pawRadius, r * pawRadius, .06, 28), 0, y, 0);
    disk.scale.z = 1.25;
  }
  return root;
}

const { smoothstep } = T.MathUtils;
export function buildPals(root, pals, bunny, anchor, piece, crowned) {
  const toy = (parent, id) => piece(parent, "toy" + id, () => toyModel(id));
  const visitors = pals.map(p => {
    const sign = Math.sign(p.x);
    const stand = anchor(p.d, p.x + 3.15 * sign, 3.4);
    const body = group(stand);
    toy(body, p.friend);
    if (bunny) toy(body, 6);
    else if (crowned) toy(body, 7);
    const mittens = [-1,1].map(side => {
      const arm = group(body, side * .87, -.58, .11);
      const paw = toy(arm, 4);
      paw.position.set(side * .46, .49, .50);
      return arm;
    });
    const token = anchor(p.d, p.x, 2.5);
    const badge = toy(token, 5);
    const pad = anchor(p.d, p.x, .14, true);
    piece(pad, "paw-pad", pawPad);
    return (r, time, rear, parade) => {
      const gap = p.d - r.d;
      const show = !parade && !r.cut && (rear ? gap <= 0 && gap > -110 : gap < 160 && gap > -1);
      stand.visible = show;
      token.visible = pad.visible = show && r.palIndex <= p.index;
      if (!show) return;
      const near = 1 - smoothstep(Math.abs(gap), 10, 62);
      const wave = Math.sin(9 * time + p.index);
      const pulse = 1 + .06 * Math.sin(5 * time);
      badge.position.y = .18 * wave;
      badge.scale.setScalar(pulse * smoothstep(gap, 0, 8));
      badge.rotation.y = .36 * Math.cos(time * 3);
      body.rotation.set(0, -sign * .26, sign * (.12 + wave * .07 + .11 * near));
      body.position.y = .25 * Math.sin(time * 4) + near * .5;
      body.scale.setScalar(1.31 + near * .12);
      for (const [i, arm] of mittens.entries())
        arm.rotation.z = (2*i - 1) * (.54 + wave * .41 + near * .24);
    };
  });

  // A perfect lap brings a little flock into the finish parade. Before
  // the flag they fly in formation with just the seat that earned them.
  const ducks = Array.from({length: 3}, () => toy(root, 3));
  const hats = ducks.map(duck => toy(duck, 7));
  return (r, time, rear, parade = false) => {
    for (const draw of visitors) draw(r, time, rear, parade);
    const active = r && r.highFives === 3 && (!rear || parade);
    for (let i = 0; i < ducks.length; i++) {
      const duck = ducks[i];
      duck.visible = !!active;
      if (!active) continue;
      hats[i].visible = r.stars === 6;
      const phase = 5.8 * time - i * .94;
      const u = smoothstep(time - r.fiveAt - i * .13, 0, .45);
      const angle = parade ? time * 2 + i * 2.094 : .64 + i * .94;
      duck.position.set(Math.sin(angle) * 2.64, 1.18 + .28 * Math.sin(phase),
        Math.cos(angle) * 2.16);
      duck.position.applyQuaternion(r.base.quaternion).add(r.base.position);
      duck.position.y += r.height;
      duck.rotation.set(0, r.base.rotation.y + (parade ? 0 : Math.PI) + .26 * Math.sin(phase),
        .23 * Math.cos(phase), "YXZ");
      duck.scale.setScalar(.43 * (parade ? 1 : u));
    }
  };
}
