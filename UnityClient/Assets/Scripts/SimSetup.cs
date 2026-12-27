using System;

namespace SundayServiceKart
{
    // The same compact value is stored in the garage and sent with each grid seat.
    // Four three-way choices and six five-way ratios. Zero always means factory.
    public struct SimSetup
    {
        public const int Limit = 81 * 15625;
        const int OneStep = 1 + 5 + 25 + 125 + 625 + 3125;
        public readonly int Code, Tires, Wing, Suspension, Line;
        static readonly int[] Place = { 81, 405, 2025, 10125, 50625, 253125 };
        static readonly float[] Stock = { 3.10f, 2.05f, 1.48f, 1.14f, .86f, 3.70f };

        public SimSetup(int code)
        {
            Code = code < 0 || code >= Limit ? 0 : code;
            Tires = Code % 3;
            Wing = Code / 3 % 3;
            Suspension = Code / 9 % 3;
            Line = Code / 27 % 3;
        }

        public SimSetup Part(int row, int choice)
        {
            if (row < 0 || row > 3 || choice < 0 || choice > 2) throw new ArgumentOutOfRangeException();
            int p = row == 0 ? 1 : row == 1 ? 3 : row == 2 ? 9 : 27;
            return new SimSetup(Code + (choice - Code / p % 3) * p);
        }

        // Indices 0..4 are the forward gears, 5 is the final drive.
        public int Step(int index)
        {
            int setting = Code / Place[index] % 5;
            return setting > 2 ? setting - 5 : setting;
        }

        public SimSetup Adjust(int index, int step)
        {
            if (step < -2 || step > 2) throw new ArgumentOutOfRangeException(nameof(step));
            int p = Place[index];
            return new SimSetup(Code + ((step + 5) % 5 - Code / p % 5) * p);
        }

        public int Gears => Code < 81 ? 0 : Code / 81 == OneStep ? 1 : Code / 81 == 4 * OneStep ? 2 : 3;

        public SimSetup Preset(int preset)
        {
            if (preset < 0 || preset > 2) throw new ArgumentOutOfRangeException(nameof(preset));
            // 1 + 5 + ... + 5^5 is one positive step in every position.
            return new SimSetup(Code % 81 + 81 * OneStep * (preset == 2 ? 4 : preset));
        }

        float Multiplier(int index) => 1 + Step(index) * .04f;
        public float Ratio(int index) => Stock[index] * Multiplier(index);
        float Leverage(int gear) => Multiplier(gear) * Multiplier(5);
        // Allow overrun in top gear, where the engine is power limited.
        // The lower four shift points still use the actual gear ratios.
        float FifthLimit => 1 - (Leverage(4) - 1) * .04f;
        public float LimitFraction(int gear)
        {
            float limit = Stock[4] / (Ratio(gear) * Multiplier(5));
            return gear == 4 ? Math.Max(limit, FifthLimit) : limit;
        }

        public int Gear(float speedFraction)
        {
            int i = 0;
            while (i < 4 && speedFraction >= LimitFraction(i)) i++;
            return i;
        }

        public float TopFactor => FifthLimit * (Wing == 2 ? .9962f : Wing == 1 ? .9984f : 1);
        public float TopSpeed(int vehicle) => SimRace.Mph[vehicle] * SimRace.MpsPerMph * TopFactor;
        public float Pull(int gear)
        {
            // A large jump between gears drops the engine below its power band.
            float gap = gear == 0 ? 0 : Math.Max(0, Multiplier(gear-1) - Multiplier(gear));
            return 1 + (Leverage(gear) - 1) * 1.45f - gap * 2.25f;
        }

        internal float DirtLoss => (Tires == 1 ? 1.52f : Tires == 2 ? .43f : 1) *
                                    (Suspension == 1 ? 1.14f : Suspension == 2 ? .78f : 1);
        internal float ImpactScale => Suspension == 1 ? 1.16f : Suspension == 2 ? .78f : 1;
        internal float Response => Suspension == 1 ? 1.33f : Suspension == 2 ? .8f : 1;
        internal float Corner(float speed, float dirt)
        {
            float tires = Tires == 1 ? 1.065f - .30f * dirt : Tires == 2 ? .96f + .24f * dirt : 1;
            float wing = 1 + Wing * .055f * speed;
            return tires * wing * (Suspension == 1 ? 1.025f - .13f * dirt :
                Suspension == 2 ? .976f + .10f * dirt : 1);
        }
    }

    public sealed partial class SimKart
    {
        public SimSetup Setup;
        internal float RoadFraction => Speed / (SimRace.Mph[Vehicle] * SimRace.MpsPerMph * SpeedFactor * Tune[Knob.TopSpeed]);
        public int Gear => Setup.Gear(RoadFraction);
        public float Revs => Math.Min(1, RoadFraction / Setup.LimitFraction(Gear));
    }
}
