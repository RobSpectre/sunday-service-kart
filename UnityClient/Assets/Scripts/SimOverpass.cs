using System;

namespace SundayServiceKart
{
    // Suzuka crosses itself. Both roads share the same ground in XZ, so
    // every query on the plan also asks which level the caller stands on.
    public sealed partial class SimRace
    {
        public const int Monaco = 22, Spa = 23, Shanghai = 24, Suzuka = 25, Interlagos = 26;
        public static bool GrandPrix(int course) => course >= Monaco && course <= Interlagos;

        // A slab this far above the caller belongs to the upper road.
        const float DeckReach = 1.3f;

        public bool OnDeck(float station) => Track.DeckHalf > 0 &&
            Math.Abs(Gap(station-Track.DeckCenter)) < Track.DeckHalf;

        bool Overhead(Edge edge,float station,float level)
        {
            if (edge.Line != 0 || !OnDeck(station)) return false;
            return float.IsNaN(level) || level < Sample(station).Y-DeckReach;
        }

        // The base of a jump, a walk or a drive, never the height of the leap.
        static float Level(SimKart k) => k.Y-k.Height;
    }
}
