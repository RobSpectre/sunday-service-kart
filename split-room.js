import { venues } from "./catalog.js";

const ids = [0, 1, 2, 3, 4, 5];

// One connection per seat keeps the existing relay and ordinary online players
// compatible. The first seat is the host when creating a room.
export function joinSplit({
  url,
  drivers = [undefined],
  code = "",
  where,
  onLobby,
  onStart,
  onError,
  onClose,
}) {
  const choices = [...drivers];
  if (!choices.length || choices.length > 4)
    throw new RangeError("Choose one to four local players.");
  const invite = (code || "").trim().toUpperCase();
  const seats = [];
  let closed = false,
    connected = false,
    timeout,
    round;

  function close() {
    if (closed) return;
    closed = true;
    clearTimeout(timeout);
    if (round) round.done = true;
    for (const { socket } of seats) socket.close();
  }
  function fail(message, notify = onError) {
    if (closed) return;
    close();
    notify?.(message);
  }
  function disconnect() {
    const message = "Connection lost. Check the room server and try again.";
    fail(message, connected ? onClose : onError);
  }
  function send(message, index = 0) {
    if (closed) return;
    const all = message.type === "loaded" || message.type === "back";
    if (message.type === "back" && round) round.done = true;
    const json = JSON.stringify(message);
    for (const seat of all ? seats : [seats[index]])
      if (seat?.socket.readyState === 1) seat.socket.send(json);
  }

  // Claim each choice before opening the next seat. A taken driver is never
  // acknowledged by the relay, so fall back to its automatic assignment.
  // Avoid using the next player's choice if there's another free driver.
  function assign(index, lobby) {
    const { drivers, who } = lobby;
    const seat = seats[index];
    let id = choices[index];
    if (!ids.includes(id) || id === who) return true;
    if (drivers.includes(id)) {
      const later = choices.slice(index + 1);
      if (!later.includes(who)) return true;
      id = ids.find((n) => !drivers.includes(n) && !later.includes(n));
      if (id === undefined) return true;
    }
    if (seat.pending !== id) {
      seat.pending = id;
      send({ type: "driver", id }, index);
    }
    return false;
  }

  function lobby(index, data) {
    const seat = seats[index];
    seat.lobby = data;
    seat.started = false;
    if (!seat.ready) {
      if (data.drivers.length + choices.length - index - 1 > ids.length)
        return fail("Not enough room for all local players.");
      if (!assign(index, data)) return;
      seat.ready = true;
      if (seats.length < choices.length) return openSeat();
    }
    // Each socket receives a copy of the roster with its own 'who'. Do not
    // combine different revisions when joins or driver swaps arrive together.
    if (
      seats.length !== choices.length ||
      !seats.every(
        (p) =>
          p.ready &&
          !p.started &&
          p.lobby.where === data.where &&
          p.lobby.drivers.join() === data.drivers.join(),
      )
    )
      return;
    connected = true;
    clearTimeout(timeout);
    if (round) round.done = true;
    round = null;
    const localIds = seats.map((p) => p.lobby.who);
    onLobby?.({
      ...seats[0].lobby,
      localIds,
      host: localIds[0] === data.drivers[0],
    });
  }

  function start(index, data) {
    // A remote host can press Start while the remaining sockets are joining.
    // Release any partial group so the relay can advance without waiting on it.
    if (seats.length < choices.length)
      return fail("Race started before all local players could join.");
    // The server may already have accepted everyone but closed driver
    // selection before the last preference was honored. Its roster wins.
    seats[index].ready = seats[index].started = true;
    if (!seats.every((p) => p.started)) return;
    clearTimeout(timeout);
    connected = true;
    const { where, who } = seats[0].lobby;
    const localIds = seats.map((p) => p.lobby.who);
    round = {
      ...data,
      where,
      who,
      localIds,
      queue: [],
      running: false,
      done: false,
      send,
    };
    onStart?.(round);
  }

  function openSeat() {
    const index = seats.length;
    let socket;
    try {
      socket = new WebSocket(url);
    } catch {
      return disconnect();
    }
    seats.push({ socket });
    clearTimeout(timeout);
    timeout = setTimeout(() => fail("Room connection timed out."), 20_000);
    socket.onerror = socket.onclose = disconnect;
    socket.onopen = () => {
      if (index || invite)
        send({ type: "join", code: invite || seats[0].lobby.code }, index);
      else {
        send({ type: "create" });
        if (Number.isInteger(where) && where > 0 && where < venues.length)
          send({ type: "course", id: where });
      }
    };
    socket.onmessage = (event) => {
      if (closed) return;
      // Every player gets the same tick. Parse only the lead copy.
      if (index && event.data[0] === "[") return;
      let data;
      try {
        data = JSON.parse(event.data);
      } catch {
        return fail("Invalid response from the room server.");
      }
      if (Array.isArray(data)) {
        if (!index && round && !round.done) {
          round.running = true;
          round.queue.push(data);
        }
      } else if (data.type === "error") fail(data.message);
      else if (data.type === "lobby") lobby(index, data);
      else if (data.type === "start") start(index, data);
    };
  }

  queueMicrotask(() => {
    if (!closed) openSeat();
  });
  return { send, close };
}
