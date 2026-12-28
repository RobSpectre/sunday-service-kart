using System;
using System.Linq;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SundayServiceKart;

// The room client is plain sockets and JSON, so it runs here without Unity.
namespace UnityEngine
{
    static class JsonUtility
    {
        static readonly JsonSerializerOptions options = new JsonSerializerOptions { IncludeFields = true };
        public static T FromJson<T>(string json) => JsonSerializer.Deserialize<T>(json,options);
        public static string ToJson(object data) => JsonSerializer.Serialize(data,data.GetType(),options);
    }
}

namespace SundayServiceKart
{
    static class ServiceKart { internal const string RoomPath = "/room"; }
    static class Controls { public const int Edges = (255 << 5) | SimRace.RearThrow; }
}

static partial class SimulationTests
{
    static void RoomTests()
    {
        string[] script = {
            "{'type':'lobby','code':'123456','host':false,'hostId':6,'drivers':[6,7],'localIds':[7],'where':3,'cc':50}",
            "{'type':'start','seed':4000000000,'host':false,'hostId':6,'grid':[6,7],'localIds':[7],'vehicles':[0,1],'layout':[],'where':3,'cc':50}",
            "{'type':'tick','frame':0,'inputs':[1,1]}",
            "{'type':'host','host':true,'hostId':7}",
            "{'type':'tick','frame':1,'inputs':[-1,1]}",
            "{'type':'lobby','code':'123456','host':true,'hostId':7,'drivers':[7],'localIds':[7],'where':3,'cc':50}"
        };
        int port = 0;
        HttpListener server = null;
        for (int tries = 0; server == null; tries++)
        {
            port = 20000 + (Environment.ProcessId + tries*997) % 30000;
            var http = new HttpListener();
            http.Prefixes.Add("http://127.0.0.1:"+port+"/");
            try { http.Start(); server = http; }
            catch (HttpListenerException) { if (tries > 20) throw; }
        }
        var serving = Task.Run(async () =>
        {
            var socket = (await (await server.GetContextAsync()).AcceptWebSocketAsync(null)).WebSocket;
            var hello = new byte[2048];
            await socket.ReceiveAsync(new ArraySegment<byte>(hello),CancellationToken.None);
            foreach (string line in script)
                await socket.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(line.Replace('\'','"'))),
                    WebSocketMessageType.Text,true,CancellationToken.None);
        });
        using (var room = new NativeRoom())
        {
            room.Connect("ws://127.0.0.1:"+port,"123456",new[] { 7 },3,50,new[] { 1 },new int[0]);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            foreach (string line in script)
            {
                NativeRoom.Message m;
                while (!room.TryRead(out m) && clock.Elapsed.TotalSeconds < 10) Thread.Sleep(2);
                if (m == null || line.IndexOf("'"+m.type+"'",StringComparison.Ordinal) < 0)
                    throw new Exception("The room lost a friend after the host left: "+(m?.message ?? m?.type));
                if (m.type == "host" && !(m.host && m.hostId == 7)) throw new Exception("Wrong new host");
            }
        }
        serving.Wait();
        server.Abort();
        Console.WriteLine("Room client: a friend races on when the host leaves");
    }
}
