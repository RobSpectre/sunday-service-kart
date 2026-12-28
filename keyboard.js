// Each layout maps physical keys to the existing game actions. Controller
// events already carry actions and bypass this translation.
const rows = [
  ["Accelerate / run", "KeyW", "ArrowUp"],
  ["Brake / reverse", "KeyS", "ArrowDown"],
  ["Steer left", "KeyA", "ArrowLeft"],
  ["Steer right", "KeyD", "ArrowRight"],
  ["Jump / drift", "Space", "ShiftRight"],
  ["Use item / fire", "ControlLeft", "Enter"],
  ["Drop / throw", "KeyX", "Semicolon"],
  ["Look back", "KeyQ", "Slash"],
  ["Exit / enter kart", "KeyE", "Comma"],
  ["Reset", "KeyR", "Backspace"],
  ["Change camera", "KeyV", "Period"],
  ["Slide on foot", "KeyC", "Quote"],
  ["Roll on foot", "KeyG", "BracketLeft"],
];
const storage = "paintball-keyboard-v1";
const defaults = rows.flatMap(row => row.slice(1));
const valid = code => typeof code === "string" && /^(Key[A-Z]|Digit\d|Arrow(Up|Left|Down|Right)|Numpad\d|Shift(Right|Left)|Control(Right|Left)|Space|Enter|Backspace|Delete|Quote|Comma|Slash|Bracket(Right|Left)|Period|Semicolon|Minus|Equal|Backquote|Backslash|Insert|Home|End|PageUp|PageDown)$/.test(code) && !["KeyM","KeyP"].includes(code);
let keys = defaults.slice();
try {
  const saved = JSON.parse(localStorage.getItem(storage));
  if (Array.isArray(saved) && saved.length === keys.length && saved.every(valid) &&
      new Set(saved).size === keys.length) keys = saved;
} catch { /* Private storage can be unavailable in a downloaded game. */ }

const names = { ArrowUp:"↑", ArrowDown:"↓", ArrowLeft:"←", ArrowRight:"→",
  ControlLeft:"L Ctrl", ControlRight:"R Ctrl", ShiftLeft:"L Shift", ShiftRight:"R Shift",
  BracketLeft:"[", BracketRight:"]", Quote:"'", Semicolon:";", Period:".", Slash:"/", Comma:"," };
const name = code => names[code] ?? code.replace(/^(Key|Digit)/,"");
export const keyName = code => name(keys[defaults.indexOf(code)] ?? code);

export function physicalKey(code, split = false) {
  const slot = keys.indexOf(code);
  if (slot < 0) {
    if (code === "ShiftLeft") return code;
    if (code === "Insert" && keys[defaults.indexOf("Quote")] === "Quote") return split ? code : "Slide";
    return "";
  }
  const action = defaults[slot];
  if (action === "ControlLeft") return "KeyF";
  if (split || slot % 2 === 0) return action;
  return ({Enter:"KeyF",ShiftRight:"Space",Semicolon:"KeyX",Quote:"Slide",BracketLeft:"Roll",
    Slash:"KeyQ",Comma:"KeyE",Period:"KeyV",Backspace:"KeyR"})[action] ?? action;
}

export function closeKeys() {
  document.querySelector("#bindings")?.close?.();
}
export function openKeys(changed = () => {}) {
  const panel = document.createElement("dialog");
  panel.id = "bindings";
  panel.setAttribute("aria-labelledby","bind-title");
  panel.innerHTML = '<h2 id="bind-title">Rebind keys</h2><section><b>Action</b><b>Keyboard 1</b><b>Keyboard 2</b></section>' +
    '<p role="status">Select a key to change it. Esc cancels. P pauses and M mutes music.</p>' +
    '<footer><button>Reset both</button><button>Done</button></footer>';
  const list = panel.querySelector("section"), tip = panel.querySelector("p");
  const [reset,done] = panel.querySelectorAll("footer button");
  let selected = -1, confirm = false;
  const buttons = [];
  function paint(message) {
    tip.textContent = message;
    reset.textContent = confirm ? "Confirm reset" : "Reset both";
    buttons.forEach((button,i) => {
      button.textContent = selected === i ? "Press a key" : name(keys[i]);
      button.setAttribute("aria-pressed", String(selected === i));
      button.setAttribute("aria-label", rows[i>>1][0]+", keyboard "+(1+i%2)+", "+button.textContent);
      button.classList.toggle("changed",keys[i] !== defaults[i]);
    });
  }
  function save() {
    confirm = false;
    selected = -1;
    try {
      localStorage.setItem(storage,JSON.stringify(keys));
      paint("Saved on this device");
    } catch { paint("Changed for this session. Storage is unavailable."); }
    changed();
  }
  for (const [title] of rows) {
    const label = document.createElement("span");
    label.textContent = title;
    list.append(label);
    for(let c=0;c<2;c++) {
      const i = buttons.length, button = document.createElement("button");
      button.onclick = () => {
        confirm = false;
        selected = i;
        paint("Press a key for "+title+" or Esc to cancel");
      };
      buttons.push(button);
      list.append(button);
    }
  }
  function listen(e) {
    if (!panel.open) return;
    if (selected < 0) {
      if (["Tab","Escape","Space","Enter"].includes(e.code)) return;
      const i=buttons.indexOf(document.activeElement);
      const step={ArrowLeft:-1,ArrowRight:1,ArrowDown:2,ArrowUp:-2}[e.code];
      if (step && i>=0) buttons[(i+step+buttons.length)%buttons.length].focus();
    }
    e.stopImmediatePropagation();
    e.preventDefault();
    if(selected < 0 || e.repeat) return;
    if(e.code==="Escape"){selected=-1;return paint("Change cancelled");}
    if(!valid(e.code)) return paint("Reserved key. Try another or press Esc.");
    const other=keys.indexOf(e.code);
    if(other>=0 && other!==selected)
      return paint("Already used for "+rows[other>>1][0]+" on keyboard "+(1+other%2));
    keys[selected]=e.code;
    save();
  }
  reset.onclick = () => {
    selected=-1;
    if(!confirm){confirm=true;return paint("Select again to reset both keyboards.");}
    keys=defaults.slice();
    save();
  };
  done.onclick = () => panel.close();
  panel.onclose = () => { window.removeEventListener("keydown",listen,true); panel.remove(); };
  window.addEventListener("keydown",listen,true);
  document.body.append(panel);
  paint(tip.textContent);
  panel.showModal();
}
