using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SundayServiceKart
{
    // Every number a tuning session can move. The order is the order of the
    // sliders. The names in the table below are what a saved file uses.
    public enum Knob
    {
        Turn, FastTurn, Response, Centre, Gentle, KeyWind, Grip, Loosen, CornerLoss, BrakeTurn, Follow, Straighten, Alike,
        SlideTurn, SlideSteer, SlideGrip, SlideLoss, SlideCharge, Turbo, TurboTime,
        TopSpeed, Launch, Coast, Brakes, Dirt, AirTurn, Draft,
        PaintBite, PaintPush, PaintSlow, PaintSlowMost, PaintDrip, LaserBite, LaserPush,
        CoinFirst, CoinRest, CoinsLost, CrawlSpeed, CrawlScramble,
        CameraBack, CameraHigh, CameraWide, CameraRush, CameraBend, CameraSwing, CameraLean,
        Count
    }

    // One set of driving values, shared by all karts. Most are a share of
    // the kart's own rating, so a change here moves the whole garage while a
    // combine still drives like a combine. An online race always uses the
    // shipped values, which are the defaults in this table. To ship a saved
    // tuning file, run tools/apply-tuning.mjs on it.
    public sealed class SimTuning
    {
        public sealed class Entry
        {
            public readonly Knob Knob;
            public readonly string Key, Group, Name, Hint, Unit;
            public readonly float Default, Min, Max, Step;
            internal Entry(Knob knob, string key, string group, string name, float def, float min, float max, float step, string unit, string hint)
            {
                Knob = knob; Key = key; Group = group; Name = name; Default = def; Min = min; Max = max;
                Step = step; Unit = unit; Hint = hint;
            }
            public string Show(float v)
            {
                if (Unit == "%") return Math.Round(v*100,Step < .01f ? 1 : 0).ToString(CultureInfo.InvariantCulture)+"%";
                return v.ToString(Step >= 1 ? "0" : Step >= .1f ? "0.0" : "0.00",CultureInfo.InvariantCulture)+(Unit == "" ? "" : " "+Unit);
            }
        }

        const string Corner = "Cornering", Slides = "Slides", Speed = "Speed", Paint = "Paint", Party = "Coins & foot", Camera = "Camera";
        public static readonly string[] Groups = { Corner, Slides, Speed, Paint, Party, Camera };

        // tools/apply-tuning.mjs rewrites the first number in a row. Keep one
        // row to a line.
        public static readonly Entry[] Table = {
            new Entry(Knob.Turn,          "corner.turn",       Corner, "Steering",            1.3f, .5f, 2f, .01f, "%", "How sharply the kart turns with the wheel held right over."),
            new Entry(Knob.FastTurn,      "corner.fastTurn",   Corner, "Steering at speed",   .94f, .5f, 2f, .01f, "%", "The same, but only near top speed. Raise it if fast bends run wide."),
            new Entry(Knob.Response,      "corner.response",   Corner, "Quickness",           1.15f, .4f, 3f, .01f, "%", "How soon the kart answers the wheel. Low is lazy, high is darty."),
            new Entry(Knob.Centre,        "corner.centre",     Corner, "Let-go quickness",    1.33f, .4f, 3f, .01f, "%", "How soon the kart stops turning when you let go."),
            new Entry(Knob.Gentle,        "corner.gentle",     Corner, "Soft centre",         .45f, 0f, .8f, .01f, "%", "Makes small stick movements gentler. Full lock stays the same."),
            new Entry(Knob.KeyWind,       "corner.keys",       Corner, "Key wind-on",         .27f, 0f, .8f, .01f, "s", "On a keyboard, how long a held key takes to reach full lock."),
            new Entry(Knob.Grip,          "corner.grip",       Corner, "Tyre grip",           1.24f, .3f, 3f, .01f, "%", "How closely the kart goes where its nose points. Low drifts wide."),
            new Entry(Knob.Loosen,        "corner.loosen",     Corner, "Grip lost when sliding", 1.3f, 0f, 2f, .01f, "%", "How far the tyres let go in a hard bend."),
            new Entry(Knob.CornerLoss,    "corner.loss",       Corner, "Speed lost in bends", 1.16f, 0f, 3f, .01f, "%", "What a tight bend costs. At 0% every bend is flat out."),
            new Entry(Knob.BrakeTurn,     "corner.brakeTurn",  Corner, "Brake to turn",       1.31f, 0f, 3f, .01f, "%", "The extra turn you get while braking."),
            new Entry(Knob.Follow,        "corner.follow",     Corner, "Road follows you",    0f, 0f, 1f, .01f, "%", "The share of each bend the kart takes by itself."),
            new Entry(Knob.Straighten,    "corner.straighten", Corner, "Straighten up",       .22f, 0f, 1f, .01f, "%", "Brings the nose back along the road when you let go of the wheel."),
            new Entry(Knob.Alike,         "corner.alike",      Corner, "Karts alike",         0f, 0f, 1f, .01f, "%", "0% turns each kart by its own rating. 100% turns them all the same."),

            new Entry(Knob.SlideTurn,     "slide.turn",        Slides, "Slide turn",          1.1f, .4f, 2f, .01f, "%", "How tightly a slide goes round with the wheel centred."),
            new Entry(Knob.SlideSteer,    "slide.steer",       Slides, "Slide steering",      .66f, .3f, 2f, .01f, "%", "How much the wheel tightens or opens a slide."),
            new Entry(Knob.SlideGrip,     "slide.grip",        Slides, "Slide grip",          1.18f, .4f, 3f, .01f, "%", "Low drifts outwards like ice. High holds a tight line."),
            new Entry(Knob.SlideLoss,     "slide.loss",        Slides, "Speed lost in slides", .58f, 0f, 3f, .01f, "%", "What a slide costs compared with today."),
            new Entry(Knob.SlideCharge,   "slide.charge",      Slides, "Spark charging",      1.1f, .4f, 3f, .01f, "%", "How fast the sparks change colour."),
            new Entry(Knob.Turbo,         "slide.turbo",       Slides, "Mini-turbo power",    1.22f, 0f, 2.5f, .01f, "%", "The kick when you let go of a slide."),
            new Entry(Knob.TurboTime,     "slide.turboTime",   Slides, "Mini-turbo length",   1.1f, .3f, 2.5f, .01f, "%", "How long that kick lasts."),

            new Entry(Knob.TopSpeed,      "speed.top",         Speed, "Top speed",            1f, .6f, 1.4f, .01f, "%", "For everybody, computer drivers too."),
            new Entry(Knob.Launch,        "speed.launch",      Speed, "Acceleration",         1.08f, .4f, 2.5f, .01f, "%", "For everybody, computer drivers too."),
            new Entry(Knob.Coast,         "speed.coast",       Speed, "Slowing off the gas",  1f, 0f, 3f, .01f, "%", "How much speed you lose by letting go of the gas."),
            new Entry(Knob.Brakes,        "speed.brakes",      Speed, "Brakes",               1.05f, .4f, 2.5f, .01f, "%", "How hard the brakes bite."),
            new Entry(Knob.Dirt,          "speed.dirt",        Speed, "Grass slowdown",       1.22f, 0f, 3f, .01f, "%", "What leaving the road costs."),
            new Entry(Knob.AirTurn,       "speed.airTurn",     Speed, "Steering in the air",  .73f, 0f, 2f, .01f, "%", "How far a jump can be steered."),
            new Entry(Knob.Draft,         "speed.draft",       Speed, "Slipstream",           1.25f, 0f, 2.5f, .01f, "%", "The boost for following someone closely."),

            new Entry(Knob.PaintBite,     "paint.bite",        Paint, "Paintball hits",       1.3f, .25f, 4f, .05f, "%", "Damage from every paintball."),
            new Entry(Knob.PaintPush,     "paint.push",        Paint, "Paintball knockback",  1.7f, 0f, 5f, .05f, "%", "How far a hit shoves a kart or a driver."),
            new Entry(Knob.PaintSlow,     "paint.slow",        Paint, "Slowdown per paint",   .01f, 0f, .05f, .001f, "%", "Top speed lost for each unit of paint on you."),
            new Entry(Knob.PaintSlowMost, "paint.slowMost",    Paint, "Most paint can slow",  .35f, 0f, .8f, .01f, "%", "However much paint is on, never slower than this."),
            new Entry(Knob.PaintDrip,     "paint.drip",        Paint, "Paint drips off in",   12f, 2f, 40f, .5f, "s", "How long a full coat takes to drip off."),
            new Entry(Knob.LaserBite,     "laser.bite",        Paint, "Laser hits",           1.3f, .25f, 4f, .05f, "%", "Damage from the biplane and the gyrocopter."),
            new Entry(Knob.LaserPush,     "laser.push",        Paint, "Laser knockback",      1.25f, 0f, 5f, .05f, "%", "How far a laser shoves."),

            new Entry(Knob.CoinFirst,     "coins.first",       Party, "First 10 coins",       .01f, 0f, .03f, .001f, "%", "Top speed for each of the first ten coins."),
            new Entry(Knob.CoinRest,      "coins.rest",        Party, "Last 10 coins",        .001f, 0f, .03f, .001f, "%", "Top speed for each coin after that, up to twenty."),
            new Entry(Knob.CoinsLost,     "coins.lost",        Party, "Coins dropped",        1f, 0f, 4f, .1f, "%", "How many coins a hit knocks out of you."),
            new Entry(Knob.CrawlSpeed,    "foot.crawl",        Party, "Crawl speed",          3.6f, 1f, 14f, .1f, "m/s", "How fast you crawl back to your kart."),
            new Entry(Knob.CrawlScramble, "foot.scramble",     Party, "Scramble",             1f, 0f, 3f, .05f, "%", "How far each tap of Jump helps the crawl along."),

            new Entry(Knob.CameraBack,    "camera.back",       Camera, "Distance",            1f, .6f, 2f, .01f, "%", "How far back the camera sits."),
            new Entry(Knob.CameraHigh,    "camera.high",       Camera, "Height",              1.05f, .5f, 2f, .01f, "%", "Higher shows more of the road ahead."),
            new Entry(Knob.CameraWide,    "camera.wide",       Camera, "Width of view",       64f, 45f, 95f, 1f, "deg", "Wider feels faster and shows more at the sides."),
            new Entry(Knob.CameraRush,    "camera.rush",       Camera, "Speed stretch",       1f, 0f, 3f, .05f, "%", "How much the view opens up as you go faster."),
            new Entry(Knob.CameraBend,    "camera.bend",       Camera, "Look into bends",     1.35f, 0f, 3f, .05f, "%", "How far the camera turns towards the next bend."),
            new Entry(Knob.CameraSwing,   "camera.swing",      Camera, "Camera follow",       1f, .3f, 3f, .05f, "%", "Low swings slowly behind you. High stays locked on."),
            new Entry(Knob.CameraLean,    "camera.lean",       Camera, "Camera lean",         1f, 0f, 3f, .05f, "%", "How far the camera tips over in a bend.")
        };

        static readonly Dictionary<string,Entry> ByKey = Index();
        static Dictionary<string,Entry> Index()
        {
            var map = new Dictionary<string,Entry>();
            for (int i = 0; i < Table.Length; i++)
            {
                if ((int)Table[i].Knob != i) throw new InvalidOperationException("Tuning table out of order at "+Table[i].Key);
                map.Add(Table[i].Key,Table[i]);
            }
            if (Table.Length != (int)Knob.Count) throw new InvalidOperationException("Tuning table is missing a row");
            return map;
        }

        // Never written to after this. Every online race drives on these.
        public static readonly SimTuning Shipped = new SimTuning();

        readonly float[] values = new float[(int)Knob.Count];
        public SimTuning() { Reset(); }
        public SimTuning(SimTuning from) { Copy(from); }

        public float this[Knob knob]
        {
            get => values[(int)knob];
            set
            {
                if (this == Shipped) throw new InvalidOperationException("The shipped tuning is fixed");
                var e = Table[(int)knob];
                values[(int)knob] = float.IsNaN(value) ? e.Default : Math.Max(e.Min,Math.Min(e.Max,value));
            }
        }

        // How 0.25.1 drove, to compare against with the same hands.
        public static readonly SimTuning Classic = Old();
        static SimTuning Old()
        {
            var old = new SimTuning();
            foreach (var k in new[] { Knob.Turn,Knob.FastTurn,Knob.Response,Knob.Centre,Knob.Grip,Knob.Loosen,Knob.CornerLoss,Knob.BrakeTurn,
                Knob.SlideTurn,Knob.SlideSteer,Knob.SlideGrip,Knob.SlideLoss,Knob.SlideCharge,Knob.Turbo,Knob.TurboTime,
                Knob.TopSpeed,Knob.Launch,Knob.Coast,Knob.Brakes,Knob.Dirt,Knob.AirTurn,Knob.Draft,Knob.PaintBite,Knob.PaintPush,
                Knob.CameraBack,Knob.CameraHigh,Knob.CameraRush,Knob.CameraBend,Knob.CameraSwing,Knob.CameraLean }) old[k] = 1;
            old[Knob.Gentle] = .16f;
            old[Knob.CameraWide] = 64;
            old[Knob.KeyWind] = old[Knob.Follow] = old[Knob.Straighten] = old[Knob.Alike] = old[Knob.PaintSlow] = 0;
            return old;
        }

        public void Reset() { foreach (var e in Table) values[(int)e.Knob] = e.Default; }
        public void Reset(string group) { foreach (var e in Table) if (e.Group == group) values[(int)e.Knob] = e.Default; }
        public bool Same(SimTuning other)
        {
            for (int i = 0; i < values.Length; i++) if (Math.Abs(values[i]-other.values[i]) > 1e-5f) return false;
            return true;
        }
        public void Copy(SimTuning from) => Array.Copy(from.values,values,values.Length);
        public bool Changed(Knob knob) => Math.Abs(values[(int)knob]-Table[(int)knob].Default) > 1e-5f;
        public int Changes
        {
            get
            {
                int n = 0;
                foreach (var e in Table) if (Changed(e.Knob)) n++;
                return n;
            }
        }

        // Plain JSON with one value to a line, easy to read and to send. The
        // notes say what was being driven at the time.
        public string Write(IDictionary<string,string> notes = null)
        {
            var text = new StringBuilder("{\n  \"game\": \"Sunday Service Kart tuning\",\n");
            if (notes != null)
                foreach (var note in notes)
                    text.Append("  \"").Append(note.Key).Append("\": \"").Append(note.Value.Replace("\\","").Replace("\"","'")).Append("\",\n");
            text.Append("  \"values\": {\n");
            for (int i = 0; i < Table.Length; i++)
                text.Append("    \"").Append(Table[i].Key).Append("\": ")
                    .Append(Math.Round(values[i],4).ToString("0.####",CultureInfo.InvariantCulture))
                    .Append(i < Table.Length-1 ? ",\n" : "\n");
            return text.Append("  }\n}\n").ToString();
        }

        // Reads what Write made, by hand edits included. A missing name keeps
        // its default and an unknown one is skipped. Gives the number read.
        public int Read(string text)
        {
            Reset();
            int found = 0, at = 0;
            while (text != null && (at = text.IndexOf('"',at)) >= 0)
            {
                int end = text.IndexOf('"',at+1);
                if (end < 0) break;
                Entry entry;
                string key = text.Substring(at+1,end-at-1);
                at = end+1;
                if (!ByKey.TryGetValue(key,out entry)) continue;
                int from = text.IndexOf(':',at);
                if (from < 0) break;
                int to = from+1;
                while (to < text.Length && ",}\n\r".IndexOf(text[to]) < 0) to++;
                float v;
                if (float.TryParse(text.Substring(from+1,to-from-1).Trim(),NumberStyles.Float,CultureInfo.InvariantCulture,out v))
                {
                    this[entry.Knob] = v;
                    found++;
                }
                at = to;
            }
            return found;
        }
    }

    public sealed partial class SimRace
    {
        // The values this race drives on. Only a tuning build changes them,
        // and only for a race on this computer.
        public SimTuning Tune { get; private set; } = SimTuning.Shipped;
        public void Retune(SimTuning tune)
        {
            Tune = tune ?? SimTuning.Shipped;
            foreach (var k in Karts) k.Tune = Tune;
        }

        // Puts a kart back where it was a moment ago, to take the same bend
        // again with other values. For tuning on this computer only.
        // Mostly wanted right after a crash, so that comes to an end first.
        // Somebody in the air has to come down before it works.
        public bool PutBack(SimKart k, SimSpot at)
        {
            if (k.Finished >= 0 || at.Lap != k.Lap || k.Aloft || k.Flying || k.WreckFlying) return false;
            if (k.Crashing) Recover(k);
            if (k.Running) { Remount(k); k.DriverHP = k.KartHP = 100; }
            Reset(k);
            k.Recoveries--;
            k.Cut = at.Cut;
            k.Distance = k.LastStation = at.Distance;
            k.GuideLane = k.Lane = at.Lane;
            var road = Sample(at.Distance,at.Lane,at.Cut);
            k.X = road.X; k.Y = road.Y; k.Z = road.Z;
            k.Yaw = k.Heading = k.Motion = at.Heading;
            k.Speed = at.Speed;
            Say(k,"Once more!");
            return true;
        }
        public SimSpot Spot(SimKart k) => new SimSpot { Lap=k.Lap, Cut=k.Cut, Distance=k.Distance, Lane=k.Lane, Speed=k.Speed, Heading=k.Heading,
            Usable=!k.Running && !k.Crashing && !k.Exploring && k.Air <= 0 && k.Finished < 0 };
    }

    public struct SimSpot
    {
        public int Lap, Cut;
        public float Distance, Lane, Speed, Heading;
        public bool Usable;
    }

    public sealed partial class SimKart
    {
        internal SimTuning Tune = SimTuning.Shipped;
    }
}
