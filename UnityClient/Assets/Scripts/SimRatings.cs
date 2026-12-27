using System;

namespace SundayServiceKart
{
    // Arcade ratings, not manufacturer figures. Every kart gives something up
    // for what it does best, so the choice is a matter of taste and of course.
    // Karts 0 to 5 are also in the browser game: keep their speed, weight,
    // hang and tag in step with kart-ratings.js. After a change that moves lap
    // times, run the tests with --kart-laps, or --tune-karts for a suggestion.
    public sealed partial class SimRace
    {
        struct Rated
        {
            public readonly int Mph, Brakes;
            public readonly float Launch, Steering, Dirt, Weight, Hang;
            public readonly string Tag;
            public Rated(int mph, float launch, float steering, int brakes, float dirt, float weight, float hang, string tag)
            {
                Mph = mph; Launch = launch; Steering = steering; Brakes = brakes;
                Dirt = dirt; Weight = weight; Hang = hang; Tag = tag;
            }
        }
        // Speed, launch, steering, brakes, share of speed lost on dirt,
        // weight (1 is average), time in the air (1 is average) and tag.
        static readonly Rated[] Garage = {
            new Rated(189, 16,    14,    41,    .02f,  1.35f, .85f,  "Field king"),       // Combine
            new Rated(179, 23,    17,    44,    .06f,  1.04f, 1,     "Rally grip"),       // Outback
            new Rated(196, 18.5f, 9.5f,  41,    .27f,  1.14f, .92f,  "Top speed"),        // E63 AMG
            new Rated(175, 26,    20,    46,    .175f, .9f,   .97f,  "Corner ace"),       // Prius
            new Rated(184, 30,    11,    39,    .195f, .75f,  1.2f,  "Quick launch"),     // New Shepard
            new Rated(184, 21,    16.5f, 47,    .125f, 1.18f, .94f,  "Steady ride"),      // Pacifica
            new Rated(195, 18,    10.5f, 40,    .215f, 1.1f,  1.16f, "Heavy lifter"),     // New Glenn
            new Rated(186, 22.5f, 13,    48,    .08f,  1.25f, .9f,   "Road boss"),        // Explorer Interceptor
            new Rated(188, 27,    10.5f, 41,    .24f,  1.12f, .93f,  "Silent sprinter"),  // Model 3 Plaid
            new Rated(188, 20.5f, 14.5f, 45,    .205f, .98f,  .96f,  "Smooth racer"),     // R8
            new Rated(193, 22,    9.5f,  40,    .185f, 1.02f, .95f,  "Smoke machine"),    // Hoonicorn
            new Rated(178, 23,    19,    44,    .155f, .86f,  1.03f, "Hill climber"),     // Hoonipig
            new Rated(180, 28,    15,    41,    .165f, 1.06f, .98f,  "Electric drifter"), // Hoonitron
            new Rated(181, 22.5f, 16,    42,    .1f,   .88f,  1.18f, "Big air"),          // Airslayer
            new Rated(184, 23.5f, 15,    44,    .09f,  1,     1.14f, "Wagon flyer"),      // Family Huckster
            new Rated(185, 25.5f, 13,    44,    .05f,  .92f,  1.12f, "Dirt jumper"),      // BRATAROO
            new Rated(182, 26,    15,    44,    .075f, .94f,  1.05f, "Rally rocket"),     // Gymkhana Cossie
            new Rated(189, 25,    10,    42,    .08f,  .93f,  1.04f, "Group B beast"),    // S1
            new Rated(176, 25,    19.5f, 45,    .16f,  .8f,   1,     "Light feet"),       // BRZ
            new Rated(188, 19.5f, 14.5f, 46,    .11f,  .97f,  .97f,  "Track veteran"),    // Fairlady Z
            new Rated(190, 21.5f, 11,    46,    .255f, .95f,  .94f,  "Racetrack star"),   // C8 Z06
            new Rated(186, 23.5f, 14,    45,    .135f, 1.03f, .97f,  "Street legend"),    // Skyline
            new Rated(176, 28.5f, 16.5f, 46,    .07f,  1.22f, .91f,  "Party van"),        // Funk Wagon
            new Rated(180, 21.5f, 17.5f, 45,    .115f, 1.08f, .96f,  "Sunday slider"),    // Granada
            new Rated(193, 17.5f, 12,    48,    .145f, 1.28f, .88f,  "Land yacht")        // Delta 88
        };
        static T[] Column<T>(Func<Rated,T> read) => Array.ConvertAll(Garage, k => read(k));
        internal static readonly int[] Mph = Column(k => k.Mph), Brakes = Column(k => k.Brakes);
        internal static readonly float[] Accel = Column(k => k.Launch), Steering = Column(k => k.Steering),
            DirtPenalty = Column(k => k.Dirt);

