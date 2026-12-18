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

// Local Z runs across each river. Rendering, relief and off-road recovery
// share one width and the same pair of street indices for each channel.
export const channels = {
  14: { ...eastRiver, crossings: [0, 8], crest: [30, 27], radius: 460, tint: 0x348eb0 },
  15: { ...eastRiver, bank: 122, crossings: [0, 5], crest: [8, 6], radius: 214, tint: 0x2c8d9b },
  16: { ...eastRiver, bank: 122, crossings: [0, 7], crest: [7, 14], radius: 232, tint: 0x5965aa },
  17: { ...eastRiver, bank: 122, crossings: [0, 7], crest: [5, 8], radius: 205, tint: 0x2b8e97 },
};

export function riverSurface(world, { bank, end, tint }) {
  const sheet = new T.PlaneGeometry(2 * end, 2 * bank, 192, 56);
  sheet.rotateX(-Math.PI / 2);
  const { position, uv } = sheet.attributes;
  for (let i = 0; i < position.count; i++) uv.setXY(i, position.getX(i) / 23, position.getZ(i) / 31);
  const water = new T.Mesh(
    sheet,
    new T.MeshBasicMaterial({
      color: tint,
      map: surface("water"),
      side: T.DoubleSide,
    }),
  );
  water.position.y = -2.15;
  world.add(water);
}
