// Menus and the pause overlay share an accessible two-state button. Only
// the owner changes how the preference is saved or applied to the live kart.
export function assistToggle(button, seat, enabled, change, prefix = "") {
  const refresh = () => {
    button.setAttribute("aria-pressed", String(enabled));
    button.setAttribute("aria-label", `P${seat + 1} steering assist`);
    button.textContent = prefix + "Steering assist " + (enabled ? "on" : "off");
  };
  button.type = "button";
  button.classList.add("assist-switch");
  button.onclick = () => {
    enabled = !enabled;
    refresh();
    change(seat, enabled);
  };
  refresh();
}
