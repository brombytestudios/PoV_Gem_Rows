// Aufgabe 6: Umzug, Sicherung, Wiederherstellung, Reparatur.
using System;
using System.Collections;
using System.Collections.Generic;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    /// <summary>Altes Hex-Board als Rohtext: gems = "zelle=gem-id", extraUnlocked = zusaetzlich geoeffnete Hex-Zellen.</summary>
    static string LegacyRaw(string[] gems, string[] extraUnlocked, out List<string> raws)
    {
        raws = new List<string>();
        Rows.LegacyMode = true;
        Pov.ResetCellCache();
        try
        {
            object b = Pov.FreshBoard();
            foreach (string g in gems) { string[] kv = g.Split('='); object inst = Inst(kv[1]); Pov.CellsOf(b)[kv[0]] = inst; raws.Add(Pov.RawOf(inst)); }
            foreach (string c in extraUnlocked) Pov.UnlockedOf(b).Add(c);
            return Pov.SerializeBoard(b);
        }
        finally { Rows.LegacyMode = false; Pov.ResetCellCache(); }
    }

    static List<string> ClosedHexCells()
    {
        var list = new List<string>();
        foreach (object c in Pov.OriginalCells()) if (!Pov.CellStartOpen(c)) list.Add(Pov.CellId(c));
        return list;
    }

    static void Task6()
    {
        System.Console.WriteLine("Aufgabe 6");
        List<string> closed = ClosedHexCells();
        List<string> raws;
        string legacy = LegacyRaw(new[] { "c00=rune-aura", closed[0] + "=wide" }, new[] { closed[0], closed[1] }, out raws);
        Migration.LegacyResult res = Migration.FromLegacy(legacy);
        object nb = Pov.ParseBoard(res.NewBoard);
        Ok(res.Gems.Count == 2 && res.Gems.Contains(raws[0]) && res.Gems.Contains(raws[1]) && res.Chisels == 2
            && Pov.CellsOf(nb).Count == 0 && Pov.IsOpen(nb, "r5s0") && !Pov.IsOpen(nb, "r6s0") && !Pov.IsOpen(nb, "r0s1"),
            "FromLegacy_CountsGemsAndChisels (" + res.Gems.Count + " Gems, " + res.Chisels + " Chisel, neu " + res.NewBoard + ")");

        string[] parts = legacy.Split('|');
        parts[3] = parts[3] + (parts[3].Length > 0 ? ";" : "") + "c03=no-such-gem~0123456789abcdef~3~0";
        Migration.LegacyResult res2 = Migration.FromLegacy(string.Join("|", parts));
        Ok(res2.Gems.Contains("no-such-gem~0123456789abcdef~3~0") && res2.Gems.Count == 3, "FromLegacy_KeepsUnknownGem (" + res2.Gems.Count + ")");

        Ok(Migration.IsLegacy(legacy) && !Migration.IsLegacy(res.NewBoard) && !Migration.IsLegacy(null), "IsLegacy_DetectsHexIds");

        object rb = Pov.FreshBoard();
        object kept = Inst("rune-aura");
        Pov.CellsOf(rb)["r0s0"] = kept;
        string backup = Pov.SerializeBoard(rb);
        List<string> none;
        string emptyHex = LegacyRaw(new string[0], new string[0], out none);
        List<string> stray;
        string restored = Migration.Restore(backup, emptyHex, GemStash.Parse(null), out stray);
        Ok(Migration.NeedsRestore(true, emptyHex, backup) && !Migration.NeedsRestore(false, emptyHex, backup)
            && !Migration.NeedsRestore(true, backup, backup) && !Migration.NeedsRestore(true, emptyHex, null)
            && restored == backup && stray.Count == 0, "Restore_AfterRunWithoutPlugin");

        // Ein Gem lag nach dem Lauf ohne Plugin im Hex-Board und steht auch in der Sicherung bzw. im Gem-Inventar: kein Doppel.
        List<string> hexRaws;
        string hexWithGems = LegacyRaw(new[] { "c00=wide", "c01=activate-hit", "c02=curse-time" }, new string[0], out hexRaws);
        string dupRaw = hexRaws[0];
        object dupInst = Pov.ParseInstance(dupRaw);
        object rb2 = Pov.FreshBoard();
        Pov.CellsOf(rb2)["r0s1"] = dupInst;
        GemStash st = GemStash.Parse(null);
        st.Slots[4] = hexRaws[2];
        Migration.Restore(Pov.SerializeBoard(rb2), hexWithGems, st, out stray);
        Ok(stray.Count == 1 && stray[0] == hexRaws[1], "Restore_NoDuplicateIid (" + string.Join(",", stray.ToArray()) + ")");

        object bad = Pov.FreshBoard();
        Pov.CellsOf(bad)["r0s0"] = Inst("wide");
        Pov.CellsOf(bad)["r1s0"] = Inst("spell-area");
        Pov.CellsOf(bad)["r1s1"] = Inst("rune-aura");
        List<string> evicted = Migration.Repair(bad);
        Ok(evicted.Count == 2 && !Pov.CellsOf(bad).Contains("r0s0") && !Pov.CellsOf(bad).Contains("r1s1") && Pov.CellsOf(bad).Contains("r1s0"),
            "Repair_EvictsSupportInMainSocket (" + evicted.Count + ")");

        Migration.Split sp = Migration.Distribute(5, 2, 2);
        Migration.Split sp2 = Migration.Distribute(1, 0, 0);
        Ok(sp.Stash == 2 && sp.Bag == 2 && sp.Rest == 1 && sp2.Rest == 1, "Distribute_RestGoesToExtraSlots");

        string pend = Migration.PendingText(3, new List<string> { "a~1~1~0", "b~2~1~0" });
        int ch; List<string> back = Migration.ParsePending(pend, out ch);
        Ok(ch == 3 && back.Count == 2 && back[1] == "b~2~1~0" && Migration.ParsePending(null, out ch).Count == 0 && ch == 0, "Pending_RoundTrip");

        // Ablauf beim Laden (ohne Spieler: nur das Profil-Woerterbuch)
        var data = new Dictionary<string, string>();
        data[Migration.PtgbKey] = legacy;
        Migration.BeforeLoad(data);
        string pending1 = data.ContainsKey(Migration.PendingKey) ? data[Migration.PendingKey] : null;
        List<string> pg = Migration.ParsePending(pending1, out ch);
        bool first = data.ContainsKey(Migration.MarkerKey) && data[Migration.MarkerKey] == "1" && data[Migration.LegacyKey] == legacy
            && !Migration.IsLegacy(data[Migration.PtgbKey]) && pg.Count == 2 && ch == 2;
        Migration.BeforeLoad(data);
        Ok(first && data[Migration.PendingKey] == pending1, "BeforeLoad_MigratesOnce (" + pending1 + ")");

        var fresh = new Dictionary<string, string>();
        Migration.BeforeLoad(fresh);
        Ok(fresh.ContainsKey(Migration.MarkerKey) && !fresh.ContainsKey(Migration.PendingKey) && !fresh.ContainsKey(Migration.PtgbKey),
            "BeforeLoad_NewCharacterGetsMarker");

        string backup2 = Pov.SerializeBoard(rb2);
        var ran = new Dictionary<string, string>();
        ran[Migration.MarkerKey] = "1";
        ran[Migration.PtgbKey] = hexWithGems;
        ran[Migration.BoardKey] = backup2;
        ran[Migration.ResetKey] = "1";   // Charakter von 2.0 (Zuruecklegen schon erledigt)
        Migration.BeforeLoad(ran);
        List<string> pg2 = Migration.ParsePending(ran.ContainsKey(Migration.PendingKey) ? ran[Migration.PendingKey] : null, out ch);
        Ok(ran[Migration.PtgbKey] == backup2 && pg2.Count == 2 && pg2.Contains(hexRaws[1]) && pg2.Contains(hexRaws[2]),
            "BeforeLoad_RestoresAfterRunWithoutPlugin (" + pg2.Count + ")");

        object bad2 = Pov.FreshBoard();
        Pov.CellsOf(bad2)["r0s0"] = Inst("wide");
        var after = new Dictionary<string, string>();
        Migration.AfterLoad(after, bad2);
        List<string> pg3 = Migration.ParsePending(after.ContainsKey(Migration.PendingKey) ? after[Migration.PendingKey] : null, out ch);
        Ok(pg3.Count == 1 && after.ContainsKey(Migration.PtgbKey) && Pov.CellsOf(Pov.ParseBoard(after[Migration.PtgbKey])).Count == 0,
            "AfterLoad_RepairsAndPersists");
    }
}
