import assert from "node:assert/strict";
import { lapPace, gapText } from "./lap-pace.js";
import { read, save } from "./championship.js";
import { lapKey, hasCrown, recordStars, loadProfile, setClass } from "./party-profile.js";
import { firstBuild } from "./block-party.js";
import { placePals, startPals, meetPal, pawRadius } from "./high-five.js";
import { steerKart, boost } from "./driving.js";
import { kartRig } from "./kart-rig.js";
import { names, vehicle, startingGrid } from "./models.js";
import { MeshStandardMaterial } from "three";
import { rememberPose, displayPose } from "./motion.js";

assert.equal(loadProfile().cc, 50);
for (const bad of [0, -1, "200", 150, null]) {
  save("party.cc", bad);
  assert.equal(loadProfile().cc, 50);
}
setClass(100);
assert.equal(loadProfile().cc, 100);
assert.equal(lapKey(3,firstBuild), "party.race3.3.123123");
setClass(200);
assert.equal(loadProfile().cc, 200);
setClass(50);
const key=lapKey(3,firstBuild);
recordStars(3,[{stars:6,highFives:2},{stars:5,highFives:3}]);
assert.equal(hasCrown(3),false);
recordStars(3,[{stars:4,highFives:0},{stars:6,highFives:3}]);
assert.equal(hasCrown(3),true);
assert.equal(hasCrown(2),false);
for (const bad of [-1, null, Infinity, "34", {}, 0, 86401]) {
  save(key, bad);
  assert.equal(lapPace(key).best, null);
}
let lap=lapPace(key);
const play = (times) => times.map((time,i)=>lap.check((i+1)/4,time));
assert.deepEqual(play([11,23,31]),[undefined,undefined,undefined]);
lap.finish(43);
for (const cc of [100,200]) {
  const other=lapPace(lapKey(3,firstBuild,cc));
  assert.equal(other.best,null);
  assert.equal(other.check(.25,8),undefined);
  other.finish(cc === 100 ? 40 : 35);
}
assert.equal(lapPace(lapKey(3,firstBuild,100)).best,40);
assert.equal(lapPace(lapKey(3,firstBuild,200)).best,35);
assert.equal(lapPace(lapKey(3,null)).best,null);
assert.equal(lapPace(lapKey(3,[1,0,1,0,1,0])).best,null);
lap=lapPace(key);
assert.equal(lap.best,43);
assert.equal(lap.check(.23,9),undefined);
assert.deepEqual(play([10,23,36]),[-1,0,5]);
lap.finish(44);
assert.deepEqual(read(key+".pace"),[11,23,31,43]);
lap=lapPace(key);
play([9,20,30]);
lap.finish(42);
assert.deepEqual(read(key+".pace"),[9,20,30,42]);
assert.equal(gapText(-.381),"0.38s ahead!");
assert.equal(gapText(-.381,true),"0.38s faster!");
assert.equal(gapText(.01),"0.01s to best");
for (const bad of [[8,14,25,44],[8,7,13,42],[NaN,11,22,42],null]) {
  save(key+".pace",bad);
  lap=lapPace(key);
  assert.deepEqual(play([10,21,29]),[undefined,undefined,undefined]);
}

assert.deepEqual(placePals({stations:[]},0),[]);
const pals = [{d:100,friend:2,x:4.3},{d:200,friend:0,x:-4.3}];
const kart = (extra={}) => {
  const r={x:4.3,d:101,v:24,boost:0,height:0,...extra};
  startPals(r,pals);
  return r;
};
for (const values of [{x:0},{height:5},{cut:{}},{x:4.31+pawRadius},{finished:1}]) {
  const r=kart(values);
  meetPal(r,99,3);
  assert.equal(r.highFives,0);
}
const a=kart(), b=kart();
meetPal(a,99,3);
assert.equal(a.fiveName,"Sprig");
assert.equal(a.highFives,1);
assert.equal(b.highFives,0);
meetPal(a,99,4);
assert.equal(a.highFives,1);
meetPal(b,42,3);
assert.equal(b.highFives,0);
const parked=kart({braking:true,v:0});
boost(parked,3,54,1,5);
assert.equal(parked.v,0);
for (const steer of [10,14,16]) {
  const s={turn:0,v:76,x:0};
  for(let tick=0;tick<24;tick++)steerKart(s,1/60,1,0,steer,false,true);
  assert.ok(s.lateral>0);
  for(let tick=0;tick<5;tick++)steerKart(s,1/60,-1,0,steer,false,true);
  assert.ok(s.lateral<0,"A quick correction must reverse within five ticks");
}
const guests=new Set();
// A 120 Hz presenter sees two distinct poses per physics tick. Changing
// cameras or crossing a shortcut must never write to the race coordinates.
const runner={d:120,x:1,cut:null,travel:120,height:0,heading:0};
rememberPose(runner);
Object.assign(runner,{d:121,x:1.2,travel:121,height:.4,heading:.1});
assert.equal(displayPose(runner,0).d,120);
assert.equal(displayPose(runner,.5).d,120.5);
assert.equal(displayPose(runner,.5).height,.2);
assert.equal(displayPose(runner,1).x,1.2);
assert.equal(runner.d,121);
runner.cut={};
assert.equal(displayPose(runner,.25).d,121);
rememberPose(runner);
runner.d+=42;
assert.equal(displayPose(runner,.5).d,163);
for (let i=0;i<6;i++) {
  const grid=startingGrid([6,8],i);
  assert.equal(new Set(grid).size,6);
  assert.deepEqual(grid.slice(0,2),[6,8]);
  assert.ok([6,7,8,9].every(id=>grid.includes(id)));
  guests.add(grid[4]);
}
assert.equal(guests.size,6);
const paint=new MeshStandardMaterial({vertexColors:true});
globalThis.document = {createElement:()=>({getContext:()=>({})})};
let full=0,light=0;
for(let id=0;id<names.length;id++) {
  const model=vehicle(id);
  for(const reduced of [false,true]) {
    const {m,head}=kartRig(model,id,paint,reduced);
    assert.ok(head.parent===m);
    m.traverse(o=>{
      if(!o.isMesh)return;
      const {index,attributes}=o.geometry;
      assert.equal(index.count%3,0);
      assert.ok(index.array.every(i=>i<attributes.position.count));
      if(o.material===paint)assert.equal(attributes.color.count,attributes.position.count);
      if(o.material.map)assert.ok(attributes.uv);
      if(reduced)light+=index.count/3;
      else full+=index.count/3;
      o.geometry.dispose();
    });
  }
}
assert.ok(light<full);
console.log("Lap splits, high fives, driver grids, steering and kart meshes passed.",full,"→",light,"triangles");
