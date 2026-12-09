// 1.0.5, Nutzer 05.12. (ueber den Hauptchat): "Die 'inventar' Sockel im Skill Fenster sind außerdem zu klein. Vielleicht
// doch daraus ein richtiges Inventar raster machen mit 8x4." Das Gem-Inventar hat jetzt 8 x 4 Plaetze, Extra-Reihen zu 8.
// Gespeichert wird mit Kennung "v2" vorn. Alte Staende (4 x 6, Extra-Reihen zu 6, ohne Kennung) behalten Reihe und Spalte
// jedes Gems; alte Extra-Gems ruecken in die neuen Plaetze (Spalten 7 und 8) oder in neue Extra-Reihen zu 8. Kein Gem geht
// verloren, auch unbekannte Rohtexte nicht.
using System.Collections.Generic;
using System.Linq;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    /// <summary>Alter Rohtext (bis 1.0.4): 24 feste Plaetze zu 6 je Reihe, dahinter Extra-Plaetze, ohne Kennung.</summary>
    static string OldRaw(IList<string> slots) { return string.Join("|", slots.ToArray()); }

    static List<string> Gems(GemStash s) { return s.Slots.Where(x => !string.IsNullOrEmpty(x)).OrderBy(x => x).ToList(); }

    static void TaskGrid()
    {
        System.Console.WriteLine("Gem-Inventar 8 x 6 (seit 2.0.0; 8 x 4 seit 1.0.5)");
        Ok(GemStash.Size == 48 && GemStash.RowSize == 8, "Stash_48PlacesGrowBy8 (" + GemStash.Size + "/" + GemStash.RowSize + ")");   // 2.1.1: gezeigt in Zeilen zu RowLayout.StashCols

        GemStash n = GemStash.Parse(null);
        n.Slots[9] = G(1);
        string raw = n.Serialize();
        GemStash nb = GemStash.Parse(raw);
        Ok(raw.StartsWith("v2|") && nb.Count == 48 && nb.Slots[9] == G(1) && Gems(nb).Count == 1, "Stash_SavesWithVersion");

        // Alter Stand: Gem auf Reihe 2, Spalte 4 (alter Index 1*6+3 = 9) -> neuer Index 1*8+3 = 11; Reihe 4, Spalte 6 (23) -> 29.
        var old = Enumerable.Repeat("", 24).ToList();
        old[0] = G(10); old[9] = G(11); old[23] = G(12); old[5] = "no-such-gem~0123456789abcdef~3~0";
        GemStash m = GemStash.Parse(OldRaw(old));
        Ok(m.Count == 48 && m.Slots[0] == G(10) && m.Slots[11] == G(11) && m.Slots[29] == G(12) && m.Slots[5] == "no-such-gem~0123456789abcdef~3~0"
            && Gems(m).Count == 4, "Stash_OldKeepsRowAndColumn");

        // Alter voller Stand mit 2 Extra-Gems: alle 26 da, die Extra-Gems in den neuen Plaetzen, keine Extra-Reihe noetig.
        var full = Enumerable.Range(0, 26).Select(i => G(100 + i)).ToList();
        GemStash f = GemStash.Parse(OldRaw(full));
        Ok(f.Count == 48 && Gems(f).SequenceEqual(full.OrderBy(x => x)) && f.Slots[6] == G(124) && f.Slots[7] == G(125),
            "Stash_OldOverflowIntoNewColumns (" + f.Count + ")");

        // Alter Stand mit 18 Extra-Gems (42 Gems): passt seit 2.0.0 in die 48 festen Plaetze (erster freier: 42).
        var big = Enumerable.Range(0, 42).Select(i => G(200 + i)).ToList();
        GemStash b = GemStash.Parse(OldRaw(big));
        Ok(b.Count == 48 && Gems(b).SequenceEqual(big.OrderBy(x => x)) && b.FirstFree() == 42,
            "Stash_OldBigOverflowKeepsAll (" + b.Count + ")");

        // Viele Formen alter Staende: nie ein Gem verloren, nie einer doppelt.
        bool allKept = true;
        string bad = "";
        for (int len = 0; len <= 48; len += 3)
            for (int hole = 0; hole < 4; hole++)
            {
                var o = Enumerable.Range(0, len).Select(i => (i + hole) % 4 == 0 ? "" : G(1000 + len * 100 + i)).ToList();
                GemStash p = GemStash.Parse(OldRaw(o));
                var want = o.Where(x => x != "").OrderBy(x => x).ToList();
                if (!Gems(p).SequenceEqual(want) || !Gems(GemStash.Parse(p.Serialize())).SequenceEqual(want)) { allKept = false; bad += " " + len + "/" + hole; }
            }
        Ok(allKept, "Stash_OldNeverLosesGem" + bad);

        // Neue Gems nur auf die festen 48; Extra-Plaetze in Reihen zu 8.
        Ok(GemStash.TakesNew(47) && !GemStash.TakesNew(48), "Stash_NewGemsOnlyFixed48");
    }
}