        // How hard a kart is to shove or throw, and how long it hangs in the air.
        public static float Weight(int vehicle) => Garage[vehicle].Weight;
        public static float Hang(int vehicle) => Garage[vehicle].Hang;
        public static string Tag(int vehicle) => Garage[vehicle].Tag;

        // How fast the nose comes round, in radians a second at full lock. The
        // computer's racing line needs a fair turn-in, or it misses the arch.
        static float TurnRate(SimKart r)
        {
            float rate = .74f + .042f * Steering[r.Vehicle];
            return r.CPU ? Math.Max(1.24f, rate) : rate;
        }
        // The sharpest kart turns 40% faster than the calmest. A wheel that
        // suits one of them is nervous or lazy in the other, so part of that
        // gap can go. What bends cost in speed still follows the rating.
        static readonly float FleetTurn = .74f + .042f * Mean(Steering);
        static float Mean(float[] values)
        {
            float sum = 0;
            foreach (float v in values) sum += v;
            return sum / values.Length;
        }
        static float Alike(SimKart r, float share) => 1 + share * (FleetTurn / (.74f + .042f * Steering[r.Vehicle]) - 1);

        // How hard the tyres are working: 0 straight on, 1 in a proper bend.
        static float Load(SimKart r) => Math.Min(1, 2.5f * Math.Abs(r.SteerRate) / r.ClassScale);
        // The share of speed given up in that bend. The best steering loses
        // nothing. The gentle class asks more, or its bends would all be flat out.
        static float Scrub(int vehicle, int cc) =>
            (cc == 50 ? .03f : cc == 200 ? .0245f : .022f) * Math.Max(0, 19.5f - Steering[vehicle]);
        // A strong launch also gets more out of every turbo. Computer drivers do
        // without the extra, which would carry them wide off the fastest ramps.
        static float Kick(SimKart r)
        {
            float kick = 1 + .8f * (Accel[r.Vehicle] / 21.5f - 1);
            return r.CPU ? Math.Min(1, kick) : kick;
        }

        // How much of a bump the first kart takes, two shares between them.
        // Weight counts double: a combine holds its line, a rocket hops aside.
        static float Yield(SimKart a, SimKart b)
        {
            float m = Weight(a.Vehicle) * a.Driver.Inertia, n = Weight(b.Vehicle) * b.Driver.Inertia;
            return 2 * n * n / (m * m + n * n);
        }

        public static readonly string[] RatingNames = { "SPEED", "LAUNCH", "HANDLING", "DIRT", "WEIGHT", "AIR" };
        static readonly float[][] Bars = {
            Spread(k => k.Mph), Spread(k => k.Launch), Spread(k => k.Steering),
            Spread(k => -k.Dirt), Spread(k => k.Weight), Spread(k => k.Hang)
        };
        // Each row runs from the worst kart to the best, so types stand out.
        static float[] Spread(Func<Rated,float> read)
        {
            var row = Column(read);
            float low = row[0], high = row[0];
            foreach (float v in row) { low = Math.Min(low, v); high = Math.Max(high, v); }
            for (int i = 0; i < row.Length; i++) row[i] = .1f + .9f * (row[i] - low) / (high - low);
            return row;
        }
        public static float Rating(int vehicle, int row) => Bars[row][vehicle];
    }
}
