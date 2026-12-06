// Befunde des Abschluss-Reviews (je ein Test, der vor der Korrektur fehlschlug).
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void TaskFixes()
    {
        System.Console.WriteLine("Review-Befunde");
        // Befund 2: scheitert ein Patch (hier: offline ohne Toleranz scheitern die Spiel-Hooks), bleibt nichts gepatcht.
        var h2 = new Harmony("test.povgemrows.fail");
        Exception error;
        RowPatches.OfflineTest = false;
        int n2;
        try { n2 = RowPatches.InstallSafe(h2, true, out error); }
        finally { RowPatches.OfflineTest = true; }
        int left = h2.GetPatchedMethods().Count();
        var freshInfo = Harmony.GetPatchInfo(AccessTools.Method(Pov.BoardStateType, "Fresh"));
        bool othersKept = freshInfo != null && freshInfo.Transpilers.Any(t => t.owner == harmony.Id);
        Ok(n2 < 0 && error != null && left == 0 && othersKept, "Install_FailureLeavesNothingPatched (" + n2 + ", " + left + " Methoden noch gepatcht, fremde Patches " + (othersKept ? "erhalten" : "WEG") + ")");

        // Befund 3: wirft der Umzug, bleibt der Alt-Stand gesichert, der Marker fehlt (naechster Start versucht es wieder),
        // und PoV darf in dieser Sitzung weder speichern noch das Board aendern.
        List<string> raws;
        string legacy = LegacyRaw(new[] { "c00=wide" }, new string[0], out raws);
        var data = new Dictionary<string, string>();
        data[Migration.PtgbKey] = legacy;
        Migration.BeforeLoad(data, delegate (string raw) { throw new InvalidOperationException("Test"); });
        bool blocked = Migration.SaveBlocked;
        object fresh = Pov.FreshBoard();
        string why = RowRules.Check(Pov.CellsOf(fresh));
        bool refuses = RowRules.Blocked() != null;
        Migration.SaveBlocked = false;
        Ok(blocked && refuses && why == null && data.ContainsKey(Migration.LegacyKey) && data[Migration.LegacyKey] == legacy
            && !data.ContainsKey(Migration.MarkerKey) && data[Migration.PtgbKey] == legacy, "BeforeLoad_FailedMigrationBlocksSave");

        // Befund 4: wirft die Tasche bei einem Gem, bleibt nur dieser ausstehend; die anderen sind verteilt und gezaehlt.
        string g1 = Pov.RawOf(Inst("wide")), g2 = Pov.RawOf(Inst("spell-area")), g3 = Pov.RawOf(Inst("rune-aura"));
        GemStash full = FullStash();
        var sink = new TestSink { BagFree = 2, FailIid = GemStash.IidOfRaw(g2) };
        Migration.DeliverResult dr = Migration.DeliverGems(new List<string> { g1, g2, g3 }, full, true, new HashSet<string>(), sink);
        Ok(dr.ToBag == 1 && dr.ToExtra == 1 && dr.Left.Count == 1 && dr.Left[0] == g2 && sink.Bag.Count == 1 && full.Slots[GemStash.Size] == g3,
            "Deliver_FailingGemStaysPending (Tasche " + dr.ToBag + ", Extra " + dr.ToExtra + ", offen " + dr.Left.Count + ")");

        // 1.0.1: nichts mehr auf den Boden. Gem-Inventar und Tasche voll: Extra-Reihen im Gem-Inventar.
        GemStash full2 = FullStash();
        var sink2 = new TestSink { BagFree = 0 };
        Migration.DeliverResult dr2 = Migration.DeliverGems(new List<string> { g1, g2, g3, "unbekannt~0123456789abcdef~1~0" }, full2, true,
                                                            new HashSet<string>(), sink2);
        Ok(dr2.ToExtra == 4 && dr2.Left.Count == 0 && full2.Count == GemStash.Size + GemStash.RowSize && full2.Slots[GemStash.Size + 3] != "" && sink2.Queued.Count == 0,
            "Deliver_NoGround_ExtraSlots (" + dr2.ToExtra + ", Plaetze " + full2.Count + ")");

        // gemrows_empty (Gem-Inventar aus): was nicht in die Tasche passt, geht in PoVs Liefer-Warteschlange (PoV liefert
        // spaeter, auch ohne dieses Plugin), nicht auf den Boden.
        GemStash full3 = FullStash();
        var sink3 = new TestSink { BagFree = 1 };
        Migration.DeliverResult dr3 = Migration.DeliverGems(new List<string> { g1, g2, g3 }, full3, false, new HashSet<string>(), sink3);
        Ok(dr3.ToBag == 1 && dr3.ToQueue == 2 && sink3.Queued.SequenceEqual(new[] { g2, g3 }) && full3.Count == GemStash.Size,
            "Deliver_EmptyAll_RestToPovQueue (" + dr3.ToQueue + ")");
        var sink4 = new TestSink { BagFree = 0, QueueFails = true };
        Migration.DeliverResult dr4 = Migration.DeliverGems(new List<string> { g1 }, FullStash(), false, new HashSet<string>(), sink4);
        Ok(dr4.ToQueue == 0 && dr4.Left.Count == 1, "Deliver_QueueUnavailable_StaysPending");

        // Befund 5: schreibt das Plugin pt.gb selbst (Reparatur, Umzug), zieht die Sicherung mit - sonst holte eine spaetere
        // Wiederherstellung die schon verteilten Gems zurueck (doppelt).
        object bad = Pov.FreshBoard();
        Pov.CellsOf(bad)["r0s0"] = Inst("wide");
        var d5 = new Dictionary<string, string>();
        d5[Migration.BoardKey] = "alt";
        Migration.AfterLoad(d5, bad);
        bool repaired = d5.ContainsKey(Migration.BoardKey) && d5[Migration.BoardKey] == d5[Migration.PtgbKey];
        var d6 = new Dictionary<string, string>();
        d6[Migration.PtgbKey] = legacy;
        Migration.BeforeLoad(d6);
        Ok(repaired && d6.ContainsKey(Migration.BoardKey) && d6[Migration.BoardKey] == d6[Migration.PtgbKey], "Backup_FollowsDirectWrites");

        // Befund 6: verliehene Gems im Hex-Board (nach einem Lauf ohne Plugin) werden nicht als Items ausgegeben.
        List<string> hexRaws;
        string hex = LegacyRaw(new[] { "c00=spell-granted", "c01=wide" }, new string[0], out hexRaws);
        object rows = Pov.FreshBoard();
        List<string> stray;
        Migration.Restore(Pov.SerializeBoard(rows), hex, GemStash.Parse(null), out stray);
        Ok(stray.Count == 1 && stray[0] == hexRaws[1], "Restore_SkipsGrantedGems (" + string.Join(",", stray.ToArray()) + ")");

        // Befund 10: Treffer des Spielers, die keiner Reihe gehoeren (Nahkampf), halten den Kampf am Leben wie in CombatMeter.
        var fl = new FightLog();
        fl.Hit(0, 100f, 0f);
        fl.Touch(4f);
        fl.Hit(0, 100f, 8f);
        float? d = fl.Dps(0);
        Ok(d.HasValue && Math.Abs(d.Value - 25f) < 0.001f, "Fight_UnattributedHitsExtendFight (" + d + ")");
    }

    class TestSink : Migration.IDeliverySink
    {
        public int BagFree { get; set; }
        public string FailIid;
        public bool QueueFails;
        public readonly List<object> Bag = new List<object>();
        public readonly List<string> Queued = new List<string>();
        public bool ToBag(object inst)
        {
            if (Pov.IidOf(inst) == FailIid) throw new InvalidOperationException("Test: Tasche wirft");
            Bag.Add(inst);
            return true;
        }
        public bool ToQueue(string raw)
        {
            if (QueueFails) return false;
            Queued.Add(raw);
            return true;
        }
    }
}
