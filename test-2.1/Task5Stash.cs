// Aufgabe 5: Gem-Inventar (Speicherformat), seit 1.0.1 mit voruebergehenden Extra-Reihen (Wunsch des Nutzers 04.12.:
// "mach doch einfach das gem inventar so dass es temporär größer wird falls der platz nicht reicht").
using System.Linq;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static string G(int i) { return "x~" + i.ToString("x16") + "~1~0"; }

    static GemStash FullStash()
    {
        GemStash s = GemStash.Parse(null);
        for (int i = 0; i < GemStash.Size; i++) s.Slots[i] = G(i);
        return s;
    }

    static void Task5()
    {
        System.Console.WriteLine("Aufgabe 5");
        var s = GemStash.Parse(null);
        s.Slots[0] = "rune-aura~1000000000000001~3~0";
        s.Slots[5] = "wide~1000000000000002~1~0";
        s.Slots[GemStash.Size - 1] = "activate-hit~1000000000000003~5~2";
        string raw = s.Serialize();
        var back = GemStash.Parse(raw);
        bool same = back.Count == GemStash.Size;
        for (int i = 0; i < GemStash.Size; i++) same &= back.Slots[i] == s.Slots[i];
        Ok(same, "Stash_RoundTrip");

        var u = GemStash.Parse(null);
        u.Slots[2] = "no-such-gem~0123456789abcdef~3~0";
        Ok(GemStash.Parse(u.Serialize()).Slots[2] == "no-such-gem~0123456789abcdef~3~0", "Stash_KeepsUnknownRaw");

        Ok(s.FreeCount == GemStash.Size - 3 && s.FirstFree() == 1 && s.HasIid("1000000000000002") && !s.HasIid("1000000000000009"),
            "Stash_FirstFree (" + s.FreeCount + ", " + s.FirstFree() + ")");
        Ok(GemStash.Parse("a~1~1|b~2~1").Count == GemStash.Size, "Stash_ShortRawPadded");

        // Extra-Reihen: nur der Umzug legt sie an (AddOverflow), in ganzen Reihen (seit 1.0.5 zu 8 Plaetzen).
        GemStash o = FullStash();
        o.AddOverflow(G(100));
        o.AddOverflow(G(101));
        Ok(o.Count == GemStash.Size + GemStash.RowSize && o.Slots[GemStash.Size] == G(100) && o.Slots[GemStash.Size + 1] == G(101) && o.FirstFree() == -1 && o.FreeCount == 0,
            "Stash_OverflowGrowsByRow (" + o.Count + ")");
        GemStash ob = GemStash.Parse(o.Serialize());
        Ok(ob.Count == GemStash.Size + GemStash.RowSize && ob.Slots[GemStash.Size + 1] == G(101), "Stash_OverflowSurvivesSave (" + ob.Count + ")");
        for (int i = 0; i < GemStash.RowSize - 1; i++) o.AddOverflow(G(102 + i));
        Ok(o.Count == GemStash.Size + 2 * GemStash.RowSize && o.Slots[GemStash.Size + GemStash.RowSize] == G(100 + GemStash.RowSize), "Stash_SecondExtraRow (" + o.Count + ")");

        // Wird unten Platz frei, ruecken die Extra-Gems nach; leere Extra-Reihen verschwinden.
        GemStash c = FullStash();
        c.AddOverflow(G(100));
        c.AddOverflow(G(101));
        c.Slots[3] = "";
        c.Normalize();
        Ok(c.Count == GemStash.Size + GemStash.RowSize && c.Slots[3] == G(100) && c.Slots[GemStash.Size] == "" && c.Slots[GemStash.Size + 1] == G(101), "Stash_OverflowMovesIntoFreedSlot");
        c.Slots[7] = "";
        c.Normalize();
        Ok(c.Count == GemStash.Size && c.Slots[7] == G(101) && c.Slots.Count(x => x != "") == GemStash.Size, "Stash_ShrinksWhenOverflowGone (" + c.Count + ")");
        GemStash p = GemStash.Parse("v2|" + string.Join("|", Enumerable.Range(0, GemStash.Size + 2).Select(i => i == 4 ? "" : G(i)).ToArray()));
        Ok(p.Count == GemStash.Size + GemStash.RowSize && p.Slots[4] == G(GemStash.Size) && p.Slots[GemStash.Size] == "" && p.Slots[GemStash.Size + 1] == G(GemStash.Size + 1), "Stash_ParseCompacts");

        // Tausch ueber die Grenze hinweg; neue Gems nur auf die festen Plaetze.
        GemStash w = FullStash();
        w.AddOverflow(G(100));
        w.Swap(GemStash.Size, 2);
        Ok(w.Slots[2] == G(100) && w.Slots[GemStash.Size] == G(2), "Stash_SwapWithExtraSlot");
        Ok(!GemStash.TakesNew(GemStash.Size) && GemStash.TakesNew(GemStash.Size - 1) && !GemStash.TakesNew(-1), "Stash_NewGemsOnlyFixedSlots");
    }
}
