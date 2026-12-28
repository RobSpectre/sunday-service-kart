import { closeKeys } from "./keyboard.js";
import { names } from "./models.js";
import { localVenues } from "./catalog.js";
import { defaultCC, engineClass } from "./engine-class.js";
import { gridSize } from "./starting-grid.js";

const $ = selector => document.querySelector(selector);
// The shared relay preserves bit 14 as a one-tick action. Older clients
// ignore it. Signal on the first server tick, even if drawing is stalled.
const readySignal = 1<<14;
export function onlineMenu({show, who, where, raceSetup, options, cc = defaultCC, image, plan, start, clear}) {
  const loopback=["localhost","127.0.0.1"].includes(location.hostname);
  const dialog = $("dialog");
  function menu() {
    show("Online", `<p>Race as <b>${names[who]}</b>. Create a browser room or enter a friend’s code.</p>
      <p>Use Join for browser races. Join desktop loads the full game online (about 300 MB).</p>
      <input class="room-code" aria-label="Room code" inputmode="numeric" maxlength="6" placeholder="6 digits" autocomplete="off">`,
      {Back:()=>{}, "Create room":()=>connect(""), "Join desktop":()=>{
        const path=loopback?"/paintball/":"https://robspectre.github.io/sunday-service-kart/paintball/";
        location.assign(path+"#join="+code.value+"&driver="+who);
      }, Join:()=>connect(code.value)});
    const code = $(".room-code"), join = $("dialog footer").lastChild;
    const desktop = join.previousElementSibling;
    desktop.disabled = join.disabled = true;
    code.oninput = () => {
      code.value = code.value.replace(/[^0-9]/g,"");
      desktop.disabled = join.disabled = code.value.length !== 6;
    };
    code.onkeydown = e => { if (e.key==="Enter") {e.preventDefault();join.click();} };
  }
  function connect(code) {
    let socket, stopped = false, timer, race, roomRole, choosing=false, editing=false;
    const ticketKey="paintball-room-ticket";
    let ticket="";
    try {ticket=sessionStorage.getItem(ticketKey) ?? "";} catch {}
    function setup() {
      choosing=true;
      const title="Room "+roomRole.code;
      function choose(circuit) {
        raceSetup((where,cc)=>{
          choosing=false;
          send("ready",{drivers:[who],vehicles:[who],where,cc,arena:0,layout:plan??[],circuit});
        },"Ready",setup,title,circuit);
      }
      show(title,"<p>Share your code now. Choose a starting race or play a full cup for points.</p>",
        {Leave:leave,Race:()=>choose(false),Circuit:()=>choose(true)});
    }
    function settings() {
      editing=true;
      show("Room "+roomRole.code,`<button class="bind-keys">Rebind keys</button>
        <button id="roomAssist"></button><button class="music-level"></button><button class="graphics"></button>`,
        {Done:()=>{editing=false;lobby(roomRole);}});
      options();
    }
    function lobby(m) {
      if (editing || choosing) return;
      dialog.close();
      if (m.selecting && m.host) return setup();
      const buttons={Leave:leave,Options:settings};
      if (m.host && !m.waiting) buttons[m.circuit?"Start circuit":"Start race"]=()=>send("start");
      show("Room "+m.code,`<p>Share the six digits with your friends.</p>
        <div class="room-grid${m.drivers.length>6 ? " full" : ""}">${m.drivers.map(id=>`<div><img alt="" src="${image("Driver",id)}">${names[id]}${id===m.localIds[0]?" ★":""}</div>`).join("")}</div>
        <p>${m.circuit?"Circuit · ":""}${localVenues[m.where]} · <b>${m.cc}cc</b> · ${m.drivers.length} / ${gridSize} drivers</p>
        <p class="host-status">${hosting()} ${m.waiting?"You’re in for the next race.":m.host?"Start when everyone is here.":"Waiting for the start…"}</p>`, buttons);
    }
    const hosting=()=>roomRole.host ? "You're the host." : names[roomRole.hostId]+" is hosting.";
    function send(type, fields={}) {
      if (socket?.readyState===1) socket.send(JSON.stringify({type,...fields}));
    }
    function leave() {
      closeKeys();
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
    function receive({data}) {
      if (stopped) return;
      const m = JSON.parse(data);
      if (m.type==="error") return error(m.message);
      if (m.type==="start" || m.type==="lobby") roomRole=m;
      if (m.type==="host") {
        Object.assign(roomRole,m);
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
        try {sessionStorage.setItem(ticketKey,m.ticket);} catch {}
        lobby(m);
      } else if (m.type==="start") {
        closeKeys();
        editing=choosing=false;
        dialog.close();
        const queue=[];
        let seed=m.seed, frame=0, last=-1, compatible=0, finished=false;
        const current=race={...m, queue, leave, peanutEnabled:false, ready(){send("loaded",{seed:m.seed});},
          hosting,
          // Results can stay up for a long time while friends pick a
          // rematch. Never accumulate simulation ticks behind the podium.
          finish(rows,laps){
            if(finished)return;
            finished=true;
            queue.length=0;
            send("finished",{seed:m.seed,rows,laps});
          },
          active:()=>race===current && !stopped,
          random(){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296;},
          input(bits) {
            if (last!==bits) send("input",{inputs:[bits]});
            last=bits & ~((1023^64)<<5);
          },
          tick(packet) {
            if (finished) return;
            if (packet.frame!==frame++ || packet.inputs.length!==m.grid.length || queue.length>=55000)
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
      } else if (m.type==="results" && race && race.seed===m.seed) {
        race.rows=m.rows;
        race.points=m.points;
        race.fastest=m.fastest;
        race.lapMs=m.lapMs;
        race.nextAt=performance.now()+1000*m.seconds;
      } else if(m.type==="history" && race) {
        const width=race.grid.length;
        for(let i=0;i<m.inputs.length;i+=width)
          race.tick({frame:m.frame+i/width,inputs:m.inputs.slice(i,i+width)});
      } else if (m.type==="tick") race?.tick(m);
    }
    show("Connecting…","<p>The room server may take a minute to wake up.</p>",{Cancel:leave});
    const url=location.hostname==="localhost" || location.hostname==="127.0.0.1" ?
      (location.protocol==="https:"?"wss://":"ws://")+location.host : "wss://sunday-service-kart.onrender.com";
    try {
      socket=new WebSocket(url+"/paintball-web-v9");
      timer=setTimeout(()=>error("Server unavailable. Try again in a minute."),90000);
      socket.onopen=()=>send(code?"join":"create",{code,ticket,series:true,setup:!code,drivers:[who],vehicles:[who],where,layout:plan??[],...(code?{}:{cc})});
      socket.onmessage=receive;
      socket.onclose=()=>error("Connection lost. Rejoin with the same code.");
    } catch { error("Could not reach the room server."); }
  }
  menu();
}
