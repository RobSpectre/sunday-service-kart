using System;

namespace SundayServiceKart
{
    public enum MatchMode { Race, Teams, Crown, Battle, TeamBattle }

    // One plan drives scenery, camera and paint occlusion, travel and bot routing.
    // Digits are walkable terrace levels. A jump can skip steps on the way up.
    public sealed class SimArena
    {
        public const int Side = 15, Center = Side*Side/2, Count = Side*Side;
        public const float Tile = 7, Step = .8f;
        public static readonly string[] Names = { "Switchback Foundry", "Cider Orchard", "Neon Freight", "Tidal Courtyard" };
        public static readonly string[] Tips = {
            "Climb the outer ledges or drop into the furnace pit.",
            "Cut between the rows and ambush from the orchard hill.",
            "Weave through the container lanes. Watch the long straight.",
            "Take the four raised islands or sprint down the canals."
        };
        // A half turn mirrors each approach. The last row crosses the middle.
        static readonly string[][] Plans = {
            new[] {
                "6666666666666",
                "66#66543210#6",
                "6#00000000006",
                "6600##0##0006",
                "650#00000#006",
                "640#0#0#0#016",
                "6300000000036"
            },
            new[] {
                "0000000000000",
                "0#00#000#00#0",
                "0000000000000",
                "0#0#00100#0#0",
                "0000012100000",
                "0#001232100#0",
                "0001234321000"
            },
            new[] {
                "0000000000000",
                "00###00#000#0",
                "0000000#0#0#0",
                "0###0###0#000",
                "000000000###0",
                "00##0#0#00000",
                "00000#0#00000"
            },
            new[] {
                "0000000000000",
                "0012300032100",
                "01#3300033#10",
                "0233300033320",
                "033#30003#330",
                "000000#000000",
                "00##00000##00"
            }
        };
        static readonly int[] Spawns = { 22,202,106,118,16,208,28,196,19,205,61,163 };
        static readonly int[] Directions = { 1,-1,Side,-Side };
        readonly int[] levels = new int[Count];
        readonly byte[,] next = new byte[Count,Count];
        public readonly int Index;
        public string Name => Names[Index];
        public float X(int cell) => (cell%Side-Side/2)*Tile;
        public float Z(int cell) => (cell/Side-Side/2)*Tile;
        public bool Wall(int cell) => levels[cell] < 0;
        public float Top(int cell) => Wall(cell) ? (Edge(cell) ? 10 : 7) : levels[cell]*Step;
        public bool Edge(int cell) => cell%Side == 0 || cell%Side == Side-1 || cell/Side == 0 || cell/Side == Side-1;
        // Karts at the compass points, specialty rides near the corners.
        static readonly int[] Pads={37,187,107,117,17,207,27,197};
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
                levels[i] = c == '#' ? -1 : c-'0';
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
