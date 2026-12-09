// Gem Rows 2.2.0 fuer PoV 7.5.1 (Paket 3.0.0, Entscheidungen des Nutzers 09.12.2026, Ledger .sdd2\progress.md "## 2.2.0"):
// 1. Klickwege (RowPanel.ClickRoute, "Rechtsklick wie PoV"): ganze Tabelle gegen eine unabhaengige Beschreibung.
// 2. Skill-Buttons (Buttons.cs): CarryAllowed, MainCells, MainTranspiler (kuenstlich und an PoVs Put/Click), PoVs Weg (Cecil),
//    Install offline ohne Wurf, WaitLine.
// 3. Off aufraeumen (Pov.OffOf/ClearSwitches, Repair, Zuruecklegen, Umzug) an echten BoardStates von PoV; Serialize/Parse behaelt Off.
// 4. Anordnung mit ButtonCount = 3 ("Eigener Platz"): keine Ueberlappung, Buttons im Board, R wie ohne Buttons bei der Einstellung
//    des Nutzers, Reihen nur kleiner, wenn die Zelle unter 16 fiele. RowLayout.ButtonCount ist statisch und wird zurueckgesetzt.
// 5. Erste Gem-Lektion mit Knockback (Lesson.cs, "Sonderregel").
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void TaskV220()
    {
        System.Console.WriteLine("Gem Rows 2.2.0 (PoV 7.5.1): Klickwege, Skill-Buttons, Off, Anordnung mit Buttons");
        var mod = Mono.Cecil.ModuleDefinition.ReadModule(argPov, new Mono.Cecil.ReaderParameters { ReadingMode = Mono.Cecil.ReadingMode.Deferred });
        ClickRoutes(mod);
        ButtonsChecks(mod);
        OffChecks(mod);
        ButtonLayout();
    }

    // ---- 1. Klickwege ----
    /// <summary>Unabhaengige Beschreibung der Entscheidung F1 (Ledger 2.2.0): was ein Klick auf einen belegten Platz tut.</summary>
    static int RouteSpec(bool right, bool left, bool ctrl, bool free, bool switches, string kind)
    {
        if (!free) return RowPanel.RoutePov;                            // Gem in der Hand, Freischalten, leerer Platz: PoV wie immer
        if (!switches) return right ? RowPanel.RouteStash : RowPanel.RoutePov;   // vor 7.5.1 wie 2.1.3
        if (right) return kind == null ? RowPanel.RouteStash : RowPanel.RouteSwitch;   // schaltbar: PoV schaltet, sonst Gem-Inventar
        if (left && ctrl) return RowPanel.RouteStash;                   // Strg+Linksklick: Gem-Inventar statt Tasche
        return RowPanel.RoutePov;                                       // Linksklick: auf den Zeiger (PoV)
    }

    static void ClickRoutes(Mono.Cecil.ModuleDefinition mod)
    {
        Ok(RowPanel.RoutePov == 0 && RowPanel.RouteSwitch == 1 && RowPanel.RouteStash == 2, "Click220_RouteValues");
        int n = 0, wrong = 0;
        var bad = new List<string>();
        var counts = new int[3];
        string[] kinds = { null, "aura", "meta", "effect" };
        foreach (bool right in new[] { false, true })
            foreach (bool left in new[] { false, true })
                foreach (bool ctrl in new[] { false, true })
                    foreach (bool free in new[] { false, true })
                        foreach (bool sw in new[] { false, true })
                            foreach (string kind in kinds)
                            {
                                if (right && left) continue;   // eine Maustaste je Klick
                                int got = RowPanel.ClickRoute(right, left, ctrl, free, sw, kind), want = RouteSpec(right, left, ctrl, free, sw, kind);
                                n++;
                                counts[got]++;
                                if (got != want) { wrong++; if (bad.Count < 6) bad.Add((right ? "R" : left ? "L" : "-") + (ctrl ? "+Strg" : "") + (free ? " frei" : " belegt") + (sw ? " 7.5.1 " : " alt ") + (kind ?? "-") + ": " + got + " statt " + want); }
                            }
        Ok(wrong == 0, "Click220_RouteTableMatchesDecision (" + n + " Faelle: PoV " + counts[0] + ", Schalten " + counts[1] + ", Gem-Inventar " + counts[2] + (bad.Count == 0 ? "" : "; " + string.Join("; ", bad.ToArray())) + ")");
        // die Faelle, die der Spieler sieht, einzeln
        Ok(RowPanel.ClickRoute(true, false, false, true, true, "aura") == RowPanel.RouteSwitch && RowPanel.ClickRoute(true, false, false, true, true, "meta") == RowPanel.RouteSwitch
            && RowPanel.ClickRoute(true, false, false, true, true, "effect") == RowPanel.RouteSwitch, "Click220_RightClickSwitchesAuraMetaEffectLikePov");
        Ok(RowPanel.ClickRoute(true, false, false, true, true, null) == RowPanel.RouteStash, "Click220_RightClickOnAnyOtherGemGoesToGemInventory");
        Ok(RowPanel.ClickRoute(false, true, true, true, true, "aura") == RowPanel.RouteStash && RowPanel.ClickRoute(false, true, true, true, true, null) == RowPanel.RouteStash,
            "Click220_CtrlLeftClickIntoGemInventoryNotBag");
        Ok(RowPanel.ClickRoute(false, true, false, true, true, "aura") == RowPanel.RoutePov && RowPanel.ClickRoute(false, true, false, true, true, null) == RowPanel.RoutePov,
            "Click220_LeftClickToPov (auf den Zeiger)");
        Ok(RowPanel.ClickRoute(true, false, false, false, true, "aura") == RowPanel.RoutePov && RowPanel.ClickRoute(false, true, true, false, true, null) == RowPanel.RoutePov,
            "Click220_BusyAlwaysPov (Gem in der Hand, Freischalten, leerer Platz)");
        Ok(RowPanel.ClickRoute(true, false, false, true, false, "aura") == RowPanel.RouteStash && RowPanel.ClickRoute(false, true, true, true, false, null) == RowPanel.RoutePov,
            "Click220_OlderPovLike213 (ohne Schalter: Rechtsklick ins Gem-Inventar, Strg+Links an PoV)");

        // PoV 7.5.1, worauf sich ClickRoute stuetzt (Cecil): Click -> Switch beim Rechtsklick, GemHand.Lift beim Linksklick, Remove bei Strg;
        // SwitchKind(string) -> string; Strg ueber GemBoardPanel.Ctrl
        Mono.Cecil.MethodDefinition click = Find(mod, "PassiveTree.Gems.GemBoardPanel", "Click");
        Mono.Cecil.MethodDefinition switchKind = Find(mod, "PassiveTree.Gems.GemPlayer", "SwitchKind");
        Mono.Cecil.MethodDefinition ctrlGet = Find(mod, "PassiveTree.Gems.GemBoardPanel", "get_Ctrl");
        if (V751)
        {
            Ok(Calls(click, "PassiveTree.Gems.GemPlayer", "Switch") && Calls(click, "PassiveTree.Gems.GemHand", "Lift") && Calls(click, "PassiveTree.Gems.GemPlayer", "Remove")
                && Calls(click, "PassiveTree.Gems.GemBoardPanel", "get_Ctrl"), "Click751_PovClickSwitchLiftRemoveCtrl (Rechtsklick Switch, Linksklick Lift, Strg Remove)");
            Ok(switchKind != null && switchKind.IsStatic && switchKind.ReturnType.FullName == "System.String" && switchKind.Parameters.Count == 1
                && switchKind.Parameters[0].ParameterType.FullName == "System.String" && HasStr(switchKind, "aura") && HasStr(switchKind, "meta") && HasStr(switchKind, "effect"),
                "Click751_PovSwitchKindKinds (string SwitchKind(string): aura, meta, effect)");
            Ok(ctrlGet != null && ctrlGet.IsStatic && ctrlGet.ReturnType.FullName == "System.Boolean","Click751_PovCtrlProperty (GemBoardPanel.Ctrl)");
        }
        else
            Ok(switchKind == null, "Click_PovOlderThan751HasNoSwitch (" + (switchKind == null ? "kein GemPlayer.SwitchKind" : "UNERWARTET da") + ")");
        Ok(Pov.HasSwitch == (switchKind != null) && Pov.HasSwitch == V751, "Click220_PovHasSwitchOnlyOn751 (" + Pov.HasSwitch + ")");
    }

    // ---- 2. Skill-Buttons ----
    static void ButtonsChecks(Mono.Cecil.ModuleDefinition mod)
    {
        Ok(!Buttons.CarryAllowed(RowPanel.StashId(0)) && !Buttons.CarryAllowed(RowPanel.StashId(47)) && Buttons.CarryAllowed("r0s0") && Buttons.CarryAllowed("ra1")
            && Buttons.CarryAllowed("home:x") && Buttons.CarryAllowed(null), "Buttons220_StashGemsNeverOntoAButton (CarryAllowed)");
        Array mc = Buttons.MainCells();
        var ids = new List<string>();
        foreach (object c in mc) ids.Add(Pov.CellId(c));
        bool same = true;
        for (int r = 0; r < Rows.RowCount && r < mc.Length; r++) same &= ReferenceEquals(mc.GetValue(r), Rows.RowCell(r, 0));
        Ok(mc.GetType() == Pov.CellArrayType && ids.Count == Rows.RowCount && ids.SequenceEqual(Enumerable.Range(0, Rows.RowCount).Select(r => Rows.Id(r, 0))) && same
            && ReferenceEquals(Buttons.MainCells(), mc), "Buttons220_MainCellsAreMainSockets (" + string.Join(" ", ids.ToArray()) + ")");
        bool wasLegacy = Rows.LegacyMode;
        Array legacy;
        try { Rows.LegacyMode = true; legacy = Buttons.MainCells(); }
        finally { Rows.LegacyMode = wasLegacy; }
        Ok(ReferenceEquals(legacy, Pov.OriginalCells()) && ReferenceEquals(Buttons.MainCells(), mc), "Buttons220_MainCellsDuringMoveArePovsOriginal (LegacyMode)");

        // Transpiler: beide Formen (nach dem Reihen-Transpiler bzw. ohne ihn), sonst nichts anfassen
        FieldInfo fCells = AccessTools.Field(Pov.GemBoardType, "Cells");
        MethodInfo now = AccessTools.Method(typeof(Rows), "CellsNow"), mine = AccessTools.Method(typeof(Buttons), "MainCells");
        var lbl = new Label();
        var input1 = new List<CodeInstruction> { new CodeInstruction(OpCodes.Ldsfld, fCells), new CodeInstruction(OpCodes.Ldlen) };
        input1[0].labels.Add(lbl);
        int sites0 = Buttons.MainSites;
        var out1 = Buttons.MainTranspiler(input1).ToList();
        var out2 = Buttons.MainTranspiler(new List<CodeInstruction> { new CodeInstruction(OpCodes.Call, now), new CodeInstruction(OpCodes.Castclass, Pov.CellArrayType), new CodeInstruction(OpCodes.Ldc_I4_0) }).ToList();
        var out3 = Buttons.MainTranspiler(new List<CodeInstruction> { new CodeInstruction(OpCodes.Call, mine), new CodeInstruction(OpCodes.Ret) }).ToList();
        Ok(out1.Count == 3 && Equals(out1[0].operand, mine) && out1[0].labels.Contains(lbl) && out1[1].opcode == OpCodes.Castclass && out1[2].opcode == OpCodes.Ldlen
            && out2.Count == 3 && Equals(out2[0].operand, mine) && out2[1].opcode == OpCodes.Castclass && out3.Count == 2 && Equals(out3[0].operand, mine)
            && Buttons.MainSites - sites0 == 2, "Buttons220_MainTranspilerReplacesBothForms");
        Buttons.MainSites = sites0;

        Ok(Buttons.Present == V751, "Buttons220_PresentOnlyWithPovSkillButtons (" + Buttons.Present + ")");
        string wl = Buttons.WaitLine("Fan of Knives", new List<string> { "Attack", "Right mouse button" }, null);
        Ok(wl == "Fan of Knives is on Attack, Right mouse button: it works again once it is back in a row" && Buttons.WaitLine("x", null, null) == null
            && Buttons.WaitLine("x", new List<string>(), null) == null && Buttons.WaitLine(null, new List<string> { "Attack" }, null).StartsWith("This gem", StringComparison.Ordinal)
            && Buttons.WaitLine("x", new List<string> { "A" }, delegate (string k, string t) { return "{0} kaputt {7}"; }) == "x is on A: it works again once it is back in a row"
            && Buttons.WaitLine("x", new List<string> { "A" }, delegate (string k, string t) { return k == Buttons.WaitKey ? "{0} liegt auf {1}" : t; }) == "x liegt auf A",
            "Buttons220_WaitLine (" + wl + ")");
        Ok(Buttons.StashText.IndexOf("row", StringComparison.Ordinal) > 0 && Buttons.StashKey == "gemrows.refuse.button-stash", "Buttons220_RefusalText (" + Buttons.StashText + ")");

        if (V751)
        {
            // PoVs Weg (Cecil), auf den sich Buttons.cs stuetzt
            Mono.Cecil.MethodDefinition onDrop = Find(mod, "PassiveTree.Gems.SkillButtonsView/ButtonCell", "OnDrop"), canTake = Find(mod, "PassiveTree.Gems.SkillButtonsView", "get_CanTake"),
                carried = Find(mod, "PassiveTree.Gems.SkillButtonsView", "get_Carried"), put = Find(mod, "PassiveTree.Gems.SkillButtonsView", "Put");
            const string V = "PassiveTree.Gems.SkillButtonsView";
            Ok(Calls(onDrop, "PassiveTree.Gems.HexView", "get_Dragging") && Calls(onDrop, V, "get_CanTake") && Calls(onDrop, V, "Put") && Calls(onDrop, "PassiveTree.Gems.HexView", "EndDrag")
                && Calls(canTake, V, "get_Carried") && Calls(canTake, "PassiveTree.Gems.SkillButtons", "Bindable") && Calls(canTake, "PassiveTree.Gems.BoardState", "At")
                && Calls(carried, "PassiveTree.Gems.GemHand", "get_Lifted") && Calls(carried, "PassiveTree.Gems.HexView", "get_Dragging")
                && Calls(put, V, "get_Carried") && Calls(put, V, "Choose"),
                "Buttons751_PovPathAsAnalysed (OnDrop -> CanTake/Put/EndDrag, CanTake liest Carried+At, Carried = Lifted/Dragging, Put -> Choose)");
            // Gem-Inventar-Platz am Zeiger: PoVs CanTake fragt BoardState.At(gstash:..) - unser AtPrefix liefert den Gem, darum der Postfix
            int putCells = CountCells(put), clickCells = CountCells(Find(mod, "PassiveTree.Gems.GemBoardPanel", "Click"));
            Ok(putCells == 1 && clickCells == 1, "Buttons751_PovFreeCellSearchOncePerTarget (GemBoard.Cells in Put " + putCells + ", in Click " + clickCells + ")");
            Mono.Cecil.FieldDefinition count = mod.GetType("PassiveTree.Gems.SkillButtons").Fields.FirstOrDefault(f => f.Name == "Count");
            Ok(count != null && count.HasConstant && Convert.ToInt32(count.Constant) == 3, "Buttons751_PovHasThreeButtons (SkillButtons.Count " + (count == null ? "?" : Convert.ToString(count.Constant)) + ")");
            Mono.Cecil.FieldDefinition buttons = mod.GetType("PassiveTree.Gems.GemBoardPanel").Fields.FirstOrDefault(f => f.Name == "buttons");
            Ok(buttons != null && buttons.FieldType.FullName == "PassiveTree.Gems.SkillButtonsView/ButtonCell[]", "Buttons751_PovPanelButtonsField (GemBoardPanel.buttons)");

            // MainTranspiler an PoVs echten Methoden, nach dem Reihen-Transpiler (wie im Spiel: Buttons mit Priority.Last)
            foreach (string name in new[] { "SkillButtonsView::Put", "GemBoardPanel::Click" })
            {
                MethodBase target = name.StartsWith("Skill", StringComparison.Ordinal) ? (MethodBase)AccessTools.Method(Buttons.ViewType, "Put", new[] { typeof(int) }) : AccessTools.Method(Pov.PanelType, "Click");
                try
                {
                    List<CodeInstruction> orig = PatchProcessor.GetOriginalInstructions(target);
                    int before = Buttons.MainSites;
                    List<CodeInstruction> outp = Buttons.MainTranspiler(Rows.RowsTranspiler(orig.Select(ci => ci.Clone()).ToList()).ToList()).ToList();
                    int mainCalls = outp.Count(ci => ci.opcode == OpCodes.Call && Equals(ci.operand, mine));
                    int left = outp.Count(ci => (ci.opcode == OpCodes.Ldsfld && Equals(ci.operand, fCells)) || (ci.opcode == OpCodes.Call && Equals(ci.operand, now)));
                    Ok(Buttons.MainSites - before == 1 && mainCalls == 1 && left == 0,
                        "Buttons751_MainTranspilerOn" + name.Replace("::", "_") + " (ersetzt " + (Buttons.MainSites - before) + ", MainCells " + mainCalls + ", uebrig " + left + ")");
                    Buttons.MainSites = before;
                }
                catch (Exception e)
                {
                    Ok(OfflineOnly(e), "Buttons751_MainTranspilerOn" + name.Replace("::", "_") + " (offline nicht lesbar: " + e.GetBaseException().GetType().Name
                        + "; Cecil: genau eine Stelle GemBoard.Cells, siehe Buttons751_PovFreeCellSearchOncePerTarget)");
                }
            }
        }
        else
            Ok(mod.GetType("PassiveTree.Gems.SkillButtonsView") == null, "Buttons_PovOlderThan751HasNoSkillButtons");

        // Einbau: nie Abbruch; beim Spieler 5 Haken (CanTake, Put-Prefix, OnDrop, Put- und Click-Transpiler) angelegt oder offline
        // uebersprungen; auf dem Server nichts
        bool wasDedicated = PoVGemRowsPlugin.Dedicated;
        var hb = new Harmony("test.povgemrows.buttons");
        int skip0 = RowPatches.OfflineSkipped.Count, nInst = -1, sitesBefore = Buttons.MainSites;
        Exception ex = null;
        try { PoVGemRowsPlugin.Dedicated = false; nInst = Buttons.Install(hb); }
        catch (Exception e) { ex = e; }
        finally { PoVGemRowsPlugin.Dedicated = wasDedicated; }
        var skipped = RowPatches.OfflineSkipped.Skip(skip0).ToList();
        int sites = Buttons.MainSites - sitesBefore;
        Ok(ex == null && (V751 ? nInst + skipped.Count == 5 : nInst == 0 && skipped.Count == 0),
            "Buttons220_InstallNeverThrows (" + (ex == null ? nInst + " Patches, Haupt-Sockel-Stellen " + sites + (skipped.Count == 0 ? "" : ", offline uebersprungen: " + string.Join(", ", skipped.ToArray())) : ex.ToString()) + ")");
        // angelegte Transpiler: je 1 Stelle (Put, Click); offline uebersprungene zaehlen nicht
        int tr = 2 - skipped.Count(s => s.IndexOf("Haupt-Sockel", StringComparison.Ordinal) >= 0);
        Ok(!V751 || ex != null || sites == tr, "Buttons220_InstallReplacesOneSitePerTranspiler (" + sites + " Stellen bei " + tr + " angelegten Transpilern)");
        foreach (MethodBase m in new List<MethodBase>(hb.GetPatchedMethods()))
        { try { hb.Unpatch(m, HarmonyPatchType.All, hb.Id); } catch (Exception) { } }
        Buttons.MainSites = sitesBefore;
        Ok(Buttons.Install(hb) == 0, "Buttons220_ServerInstallsNothing");
    }

    static int CountCells(Mono.Cecil.MethodDefinition m)
    {
        if (m == null || !m.HasBody) return -1;
        int n = 0;
        foreach (Mono.Cecil.Cil.Instruction i in m.Body.Instructions)
        {
            var f = i.Operand as Mono.Cecil.FieldReference;
            if (f != null && f.Name == "Cells" && f.DeclaringType.FullName == "PassiveTree.Gems.GemBoard" && i.OpCode.Code == Mono.Cecil.Cil.Code.Ldsfld) n++;
        }
        return n;
    }

    // ---- 3. Off ----
    static void OffChecks(Mono.Cecil.ModuleDefinition mod)
    {
        Mono.Cecil.TypeDefinition bs = mod.GetType("PassiveTree.Gems.BoardState");
        Mono.Cecil.FieldDefinition off = bs == null ? null : bs.Fields.FirstOrDefault(f => f.Name == "Off");
        bool povOff = off != null && off.FieldType.FullName == "System.Collections.Generic.HashSet`1<System.String>";
        Ok(Pov.HasOff == povOff && povOff == V751, "Off220_PovHasOffOnlyOn751 (" + (povOff ? "BoardState.Off HashSet<string>" : "kein Off") + ")");
        if (!Pov.HasOff)
        {
            object b0 = Pov.FreshBoard();
            Pov.OnOf(b0).Add("r0s1"); Pov.InputOf(b0)["r0s1"] = "r0s0";
            Pov.ClearSwitches(b0, "r0s1");
            Ok(Pov.OffOf(b0) == null && !Pov.OnOf(b0).Contains("r0s1") && !Pov.InputOf(b0).Contains("r0s1"), "Off220_ClearSwitchesWithoutOff (PoV vor 7.5.1: Input/On, kein Wurf)");
            return;
        }
        // ClearSwitches an einem echten 7.5.1-BoardState: Input, On und Off des Platzes, sonst nichts
        object st = OpenAll(Pov.FreshBoard());
        Pov.OffOf(st).Add("r0s1"); Pov.OffOf(st).Add("r1s1");
        Pov.OnOf(st).Add("r0s1"); Pov.OnOf(st).Add("ra0");
        Pov.InputOf(st)["r0s1"] = "r0s0"; Pov.InputOf(st)["r1s1"] = "r1s0";
        Pov.ClearSwitches(st, "r0s1");
        Ok(!Pov.OffOf(st).Contains("r0s1") && !Pov.OnOf(st).Contains("r0s1") && !Pov.InputOf(st).Contains("r0s1")
            && Pov.OffOf(st).Contains("r1s1") && Pov.OnOf(st).Contains("ra0") && Pov.InputOf(st).Contains("r1s1"),
            "Off220_ClearSwitchesRemovesInputOnOffOfThatCellOnly");
        Pov.ClearSwitches(null, "r0s1"); Pov.ClearSwitches(st, null);
        Ok(Pov.OffOf(st).Contains("r1s1"), "Off220_ClearSwitchesNullSafe");

        // Serialize/Parse und Copy behalten Off (Gem Rows schreibt das Board nur ueber PoVs Serialize/Copy)
        object g = Inst("activate-hit");
        Pov.CellsOf(st)["r2s1"] = g; Pov.OffOf(st).Add("r2s1");
        string raw = Pov.SerializeBoard(st);
        object back = Pov.ParseBoard(raw), copy = Pov.Copy(st);
        Ok(Pov.OffOf(back) != null && Pov.OffOf(back).Contains("r2s1") && Pov.OffOf(back).Contains("r1s1") && Pov.OffOf(copy).Contains("r2s1")
            && Pov.OffOf(back).Count == Pov.OffOf(st).Count, "Off220_SerializeParseAndCopyKeepOff (" + string.Join(",", Pov.OffOf(back).OrderBy(x => x).ToArray()) + ")");

        // Reparatur (Migration.Repair -> Unlink): ein Gem auf gesperrtem Platz geht, sein Off mit; Off anderer Plaetze bleibt
        object rb = Pov.FreshBoard();
        Pov.CellsOf(rb)["r0s1"] = Inst("wide");
        Pov.OffOf(rb).Add("r0s1"); Pov.OffOf(rb).Add("r3s2");
        List<string> ev = Migration.Repair(rb);
        Ok(ev.Count == 1 && !Pov.CellsOf(rb).Contains("r0s1") && !Pov.OffOf(rb).Contains("r0s1") && Pov.OffOf(rb).Contains("r3s2"), "Off220_RepairClearsOffOfEvictedPlace");

        // Zuruecklegen 2.0 (ResetV2): alle Schalter weg
        object zb = OpenAll(Pov.FreshBoard());
        Pov.CellsOf(zb)["r0s0"] = Inst("spell-area");
        Pov.OffOf(zb).Add("r0s1"); Pov.OnOf(zb).Add("ra0");
        Migration.ResetResult rr = Migration.ResetV2(Pov.SerializeBoard(zb));
        object zn = Pov.ParseBoard(rr.NewBoard);
        Ok(rr.Gems.Count == 1 && Pov.OffOf(zn).Count == 0 && Pov.OnOf(zn).Count == 0, "Off220_ResetV2ClearsOff (" + rr.Gems.Count + " Gem, Off " + Pov.OffOf(zn).Count + ")");

        // Umzug 1.x (FromLegacy, PoVs Hex-Zellen): Off geht mit
        bool wasLegacy = Rows.LegacyMode;
        string legacyRaw = null, hex = null;
        object ln = null;
        try
        {
            Rows.LegacyMode = true; Pov.ResetCellCache();
            object lb = Pov.FreshBoard();
            hex = Pov.CellId(Pov.OriginalCells().GetValue(0));
            Pov.OffOf(lb).Add(hex);
            legacyRaw = Pov.SerializeBoard(lb);
        }
        finally { Rows.LegacyMode = wasLegacy; Pov.ResetCellCache(); }
        bool keptBefore = false;
        try
        {
            Rows.LegacyMode = true; Pov.ResetCellCache();
            keptBefore = Pov.OffOf(Pov.ParseBoard(legacyRaw)).Contains(hex);
        }
        finally { Rows.LegacyMode = wasLegacy; Pov.ResetCellCache(); }
        Migration.LegacyResult lr = Migration.FromLegacy(legacyRaw);
        try
        {
            Rows.LegacyMode = true; Pov.ResetCellCache();
            ln = Pov.ParseBoard(lr.NewBoard);
        }
        finally { Rows.LegacyMode = wasLegacy; Pov.ResetCellCache(); }
        Ok(keptBefore && ln != null && Pov.OffOf(ln).Count == 0, "Off220_FromLegacyClearsOff (Hex-Zelle " + hex + ": vorher " + keptBefore + ", danach " + (ln == null ? "?" : Pov.OffOf(ln).Count.ToString()) + ")");
        // GemStash.FromRow/ToRow raeumen Off ueber ClearSwitches bzw. OffOf(next).Remove: beide brauchen den Spieler (Player, Inventar,
        // Kampf-Sperre) und laufen offline nicht; geprueft sind hier ClearSwitches und die Wege ueber Migration.
        System.Console.WriteLine("    (offline nicht pruefbar: GemStash.FromRow/ToRow mit Off - brauchen Player.m_localPlayer; Sammellauf)");
    }

    // ---- 4. Anordnung mit Skill-Buttons ----
    struct Box { public float X, Y, W, H; public string Name; public Box(string n, float x, float y, float w, float h) { Name = n; X = x; Y = y; W = w; H = h; } }

    static bool Overlap(Box a, Box b) { const float e = 0.01f; return a.X + e < b.X + b.W && b.X + e < a.X + a.W && a.Y + e < b.Y + b.H && b.Y + e < a.Y + a.H; }

    /// <summary>Alle Ueberlappungen der Buttons (mit Beschriftung) mit Ueberschrift, Leiste, Reihen, Aura-Bereich, Gem-Inventar und
    /// untereinander sowie Buttons ausserhalb der Board-Breite; leer = in Ordnung.</summary>
    static List<string> ButtonClashes(RowBox b, int stash)
    {
        var res = new List<string>();
        int rows = (Math.Max(GemStash.Size, stash) + RowLayout.StashCols - 1) / RowLayout.StashCols;
        float ax, ay, aw, ah;
        RowLayout.AuraFrame(b, out ax, out ay, out aw, out ah);
        var others = new List<Box>
        {
            new Box("Ueberschrift", 0f, b.StashY - RowLayout.StashHeadH, b.StashHeadW, RowLayout.CaptionH),
            new Box("verliehene Gems", 0f, 0f, b.Width, b.BarTop),
            new Box("Leiste", 0f, b.BarTop, b.Width, b.BarH),
            new Box("Reihen", 0f, b.RowsTop, b.Width, b.RowsH - b.RowsTop),
            new Box("Aura-Ueberschrift", 0f, b.AuraTop, b.Width, RowLayout.StashHeadH),
            new Box("Aura-Bereich", ax, ay, aw, ah),
            new Box("Gem-Inventar", b.StashX, b.StashY, RowLayout.StashCols * b.Cell, rows * b.Cell),
        };
        var mine = new List<Box>();
        for (int i = 0; i < b.Buttons; i++)
        {
            float x, y;
            RowLayout.ButtonAt(b, i, out x, out y);
            float capW = b.ButtonPitch - 4f;   // wie RowPanel.PlaceButtons; PoV: Beschriftung mittig unter dem Button, 2 tiefer, 16 hoch
            mine.Add(new Box("Button" + i, x, y, b.ButtonSide, b.ButtonSide));
            mine.Add(new Box("Beschriftung" + i, x + b.ButtonSide / 2f - capW / 2f, y + b.ButtonSide + 2f, capW, RowLayout.ButtonCapH));
        }
        foreach (Box m in mine)
        {
            foreach (Box o in others) if (Overlap(m, o)) res.Add(m.Name + "/" + o.Name);
            if (m.X < -0.01f || m.X + m.W > b.Width + 0.01f) res.Add(m.Name + " ausserhalb der Breite");
        }
        for (int i = 0; i < mine.Count; i++)
            for (int j = i + 1; j < mine.Count; j++)
                if (mine[i].Name.Substring(mine[i].Name.Length - 1) != mine[j].Name.Substring(mine[j].Name.Length - 1) && Overlap(mine[i], mine[j])) res.Add(mine[i].Name + "/" + mine[j].Name);
        return res;
    }

    static void ButtonLayout()
    {
        int was = RowLayout.ButtonCount;
        try { ButtonLayoutBody(); }
        finally { RowLayout.ButtonCount = was; }
        Ok(RowLayout.ButtonCount == was, "Layout220_ButtonCountResetAfterTest (" + RowLayout.ButtonCount + ")");
    }

    static void ButtonLayoutBody()
    {
        const float FrameU = 250f, PitchU = 59.5f, RoomU = 1187.32f;   // Einstellung des Nutzers unter der Bridge (Config GemWindowMeasured v2;1200;1187.32;250;59.5)
        Func<int, int, RowBox> user = (buttons, homes) => { RowLayout.ButtonCount = buttons; return RowLayout.ComputeBridge(584f, 668f, RoomU, FrameU, PitchU, 36f, homes, GemStash.Size); };
        RowBox u0 = user(0, 2), u3 = user(3, 2);
        RowLayout.ButtonCount = 0;
        float w0, h0, w3, h3;
        RowLayout.BridgeDialog(u0, 2, FrameU, out w0, out h0);
        RowLayout.BridgeDialog(u3, 2, FrameU, out w3, out h3);
        Ok(u0.Buttons == 0 && u3.Buttons == 3 && Math.Abs(u0.R - u3.R) < 0.001f && u3.Cell < u0.Cell - 0.01f && u3.Cell >= RowLayout.CellFloor - 0.01f,
            "Layout220_UserSetupRowsFullSizeCellsSmaller (Platz 1187,32, Rahmen 250: R " + u0.R.ToString("0.00") + " -> " + u3.R.ToString("0.00")
            + ", Zelle " + u0.Cell.ToString("0.00") + " -> " + u3.Cell.ToString("0.00") + ")");
        Ok(Math.Abs(w3 - w0) < 0.5f && h3 <= RoomU + 0.5f && Math.Abs(h3 - h0) < 1f, "Layout220_UserSetupDialogStaysTheSame (" + w3.ToString("0") + " x " + h3.ToString("0.0") + ", vorher " + h0.ToString("0.0") + ")");
        List<string> cu = ButtonClashes(u3, GemStash.Size);
        float bx, by;
        RowLayout.ButtonAt(u3, 2, out bx, out by);
        Ok(cu.Count == 0, "Layout220_UserSetupButtonsOverlapNothing (Seite " + u3.ButtonSide.ToString("0.0") + ", Abstand " + u3.ButtonPitch.ToString("0.0") + ", ab x " + u3.ButtonsLeft.ToString("0.0")
            + ", y " + u3.ButtonsTop.ToString("0.0") + ", Ueberschrift " + u3.StashHeadW.ToString("0") + " breit" + (cu.Count == 0 ? "" : "; " + string.Join(", ", cu.ToArray())) + ")");
        Ok(u3.StashHeadW >= RowLayout.StashHeadMinW - 0.01f && bx + u3.ButtonSide <= u3.Width + 0.01f && u3.ButtonsTop > u3.AuraTop + u3.AuraH, "Layout220_ButtonsRightOfHeadingBelowAuras");
        // ohne Buttons wie bisher (ButtonCount 0: Ueberschrift ueber die ganze Breite, keine Zeile)
        Ok(u0.StashHeadW == u0.Width && u0.ButtonsLeft == u0.Width && RowLayout.ButtonLineExtra(u0.R) == 0f, "Layout220_WithoutButtonsAsBefore");

        // Leinwaende (unter der Bridge Rahmen 250, Zelle 59,5; 1200 = Einstellung des Nutzers mit gemessenem Platz) und PoVs eigenes Fenster
        var bad = new List<string>();
        string sizes = "";
        foreach (float canvasH in new[] { 900f, 1080f, 1200f, 1440f })
            foreach (int homes in new[] { 0, 2 })
                foreach (int stash in new[] { GemStash.Size, GemStash.Size + GemStash.RowSize })
                    for (int bridge = 0; bridge < 2; bridge++)
                    {
                        float room = canvasH == 1200f ? RoomU : RowLayout.BridgeRoom(canvasH, RowLayout.BridgeTopFallback);
                        RowBox[] c = new RowBox[2];
                        for (int k = 0; k < 2; k++)
                        {
                            RowLayout.ButtonCount = k == 0 ? 0 : 3;
                            c[k] = bridge == 1 ? RowLayout.ComputeBridge(584f, 668f, room, FrameU, PitchU, 36f, homes, stash)
                                : RowLayout.Compute(584f, 668f, RowLayout.PitchFallback, 36f, RowLayout.MaxContentH(668f, (canvasH - 668f) / 2f, (canvasH - 668f) / 2f), homes, stash);
                        }
                        RowLayout.ButtonCount = 0;
                        RowBox a = c[0], b = c[1];
                        string at = " " + canvasH + "/" + homes + "/" + stash + "/" + (bridge == 1 ? "Bridge" : "PoV") + ":";
                        foreach (string s in ButtonClashes(b, stash)) bad.Add(at + s);
                        if (b.R > a.R + 0.001f || b.Cell > a.Cell + 0.001f) bad.Add(at + "groesser mit Buttons");
                        bool floor = b.Cell <= RowLayout.CellFloor + 0.01f || b.R <= RowLayout.MinR + 0.01f;   // 2.2.1: darunter die enge Rechnung (Zelle = TightCellK x R)
                        if (b.R < a.R - 0.001f && !floor) bad.Add(at + "Reihen kleiner ohne Not (R " + a.R.ToString("0.00") + " -> " + b.R.ToString("0.00") + ", Zelle " + b.Cell.ToString("0.00") + ")");
                        if (b.Cell < RowLayout.CellFloor - 0.01f ? (b.R < RowLayout.TightMinR - 0.01f || b.Cell > RowLayout.TightCellK * b.R + 0.01f) : b.R < RowLayout.MinR - 0.01f) bad.Add(at + "unter Mindestwert");
                        if (b.R < RowLayout.StashRK * b.Cell - 0.01f) bad.Add(at + "Sockel kleiner als Gem-Bild");
                        if (RowLayout.TotalTop(b, stash) + RowLayout.TotalLineH > b.Height + 0.01f) bad.Add(at + "Hoehe");
                        if (bridge == 1)
                        {
                            float w, h, wa, ha;
                            RowLayout.BridgeDialog(b, homes, FrameU, out w, out h);
                            RowLayout.BridgeDialog(a, homes, FrameU, out wa, out ha);
                            if (Math.Abs(w - 640f) > 0.5f || h > room + 0.5f) bad.Add(at + "Dialog " + w.ToString("0") + " x " + h.ToString("0") + " > " + room.ToString("0"));   // 2.2.1: immer im Platz
                            if (homes == 2 && stash == GemStash.Size)
                                sizes += " " + canvasH + ": R " + a.R.ToString("0.0") + "/" + b.R.ToString("0.0") + " Zelle " + a.Cell.ToString("0.0") + "/" + b.Cell.ToString("0.0") + " Dialog " + ha.ToString("0") + "/" + h.ToString("0") + " (Platz " + room.ToString("0") + ");";
                        }
                    }
        Ok(bad.Count == 0, "Layout220_ButtonsOverlapNothingOnEveryCanvas (4 Leinwaende x Ablage 0/2 x 48/56 Plaetze x Bridge/PoV" + (bad.Count == 0 ? "" : ";" + string.Join(";", bad.Take(8).ToArray())) + ")");
        System.Console.WriteLine("    Skill-Buttons (3) unter der Bridge (Rahmen 250, Zelle 59,5, Ablage 2, 48 Plaetze; ohne/mit Buttons, Board-Einheiten):" + sizes);
        System.Console.WriteLine("    Einstellung des Nutzers (Platz 1187,32): R " + u0.R.ToString("0.00") + " / " + u3.R.ToString("0.00") + ", Zelle " + u0.Cell.ToString("0.00") + " / " + u3.Cell.ToString("0.00"));

        // Reihen werden kleiner, wenn die Zelle sonst unter 16 fiele: enger Platz (Leinwand 900 unter der Bridge)
        RowLayout.ButtonCount = 0;
        RowBox s0 = RowLayout.ComputeBridge(584f, 668f, RowLayout.BridgeRoom(800f, RowLayout.BridgeTopFallback), FrameU, PitchU, 36f, 2, GemStash.Size);
        RowLayout.ButtonCount = 3;
        RowBox s3 = RowLayout.ComputeBridge(584f, 668f, RowLayout.BridgeRoom(800f, RowLayout.BridgeTopFallback), FrameU, PitchU, 36f, 2, GemStash.Size);
        RowLayout.ButtonCount = 0;
        // 2.2.1: Leinwand 800 passt auch eng nicht ganz (R am Boden TightMinR); Reihen werden nur kleiner, wo die Zelle am Boden ist (16 oder eng 2 x R)
        Ok(s3.R <= s0.R + 0.001f && (s3.R < s0.R - 0.001f ? s3.Cell <= RowLayout.CellFloor + 0.01f || s3.R <= RowLayout.TightMinR + 0.01f : true),
            "Layout220_TightCanvasRowsShrinkOnlyAtCellFloor (Leinwand 800: R " + s0.R.ToString("0.00") + " -> " + s3.R.ToString("0.00") + ", Zelle " + s0.Cell.ToString("0.00") + " -> " + s3.Cell.ToString("0.00") + ")");
        // Groesse der Buttons: Seite 2 R in [28, 40]; Abstand hoechstens wie PoV (Seite + 70)
        Ok(RowLayout.ButtonSideFor(5f) == 28f && RowLayout.ButtonSideFor(17f) == 34f && RowLayout.ButtonSideFor(25f) == 40f && u3.ButtonPitch <= u3.ButtonSide + 70f + 0.01f
            && u3.ButtonPitch >= u3.ButtonSide + 4f - 0.01f, "Layout220_ButtonSizeLikeASupportSocket (Seite " + u3.ButtonSide.ToString("0.0") + ", Abstand " + u3.ButtonPitch.ToString("0.0") + ")");
    }
}
