// Bake the dogs' rigid joints and stride into the desktop game.
// The race shares each dog across all cameras.
import { writeFileSync } from "node:fs";
import { Color } from "three";
import { makeAda, adaSize, makeZelda, zeldaStride, dogSpeed, zeldaSize } from "../sharon-animals.js";

export function exportZelda(file) {
  exportDog(file, makeZelda(), zeldaSize);
}

export function exportAda(file) {
  exportDog(file, makeAda(), adaSize);
}

function exportDog(file, dog, size) {
  const parts = [];
  dog.root.traverse(o => { if (o.isMesh) parts.push(o); });
  const frames = 6 * 24;
  const data = [parts.length, frames, zeldaStride*24/size, dogSpeed, size];
  const tint = new Color();
  for (const part of parts) {
    const {attributes, index} = part.geometry;
    data.push(parts.indexOf(part.parent), attributes.position.count, index.count);
    for (let i=0;i<attributes.position.count;i++) {
      tint.fromBufferAttribute(attributes.color,i).convertLinearToSRGB();
      const n = 3*i;
      for (const attr of [attributes.position, attributes.normal])
        data.push(attr.array[n],attr.array[n+1],attr.array[n+2]);
      data.push(tint.r,tint.g,tint.b);
    }
    for (const i of index.array) data.push(i);
  }
  function pose(frame) {
    dog.animate((frame+24)/(24*zeldaStride));
    return parts.map(o => [o.position.clone(),o.quaternion.clone(),o.scale.clone()]);
  }
  for (let f=0;f<frames;f++) {
    // Blend the ear, blink and tail phases back to the beginning over half a stride.
    const joints=pose(f);
    if (f>=frames-12) {
      const end=pose(f-frames), blend=(f-frames+12)/12;
      joints.forEach(([p,q,s],i)=>{
        p.lerp(end[i][0],blend);
        q.slerp(end[i][1],blend);
        s.lerp(end[i][2],blend);
      });
    }
    for (const [p,q,s] of joints) data.push(...p.toArray(),...q.toArray(),...s.toArray());
  }
  if (!data.every(Number.isFinite)) throw Error("Invalid dog pose");
  const bytes=Buffer.alloc(data.length*4);
  data.forEach((value,index)=>bytes.writeFloatLE(value,index*4));
  writeFileSync(file,bytes);
  dog.dispose();
}
