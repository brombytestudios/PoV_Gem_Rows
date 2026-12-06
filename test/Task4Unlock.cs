// Aufgabe 4 (seit 2.0.0): Freischalt-Stand je Biom, offene Zellen, Kosten. Ersetzt die Chisel-Tests von 1.x.
using System;
using System.Collections.Generic;
using System.Linq;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static UnlockState U(params Step[] steps) { var u = new UnlockState(); foreach (Step s in steps) u.Done.Add(s); return u; }

    static void Task4()
    {
        System.Console.WriteLine("Aufgabe 4 (Freischaltung)");
        UnlockState rt = UnlockState.Parse(U(Step.Ring3, Step.Col1).Serialize());
        Ok(U(Step.Ring3, Step.Col1).Serialize() == "v1|Col1,Ring3" && rt.Has(Step.Col1) && rt.Has(Step.Ring3) && rt.Done.Count == 2,
            "Parse_RoundTrip (" + U(Step.Ring3, Step.Col1).Serialize() + ")");
        UnlockState junk = UnlockState.Parse("v1|Col1,Bogus,,3,Ring9, Col2 ");
        Ok(junk.Has(Step.Col1) && junk.Has(Step.Col2) && junk.Done.Count == 2 && UnlockState.Parse(null).Done.Count == 0
            && UnlockState.Parse("garbage").Done.Count == 0, "Parse_IgnoresJunk (" + junk.Serialize() + ")");

        UnlockState none = new UnlockState();
        Ok(Unlocks.CellOpen(none, "r0s0") && Unlocks.CellOpen(none, "r5s0") && !Unlocks.CellOpen(none, "r6s0") && !Unlocks.CellOpen(none, "r0s1")
            && !Unlocks.CellOpen(none, "ra0") && !Unlocks.CellOpen(none, "rb0") && !Unlocks.CellOpen(none, "home:x"), "CellOpen_Start");
        UnlockState c3 = U(Step.Col3);
        Ok(Unlocks.CellOpen(c3, "r0s3") && Unlocks.CellOpen(c3, "r5s3") && !Unlocks.CellOpen(c3, "r6s3") && Unlocks.CellOpen(c3, "ra2")
            && Unlocks.CellOpen(c3, "rb2") && !Unlocks.CellOpen(c3, "ra3") && !Unlocks.CellOpen(c3, "r0s2"), "Col3_OpensColumnAndAuraCol3");
        UnlockState r78 = U(Step.Rows78), r78c1 = U(Step.Rows78, Step.Col1);
        Ok(Unlocks.CellOpen(r78, "r6s0") && Unlocks.CellOpen(r78, "r7s0") && !Unlocks.CellOpen(r78, "r6s1") && Unlocks.CellOpen(r78c1, "r7s1"),
            "Rows78_OpensMainsOnly");

        HashSet<string> oc = Unlocks.OpenCells(U(Step.Col1));
        Ok(Unlocks.OpenCells(none).Count == 0 && oc.Count == 8 && oc.Contains("r0s1") && oc.Contains("r5s1") && oc.Contains("ra0") && oc.Contains("rb0")
            && !oc.Contains("r0s0"), "OpenCells_WithoutStartOpen (" + oc.Count + ")");

        Ok(none.RingCount == 2 && U(Step.Ring3).RingCount == 3 && U(Step.Ring3, Step.Ring4).RingCount == 4 && U(Step.Ring4).RingCount == 2
            && U(Step.Ring3, Step.Ring4, Step.Ring5, Step.Ring6).RingCount == 6, "RingCount_Consecutive");
        Ok(Unlocks.CanBuy(none, Step.Ring4) != null && Unlocks.CanBuy(U(Step.Ring3), Step.Ring4) == null && Unlocks.CanBuy(U(Step.Col1), Step.Col1) != null
            && Unlocks.CanBuy(none, Step.Col5) == null, "CanBuy_RingsInOrderAndOnce");

        Ok(Unlocks.StepForCell(none, "r6s3") == Step.Rows78 && Unlocks.StepForCell(none, "r2s3") == Step.Col3 && Unlocks.StepForCell(none, "rb4") == Step.Col5
            && Unlocks.StepForCell(r78, "r6s2") == Step.Col2 && Unlocks.StepForCell(none, "r0s0") == null, "StepForCell");

        Cost cost = Cost.Parse(Step.Col5, 130, "TrophySeekerQueen:1, PT_BrandQueen:1,Eitr:10,BlackCore:5");
        var have = new Dictionary<string, int> { { "TrophySeekerQueen", 1 }, { "Eitr", 10 }, { "BlackCore", 3 } };
        Func<string, int> H = delegate (string p) { int n; return have.TryGetValue(p, out n) ? n : 0; };
        List<string> miss = Cost.Missing(cost, H, 118);
        Ok(miss.Count == 3 && miss.Contains(Cost.LevelKey) && miss.Contains("PT_BrandQueen") && miss.Contains("BlackCore"), "Missing_LevelAndItems (" + string.Join(",", miss.ToArray()) + ")");
        have["PT_BrandQueen"] = 1; have["BlackCore"] = 5;
        Ok(Cost.Missing(cost, H, 130).Count == 0, "Missing_None");
        Cost odd = Cost.Parse(Step.Col1, 1, "Flint, :3,DeerHide:x,Wood:-2,Stone:2");
        Ok(odd.Items.Count == 2 && odd.Items[0].Key == "Flint" && odd.Items[0].Value == 1 && odd.Items[1].Key == "Stone", "Cost_ParseIgnoresJunk");

        bool allOk = true; var bad = new List<string>();
        foreach (Step s in Enum.GetValues(typeof(Step)))
        {
            Cost d = Cost.Parse(s, UnlockDefaults.Level(s), UnlockDefaults.CostText(s));
            if (d.Items.Count < 3 || !d.Items.Any(i => i.Key.StartsWith("Trophy") || i.Key.StartsWith("PT_EssenceOf")) || !d.Items.Any(i => i.Key.StartsWith("PT_Brand"))) { allOk = false; bad.Add(s.ToString()); }
        }
        Ok(allOk && Enum.GetValues(typeof(Step)).Length == 11 && UnlockDefaults.Level(Step.Rows78) == 190 && UnlockDefaults.Level(Step.Col4) == 97
            && UnlockDefaults.Level(Step.Ring3) == 43, "DefaultCosts_AllSteps (" + string.Join(",", bad.ToArray()) + ")");
    }
}
