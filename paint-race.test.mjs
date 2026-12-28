// Run the browser race and both local split cameras without a server or GPU.
import assert from "node:assert/strict";
import { Group, Vector3 } from "three";
import { chaseDirection, displayPose, rememberPose } from "./motion.js";
import { play, previewFrames } from "./race.js";
import { vehicle, names, classHandling, MPS_PER_MPH } from "./models.js";
import { drive } from "./dynamics.js";
import { speedLimit, progressSpeed, turboSpeed } from "./driving.js";
import { karts, kick } from "./kart-ratings.js";
import { resetKart, startKart } from "./kart-party.js";
import { cloudCarnival } from "./catalog.js";
import { aimBits, readAim, pressureBits, readPressure } from "./foot-aim.js";

const panels = [];
function element() {
  const children = [], selectors = new Map();
  return {
    children, dataset: {}, style: { setProperty() {} }, isConnected: true,
    classList: { add() {}, remove() {}, toggle() {} },
    setAttribute() {}, remove() { this.isConnected = false; },
    querySelector(selector) {
      if (selector === "#map") return null;
      if (!selectors.has(selector)) selectors.set(selector, element());
      return selectors.get(selector);
    },
    append(child) {
      if (child.className === "paint-panel") panels.push(child);
      children.push(child);
    },
    getContext() {
      // Only the panorama needs a raster context in this simulation.
      const ctx = { clearRect() {}, stroke() {}, beginPath() {}, arc() {}, fill() {} };
      if (this.width === 4096) Object.assign(ctx, {
        ellipse() {}, lineTo() {}, moveTo() {}, fillRect() {},
        createLinearGradient: () => ({ addColorStop() {} }),
      });
      return ctx;
    },
  };
}
let frame, now = 0;
Object.defineProperty(performance, "now", { value: () => now });
Object.assign(globalThis, {
  innerWidth: 1000, innerHeight: 640, devicePixelRatio: 1,
  Path2D: class { lineTo() {} closePath() {} },
  requestAnimationFrame(fn) { frame = fn; return 1; },
  cancelAnimationFrame() {},
  document: { ...element(), createElement: element, querySelectorAll: () => [] },
  window: new EventTarget(),
});
const models = names.map((_, id) => vehicle(id));
function key(code, type = "keydown") {
  window.dispatchEvent(Object.assign(new Event(type, { cancelable: true }), { code }));
}
function tap(code) {
  key(code);
  key(code, "keyup");
}
const renderer = {
  shadowMap: { enabled: false },
  render() {}, setViewport() {}, setScissor() {}, setScissorTest() {},
  getViewport() {}, getScissor() {}, getScissorTest() { return false; },
  getSize(out) { out.set(1000, 640); },
};

function lap(hz, split) {
  panels.length = 0;
  const game = play({
    renderer, models, where: cloudCarnival, who: 6,
    split: split ? { drivers: [6,7], devices: ["wasd", "arrows"], controls: () => "" } : undefined,
    plan: null, random: () => .25, shade: new Group(), beep() {},
  });
  assert.equal(panels.length, split ? 2 : 1);

  function run(seconds) {
    for (let i = 0; i < Math.round(hz * seconds); i++) frame(now += 1000/hz);
  }
  const hint = i => panels[i].children[3].textContent;
  if (split) key("ArrowDown");
  tap("KeyE");
  run(previewFrames / 60 + 3.1);
  assert.match(hint(0), /Exit/, "A countdown tap does not dismount");
  key("KeyE");
  key("KeyD");
  run(.15);
  key("KeyD", "keyup");
  key("KeyE", "keyup");
  assert.doesNotMatch(hint(0), /Exit/, "Held E triggers only once across ticks");
  if (split) {
    assert.match(hint(0), /Take Gavin/);
    tap("KeyE");
    run(.1);
    assert.match(hint(0), /Exit/);
    assert.doesNotMatch(hint(1), /Exit/);
    assert.equal(panels[0].children[2].title, "Gavin's kart");
    run(1.6);
    assert.match(hint(1), /Exit/, "Displaced driver receives a spare");
    tap("Comma");
    run(.1);
    assert.doesNotMatch(hint(1), /Exit/);
    tap("Backspace");
    key("ArrowDown", "keyup");
    run(.1);
    assert.match(hint(1), /Exit/);
  } else {
    panels[0].children[3].onclick();
    run(.1);
    assert.match(hint(0), /Exit/, "Touch can re-enter");
  }
  const result = panels.map(panel => panel.children.map(child => [child.textContent, child.title]));
  game.dispose();
  return result;
}

