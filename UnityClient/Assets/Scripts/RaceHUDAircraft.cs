using UnityEngine;

namespace SundayServiceKart
{
    // What a pilot reads instead of the kart's panels, and what everybody
    // else reads about an aircraft: where it stands and who is overhead.
    sealed partial class RaceHUD
    {
        const float HintSeconds = 11, FirstHint = 6;
        static readonly string[] Hull = { "Plane HP", "Gyro HP" }, Guns = { "Twin lasers", "Laser beam" },
            Take = { "Take the biplane", "Take the gyrocopter" }, Above = { "Biplane above!", "Gyrocopter above!" },
            OnLeft = { "< Biplane", "< Gyrocopter" }, OnRight = { "Biplane >", "Gyrocopter >" };
        readonly Texture2D[] wings = new Texture2D[2];
        readonly float[] hintFrom = new float[4];
        readonly int[] flights = new int[4];

        // Seen from above, nose up. One white texture per machine, tinted
        // when drawn, with a dark rim like the road on the map.
        static Texture2D WingMark(int kind)
        {
            const int size = 96;
            var pixels = new Color32[size*size];
            for (int pass = 0; pass < 2; pass++)
            {
                Color32 tint = pass == 0 ? Ink : White;
                float grow = pass == 0 ? 7 : 0;
                void Bar(float x, float y, float u, float v, float width) =>
                    Stroke(pixels,size,new Vector2(x,y),new Vector2(u,v),width+grow,tint);
                if (kind == SimAircraft.Biplane)
                {
                    Bar(48,18,48,76,7);
                    Bar(14,56,82,56,8);
                    Bar(34,20,62,20,5);
                }
                else
                {
                    Bar(48,16,48,56,5);
                    Bar(48,54,48,60,13);
                    Bar(20,29,76,85,4);
                    Bar(20,85,76,29,4);
                    Bar(38,18,58,18,4);
                }
            }
            return Bake(pixels,size,size);
        }

        void Wing(int kind, Vector2 at, float size, float yaw, Color tint)
        {
            if (!wings[kind]) wings[kind] = WingMark(kind);
            var old = Rotate(Mathf.Cos(yaw),Mathf.Sin(yaw),at);
            GUI.DrawTexture(new Rect(at.x-size/2,at.y-size/2,size,size),wings[kind],ScaleMode.StretchToFill,true,0,tint,0,0);
            GUI.matrix = old;
        }

        // Parked machines are gold, resting ones fade. In the air the mark
        // peeks out behind the portrait of its pilot.
        void AircraftPins(SimRace sim, Vector2 origin, float scale)
        {
            foreach (var a in sim.Aircraft)
            {
                if (a.Pilot >= 0)
                {
                    var k = sim.Karts[a.Pilot];
                    Wing(a.Kind,origin+dots[k.Seat]*scale,104*scale,k.Heading,Mint);
                    continue;
                }
                var p = Project(a.Spot.X,a.Spot.Z);
                p.x = Mathf.Clamp(p.x,30,MapSize-30);
                p.y = Mathf.Clamp(MapSize-p.y,30,MapSize-30);
                bool ready = sim.AircraftReady(a);
                Wing(a.Kind,origin+p*scale,(ready ? 66 : 50)*scale,a.Spot.Yaw,ready ? Gold : new Color(.62f,.7f,.84f,.55f));
            }
        }

