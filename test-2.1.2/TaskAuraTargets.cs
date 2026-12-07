// 2.1.0 (Auftrag 06.12.2026): Ziele je Support im Aura-Bereich. Ohne Eintrag gilt ein Support fuer jede Aura dort (wie bis
// 2.0.6); mit Eintrag nur fuer die gewaehlten Auren. Die Zuordnung haengt an PoVs Gem-Kennung (Iid) und wirkt, indem
// Rows.NeighboursOf waehrend GemBoard.Resolve die nicht gewaehlten Paare Support-Platz/Aura-Platz auslaesst.
using System;
using System.Collections;
using System.Collections.Generic;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static string Iid(object inst) { return Pov.IidOf(inst); }

    static bool Has(IList list, object node)
    {
        if (list == null || node == null) return false;
        foreach (object o in list) if (ReferenceEquals(o, node)) return true;
        return false;
    }

    /// <summary>Welche Support-Plaetze (rb0..5) wirken laut Scheme auf die Aura in raK? Als Text "01" = rb0 und rb1.</summary>
    static string On(object scheme, int auraK)
    {
        object a = Node(scheme, Rows.AuraId(auraK));
        string s = "";
        if (a == null) return "-";
        for (int i = 0; i < Rows.AuraCount; i++)
            if (Has(Pov.NodeSupports(a), Node(scheme, Rows.AuraSupportId(i)))) s += i;
        return s;
    }

    static object ResolveWith(object board, AuraTargets t)
    {
        AuraLinks.Override = t;
        try { return Pov.Resolve(board, 100f, 200f, 0f, 200f); }
        finally { AuraLinks.Override = null; }
    }

    static void TaskAuraTargets()
    {
        System.Console.WriteLine("Aura-Ziele (2.1.0)");

        // ---- Zuordnung: Text, Regeln, Umschalten ----
        AuraTargets t = AuraTargets.Parse("v1|aa=bb,cc|dd=");
        Ok(t.Count == 2 && t.Has("aa") && t.Has("dd") && !t.Has("bb") && t.Serialize() == "v1|aa=bb,cc|dd=",
            "Targets_ParseSerializeRoundTrip (" + t.Serialize() + ")");
        Ok(AuraTargets.Parse(null).Count == 0 && AuraTargets.Parse("").Serialize() == "" && AuraTargets.Parse("v0|aa=bb").Count == 0
            && AuraTargets.Parse("v1||=x|a|b=c=d|ok=1,,2").Serialize() == "v1|ok=1,2", "Targets_ParseIgnoresGarbage (" + AuraTargets.Parse("v1||=x|a|b=c=d|ok=1,,2").Serialize() + ")");
        Ok(t.Allows("zz", "bb") && t.Allows("zz", null), "Targets_NoEntryAllowsEverything");
        Ok(t.Allows("aa", "bb") && t.Allows("aa", "cc") && !t.Allows("aa", "dd"), "Targets_EntryAllowsOnlyListed");
        Ok(!t.Allows("dd", "bb") && !t.Allows("dd", "cc"), "Targets_EmptyEntryAllowsNothing");

        // Ein Eintrag merkt sich die gewaehlten und (nach "!") die abgewaehlten Auren. Zurueck auf "alle" geht es erst, wenn
        // nichts mehr abgewaehlt ist und alle anwesenden gewaehlt sind (Review 06.12.: sonst sprang ein eingeschraenkter
        // Support auf eine Aura, die gerade nicht im Bereich lag).
        var present = new List<string> { "a", "b", "c" };
        AuraTargets u = AuraTargets.Parse(null);
        u.Toggle("s", "b", present);
        Ok(u.Serialize() == "v1|s=a,c!b" && u.Allows("s", "a") && !u.Allows("s", "b"), "Targets_ToggleFromDefaultRemovesOne (" + u.Serialize() + ")");
        Ok(AuraTargets.Parse(u.Serialize()).Serialize() == "v1|s=a,c!b", "Targets_ExcludedSurvivesSaving");
        u.Toggle("s", "b", present);
        Ok(u.Count == 0 && u.Serialize() == "", "Targets_ToggleBackToAllClearsEntry (" + u.Serialize() + ")");

        // Aura b ist abgewaehlt und liegt gerade nicht im Bereich: a aus und wieder an macht den Support nicht zu "alle"
        u = AuraTargets.Parse("v1|s=a!b");
        var onlyA = new List<string> { "a" };
        u.Toggle("s", "a", onlyA);
        string off = u.Serialize();
        u.Toggle("s", "a", onlyA);
        Ok(u.Has("s") && u.Allows("s", "a") && !u.Allows("s", "b") && !u.Allows("s", "neu"), "Targets_AbsentExcludedAuraStaysExcluded (" + off + " -> " + u.Serialize() + ")");
        // Aura b ist gewaehlt und liegt gerade nicht im Bereich: sie bleibt gewaehlt, auch wenn man inzwischen etwas aendert
        u = AuraTargets.Parse("v1|s=a,b!c");
        u.Toggle("s", "a", new List<string> { "a", "c" });
        Ok(u.Serialize() == "v1|s=b!c,a" && u.Allows("s", "b"), "Targets_AbsentChosenAuraStaysChosen (" + u.Serialize() + ")");
        u.Toggle("s", "a", new List<string> { "a", "c" });
        u.Toggle("s", "c", new List<string> { "a", "c" });
        Ok(u.Count == 0, "Targets_NothingExcludedIsDefaultAgain (" + u.Serialize() + ")");
        // Eine neue Aura (weder gewaehlt noch abgewaehlt) haelt den Eintrag, bis man auch sie waehlt
        u = AuraTargets.Parse("v1|s=a!b");
        u.Toggle("s", "b", new List<string> { "a", "b", "neu" });
        Ok(u.Has("s") && !u.Allows("s", "neu") && u.Allows("s", "b"), "Targets_NewAuraNotChosenKeepsEntry (" + u.Serialize() + ")");
        u.Toggle("s", "neu", new List<string> { "a", "b", "neu" });
        Ok(u.Count == 0, "Targets_AllPresentChosenAndNothingExcluded (" + u.Serialize() + ")");

        u = AuraTargets.Parse("v1|s=x,a");
        u.Toggle("s", "zz", new List<string> { "a", "b" });
        Ok(u.Serialize() == "v1|s=x,a", "Targets_ToggleIgnoresAuraThatCannotTakeIt (" + u.Serialize() + ")");
        u.Toggle("s", "a", new List<string>());
        Ok(u.Serialize() == "v1|s=x,a", "Targets_ToggleWithoutAurasChangesNothing (" + u.Serialize() + ")");
        // Je Eintrag hoechstens MaxIds gewaehlte und MaxIds abgewaehlte Kennungen (die aeltesten fallen weg)
        var wide = AuraTargets.Parse(null);
        var lots = new List<string>();
        for (int i = 0; i < 40; i++) lots.Add("a" + i);
        wide.Set("s", lots);
        Ok(wide.Of("s").Count == AuraTargets.MaxIds && !wide.Allows("s", "a0") && wide.Allows("s", "a39"), "Targets_IdListsAreCapped (" + wide.Of("s").Count + ")");

        var many = AuraTargets.Parse(null);
        for (int i = 0; i < 30; i++) many.Set("s" + i, new[] { "a" });
        many.Set("s6", new[] { "b" });   // wieder angefasst: jetzt der juengste, s7 ist der aelteste
        many.Set("neu", new[] { "a" });
        Ok(many.Count == AuraTargets.MaxEntries && !many.Has("s0") && !many.Has("s5") && !many.Has("s7") && many.Has("s6") && many.Has("s8") && many.Has("neu") && many.Allows("s6", "b") && !many.Allows("s6", "a"),
            "Targets_CapKeepsNewest (" + many.Count + ")");
        // Supports, die im Bereich liegen, verdraengt die Obergrenze nicht (Keep macht sie zu den juengsten)
        var kept = AuraTargets.Parse(null);
        kept.Set("alt", new[] { "a" });
        for (int i = 0; i < AuraTargets.MaxEntries - 1; i++) kept.Set("s" + i, new[] { "a" });
        kept.Keep(new[] { "alt", "fehlt" });
        kept.Set("neu", new[] { "a" });
        Ok(kept.Count == AuraTargets.MaxEntries && kept.Has("alt") && !kept.Has("s0") && kept.Has("neu") && !kept.Has("fehlt"), "Targets_KeepProtectsPresentSupports (" + kept.Count + ")");
        AuraTargets copy = t.Copy();
        copy.Remove("aa");
        Ok(t.Has("aa") && !copy.Has("aa"), "Targets_CopyIsIndependent");

        // ---- Wirkung: PoVs Resolve verknuepft nur gewaehlte Paare ----
        if (!Defs.ContainsKey("aura-inner")) MakeDef("aura-inner", Pov.RoleSupport, 0, 0, 8388608, false, null, false, false, false);
        object b = OpenAll(Pov.FreshBoard());
        object A = Inst("rune-aura"), B = Inst("rune-aura"), reach = Inst("aura-reach"), inner = Inst("aura-inner");
        IDictionary cells = Pov.CellsOf(b);
        cells["ra0"] = A; cells["ra1"] = B; cells["rb0"] = reach; cells["rb1"] = inner;
        Pov.OnOf(b).Add("ra0"); Pov.OnOf(b).Add("ra1");

        object sc = ResolveWith(b, null);
        Ok(On(sc, 0) == "01" && On(sc, 1) == "01", "Links_DefaultEverySupportOnEveryAura (" + On(sc, 0) + " / " + On(sc, 1) + ")");
        int r0 = Pov.NodeSupports(Node(sc, "ra0")).Count, r1 = Pov.NodeSupports(Node(sc, "ra1")).Count;

        var only = AuraTargets.Parse(null);
        only.Set(Iid(inner), new[] { Iid(B) });
        sc = ResolveWith(b, only);
        Ok(On(sc, 0) == "0" && On(sc, 1) == "01", "Links_RestrictedSupportOnlyOnChosenAura (" + On(sc, 0) + " / " + On(sc, 1) + ")");
        int q0 = Pov.NodeSupports(Node(sc, "ra0")).Count, q1 = Pov.NodeSupports(Node(sc, "ra1")).Count;
        // Kosten: PoVs GemBoard.ReserveOf rechnet reserve-share x volles Eitr + Tunable "gem.board.support-reserve" x
        // Node.Supports.Count (IL 7.2.1); Gem Extensions' ReservePostfix laeuft ueber dieselbe Liste. Offline ersetzt ein
        // Test-Stub ReserveOf (PoVs Tunables laden nicht ohne Unity), darum hier die Zahl der Verbindungen, nicht das Eitr.
        Ok(r0 == 2 && r1 == 2 && q0 == 1 && q1 == 2, "Links_ReserveInputsFollowLinks (alle " + r0 + " / " + r1 + ", gewaehlt " + q0 + " / " + q1 + ")");
        IList supporting = Pov.NodeSupporting(Node(sc, "rb1"));   // das Feld gibt es nicht in jedem PoV-Stand
        Ok(Pov.NodeState(Node(sc, "rb1")) == 0 && (supporting == null || (Has(supporting, Node(sc, "ra1")) && !Has(supporting, Node(sc, "ra0")))),
            "Links_SupportingMatchesSupports");

        // Umziehen: die Zuordnung wandert mit dem Gem (anderer Support-Platz, Auren getauscht)
        cells.Remove("rb1"); cells["rb4"] = inner;
        sc = ResolveWith(b, only);
        Ok(On(sc, 0) == "0" && On(sc, 1) == "04", "Links_FollowTheSupportWhenMoved (" + On(sc, 0) + " / " + On(sc, 1) + ")");
        cells["ra0"] = B; cells["ra1"] = A;
        sc = ResolveWith(b, only);
        Ok(On(sc, 0) == "04" && On(sc, 1) == "0", "Links_FollowTheAuraWhenMoved (" + On(sc, 0) + " / " + On(sc, 1) + ")");
        cells["ra0"] = A; cells["ra1"] = B; cells.Remove("rb4"); cells["rb1"] = inner;

        // Leere Auswahl und fehlende Aura: der Support ruht und springt nicht auf andere Auren
        var none = AuraTargets.Parse(null);
        none.Set(Iid(inner), new string[0]);
        sc = ResolveWith(b, none);
        Ok(On(sc, 0) == "0" && On(sc, 1) == "0" && Pov.NodeState(Node(sc, "rb1")) != 0, "Links_EmptyEntryIdlesSupport (" + On(sc, 0) + " / " + On(sc, 1) + ", Zustand " + Pov.NodeState(Node(sc, "rb1")) + ")");
        cells.Remove("ra1");
        sc = ResolveWith(b, only);
        Ok(On(sc, 0) == "0" && Pov.NodeState(Node(sc, "rb1")) != 0, "Links_MissingAuraDoesNotSpread (" + On(sc, 0) + ", Zustand " + Pov.NodeState(Node(sc, "rb1")) + ")");
        cells["ra1"] = B;

        // Derselbe Support zweimal: ohne Ziele blockiert PoV den zweiten ("same support"), mit Zielen wirken beide
        object reach2 = Inst("aura-reach");
        cells["rb1"] = reach2;
        sc = ResolveWith(b, null);
        bool blocked = Pov.NodeState(Node(sc, "rb0")) != 0 || Pov.NodeState(Node(sc, "rb1")) != 0;
        var split = AuraTargets.Parse(null);
        split.Set(Iid(reach), new[] { Iid(A) });
        split.Set(Iid(reach2), new[] { Iid(B) });
        sc = ResolveWith(b, split);
        Ok(blocked && On(sc, 0) == "0" && On(sc, 1) == "1" && Pov.NodeState(Node(sc, "rb0")) == 0 && Pov.NodeState(Node(sc, "rb1")) == 0,
            "Links_SameSupportTwiceOnDifferentAuras (ohne Ziele blockiert " + blocked + ", mit " + On(sc, 0) + " / " + On(sc, 1) + ")");
        cells["rb1"] = inner;

        // Ausserhalb von Resolve bleibt die Nachbarschaft die ganze Flaeche (freie Plaetze, Trigger-Pruefungen)
        AuraLinks.Override = only;
        int outside = 0, inside = 0;
        bool adjOut, adjIn0, adjIn1;
        try
        {
            foreach (object n in (IEnumerable)Rows.NeighboursOf(Rows.AuraCell(1, true))) outside++;
            adjOut = Rows.AdjacentOf(Rows.AuraCell(1, true), Rows.AuraCell(0, false));
            AuraCost.Current = b;
            foreach (object n in (IEnumerable)Rows.NeighboursOf(Rows.AuraCell(1, true))) inside++;
            adjIn0 = Rows.AdjacentOf(Rows.AuraCell(1, true), Rows.AuraCell(0, false));
            adjIn1 = Rows.AdjacentOf(Rows.AuraCell(1, false), Rows.AuraCell(1, true));
        }
        finally { AuraCost.Current = null; AuraLinks.Override = null; }
        // von der Aura aus und mit ungleichen Nummern (inner liegt in rb1 und wirkt nur auf B in ra1)
        int fromA0 = 0, fromA1 = 0;
        bool a0b1, b1a0, a0b0, a1b1, a0a1, b0b1;
        AuraLinks.Override = only;
        AuraCost.Current = b;
        try
        {
            foreach (object n in (IEnumerable)Rows.NeighboursOf(Rows.AuraCell(0, false))) fromA0++;
            foreach (object n in (IEnumerable)Rows.NeighboursOf(Rows.AuraCell(1, false))) fromA1++;
            a0b1 = Rows.AdjacentOf(Rows.AuraCell(0, false), Rows.AuraCell(1, true));
            b1a0 = Rows.AdjacentOf(Rows.AuraCell(1, true), Rows.AuraCell(0, false));
            a0b0 = Rows.AdjacentOf(Rows.AuraCell(0, false), Rows.AuraCell(0, true));
            a1b1 = Rows.AdjacentOf(Rows.AuraCell(1, false), Rows.AuraCell(1, true));
            a0a1 = Rows.AdjacentOf(Rows.AuraCell(0, false), Rows.AuraCell(1, false));
            b0b1 = Rows.AdjacentOf(Rows.AuraCell(0, true), Rows.AuraCell(1, true));
        }
        finally { AuraCost.Current = null; AuraLinks.Override = null; }
        Ok(fromA0 == 10 && fromA1 == 11 && !a0b1 && !b1a0 && a0b0 && a1b1 && a0a1 && b0b1,
            "Links_BothDirectionsAndUnequalNumbers (" + fromA0 + ", " + fromA1 + ", " + a0b1 + b1a0 + a0b0 + a1b1 + a0a1 + b0b1 + ")");
        Ok(outside == 11 && adjOut, "Links_OutsideResolveWholeArea (" + outside + ")");
        Ok(inside == 10 && !adjIn0 && adjIn1, "Links_InsideResolveOnlyChosenPairs (" + inside + ", " + adjIn0 + ", " + adjIn1 + ")");

        // Probe fuer genau ein Board (GemPlayer.Validate rechnet den jetzigen Stand und die Kopie): nur die Kopie nimmt die
        // neue Zuordnung, der jetzige Stand behaelt die gespeicherte
        object probe = Pov.Copy(b);
        AuraLinks.ProbeBoard = probe;
        AuraLinks.ProbeTargets = only;
        object scNow, scProbe;
        try { scNow = Pov.Resolve(b, 100f, 200f, 0f, 200f); scProbe = Pov.Resolve(probe, 100f, 200f, 0f, 200f); }
        finally { AuraLinks.ProbeBoard = null; AuraLinks.ProbeTargets = null; }
        Ok(On(scNow, 0) == "01" && On(scNow, 1) == "01" && On(scProbe, 0) == "0" && On(scProbe, 1) == "01",
            "Links_ProbeAppliesToItsBoardOnly (jetzt " + On(scNow, 0) + " / " + On(scNow, 1) + ", Probe " + On(scProbe, 0) + " / " + On(scProbe, 1) + ")");

        // Reihen bleiben unberuehrt
        cells["r0s0"] = Inst("spell-area"); cells["r0s1"] = Inst("wide");
        sc = ResolveWith(b, none);
        Ok(Has(Pov.NodeSupports(Node(sc, "r0s0")), Node(sc, "r0s1")), "Links_RowsUnaffected");
        cells.Remove("r0s0"); cells.Remove("r0s1");

        // ---- Ansicht ----
        sc = ResolveWith(b, only);
        IDictionary nodes = Pov.NodesOf(sc);
        bool[] p0 = AuraLinks.Pips(nodes, 0), p1 = AuraLinks.Pips(nodes, 1), p2 = AuraLinks.Pips(nodes, 2);
        Ok(p0.Length == 6 && p0[0] && !p0[1] && p1[0] && p1[1] && !p1[2] && !p2[0], "View_PipsShowActingSupports");
        Ok(AuraLinks.Acts(nodes, 0) && AuraLinks.Acts(nodes, 1) && !AuraLinks.Acts(nodes, 2), "View_ActsForWorkingSupports");
        List<string> el = AuraLinks.Eligible(b, "rb1");
        Ok(el.Count == 2 && el[0] == "ra0" && el[1] == "ra1" && AuraLinks.Eligible(b, "rb3").Count == 0, "View_EligibleAuras (" + string.Join(",", el.ToArray()) + ")");
        cells["ra2"] = Inst("aura-curses");   // nimmt den Support nach PoVs Regel? (gleiche Tags wie rune-aura: ja)
        Ok(AuraLinks.Eligible(b, "rb1").Contains("ra2") == Supports(Defs["aura-inner"], Defs["aura-curses"]), "View_EligibleFollowsPovRule");
        cells.Remove("ra2");

        Dictionary<string, int> looks = AuraLinks.Looks(b, nodes, "rb1", null, only);
        int la, lb, ls;
        Ok(looks.TryGetValue("ra1", out lb) && lb == RowView.LookTarget && looks.TryGetValue("ra0", out la) && la == RowView.LookFree
            && looks.TryGetValue("rb1", out ls) && ls == RowView.LookTrigger && !looks.ContainsKey("rb0"), "View_PickLooks");
        looks = AuraLinks.Looks(b, nodes, null, "rb1", only);
        Ok(looks.Count == 1 && looks.ContainsKey("ra1") && looks["ra1"] == RowView.LookSupport, "View_HoverSupportShowsItsAuras (" + looks.Count + ")");
        looks = AuraLinks.Looks(b, nodes, null, "ra1", only);
        Ok(looks.Count == 2 && looks.ContainsKey("rb0") && looks.ContainsKey("rb1"), "View_HoverAuraShowsItsSupports (" + looks.Count + ")");
        Ok(AuraLinks.Looks(b, nodes, null, "r0s0", only).Count == 0 && AuraLinks.Looks(b, nodes, null, null, only).Count == 0, "View_NoLooksElsewhere");

        Ok(AuraLinks.PickStatus("Inner Circle", 1, 3, false) == "Inner Circle: 1 of 3 auras" && AuraLinks.PickStatus("Reach", 3, 3, true) == "Reach: all auras"
            && AuraLinks.PickStatus("Reach", 0, 2, false) == "Reach: no aura chosen" && AuraLinks.PickStatus("Reach", 0, 0, true) == "Reach: no aura takes it",
            "View_PickStatusTexts (" + AuraLinks.PickStatus("Inner Circle", 1, 3, false) + ")");
        Ok(AuraLinks.Chosen(b, only, "rb1") == 1 && AuraLinks.Chosen(b, only, "rb0") == 2 && AuraLinks.Chosen(b, none, "rb1") == 0, "View_ChosenCounts");

        // ---- Bedienung ----
        Ok(AuraLinks.ClickKind(b, null, "rb1", true, false) == AuraLinks.ClickStart, "Click_SupportStartsPicking");
        Ok(AuraLinks.ClickKind(b, "rb1", "rb1", true, false) == AuraLinks.ClickEnd, "Click_SameSupportEnds");
        Ok(AuraLinks.ClickKind(b, "rb1", "rb0", true, false) == AuraLinks.ClickStart, "Click_OtherSupportSwitches");
        Ok(AuraLinks.ClickKind(b, "rb1", "ra0", true, false) == AuraLinks.ClickToggle, "Click_AuraTogglesWhilePicking");
        Ok(AuraLinks.ClickKind(b, null, "ra0", true, false) == AuraLinks.ClickPass, "Click_AuraWithoutPickingGoesToPov");
        Ok(AuraLinks.ClickKind(b, "rb1", "ra3", true, false) == AuraLinks.ClickEndPass && AuraLinks.ClickKind(b, "rb1", "r0s0", true, false) == AuraLinks.ClickEndPass
            && AuraLinks.ClickKind(b, "rb1", "gstash:3", true, false) == AuraLinks.ClickEndPass, "Click_ElsewhereEndsAndPasses");
        Ok(AuraLinks.ClickKind(b, "rb1", "ra0", false, false) == AuraLinks.ClickEnd && AuraLinks.ClickKind(b, null, "rb1", false, false) == AuraLinks.ClickPass, "Click_RightClickOnlyEnds");
        Ok(AuraLinks.ClickKind(b, null, "rb1", true, true) == AuraLinks.ClickPass && AuraLinks.ClickKind(b, "rb1", "ra0", true, true) == AuraLinks.ClickEndPass, "Click_BusyHandNeverPicks");
        Ok(AuraLinks.ClickKind(b, null, "rb3", true, false) == AuraLinks.ClickPass, "Click_EmptySupportPlacePasses");
        // Der Support der Zielwahl liegt nicht mehr an seinem Platz: wie ohne Zielwahl, aber sie endet
        Ok(AuraLinks.ClickKind(b, "rb3", "ra0", true, false) == AuraLinks.ClickEndPass && AuraLinks.ClickKind(b, "rb3", "rb1", true, false) == AuraLinks.ClickStart
            && AuraLinks.ClickKind(b, "rb3", "ra0", false, false) == AuraLinks.ClickEnd, "Click_PickedSupportGoneEnds");
        object locked = Pov.Copy(b);
        Pov.UnlockedOf(locked).Remove("rb1");
        Ok(AuraLinks.ClickKind(locked, null, "rb1", true, false) == AuraLinks.ClickPass, "Click_LockedPlacePasses");
        cells["ra2"] = Inst("rune-aura");
        object odd = MakeDef("row-only", Pov.RoleSupport, 0, 0, 4, false, null, false, false, false);
        cells["rb2"] = InstOf(odd);
        Ok(AuraLinks.ClickKind(b, "rb2", "ra0", true, false) == AuraLinks.ClickRefuse, "Click_AuraThatCannotTakeItRefuses");
        cells.Remove("rb2");

        AuraTargets next = AuraLinks.Toggled(b, AuraTargets.Parse(null), "rb1", "ra0");
        Ok(next != null && next.Has(Iid(inner)) && !next.Allows(Iid(inner), Iid(A)) && next.Allows(Iid(inner), Iid(B)) && next.Allows(Iid(inner), Iid(cells["ra2"])),
            "Toggle_FromDefaultTakesOneAuraOut (" + (next == null ? "null" : next.Serialize()) + ")");
        AuraTargets back = AuraLinks.Toggled(b, next, "rb1", "ra0");
        Ok(back != null && !back.Has(Iid(inner)), "Toggle_AllChosenIsDefaultAgain (" + (back == null ? "null" : back.Serialize()) + ")");
        Ok(AuraLinks.Toggled(b, next, "rb3", "ra0") == null && AuraLinks.Toggled(b, next, "rb1", "ra4") == null, "Toggle_NeedsSupportAndAura");
        Ok(next.Count == 1 && AuraTargets.Parse(null).Count == 0, "Toggle_DoesNotChangeItsInput");
        // Review 06.12.: B ist abgewaehlt und geht ins Gem-Inventar; A aus und wieder an; B kommt zurueck -> weiter ohne den Support
        AuraTargets lone = AuraLinks.Toggled(b, AuraTargets.Parse(null), "rb1", "ra1");   // inner nicht mehr auf B
        lone = AuraLinks.Toggled(b, lone, "rb1", "ra2");                                 // und nicht auf die dritte Aura: nur noch A
        object third = cells["ra2"];
        cells.Remove("ra1"); cells.Remove("ra2");
        lone = AuraLinks.Toggled(b, lone, "rb1", "ra0");
        lone = AuraLinks.Toggled(b, lone, "rb1", "ra0");
        cells["ra1"] = B; cells["ra2"] = third;
        sc = ResolveWith(b, lone);
        Ok(lone.Has(Iid(inner)) && On(sc, 0) == "01" && On(sc, 1) == "0" && On(sc, 2) == "0", "Toggle_ReturningAuraStaysExcluded (" + On(sc, 0) + " / " + On(sc, 1) + " / " + On(sc, 2) + ", " + lone.Serialize().Length + " Zeichen)");
        // Supports im Bereich bleiben beim Umschalten die juengsten Eintraege
        var full = AuraTargets.Parse(null);
        full.Set(Iid(reach), new[] { Iid(A) });
        for (int i = 0; i < AuraTargets.MaxEntries - 1; i++) full.Set("x" + i, new[] { "a" });
        AuraTargets after = AuraLinks.Toggled(b, full, "rb1", "ra0");
        Ok(after.Has(Iid(reach)) && after.Has(Iid(inner)) && !after.Has("x0") && after.Count == AuraTargets.MaxEntries, "Toggle_KeepsSupportsInTheArea (" + after.Count + ")");
        // Zwischenspeicher: gleicher Text = dieselbe Zuordnung, anderer Text = neu gelesen
        AuraTargets c1 = AuraLinks.Cached("v1|s=a!b"), c2 = AuraLinks.Cached("v1|s=a!b"), c3 = AuraLinks.Cached(""), c4 = AuraLinks.Cached(null);
        Ok(ReferenceEquals(c1, c2) && c1.Has("s") && c3.Count == 0 && c4.Count == 0 && AuraLinks.Cached("v1|s=a!b").Has("s"), "Cache_ByText");
        string line = AuraLinks.LogLine(b, next, "rb1");
        Ok(line.Contains("aura-inner") && line.Contains("rb1") && line.Contains("2 von 3") && line.Contains("rune-aura"), "Toggle_LogLine (" + line + ")");
        cells.Remove("ra2");

        // ---- Layout: Punkte zwischen Aura und Support, alles im Rahmen ----
        float userRoom = RowLayout.BridgeRoom(1250f, -1.35f), userPitch = 57.1f / 0.96f;
        RowBox box = RowLayout.ComputeBridge(584f, 668f, userRoom, Frame, userPitch, 36f, 2, GemStash.Size);
        string bad = "";
        const float S3 = 1.732051f;
        for (int k = 0; k < Rows.AuraCount; k++)
        {
            float ax, ay, sx, sy, last = float.MinValue;
            RowLayout.AuraCenter(box, k, false, out ax, out ay);
            RowLayout.AuraCenter(box, k, true, out sx, out sy);
            if (sy - ay < 2f * box.R + RowLayout.AuraLinkH - 0.01f) bad += " Abstand" + k;
            for (int i = 0; i < Rows.AuraCount; i++)
            {
                float px, py, pw, ph;
                RowLayout.AuraPip(box, k, i, out px, out py, out pw, out ph);
                if (py < ay + box.R - 0.01f || py + ph > sy - box.R + 0.01f) bad += " Hoehe" + k + i;
                if (px < ax - S3 * box.R / 2f - 0.01f || px + pw > ax + S3 * box.R / 2f + 0.01f) bad += " Breite" + k + i;
                if (px < last + 0.49f) bad += " Ueberlappt" + k + i;
                if (pw < 2f || ph < 3f) bad += " Klein" + k + i;
                last = px + pw;
            }
        }
        float fx, fy, fw, fh, s5x, s5y;
        RowLayout.AuraFrame(box, out fx, out fy, out fw, out fh);
        RowLayout.AuraCenter(box, 5, true, out s5x, out s5y);
        if (s5y + box.R > fy + fh + 0.01f || fy + fh > box.StashY - RowLayout.StashHeadH + 0.01f) bad += " Rahmen";
        Ok(bad.Length == 0, "Layout_PipsBetweenAuraAndSupport (R " + box.R.ToString("0.00") + ")" + bad);
    }
}
