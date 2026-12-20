using System;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        public const int MaxHealth = 100, MaxHull = 220;
        public int Health = MaxHealth, Hull = MaxHull;
        public bool Down => Health == 0;
        public bool Looted;
        public int ReviveTick;
        public float HurtAt = -100, DentedAt = -100, RepairedAt = -100, StunnedUntil = -100;
        internal int NextCrash;
        internal float ImpactSpeed;
    }

    public sealed partial class SimRace
    {
        public const int CrawlTicks = 360;
        public const float CrawlSpeed = 2.65f, GlennRadius = 34, WreckRadius = 8;

        // Measure closing speed into the face, not tyre speed along it.
        // Defer until projection is complete so the wreck is at the actual contact.
        void Impact(SimKart k, float normalSpeed)
        {
            if (!Trial && !k.Running && Tick >= k.NextCrash && normalSpeed > 9)
                k.ImpactSpeed = Math.Max(k.ImpactSpeed, normalSpeed);
        }

        void ResolveImpact(SimKart k)
        {
            float speed = k.ImpactSpeed;
            k.ImpactSpeed = 0;
            if (speed <= 9 || k.Running || k.Finished >= 0 || k.Shield > Time) return;
            k.NextCrash = Tick + 32;
            k.BumpedAt = Time;
            k.BumpForce = Clamp(speed / 35, .25f, 1);
            Hurt(k, 0, (int)Clamp((speed - 6)*.68f*k.Setup.ImpactScale, 5, 34));
        }

        internal void Hurt(SimKart k, int health, int hull)
        {
            if (Trial || Complete || InSafeZone(k) || Time < 0 || k.Down || k.Finished >= 0 || k.Shield > Time) return;
            if (health > 0)
            {
                int absorbed = Math.Min(k.Armor, health);
                k.Armor -= absorbed;
                k.Health = Math.Max(0, k.Health - (health-absorbed));
                k.HurtAt = Time;
            }
            if (!k.Running && hull > 0)
            {
                k.Hull = Math.Max(0, k.Hull - hull);
                k.DentedAt = Time;
            }
            if (k.Health > 0 && (k.Running || k.Hull > 0)) return;
            bool wreck = !k.Running && k.Hull == 0;
            StopMovement(k);
            k.Health = k.Damage = 0;
            // Crawling still uses the physical road position for loot and
            // collisions. The old lap stops counting as soon as the KO lands.
            k.Lap = 1;
            k.DriftMeters = 0;
            k.ReviveTick = Tick + CrawlTicks;
            k.Looted = false;
            k.ProtectedUntil = Time + CrawlTicks * Dt;
            k.TaggedAt = Time;
            k.Hit = k.StunnedUntil = k.Turbo = k.Boost = k.Draft = k.Magnet = 0;
            k.Air = k.Height = k.Grind = k.VerticalSpeed = 0;
            k.OnRamp = k.Hopping = k.Rail = k.PadAiming = false;
            k.Chain = k.JumpTicks = k.JumpLevel = k.Slide = k.Level = 0;
            k.Trick = "";
            k.BlastX = k.BlastZ = 0;
            k.Speed = k.Strafe = k.AimPitch = k.Shove = k.Turn = k.DriftYaw = 0;
            k.TossedAt = k.SeizedAt = -100;
            k.Reversing = false;
            var ground = Underfoot(k);
            k.Y = ground.Y;
            k.ReturnAt = k.ProtectedUntil;
            if (wreck)
            {
                k.ExplodedAt = Time;
                // Mark the owner down first. Each chassis can participate in
                // a chain reaction only once, even for overlapping blasts.
                Detonate(k, k.Vehicle == NewGlenn);
            }
            if (!k.Running) LeaveSeat(k, wreck ? null : new SimParked(k));
            k.BaseSpeed = CrawlSpeed;
            Say(k, wreck ? "Wrecked!" : "Down!", 1.1f);
        }

        void Detonate(SimKart owner, bool heavy)
        {
            float radius = heavy ? GlennRadius : WreckRadius;
            var center = new SimPose{X=owner.X,Y=owner.Y+1,Z=owner.Z};
            Signal(owner, -1, center, radius);
            foreach (var other in Karts)
            {
                if (other == owner || other.Down || !Nearby(other, owner.X, owner.Y, owner.Z, radius)
                    || !Reachable(other, owner.X, owner.Y, owner.Z)) continue;
                float dx = other.X - owner.X, dy = other.Y - owner.Y, dz = other.Z - owner.Z;
                float falloff = 1 - (float)Math.Sqrt(dx*dx+dy*dy+dz*dz) / radius;
                if (!Hit(other, heavy ? "New Glenn!" : "Blast!", heavy ? 1.25f : .62f, .36f, true)) continue;
                other.BumpedAt = Time;
                Blowback(other,center,9 + (heavy ? 30 : 15)*falloff);
                Hurt(other, (int)((heavy ? 28 : 8) + (heavy ? 78 : 24)*falloff),
                    (int)((heavy ? 46 : 11) + (heavy ? 112 : 25)*falloff));
            }
            BlastArea(center, radius, heavy ? 120 : 33);
        }

        void Revive(SimKart k)
        {
            // A driver KO and a hull explosion share the same restart. Even
            // an intact parked car is forfeited. Clear the old route before
            // resetting so recovery cannot restore a late checkpoint.
            k.Parked = null;
            k.GridStart = k.Looted = k.MissedGate = false;
            k.ReturnAt = -1;
            k.Hull = k.PitTicks = 0;
            k.Cut = k.GateCut = -1;
            k.Distance = k.GateDistance = k.Speed = 0;
            k.Boosts.Clear();
            foreach (var gate in Gates) gate.Crossed[k.Seat] = 0;
            Reset(k, false);
            // Give each seat a clear spot across the starting straight.
            k.Lane = (k.Seat - 2.5f) * 2.4f;
            var start = Sample(0, k.Lane);
            k.X = start.X; k.Y = start.Y; k.Z = start.Z;
            k.BaseSpeed = RunSpeed;
            k.Health = SimKart.MaxHealth;
            k.Shield = k.ProtectedUntil = Time + 2;
            k.RepairedAt = Time;
            if (Spares.Count == 0) BuildSpares();
            Say(k, "Lap 1 • Find a ride!", 2);
        }

        void Service(SimKart k, int hp, int hull)
        {
            if (k.Down || k.Running || Trial) return;
            k.Health = Math.Min(SimKart.MaxHealth, k.Health + hp);
            k.Hull = Math.Min(SimKart.MaxHull, k.Hull + hull);
            k.Damage = 0;
            k.RepairedAt = Time;
        }

        public SimKart LootTarget(SimKart runner)
        {
            if (InSafeZone(runner) || !runner.Running || runner.Down || runner.Hit > Time || runner.Air > 0 ||
                runner.Finished >= 0 || Time < runner.TossedAt + TossDuration || Complete) return null;
            SimKart best = null;
            float range = 4.5f * 4.5f;
            foreach (var other in Karts)
            {
                if (InSafeZone(other) || !other.Down || other.Looted || Math.Abs(other.Y-runner.Y)>2) continue;
                float x = runner.X-other.X, z = runner.Z-other.Z, d = x*x+z*z;
                if (d >= range || !Reachable(runner,other.X,other.Y,other.Z)) continue;
                best = other;
                range = d;
            }
            return best;
        }

        void Loot(SimKart k, SimKart target)
        {
            target.Looted = true;
            int coins = Math.Min(5, Math.Min(SimKart.CoinLimit-k.Coins, target.Coins));
            target.Coins -= coins;
            k.Coins += coins;
            // Never overwrite the looter's equipment or duplicate pepper charges.
            string prize = "";
            if (target.Item >= 0 && k.ReserveItem < 0)
            {
                prize = ItemNames[target.Item];
                k.StorePrize(target.Item, target.Peppers, Time, Time, k.Item >= 0);
                target.AdvancePrize();
            }
            if (target.Find >= 0 && k.Find < 0)
            {
                k.Find = k.StoredFind = target.Find;
                target.Find = target.StoredFind = -1;
                k.FoundAt = Time;
                prize = FindNames[k.Find];
            }
            if (prize == "" && coins == 0)
            {
                // An empty pack still has salvage. It cannot be farmed twice.
                k.Health = Math.Min(SimKart.MaxHealth, k.Health + 20);
                k.RepairedAt = Time;
                prize = "Salvage";
            }
            if (coins > 0) prize += (prize == "" ? "" : "  ") + "+" + coins + " coins";
            Say(k, prize, 1.3f);
            Say(target, "Looted!", 1.15f);
        }
    }
}
