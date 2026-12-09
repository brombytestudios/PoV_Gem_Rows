// 1.0.4, Hauptchat 04.12. (Spieltest 1.0.3): Fireball und Wild Roots kamen nicht aus dem Gem-Inventar in die Tasche, Meldung
// "No room in the bag", obwohl die Tasche freie Zellen hatte. PoV 7.0.2 ersetzt fuer die Spielertasche Valheims
// Inventory.CanAddItem (Gear.EquipRows/CanAdd): es zaehlt alle Items mit y < start ("UsedVisible"), keine freien Zellen.
// Gem Rows sucht darum selbst eine freie Zelle in den sichtbaren Reihen und legt den Gem genau dort ab. Ausserdem leert
// ToBag den Platz erst, wenn die Tasche den Gem genommen hat (vorher: erst leeren, dann AddItem ohne Pruefung).
// Valheims Inventory laeuft offline nicht: getestet werden die Zellsuche, die Reihenfolge und PoVs Bindung.
using System;
using System.Collections.Generic;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void TaskBag()
    {
        System.Console.WriteLine("Tasche (1.0.4)");

        // Zellsuche: alle sichtbaren Zellen belegt bis auf (5,2) -> genau diese, auch wenn eine Zaehlung "voll" saehe.
        int[] c = BagCells.FirstFree(8, 4, (x, y) => !(x == 5 && y == 2));
        Ok(c != null && c[0] == 5 && c[1] == 2, "Bag_FindsFreeCell" + (c == null ? " (keine)" : " (" + c[0] + "," + c[1] + ")"));

        // Wie PoVs FindEmpty fuer Items ohne "oben zuerst": unterste sichtbare Reihe zuerst, links nach rechts.
        int[] e = BagCells.FirstFree(8, 4, (x, y) => false);
        Ok(e != null && e[0] == 0 && e[1] == 3, "Bag_BottomRowFirst" + (e == null ? " (keine)" : " (" + e[0] + "," + e[1] + ")"));

        // Nie in PoVs Ausruestungsreihen (y >= sichtbare Reihen): sind die sichtbaren voll, gibt es keine Zelle, und die
        // Suche fragt gar nicht erst nach tieferen Reihen.
        int maxAsked = -1;
        int[] none = BagCells.FirstFree(8, 4, (x, y) => { if (y > maxAsked) maxAsked = y; return y < 4 ? true : false; });
        Ok(none == null && maxAsked == 3, "Bag_NeverEquipRows (hoechste Reihe gefragt " + maxAsked + ")");

        Ok(BagCells.CountFree(8, 4, (x, y) => y == 0 && x < 3) == 29, "Bag_CountsFreeCells");
        Ok(BagCells.FirstFree(0, 4, (x, y) => false) == null && BagCells.FirstFree(8, 0, (x, y) => false) == null,
            "Bag_EmptyGridHasNoCell");

        // Reihenfolge in ToBag: erst in die Tasche, dann den Platz leeren. Nimmt die Tasche den Gem nicht, bleibt er.
        GemStash s = GemStash.Parse("gem-a~1|gem-b~2");
        bool seenDuringPut = false;
        bool took = GemStash.TakeOut(s, 0, () => { seenDuringPut = s.Slots[0] == "gem-a~1"; return false; });
        Ok(!took && s.Slots[0] == "gem-a~1" && seenDuringPut, "Stash_KeepsGemWhenBagRefuses");
        took = GemStash.TakeOut(s, 1, () => { seenDuringPut = s.Slots[1] == "gem-b~2"; return true; });
        Ok(took && s.Slots[1] == "" && seenDuringPut, "Stash_ClearsSlotOnlyAfterPut");

        // PoVs sichtbare Reihen (EquipRows.Owns/Visible) sind in 7.0.2 vorhanden.
        string miss = BagCells.Missing();
        Ok(miss == null && BagCells.KnowsEquipRows, "Bag_BindsPov" + (miss == null ? "" : " (fehlt: " + miss + ")")
            + (BagCells.KnowsEquipRows ? "" : " (EquipRows nicht gefunden)"));
    }
}
