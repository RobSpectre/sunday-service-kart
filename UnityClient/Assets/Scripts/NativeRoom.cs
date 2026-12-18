using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace SundayServiceKart
{
    // One device owns one socket, including all of its split-screen seats.
    // Connect once, drain TryRead from Update, then Dispose when leaving.
    public sealed class NativeRoom : IDisposable
    {
        [Serializable] public sealed class Message
        {
            public string type, code, message;
            public int[] drivers, localIds, grid, inputs, vehicles, stages, setups, orders;
            public int cc, where, frame, rocketSeat;
            public uint seed;
            public bool host, grand;
            public int round;
        }

        [Serializable] sealed class Request
        {
            public string type, code;
            public int[] drivers, inputs, balances, orders, prizes, coinWinnings;
            public int cc, where, index, id, stage, dir, setup, vehicle;
            public bool protectedRocket, grand, ready;
        }

        readonly ConcurrentQueue<Message> incoming = new ConcurrentQueue<Message>();
        readonly ConcurrentQueue<byte[]> outgoing = new ConcurrentQueue<byte[]>();
        readonly SemaphoreSlim ready = new SemaphoreSlim(0);
        readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        readonly object gate = new object();
        int[] held;
        bool stopped;

        public void Connect(string url, string code, int[] drivers, int where, int cc, int[] balances)
        {
            if (stopped || held != null) throw new InvalidOperationException("Create a new room connection.");
            if (drivers == null || drivers.Length < 1 || drivers.Length > 4)
            {
                Stop("Choose one to four local drivers.");
                return;
            }
            if (!Uri.TryCreate(url, UriKind.Absolute, out var address) ||
                (address.Scheme != "http" && address.Scheme != "https" &&
                 address.Scheme != "ws" && address.Scheme != "wss"))
            {
                Stop("Enter a valid multiplayer server address.");
                return;
            }

            var endpoint = new UriBuilder(address)
            {
                Scheme = address.Scheme == "https" || address.Scheme == "wss" ? "wss" : "ws",
                Path = ServiceKart.RoomPath, Query = "", Fragment = ""
            };
            held = new int[drivers.Length];
            code = (code ?? "").Trim().ToUpperInvariant();
            Send(new Request
            {
                type = code.Length == 0 ? "create" : "join",
                code = code, drivers = drivers, where = where, cc = cc, balances = balances
            });
            // Socket I/O must continue answering pings and receiving ordered
            // ticks even while Unity is paused or the window is unfocused.
            _ = Task.Run(() => Run(endpoint.Uri));
        }

        public bool TryRead(out Message message)
        {
            if (!incoming.TryDequeue(out message)) return false;
            if (message.type == "start") Array.Clear(held, 0, held.Length);
            return true;
        }

        public void Course(int id, bool grand, int cc) => Send(new Request { type = "course", id = id, grand = grand, cc = cc });
        public void Pick(string action, int seat, int step, int direction, bool safe, int vehicle, int setup) =>
            Send(new Request { type = action, index = seat, stage = step, dir = direction, protectedRocket = safe, vehicle = vehicle, setup = setup });
        public void StartRace() => Send(new Request { type = "start" });
        public void Loaded() => Send(new Request { type = "loaded" });
        public void Buy(int[] orders, bool ready) => Send(new Request { type = "buy", orders = orders, ready = ready });
        public void Back(bool safe, int[] prizes, int[] coinWinnings) =>
            Send(new Request { type = "back", protectedRocket = safe, prizes = prizes, coinWinnings = coinWinnings });
        public void Dispose() => Stop(null);

        // Outgoing inputs are in localIds order. The server remaps these
        // into grid order for one simulation step per network tick.
        public void Input(int[] packedLocalInputs)
        {
            if (held == null || packedLocalInputs.Length != held.Length)
                throw new ArgumentException("One input per local driver is required.");
            bool changed = false;
            for (int i = 0; i < held.Length; i++)
            {
                int packed = packedLocalInputs[i];
                changed |= packed != held[i];
                // Resend action edges even on consecutive frames. Both
                // sticks are held, including a return to centre or keyboard.
                held[i] = packed & ~Controls.Edges(packed);
            }
            if (changed) Send(new Request { type = "input", inputs = packedLocalInputs });
        }

        void Send(Request request)
        {
            lock (gate)
            {
                if (stopped) return;
                if (outgoing.Count >= 256)
                {
                    Stop("The connection fell behind. Please rejoin the room.");
                    return;
                }
                outgoing.Enqueue(Encoding.UTF8.GetBytes(JsonUtility.ToJson(request)));
                ready.Release();
            }
        }

        void Stop(string reason)
        {
            lock (gate)
            {
                if (stopped) return;
                stopped = true;
                if (reason != null) incoming.Enqueue(new Message { type = "error", message = reason });
                lifetime.Cancel();
            }
        }

        async Task Run(Uri address)
        {
            using (var socket = new ClientWebSocket())
            {
                Task writer = null;
                try
                {
                    using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token))
                    {
                        timeout.CancelAfter(TimeSpan.FromSeconds(90));
                        await socket.ConnectAsync(address, timeout.Token);
                    }
                    writer = Write(socket);
                    await Read(socket);
                }
                catch (Exception)
                {
                    Stop(writer == null ? "Could not connect to the desktop room server." :
                        "Connection lost. Please rejoin the room.");
                }
                finally
                {
                    Stop("The room server disconnected.");
                    socket.Abort();
                    if (writer != null) await writer;
                    ready.Dispose();
                    lifetime.Dispose();
                }
            }
        }

        // ClientWebSocket supports exactly one concurrent send and one receive.
        async Task Write(ClientWebSocket socket)
        {
            try
            {
                while (!lifetime.IsCancellationRequested)
                {
                    await ready.WaitAsync(lifetime.Token);
                    if (outgoing.TryDequeue(out var bytes))
                        await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text,
                            true, lifetime.Token);
                }
            }
            catch (Exception) { Stop("Connection lost. Please rejoin the room."); }
        }

        async Task Read(ClientWebSocket socket)
        {
            byte[] buffer = new byte[4096];
            int nextFrame = 0, racers = 0;
            while (!lifetime.IsCancellationRequested)
            {
                int length = 0;
                WebSocketReceiveResult result;
                do
                {
                    if (length == buffer.Length) return;
                    result = await socket.ReceiveAsync(
                        new ArraySegment<byte>(buffer, length, buffer.Length - length), lifetime.Token);
                    if (result.MessageType != WebSocketMessageType.Text) return;
                    length += result.Count;
                } while (!result.EndOfMessage);

                var packet = JsonUtility.FromJson<Message>(Encoding.UTF8.GetString(buffer, 0, length));
                if (packet.type == "error")
                {
                    Stop(packet.message ?? "Unable to join the room.");
                    return;
                }
                if (packet.type == "lobby") racers = 0;
                else if (packet.type == "start")
                {
                    racers = packet.grid.Length;
                    nextFrame = 0;
                }
                else if (packet.type == "tick")
                {
                    if (racers == 0 || packet.frame != nextFrame++ || packet.inputs.Length != racers)
                    {
                        Stop("The race went out of sync. Please rejoin the room.");
                        return;
                    }
                }
                else if (packet.type != "shop" && packet.type != "grid") return;

                // Preserve even a whole suspended race (15 minutes at 120 Hz).
                if (incoming.Count >= 131072)
                {
                    Stop("The race queue filled. Please rejoin the room.");
                    return;
                }
                incoming.Enqueue(packet);
            }
        }
    }
}
