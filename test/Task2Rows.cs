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
        Ok(Pov.CellOf("r9s5") != null && Pov.CellOf("c00") == null && sealedCount == 0,
            "Cells_Has60RowCells (sealed " + sealedCount + ")");

        object fresh = Pov.FreshBoard();
        Ok(Pov.IsOpen(fresh, "r2s5") && !Pov.IsOpen(fresh, "r3s0"), "Fresh_OpensFirstThreeRows");

        var nb = new List<string>();
        foreach (object c in (IEnumerable)AccessTools.Method(Pov.GemBoardType, "Neighbours").Invoke(null, new[] { Pov.CellOf("r1s0") }))
            nb.Add(Pov.CellId(c));
        nb.Sort(StringComparer.Ordinal);
        bool adj = (bool)AccessTools.Method(Pov.GemBoardType, "Adjacent").Invoke(null, new[] { Pov.CellOf("r1s0"), Pov.CellOf("r2s0") });
        Ok(string.Join(",", nb.ToArray()) == "r1s1,r1s2,r1s3,r1s4,r1s5" && !adj, "Neighbours_SameRowOnly (" + string.Join(",", nb.ToArray()) + ")");

        object eff = Defs["spell-area"];
        object b = Pov.FreshBoard();
        Pov.CellsOf(b)["r0s0"] = InstOf(eff);
        Pov.CellsOf(b)["r0s1"] = Inst("activate-hit");
        object sc = Pov.Resolve(b, 100f, 100f, 1f, 100f);
        object input = Pov.NodeInput(Node(sc, "r0s0"));
        object b2 = Pov.FreshBoard();
        Pov.CellsOf(b2)["r0s0"] = InstOf(eff);
        Pov.CellsOf(b2)["r1s1"] = Inst("activate-hit");
        object sc2 = Pov.Resolve(b2, 100f, 100f, 1f, 100f);
        Ok(input != null && Pov.CellId(Pov.NodeCell(input)) == "r0s1" && Pov.NodeInput(Node(sc2, "r0s0")) == null,
            "Resolve_TriggerFeedsEffectInRow (" + Pov.DefId(eff) + ")");

        object b3 = Pov.FreshBoard();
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
