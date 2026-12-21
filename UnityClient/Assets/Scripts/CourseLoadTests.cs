using System.Collections;
using Unity.Jobs.LowLevel.Unsafe;
using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class ServiceKart
    {
        // Run in the desktop player so the test includes the exported models,
        // fitted parts, split-screen cameras and HUD that the simulation omits.
        IEnumerator TestCourseLoads()
        {
            Application.logMessageReceived += CheckCourseLog;
            // Guard the shared-memory case even on dedicated GPU test hosts.
            foreach(string gpu in new[]{"Intel(R) UHD Graphics 620","Intel HD Graphics 530",
                "Intel(R) Iris(R) Xe Graphics (RPL-U)","Intel(R) Graphics","Intel(R) Arc(TM) Graphics"})
                if(RaceGraphics.Detect(gpu,32768,15360,12)!=1)
                    throw new System.Exception("Expected Performance for " + gpu);
            if(RaceGraphics.Detect("Intel(R) Arc(TM) A770 Graphics",32768,16384,12)!=3 ||
               RaceGraphics.Detect("Discrete",16384,4096,8)!=2 ||
               RaceGraphics.Detect("llvmpipe",32768,8192,16)!=1)
                throw new System.Exception("Unexpected automatic graphics preset");
            Debug.Log("PASS graphics presets");
            for (int id = 0; id < SimRace.VehicleCount; id++)
            {
                int other = OtherKartRow(id);
                if (!kartIcons[id] || other < 0 || other >= SimRace.VehicleCount ||
                    other / KartColumns == id / KartColumns ||
                    (other % KartColumns != id % KartColumns &&
                     (id + KartColumns < SimRace.VehicleCount || other != SimRace.VehicleCount-1)))
                    throw new System.Exception("Missing preview or unreachable kart row for vehicle " + id);
            }
            Debug.Log($"PASS garage rows and {SimRace.VehicleCount} kart previews");
            foreach(int track in new[] { 2, 6, 7, 8 }) CheckRaceMusic("Encores/"+track);
            autoGas = false;
            // Walk both rows, including the ends. No stand may be missing
            // from the physical layout or out of reach of the aisle.
            for (int slot = 1; slot <= SimWallet.Choices; slot++)
                BuyAtStand(new PaddockBay(), new SimWallet(), slot);
            mode = Mode.Single;
            count = 1;
            int workers = JobsUtility.JobWorkerCount;
            selectedKarts[0] = 0;
            readSetup[0,0] = true;
            setups[0,0] = new SimSetup(0);
            yield return CheckCourseLoad(2); // Solo timer and a course with an encore.
            if (JobsUtility.JobWorkerCount != workers)
                throw new System.InvalidOperationException("Solo race changed the next race's worker count");
            Debug.Log("PASS solo race and worker restoration");
            wallets[0] = new SimWallet();
            count = 2;
            selectedKarts[0] = 20; // C8 Z06
            selectedKarts[1] = 21; // Skyline GT-R R34
            for (int wing = 1; wing <= 2; wing++)
            {
                for (int seat = 0; seat < count; seat++)
                {
                    int vehicle = selectedKarts[seat];
                    readSetup[seat,vehicle] = true;
                    setups[seat,vehicle] = new SimSetup(0).Part(1,wing);
                }
                yield return CheckCourseLoad(7); // Towne West Mall
            }

            // Load all three new models together, including their fitted tires,
            // suspension and wings. Keep the two published Mall repros above.
            count = 3;
            int[] classics = { SimRace.FunkWagon, SimRace.Granada, SimRace.Delta88 };
            for (int seat = 0; seat < count; seat++)
            {
                int vehicle = selectedKarts[seat] = classics[seat];
                wallets[seat] = new SimWallet();
                readSetup[seat,vehicle] = true;
                setups[seat,vehicle] = new SimSetup(0).Part(0,2).Part(1,seat==1?1:2).Part(2,1);
            }
            yield return CheckCourseLoad(7);
            Debug.Log("PASS Funk Wagon, Granada and Delta 88 with upgrades");
            mode = Mode.Cup;
            count = 4;
            for (int seat = 0; seat < count; seat++)
            {
                wallets[seat] = new SimWallet();
                selectedKarts[seat] = seat == 3 ? 19 : seat;
                readSetup[seat,selectedKarts[seat]] = true; // Stock, independent of saved tuning
            }
            foreach (var cup in roster.Cups)
                for (round = 0; round < cup.Tracks.Length; round++)
                    yield return CheckCourseLoad(cup.Tracks[round]);

            Debug.Log("PASS course loads");
            Application.Quit(0);
        }

        static void CheckRaceMusic(string path)
        {
            var clip = Resources.Load<AudioClip>(path);
            if (!clip || clip.loadType != AudioClipLoadType.CompressedInMemory)
                throw new System.InvalidOperationException("Check race music import settings for " + path);
        }

        static void BuyAtStand(PaddockBay bay, SimWallet wallet, int slot)
        {
            int index = System.Array.IndexOf(PaddockBay.Stands, slot);
            float z = PaddockBay.StandZ(index) - bay.Position.y;
            int expected = wallet.Offer(bay.Order,slot);
            bay.Walk(index < PaddockBay.LeftCount ? Vector2.left : Vector2.right, .25f);
            bay.Walk(z < 0 ? Vector2.down : Vector2.up, Mathf.Abs(z) / PaddockBay.WalkSpeed);
            if (bay.Nearby != index || bay.Position.y >= PaddockBay.Gate || !bay.Buy(wallet) || bay.Order != expected)
                throw new System.InvalidOperationException($"Unreachable paddock stand {slot}");
        }

        void CheckStandTags(int seat)
        {
            var panel=race.PaddockPanel(seat);
            float h=count>2?560:760, w=h*Screen.width*panel.width/(Screen.height*panel.height);
            Rect below=default;
            for(int j=0;j<PaddockBay.Stands.Length;j++)
            {
                var point=race.PricePoint(seat,j);
                var tag=StandTag(j,point,w,h);
                if(point.z<=0 || tag.y<49 || tag.yMax>h-78 || tag.x<0 || tag.xMax>w ||
                   (j!=0 && j!=PaddockBay.LeftCount && tag.yMax>below.y))
                    throw new System.InvalidOperationException($"Obscured paddock stand {j} on seat {seat}");
                below=tag;
            }
        }

        IEnumerator CheckCourseLoad(int id)
        {
            int workers = JobsUtility.JobWorkerCount;
            if (count == 1 && RaceGraphics.Fast && !RaceGraphics.CustomWorkers)
                workers = Mathf.Min(workers,3);
            course = id;
            CheckRaceMusic("Ported/soundtrack/"+MusicTrack);
            Debug.Log($"Testing course {id} {roster.Courses[id].Name} with {count} players, wing {setups[0,selectedKarts[0]].Wing}");
            Load(raceSeed:42);
            while (launchPending) yield return null;
            if (page != Page.Paddock || raceHUD == null || sim?.Track.Id != id || !sim.LeMans)
                throw new System.InvalidOperationException($"Course {id} failed to launch. {error}");
            if (sim.Finds.Length != 36)
                throw new System.InvalidOperationException($"Course {id} has {sim.Finds.Length} on-foot pickups");
            for (int i = 0; i < count; i++)
            {
                CheckStandTags(i);
                if (locals[i].Vehicle != selectedKarts[i] || locals[i].Setup.Code != setups[i,selectedKarts[i]].Code)
                    throw new System.InvalidOperationException($"Course {id}, seat {i} loaded the wrong setup");
            }

            yield return null;
            if (JobsUtility.JobWorkerCount != workers || !sound.SongQueued)
                throw new System.InvalidOperationException("Unexpected worker count or music during paddock");
            if (sim.Tick != 0 || !sim.InSafeZone(locals[0]))
                throw new System.InvalidOperationException("Drivers left the safe zone while buying");
            bool buy = mode == Mode.Single;
            // Independent two-race budget for the last two Cosmo venues.
            if (id == 18)
                for (int i = 0; i < count; i++) wallets[i] = new SimWallet();
            int before = wallets[0].Cash;
            if (buy)
            {
                // Swap stands on the second pass. Spend exactly $1,000 each.
                for (int i = 0; i < count; i++)
                {
                    BuyAtStand(bays[i], wallets[i], locals[i].Setup.Wing == i+1 ? 8 : 9);
                    bays[i].Ready = true;
                }
            }
            else
            {
                if (id == 7)
                    for (int i = 0; i < count; i++) BuyAtStand(bays[i], wallets[i], 10+i);
                if (id == 0)
                {
                    // Leave seat 2's balance for the $850 portal gun at the Mall.
                    BuyAtStand(bays[0], wallets[0], 14);
                    BuyAtStand(bays[1], wallets[1], 15);
                    BuyAtStand(bays[3], wallets[3], 16);
                }
                if (id == 18)
                    for (int i = 0; i < count; i++) BuyAtStand(bays[i], wallets[i], 17+i);
                if (id == 19)
                {
                    BuyAtStand(bays[0], wallets[0], 21);
                    BuyAtStand(bays[1], wallets[1], 13); // Original spike strip slot
                    BuyAtStand(bays[2], wallets[2], 19);
                    BuyAtStand(bays[2], wallets[2], SimWallet.Choices); // Add armor to smoke
                }
                buyUntil = Time.realtimeSinceStartup; // Exercise automatic checkout.
            }
            yield return null;
            if (page != Page.Race || wallets[0].Cash != before - SimWallet.Cost(bays[0].Order))
                throw new System.InvalidOperationException($"Course {id} failed paddock checkout");
            for (int i = 0; i < count; i++)
                if (locals[i].Find != SimWallet.Weapon(bays[i].Order) ||
                    locals[i].Armor != SimWallet.Armor(bays[i].Order) || race.View(i).orthographic)
                    throw new System.InvalidOperationException("Wrong equipment at the start");
            yield return null; // Draw the on-foot HUD before driving to the cars.
            if (count == 1 || (count == 4 && id == 0))
                yield return ControlsCheck.CheckFootViews(race, input, locals);
            int[] gas = new int[count];
            for (int i = 0; i < count; i++) gas[i] = 1;
            for (int t = sim.Tick; t < 330; t++) Step(gas);
            if (sound.SongQueued) throw new System.InvalidOperationException("Song still queued after green light");
            yield return null;
            foreach (var k in locals)
                if (k.GridStart || k.Running)
                    throw new System.InvalidOperationException($"Course {id}, seat {k.Seat} failed to board");
            if (id == 0) yield return CheckMeleeAndRespawn();
            if (id == 18 || id == 19) yield return CheckFieldGear(id);
            DisposeWorld();
            Go(Page.Title);
            yield return null; // Let Unity destroy the previous world.
        }

        IEnumerator CheckFieldGear(int id)
        {
            // Use the actual purchases and four local views. Keep the two
            // ends of the snaphook close and the other tools in clear lanes.
            int[] input = new int[count];
            float[] stations = id == 18 ? new[] { 95f, 140f, 107f, 180f } : new[] { 110f, 80f, 155f, 210f };
            for (int i = 0; i < count; i++)
            {
                var k = locals[i];
                k.Distance = stations[i];
                k.Cut = -1;
                k.Lane = k.Speed = k.Height = k.Air = 0;
                var p = sim.Sample(k.Distance);
                k.X = p.X; k.Y = p.Y; k.Z = p.Z;
                k.Heading = k.Motion = k.RoadYaw = p.Yaw;
                input[i] = 8 << 5;
            }
            Step(input);
            if (id == 18)
            {
                var a = locals[0];
                var b = locals[2];
                a.Heading = a.Motion = Mathf.Atan2(b.X-a.X,b.Z-a.Z);
            }
            for (int i = 0; i < count; i++) input[i] = 512 << 5;
            Step(input);
            int first = locals[0].Seat, second = locals[1].Seat, third = locals[2].Seat;
            if (sim.Smokes[third] == null || (id == 18
                    ? sim.Hooks[first]?.Target != third || sim.Hooks[second]?.Kind != SimRace.Grapple ||
                      sim.Claymores[locals[3].Seat] == null
                    : sim.SpringPads[first] == null || sim.Strips[second] == null))
                throw new System.InvalidOperationException($"Equipment deployment failed on course {id}");
            yield return null; // Tethers and grenade in flight
            System.Array.Clear(input, 0, count);
            for (int i = 0; i < SimRace.SmokeFlight; i++) Step(input);
            yield return null; // Smoke bloom and armed traps
            input[1] = SimRace.DodgeInput;
            input[2] = 1 | SimRace.SlideInput;
            input[3] = SimRace.SprintInput;
            Step(input);
            if (!locals[1].Rolling || !locals[2].Sliding || !locals[3].Sprinting)
                throw new System.InvalidOperationException($"On-foot movement failed on course {id}");
            input[1] = input[2] = 0;
            for (int i = 0; i < 10; i++) Step(input);
            yield return null;
            Debug.Log($"PASS field gear and movement on course {id}");
        }

        IEnumerator CheckMeleeAndRespawn()
        {
            // Exercise the handheld models, swing trails, audio and HUD
            // outside the safe zone, then draw the return from a late lap.
            int[] input = new int[count];
            for (int i = 0; i < count; i++)
            {
                var k = locals[i];
                k.Distance = sim.Length * 2 + 80 + i * 15;
                k.Lap = 3;
                k.Cut = -1;
                k.Lane = k.Speed = 0;
                var p = sim.Sample(k.Distance);
                k.X = p.X; k.Y = p.Y; k.Z = p.Z;
                k.Heading = k.Motion = p.Yaw;
                input[i] = 8 << 5;
            }
            Step(input);
            for (int i = 0; i < count; i++) input[i] = 512 << 5;
            Step(input);
            foreach (int i in new[] { 0, 1, 3 })
                if (!SimRace.SportsGear(locals[i].Find) || locals[i].PulseAt != sim.Time)
                    throw new System.InvalidOperationException($"Melee swing failed for seat {i}");
            yield return null;
            yield return null;
            var driver = locals[0];
            sim.Hurt(driver, SimKart.MaxHealth, 0);
            if (!driver.Down) throw new System.InvalidOperationException("Missed knockout");
            yield return null;
            System.Array.Clear(input, 0, input.Length);
            for (int t = sim.Tick; t < driver.ReviveTick; t++) Step(input);
            if (driver.Down || !driver.Running || driver.Parked != null || driver.Lap != 1 || !sim.InSafeZone(driver))
                throw new System.InvalidOperationException("Incorrect knockout respawn");
            yield return null;
            Debug.Log("PASS melee and on-foot restart");
        }

        void CheckCourseLog(string message, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                Application.Quit(1);
        }
    }
}
