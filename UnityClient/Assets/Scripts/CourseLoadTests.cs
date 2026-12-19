using System.Collections;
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
            foreach(int track in new[] { 2, 6, 7, 8 }) CheckRaceMusic("Encores/"+track);
            autoGas = false;
            // Walk both rows, including the ends. No stand may be missing
            // from the physical layout or out of reach of the aisle.
            for (int slot = 1; slot <= SimWallet.Choices; slot++)
                BuyAtStand(new PaddockBay(), new SimWallet(), slot);
            mode = Mode.Single;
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
            float z = PaddockBay.StandZ(index);
            bay.Walk(index < PaddockBay.LeftCount ? Vector2.left : Vector2.right, .25f);
            bay.Walk(z < 0 ? Vector2.down : Vector2.up, Mathf.Abs(z) / PaddockBay.WalkSpeed);
            if (!bay.Buy(wallet) || bay.Order != slot)
                throw new System.InvalidOperationException($"Unreachable paddock stand {slot}");
        }

        IEnumerator CheckCourseLoad(int id)
        {
            course = id;
            CheckRaceMusic("Ported/soundtrack/"+MusicTrack);
            Debug.Log($"Testing course {id} {roster.Courses[id].Name} with {count} players, wing {setups[0,selectedKarts[0]].Wing}");
            Load(raceSeed:42);
            while (launchPending) yield return null;
            if (page != Page.Paddock || raceHUD == null || sim?.Track.Id != id || !sim.LeMans)
                throw new System.InvalidOperationException($"Course {id} failed to launch. {error}");
            for (int i = 0; i < count; i++)
                if (locals[i].Vehicle != selectedKarts[i] || locals[i].Setup.Code != setups[i,selectedKarts[i]].Code)
                    throw new System.InvalidOperationException($"Course {id}, seat {i} loaded the wrong setup");

            yield return null;
            if (sim.Tick != 0 || !sim.InSafeZone(locals[0]))
                throw new System.InvalidOperationException("Drivers left the safe zone while buying");
            bool buy = mode == Mode.Single;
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
                buyUntil = Time.realtimeSinceStartup; // Exercise automatic checkout.
            }
            yield return null;
            if (page != Page.Race || wallets[0].Cash != before - SimWallet.Cost(bays[0].Order))
                throw new System.InvalidOperationException($"Course {id} failed paddock checkout");
            for (int i = 0; i < count; i++)
                if (locals[i].Find != SimWallet.Weapon(bays[i].Order))
                    throw new System.InvalidOperationException("Wrong equipment at the start");
            yield return null; // Draw the on-foot HUD before driving to the cars.
            int[] gas = new int[count];
            for (int i = 0; i < count; i++) gas[i] = 1;
            for (int t = sim.Tick; t < 330; t++) Step(gas);
            yield return null;
            foreach (var k in locals)
                if (k.GridStart || k.Running)
                    throw new System.InvalidOperationException($"Course {id}, seat {k.Seat} failed to board");
            if (id == 0) yield return CheckMeleeAndRespawn();
            DisposeWorld();
            Go(Page.Title);
            yield return null; // Let Unity destroy the previous world.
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
