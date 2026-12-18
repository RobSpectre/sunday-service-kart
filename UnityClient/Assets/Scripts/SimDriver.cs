namespace SundayServiceKart
{
    // The profile belongs to the person, including after a kart swap.
    // A light pilot launches faster. A heavy pilot brakes more firmly,
    // leaves a turn with less slip and gives up less ground in contact.
    public struct SimDriver
    {
        public readonly float Width, Height, Depth, Launch, Turn, Brake, Grip, Inertia;
        public readonly string Name;
        SimDriver(string name, float width, float height, float depth, float load)
        {
            Name = name;
            Width = width;
            Height = height;
            Depth = depth;
            Launch = 1 - .048f * load;
            Turn = 1 - .023f * load;
            Brake = 1 + .056f * load;
            Grip = 1 + .086f * load;
            Inertia = 1 + .145f * load;
        }

        static readonly SimDriver[] Profiles = {
            new SimDriver("Broad",    1.09f,  1.03f, 1.075f,  .61f),
            new SimDriver("Lean",      .96f,  1.06f,  .94f,  -.16f),
            new SimDriver("Heavy",    1.16f,  1.13f, 1.12f,  1f),
            new SimDriver("Light",     .91f,   .96f,  .93f,  -.61f),
            new SimDriver("Stocky",   1.04f,   .99f, 1.03f,   .16f),
            new SimDriver("Feather",   .84f,   .87f,  .88f, -1f)
        };
        public static SimDriver For(int id) => Profiles[id];
    }
    public sealed partial class SimKart
    {
        public SimDriver Driver => SimDriver.For(Id);
    }
}