// Check real movement and kart changes, including the costume vehicles.
let previous = 0;
for (const [cc, scale, launch, turn, brake] of [[50,.578,.75,1,1], [100,.85,1,1,1], [200,1.02,1.14,1.18,1.16]]) {
  const stats = classHandling(cc);
  assert.equal(stats[2][0], karts[2].mph * MPS_PER_MPH * scale);
  const [top, accel, steer, brakes, grass] = stats[6];
  // Racer 6 drives the Pacifica.
  const own = karts[5];
  assert.deepEqual([accel, steer, brakes], [own.launch*launch, own.steer*turn, own.brakes*brake]);
  assert.ok(Math.abs(grass - top*(1 - own.dirt)) < 1e-9);
  const r = { id: 6, v: 0, x: 0, lateral: 0, classScale: scale, topSpeed: top };
  startKart(r);
  let distance = 0;
  for (let tick = 0; tick < 600; tick++) {
    drive(r, tick/60, 1/60, true, false, speedLimit(r, tick/60, top, grass), accel, brakes);
    distance += progressSpeed(r, 0)/60;
  }
  assert.equal(r.v, top);
  assert.ok(distance > previous);
  previous = distance;
  assert.ok(Math.abs(turboSpeed(r, 59) - top - 20*scale*kick(r)) < 1e-9);
  r.onFoot = true;
  r.kart.id = 2;
  resetKart(r, 12);
  assert.equal(r.topSpeed, stats[2][0]);
}
lap(60, false);
assert.deepEqual(lap(20, true), lap(120, true));

{
  const buttons = ["ArrowUp","ArrowDown","KeyQ"].map(key => ({
    dataset:{key}, setPointerCapture() {},
  }));
  document.querySelectorAll = selector => selector === "[data-key]" ? buttons : [];
  let speed, facing;
  const game = play({
    renderer: { ...renderer, render(scene, cam) { facing = cam.getWorldDirection(new Vector3()); } },
    models, where: cloudCarnival, who: 6, plan: null, random: () => .25,
    shade: new Group(), beep() {}, engine(v) { speed = v; },
  });
  const run = n => { for (let i=0;i<n;i++) frame(now += 100); };
  run(previewFrames / 6 + 32);
  assert.equal(speed, 0, "No automatic gas at GO");
  const before = facing;
  buttons[2].onpointerdown({pointerId:3});
  run(1);
  assert.ok(before.dot(facing) < 0);
  buttons[2].onpointerup();
  run(1);
  assert.ok(before.dot(facing) > .99);
  buttons[0].onpointerdown({pointerId:1});
  run(6);
  const top = speed;
  assert.ok(top > 0);
  buttons[0].onpointercancel();
  run(2);
  assert.ok(speed > 0 && speed < top, "Releasing gas coasts");
  buttons[1].onpointerdown({pointerId:2});
  key("KeyW");
  run(6);
  assert.equal(speed, 0, "Brake wins over gas");
  buttons[1].onlostpointercapture();
  run(2);
  assert.ok(speed > 0);
  key("KeyW","keyup");
  game.dispose();
  document.querySelectorAll = () => [];
}

{
  const game = play({
    renderer, models, where:cloudCarnival, who:6, plan:null, random:()=>.25,
    split:{ drivers:[6,7], devices:["wasd","arrows"], controls:()=>"" },
    shade:new Group(), beep() {},
  });
  const panes = document.querySelector("#race").children.findLast(el=>el.className==="sv-deck").children;
  key("KeyW");
  for (let i=0;i<previewFrames / 6 + 10;i++) frame(now+=100);
  key("ArrowUp");
  for (let i=0;i<21;i++) frame(now+=100);
  assert.equal(panes[0].querySelector(".sv-pedal").textContent,"");
  assert.equal(panes[1].querySelector(".sv-pedal").textContent,"Rocket start!");
  key("KeyW","keyup");
  key("ArrowUp","keyup");
  game.dispose();
}

