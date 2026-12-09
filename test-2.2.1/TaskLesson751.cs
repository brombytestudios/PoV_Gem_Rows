// Gem Rows 2.2.0 fuer PoV 7.5.1: erste Gem-Lektion mit Mighty Blow + Knockback (Entscheidung des Nutzers 09.12.2026 "Sonderregel"):
// vor Eikthyr nimmt der erste Support-Sockel der Reihe, in der der Lektions-Skill liegt (rXs1), nur den Knockback der Lektion. Eine
// schon laufende alte Lektion (Warm Hearth in ra0) behaelt die Regel von 2.1.3.
// Geprueft: die reinen Regeln (KnockbackCell, OpenCells, Check, Candidates, IsLessonCell, CellOfIid), PoVs Room() auf unseren Zellen
// in jeder Phase der Lektion, Laden, und die PoV-Tatsachen 7.5.1 (Cecil): GemStarter.SkillId/SupportId und Schluessel, Lesson.Knockback.
using System;
using System.Collections.Generic;
using System.Linq;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void TaskLesson751()
    {
        System.Console.WriteLine("Erste Gem-Lektion mit Knockback (2.2.0 fuer PoV 7.5.1)");
        bool wasKb = Lesson.Knockback, wasSup = Lesson.Supported;
        try { LessonKnockbackBody(); }
        finally { Lesson.Knockback = wasKb; Lesson.Supported = wasSup; }
    }

    static void LessonKnockbackBody()
    {
        // ---- rein ----
        Ok(Lesson.KnockbackCell("r2s0") == "r2s1" && Lesson.KnockbackCell("r7s0") == "r7s1" && Lesson.KnockbackCell("r2s1") == null && Lesson.KnockbackCell("ra0") == null
            && Lesson.KnockbackCell(null) == null && Lesson.KnockbackCell("gstash:3") == null, "Lesson751_KnockbackCellIsFirstSupportOfTheRow");

        var d = new Dictionary<string, string>();
        var where = new Dictionary<string, string>();   // Iid -> Zelle im Board
        Func<string, string> get = delegate (string k) { string v; return d.TryGetValue(k, out v) ? v : null; };
        Func<string, string> cellOf = delegate (string iid) { string v; return iid != null && where.TryGetValue(iid, out v) ? v : null; };
        Func<UnlockState, List<string>> open = u => Lesson.OpenCells(true, true, u, get, cellOf);
        Func<List<string>, string> J = l => string.Join(",", l.OrderBy(x => x).ToArray());

        Ok(open(U()).Count == 0, "Lesson751_NothingOpenBeforeTheFirstKill");
        d[Lesson.GivenKey] = "1";
        List<string> o = open(U());
        Ok(o.Count == Rows.OpenRows && Enumerable.Range(0, Rows.OpenRows).All(r => o.Contains(Rows.Id(r, 1))),
            "Lesson751_BeforeTheSkillIsCutFirstSupportsOfOpenRowsOpen (Korrektur 2.2.0: PoVs Room; " + J(o) + ")");
        Ok(open(U(Step.Rows78)).Count == Rows.RowCount, "Lesson751_WithRows78AlsoRows7And8 (" + open(U(Step.Rows78)).Count + ")");
        d[Lesson.SkillKey] = "A";
        Ok(open(U()).Count == 0, "Lesson751_SkillCutNotYetPlaced_NothingOpen");
        where["A"] = "r3s0";
        o = open(U());
        Ok(o.Count == 1 && o[0] == "r3s1", "Lesson751_SkillInMainSocketOpensItsFirstSupport (" + J(o) + ")");
        where["A"] = "r3s2";   // ein Skill liegt nie in einem Support-Sockel (RowRules); sicherheitshalber: nichts auf
        Ok(open(U()).Count == 0, "Lesson751_SkillOutsideAMainSocketOpensNothing");
        where["A"] = "r3s0"; d[Lesson.SupportKey] = "S"; where["S"] = "r3s1";
        o = open(U());
        Ok(o.Count == 1 && o[0] == "r3s1", "Lesson751_SupportInPlaceNoDouble (" + J(o) + ")");
        d[Lesson.DoneKey] = "1";
        o = open(U());
        Ok(o.Count == 1 && o[0] == "r3s1", "Lesson751_DoneTheSupportPlaceStaysWhileTheKnockbackLiesThere (" + J(o) + ")");
        where.Remove("S");
        Ok(open(U()).Count == 0, "Lesson751_DoneAndKnockbackTakenOut_Closed");
        where["S"] = "r5s1";   // nach der Lektion in eine andere Reihe gelegt: dieser Platz bleibt
        o = open(U());
        Ok(o.Count == 1 && o[0] == "r5s1", "Lesson751_DoneKnockbackElsewhereInAFirstSupport (" + J(o) + ")");
        Ok(open(U(Step.Col1)).Count == 0 && Lesson.OpenCells(false, true, U(), get, cellOf).Count == 0 && Lesson.OpenCells(true, true, null, get, cellOf).Count == 0
            && Lesson.OpenCells(true, true, U(), null, cellOf).Count == 0, "Lesson751_NoExtraAfterTheFirstColumnStepOrWithoutData");
        // alte Lektion (7.3.0, Warm Hearth in ra0) laeuft weiter: 2.1.3-Regel
        d.Clear(); where.Clear();
        d[Lesson.GivenKey] = "1"; d[Lesson.SkillKey] = "W"; where["W"] = "ra0";
        o = open(U());
        Ok(o.Count == 2 && o.Contains("ra0") && o.Contains("rb0"), "Lesson751_OldLessonInRa0KeepsThe213Rule (" + J(o) + ")");
        d[Lesson.SupportKey] = "G"; where.Remove("W"); where["G"] = "rb0";
        o = open(U());
        Ok(o.Contains("ra0") && o.Contains("rb0") && o.Count == 2, "Lesson751_OldLessonSupportInRb0KeepsThe213Rule (" + J(o) + ")");
        Ok(J(Lesson.OpenCells(true, false, U(), get, cellOf)) == J(Lesson.OpenCells(true, U(), get)), "Lesson751_WithoutKnockbackLike213");

        // Check: vor Col1 nimmt ein erster Support-Sockel nur den Knockback der Lektion
        d.Clear(); d[Lesson.GivenKey] = "1"; d[Lesson.SkillKey] = "A"; d[Lesson.SupportKey] = "S";
        Func<string, string> none = delegate (string c) { return null; };
        Func<string, string, Func<string, string>> at = delegate (string cell, string iid) { return delegate (string c) { return c == cell ? iid : null; }; };
        Ok(Lesson.Check(true, true, U(), get, none, at("r2s1", "S")) == null && Lesson.Check(true, true, U(), get, none, at("r2s0", "A")) == null,
            "Lesson751_CheckKnockbackGoesIn");
        Ok(Lesson.Check(true, true, U(), get, none, at("r2s1", "B")) == Lesson.OnlyKey && Lesson.Check(true, true, U(), get, none, at("r7s1", "A")) == Lesson.OnlyKey,
            "Lesson751_CheckEveryOtherGemRefusedInAFirstSupport");
        Ok(Lesson.Check(true, true, U(), get, at("r2s1", "B"), at("r2s1", "B")) == null && Lesson.Check(true, true, U(), get, none, at("r2s2", "B")) == null,
            "Lesson751_CheckUnchangedPlaceOrOtherSocketNotBlocked");
        Ok(Lesson.Check(true, true, U(Step.Col1), get, none, at("r2s1", "B")) == null && Lesson.Check(true, false, U(), get, none, at("r2s1", "B")) == null
            && Lesson.Check(false, true, U(), get, none, at("r2s1", "B")) == null, "Lesson751_CheckNoRuleAfterCol1OrWithoutKnockback");
        Ok(Lesson.Check(true, true, U(), get, none, at("ra0", "B")) == Lesson.OnlyKey, "Lesson751_CheckOldPlacesStillGuarded (ra0)");
        d.Remove(Lesson.SupportKey);
        Ok(Lesson.Check(true, true, U(), get, none, at("r2s1", "B")) == Lesson.OnlyKey, "Lesson751_CheckBeforeTheSupportIsCutNothingGoesIn");

        List<string> c1 = Lesson.Candidates(true), c0 = Lesson.Candidates(false);
        Ok(c0.Count == 2 && c1.Count == 2 + Rows.RowCount && c1.Contains("ra0") && c1.Contains("rb0") && c1.Contains("r0s1") && c1.Contains("r7s1") && !c1.Contains("r0s0"),
            "Lesson751_Candidates (" + c1.Count + ")");
        Lesson.Knockback = true;
        bool k1 = Lesson.IsLessonCell("r3s1") && Lesson.IsLessonCell("ra0") && !Lesson.IsLessonCell("r3s0") && !Lesson.IsLessonCell("r3s2");
        Lesson.Knockback = false;
        bool k0 = !Lesson.IsLessonCell("r3s1") && Lesson.IsLessonCell("ra0");
        Ok(k1 && k0, "Lesson751_IsLessonCellFirstSupportsOnlyWithKnockback");

        // CellOfIid an einem echten BoardState
        object st = OpenAll(Pov.FreshBoard());
        object strike = Inst("activate-hit");
        Pov.CellsOf(st)["r4s0"] = strike;
        Ok(Lesson.CellOfIid(st, Pov.IidOf(strike)) == "r4s0" && Lesson.CellOfIid(st, "nope") == null && Lesson.CellOfIid(null, Pov.IidOf(strike)) == null
            && Lesson.CellOfIid(st, null) == null, "Lesson751_CellOfIidOnARealBoard");

        // ---- PoVs Room() auf unseren Zellen, je Phase (leeres Board vor Eikthyr; der Skill liegt, wo die Phase es sagt) ----
        d.Clear(); where.Clear();
        d[Lesson.GivenKey] = "1";
        List<string> room = RoomCells(OpenSet(U(), open(U())));
        Ok(room.Count > 0 && room.All(id => id.EndsWith("s0", StringComparison.Ordinal) || id.EndsWith("s1", StringComparison.Ordinal)),
            "Lesson751_RoomBeforeTheSkillIsCut (PoV zeigt die Lektion, LessonCut gibt Mighty Blow; Room auf " + room.Count + " Zellen)");
        Ok(RoomCells(OpenSet(U(), null)).Count == 0, "Lesson751_WithoutTheExceptionNoRoom (wie 2.1.3 belegt)");

        // ---- Laden: Lektions-Gems in r2s0/r2s1 bleiben, ein fremder Gem auf einem gesperrten ersten Support-Sockel geht ----
        Lesson.Supported = true; Lesson.Knockback = true;
        object sk = Inst("spell-area"), kb = Inst("wide");
        var data = new Dictionary<string, string>();
        data[Lesson.GivenKey] = "1"; data[Lesson.SkillKey] = Pov.IidOf(sk); data[Lesson.SupportKey] = Pov.IidOf(kb);
        object lb = Pov.FreshBoard();
        Pov.CellsOf(lb)["r2s0"] = sk; Pov.CellsOf(lb)["r2s1"] = kb; Pov.CellsOf(lb)["r4s1"] = Inst("wide");
        Migration.AfterLoad(data, lb);
        int ch;
        List<string> pend = Migration.ParsePending(data.ContainsKey(Migration.PendingKey) ? data[Migration.PendingKey] : null, out ch);
        Ok(Pov.CellsOf(lb).Contains("r2s0") && Pov.CellsOf(lb).Contains("r2s1") && Pov.IsOpen(lb, "r2s1") && !Pov.CellsOf(lb).Contains("r4s1") && !Pov.IsOpen(lb, "r4s1")
            && pend.Count == 1, "Lesson751_LoadKeepsSkillAndKnockbackEvictsOthers (" + pend.Count + " ausstehend)");

        // ---- PoV-Tatsachen 7.5.1 (Cecil) ----
        var mod = Mono.Cecil.ModuleDefinition.ReadModule(argPov, new Mono.Cecil.ReaderParameters { ReadingMode = Mono.Cecil.ReadingMode.Deferred });
        Mono.Cecil.TypeDefinition starter = mod.GetType("PassiveTree.Gems.GemStarter");
        Func<string, string> konst = n =>
        {
            Mono.Cecil.FieldDefinition f = starter == null ? null : starter.Fields.FirstOrDefault(x => x.Name == n);
            return f == null || !f.HasConstant ? null : Convert.ToString(f.Constant);
        };
        Lesson.Bind();
        if (V751)
        {
            Ok(konst("SupportId") == "knockback" && konst("SkillId") == "tech-heavy-strike", "Lesson751_PovStarterIds (SupportId " + konst("SupportId") + ", SkillId " + konst("SkillId") + ")");
            Ok(konst("LessonKey") == Lesson.GivenKey && konst("SkillKey") == Lesson.SkillKey && konst("SupportKey") == Lesson.SupportKey && konst("DoneKey") == Lesson.DoneKey,
                "Lesson751_PovKeysAsKnown (" + konst("LessonKey") + ", " + konst("SkillKey") + ", " + konst("SupportKey") + ", " + konst("DoneKey") + ")");
            Ok(Lesson.Knockback && Lesson.Supported, "Lesson751_KnockbackDetected (Lesson.Knockback nach Bind)");
            Mono.Cecil.MethodDefinition run = Find(mod, "PassiveTree.Gems.GemStarter", "Run"), holds = Find(mod, "PassiveTree.Gems.GemStarter", "HoldsSuitable");
            Ok(Calls(run, "PassiveTree.Gems.GemStarter", "Room") && Calls(run, "PassiveTree.Gems.GemStarter", "Hide") && Calls(holds, "PassiveTree.Gems.GemStarter", "Room")
                && HasStr(holds, Lesson.SkillKey), "Lesson751_PovNeedsRoomUntilTheSkillIsCut (Run: ohne Skill Room oder Hide; HoldsSuitable: Room)");
            Ok(TypeHasStr(starter, "renewal-aura") && TypeHasStr(starter, "support-aura-life") && TypeHasStr(starter, "knockback"),
                "Lesson751_PovPairsStillKnowTheOldLesson (renewal-aura -> support-aura-life, tech-heavy-strike -> knockback)");
        }
        else
            Ok(!Lesson.Knockback, "Lesson_KnockbackOnlyOn751 (PoV " + (PovVer ?? "?") + ": SupportId " + (konst("SupportId") ?? "fehlt") + ")");
    }
}
