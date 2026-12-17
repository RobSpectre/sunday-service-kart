import * as T from "three";
import { surface } from "./detail.js";

// The East River is shared by two crossings. The elevation field is the
// driving surface across both decks. Carve only the terrain beneath them.
export const eastRiver = {
  bank: 280,
  end: 1152,
  bed(x, z, ground) {
    const t = T.MathUtils.smoothstep(Math.abs(z), this.bank - 4, this.bank + 5);
    return T.MathUtils.lerp(-9, ground, t);
  },
};

export function riverSurface(world) {
  const { bank, end } = eastRiver;
  const sheet = new T.PlaneGeometry(2 * end, 2 * bank, 192, 56);
  sheet.rotateX(-Math.PI / 2);
  const { position, uv } = sheet.attributes;
  for (let i = 0; i < position.count; i++) uv.setXY(i, position.getX(i) / 23, position.getZ(i) / 31);
  const water = new T.Mesh(
    sheet,
    new T.MeshBasicMaterial({
      color: 0x348eb0,
      map: surface("water"),
      side: T.DoubleSide,
    }),
  );
  water.position.y = -2.15;
  world.add(water);
}
