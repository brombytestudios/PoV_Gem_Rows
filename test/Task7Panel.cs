// Aufgabe 7: Fenster. Offline pruefbar: Patches greifen (oder sind offline vermerkt), Gem-Inventar-Zellen gelangen nie
// ins Board, Platz-IDs, Tauschen im Gem-Inventar. Das Fenster selbst prueft der Nutzer im Spiel.
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void Task7(Harmony harmony)
    {
        System.Console.WriteLine("Aufgabe 7");
        var missing = new List<string>();
        var skipped = new List<string>();
        foreach (MethodBase m in RowPanel.Targets())
        {
            string name = m == null ? "(fehlt)" : m.DeclaringType.FullName + "." + m.Name;
            Patches info = m == null ? null : Harmony.GetPatchInfo(m);
            if (m != null && RowPatches.OfflineSkipped.Contains(name)) { skipped.Add(name); continue; }
            if (info == null || !info.Owners.Contains(harmony.Id)) missing.Add(name);
        }
        Ok(missing.Count == 0 && RowPanel.Targets().Count >= 8,
            "Panel_PatchesApply (" + RowPanel.Targets().Count + " Ziele" + (skipped.Count > 0 ? ", offline uebersprungen: " + string.Join(", ", skipped.ToArray()) : "")
            + (missing.Count > 0 ? ", FEHLEN: " + string.Join(", ", missing.ToArray()) : "") + ")");

        object b = Pov.FreshBoard();
        Pov.CellsOf(b)["gstash:3"] = Inst("wide");
        Ok(RowRules.Check(Pov.CellsOf(b)) == RowRules.Socket, "Check_RefusesStashKey");

        // Seit 1.0.1 gibt es Extra-Plaetze ueber 23 (Grenze prueft der Aufrufer gegen GemStash.Count).
        Ok(RowPanel.StashSlot("gstash:0") == 0 && RowPanel.StashSlot("gstash:23") == 23 && RowPanel.StashSlot("gstash:29") == 29
            && RowPanel.StashSlot("gstash:-1") == -1 && RowPanel.StashSlot("gstash:x") == -1
            && RowPanel.StashSlot("r0s0") == -1 && RowPanel.StashSlot(null) == -1, "StashSlot_Parses");

        GemStash st = GemStash.Parse("a~1~1~0||c~3~1~0");
        st.Swap(0, 1);
        bool moved = st.Slots[0] == "" && st.Slots[1] == "a~1~1~0";
        st.Swap(1, 2);
        Ok(moved && st.Slots[1] == "c~3~1~0" && st.Slots[2] == "a~1~1~0", "Stash_Swap");
    }
}
