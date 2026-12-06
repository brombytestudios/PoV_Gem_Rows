// Aufgabe 2: Reihen-Zellen und Nachbarschaft.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void Task2()
    {
        System.Console.WriteLine("Aufgabe 2");
        Ok(installed > 0, "Install_PatchesSomething (" + installed + ", offline uebersprungen: " + string.Join(", ", RowPatches.OfflineSkipped.ToArray()) + ")");

        int sealedCount = (int)AccessTools.PropertyGetter(Pov.GemBoardType, "SealedCount").Invoke(null, null);
        Ok(Pov.CellOf("r7s6") != null && Pov.CellOf("r0s6") != null && Pov.CellOf("ra5") != null && Pov.CellOf("rb5") != null
            && Pov.CellOf("c00") == null && sealedCount == 0 && Rows.CellsNow().Length == 68,
            "Cells_8x7PlusAura (sealed " + sealedCount + ", Zellen " + Rows.CellsNow().Length + ")");
        Ok(Pov.CellOf("r8s0") == null && Pov.CellOf("r9s5") == null && !Rows.IsRowCell("r8s0") && !Rows.IsRowCell("r0s7"),
            "Parse_RejectsOld10Rows");
        var ids = new HashSet<string>();
        foreach (object c in Rows.CellsNow()) ids.Add(Pov.CellId(c));
        Ok(ids.Count == 68 && Rows.IsAuraCell("ra0") && Rows.IsAuraCell("rb5") && !Rows.IsAuraCell("ra6") && !Rows.IsAuraCell("r0s0")
            && Rows.IsBoardCell("r7s6") && Rows.IsBoardCell("rb0") && !Rows.IsBoardCell("home:x"), "Ids_UniqueAndKinds");

        object fresh = Pov.FreshBoard();
        Ok(Pov.IsOpen(fresh, "r5s0") && !Pov.IsOpen(fresh, "r6s0") && !Pov.IsOpen(fresh, "r0s1") && !Pov.IsOpen(fresh, "ra0") && !Pov.IsOpen(fresh, "rb0"),
            "Fresh_OpensMainsOfSixRowsOnly");

        var nb = new List<string>();
        foreach (object c in (IEnumerable)AccessTools.Method(Pov.GemBoardType, "Neighbours").Invoke(null, new[] { Pov.CellOf("r1s0") }))
            nb.Add(Pov.CellId(c));
        nb.Sort(StringComparer.Ordinal);
        bool adj = (bool)AccessTools.Method(Pov.GemBoardType, "Adjacent").Invoke(null, new[] { Pov.CellOf("r1s0"), Pov.CellOf("r2s0") });
        Ok(string.Join(",", nb.ToArray()) == "r1s1,r1s2,r1s3,r1s4,r1s5,r1s6" && !adj, "Neighbours_SameRowOnly (" + string.Join(",", nb.ToArray()) + ")");

        var anb = new List<string>();
        foreach (object c in (IEnumerable)AccessTools.Method(Pov.GemBoardType, "Neighbours").Invoke(null, new[] { Pov.CellOf("ra2") }))
            anb.Add(Pov.CellId(c));
        anb.Sort(StringComparer.Ordinal);
        Func<string, string, bool> Adj = delegate (string a, string b2x)
        { return (bool)AccessTools.Method(Pov.GemBoardType, "Adjacent").Invoke(null, new[] { Pov.CellOf(a), Pov.CellOf(b2x) }); };
        Ok(string.Join(",", anb.ToArray()) == "ra0,ra1,ra3,ra4,ra5,rb0,rb1,rb2,rb3,rb4,rb5" && Adj("ra0", "rb3") && !Adj("r0s0", "ra0") && !Adj("rb0", "r0s1"),
            "Neighbours_AuraArea (" + string.Join(",", anb.ToArray()) + ")");

        object ba = Pov.FreshBoard();
        Pov.UnlockedOf(ba).Add("ra0"); Pov.UnlockedOf(ba).Add("rb4");
        Pov.CellsOf(ba)["ra0"] = Inst("rune-aura");
        Pov.CellsOf(ba)["rb4"] = Inst("aura-reach");
        Pov.CellsOf(ba)["r0s0"] = Inst("spell-area");
        object sca = Pov.Resolve(ba, 100f, 100f, 1f, 100f);
        Ok(Node(sca, "ra0") != null && Pov.NodeSupports(Node(sca, "ra0")).Count == 1 && Pov.NodeSupports(Node(sca, "r0s0")).Count == 0,
            "Resolve_AuraSupportInAuraArea (ra0 " + (Node(sca, "ra0") == null ? "kein Knoten" : Pov.NodeSupports(Node(sca, "ra0")).Count.ToString()) + ", Supports(aura-reach, rune) " + Supports(Defs["aura-reach"], Defs["rune-aura"]) + ")");

        object eff = Defs["spell-area"];
        object b = OpenAll(Pov.FreshBoard());
        Pov.CellsOf(b)["r0s0"] = InstOf(eff);
        Pov.CellsOf(b)["r0s1"] = Inst("activate-hit");
        object sc = Pov.Resolve(b, 100f, 100f, 1f, 100f);
        object input = Pov.NodeInput(Node(sc, "r0s0"));
        object b2 = OpenAll(Pov.FreshBoard());
        Pov.CellsOf(b2)["r0s0"] = InstOf(eff);
        Pov.CellsOf(b2)["r1s1"] = Inst("activate-hit");
        object sc2 = Pov.Resolve(b2, 100f, 100f, 1f, 100f);
        Ok(input != null && Pov.CellId(Pov.NodeCell(input)) == "r0s1" && Pov.NodeInput(Node(sc2, "r0s0")) == null,
            "Resolve_TriggerFeedsEffectInRow (" + Pov.DefId(eff) + ")");

        object b3 = OpenAll(Pov.FreshBoard());
        Pov.CellsOf(b3)["r0s0"] = InstOf(eff);
        Pov.CellsOf(b3)["r1s0"] = InstOf(eff);
        Pov.CellsOf(b3)["r0s2"] = Inst("wide");
        object sc3 = Pov.Resolve(b3, 100f, 100f, 1f, 100f);
        object nsup = Node(sc3, "r0s2");
        Ok(Pov.NodeSupports(Node(sc3, "r0s0")).Count == 1 && Pov.NodeSupports(Node(sc3, "r1s0")).Count == 0, "Resolve_SupportOnlyInRow (r0s0 " + Pov.NodeSupports(Node(sc3, "r0s0")).Count + ", r1s0 " + Pov.NodeSupports(Node(sc3, "r1s0")).Count + ", Support-Knoten " + (nsup == null ? "fehlt" : Pov.NodeState(nsup) + " " + string.Join("/", Pov.NodeWhy(nsup).ToArray())) + ", Supports(wide, spell) " + Supports(Defs["wide"], eff) + ")");

        Rows.LegacyMode = true;
        Pov.ResetCellCache();
        bool legacyOk = Pov.CellOf("c00") != null && Pov.CellOf("r0s0") == null;
        Rows.LegacyMode = false;
        Pov.ResetCellCache();
        Ok(legacyOk && Pov.CellOf("r0s0") != null, "Legacy_SwitchesCells");
    }
}
