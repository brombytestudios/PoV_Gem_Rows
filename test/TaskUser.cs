// Entscheidungen des Nutzers vom 04.12.2026 (ueber den Hauptchat): 1 = Fluch + Curse Cast + Meta-Trigger erlaubt,
// 3 = Eitr-/Ausdaueranzeige zurueck in den Fensterkopf (nur der Kapazitaetsteil faellt weg).
using System;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void TaskUser()
    {
        System.Console.WriteLine("Nutzer-Entscheidungen");
        object b = OpenAll(Pov.FreshBoard());
        Pov.CellsOf(b)["r0s0"] = Inst("curse-armour");
        Pov.CellsOf(b)["r0s1"] = Inst("activate-hit");
        Pov.CellsOf(b)["r0s2"] = Inst("tech-curse-cast");
        Pov.CellsOf(b)["r1s0"] = Inst("curse-time");
        Pov.CellsOf(b)["r1s1"] = Inst("plain-trigger");
        Pov.CellsOf(b)["r1s2"] = Inst("tech-curse-cast");
        var evicted = Migration.Repair(b);
        Ok(evicted.Count == 1 && Pov.CellsOf(b).Contains("r0s1") && Pov.CellsOf(b).Contains("r0s2") && !Pov.CellsOf(b).Contains("r1s2"),
            "Repair_KeepsCurseCastWithMetaTrigger (" + evicted.Count + " entfernt)");

        // PoVs Kopfzeile (GemBoardPanel.Refresh), Beschriftungen wie Wiki.Wrap sie verlinkt.
        string budget = "<link=\"gem:capacity\"><color=#9cf>Capacity</color></link>: <color=#e8c06a>12 / 20</color>    "
            + "<link=\"gem:reserve\"><color=#9cf>Reserved eitr</color></link>: <color=#7fb8ff>30</color>\n"
            + "Attack stamina: <color=#e8c06a>+5%</color>    Block stamina: <color=#e8c06a>+0%</color>";
        string stripped = RowPanel.StripCapacity(budget);
        Ok(stripped.StartsWith("<link=\"gem:reserve\">", StringComparison.Ordinal) && stripped.Contains("Attack stamina")
            && !stripped.Contains("Capacity") && RowPanel.StripCapacity(stripped) == stripped && RowPanel.StripCapacity("anders") == "anders" && RowPanel.StripCapacity(null) == null,
            "Header_StripsCapacityKeepsEitr");
    }
}
