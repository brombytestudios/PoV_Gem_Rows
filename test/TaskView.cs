// 1.0.3, Wuensche aus dem Spieltest 04.12. (ueber den Hauptchat): Leuchten der greifenden Supports statt Strich, passende
// Ziele fuer einen Support aus dem Gem-Inventar, Art und reserviertes Eitr neben "Active", DPS je Reihe und Gesamt-DPS.
// Geprueft gegen PoVs eigenes Resolve und GemBoard.Supports mit den nachgebauten Gems.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static string Show(Dictionary<string, int> d)
    {
        return string.Join(",", d.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => kv.Key + "=" + kv.Value).ToArray());
    }

    static void TaskView()
    {
        System.Console.WriteLine("Ansicht (1.0.3)");

        // 1. Leuchten: Supports, die den Haupt-Gem laut PoV unterstuetzen (Node.Supports), und der Trigger, der ihn ausloest
        // (Node.Input); ein unpassender Support (wide neben einer Aura) leuchtet nicht, nichts leuchtet ueber Reihen hinweg.
        object b = OpenAll(Pov.FreshBoard());
        Pov.CellsOf(b)["r0s0"] = Inst("spell-area");
        Pov.CellsOf(b)["r0s1"] = Inst("activate-hit");
        Pov.CellsOf(b)["r0s2"] = Inst("wide");
        Pov.CellsOf(b)["r1s0"] = Inst("rune-aura");
        Pov.CellsOf(b)["r1s1"] = Inst("wide");
        object sc = Pov.Resolve(b, 100f, 100f, 1f, 100f);
        IDictionary nodes = Pov.NodesOf(sc);
        Dictionary<string, int> g0 = RowView.Glows(nodes, 0), g1 = RowView.Glows(nodes, 1);
        Ok(Show(g0) == "r0s1=" + RowView.GlowTrigger + ",r0s2=" + RowView.GlowSupport && g1.Count == 0,
            "View_GlowsOnlyWhatSupportsMain (" + Show(g0) + " | " + Show(g1) + ")");

        // 3. Eitr je Reihe: Summe der Reihen = PoVs "Reserved eitr" oben. Auren reservieren nach "reserve-share"
        // (GemBoard.ReserveOf), darum eine Test-Aura mit diesem Wert.
        // Offline liest GemDef.P die Test-Parameter (Offline.PPrefix), ReserveOf rechnet reserve-share x volles Eitr.
        if (!Defs.ContainsKey("res-aura"))
        {
            object ra = MakeDef("res-aura", Pov.RoleAura, 512 | 8388608, 0, 0, false, null, false, false, false);
            ((List<KeyValuePair<string, float>>)Pov.GemDefType.GetField("Params").GetValue(ra)).Add(new KeyValuePair<string, float>("reserve-share", 0.2f));
        }
        // Nur eingeschaltete Gems reservieren (BoardState.On, sonst "Switched off"); die ausgeschaltete Aura in Reihe 3 rechnet
        // PoV zwar aus (Node.Reserve), zaehlt sie aber nicht mit, also darf auch die Reihe sie nicht zeigen.
        object rb = OpenAll(Pov.FreshBoard());
        Pov.CellsOf(rb)["r0s0"] = Inst("res-aura");
        Pov.CellsOf(rb)["r1s0"] = Inst("aura-curses");
        Pov.CellsOf(rb)["r1s1"] = Inst("curse-time");
        Pov.CellsOf(rb)["r2s0"] = Inst("res-aura");
        foreach (string on in new[] { "r0s0", "r1s0", "r1s1" }) Pov.OnOf(rb).Add(on);
        object rsc = Pov.Resolve(rb, 100f, 100f, 1f, 100f);
        float sum = 0f;
        var parts = new List<string>();
        for (int r = 0; r < Rows.RowCount; r++) { float e = RowView.Reserve(Pov.NodesOf(rsc), r); sum += e; if (e > 0f) parts.Add((r + 1) + ":" + e.ToString("0.#")); }
        float header = Pov.SchemeReserved(rsc);
        object offNode = Node(rsc, "r2s0");
        Ok(header > 0f && Math.Abs(sum - header) < 0.01f && offNode != null && Pov.NodeReserve(offNode) > 0f && RowView.Reserve(Pov.NodesOf(rsc), 2) == 0f,
            "View_ReserveRowsSumToHeader (oben " + header.ToString("0.#") + ", Reihen " + string.Join(" ", parts.ToArray()) + ")");

        // Art in PoVs eigener Bezeichnung (GemCatalog.RoleLabel)
        string kinds = RowView.Kind(Defs["rune-aura"]) + "/" + RowView.Kind(Defs["spell-area"]) + "/" + RowView.Kind(Defs["curse-time"]) + "/"
            + RowView.Kind(Defs["activate-hit"]);
        Ok(kinds == "Aura/Spell/Curse/Trigger", "View_KindFromPov (" + kinds + ")");

        // DPS-Spalte: "–" nur fuer Gems, die selbst treffen; Auren und Flueche ohne Treffer bleiben leer.
        Ok(RowView.DealsDamage(Defs["spell-area"]) && !RowView.DealsDamage(Defs["rune-aura"]) && !RowView.DealsDamage(Defs["curse-time"]),
            "View_DamageDealers");

        // 2. Support aus dem Gem-Inventar: Haupt-Gems, die er unterstuetzen koennte (PoVs GemBoard.Supports), und freie, offene
        // Plaetze in diesen Reihen; gesperrte Reihen nicht.
        object tb = OpenAll(Pov.FreshBoard());
        Pov.CellsOf(tb)["r0s0"] = Inst("spell-area");
        Pov.CellsOf(tb)["r0s1"] = Inst("wide");
        Pov.CellsOf(tb)["r1s0"] = Inst("rune-aura");
        Pov.CellsOf(tb)["r2s0"] = Inst("spell-area");
        Dictionary<string, int> t = RowView.Targets(Defs["wide"], tb);
        bool mains = t.ContainsKey("r0s0") && t["r0s0"] == RowView.TargetMain && t.ContainsKey("r2s0") && !t.ContainsKey("r1s0");
        bool free = t.ContainsKey("r0s2") && t["r0s2"] == RowView.TargetFree && !t.ContainsKey("r0s1") && t.ContainsKey("r2s5") && !t.ContainsKey("r1s1");
        Ok(mains && free && RowView.Targets(Defs["spell-area"], tb).Count == 0, "View_TargetsForStashSupport (" + Show(t) + ")");

        // Anzeige-Teile aus PoV (Maus ueber, Rand und Flaeche der Sechsecke, gezogener Gem) sind in PoV 7.0.2 vorhanden.
        string viewMiss = RowPanel.ViewMissing();
        Ok(viewMiss == null, "View_BindsPov" + (viewMiss == null ? "" : " (fehlt: " + viewMiss + ")"));

        // Welcher Gem zeigt Ziele: gezogen vor angehoben vor Maus ueber einem Platz im Gem-Inventar (nicht ueber einer Reihe).
        Ok(RowView.Candidate("r0s1", "gstash:2", "gstash:3") == "r0s1" && RowView.Candidate(null, "gstash:2", "gstash:3") == "gstash:2"
            && RowView.Candidate(null, null, "gstash:3") == "gstash:3" && RowView.Candidate(null, null, "r0s0") == null
            && RowView.Candidate("", "", null) == null, "View_CandidateOrder");

        // Zusammen: Ziele des Gems in der Hand ueberdecken das Leuchten, sonst bleibt es; ohne Gem in der Hand nur das Leuchten.
        object lb = OpenAll(Pov.FreshBoard());
        Pov.CellsOf(lb)["r0s0"] = Inst("spell-area");
        Pov.CellsOf(lb)["r0s1"] = Inst("activate-hit");
        Pov.CellsOf(lb)["r0s2"] = Inst("wide");
        IDictionary lnodes = Pov.NodesOf(Pov.Resolve(lb, 100f, 100f, 1f, 100f));
        Dictionary<string, int> plain = RowView.Looks(lnodes, lb, null), held = RowView.Looks(lnodes, lb, Defs["wide"]);
        Ok(plain.Count == 2 && plain["r0s1"] == RowView.LookTrigger && plain["r0s2"] == RowView.LookSupport
            && held["r0s0"] == RowView.LookTarget && held["r0s3"] == RowView.LookFree && held["r0s1"] == RowView.LookTrigger
            && held["r0s2"] == RowView.LookSupport, "View_LooksCombine (" + Show(plain) + " | " + Show(held) + ")");

        // 4. Gesamt-DPS: alle Treffer des Spielers im Kampf, dazu der Anteil der Reihen.
        var fl = new FightLog();
        fl.Hit(0, 100f, 0f);
        fl.Other(50f, true, 4f);
        fl.Other(30f, false, 4f);
        float? tot = fl.TotalDps, gems = fl.RowsDps;
        Ok(tot.HasValue && Math.Abs(tot.Value - 45f) < 0.01f && gems.HasValue && Math.Abs(gems.Value - 25f) < 0.01f && fl.Dps(0).Value == 25f,
            "Fight_TotalAndRowsDps (" + tot + ", " + gems + ")");
        fl.Tick(20f);
        string sum2 = fl.Summary();
        Ok(sum2 != null && sum2.Contains("180") && sum2.Contains("1: 100") && sum2.Contains("50") && sum2.Contains("30"),
            "Fight_SummaryForLog (" + sum2 + ")");
        Ok(new FightLog().TotalDps == null && DpsMeter.Format(null) == "–", "Fight_NoFightNoTotal");

        // Zuordnung im Damage-Postfix: mit Reihe zur Reihe, sonst (Nahkampf, Gem-Treffer ohne Reihe) in die Gesamt-DPS.
        var f3 = new FightLog();
        DpsMeter.Count(f3, 2, 100f, true, 0f);
        DpsMeter.Count(f3, -1, 60f, true, 1f);
        DpsMeter.Count(f3, -1, 40f, false, 1f);
        Ok(f3.Dps(2) == 100f && f3.TotalDps == 200f && f3.RowsDps == 100f, "Fight_CountRoutesHits (" + f3.TotalDps + ", " + f3.RowsDps + ")");

        // Log-Zeile genau einmal je beendetem Kampf
        int seen = 0;
        string early = DpsMeter.TakeSummary(f3, ref seen);
        f3.Tick(10f);
        string once = DpsMeter.TakeSummary(f3, ref seen), twice = DpsMeter.TakeSummary(f3, ref seen);
        Ok(early == null && once != null && once.Contains("200") && twice == null, "Fight_SummaryOncePerFight (" + once + ")");

        // Gesamtzeile unten im Fenster
        string none = DpsMeter.TotalText(new FightLog()), tt = DpsMeter.TotalText(f3);
        Ok(none == "Total DPS –" && tt.StartsWith("Total DPS 200") && tt.Contains("gems 100") && tt.Contains("last fight 1.0 s"),
            "Fight_TotalLine (" + none + " | " + tt + ")");
    }
}