// Exercise the actual 60 Hz grid, including the last tick on each light.
for (const [first, cancel, expectBoost] of [[59,0,false],[60,0,true],[119,0,true],
    [120,0,false],[60,130,false],[60,180,false],[181,0,false]]) {
  const queue = Array.from({length:180}, (_,i) => [i+1 >= first && i+1 !== cancel ? 1 : 0]);
  queue.unshift(...Array.from({length: previewFrames}, () => [0]));
  let speed, rocket;
  const game = play({
    renderer, models, where: cloudCarnival, who: 6, grid: [6,7,8,9,1,2],
    network: { grid: [6], seed: 42, queue, input() {} },
    plan: null, random: () => .25, shade: new Group(), beep() {},
    engine(v, drift, boost) { speed = v; rocket = boost; },
  });
  for (let i = 0; i < 6 && queue.length; i++) frame(now += 100);
  assert.equal(queue.length, 0);
  assert.equal(rocket, expectBoost, "Grid tick " + first + " release " + cancel);
  assert.equal(speed > 0, first <= 180 && cancel !== 180);
  game.dispose();
}
{
  const r = {d:0,x:0,travel:0,height:0,heading:0,exploring:{x:0,z:0,yaw:Math.PI-.003}};
  const chase = new Vector3(0,0,1);
  for (let i=0; i<120; i++) {
    rememberPose(r);
    r.exploring.yaw *= -1;
    const yaw = displayPose(r,.5).exploring.yaw;
    assert.ok(Math.cos(yaw) < -.999);
    chaseDirection(chase, new Vector3(Math.sin(yaw),0,Math.cos(yaw)),1/60);
    assert.ok(chase.z < -.999, "No camera spin when facing against traffic");
  }
}
// Reproduce a remote player's stick aim without a socket. The extra bits
// must never leak into steering, a jump, or the compatibility signal.
assert.equal(readPressure(pressureBits(91, false)),91/255);
for (let i = 0; i < 1024; i++) {
  const bits = aimBits(i * Math.PI / 512) | 1 << 23 | pressureBits(91, true) | 4;
  assert.ok(bits >= 0 && bits < 2**31);
  assert.equal(bits & (1 << 14), 0);
  assert.equal(readPressure(bits, true), 11 / 31);
  assert.equal(readAim(bits), i * Math.PI / 512);
}
{
  const queue = Array.from({length: 192 + previewFrames}, (_, i) => {
    const tick = i - previewFrames;
    const board = tick === 184 ? 32 << 5 : 0;
    return [board, board | (1 << 14) | aimBits(-Math.PI / 2) | pressureBits(64, true) | 8];
  });
  let packet, scene;
  const canvas = new EventTarget();
  const game = play({
    renderer: { ...renderer, domElement: canvas, render(s) { scene = s; } },
    cc: 50, network: { cc: 200, grid: [6,7], seed: 42, queue, input(bits) { packet = bits; } },
    grid: [6,7,8,9,1,2], models, where: cloudCarnival, who: 6,
    plan: null, random: () => .25, shade: new Group(), beep() {},
  });
  for (let i = 0; i < 6; i++) frame(now += 100);
  assert.match(document.querySelector("#hud").innerHTML, /200cc/, "Room speed overrides local choice");
  const riders = [];
  scene.traverse(o => { if (o.name === "rider") riders.push(o.parent); });
  assert.equal(riders[1].rotation.y, -Math.PI * 1.5, "Remote player aims left while moving right");
  canvas.dispatchEvent(Object.assign(new Event("pointermove"), {clientX: 765, clientY: 392}));
  key("KeyS");
  frame(now += 20);
  assert.ok(Math.sin(readAim(packet)) > .9, "Mouse controls the outgoing heading");
  assert.equal(packet & 31, 2, "Independent backward movement");
  assert.equal(packet & (1 << 14), 0);
  game.dispose();
}
console.log("Solo, touch, split kart swaps, spare recovery and fixed-tick input passed.");
