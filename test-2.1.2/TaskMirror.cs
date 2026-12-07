// Aufgabe 6 des 2.0-Plans: Freischalt-Stand in PoVs BoardState.Unlocked spiegeln, gesperrte Zellen raeumen.
using System.Collections.Generic;
using System.Linq;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void TaskMirror()
    {
        System.Console.WriteLine("Spiegel und Reparatur 2.0");
        object b = Pov.FreshBoard();
        HashSet<string> un = Pov.UnlockedOf(b);
        un.Add("r3s4"); un.Add("ra5"); un.Add("home:spell-granted"); un.Add("c05");
        Unlocks.Mirror(b, U(Step.Col1));
        Ok(un.Contains("r0s1") && un.Contains("r5s1") && un.Contains("ra0") && un.Contains("rb0") && !un.Contains("r3s4") && !un.Contains("ra5")
            && un.Contains("home:spell-granted") && un.Contains("c05") && Pov.IsOpen(b, "r2s1") && !Pov.IsOpen(b, "r2s2"),
            "Mirror_AddsRemovesKeepsForeign (" + string.Join(",", un.OrderBy(x => x).ToArray()) + ")");

        object rb = Pov.FreshBoard();
        Unlocks.Mirror(rb, U(Step.Col2));
        Pov.CellsOf(rb)["r0s0"] = Inst("spell-area");
        Pov.CellsOf(rb)["r0s2"] = Inst("wide");          // offen (Col2)
        Pov.CellsOf(rb)["r0s1"] = Inst("wide");          // gesperrt
        Pov.CellsOf(rb)["ra0"] = Inst("rune-aura");      // gesperrt
        Pov.CellsOf(rb)["ra1"] = Inst("rune-aura");      // offen (Col2)
        Pov.CellsOf(rb)["r1s0"] = Inst("rune-aura");     // Aura in einer Reihe
        Pov.CellsOf(rb)["r6s0"] = Inst("spell-area");    // Reihe 7 gesperrt
        List<string> ev = Migration.Repair(rb);
        Ok(ev.Count == 4 && Pov.CellsOf(rb).Contains("r0s0") && Pov.CellsOf(rb).Contains("r0s2") && Pov.CellsOf(rb).Contains("ra1")
            && !Pov.CellsOf(rb).Contains("r0s1") && !Pov.CellsOf(rb).Contains("ra0") && !Pov.CellsOf(rb).Contains("r1s0") && !Pov.CellsOf(rb).Contains("r6s0"),
            "Repair_LockedAndAuraRules (" + ev.Count + " entfernt)");

        var d = new Dictionary<string, string>();
        d[UnlockState.Key] = U(Step.Col3, Step.Rows78).Serialize();
        object st = Pov.FreshBoard();
        Migration.AfterLoad(d, st);
        Ok(Pov.IsOpen(st, "r1s3") && Pov.IsOpen(st, "r7s3") && Pov.IsOpen(st, "rb2") && !Pov.IsOpen(st, "r1s2"), "AfterLoad_MirrorsUnlocks");
    }
}
