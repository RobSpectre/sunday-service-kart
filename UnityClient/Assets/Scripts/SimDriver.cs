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
            Launch = 1 - .068f * load;
            Turn = 1 - .046f * load;
            Brake = 1 + .078f * load;
            Grip = 1 + .108f * load;
            Inertia = 1 + .19f * load;
        }

        static readonly SimDriver[] Profiles = {
            new SimDriver("Broad",    1.14f,  1.02f, 1.075f,  .61f),
            new SimDriver("Lean",      .91f,  1.09f,  .92f,  -.16f),
            new SimDriver("Heavy",    1.21f,  1.15f, 1.16f,  1f),
            new SimDriver("Light",     .91f,   .96f,  .93f,  -.61f),
            new SimDriver("Stocky",   1.09f,   .94f, 1.12f,   .16f),
            new SimDriver("Feather",   .80f,   .85f,  .83f, -1f),
            new SimDriver("Pixel glider", .93f, .93f, .92f, -.5f),
            new SimDriver("Star wizard",  .89f, .91f, .90f, -.5f),
            new SimDriver("Forest scout", .82f, .85f, .85f, -.5f),
            new SimDriver("Neon pilot",   .98f, 1.02f, .98f, -.5f),
            new SimDriver("Fluffy pup",    .86f, .86f, .88f, -.8f),
            new SimDriver("Chocolate Lab", .97f, .91f, .96f, -.2f)
        };
        public const int Ada = 10, Zelda = 11;
        public static SimDriver For(int id) => Profiles[id];
        // Computer drivers bring the kart with their number. The dogs
        // race the rocket and the combine that carry their own paint.
        public static int HomeKart(int id) => id == Ada ? 4 : id == Zelda ? 0 : id;
    }
    public sealed partial class SimKart
    {
        public SimDriver Driver => SimDriver.For(Id);
    }
}
