using System;
using System.Collections.Concurrent;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#else
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
#endif
using UnityEngine;

namespace SundayServiceKart
{
    // One device owns one socket, including all of its split-screen seats.
    // Connect once, drain TryRead from Update, then Dispose when leaving.
    public sealed class NativeRoom : IDisposable
    {
        [Serializable] public sealed class Message
        {
            public string type, code, message, ticket;
            public int[] drivers, localIds, grid, inputs, vehicles, layout;
            public int where, mode, arena, cc, frame, devices, hostId;
            public uint seed;
            public bool waiting, host, continuous, gentleBots, selecting, circuit, playersOnly;
            public int pending, round, rounds;
            public int[] rows, points;
            public int next, seconds, fastest, lapMs, carrier;
        }

        [Serializable] sealed class Request
        {
            public string type, code, ticket;
            public bool series, setup, circuit, playersOnly;
            public int[] drivers, inputs, vehicles, layout;
            public int where, mode, arena, cc;
            public uint seed;
        }

        readonly ConcurrentQueue<Message> incoming = new ConcurrentQueue<Message>();
        int nextFrame, racers;
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int KartConnect(string address);
        [DllImport("__Internal")] static extern int KartSend(string data);
        [DllImport("__Internal")] static extern string KartReceive();
        [DllImport("__Internal")] static extern void KartDisconnect();
#else
        readonly ConcurrentQueue<byte[]> outgoing = new ConcurrentQueue<byte[]>();
        readonly SemaphoreSlim ready = new SemaphoreSlim(0);
        readonly CancellationTokenSource lifetime = new CancellationTokenSource();
#endif
        readonly object gate = new object();
        int[] held;
        bool stopped;

        public void Connect(string url, string code, int[] drivers, int where, int cc, int[] vehicles, int[] layout, int mode=0, int arena=0, bool setup=false, string ticket="")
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
#if UNITY_WEBGL && !UNITY_EDITOR
            if (KartConnect(endpoint.Uri.AbsoluteUri) == 0)
            {
                Stop("Could not connect to the room server.");
                return;
            }
#endif
            held = new int[drivers.Length];
            code = (code ?? "").Trim().ToUpperInvariant();
            Send(new Request
            {
                type = code.Length == 0 ? "create" : "join",
                ticket = ticket,
                setup = setup, series = true, code = code, drivers = drivers, where = where, cc = code.Length == 0 ? cc : 0,
                vehicles = vehicles, layout = layout, mode = mode, arena = arena
            });
#if !UNITY_WEBGL || UNITY_EDITOR
            // Socket I/O must continue answering pings and receiving ordered
            // ticks even while Unity is paused or the window is unfocused.
            _ = Task.Run(() => Run(endpoint.Uri));
#endif
        }

        public bool TryRead(out Message message)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!stopped)
            {
                string json = KartReceive();
                if (json != null)
                {
                    try { Receive(json); }
                    catch (Exception) { Stop("Invalid room message. Please rejoin."); }
                }
            }
#endif
            if (!incoming.TryDequeue(out message)) return false;
            if (message.type == "start") Array.Clear(held, 0, held.Length);
            return true;
        }

        public void Course(int where, int cc, int arena, bool playersOnly) => Send(new Request {type="course", where=where, cc=cc, arena=arena, playersOnly=playersOnly});
        public void StartRace() => Send(new Request {type="start"});
        // The seed tells which race is ready. Somebody may leave while others
        // still load, and the host may start again before they are done.
        public void Loaded(uint seed) => Send(new Request {type="loaded", seed=seed});
        public void Ready(int[] drivers, int[] vehicles, int[] layout, int where, int cc, int mode, int arena, bool circuit, bool playersOnly) =>
            Send(new Request {type="ready",drivers=drivers,vehicles=vehicles,layout=layout,where=where,cc=cc,mode=mode,arena=arena,circuit=circuit,playersOnly=playersOnly});

        [Serializable] sealed class Board { public string type="board"; public uint seed; public int frame,carrier; public int[] rows; }
        public void Scores(uint seed,SimRace sim) =>
            Send(new Board {seed=seed,frame=sim.Tick,carrier=sim.Carrier,rows=sim.LiveScores()});

        [Serializable] sealed class Report { public string type="finished"; public uint seed; public int[] rows, laps; }
        public void Finished(uint seed,int[] rows,int[] laps) => Send(new Report {seed=seed,rows=rows,laps=laps});
        public void Back() => Send(new Request {type="back"});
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
                held[i] = packed & ~(Controls.Edges & ~(64<<5));
            }
            if (changed) Send(new Request { type = "input", inputs = packedLocalInputs });
        }

        void Send(object request)
        {
            lock (gate)
            {
                if (stopped) return;
#if UNITY_WEBGL && !UNITY_EDITOR
                if (KartSend(JsonUtility.ToJson(request)) == 0) Stop("Connection lost. Please rejoin the room.");
#else
                if (outgoing.Count >= 256)
                {
                    Stop("The connection fell behind. Please rejoin the room.");
                    return;
                }
                outgoing.Enqueue(Encoding.UTF8.GetBytes(JsonUtility.ToJson(request)));
                ready.Release();
#endif
            }
        }

        void Stop(string reason)
        {
            lock (gate)
            {
                if (stopped) return;
                stopped = true;
                if (reason != null) incoming.Enqueue(new Message { type = "error", message = reason });
#if UNITY_WEBGL && !UNITY_EDITOR
                KartDisconnect();
#else
                lifetime.Cancel();
#endif
            }
        }

#if !UNITY_WEBGL || UNITY_EDITOR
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
                    Stop(writer == null ? "No connection to the rooms. Check the internet and try again." :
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

                Receive(Encoding.UTF8.GetString(buffer, 0, length));
            }
        }
#endif
        void Receive(string json)
        {
            var packet = JsonUtility.FromJson<Message>(json);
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
            else if (packet.type == "history")
            {
                if (racers==0 || packet.frame!=nextFrame || packet.inputs==null || packet.inputs.Length%racers!=0)
                {
                    Stop("Could not recover your race. Please rejoin.");
                    return;
                }
                nextFrame+=packet.inputs.Length/racers;
            }
            else if (packet.type == "tick")
            {
                if (racers == 0 || packet.frame != nextFrame++ || packet.inputs.Length != racers)
                {
                    Stop("The race went out of sync. Please rejoin the room.");
                    return;
                }
            }
            else if (packet.type != "host" && packet.type != "results") return;

            // Bound the queue if the device sleeps during a race.
            if (incoming.Count >= 3600)
            {
                Stop("The race queue filled. Please rejoin the room.");
                return;
            }
            incoming.Enqueue(packet);
        }
    }
}
