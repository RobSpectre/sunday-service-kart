// The aircraft for the desktop game, straight from the browser's models.
// Every file has one level: the far ones are a few thousand triangles in a
// single mesh, and stay readable in Unity to take paint and follow the ground.
import * as T from "three";
import { aircraftModel, airfieldModel, parachuteModel } from "../aircraft-models.js";

export const aircraftFiles = ["aircraft0", "aircraft1", "aircraft0-far", "aircraft1-far",
  "airfield0", "airfield1", "airfield0-far", "airfield1-far", "parachute0"];

export function aircraftArt(id) {
  const [, what, kind, far] = /^([a-z]+)(\d)(-far)?$/.exec(aircraftFiles[id]);
  const make = { aircraft: aircraftModel, airfield: airfieldModel, parachute: level => parachuteModel(level) }[what];
  const root = what === "parachute" ? make(0) : make(+kind, far ? 2 : 0);
  if (!far) return root;
  // Only the big rotor keeps turning in the distance.
  root.traverse(o => { if (o.name !== "rotor") o.name = ""; });
  const flat = new Map();
  root.traverse(o => {
    if (!o.isMesh) return;
    const { color } = o.material, key = color.getHex();
    if (!flat.has(key)) flat.set(key, new T.MeshStandardMaterial({ color, roughness: .5 }));
    o.material = flat.get(key);
  });
  return root;
}
