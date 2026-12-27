namespace SundayServiceKart
{
    public sealed partial class SimRace
    {
        // Whether brake and jump would start the driver's own move right now,
        // by the rule of FirePress. The display asks before it says so. On
        // the road the same two buttons only slow the kart down.
        public static bool StarOpen(SimKart k) => k.StarReady && !k.Running && !k.Crashing && !k.Hopping &&
            k.Air >= SignatureAir && Room(k);
    }
}
