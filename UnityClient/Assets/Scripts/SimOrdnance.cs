using System;

namespace SundayServiceKart
{
    public sealed partial class SimKart
    {
        // External momentum always goes through the same sweep as driving.
        // Don't encode it as steering, a speed boost or a change of heading.
        internal float BlastX, BlastZ;
        public float UsedAt = -100;
        public int UsedItem = -1;
    }

    public sealed partial class SimRace
    {
        public const int Barrel = 21, Mine = 22, StormLimit = 2;
        public const float BarrelRadius = 14, MineRadius = 16, MineTrigger = 3.35f;
        public const float MineArming = .6f;
        public int StormsIssued { get; private set; }
        public int StormsFired { get; private set; }
        int nextStorm = 180 + 60 * 20;

        // A single race-wide inventory, separate from the reusable per-player
        // decks. Loot transfers an existing charge. Clearing one with a cowbell
        // never restores the charge. No two can be queued for the same leader.
        bool DrawStorm(SimKart k)
        {
            if (StormsIssued >= StormLimit || Tick < nextStorm || k.Place < 4 || k.Last == Chaser ||
                (k.DrawCount - 1) % 3 != (int)(PrizeKey(k,-1) % 3)) return false;
            foreach (var other in Karts)
                if ((other.Item == Chaser || other.ReserveItem == Chaser) && other.Finished < 0) return false;
            foreach (var item in Items)
                if (item.Type == Chaser) return false;
            StormsIssued++;
            return true;
        }

        partial void DamageScenery(SimPose origin, float radius, int power);

        void BlastArea(SimPose origin, float radius, int power)
        {
            // Light armed plates within sight before cover breaks. A short
            // fuse lets the chain travel without recursive blast processing.
            foreach (var item in Items)
            {
                if (item.Type != Mine || item.Life <= 0 || item.Age < MineArming || item.Ignited) continue;
                float dx=item.X-origin.X, dy=item.Y-origin.Y, dz=item.Z-origin.Z;
                if (dx*dx+dy*dy+dz*dz > radius*radius ||
                    ClearFraction(origin,new SimPose{X=item.X,Y=item.Y,Z=item.Z}) < 1) continue;
                item.Ignited = true;
                item.Life = Math.Min(.17f,item.Life);
            }
            DamageScenery(origin,radius,power);
        }

        float MoveWithBlast(SimKart k, float dx, float dz)
        {
            ApplyHook(k,ref dx,ref dz);
            if (k.BlastX != 0 || k.BlastZ != 0)
            {
                dx += k.BlastX * Dt;
                dz += k.BlastZ * Dt;
                k.BlastX *= .898f;
                k.BlastZ *= .898f;
                if (k.BlastX*k.BlastX + k.BlastZ*k.BlastZ < .04f) k.BlastX = k.BlastZ = 0;
            }
            return MoveBody(k, dx, dz);
        }

        static void Blowback(SimKart k, SimPose center, float impulse)
        {
            float dx = k.X-center.X, dz = k.Z-center.Z;
            float distance = (float)Math.Sqrt(dx*dx + dz*dz);
            if (distance < .01f)
            {
                dx = -Sin(k.Heading);
                dz = -Cos(k.Heading);
                distance = 1;
            }
            k.BlastX = impulse * dx / distance;
            k.BlastZ = impulse * dz / distance;
            k.BumpForce = Clamp(impulse / 32, .25f, 1);
        }

        // The barrel bursts on the first wall, another driver or its fuse.
        // A mine arms only after its owner has had time to clear the plate.
        // Once armed even the owner can trigger it on another lap.
        void UpdateExplosive(SimItem o)
        {
            if (o.Type == Mine)
            {
                if ((o.Life <= 0 && !o.Ignited) || o.Age < MineArming) return;
            }
            else if (o.Life > 0)
            {
                FlyItem(o);
                if (o.Life <= 0) return; // Off the map or in water.
            }
            var center = new SimPose { X=o.X, Y=o.Y, Z=o.Z };
            if (o.Life > 0 && !o.Impact)
            {
                bool triggered = false;
                foreach (var k in Karts)
                {
                    if ((o.Type == Barrel && o.Owner == k.Seat) || k.Down || k.Finished >= 0 ||
                        k.Air > 0 || k.Rail ||
                        !Nearby(k,o.X,o.Y-.65f,o.Z,MineTrigger) || ClearFraction(center,PulseOrigin(k)) < 1) continue;
                    triggered = true;
                    break;
                }
                if (!triggered) return;
            }
            bool mine = o.Type == Mine;
            float radius = mine ? MineRadius : BarrelRadius;
            o.Life = 0;
            Signal(Karts[o.Owner], o.Type, center, radius);
            foreach (var k in Karts)
            {
                if (!Nearby(k,o.X,o.Y,o.Z,radius) || ClearFraction(center,PulseOrigin(k)) < 1) continue;
                float dx = k.X-o.X, dy = k.Y-o.Y, dz = k.Z-o.Z;
                float strength = 1 - (float)Math.Sqrt(dx*dx + dy*dy + dz*dz)/radius;
                if (!Hit(k,mine ? "Land mine!" : "Boom!",.33f + .47f*strength,.67f - .43f*strength,true)) continue;
                k.BumpedAt = Time;
                Blowback(k,center,9 + 24*strength);
                Hurt(k, (int)(8 + (mine ? 24 : 31)*strength), (int)(14 + (mine ? 38 : 49)*strength));
            }
            // Cover protects against this explosion even if it collapses.
            BlastArea(center, radius, mine ? 35 : 60);
        }

        void Drop(SimKart k, bool mine)
        {
            var a = new SimPose { X=k.X, Y=k.Y+.8f, Z=k.Z };
            var b = new SimPose { X=a.X-3.6f*Sin(k.Heading), Y=a.Y, Z=a.Z-3.6f*Cos(k.Heading) };
            float t = ClearFraction(a,b,.32f);
            float x = a.X+(b.X-a.X)*t, z = a.Z+(b.Z-a.Z)*t;
            if (!OnMap(x,z) || !DryLand(x,z)) return;
            var p = TerrainPose(x,z,k.Heading);
            Items.Add(new SimItem {
                Type = mine ? Mine : 1, Owner = k.Seat, Life = mine ? 38 : 19,
                X = x, Y = p.Y + (mine ? .27f : .04f), Z = z, Yaw = k.Heading
            });
        }
    }
}
