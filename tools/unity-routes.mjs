// Bake the same three-dimensional racing lines and pad locations used by the browser.
import { writeFileSync, mkdirSync, copyFileSync, readdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { courseCurve } from '../routes.js';
import { relief, roadSections } from './unity-relief.js';
import { venues, circuits, cups } from '../catalog.js';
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
      const Size=rail?37:7;
      if(r.cuts.some(c=>d+Size>c.start-15&&d<c.start+15)) continue;
      Pads.push({D:round(d),X:rail?4:-2,Size,Type:rail?2:1});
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
  const result={Id:id,Length:round(r.length),CrossSlope:true,Path,Cuts,Walls,Pads,Surfaces,
    GroundX,GroundZ,GroundColumns,GroundRows,Terrain};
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