        // In the place of driver and kart HP.
        void FlightHealth(SimRace sim, SimKart k, float x, float y, float s)
        {
            var a = sim.Aircraft[k.Aircraft];
            Box(x,y,346*s,118*s,Ink,20*s);
            HealthBar(Hull[a.Kind],a.HP,x,y+23*s,s,Mint);
            bool low = a.Fuel < 6*60;
            float fill = Mathf.Clamp01(a.Fuel/(float)SimAircraft.MaxFuel);
            Label(condensed,"Fuel",x+58*s,y+59*s,27*s,White);
            Box(x+113*s,y+50*s,157*s,18*s,Navy,7*s);
            if (!low || sim.Tick%30 < 20) Box(x+113*s,y+50*s,157*s*fill,18*s,low ? Spark[2] : Gold,7*s);
            Label(block,Number((a.Fuel+59)/60),x+306*s,y+59*s,24*s,low ? Spark[2] : Gold);
            // Show clearance over the ground, including any automatic lift over obstacles.
            Label(condensed,"Height (m)",x+58*s,y+95*s,24*s,White,0,100*s);
            Box(x+113*s,y+86*s,157*s,18*s,Navy,7*s);
            float height = Mathf.Clamp01(k.Height/SimRace.FlightHigh);
            if (height > 0) Box(x+113*s,y+86*s,157*s*height,18*s,Mint,7*s);
            Label(block,Number(Mathf.RoundToInt(k.Height)),x+306*s,y+95*s,24*s,Mint);
            float age = (sim.Tick-a.HitTick)*SimRace.Dt;
            if (age < 0 || age >= .42f) return;
            float size = (44+15*Mathf.Sin(age*8))*s;
            GUI.DrawTexture(new Rect(x+343*s-size/2,y+41*s-size/2,size,size),world.Splat,ScaleMode.StretchToFill,true,0,Spark[2],0,0);
        }

        void FlightButtons(SimRace sim, SimKart k, int index, float right, float bottom, float s)
        {
            var a = sim.Aircraft[k.Aircraft];
            int device = Device(index);
            bool cannon = a.Kind == SimAircraft.Gyrocopter;
            // Guns.
            float age = sim.Time-k.ConfirmedAt;
            float pulse = age >= 0 && age < .32f ? Mathf.Sin(Mathf.PI*age/.32f) : 0;
            float radius = (49+10*pulse)*s, x = right-296*s, y = bottom-43*s;
            string key = PaintKey(index);
            Box(x-38*s,y-41*s,334*s,82*s,Ink,24*s);
            GUI.DrawTexture(new Rect(x-radius,y-radius,2*radius,2*radius),world.Splat,ScaleMode.StretchToFill,true,0,paint[k.Id],0,0);
            Label(block,Number(k.PaintTags),x,y,(28+4*pulse)*s,White,3*s);
            Label(condensed,cannon && a.TooHot ? "Cooling down" : Guns[a.Kind],x+126*s,y-8*s,29*s,White,0,151*s);
            Box(x+211*s,y-26*s,74*s,52*s,Gold,14*s);
            Label(block,key,x+248*s,y-1*s,(key == "ENTER" ? 16 : 26)*s,Ink);
            // The beam heats up, and has to cool once it is too hot.
            float ready = cannon ? 1-a.Heat : Mathf.Clamp01((sim.Tick-a.ShotTick)/5f);
            bool hot = cannon && a.TooHot;
            Box(x+52*s,y+16*s,148*s,9*s,Navy,4*s);
            if (ready > 0) Box(x+52*s,y+16*s,Mathf.Max(8*s,148*s*ready),9*s,
                hot ? (sim.Tick%16 < 8 ? Coral : Spark[2]) : cannon && a.Heat > .65f ? Spark[2] : k.AirLocked ? Gold : Mint,4*s);
            // The balloon under the hull.
            string drop = device > 0 ? "LB" : device == Controls.Arrows ? "DEL" : "G";
            float load = Mathf.Clamp01((sim.Tick-a.DropTick)/(float)SimRace.BalloonTicks);
            y = bottom-196*s;
            x = right-334*s;
            Box(x,y,334*s,56*s,Ink,19*s);
            Box(x+6*s,y+6*s,72*s,44*s,load >= 1 ? Gold : Navy,13*s);
            Label(block,drop,x+42*s,y+27*s,(drop.Length > 3 ? 15 : 24)*s,load >= 1 ? Ink : Gold);
            Label(race,"Paint balloon",x+206*s,y+22*s,27*s,load >= 1 ? White : Mint,0,236*s);
            Box(x+94*s,y+40*s,224*s,7*s,Navy,3*s);
            Box(x+94*s,y+40*s,224*s*load,7*s,load >= 1 ? Gold : Mint,3*s);
            // The way out.
            string board = device > 0 ? "R3" : device == Controls.Arrows ? "R CTRL" : "E";
            y = bottom-113*s;
            Box(x,y-21*s,334*s,42*s,Ink,16*s);
            Box(x+5*s,y-16*s,83*s,32*s,Mint,12*s);
            Label(block,board,x+46*s,y,(board == "R CTRL" ? 17 : 22)*s,Ink);
            Label(condensed,"Float to your kart",x+210*s,y,28*s,White);
        }

