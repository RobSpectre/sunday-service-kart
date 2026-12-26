import { names } from "./models.js";
import { localVenues } from "./catalog.js";
import { defaultCC, engineClass } from "./engine-class.js";
import { gridSize } from "./starting-grid.js";

const $ = selector => document.querySelector(selector);
// The shared relay preserves bit 14 as a one-tick action. Older clients
// ignore it. Signal on the first server tick, even if drawing is stalled.
const readySignal = 1<<14;
export function onlineMenu({show, who, where, raceSetup, cc = defaultCC, image, plan, start, clear}) {
  const dialog = $("dialog");
  function menu() {
    show("Online", `<p>Race as <b>${names[who]}</b> with up to eleven friends. Everyone needs the browser edition.</p>
      <p>Choose an engine and course for your room or join a friend’s three-lap race.</p>
      <input class="room-code" aria-label="Room code" inputmode="numeric" maxlength="6" placeholder="6 digits" autocomplete="off">`,
      {Back:()=>{}, "Create room":()=>raceSetup((course, speed)=>{
        where = course;
        cc = speed;
        connect("");
      }, "Open room", menu), Join:()=>connect(code.value)});
    const code = $(".room-code"), join = $("dialog footer").lastChild;
    join.disabled = true;
    code.oninput = () => {
      code.value = code.value.replace(/[^0-9]/g,"");
      join.disabled = code.value.length !== 6;
    };
    code.onkeydown = e => { if (e.key==="Enter") {e.preventDefault();join.click();} };
  }
  function connect(code) {
    let socket, stopped = false, timer, race, roomRole;
    const hosting=()=>roomRole.host ? "You're the host." : names[roomRole.hostId]+" is hosting.";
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
      show("Waiting for friends", `<p class="host-status">${hosting()}</p><p>Everyone can return to the room after the race.</p>`, {Leave:leave});
      send("back");
      clear();
    }
    function receive({data}) {
      if (stopped) return;
      const m = JSON.parse(data);
      if (m.type==="error") return error(m.message);
      if (m.type==="host" || m.type==="start" || m.type==="lobby") roomRole=m;
      if (m.type==="host") {
        if (race) Object.assign(race,{host:m.host,hostId:m.hostId});
        const status=dialog.querySelector(".host-status");
        if (status) status.textContent=hosting();
        return;
      }
      if ((m.type==="start" || m.type==="lobby") && !localVenues[m.where])
        return error("That course needs another edition. Create a new room.");
      if ((m.type==="start" || m.type==="lobby") && !engineClass(m.cc))
        return error("That engine class is unavailable. Create a new room.");
      if (m.type==="lobby") {
        clearTimeout(timer);
        if (race) {race=null;clear();}
        dialog.close();
        const buttons = {Leave:leave};
        if (m.host) buttons["Start race"]=()=>send("start");
        show("Room "+m.code,`<p>Share the six digits with your friends.</p>
          <div class="room-grid${m.drivers.length>6 ? " full" : ""}">${m.drivers.map(id=>`<div><img alt="" src="${image("Driver",id)}">${names[id]}${id===m.localIds[0]?" ★":""}</div>`).join("")}</div>
          <p>${localVenues[m.where]} · <b>${m.cc}cc</b> · ${m.drivers.length} / ${gridSize} drivers</p>
          <p>${hosting()} ${m.host?"Start when everyone is here.":"Waiting for the start…"}</p>`, buttons);
      } else if (m.type==="start") {
        dialog.close();
        const queue=[];
        let seed=m.seed, frame=0, last=-1, compatible=0, finished=false;
        race={...m, queue, leave, waiting, peanutEnabled:false, ready(){send("loaded");},
          hosting,
          // Results can stay up for a long time while friends pick a
          // rematch. Never accumulate simulation ticks behind the podium.
          finish(){finished=true;queue.length=0;},
          active:()=>!!race && !stopped,
          random(){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296;},
          input(bits) {
            if (last!==bits) send("input",{inputs:[bits]});
            last=bits & ~((1023^64)<<5);
          },
          tick(packet) {
            if (finished) return;
            if (packet.frame!==frame++ || packet.inputs.length!==m.grid.length || queue.length>=3600)
              return error("The race went out of sync. Please rejoin.");
            if (frame===1) send("input",{inputs:[Math.max(0,last)|readySignal]});
            if (frame<=480) {
              for (const [i,bits] of packet.inputs.entries())
                if (bits>=0 && (bits & readySignal)) compatible |= 1<<i;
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
      socket=new WebSocket(url+"/paintball-web-v5");
      timer=setTimeout(()=>error("Server unavailable. Try again in a minute."),90000);
      socket.onopen=()=>send(code?"join":"create",{code,drivers:[who],vehicles:[who],where,layout:plan??[],...(code?{}:{cc})});
      socket.onmessage=receive;
      socket.onclose=()=>error("Connection lost. Please rejoin between races.");
    } catch { error("Could not reach the room server."); }
  }
  menu();
}
