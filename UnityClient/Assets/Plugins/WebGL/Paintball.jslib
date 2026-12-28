// Unity owns one connection for all seats on this device. Keep the queues
// on that socket so callbacks from a previous room cannot reach a new one.
mergeInto(LibraryManager.library, {
  KartConnect: function(address) {
    try {
      var socket = new WebSocket(UTF8ToString(address));
      Module.kartRoom = socket;
      socket.packets = [];
      socket.pending = [];
      var timer = setTimeout(function() { socket.close(); }, 90000);
      socket.onopen = function() {
        clearTimeout(timer);
        socket.pending.forEach(function(data) { socket.send(data); });
        socket.pending.length = 0;
      };
      socket.onclose = function() { clearTimeout(timer); };
      socket.onmessage = function(event) {
        if (typeof event.data !== 'string' || event.data.length > 4096 || socket.packets.length >= 3600) {
          socket.close();
          return;
        }
        socket.packets.push(event.data);
      };
      return 1;
    } catch (error) { return 0; }
  },
  KartSend: function(data) {
    var socket = Module.kartRoom;
    if (!socket || socket.readyState > 1 || socket.pending.length >= 256 || socket.bufferedAmount > 262144)
      return 0;
    if (socket.readyState === 0) socket.pending.push(UTF8ToString(data));
    else socket.send(UTF8ToString(data));
    return 1;
  },
  KartReceive: function() {
    var socket = Module.kartRoom;
    if (!socket.packets.length && socket.readyState < 2) return 0;
    var data = socket.packets.shift() || '{"type":"error","message":"Connection lost. Please rejoin the room."}';
    var size = lengthBytesUTF8(data) + 1;
    var ptr = _malloc(size);
    stringToUTF8(data, ptr, size);
    return ptr; // freed by IL2CPP string marshalling
  },
  KartDisconnect: function() {
    if (Module.kartRoom) Module.kartRoom.close();
    Module.kartRoom = null;
  }
});
