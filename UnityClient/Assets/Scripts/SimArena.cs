using System;

namespace SundayServiceKart
{
    public enum MatchMode { Race, Teams, Crown, Battle, TeamBattle }

    // One plan drives scenery, camera and paint occlusion, travel and bot routing.
    // Digits are walkable terrace levels. A jump can skip steps on the way up.
    public sealed class SimArena
    {
        public const int Side = 17, Center = Side*Side/2, Count = Side*Side;
        public const float Tile = 12, Step = .8f, RoofY = 5.4f;
        public static readonly string[] Names = { "Saltworks Rim", "Cherry Festival", "Midnight Junction", "Regatta Pier" };
        public static readonly string[] Tips = {
            "Drop into the quarry. Jump back onto the rim.",
            "Cut through the market or defend the blossom hill.",
            "Race the tram lines. Duck through the station.",
            "Climb the dry docks or raid the covered pier."
        };
        // Each half-turn gives the opposite player an equal opening run.
        static readonly string[][] Plans = {
            new[] {
                "666666666666666",
                "66#665432106666",
                "66#0000#00000#6",
                "6500#==#0##0006",
                "6400#00000#00#6",
                "6300000##0#1236",
                "62#00#0000#0006",
                "630000#0#000036"
            },
            new[] {
                "000000000000000",
                "0012100000#0000",
                "012#21000#==#00",
                "0012100#0000000",
                "0#0000#001210#0",
                "0==#00123#32100",
                "0#0001234321000",
                "000012343210000"
            },
            new[] {
                "000000000000000",
                "00##00000###000",
                "00##00##0===000",
                "000000##0###000",
                "0#00##000000##0",
                "0#==##00###0##0",
                "0#000000###0000",
                "000#00#0#00#000"
            },
            new[] {
                "000000000000000",
                "00123#000000000",
                "00#3450=00###00",
                "00#4550=0123400",
                "0000000#0#34400",
                "00###0000000000",
                "00===0#00123210",
                "00###00000###00"
            }
        };
        // Nine pairs per arena. Each approach gets the same choices, with
        // the harder hitting markers on exposed ledges and central crossings.
        static readonly int[][] Caches={
            new[]{ 55, 63, 87, 115, 77, 124, 45, 75, 126 },
            new[]{ 54, 63, 105, 82, 111, 124, 114, 127, 142 },
            new[]{ 53, 65, 106, 117, 77, 125, 62, 96, 127 },
            new[]{ 55, 65, 88, 115, 76, 123, 97, 74, 142 }
        };
        public int Cache(int index)=>Caches[Index][index];
        static readonly int[] Spawns = { 25,263,137,151,18,270,32,256,21,267,69,219 };
        static readonly int[] Directions = { 1,-1,Side,-Side };
        // '=' marks a sheltered ground-level passage. Keep it in the
        // navigation graph but obstruct shots from above.
        readonly bool[] roofs = new bool[Count];
        public bool Roof(int cell) => roofs[cell];
        readonly int[] levels = new int[Count];
        readonly byte[,] next = new byte[Count,Count];
        public readonly int Index;
        public string Name => Names[Index];
        public float X(int cell) => (cell%Side-Side/2)*Tile;
        public float Z(int cell) => (cell/Side-Side/2)*Tile;
        public bool Wall(int cell) => levels[cell] < 0;
        public float Top(int cell) => Wall(cell) ? (Edge(cell) ? (Index==0?6.4f:1.6f) : 7) : levels[cell]*Step;
        public bool Edge(int cell) => cell%Side == 0 || cell%Side == Side-1 || cell/Side == 0 || cell/Side == Side-1;
        // Karts at the compass points, specialty rides near the corners.
        static readonly int[] Pads={42,246,138,150,19,269,31,257};
        public int KartPad(int index)=>Pads[index];
        public int Spawn(int slot) => Spawns[slot%Spawns.Length];
        public int NextCell(int from,int goal) => next[from,goal];
        static int Axis(float v) => Math.Max(0,Math.Min(Side-1,(int)Math.Floor(v/Tile+Side*.5f)));
        public int Cell(float x,float z) => Axis(z)*Side+Axis(x);
        public float Floor(float x,float z) => Top(Cell(x,z));

        public SimArena(int index)
        {
            if (index < 0 || index >= Plans.Length) throw new ArgumentOutOfRangeException(nameof(index));
            Index = index;
            for (int i=0;i<Count;i++)
            {
                int j = Math.Min(i,Count-1-i);
                char c = Edge(i) ? '#' : Plans[index][j/Side-1][j%Side-1];
                roofs[i] = c=='=';
                levels[i] = c == '#' ? -1 : roofs[i] ? 0 : c-'0';
            }
            // Flood from each destination. Steps work in both directions,
            // but the shortcut off a ledge is one way.
            var queue = new int[Count];
            for (int goal=0;goal<Count;goal++)
            {
                if (Wall(goal)) continue;
                int tail=1;
                queue[0]=goal;
                next[goal,goal]=(byte)goal;
                for (int head=0;head<tail;head++)
                {
                    int cell=queue[head];
                    foreach (int offset in Directions)
                    {
                        int n=cell+offset;
                        if (Wall(n) || levels[cell]-levels[n]>1 || next[n,goal]!=0) continue;
                        next[n,goal]=(byte)cell;
                        queue[tail++]=n;
                    }
                }
                if (next[Center,goal]==0 || goal==Center && Array.Exists(Spawns,i=>next[i,goal]==0))
                    throw new InvalidOperationException("Unreachable arena tile "+goal+" in "+Name);
            }
        }

        // Keep enough room for a shoulder or a wheel. A neighbouring stair
        // mustn't stop the centre crossing the seam into the next step.
        public bool Fits(float x,float z,float y,float radius,float oldX,float oldZ)
        {
            for (int row=Axis(z-radius);row<=Axis(z+radius);row++)
            for (int col=Axis(x-radius);col<=Axis(x+radius);col++)
            {
                int cell=row*Side+col;
                if (Wall(cell)) return false;
                if (Top(cell)<=y+Step+.01f) continue;
                // After a drop, the back of a slow kart can still overlap the
                // ledge. Let it slide free, without letting it climb back up.
                float before=Math.Max(Math.Abs(X(cell)-oldX),Math.Abs(Z(cell)-oldZ));
                float after=Math.Max(Math.Abs(X(cell)-x),Math.Abs(Z(cell)-z));
                if (before>=Tile/2+radius || after<before || after<Tile/2) return false;
            }
            return true;
        }
    }
}
