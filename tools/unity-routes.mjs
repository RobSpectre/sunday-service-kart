// Bake the same three-dimensional racing lines and pad locations used by the browser.
import { writeFileSync, mkdirSync, copyFileSync, readdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { courseCurve } from '../routes.js';
import { relief, roadSections } from './unity-relief.js';
import { ribbon } from './unity-art-roads.js';
import { terrainTiles } from '../terrain.js';
import { bridges } from '../elevation.js';
import { riverChannel } from '../river.js';
import { eastRiver } from '../east-river.js';
import { bankGeometry } from '../track-worlds.js';
import { desktopVenues as venues, desktopCircuits as circuits, desktopCups as cups,
  padLength, padLane } from '../catalog.js';
import { names, cars, handling, colors, MPS_PER_MPH } from '../models.js';
import { palettes } from '../lighting-presets.js';
import assert from 'node:assert/strict';
process.chdir(fileURLToPath(new URL('../',import.meta.url)));
const root='UnityClient/Assets/';
const routeDir=root+'StreamingAssets/Routes/';
const assets=root+'Resources/Ported/';
mkdirSync(routeDir,{recursive:true});
mkdirSync(assets,{recursive:true});
function round(n) {assert(Number.isFinite(n));return +n.toFixed(4)}

// A sequence of quads in Unity XZ coordinates. Take the actual widened
// waterfront mesh edges, including strips that wrap across the start line.
function waterQuads(route,id) {
  const quads=[];
  if (id === 14) {
    const {bank, end} = eastRiver;
    // SimExploration.RoadEdge keeps the bridge decks dry above this quad.
    return [-end, -bank, end, -bank, end, bank, -end, bank];
  }
  for(const st of route.streets) {
    if(!st.water) continue;
    const mesh=bankGeometry(route,st,id,ribbon);
    const p=mesh.getAttribute('position'), stride=mesh.userData.rowSize;
    const vertex=i=>[p.getX(i),-p.getZ(i)];
    assert.equal(p.count%stride,0);
    // At a sharp bend the two rows can cross before reaching the far bank.
    // Split only those folded quads and retain the original triangle diagonal.
    function band(i,j) {
      const a=vertex(i), b=vertex(j), c=vertex(j+stride), d=vertex(i+stride);
      const side=([x,z])=>(d[0]-b[0])*(z-b[1])-(d[1]-b[1])*(x-b[0]);
      if(j>i+1 && side(a)*side(c)>0) {
        const m=Math.floor((i+j)/2);
        band(i,m);
        band(m,j);
      } else quads.push(...b,...c,...d,...a);
    }
    for(let i=0;i<p.count-stride;i+=stride) band(i,i+stride-1);
    mesh.dispose();
  }
  if(bridges[id]) {
    const {pos,side,f,bed,level,rows}=riverChannel(route,bridges[id]);
    // Water extends underneath the sloping banks. Intersect each row with
    // the riverbed so dry land beside the bridge stays walkable.
    const edges=rows.map(({u,middle,span})=>[-1,1].map(sign=>{
      function point(offset) {
        const v=middle+sign*offset;
        return [pos.x+u*side.x+v*f.x,pos.z+u*side.z+v*f.z];
      }
      let lo=0, hi=span;
      for(let i=0;i<12;i++) {
        const mid=(lo+hi)/2, [x,z]=point(mid);
        if(bed(x,z,route.height(x,z)-.16)<level) lo=mid;
        else hi=mid;
      }
      const [x,z]=point(lo);
      return [x,-z];
    }));
    for(let i=1;i<edges.length;i++)
      quads.push(...edges[i-1][0],...edges[i-1][1],...edges[i][1],...edges[i][0]);
  }
  return quads.map(round);
}

for(const [id,name] of venues.entries()){
  const r=relief(courseCurve(id),id);
  function path(start,end,cut=null) {
    const steps=Math.ceil((end-start)/(3*(cut?.ratio??1)));
    return Array.from({length:steps+1},(_,j)=>{
      const {pos,side}=r.frame(start+(end-start)*j/steps,0,cut);
      // Sample both edges of the native road. Banking is not symmetric at
      // the crown of a hill, so one cross-slope alone would bury the wheels.
      const width=cut?4.25:9;
      const edge=x=>round(r.height(pos.x+side.x*x,pos.z+side.z*x));
      return {X:round(pos.x),Y:round(pos.y),Z:round(-pos.z),LeftY:edge(-width),RightY:edge(width)};
    });
  }
  const Path=path(0,r.length);
  assert.deepEqual(Path[0],Path.at(-1));
  const Cuts=r.cuts.map(c=>({Start:round(c.start),End:round(c.end),Lane:c.lane,Path:path(c.start,c.end,c)}));
  const Walls=r.walls.map(w=>({Start:round(w.start),End:round(w.end),Side:w.side}));
  const Pads=[];
  // courses.js places the gate 45m into the first full sector for the expansion tracks.
  for(const [j,st] of r.streets.entries()){
    const front=!j && id>=4?-st.start-45:0;
    const len=st.end-st.start-front;
    for(let t=!id&&!j?15:60;t<len-65;t+=182)
      Pads.push({D:round(st.start+front+t),X:0,Size:0,Type:0});
    for(let u=0;u<len-182;u+=182){
      const d=st.start+front+(!id&&!j?39:84)+u;
      const rail=(j+u/182)%2===0 && len-u>210;
      const Size=padLength(d,rail,r.cuts,id,j);
      if(!Size) continue;
      Pads.push({D:round(d),X:padLane(id,j,u/182,rail),Size,Type:rail?2:1});
    }
  }
  assert.equal(Cuts.length,2);
  assert(Pads.some(p=>p.Type===0)&&Pads.some(p=>p.Type===2));
  const Surfaces=roadSections(id,r).map(([start,end,,,Grip],i,sections)=>{
    assert(start >= (sections[i-1]?.[1] ?? 0) && end > start && end <= r.length && Grip > 0 && Grip <= 1);
    return {Start:round(start),End:round(end),Grip};
  });
  const xs=Path.map(p=>p.X), zs=Path.map(p=>p.Z);
  const GroundX=Math.floor(Math.min(...xs))-410, GroundZ=Math.floor(Math.min(...zs))-410;
  const GroundColumns=1+Math.ceil((Math.max(...xs)+410-GroundX)/12);
  const GroundRows=1+Math.ceil((Math.max(...zs)+410-GroundZ)/12);
  const Terrain=[];
  for(let row=0;row<GroundRows;row++)
    for(let x=0;x<GroundColumns;x++) Terrain.push(+r.height(GroundX+12*x,-GroundZ-12*row).toFixed(3));
  const GroundTiles=[],Water=waterQuads(r,id);
  terrainTiles(r,(x,z,size)=>{
    assert.equal(size,128);
    // Mirroring Z for Unity flips each tile about its far edge.
    GroundTiles.push(x,-z-1);
  });
  assert(GroundTiles.length>0);
  assert.equal(Water.length>0,id===14||!!bridges[id]||r.streets.some(st=>st.water));
  const result={Id:id,Length:round(r.length),CrossSlope:true,Path,Cuts,Walls,Pads,Surfaces,
    GroundX,GroundZ,GroundColumns,GroundRows,Terrain,GroundTiles,Water};
  writeFileSync(routeDir+id+'.json',JSON.stringify(result));
  console.log(name,Math.round(r.length)+' m',Cuts.length+' shortcuts',Pads.length+' pads');
}
const Menu={
  Drivers:names.map((Name,i)=>({Name,Car:cars[i],Color:colors[i],Mph:Math.round(handling[i][0]/MPS_PER_MPH),Trait:handling[i][5]})),
  Courses:circuits.map(({id,name,cup})=>({Name:name,Cup:cup,Sky:palettes[id].sky,Zenith:palettes[id].zenith,Sun:palettes[id].sun,Night:palettes[id].night})),
  Cups:cups.map(c=>({Name:c.name,Tracks:c.tracks})),
};
writeFileSync(assets+'Catalog.json',JSON.stringify(Menu));
for(const folder of ['soundtrack','temperance']){
  mkdirSync(assets+folder,{recursive:true});
  for(const file of readdirSync(folder).filter(f=>f.endsWith('.mp3')))
    copyFileSync(folder+'/'+file, assets+folder+'/'+file);
}
for (const file of ['intro.mp3','announcer.mp3']) copyFileSync(file,assets+file);
copyFileSync('public/credits.txt',root+'StreamingAssets/credits.txt');
