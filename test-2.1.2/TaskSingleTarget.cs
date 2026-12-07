// 2.1.2 (Auftrag 06.12.2026, Nutzer: "der aura support der movement speed gibt soll nur einmal supporten koennen und nicht
// all"; Auswahl "Beide"): Battle Hymn (senf-battle-hymn) und Following Wind (support-aura-movement) unterstuetzen im
// Aura-Bereich hoechstens EINE Aura. Ohne Eintrag ist das die erste Aura der Reihe, die den Support annimmt (eingeschaltete
// zuerst); ein Klick in der Zielwahl verlegt das Ziel, statt eines dazuzunehmen. Alle anderen Supports bleiben wie in 2.1.1.
using System;
using System.Collections;
using System.Collections.Generic;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void TaskSingleTarget()
    {
        System.Console.WriteLine("Ein-Ziel-Supports im Aura-Bereich (2.1.2)");

        // ---- Zuordnung: genau eine Aura ----
        var three = new List<string> { "a", "b", "c" };
        AuraTargets u = AuraTargets.Parse(null);
        u.SetOnly("s", "b", three);
        Ok(u.Has("s") && u.Of("s").Count == 1 && u.Allows("s", "b") && !u.Allows("s", "a") && !u.Allows("s", "c") && !u.Allows("s", "neu")
            && u.Serialize() == "v1|s=b!a,c", "Only_PinsOneAura (" + u.Serialize() + ")");
        u = AuraTargets.Parse("v1|s=a,c!b");
        u.SetOnly("s", "c", three);
        Ok(u.Of("s").Count == 1 && u.Allows("s", "c") && !u.Allows("s", "a") && !u.Allows("s", "b")
            && AuraTargets.Parse(u.Serialize()).Serialize() == u.Serialize(), "Only_FromSeveralKeepsTheRestExcluded (" + u.Serialize() + ")");
        u.SetOnly("s", null, three);
        Ok(u.Has("s") && u.Of("s").Count == 0 && !u.Allows("s", "a") && !u.Allows("s", "c"), "Only_NoAuraIsAnEmptyEntry (" + u.Serialize() + ")");
        // eine gewaehlte Aura, die gerade nicht im Bereich liegt, bleibt nicht nebenher gewaehlt
        u = AuraTargets.Parse("v1|s=weg,a");
        u.SetOnly("s", "a", new List<string> { "a", "b" });
        Ok(u.Of("s").Count == 1 && u.Allows("s", "a") && !u.Allows("s", "weg"), "Only_AbsentChosenAuraIsDropped (" + u.Serialize() + ")");
        u = AuraTargets.Parse("v1|x=a");
        u.SetOnly("", "a", three); u.SetOnly(null, "a", three); u.SetOnly("s s", "a", three);
        Ok(u.Serialize() == "v1|x=a", "Only_BadSupportIdChangesNothing (" + u.Serialize() + ")");

        // ---- Liste der Ein-Ziel-Supports ----
        object dWind = Defs.ContainsKey("support-aura-movement") ? Defs["support-aura-movement"] : MakeDef("support-aura-movement", Pov.RoleSupport, 0, 0, 8388608, false, null, false, false, false);
        object dHymn = Defs.ContainsKey("senf-battle-hymn") ? Defs["senf-battle-hymn"] : MakeDef("senf-battle-hymn", Pov.RoleSupport, 0, 0, 8388608, false, null, false, false, false);
        if (!Defs.ContainsKey("aura-inner")) MakeDef("aura-inner", Pov.RoleSupport, 0, 0, 8388608, false, null, false, false, false);
        Ok(AuraLinks.IsSingle(dWind) && AuraLinks.IsSingle(dHymn) && !AuraLinks.IsSingle(Defs["aura-reach"]) && !AuraLinks.IsSingle(Defs["aura-inner"]) && !AuraLinks.IsSingle(null)
            && Array.IndexOf(AuraLinks.SingleTarget, "senf-battle-hymn") >= 0 && Array.IndexOf(AuraLinks.SingleTarget, "support-aura-movement") >= 0,
            "Single_ListHasBattleHymnAndFollowingWind (" + string.Join(", ", AuraLinks.SingleTarget) + ")");

        // ---- Wirkung: PoVs Resolve verknuepft nur das eine Ziel ----
        object b = OpenAll(Pov.FreshBoard());
        object A = Inst("rune-aura"), B = Inst("rune-aura"), C = Inst("rune-aura");
        object reach = Inst("aura-reach"), wind = Inst("support-aura-movement"), hymn = Inst("senf-battle-hymn");
        IDictionary cells = Pov.CellsOf(b);
        cells["ra0"] = A; cells["ra1"] = B; cells["ra3"] = C;
        cells["rb0"] = reach; cells["rb1"] = wind; cells["rb2"] = hymn;
        Pov.OnOf(b).Add("ra0"); Pov.OnOf(b).Add("ra1"); Pov.OnOf(b).Add("ra3");
        AuraTargets empty = AuraTargets.Parse(null);

        object sc = ResolveWith(b, null);
        Ok(On(sc, 0) == "012" && On(sc, 1) == "0" && On(sc, 3) == "0", "Single_DefaultIsFirstAuraOfTheRow (" + On(sc, 0) + " / " + On(sc, 1) + " / " + On(sc, 3) + ")");
        Ok(On(sc, 0).Contains("0") && On(sc, 1).Contains("0") && On(sc, 3).Contains("0"), "Single_OtherSupportsStillOnEveryAura");
        Ok(Pov.NodeState(Node(sc, "rb1")) == 0 && Pov.NodeState(Node(sc, "rb2")) == 0 && Pov.NodeSupports(Node(sc, "ra0")).Count == 3 && Pov.NodeSupports(Node(sc, "ra1")).Count == 1,
            "Single_BothMayShareTheOneAura (ra0 " + Pov.NodeSupports(Node(sc, "ra0")).Count + ", ra1 " + Pov.NodeSupports(Node(sc, "ra1")).Count + " Verbindungen)");
        Ok(AuraLinks.Target(b, empty, "rb1") == "ra0" && AuraLinks.Target(b, empty, "rb2") == "ra0" && AuraLinks.Target(b, empty, "rb0") == null
            && AuraLinks.Target(b, empty, "rb4") == null && AuraLinks.Target(null, empty, "rb1") == null && AuraLinks.Target(b, null, "rb1") == "ra0", "Single_TargetCell");

        // Klick verlegt das Ziel (statt es dazuzunehmen)
        AuraTargets moved = AuraLinks.Toggled(b, empty, "rb1", "ra1");
        sc = ResolveWith(b, moved);
        Ok(moved != null && On(sc, 0) == "02" && On(sc, 1) == "01" && On(sc, 3) == "0" && moved.Of(Iid(wind)).Count == 1 && !moved.Has(Iid(hymn)) && !moved.Has(Iid(reach)),
            "Single_ClickMovesTheTarget (" + On(sc, 0) + " / " + On(sc, 1) + " / " + On(sc, 3) + ")");
        AuraTargets moved2 = AuraLinks.Toggled(b, moved, "rb1", "ra3");
        sc = ResolveWith(b, moved2);
        Ok(On(sc, 0) == "02" && On(sc, 1) == "0" && On(sc, 3) == "01" && moved2.Of(Iid(wind)).Count == 1, "Single_SecondClickMovesAgain (" + On(sc, 0) + " / " + On(sc, 1) + " / " + On(sc, 3) + ")");
        Ok(empty.Count == 0 && moved.Allows(Iid(wind), Iid(B)) && !moved.Allows(Iid(wind), Iid(C)), "Single_ToggleDoesNotChangeItsInput");
        // Klick auf das jetzige Ziel: der Support ruht (keine Aura), ein weiterer Klick setzt ihn wieder
        AuraTargets rest = AuraLinks.Toggled(b, moved2, "rb1", "ra3");
        sc = ResolveWith(b, rest);
        Ok(rest.Has(Iid(wind)) && On(sc, 0) == "02" && On(sc, 1) == "0" && On(sc, 3) == "0" && Pov.NodeState(Node(sc, "rb1")) != 0 && AuraLinks.Target(b, rest, "rb1") == null,
            "Single_ClickOnTheTargetRestsTheSupport (" + On(sc, 0) + " / " + On(sc, 1) + " / " + On(sc, 3) + ")");
        AuraTargets again = AuraLinks.Toggled(b, rest, "rb1", "ra0");
        sc = ResolveWith(b, again);
        Ok(On(sc, 0) == "012" && On(sc, 1) == "0" && On(sc, 3) == "0", "Single_ClickAfterRestSetsTheTarget (" + On(sc, 0) + ")");
        // aus dem Standard heraus: Klick auf die erste Aura (das jetzige Ziel) laesst ihn ruhen, nicht "alle"
        AuraTargets fromDefault = AuraLinks.Toggled(b, empty, "rb1", "ra0");
        Ok(fromDefault.Has(Iid(wind)) && AuraLinks.Target(b, fromDefault, "rb1") == null, "Single_ClickOnDefaultTargetRests (" + fromDefault.Serialize().Length + " Zeichen)");
        // die anderen Supports schalten weiter einzeln um
        AuraTargets normal = AuraLinks.Toggled(b, empty, "rb0", "ra1");
        sc = ResolveWith(b, normal);
        Ok(normal.Of(Iid(reach)).Count == 2 && On(sc, 0) == "012" && On(sc, 1) == "" && On(sc, 3) == "0", "Single_OtherSupportsToggleAsBefore (" + On(sc, 0) + " / " + On(sc, 1) + " / " + On(sc, 3) + ")");

        // Das Ziel haengt an der Aura (Iid): es zieht mit ihr um und springt nicht, wenn sie fehlt
        cells.Remove("ra1"); cells["ra4"] = B; Pov.OnOf(b).Add("ra4");
        sc = ResolveWith(b, moved);
        Ok(On(sc, 4) == "01" && On(sc, 0) == "02" && AuraLinks.Target(b, moved, "rb1") == "ra4", "Single_TargetFollowsTheAura (" + On(sc, 0) + " / " + On(sc, 4) + ")");
        cells.Remove("ra4");
        sc = ResolveWith(b, moved);
        Ok(On(sc, 0) == "02" && On(sc, 3) == "0" && AuraLinks.Target(b, moved, "rb1") == null && Pov.NodeState(Node(sc, "rb1")) != 0, "Single_MissingTargetDoesNotJump (" + On(sc, 0) + " / " + On(sc, 3) + ")");
        cells["ra1"] = B; Pov.OnOf(b).Remove("ra4");

        // Standard: eingeschaltete Auren zuerst, sonst die erste, die den Support annimmt; gesperrte und unpassende zaehlen nicht
        Pov.OnOf(b).Remove("ra0");
        sc = ResolveWith(b, null);
        Ok(AuraLinks.Target(b, empty, "rb1") == "ra1" && On(sc, 1) == "012" && !On(sc, 0).Contains("1"), "Single_DefaultPrefersSwitchedOnAura (" + On(sc, 0) + " / " + On(sc, 1) + ")");
        Pov.OnOf(b).Remove("ra1"); Pov.OnOf(b).Remove("ra3");
        Ok(AuraLinks.Target(b, empty, "rb1") == "ra0", "Single_DefaultFirstAuraWhenAllAreOff");
        Pov.OnOf(b).Add("ra0"); Pov.OnOf(b).Add("ra1"); Pov.OnOf(b).Add("ra3");
        object lockedB = Pov.Copy(b);
        Pov.UnlockedOf(lockedB).Remove("ra0");
        Ok(AuraLinks.Target(lockedB, empty, "rb1") == "ra1", "Single_LockedAuraPlaceIsSkipped");
        object oddAura = MakeDef("odd-aura", Pov.RoleAura, 512, 0, 0, false, null, false, false, false);   // nimmt Aura-Supports nicht an
        cells["ra0"] = InstOf(oddAura);
        bool takes = Supports(dWind, oddAura);
        sc = ResolveWith(b, null);
        Ok(!takes && AuraLinks.Target(b, empty, "rb1") == "ra1" && On(sc, 1) == "012", "Single_AuraThatCannotTakeItIsSkipped (nimmt an " + takes + ", " + On(sc, 1) + ")");
        cells["ra0"] = A;

        // ---- Gespeicherte Ziel-Mengen aus 2.1.x: wirken als ein Ziel und werden auf eins gekuerzt ----
        var old = AuraTargets.Parse(null);
        old.Set(Iid(reach), new[] { Iid(A), Iid(B) });
        old.Set(Iid(wind), new[] { Iid(B), Iid(C) });       // 2.1.1: zwei Ziele
        old.Set(Iid(hymn), new[] { Iid(C), Iid(A), Iid(B) });   // 2.1.1: alle drei einzeln gewaehlt
        string oldRaw = old.Serialize();
        sc = ResolveWith(b, old);
        Ok(On(sc, 0) == "02" && On(sc, 1) == "01" && On(sc, 3) == "", "Trim_SavedSeveralTargetsActAsOne (" + On(sc, 0) + " / " + On(sc, 1) + " / " + On(sc, 3) + ")");
        AuraTargets cut = AuraLinks.Trimmed(b, old);
        Ok(cut != null && cut.Of(Iid(wind)).Count == 1 && cut.Allows(Iid(wind), Iid(B)) && !cut.Allows(Iid(wind), Iid(C))
            && cut.Of(Iid(hymn)).Count == 1 && cut.Allows(Iid(hymn), Iid(A)) && !cut.Allows(Iid(hymn), Iid(B)) && !cut.Allows(Iid(hymn), Iid(C)),
            "Trim_ShortensToTheActingTarget (" + (cut == null ? "null" : cut.Serialize().Length + " Zeichen") + ")");
        Ok(cut != null && cut.Of(Iid(reach)).Count == 2 && cut.Allows(Iid(reach), Iid(A)) && cut.Allows(Iid(reach), Iid(B)) && !cut.Allows(Iid(reach), Iid(C)), "Trim_LeavesOtherSupportsAlone");
        Ok(old.Serialize() == oldRaw, "Trim_DoesNotChangeItsInput");
        object scCut = ResolveWith(b, cut);
        Ok(On(scCut, 0) == On(sc, 0) && On(scCut, 1) == On(sc, 1) && On(scCut, 3) == On(sc, 3), "Trim_ChangesNothingThatActs (" + On(scCut, 0) + " / " + On(scCut, 1) + " / " + On(scCut, 3) + ")");
        Ok(AuraLinks.Trimmed(b, cut) == null && AuraLinks.Trimmed(b, empty) == null && AuraLinks.Trimmed(null, old) == null && AuraLinks.Trimmed(b, null) == null
            && AuraLinks.Trimmed(b, moved) == null, "Trim_NothingToDoIsNull");
        string trimLine = AuraLinks.TrimLine(b, old, cut);
        Ok(trimLine.Contains("support-aura-movement") && trimLine.Contains("senf-battle-hymn") && trimLine.Contains("rb1") && trimLine.Contains("2 -> 1") && trimLine.Contains("3 -> 1") && !trimLine.Contains("aura-reach"),
            "Trim_LogLine (" + trimLine + ")");
        // keine der gewaehlten Auren liegt im Bereich, oder der Text ist Muell: kein Fehler, der Support ruht bzw. gilt der Standard
        AuraTargets gone = AuraTargets.Parse("v1|" + Iid(wind) + "=xx,yy");
        sc = ResolveWith(b, gone);
        AuraTargets goneCut = AuraLinks.Trimmed(b, gone);
        Ok(!On(sc, 0).Contains("1") && !On(sc, 1).Contains("1") && goneCut != null && goneCut.Of(Iid(wind)).Count == 1 && goneCut.Allows(Iid(wind), "xx") && !goneCut.Allows(Iid(wind), Iid(A)),
            "Trim_AbsentTargetsKeepTheFirst (" + (goneCut == null ? "null" : goneCut.Serialize().Length + " Zeichen") + ")");
        sc = ResolveWith(b, AuraTargets.Parse("v1|" + Iid(wind) + "=,,|=|" + Iid(hymn)));
        Ok(sc != null && AuraLinks.Trimmed(b, AuraTargets.Parse("v9|kaputt")) == null, "Trim_GarbageIsHarmless");

        // Probe fuer genau ein Board (GemPlayer.Validate): die Kopie rechnet mit dem verlegten Ziel, der jetzige Stand nicht
        object probe = Pov.Copy(b);
        AuraLinks.ProbeBoard = probe;
        AuraLinks.ProbeTargets = moved;
        object scNow, scProbe;
        try { scNow = Pov.Resolve(b, 100f, 200f, 0f, 200f); scProbe = Pov.Resolve(probe, 100f, 200f, 0f, 200f); }
        finally { AuraLinks.ProbeBoard = null; AuraLinks.ProbeTargets = null; }
        Ok(On(scNow, 0) == "012" && On(scNow, 1) == "0" && On(scProbe, 0) == "02" && On(scProbe, 1) == "01", "Single_ProbeAppliesToItsBoardOnly (jetzt " + On(scNow, 0) + " / " + On(scNow, 1) + ", Probe " + On(scProbe, 0) + " / " + On(scProbe, 1) + ")");

        // Ausserhalb von Resolve bleibt die Nachbarschaft die ganze Flaeche; Reihen bleiben unberuehrt
        int outside = 0;
        foreach (object n in (IEnumerable)Rows.NeighboursOf(Rows.AuraCell(1, true))) outside++;
        cells["r0s0"] = Inst("spell-area"); cells["r0s1"] = Inst("wide");
        sc = ResolveWith(b, null);
        Ok(outside == 11 && Has(Pov.NodeSupports(Node(sc, "r0s0")), Node(sc, "r0s1")), "Single_OutsideResolveAndRowsUnaffected (" + outside + ")");
        cells.Remove("r0s0"); cells.Remove("r0s1");

        // ---- Ansicht ----
        sc = ResolveWith(b, null);
        IDictionary nodes = Pov.NodesOf(sc);
        Ok(AuraLinks.Chosen(b, empty, "rb1") == 1 && AuraLinks.Chosen(b, empty, "rb0") == 3 && AuraLinks.Chosen(b, moved, "rb1") == 1 && AuraLinks.Chosen(b, rest, "rb1") == 0 && AuraLinks.Chosen(b, old, "rb1") == 1,
            "View_SingleCountsOneChosen (" + AuraLinks.Chosen(b, empty, "rb1") + ", " + AuraLinks.Chosen(b, old, "rb1") + ")");
        Dictionary<string, int> looks = AuraLinks.Looks(b, nodes, "rb1", null, empty);
        Ok(looks.Count == 4 && looks["rb1"] == RowView.LookTrigger && looks["ra0"] == RowView.LookTarget && looks["ra1"] == RowView.LookFree && looks["ra3"] == RowView.LookFree, "View_SinglePickLooksOneTarget (" + looks.Count + ")");
        looks = AuraLinks.Looks(b, nodes, "rb0", null, empty);
        Ok(looks["ra0"] == RowView.LookTarget && looks["ra1"] == RowView.LookTarget && looks["ra3"] == RowView.LookTarget, "View_OtherPickLooksAllTargets");

        Ok(AuraLinks.PickText(b, empty, "rb1") == "support-aura-movement: rune-aura · supports only one aura"
            && AuraLinks.PickText(b, rest, "rb1") == "support-aura-movement: no aura chosen · supports only one aura"
            && AuraLinks.PickText(b, empty, "rb0") == "aura-reach: all auras" && AuraLinks.PickText(b, normal, "rb0") == "aura-reach: 2 of 3 auras"
            && AuraLinks.PickText(b, empty, "rb4") == "", "View_PickTextNamesTheOneAura (" + AuraLinks.PickText(b, empty, "rb1") + " | " + AuraLinks.PickText(b, rest, "rb1") + ")");
        object noAura = Pov.Copy(b);
        Pov.CellsOf(noAura).Remove("ra0"); Pov.CellsOf(noAura).Remove("ra1"); Pov.CellsOf(noAura).Remove("ra3");
        Ok(AuraLinks.PickText(noAura, empty, "rb1") == "support-aura-movement: no aura takes it", "View_PickTextWithoutAuras (" + AuraLinks.PickText(noAura, empty, "rb1") + ")");
        Ok(AuraLinks.PickNote(b, "rb1") == "Click an aura to move it · click support to end" && AuraLinks.PickNote(b, "rb0") == "Click auras · click support to end"
            && AuraLinks.PickNote(b, "rb4") == "Click auras · click support to end", "View_PickNoteForSingle (" + AuraLinks.PickNote(b, "rb1") + ")");

        // Tooltip des Supports im Aura-Bereich: ein Satz dazu, ausser der Text sagt es schon (Gem Extensions 2.3.2, Battle Hymn)
        string hinted = AuraLinks.TipHint(b, "rb1", "Supported buff auras also grant 6% increased movement speed.");
        Ok(hinted.StartsWith("Supported buff auras also grant 6% increased movement speed.") && hinted.Contains("Supports only one aura.") && hinted.Length > 60, "Tip_SingleSupportGetsTheHint (" + hinted.Replace("\n", " | ") + ")");
        string own = "A supported buff aura also grants +8% movement speed. Supports only one aura.";
        Ok(AuraLinks.TipHint(b, "rb2", own) == own && AuraLinks.TipHint(b, "rb2", "x") != "x", "Tip_NoSecondHintWhenTheTextHasIt");
        Ok(AuraLinks.TipHint(b, "rb0", "Reach") == "Reach" && AuraLinks.TipHint(b, "ra0", "Aura") == "Aura" && AuraLinks.TipHint(b, "r0s1", "Row") == "Row" && AuraLinks.TipHint(b, "rb4", "Empty") == "Empty"
            && AuraLinks.TipHint(null, "rb1", "x") == "x" && AuraLinks.TipHint(b, "rb1", null) == null && AuraLinks.TipHint(b, "rb1", "") == "" && AuraLinks.TipHint(b, null, "x") == "x",
            "Tip_OnlyForSingleSupportsInTheAuraArea");

        // ---- Bedienung und Diagnose ----
        Ok(AuraLinks.ClickKind(b, null, "rb1", true, false) == AuraLinks.ClickStart && AuraLinks.ClickKind(b, "rb1", "ra1", true, false) == AuraLinks.ClickToggle
            && AuraLinks.ClickKind(b, "rb1", "rb1", true, false) == AuraLinks.ClickEnd, "Click_SingleUsesTheSamePickMode");
        string line = AuraLinks.LogLine(b, moved, "rb1"), line0 = AuraLinks.LogLine(b, empty, "rb1"), lineN = AuraLinks.LogLine(b, empty, "rb0");
        Ok(line.Contains("support-aura-movement") && line.Contains("rb1") && line.Contains("1 von 3") && line.Contains("ein Ziel") && line0.Contains("1 von 3") && line0.Contains("ein Ziel")
            && lineN.Contains("3 von 3") && lineN.Contains("alle") && !lineN.Contains("ein Ziel"), "Single_LogLine (" + line + " | " + lineN + ")");
        // Supports im Bereich bleiben beim Verlegen die juengsten Eintraege
        var full = AuraTargets.Parse(null);
        full.Set(Iid(reach), new[] { Iid(A) });
        for (int i = 0; i < AuraTargets.MaxEntries - 1; i++) full.Set("x" + i, new[] { "a" });
        AuraTargets after = AuraLinks.Toggled(b, full, "rb1", "ra1");
        Ok(after.Has(Iid(reach)) && after.Has(Iid(wind)) && !after.Has("x0") && after.Count == AuraTargets.MaxEntries, "Single_MoveKeepsSupportsInTheArea (" + after.Count + ")");
    }
}