        // The controls in one line, for the first seconds of a flight. How
        // to stay up comes first, and then how to show off.
        void FlightHint(SimRace sim, SimKart k, int index, float center, float right, float bottom, float s)
        {
            if (k.Flights != flights[index])
            {
                flights[index] = k.Flights;
                hintFrom[index] = sim.Time;
            }
            float age = sim.Time-hintFrom[index];
            if (age < 0 || age > HintSeconds) return;
            int device = Device(index);
            bool gyro = k.AircraftKind == SimAircraft.Gyrocopter;
            // Stick altitude works with the gas button of every layout.
            int pad = controls.Layout;
            string go = device > 0 ? (pad == 2 ? "RT" : pad == 1 ? "A" : "B") : device == Controls.Arrows ? "Up" : "W";
            string up = device > 0 ? "LS up" : device == Controls.Arrows ? "R Shift" : "Space";
            string down = device > 0 ? "LS down" : device == Controls.Arrows ? "Down" : "S";
            // A narrow view has no room beside the buttons, only above them.
            float w = 590*s, y = bottom-(center+w/2 > right-342*s ? 231 : 128)*s;
            Box(center-w/2,y-27*s,w,54*s,Ink,19*s);
            if (age > FirstHint)
            {
                Label(condensed,device > 0 ? (gyro ? "Steer + tap RB to spin around" : "Steer + tap RB to roll, brake + tap RB to loop") :
                    gyro ? "Steer + tap Jump to spin around" : "Steer + tap Jump to roll, brake + tap Jump to loop",
                    center,y,30*s,White,0,w-40*s);
                return;
            }
            Key(go,gyro ? "Fly" : "Full gas",center-198*s,y,s);
            Key(up,"Climb",center+4*s,y,s);
            Key(down,"Dive",center+202*s,y,s);
        }

        void Key(string key, string action, float x, float y, float s)
        {
            float wide = key.Length > 5 ? 96 : key.Length > 2 ? 74 : 44;
            Box(x-86*s,y-17*s,wide*s,34*s,Mint,12*s);
            Label(condensed,key,x+(wide/2-86)*s,y,(key.Length > 5 ? 21 : 25)*s,Ink,0,(wide-8)*s);
            Label(condensed,action,x+(wide-86+47)*s,y,28*s,White,0,80*s);
        }

        // Beside the road ahead, or in arm's reach on foot. Null for neither.
        static string AircraftCue(SimRace sim, SimKart k)
        {
            if (k.Running)
            {
                var near = sim.AircraftInReach(k);
                return near == null ? null : Take[near.Kind];
            }
            if (k.Cut >= 0 || k.Exploring) return null;
            foreach (var a in sim.Aircraft)
            {
                float gap = Mathf.Repeat(a.Distance-k.Distance+10,sim.Length)-10;
                if (gap < 95 && sim.AircraftReady(a) && (k.Lap < SimRace.Laps || a.Distance < sim.Length*.8f))
                    return a.Lane < 0 ? OnLeft[a.Kind] : OnRight[a.Kind];
            }
            return null;
        }

        bool AboveCue(SimRace sim, SimKart k, float center, float left, float top, float s)
        {
            int age = sim.Tick-k.WarnedTick;
            if (age < 0 || age > 110 || k.Finished >= 0) return false;
            float pop = Mathf.Clamp01(1-age/12f);
            // Two views side by side leave little room next to the coins.
            float room = Mathf.Min(420*s,2*(center-left-16*s));
            Label(race,Above[k.WarnedKind],center,top+35*s,(38+12*pop)*s,Spark[2],3*s,room);
            return true;
        }
    }
}
