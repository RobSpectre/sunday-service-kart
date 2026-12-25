import { names } from "./models.js";
import { localVenues } from "./catalog.js";

const $ = selector => document.querySelector(selector);
// During the countdown, only the throttle matters. Opposed steering directions
// plus a reserved pressure identify updated players without a server upgrade.
// Pulse the pressure in case the first message preceded the last loaded seat.
const readySignal = 0xaa << 15 | 12;
const signalMask = 0xfe << 15 | 12;
export function onlineMenu({show, who, where, image, plan, start, clear}) {
  const dialog = $("dialog");
  function menu() {
    show("Online", `<p>Race as <b>${names[who]}</b> with up to five friends. Everyone needs the browser edition.</p>
      <p>Create a room on ${localVenues[where]} or enter a friend's code.</p>
      <input class="room-code" aria-label="Room code" inputmode="numeric" maxlength="6" placeholder="6 digits" autocomplete="off">`,
      {Back:()=>{}, "Create room":()=>connect(""), Join:()=>connect(code.value)});
    const code = $(".room-code"), join = $("dialog footer").lastChild;
    join.disabled = true;
    code.oninput = () => {
      code.value = code.value.replace(/[^0-9]/g,"");
      join.disabled = code.value.length !== 6;
    };
    code.onkeydown = e => { if (e.key==="Enter") {e.preventDefault();join.click();} };
  }
  function connect(code) {
    let socket, stopped = false, timer, race;
    function send(type, fields={}) {
      if (socket?.readyState===1) socket.send(JSON.stringify({type,...fields}));
    }
    function leave() {
      stopped = true;
      clearTimeout(timer);
      socket?.close();
      dialog.close();
      clear();
    }
    function error(text) {
      if (stopped) return;
      leave();
      show("Pit stop","<p></p>", {Back:()=>{}, "Try again":menu});
      $("dialog p").textContent = text;
    }
    function waiting() {
      show("Waiting for friends", "<p>Everyone can return to the room after the lap.</p>", {Leave:leave});
      send("back");
      clear();
    }
    function receive({data}) {
      if (stopped) return;
      const m = JSON.parse(data);
      if (m.type==="error") return error(m.message);
      if ((m.type==="start" || m.type==="lobby") && !localVenues[m.where])
        return error("That course needs another edition. Create a new room.");
      if (m.type==="lobby") {
        clearTimeout(timer);
        if (race) {race=null;clear();}
        dialog.close();
        const buttons = {Leave:leave};
        if (m.host && m.devices>1) buttons["Start race"]=()=>send("start");
        show("Room "+m.code,`<p>Share the six digits with your friends.</p>
          <div class="room-grid">${m.drivers.map(id=>`<div><img alt="" src="${image("Driver",id)}">${names[id]}${id===m.localIds[0]?" ★":""}</div>`).join("")}</div>
          <p>${localVenues[m.where]} · ${m.drivers.length} / 6 drivers</p>
          <p>${m.devices<2?"Waiting for another device…":m.host?"Start when everyone is here.":"Waiting for the host to start…"}</p>`, buttons);
      } else if (m.type==="start") {
        dialog.close();
        const queue=[];
        let seed=m.seed, frame=0, last=-1, compatible=0;
        race={...m, queue, leave, waiting, peanutEnabled:false, ready(){send("loaded");},
          active:()=>!!race && !stopped,
          random(){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296;},
          input(bits) {
            if (frame<48) bits=(bits & ~((255<<15)|12)) | readySignal | ((frame>>3 & 1)<<15);
            if (last!==bits) send("input",{inputs:[bits]});
            last=bits & ~((1023^64)<<5);
          },
          tick(packet) {
            if (packet.frame!==frame++ || packet.inputs.length!==m.grid.length || queue.length>=3600)
              return error("The race went out of sync. Please rejoin.");
            if (frame<=120) {
              for (const [i,bits] of packet.inputs.entries())
                if (bits>=0 && (bits & signalMask)===readySignal) compatible |= 1<<i;
              race.peanutEnabled = compatible === (1<<m.grid.length)-1;
            }
            queue.push(packet.inputs);
          }};
        start(race);
      } else if (m.type==="tick") race?.tick(m);
    }
    show("Connecting…","<p>The room server may take a minute to wake up.</p>",{Cancel:leave});
    const url=location.hostname==="localhost" || location.hostname==="127.0.0.1" ?
      (location.protocol==="https:"?"wss://":"ws://")+location.host : "wss://sunday-service-kart.onrender.com";
    try {
      socket=new WebSocket(url+"/paintball-web-v1");
      timer=setTimeout(()=>error("Server unavailable. Try again in a minute."),90000);
      socket.onopen=()=>send(code?"join":"create",{code,drivers:[who],vehicles:[who],where,layout:plan??[]});
      socket.onmessage=receive;
      socket.onclose=()=>error("Connection lost. Please rejoin between laps.");
    } catch { error("Could not reach the room server."); }
  }
  menu();
}
