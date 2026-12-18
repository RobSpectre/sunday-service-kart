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

        static void BuyAtStand(PaddockBay bay, SimWallet wallet, int slot)
        {
            int index = System.Array.IndexOf(PaddockBay.Stands, slot);
            int step = index % PaddockBay.Row - PaddockBay.Middle;
            bay.Walk(index < PaddockBay.Row ? Vector2.left : Vector2.right, .25f);
            for (int n = 0; n < Mathf.Abs(step); n++)
                bay.Walk(step < 0 ? Vector2.down : Vector2.up, PaddockBay.Pitch / PaddockBay.WalkSpeed);
            if (!bay.Buy(wallet) || bay.Order != slot)
                throw new System.InvalidOperationException($"Unreachable paddock stand {slot}");
        }

        IEnumerator CheckCourseLoad(int id)
        {
            course = id;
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
            DisposeWorld();
            Go(Page.Title);
            yield return null; // Let Unity destroy the previous world.
        }

        void CheckCourseLog(string message, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                Application.Quit(1);
        }
    }
}
