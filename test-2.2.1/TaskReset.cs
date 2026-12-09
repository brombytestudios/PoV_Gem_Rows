// Aufgabe 5 des 2.0-Plans: Gem-Inventar 48 und einmaliges Zuruecklegen (1.x-Reihen-Board -> 2.0).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    /// <summary>1.x-Reihen-Board als Rohtext (alte IDs r0s0-r9s5 erlaubt). cells = "zelle=gem-id", rowsOpened = per Chisel
    /// geoeffnete alte Reihen (3-9).</summary>
    static string OldRowsRaw(string[] cells, int[] rowsOpened, out List<string> raws, out string grantedRaw)
    {
        raws = new List<string>();
        grantedRaw = null;
        var unlocked = new List<string>();
        foreach (int r in rowsOpened) for (int s = 0; s < 6; s++) unlocked.Add("r" + r + "s" + s);
        var parts = new List<string>();
        foreach (string c in cells)
        {
            string[] kv = c.Split('=');
            string raw = Pov.RawOf(Inst(kv[1]));
            if (Pov.IsGranted(Defs[kv[1]])) grantedRaw = raw; else raws.Add(raw);
            parts.Add(kv[0] + "=" + raw);
        }
        return "v1|7|" + string.Join(",", unlocked.ToArray()) + "|" + string.Join(";", parts.ToArray()) + "|||";
    }

    static int GemsIn(GemStash s) { return s.Slots.Count(x => !string.IsNullOrEmpty(x)); }

    static void TaskReset()
    {
        System.Console.WriteLine("Zuruecklegen 2.0");
        Ok(GemStash.Parse(null).Count == 48 && GemStash.Size == 48, "Stash_Size48");
        // 1.0.5-Stand: 32 feste Plaetze + 8 Extra -> 48 feste, nichts geht verloren
        var old = new List<string> { "v2" };
        for (int i = 0; i < 40; i++) old.Add(G(i));
        GemStash grown = GemStash.Parse(string.Join("|", old.ToArray()));
        Ok(grown.Count == 48 && GemsIn(grown) == 40 && grown.Slots[39] == G(39), "Stash_V2From32Grows (" + grown.Count + ", " + GemsIn(grown) + ")");

        List<string> raws; string granted;
        string oldRaw = OldRowsRaw(new[] { "r0s0=spell-area", "r0s3=wide", "r9s5=activate-hit", "r2s0=spell-granted" }, new[] { 3, 4 }, out raws, out granted);
        Migration.ResetResult rr = Migration.ResetV2(oldRaw);
        object nb = Pov.ParseBoard(rr.NewBoard);
        bool noRowGems = true;
        foreach (DictionaryEntry e in Pov.CellsOf(nb)) if (Rows.IsBoardCell((string)e.Key) || ((string)e.Key).StartsWith("r")) noRowGems = false;
        bool homeKept = false;
        foreach (DictionaryEntry e in Pov.CellsOf(nb)) if (((string)e.Key).StartsWith("home:") && Pov.RawOf(e.Value) == granted) homeKept = true;
        Ok(rr.Gems.Count == 3 && raws.All(r => rr.Gems.Contains(r)) && !rr.Gems.Contains(granted), "Reset_AllRowGemsOut (" + rr.Gems.Count + ")");
        Ok(noRowGems && homeKept, "Reset_GrantedToHome (" + rr.NewBoard + ")");
        HashSet<string> un = Pov.UnlockedOf(nb);
        Ok(rr.Chisels == 2 && !un.Contains("r3s1") && !un.Contains("r4s5") && !un.Contains("r6s0") && !un.Contains("r9s0"), "Reset_ChiselsForRows4to10 (" + rr.Chisels + ", Unlocked " + string.Join(",", un.ToArray()) + ")");

        // Ablauf beim Laden: Gems direkt ins Gem-Inventar, Chisel ausstehend, Schluessel gesetzt
        var d = new Dictionary<string, string>();
        d[Migration.PtgbKey] = oldRaw;
        d[Migration.MarkerKey] = "1";
        GemStash st = GemStash.Parse(null);
        for (int i = 0; i < 40; i++) st.Slots[i] = G(i);
        d[GemStash.Key] = st.Serialize();
        Migration.BeforeLoad(d);
        GemStash after = GemStash.Parse(d[GemStash.Key]);
        int chis;
        Migration.ParsePending(d.ContainsKey(Migration.PendingKey) ? d[Migration.PendingKey] : null, out chis);
        Ok(GemsIn(after) == 43 && raws.All(r => after.Slots.Contains(r)) && chis == 2 && d[Migration.ResetKey] == "1"
            && !Migration.ResetV2(d[Migration.PtgbKey]).Gems.Any(), "BeforeLoad_ResetIntoStash (" + GemsIn(after) + " Gems, " + chis + " Chisel)");

        string stashOnce = d[GemStash.Key], ptgbOnce = d[Migration.PtgbKey], pendOnce = d[Migration.PendingKey];
        Migration.BeforeLoad(d);
        Ok(d[GemStash.Key] == stashOnce && d[Migration.PtgbKey] == ptgbOnce && d[Migration.PendingKey] == pendOnce, "Reset_Once");

        // Gem-Inventar voll + viele Gems: Extra-Reihen, nichts geht verloren
        var many = new List<string>();
        for (int r = 0; r < 10; r++) for (int s = 0; s < 6; s++) many.Add("r" + r + "s" + s + "=wide");
        List<string> manyRaws; string g2;
        string fullRaw = OldRowsRaw(many.ToArray(), new int[0], out manyRaws, out g2);
        var d2 = new Dictionary<string, string>();
        d2[Migration.PtgbKey] = fullRaw;
        GemStash full = GemStash.Parse(null);
        for (int i = 0; i < 48; i++) full.Slots[i] = G(100 + i);
        d2[GemStash.Key] = full.Serialize();
        Migration.BeforeLoad(d2);
        GemStash fullAfter = GemStash.Parse(d2[GemStash.Key]);
        Ok(GemsIn(fullAfter) == 108 && manyRaws.All(r => fullAfter.Slots.Contains(r)) && fullAfter.Count == 48 + 64, "Reset_Overflow48 (" + GemsIn(fullAfter) + " in " + fullAfter.Count + ")");

        // nach einem Lauf mit 1.x (Schluessel schon gesetzt): keine zweite Erstattung
        var d3 = new Dictionary<string, string>();
        d3[Migration.ResetKey] = "1";
        d3[Migration.PtgbKey] = OldRowsRaw(new[] { "r0s0=spell-area" }, new[] { 3, 4, 5 }, out raws, out granted);
        Migration.BeforeLoad(d3);
        Ok(!d3.ContainsKey(Migration.PendingKey) && !d3.ContainsKey(GemStash.Key), "Reset_AfterRollbackNoSecondRefund");

        var d4 = new Dictionary<string, string>();
        Migration.BeforeLoad(d4);
        Ok(d4.ContainsKey(Migration.ResetKey) && !d4.ContainsKey(Migration.PendingKey), "Reset_NewCharacterNothingToDo");

        // Pruefbefund 2: nach einem Lauf mit 1.x (Schluessel gesetzt) liegen Gems in den alten Reihen 9-10 (r8/r9), die
        // PoVs Parse unter 2.0 verwirft: sie kommen ins Gem-Inventar, der Rest bleibt, kein Chisel
        var d5 = new Dictionary<string, string>();
        d5[Migration.ResetKey] = "1";
        List<string> raws5; string g5;
        d5[Migration.PtgbKey] = OldRowsRaw(new[] { "r0s0=spell-area", "r8s2=wide", "r9s0=activate-hit" }, new int[0], out raws5, out g5);
        Migration.BeforeLoad(d5);
        GemStash s5 = GemStash.Parse(d5.ContainsKey(GemStash.Key) ? d5[GemStash.Key] : null);
        string p5 = d5[Migration.PtgbKey];
        Ok(GemsIn(s5) == 2 && s5.Slots.Contains(raws5[1]) && s5.Slots.Contains(raws5[2]) && !p5.Contains("r8s2=") && !p5.Contains("r9s0=")
            && p5.Contains("r0s0=") && !d5.ContainsKey(Migration.PendingKey), "Reset_RollbackOldRowsIntoStash (" + GemsIn(s5) + ")");

        // Pruefbefund 1: ist das Speichern gesperrt (Umzug gescheitert), aendert AfterLoad das Profil nicht
        object bad = Pov.FreshBoard();
        OpenAll(bad);
        Pov.CellsOf(bad)["r1s0"] = Inst("rune-aura");   // regelwidrig: Aura in einer Reihe, Repair wuerde raeumen
        var d6 = new Dictionary<string, string>();
        d6[Migration.PtgbKey] = "ALT";
        Migration.SaveBlocked = true;
        try { Migration.AfterLoad(d6, bad); }
        finally { Migration.SaveBlocked = false; }
        Ok(d6[Migration.PtgbKey] == "ALT" && !d6.ContainsKey(Migration.PendingKey) && !d6.ContainsKey(Migration.BoardKey), "AfterLoad_SaveBlockedTouchesNothing");

        // Pruefbefund 6: ein verliehener Gem geht nie als Item in die Tasche (sonst eine zweite, echte Kopie)
        Ok(GemStash.BagRefusal(Inst("spell-granted")) != null && GemStash.BagRefusal(Inst("wide")) == null, "Stash_GrantedNeverToBag");

        // Spieltest 2.0.1 Runde 2 (Hauptchat 12:50): Chisel bei voller Tasche - erst Tasche, dann ausgeruesteter Rucksack, sonst
        // PoVs Liefer-Warteschlange (wartet auf Platz); nie Boden. Ein spaeteres Ziel wird nur gefragt, wenn das fruehere scheitert.
        int packAsked = 0;
        int w1 = Migration.ChiselTo(() => true, () => { packAsked++; return true; }, () => true);
        int w2 = Migration.ChiselTo(() => false, () => true, () => true);
        int w3 = Migration.ChiselTo(() => false, () => false, () => true);
        int w4 = Migration.ChiselTo(() => false, () => false, () => false);
        Ok(w1 == Migration.ChiselBag && packAsked == 0 && w2 == Migration.ChiselPack && w3 == Migration.ChiselQueue && w4 == Migration.ChiselNone,
            "Chisel_BagThenBackpackThenWait (" + w1 + w2 + w3 + w4 + ")");

        // Spieltest 2.0.0, Befund 4 (Zeichen ohne Icon im ersten Platz): dort lag senf-capacity, den Gem Extensions 2.0 entfernt
        // hat. Unbekannte Gems bleiben liegen (kein Verlust), der Tooltip sagt jetzt, welcher es ist.
        string unk = GemStash.UnknownTip("senf-capacity~f8d765b826044091~5~1");
        Ok(unk != null && unk.Contains("senf-capacity") && unk.Contains("no longer") && GemStash.UnknownTip("") == null,
            "Stash_UnknownGemTipNamesIt (" + unk + ")");

        // Spieltest 2.0.0, Befund 4: PoV laedt das Board schon nach SetLocalPlayer, bevor Valheim die Charakterdaten einliest
        // (leeres m_customData). Player.Load leert m_customData nicht, ein dabei gesetzter Merker bliebe stehen und das
        // Zuruecklegen fiele beim echten Laden aus. Erst der Lauf mit geladenen Daten entscheidet.
        var d7 = new Dictionary<string, string>();
        Migration.BeforeLoadWhenReady(d7, false);
        bool earlyQuiet = d7.Count == 0 && !Migration.SaveAllowed;
        object early = Pov.FreshBoard();
        OpenAll(early);
        Pov.CellsOf(early)["r1s0"] = Inst("rune-aura");
        Migration.AfterLoad(d7, early);
        earlyQuiet = earlyQuiet && d7.Count == 0;
        List<string> raws7; string g7;
        string old7 = OldRowsRaw(new[] { "r0s0=spell-area", "r1s3=wide", "r2s0=spell-granted" }, new[] { 3 }, out raws7, out g7);
        d7[Migration.PtgbKey] = old7;          // wie Player.Load: m_customData[key] = value, ohne Clear
        d7[Migration.MarkerKey] = "1";
        d7[Migration.BoardKey] = old7;
        Migration.BeforeLoadWhenReady(d7, true);
        GemStash s7 = GemStash.Parse(d7.ContainsKey(GemStash.Key) ? d7[GemStash.Key] : null);
        Ok(earlyQuiet && Migration.SaveAllowed && d7.ContainsKey(Migration.ResetKey) && raws7.All(r => s7.Slots.Contains(r))
            && !Migration.ResetV2(d7[Migration.PtgbKey]).Gems.Any(), "Reset_EarlyLoadBeforeProfileData (" + GemsIn(s7) + " Gems)");
    }
}
