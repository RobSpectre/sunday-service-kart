using System;
using System.Linq;
using SundayServiceKart;

static partial class SimulationTests
{
    static SimStain Splat(int paint,float dose,float x=0,float z=-1) =>
        new SimStain { Paint=paint, Dose=dose, X=x, Z=z };

    static void CoatTests()
    {
        // Build up, one shooter.
        var coat = new PaintCoat();
        coat.Hit(Splat(3,PaintCoat.Dose(1)),10);
        float first = coat.Amount(10);
        Check(first > .25f && first < .5f && coat.Count == 1,"One bead should leave a splat, not a coat");
        for (int i=1; i<6; i++) coat.Hit(Splat(3,PaintCoat.Dose(1)),10+i*.1f);
        Check(coat.Count == 1 && coat.Amount(10.5f) > .85f,"Repeated hits should coat the kart");
        Check(PaintCoat.Dose(6) > 1.8f*PaintCoat.Dose(1) && PaintCoat.Dose(99) < 1,"Launchers should carry more paint");

        // Drips off in 10 to 14 seconds, never thicker than before.
        float last = 1;
        for (float t=10.5f; t<30; t+=.25f)
        {
            float wet = coat.Amount(t);
            Check(wet <= last,"Dry paint came back");
            if (t < 19) Check(wet > .05f,"Paint fell off too soon");
            last = wet;
        }
        Check(!coat.Dry(20) && coat.Dry(24.6f) && coat.Count == 0,"Coat did not come off on time");
        coat.Hit(Splat(3,.4f),40);
        Check(coat.Dry(52.7f) && coat.Count == 0,"One splat outlasted a coat");

        // Later colours land on top, and all of the last three stay visible.
        foreach (int paint in new[] { 2,5,2,11 }) coat.Hit(Splat(paint,.5f),60);
        Check(coat.Wet.Select(l=>l.Paint).SequenceEqual(new[] { 5,2,11 }) && coat.Wet[1].Amount > .7f,"Colour order");
        // A splat on the far side is separate until the layers run out.
        coat.Hit(Splat(11,.5f,0,1),61);
        Check(coat.Count == PaintCoat.Layers && coat.Wet[2].Z < 0 && coat.Wet[3].Z > 0,"Both sides should be hit");
        coat.Hit(Splat(9,.5f),62);
        Check(coat.Count == PaintCoat.Layers && coat.Wet[3].Paint == 9 && coat.Wet.All(l=>l.Paint != 5),
            "A new colour should cover the oldest");
        // A fresh hit on a half-dry layer starts from what is left of it.
        coat = new PaintCoat();
        coat.Hit(Splat(1,.6f),0);
        coat.Hit(Splat(1,.3f),11);
        Check(coat.Wet[0].Amount < .5f && coat.Wet[0].At == 11 && coat.Wet[0].X*coat.Wet[0].X+
            coat.Wet[0].Y*coat.Wet[0].Y+coat.Wet[0].Z*coat.Wet[0].Z > .99f,"Repaint kept paint that had gone");

        // A real shot from behind. The stain names the shooter, the kart it
        // landed on and the side that was hit.
        var race = ParkedGrid(out var keys);
        var owner = race.Karts[0];
        var target = race.Karts[1];
        owner.Running = true;
        owner.Gun = SimRace.SMG;
        Warp(race,owner,35,0,0);
        Warp(race,target,55,0,0);
        keys[0] |= Paint;
        for (int i=0; i<12 && target.StainCount == 0; i++) race.Step(keys);
        var stain = target.Stains[0];
        Check(target.StainCount > 0 && stain.Paint == owner.Id && stain.KartId == target.KartId && !stain.OnFoot &&
            stain.Z < -.8f && stain.Time == target.TaggedAt && owner.StainCount == 0,"Stain on the back bumper");
        for (int i=0; i<90; i++) { target.DriverHP = target.KartHP = 100; race.Step(keys); }
        Check(target.StainCount > target.Stains.Length && target.Stains.All(s=>s.Paint == owner.Id),"Stain ring");

        // Paint is for show. A stain never changes the race.
        var clean = new SimRace(Runway(),new[] { 6,7 });
        var dirty = new SimRace(Runway(),new[] { 6,7 });
        var pressed = Enumerable.Repeat(1,clean.Karts.Length).ToArray();
        for (int i=0; i<900; i++)
        {
            clean.Step(pressed);
            dirty.Step(pressed);
            if (i%50 == 0) dirty.Stain(dirty.Karts[i/50%dirty.Karts.Length],dirty.Karts[0],default(SimPose),6);
        }
        for (int i=0; i<clean.Karts.Length; i++)
        {
            SimKart a = clean.Karts[i], b = dirty.Karts[i];
            Check(a.X == b.X && a.Z == b.Z && a.Speed == b.Speed && a.KartHP == b.KartHP && a.DriverHP == b.DriverHP &&
                a.Hit == b.Hit && a.TaggedAt == b.TaggedAt,"Paint changed the race");
        }

        // Splashes from paint toys reach everyone nearby, but not a mallet.
        foreach (int type in new[] { SimRace.Splash,SimRace.Barrel,SimRace.Mallet })
        {
            race = ParkedGrid(out keys);
            owner = race.Karts[0];
            target = race.Karts[1];
            Warp(race,owner,90,0,0);
            Warp(race,target,type == SimRace.Mallet ? 95 : 107,0,0);
            owner.StorePrize(type,0,0,0,false);
            keys[0] = Paint | 2;
            for (int i=0; i<90; i++) race.Step(keys);
            Check(target.StainCount > 0 == (type != SimRace.Mallet) &&
                (target.StainCount == 0 || target.Stains[0].Paint == owner.Id),"Paint toy "+type);
        }
    }
}
