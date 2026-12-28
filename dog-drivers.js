import { labCoat } from "./lab-coat.js";
import * as T from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";
import { group, part, ball, box, cyl, ring, line } from "./model-parts.js";
import { frames } from "./driver-details.js";
import { makeAda, makeZelda } from "./sharon-animals.js";

const { sin, cos, PI } = Math, sides = [-1, 1];
const cream = 0xfffaf1, shade = 0xe2dad0, charcoal = 0x393743, slate = 0x575467;
const { fur, cream: tan } = labCoat;
const pad = 0xff9db4;
const pink = 0xff5fa8, teal = 0x08d1c0, deepTeal = 0x086071, gold = 0xffbd25, white = 0xfff9e9;

// Ada and Zelda race with the faces they wear beside the road. Take the head,
// ears, eyes and tongue off the running dog and fold them into one piece.
function face(head, dog, name, size, y, z) {
  const source = dog.root.getObjectByName(name);
  source.parent.updateWorldMatrix(true, true);
  const toHead = source.matrixWorld.clone().invert(), pieces = [];
  source.traverse(o => {
    if (o.isMesh) pieces.push(o.geometry.clone().applyMatrix4(o.matrixWorld.clone().premultiply(toHead)));
  });
  const skull = part(head, cream, mergeGeometries(pieces), 0, y, z);
  skull.material = new T.MeshStandardMaterial({ vertexColors: true, roughness: .66 });
  skull.scale.setScalar(size);
  dog.dispose();
}

// A soft racing vest over the fur, with a paw print where the number goes.
function vest(body, id, color, edge) {
  const { shoulders, waist } = frames[id];
  const wide = .535 * shoulders, low = .55 * waist;
  cyl(body, color, 0, -.81, 0, low, .4, "y", wide).scale.z = .9;
  for (const [y, r] of [[-.612, wide], [-1.01, low]])
    line(body, edge, .026, Array.from({ length: 33 }, (_, i) => {
      const a = i * PI / 16;
      return [r * sin(a) * 1.01, y, r * cos(a) * .91];
    }));
  for (const s of sides)
    line(body, color, .062, [[s * .3 * shoulders, -.62, .42], [s * .36 * shoulders, -.46, .2],
      [s * .36 * shoulders, -.46, -.2], [s * .3 * shoulders, -.62, -.42]]);
  for (const s of sides) {
    const badge = group(body, 0, -.79, s * .475);
    if (s < 0) badge.rotation.y = PI;
    cyl(badge, white, 0, 0, 0, .165, .05, "z");
    ball(badge, color, 0, -.035, .024, .075, .06, .02);
    for (const [x, y] of [[-.085, .03], [-.032, .085], [.032, .085], [.085, .03]])
      ball(badge, color, x, y, .024, .028, .036, .018);
  }
}

export function ada(body, head, id) {
  face(head, makeAda(), "Ada face", 1.2, -.03, -.11);
  vest(body, id, 0xd92fb8, white);
  // Shaggy white ruff over the collar of the vest.
  for (let i = 0; i < 16; i++) {
    const a = i * PI / 8, tuft = ball(body, i % 2 ? cream : shade, .38 * sin(a), -.5, .35 * cos(a), .15, .19, .12);
    tuft.rotation.set(-.35 * cos(a), a, .35 * sin(a), "YXZ");
  }
  ring(body, 0xb6b1b5, 0, -.42, .04, .33, .022).rotation.x = PI / 2 - .22;
  const tag = group(body, 0, -.6, .5);
  tag.rotation.x = -.12;
  cyl(tag, pink, 0, 0, 0, .042, .17, "x");
  for (const s of sides) for (const y of [-.038, .038]) ball(tag, pink, s * .09, y, 0, .05, .047, .042);
  // Her plume curls up and over behind the seat.
  const tail = [[0, -1.0, -.4], [0, -.93, -.66], [0, -.68, -.82], [0, -.43, -.74], [0, -.36, -.56]];
  line(body, slate, .085, tail.slice(0, 3));
  line(body, cream, .12, tail.slice(2));
  for (const [x, y, z, r] of [[0, -.62, -.83, .16], [0, -.44, -.77, .18], [.05, -.35, -.62, .16], [-.05, -.4, -.5, .12]])
    ball(body, cream, x, y, z, r, r, r);
}

export function zelda(body, head, id) {
  face(head, makeZelda(), "Zelda face", 1.28, -.03, -.09);
  vest(body, id, deepTeal, teal);
  ball(body, tan, 0, -.56, .27, .26, .2, .2);
  for (const [r, w, c] of [[.395, .062, deepTeal], [.4, .043, teal]]) {
    const collar = ring(body, c, 0, -.4, .02, r, w);
    collar.rotation.x = PI / 2 - .2;
  }
  const bone = cyl(body, gold, 0, -.53, .47, .085, .03, "z");
  bone.rotation.x += -.15;
  line(body, fur, .075, [[0, -1.02, -.4], [0, -.98, -.68], [0, -.8, -.9]]);
  line(body, fur, .052, [[0, -.83, -.88], [0, -.62, -1.0], [0, -.46, -1.02]]);
  ball(body, fur, 0, -.45, -1.02, .054);
}

// Four round toes along the front of a paw.
export function toes(parent, color, x, y, z, size = 1) {
  for (const i of [-1.5, -.5, .5, 1.5])
    ball(parent, color, x + i * .088 * size, y, z - .028 * i * i * size, .064 * size, .078 * size, .095 * size);
}

// A paw closes round the wheel or a blaster like a mitten. A sweatband in
// the driver's colour hides the wrist joint.
export function paw(grip, { glove, trim }) {
  ball(grip, glove, 0, 0, 0, .19, .172, .2);
  toes(grip, glove, 0, .035, .15);
  ball(grip, pad, 0, -.125, .05, .1, .06, .1);
  cyl(grip, glove, 0, -.013, -.15, .165, .115, "z", .178);
  cyl(grip, trim, 0, -.013, -.18, .186, .075, "z");
}

// The hind paw on the ankle of the running rig.
export function hindPaw(ankle, color) {
  ball(ankle, color, 0, -.03, -.02, .2, .165, .22);
  ball(ankle, color, 0, -.075, .15, .2, .108, .24);
  toes(ankle, color, 0, -.095, .345, 1.12);
  ball(ankle, pad, 0, -.155, .08, .12, .032, .15);
}
