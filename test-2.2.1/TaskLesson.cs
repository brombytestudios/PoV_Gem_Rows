// 2.1.3 fuer Version 2.1.0 (PoV 7.3.0), Zusatzauftrag 07.12.2026:
// 1. PoVs erste Gem-Lektion (GemStarter) unter Gem Rows. Entscheidung des Nutzers: "Lektions-Gem frueh zulassen". Belegt wird am
//    IL der PoV-Fassung, warum die Lektion bisher verborgen blieb (Room: freie offene Zelle MIT freier offener Nachbarzelle; vor dem
//    ersten Spalten-Schritt hat keine offene Zelle einen offenen Nachbarn), und geprueft wird die Ausnahme (Lesson.cs): zwei Plaetze
//    im Aura-Bereich, nur fuer die beiden Lektions-Gems, nur unter PoV mit fester Lektion (7.3.0+).
// 2. PoVs neue Gem-Karte (7.3.0) ohne Kapazitaets-Zeile, 3. Diagnosezeile fuer den Rechtsklick auf einen Hotbar-Sockel (7.3.0),
// 4. Aura-Reserve: PoVs Regel je Fassung, 5. Carrion Feast wird unter 7.3.0 zur Aura Murder: sie verlaesst die Reihe beim Laden.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static bool HasStr(Mono.Cecil.MethodDefinition m, string s)
    {
        if (m == null || !m.HasBody) return false;
        foreach (var i in m.Body.Instructions) if (i.OpCode.Code == Mono.Cecil.Cil.Code.Ldstr && (string)i.Operand == s) return true;
        return false;
    }

    static bool TypeHasStr(Mono.Cecil.TypeDefinition t, string s)
    {
        if (t == null) return false;
        foreach (var m in t.Methods) if (HasStr(m, s)) return true;
        foreach (var n in t.NestedTypes) if (TypeHasStr(n, s)) return true;
        return false;
    }

    /// <summary>PoVs Room() auf unseren Zellen nachgerechnet (leeres Board): offene Zellen, die eine offene Nachbarzelle haben.</summary>
    static List<string> RoomCells(HashSet<string> open)
    {
        var res = new List<string>();
        foreach (object c in Rows.CellsNow())
        {
            string id = Pov.CellId(c);
            if (!open.Contains(id)) continue;
            foreach (object n in (System.Collections.IEnumerable)Rows.NeighboursOf(c))
                if (open.Contains(Pov.CellId(n))) { res.Add(id); break; }
        }
        return res;
    }

    static HashSet<string> OpenSet(UnlockState u, IEnumerable<string> extra)
    {
        var open = new HashSet<string>(Unlocks.OpenCells(u));
        for (int r = 0; r < Rows.OpenRows; r++) open.Add(Rows.Id(r, 0));   // ab Start offen (PoV traegt sie selbst ein)
        if (extra != null) foreach (string id in extra) open.Add(id);
        return open;
    }

    static void TaskLesson()
    {
        System.Console.WriteLine("Erste Gem-Lektion, Gem-Karte, Sockel-Rechtsklick, Reserve, Murder (2.1.3 fuer PoV 7.3.0)");
        var mod = Mono.Cecil.ModuleDefinition.ReadModule(argPov, new Mono.Cecil.ReaderParameters { ReadingMode = Mono.Cecil.ReadingMode.Deferred });
        const string St = "PassiveTree.Gems.GemStarter";
        Mono.Cecil.TypeDefinition starter = mod.GetType(St);
        bool hasStarter = starter != null && starter.Methods.Any(m => m.Name == "Room");
        bool fixedLesson = hasStarter && starter.Methods.Count(m => m.Name == "LessonCut") == 1;

        // ---- 1. reine Regeln der Ausnahme ----
        Ok(Lesson.SkillCell == "ra0" && Lesson.SupportCell == "rb0" && Lesson.IsLessonCell("ra0") && Lesson.IsLessonCell("rb0")
            && !Lesson.IsLessonCell("ra1") && !Lesson.IsLessonCell("rb1") && !Lesson.IsLessonCell("r0s0") && !Lesson.IsLessonCell(null), "Lesson_OnlyTwoPlaces (ra0, rb0)");
        // CellOpen(supported, col1, given, done, iid)
        Ok(Lesson.CellOpen(true, false, true, false, null) && Lesson.CellOpen(true, false, true, false, "x"), "Lesson_OpenWhileTheLessonRuns");
        Ok(!Lesson.CellOpen(true, false, false, false, null) && !Lesson.CellOpen(true, false, false, false, "x") && !Lesson.CellOpen(true, false, false, true, "x"),
            "Lesson_ClosedForACharacterWithoutTheLesson");
        Ok(Lesson.CellOpen(true, false, true, true, "x") && !Lesson.CellOpen(true, false, true, true, null) && !Lesson.CellOpen(true, false, true, true, ""),
            "Lesson_AfterTheLessonOnlyWhereItsGemExists");
        Ok(!Lesson.CellOpen(false, false, true, false, "x") && !Lesson.CellOpen(true, true, true, false, "x"), "Lesson_NoExceptionForOlderPovOrAfterTheFirstColumnStep");

        var d = new Dictionary<string, string>();
        Func<string, string> get = delegate (string k) { string v; return d.TryGetValue(k, out v) ? v : null; };
        Ok(Lesson.OpenCells(true, U(), get).Count == 0, "Lesson_NothingOpenBeforeTheFirstKill");
        d[Lesson.GivenKey] = "1";
        List<string> open = Lesson.OpenCells(true, U(), get);
        Ok(open.Count == 2 && open.Contains("ra0") && open.Contains("rb0"), "Lesson_BothPlacesOpenOnceTheBlanksAreGiven (" + string.Join(",", open.ToArray()) + ")");
        Ok(Lesson.OpenCells(false, U(), get).Count == 0 && Lesson.OpenCells(true, U(Step.Col1), get).Count == 0 && Lesson.OpenCells(true, null, get).Count == 0
            && Lesson.OpenCells(true, U(), null).Count == 0, "Lesson_NoExtraCellsForOlderPovAfterTheFirstStepOrWithoutData");
        Ok(Lesson.OpenCells(true, U(Step.Rows78), get).Count == 2, "Lesson_AnotherStepThanTheFirstColumnKeepsTheException");
        d[Lesson.SkillKey] = "iid-skill"; d[Lesson.DoneKey] = "1";
        open = Lesson.OpenCells(true, U(), get);
        Ok(open.Count == 1 && open[0] == "ra0", "Lesson_EndedBeforeTheSupportWasCut_OnlyTheSkillPlaceStays");
        d[Lesson.SupportKey] = "iid-support";
        Ok(Lesson.OpenCells(true, U(), get).Count == 2, "Lesson_DoneWithBothGems_BothPlacesStayForThem");
        d.Remove(Lesson.SkillKey); d.Remove(Lesson.SupportKey);
        Ok(Lesson.OpenCells(true, U(), get).Count == 0, "Lesson_EndedWithoutAnyGem_BothPlacesCloseAgain");

        // Inhalt: nur der Gem der Lektion, erkannt an PoVs Merker (Iid)
        Ok(Lesson.Allowed(null, null) && Lesson.Allowed(null, "A") && Lesson.Allowed("A", "A") && !Lesson.Allowed("A", null) && !Lesson.Allowed("A", "") && !Lesson.Allowed("B", "A"),
            "Lesson_AllowedOnlyTheLessonGem");
        d[Lesson.SkillKey] = "A"; d[Lesson.SupportKey] = "S"; d.Remove(Lesson.DoneKey);
        Func<string, string> none = delegate (string c) { return null; };
        Func<string, string, Func<string, string>> at = delegate (string cell, string iid) { return delegate (string c) { return c == cell ? iid : null; }; };
        Ok(Lesson.Check(true, U(), get, none, at("ra0", "A")) == null && Lesson.Check(true, U(), get, none, at("rb0", "S")) == null && Lesson.Check(true, U(), get, none, none) == null,
            "LessonCheck_TheLessonGemsGoIn");
        Ok(Lesson.Check(true, U(), get, none, at("ra0", "B")) == Lesson.OnlyKey && Lesson.Check(true, U(), get, none, at("rb0", "A")) == Lesson.OnlyKey
            && Lesson.Check(true, U(), get, none, at("ra0", "S")) == Lesson.OnlyKey, "LessonCheck_EveryOtherGemIsRefused");
        Ok(Lesson.Check(true, U(), get, at("ra0", "B"), at("ra0", "B")) == null, "LessonCheck_APlaceThatDoesNotChangeNeverBlocks");
        Ok(Lesson.Check(true, U(), get, at("ra0", "B"), at("ra0", "C")) == Lesson.OnlyKey && Lesson.Check(true, U(), get, at("ra0", "B"), at("ra0", "A")) == null,
            "LessonCheck_AChangedPlaceIsChecked");
        Ok(Lesson.Check(false, U(), get, none, at("ra0", "B")) == null && Lesson.Check(true, U(Step.Col1), get, none, at("ra0", "B")) == null
            && Lesson.Check(true, null, get, none, at("ra0", "B")) == null && Lesson.Check(true, U(), get, none, null) == null, "LessonCheck_NoRuleForOlderPovOrAfterTheFirstStep");
        d.Remove(Lesson.SkillKey);
        Ok(Lesson.Check(true, U(), get, none, at("ra0", "A")) == Lesson.OnlyKey, "LessonCheck_WithoutALessonGemNothingGoesIn");
        Ok(Lesson.OnlyText.IndexOf("first boss", StringComparison.OrdinalIgnoreCase) >= 0 && Lesson.OnlyText.IndexOf("first lesson", StringComparison.OrdinalIgnoreCase) >= 0,
            "Lesson_RefusalText (" + Lesson.OnlyText + ")");
        string sl = Lesson.SyncLine(new List<string> { "ra0", "rb0" }, true, false, "A", null), sl2 = Lesson.SyncLine(new List<string>(), true, true, null, null);
        Ok(sl.StartsWith(Lesson.Tag, StringComparison.Ordinal) && sl.Contains("ra0, rb0") && sl.Contains("laeuft") && sl.Contains("Skill-Gem A") && sl2.Contains("kein Platz") && sl2.Contains("beendet"),
            "Lesson_SyncLine (" + sl + " | " + sl2 + ")");

        // ---- 2. Warum die Lektion bisher verborgen blieb, und was die Ausnahme aendert (PoVs Room auf unseren Zellen) ----
        List<string> roomBefore = RoomCells(OpenSet(U(), null));
        Ok(roomBefore.Count == 0, "Lesson_NoRoomBeforeTheFirstColumnStep (offen sind nur die 6 Haupt-Sockel, keiner hat einen offenen Nachbarn: " + roomBefore.Count + ")");
        d.Clear(); d[Lesson.GivenKey] = "1";
        List<string> roomNow = RoomCells(OpenSet(U(), Lesson.OpenCells(true, U(), get)));
        Ok(roomNow.Count == 2 && roomNow.Contains("ra0") && roomNow.Contains("rb0"), "Lesson_TheExceptionGivesRoomExactlyAtTheTwoPlaces (" + string.Join(",", roomNow.ToArray()) + ")");
        Ok(RoomCells(OpenSet(U(Step.Col1), null)).Count >= 14, "Lesson_AfterTheFirstColumnStepThereIsRoomAnyway (" + RoomCells(OpenSet(U(Step.Col1), null)).Count + ")");
        // die Lektions-Gems dort sind regelkonform (Aura auf dem Aura-Platz, Support auf dem Support-Platz) und verbunden
        object lb = Pov.FreshBoard();
        Pov.CellsOf(lb)["ra0"] = Inst("rune-aura");
        Pov.CellsOf(lb)["rb0"] = Inst("wide");
        Ok(RowRules.Check(Pov.CellsOf(lb)) == null && AuraLinks.Linked(lb, 0, 0), "Lesson_AuraAndSupportInTheTwoPlacesFollowTheRulesAndLink");
        object lb2 = Pov.FreshBoard();
        Pov.CellsOf(lb2)["r0s0"] = Inst("rune-aura");
        Ok(RowRules.Check(Pov.CellsOf(lb2)) == RowRules.AuraMain, "Lesson_AnAuraStillDoesNotGoIntoAMainSocket");

        // Spiegel: die Ausnahme-Zellen in PoVs Unlocked
        object mb = Pov.FreshBoard();
        Unlocks.Mirror(mb, U(), new[] { "ra0", "rb0", "home:x", "zz" });
        Ok(Pov.IsOpen(mb, "ra0") && Pov.IsOpen(mb, "rb0") && !Pov.IsOpen(mb, "ra1") && !Pov.IsOpen(mb, "r0s1") && Pov.IsOpen(mb, "r0s0")
            && !Pov.UnlockedOf(mb).Contains("zz") && !Pov.UnlockedOf(mb).Contains("home:x"), "Mirror_ExtraCellsOpenOnlyOurOwn");
        Unlocks.Mirror(mb, U());
        Ok(!Pov.IsOpen(mb, "ra0") && !Pov.IsOpen(mb, "rb0") && Pov.IsOpen(mb, "r0s0"), "Mirror_WithoutExtraTheyCloseAgain");
        Unlocks.Mirror(mb, U(), null);
        Ok(!Pov.IsOpen(mb, "ra0"), "Mirror_NullExtraIsNoExtra");

        // Laden: mit der Ausnahme bleiben die Lektions-Gems liegen, ohne sie raeumt Repair gesperrte Plaetze wie bisher
        bool was = Lesson.Supported;
        try
        {
            int ch;
            Lesson.Supported = true;
            object aura = Inst("rune-aura"), sup = Inst("wide");
            var data = new Dictionary<string, string>();
            data[Lesson.GivenKey] = "1"; data[Lesson.DoneKey] = "1"; data[Lesson.SkillKey] = Pov.IidOf(aura); data[Lesson.SupportKey] = Pov.IidOf(sup);
            object st = Pov.FreshBoard();
            Pov.CellsOf(st)["ra0"] = aura; Pov.CellsOf(st)["rb0"] = sup;
            Migration.AfterLoad(data, st);
            Ok(Pov.CellsOf(st).Contains("ra0") && Pov.CellsOf(st).Contains("rb0") && Pov.IsOpen(st, "ra0") && Pov.IsOpen(st, "rb0") && !Pov.IsOpen(st, "ra1")
                && !data.ContainsKey(Migration.PendingKey), "Lesson_LoadKeepsTheLessonGemsInTheirPlaces");
            // ein fremder Gem auf dem Lektions-Platz ist kein Fall fuers Laden (Validate laesst ihn nie hinein); gesperrte andere Plaetze raeumt Repair weiter
            object st3 = Pov.FreshBoard();
            Pov.CellsOf(st3)["ra0"] = aura; Pov.CellsOf(st3)["ra1"] = Inst("rune-aura");
            var data3 = new Dictionary<string, string>(data);
            Migration.AfterLoad(data3, st3);
            Ok(Pov.CellsOf(st3).Contains("ra0") && !Pov.CellsOf(st3).Contains("ra1") && Migration.ParsePending(data3.ContainsKey(Migration.PendingKey) ? data3[Migration.PendingKey] : null, out ch).Count == 1,
                "Lesson_LoadStillClearsEveryOtherLockedPlace");
            Lesson.Supported = false;
            object aura2 = Inst("rune-aura"), sup2 = Inst("wide");
            var data2 = new Dictionary<string, string>();
            data2[Lesson.GivenKey] = "1"; data2[Lesson.SkillKey] = Pov.IidOf(aura2); data2[Lesson.SupportKey] = Pov.IidOf(sup2);
            object st2 = Pov.FreshBoard();
            Pov.CellsOf(st2)["ra0"] = aura2; Pov.CellsOf(st2)["rb0"] = sup2;
            Migration.AfterLoad(data2, st2);
            Ok(!Pov.CellsOf(st2).Contains("ra0") && !Pov.CellsOf(st2).Contains("rb0") && !Pov.IsOpen(st2, "ra0")
                && Migration.ParsePending(data2.ContainsKey(Migration.PendingKey) ? data2[Migration.PendingKey] : null, out ch).Count == 2, "Lesson_WithoutTheExceptionNothingChanges (aeltere PoV)");
        }
        finally { Lesson.Supported = was; }

        // der Lektions-Gem im Gem-Inventar gilt fuer PoVs Suche nicht als verloren
        object g = Inst("rune-aura");
        GemStash stash = GemStash.Parse(null);
        stash.Slots[3] = Pov.RawOf(g);
        string raw = stash.Serialize(), giid = Pov.IidOf(g);
        object hit = Lesson.InStash(raw, giid);
        Ok(hit != null && Pov.IidOf(hit) == giid && Pov.DefId(Pov.DefOf(hit)) == "rune-aura" && ReferenceEquals(Lesson.InStash(raw, giid), hit)
            && Lesson.InStash(raw, "nope") == null && Lesson.InStash(null, giid) == null && Lesson.InStash("", giid) == null && Lesson.InStash(raw, null) == null,
            "Lesson_FindsItsGemInTheGemInventory");
        Ok(Lesson.InStash(GemStash.Parse(null).Serialize(), giid) == null, "Lesson_GemInventoryWithoutTheGem");

        // ---- 3. PoV-Tatsachen zur Lektion (Cecil, je Fassung) ----
        Lesson.Bind();
        Ok(Lesson.Supported == fixedLesson, "Lesson_ExceptionOnlyUnderPovWithTheFixedLesson (" + (fixedLesson ? "LessonCut da" : hasStarter ? "Lektion mit freier Wahl" : "keine Lektion") + ")");
        if (hasStarter)
        {
            Ok(TypeHasStr(starter, Lesson.GivenKey) && TypeHasStr(starter, Lesson.DoneKey) && TypeHasStr(starter, Lesson.SkillKey) && TypeHasStr(starter, Lesson.SupportKey),
                "Lesson_PovKeysAsKnown");
            Mono.Cecil.MethodDefinition room = Find(mod, St, "Room"), run = Find(mod, St, "Run"), free = Find(mod, St, "Free"), stuck = Find(mod, St, "Stuck"),
                end = Find(mod, St, "End"), onCut = Find(mod, St, "OnCut"), give = Find(mod, St, "Give");
            Ok(run != null && Calls(run, St, "Room") && Calls(run, St, "Hide"), "Lesson_PovHidesTheLessonWhileThereIsNoRoom (Run: Room, Hide)");
            Mono.Cecil.MethodDefinition roomTest = null;
            foreach (Mono.Cecil.TypeDefinition nt in starter.NestedTypes)
                foreach (Mono.Cecil.MethodDefinition m in nt.Methods)
                    if (m.Name.StartsWith("<Room>", StringComparison.Ordinal)) roomTest = m;
            Ok(roomTest != null && Calls(roomTest, St, "Free") && Calls(roomTest, St, "FreeAround"), "Lesson_PovRoomNeedsAFreeCellWithAFreeNeighbour");
            Ok(free != null && Calls(free, "PassiveTree.Gems.BoardState", "IsOpen") && Calls(free, "PassiveTree.Gems.BoardState", "At") && Calls(free, "PassiveTree.Gems.GemBoard", "CellOf"),
                "Lesson_PovFreeMeansAnOpenEmptyBoardCell");
            Ok(HasStr(stuck, "the skill blank left the bag") && Calls(end, St, "Stuck") && Calls(end, St, "Finish"), "Lesson_PovEndsTheLessonWhenTheBlankIsCutWithoutIt");
            bool shown = false;
            if (onCut != null && onCut.HasBody)
                foreach (var i in onCut.Body.Instructions)
                {
                    var f = i.Operand as Mono.Cecil.FieldReference;
                    if (f != null && f.Name == "shown" && f.DeclaringType.FullName == St) shown = true;
                }
            Ok(shown && HasStr(onCut, Lesson.SkillKey) && HasStr(onCut, Lesson.SupportKey), "Lesson_PovRemembersItsGemsOnlyWhileTheLessonShows");
            Ok(HasStr(give, Lesson.GivenKey) && HasStr(give, "PT_GemUncutEffect") && HasStr(give, "PT_GemUncutSupport"), "Lesson_PovGivesTwoBlanksAndStartsTheLesson");
            Ok(Calls(Find(mod, "PassiveTree.Gems.GemPlayer", "Remove"), St, "Pinned"), "Lesson_PovRemoveAsksPinned");
            Ok(PairAfter(Find(mod, St, "get_PinnedWhy"), Lesson.PinnedKey) == Lesson.PinnedText, "Lesson_PovPinnedTextAsKnown");
            List<Mono.Cecil.MethodDefinition> finds = starter.Methods.Where(m => m.Name == "Find").ToList();
            Ok(finds.Count == 1 && finds[0].IsStatic && finds[0].Parameters.Count == 2 && finds[0].Parameters[1].ParameterType.FullName == "System.String"
                && finds[0].ReturnType.FullName == "PassiveTree.Gems.GemInstance", "Lesson_PovFindSignature (Player, String) -> GemInstance");
            // PoVs Find sieht nur Board und Tasche: ohne unseren Postfix endete die Lektion, sobald der Gem im Gem-Inventar liegt
            Ok(Calls(finds[0], St, "CellOf") && Calls(finds[0], "Inventory", "GetAllItems") && HasStr(stuck, "the skill gem left the bag and the board"),
                "Lesson_PovLooksForItsGemOnlyOnTheBoardAndInTheBag");
        }
        if (fixedLesson)
        {
            Mono.Cecil.MethodDefinition lc = Find(mod, St, "LessonCut");
            if (V751)
                // 2.2.0: PoV 7.5.1 gibt Mighty Blow (tech-heavy-strike) und danach den Support aus der Paar-Liste (Knockback); Warm
                // Hearth / Grove's Breath gibt es nur noch fuer schon laufende Lektionen (TaskLesson751)
                Ok(HasStr(lc, "tech-heavy-strike") && !HasStr(lc, "renewal-aura") && Calls(lc, St, "HoldsSuitable") && Calls(lc, St, "Find"),
                    "Lesson751_PovLessonCutGivesMightyBlowThenTheSupportOfItsPair (tech-heavy-strike, pairs)");
            else
                Ok(HasStr(lc, "renewal-aura") && HasStr(lc, "support-aura-life") && Calls(lc, St, "HoldsSuitable"), "Lesson_Pov73AlwaysGivesWarmHearthAndGrovesBreath (renewal-aura, support-aura-life)");
            Ok(Calls(Find(mod, St, "HoldsSuitable"), St, "Room"), "Lesson_Pov73FixesTheCutOnlyWhileThereIsRoom");
        }

        // Einbau: nie auf dem Server; beim Spieler angelegt oder als uebersprungen vermerkt
        bool wasDedicated = PoVGemRowsPlugin.Dedicated;
        int before = RowPatches.OfflineSkipped.Count, made = -1;
        Exception ex = null;
        try
        {
            PoVGemRowsPlugin.Dedicated = true;
            try { made = Lesson.Install(harmony); } catch (Exception e) { ex = e; }
            Ok(ex == null && made == 0 && RowPatches.OfflineSkipped.Count == before, "Lesson_InstallNeverOnDedicated");
            PoVGemRowsPlugin.Dedicated = false;
            made = -1; ex = null;
            try { made = Lesson.Install(harmony); } catch (Exception e) { ex = e; }
            int skipped = RowPatches.OfflineSkipped.Count - before, want = (fixedLesson ? 1 : 0) + (hasStarter ? 1 : 0);
            Ok(ex == null && made + skipped == want, "Lesson_InstallHooksRunAndFind (" + (ex == null ? made + " angelegt, " + skipped + " uebersprungen, erwartet " + want : ex.GetBaseException().Message) + ")");
        }
        finally { PoVGemRowsPlugin.Dedicated = wasDedicated; }

        // ---- 4. PoVs Gem-Karte (7.3.0+): keine Kapazitaets-Zeile ----
        Mono.Cecil.MethodDefinition card = Find(mod, "PassiveTree.Gems.GemText", "Card");
        bool hasCard = card != null && card.ReturnType.Resolve() != null && card.ReturnType.Resolve().Fields.Any(f => f.Name == "Capacity" && f.FieldType.FullName == "System.String");
        FieldInfo cap;
        MethodInfo cardTarget = RowHints.CardTarget(out cap);
        Ok((cardTarget != null) == hasCard && (cap != null) == hasCard, "Card_TargetOnlyWithPovsGemCard (" + (hasCard ? "Karte da" : "PoV ohne Gem-Karte") + ")");
        if (hasCard)
        {
            Ok(PairAfter(card, "gem.card.capacity") == "Capacity {0}" && PairAfter(card, "gem.card.capacity-link") == "Capacity {0} per link", "Card_PovWritesCapacityOnTheCard");
            bool read = false;
            foreach (Mono.Cecil.TypeDefinition t in AllTypes(mod))
            {
                if (!t.FullName.StartsWith("PassiveTree.UI.ItemTooltip", StringComparison.Ordinal)) continue;
                foreach (Mono.Cecil.MethodDefinition m in t.Methods)
                {
                    if (!m.HasBody) continue;
                    foreach (var i in m.Body.Instructions)
                    {
                        var f = i.Operand as Mono.Cecil.FieldReference;
                        if (f != null && f.Name == "Capacity" && f.DeclaringType.Name == "GemCard" && i.OpCode.Code == Mono.Cecil.Cil.Code.Ldfld) read = true;
                    }
                }
            }
            Ok(read, "Card_PovTooltipShowsTheCapacityField");
            object c = Activator.CreateInstance(cap.DeclaringType, true);
            cap.SetValue(c, "Capacity 4");
            Ok(RowHints.ClearCapacity(c, cap) && (string)cap.GetValue(c) == "" && !RowHints.ClearCapacity(c, cap) && !RowHints.ClearCapacity(null, cap) && !RowHints.ClearCapacity(c, null),
                "Card_CapacityLineEmptiedNotNull");
        }

        // ---- 5. Rechtsklick auf einen gebundenen Hotbar-Sockel (7.3.0: loest die Bindung) ----
        // 2.2.0: HotbarBind.cs (Diagnosezeile RightClickLine, Haken auf HotbarBindView.NoUse) ist entfallen; PoV 7.5.1 hat keine
        // Hotbar-Sockel. Statt RightClick_Line/RightClick_HookOnlyWherePovClearsTheBind: Nachweis, dass es das Ziel nicht mehr gibt.
        Mono.Cecil.TypeDefinition noUse = AllTypes(mod).FirstOrDefault(x => x.FullName == "PassiveTree.Gems.HotbarBindView/NoUse");
        Ok(noUse == null, "RightClick_PovSocketHookGone (" + (noUse == null ? "HotbarBindView.NoUse fehlt wie in 7.5.1" : "PoV " + (PovVer ?? "?") + " hat noch NoUse, 2.2.0 haengt sich dort nicht mehr an") + ")");

        // ---- 6. Aura-Reserve: PoVs Regel je Fassung; unser Aufschlag multipliziert, was PoV gerechnet hat ----
        Mono.Cecil.MethodDefinition reserve = Find(mod, "PassiveTree.Gems.GemBoard", "ReserveOf");
        // 7.3.0: ReserveOf = reserve-share x volles Eitr x (1 + SupportReserveInc(node)), der Aufschlag aus "gem.board.support-reserve-inc"
        // je Support; bis 7.2.1: + "gem.board.support-reserve" (fest) je Support
        Mono.Cecil.MethodDefinition incOf = Find(mod, "PassiveTree.Gems.GemBoard", "SupportReserveInc");
        bool inc = incOf != null && HasStr(incOf, "gem.board.support-reserve-inc") && Calls(reserve, "PassiveTree.Gems.GemBoard", "SupportReserveInc"),
             flat = HasStr(reserve, "gem.board.support-reserve");
        Ok(reserve != null && (inc || flat) && !(inc && flat), "Reserve_PovRuleKnown (" + (inc ? "Aufschlag in Prozent je Support (7.3.0)" : flat ? "fester Wert je Support" : "unbekannt") + ")");
        Ok(inc == fixedLesson, "Reserve_PercentRuleComesWithPov73");
        Ok(AuraCost.Factor(1, 0.1f) == 1f && Math.Abs(AuraCost.Factor(3, 0.1f) - 1.2f) < 1e-6f, "Reserve_OurSurchargeMultipliesPovsResult");

        // ---- 7. Carrion Feast wird unter 7.3.0 zur Aura Murder: eine Aura im Haupt-Sockel einer Reihe verlaesst sie beim Laden ----
        bool merged = false;
        foreach (Mono.Cecil.TypeDefinition t in AllTypes(mod))
            if (TypeHasStr(t, "spell-carrion-feast") && TypeHasStr(t, "aura-murder")) merged = true;
        Ok(merged == fixedLesson, "Murder_Pov73MergesCarrionFeastIntoTheAuraMurder (" + merged + ")");
        object bm = Pov.FreshBoard();
        object murder = Inst("rune-aura");
        Pov.CellsOf(bm)["r2s0"] = murder;   // wie Murder nach PoVs Zusammenlegen: eine Aura, wo vorher ein Zauber lag
        var dm = new Dictionary<string, string>();
        Migration.AfterLoad(dm, bm);
        int chm;
        List<string> pm = Migration.ParsePending(dm.ContainsKey(Migration.PendingKey) ? dm[Migration.PendingKey] : null, out chm);
        Ok(!Pov.CellsOf(bm).Contains("r2s0") && pm.Count == 1 && pm[0] == Pov.RawOf(murder) && dm.ContainsKey(Migration.PtgbKey), "Murder_AnAuraInARowLeavesItAtLoadAndIsHandedOn (nie Boden)");
    }
}
