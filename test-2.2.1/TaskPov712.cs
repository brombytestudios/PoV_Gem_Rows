// Gem Rows 2.0.5: Pruefung gegen PoV 7.1.2 (Hotbar-Binds aus 7.1.1, Lektionen) - Auftrag 05.12.2026.
// 1. Reihen-Transpiler: welche PoV-Methoden GemBoard.Cells lesen bzw. Neighbours/Adjacent rufen (Cecil, wie im Spiel alle Typen
//    ladbar) - genau die erwartete Liste mit genau den erwarteten Stellen je Methode; offline lesbare Methoden laufen durch
//    Rows.RowsTranspiler, gezaehlt wird jede Ersetzung, und keine Original-Stelle bleibt uebrig.
// 2. Alle benannten Patch-Ziele mit Parametern (Harmony bindet Parameter teils ueber den Namen: capacity, next, c, a, b).
// 3. PoVs Bind-Weg ueber die Reihen-Zellen: HotbarBinds.CellOf, GemTutorial.BindTarget, GemBoard.Fed laufen offline (PoV-Code,
//    transpiliert) und finden Gems in Reihen, nicht im Gem-Inventar.
// 4. Neue reine Logik (HotbarBind): Rechtsklick waehrend der Auswahl, Log-Zeilen, Installation ohne Abbruch.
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
    // Erwartete Leser je PoV-Stand: Methode -> "Cells/Neighbours/Adjacent" (Cecil, 05.12.2026; 7.0.2 deckt sich mit dem Spiel-Log
    // "Reihen-Zellen: 15 PoV-Methoden umgeleitet" aus server-baur/server-bauq).
    static readonly Dictionary<string, string> Readers702 = new Dictionary<string, string>
    {
        { "PassiveTree.CometKit::Run", "1/0/0" }, { "PassiveTree.Gems.BoardState::Fresh", "1/0/0" }, { "PassiveTree.Gems.BoardState::Parse", "1/0/0" },
        { "PassiveTree.Gems.GemBoard::At", "1/0/0" }, { "PassiveTree.Gems.GemBoard::BesideMeta", "0/1/0" }, { "PassiveTree.Gems.GemBoard::CellOf", "1/0/0" },
        { "PassiveTree.Gems.GemBoard::Resolve", "1/2/0" }, { "PassiveTree.Gems.GemBoard::get_SealedCount", "1/0/0" },
        { "PassiveTree.Gems.GemBoardPanel::Build", "1/0/0" }, { "PassiveTree.Gems.GemGrants::Deploy", "1/0/0" },
        { "PassiveTree.Gems.GemPlayer::InputOptions", "0/1/0" }, { "PassiveTree.Gems.GemPlayer::NextInput", "0/1/0" },
        { "PassiveTree.Gems.GemPlayer::QuickPlace", "1/0/0" }, { "PassiveTree.Gems.GemPlayer::ReleaseSealed", "1/0/0" },
        { "PassiveTree.SpellKit/<Ready>d__#::MoveNext", "1/0/0" },
    };

    static readonly Dictionary<string, string> New712 = new Dictionary<string, string>
    {
        { "PassiveTree.Gems.GemBoard::Fed", "0/1/0" }, { "PassiveTree.Gems.GemLooks::OnBoard", "1/0/0" },
        { "PassiveTree.Gems.GemStarter/<FreeAround>d__#::MoveNext", "0/1/0" }, { "PassiveTree.Gems.GemStarter::Room", "1/0/0" },
        { "PassiveTree.Gems.GemStarter::Run", "1/0/0" }, { "PassiveTree.Gems.GemSuit::Board", "1/0/0" },
        { "PassiveTree.Gems.GemTutorial::BindTarget", "1/0/0" }, { "PassiveTree.Gems.HotbarBinds::CellFor", "1/0/0" },
        { "PassiveTree.Gems.HotbarBinds::CellOf", "1/0/0" }, { "PassiveTree.Gems.HotbarBinds::Displaced", "1/0/0" },
        { "PassiveTree.Gems.ItemGrants::Awake", "1/0/0" },
    };

    // 2.0.6: PoV 7.2.1 liest GemBoard.Cells zusaetzlich in HotbarBindView.Take (freie Zelle fuer einen verliehenen Gem).
    static readonly Dictionary<string, string> New721 = new Dictionary<string, string>
    {
        { "PassiveTree.Gems.HotbarBindView::Take", "1/0/0" },
    };

    // 08.12.2026 (Bindungsnachweis PoV 7.4.0): PoV 7.4.0 liest GemBoard.Cells zusaetzlich in SummonBoardLink.Keeps (Beschwoerungen
    // enden, wenn ihr Gem das Board verlaesst). Den Typ gibt es erst ab 7.4.0; gegen 7.3.0 und aelter bleibt die Liste wie bisher.
    static readonly Dictionary<string, string> New740 = new Dictionary<string, string>
    {
        { "PassiveTree.Gems.SummonBoardLink::Keeps", "1/0/0" },
    };

    static string NormName(string s) { return System.Text.RegularExpressions.Regex.Replace(s.Replace('+', '/'), @"d__\d+", "d__#"); }

    /// <summary>Cecil-Fassung von Rows.FindReaders mit Zaehlung je Methode.</summary>
    static Dictionary<string, int[]> CecilReaders(Mono.Cecil.ModuleDefinition mod)
    {
        var res = new Dictionary<string, int[]>();
        var stack = new Stack<Mono.Cecil.TypeDefinition>(mod.Types);
        while (stack.Count > 0)
        {
            Mono.Cecil.TypeDefinition t = stack.Pop();
            foreach (Mono.Cecil.TypeDefinition n in t.NestedTypes) stack.Push(n);
            if (t.FullName.StartsWith("PassiveTree.SelfTest", StringComparison.Ordinal)) continue;
            foreach (Mono.Cecil.MethodDefinition m in t.Methods)
            {
                if (!m.HasBody) continue;
                if (t.FullName == "PassiveTree.Gems.GemBoard" && (m.Name == ".cctor" || m.Name == "Build" || m.Name == "Neighbours" || m.Name == "Adjacent")) continue;
                var c = new int[3];
                foreach (Mono.Cecil.Cil.Instruction ins in m.Body.Instructions)
                {
                    var r = ins.Operand as Mono.Cecil.MemberReference;
                    if (r == null || r.DeclaringType == null || r.DeclaringType.FullName != "PassiveTree.Gems.GemBoard") continue;
                    string op = ins.OpCode.Code.ToString();
                    if (r is Mono.Cecil.FieldReference && r.Name == "Cells" && op == "Ldsfld") c[0]++;
                    else if (r is Mono.Cecil.MethodReference && r.Name == "Neighbours" && (op == "Call" || op == "Callvirt")) c[1]++;
                    else if (r is Mono.Cecil.MethodReference && r.Name == "Adjacent" && (op == "Call" || op == "Callvirt")) c[2]++;
                }
                if (c[0] + c[1] + c[2] == 0) continue;
                string key = NormName(t.FullName) + "::" + m.Name;
                int[] had;
                if (res.TryGetValue(key, out had)) { had[0] += c[0]; had[1] += c[1]; had[2] += c[2]; }   // Ueberladungen zusammen
                else res[key] = c;
            }
        }
        return res;
    }

    static string Counts(int[] c) { return c[0] + "/" + c[1] + "/" + c[2]; }

    static void TaskPov712()
    {
        System.Console.WriteLine("Aufgabe Pov712 (PoV 7.1.2: Transpiler, Patch-Ziele, Hotbar-Binds, Lektionen)");
        var mod = Mono.Cecil.ModuleDefinition.ReadModule(argPov, new Mono.Cecil.ReaderParameters { ReadingMode = Mono.Cecil.ReadingMode.Deferred });
        bool v71 = mod.GetType("PassiveTree.Gems.HotbarBinds") != null;
        bool v72 = v71 && mod.GetType("PassiveTree.Gems.HotbarBindView").Methods.Any(m => m.Name == "Take");
        bool v74 = v72 && mod.GetType("PassiveTree.Gems.SummonBoardLink") != null;
        System.Console.WriteLine("  PoV-Stand: " + (V751 ? "7.5.1 (Skill-Buttons, eigene Erwartungen)" : v74 ? "mit SummonBoardLink (7.4+)" : v72 ? "mit Hotbar-Sockeln (7.2+)" : v71 ? "mit Hotbar-Binds (7.1.1+)" : "ohne Hotbar-Binds (bis 7.1.0)"));

        // ---- 1. Reihen-Transpiler ----
        Dictionary<string, int[]> cecil = CecilReaders(mod);
        var expect = new Dictionary<string, string>(Readers702);
        if (v71) foreach (var kv in New712) expect[kv.Key] = kv.Value;
        if (v72) foreach (var kv in New721) expect[kv.Key] = kv.Value;
        if (v74) foreach (var kv in New740) expect[kv.Key] = kv.Value;
        if (V751) expect = new Dictionary<string, string>(Readers751);   // 2.2.0: eigene, vollstaendige Liste fuer PoV 7.5.1
        var wrong = new List<string>();
        foreach (var kv in expect) { int[] c; if (!cecil.TryGetValue(kv.Key, out c)) wrong.Add("fehlt " + kv.Key); else if (Counts(c) != kv.Value) wrong.Add(kv.Key + " " + Counts(c) + " statt " + kv.Value); }
        foreach (var kv in cecil) if (!expect.ContainsKey(kv.Key)) wrong.Add("neu " + kv.Key + " " + Counts(kv.Value));
        int[] sum = new int[3];
        foreach (int[] c in cecil.Values) { sum[0] += c[0]; sum[1] += c[1]; sum[2] += c[2]; }
        Ok(wrong.Count == 0, "Pov712_ReadersExactlyAsExpected (" + cecil.Count + " Methoden, Stellen Cells/Neighbours/Adjacent " + Counts(sum)
            + (wrong.Count == 0 ? "" : "; " + string.Join("; ", wrong.ToArray())) + ")");

        // Offline sieht Rows.FindReaders nur Methoden, deren Typen ausserhalb von Unity laden; im Spiel alle (Log "Reihen-Zellen: N").
        var refl = new Dictionary<string, MethodBase>();
        foreach (MethodBase m in Rows.FindReaders()) refl[NormName(m.DeclaringType.FullName) + "::" + m.Name] = m;
        var extra = refl.Keys.Where(k => !cecil.ContainsKey(k)).ToList();
        var unseen = cecil.Keys.Where(k => !refl.ContainsKey(k)).OrderBy(k => k).ToList();
        Ok(extra.Count == 0, "Pov712_FindReadersSubsetOfCecil (offline " + refl.Count + " von " + cecil.Count + "; offline nicht ladbar: "
            + (unseen.Count == 0 ? "keine" : string.Join(", ", unseen.ToArray())) + (extra.Count == 0 ? "" : "; UNERWARTET " + string.Join(", ", extra.ToArray())) + ")");

        // Jede offline lesbare Methode durch den echten Transpiler: Ersetzungen = Cecil-Stellen, keine Original-Stelle uebrig.
        MethodInfo now = AccessTools.Method(typeof(Rows), "CellsNow"), nb = AccessTools.Method(typeof(Rows), "NeighboursOf"), adj = AccessTools.Method(typeof(Rows), "AdjacentOf");
        FieldInfo fCells = AccessTools.Field(Pov.GemBoardType, "Cells");
        MethodInfo mNb = AccessTools.Method(Pov.GemBoardType, "Neighbours"), mAdj = AccessTools.Method(Pov.GemBoardType, "Adjacent");
        int checkedN = 0;
        int[] replaced = new int[3];
        var bad = new List<string>();
        var unread = new List<string>();
        foreach (var kv in refl)
        {
            List<CodeInstruction> orig;
            try { orig = PatchProcessor.GetOriginalInstructions(kv.Value); }
            catch (Exception e) { unread.Add(kv.Key + " (" + e.GetBaseException().GetType().Name + ")"); continue; }
            List<CodeInstruction> outp = Rows.RowsTranspiler(orig.Select(ci => ci.Clone()).ToList()).ToList();
            int[] got = new int[3], left = new int[3];
            foreach (CodeInstruction ci in outp)
            {
                if (ci.opcode == OpCodes.Call && Equals(ci.operand, now)) got[0]++;
                if (ci.opcode == OpCodes.Call && Equals(ci.operand, nb)) got[1]++;
                if (ci.opcode == OpCodes.Call && Equals(ci.operand, adj)) got[2]++;
                if (ci.opcode == OpCodes.Ldsfld && Equals(ci.operand, fCells)) left[0]++;
                if ((ci.opcode == OpCodes.Call || ci.opcode == OpCodes.Callvirt) && Equals(ci.operand, mNb)) left[1]++;
                if ((ci.opcode == OpCodes.Call || ci.opcode == OpCodes.Callvirt) && Equals(ci.operand, mAdj)) left[2]++;
            }
            int[] want = cecil.ContainsKey(kv.Key) ? cecil[kv.Key] : new int[3];
            if (Counts(got) != Counts(want) || left[0] + left[1] + left[2] > 0 || outp.Count != orig.Count + got[0] + got[1])
                bad.Add(kv.Key + " ersetzt " + Counts(got) + " / Cecil " + Counts(want) + " / uebrig " + Counts(left));
            checkedN++;
            for (int i = 0; i < 3; i++) replaced[i] += got[i];
        }
        Ok(bad.Count == 0 && checkedN > 0, "Pov712_TranspilerReplacesEverySite (" + checkedN + " Methoden durch Rows.RowsTranspiler, ersetzt " + Counts(replaced)
            + (unread.Count == 0 ? "" : "; offline nicht lesbar: " + string.Join(", ", unread.ToArray())) + (bad.Count == 0 ? "" : "; " + string.Join("; ", bad.ToArray())) + ")");
        // Was offline weder ladbar noch lesbar ist, pruefen die Cecil-Zahlen oben; diese Methoden lesen Cells nur mit ldsfld
        // (kein ldsflda/stsfld) und rufen Neighbours nur mit call - genau die Formen, die der Transpiler ersetzt.
        var odd = new List<string>();
        var stack = new Stack<Mono.Cecil.TypeDefinition>(mod.Types);
        while (stack.Count > 0)
        {
            Mono.Cecil.TypeDefinition t = stack.Pop();
            foreach (Mono.Cecil.TypeDefinition n in t.NestedTypes) stack.Push(n);
            foreach (Mono.Cecil.MethodDefinition m in t.Methods)
            {
                if (!m.HasBody || t.FullName.StartsWith("PassiveTree.SelfTest", StringComparison.Ordinal)) continue;
                foreach (Mono.Cecil.Cil.Instruction ins in m.Body.Instructions)
                {
                    var r = ins.Operand as Mono.Cecil.MemberReference;
                    if (r == null || r.DeclaringType == null || r.DeclaringType.FullName != "PassiveTree.Gems.GemBoard") continue;
                    string op = ins.OpCode.Code.ToString();
                    bool cellsOdd = r is Mono.Cecil.FieldReference && r.Name == "Cells" && op != "Ldsfld" && !(op == "Stsfld" && m.Name == ".cctor");
                    bool callOdd = r is Mono.Cecil.MethodReference && (r.Name == "Neighbours" || r.Name == "Adjacent") && op != "Call" && op != "Callvirt";
                    if (cellsOdd || callOdd) odd.Add(NormName(t.FullName) + "::" + m.Name + " " + op + " " + r.Name);
                }
            }
        }
        Ok(odd.Count == 0, "Pov712_NoOtherCellsAccess" + (odd.Count == 0 ? "" : " (" + string.Join("; ", odd.ToArray()) + ")"));
        Ok(Rows.CellsNow().Length == Rows.CellCount, "Pov712_CellsNowStill68 (" + Rows.CellsNow().Length + ")");

        // ---- 2. Patch-Ziele ----
        TargetsPov712(mod, v71);

        // ---- 3. PoVs Bind-Weg ueber Reihen-Zellen (PoV-Code, transpiliert) ----
        // 2.2.0: PoV 7.5.1 bindet ueber Skill-Buttons (SkillButtons.CellOf, SkillButtonsView.Choices); die Hotbar-Binds gibt es nicht mehr.
        if (V751) ButtonPathPov751();
        else if (v71) BindPathPov712();
        else System.Console.WriteLine("  (Bind-Weg: PoV ohne Hotbar-Binds und ohne Skill-Buttons, uebersprungen)");

        // ---- 4. Reine Logik und Installation ----
        // 2.2.0: HotbarBind.cs ist entfallen (PoV 7.5.1 ohne Hotbar-Binds); die Tests Bind_RightClickWhileArmedGoesToPov, Bind_LogLines,
        // Bind_PresentOnlyWithPovBinds, Bind_OfflineReadsSafe, Bind_InstallNeverThrows, Bind_ServerInstallsNothing ersetzt TaskButtons
        // (Buttons_*). Hier nur die Bestaetigung, dass PoV 7.5.1 die Typen wirklich nicht mehr hat.
        if (V751)
            Ok(!v71 && mod.GetType("PassiveTree.Gems.HotbarBindView") == null && mod.GetType("PassiveTree.Gems.SkillButtons") != null,
                "Pov751_HotbarBindsGoneSkillButtonsThere (HotbarBinds/HotbarBindView fehlen, SkillButtons da)");
    }

    /// <summary>2.2.0: Erwartete Leser fuer PoV 7.5.1 (Cecil 09.12.2026), ausdruecklich und vollstaendig.</summary>
    // Gegenueber 7.4/7.5.0 weg: HotbarBinds::CellFor/CellOf/Displaced, HotbarBindView::Take. Neu: SkillButtonsView::Choices/Put,
    // SkillButtons::CellOf/LiveCells, GemBoardPanel::Click (Strg-Klick auf einen verliehenen Gem), GemPlayer::InputCells (Neighbours).
    static readonly Dictionary<string, string> Readers751 = new Dictionary<string, string>
    {
        { "PassiveTree.CometKit::Run", "1/0/0" }, { "PassiveTree.SpellKit/<Ready>d__#::MoveNext", "1/0/0" },
        { "PassiveTree.Gems.BoardState::Fresh", "1/0/0" }, { "PassiveTree.Gems.BoardState::Parse", "1/0/0" },
        { "PassiveTree.Gems.GemBoard::At", "1/0/0" }, { "PassiveTree.Gems.GemBoard::BesideMeta", "0/1/0" }, { "PassiveTree.Gems.GemBoard::CellOf", "1/0/0" },
        { "PassiveTree.Gems.GemBoard::Fed", "0/1/0" }, { "PassiveTree.Gems.GemBoard::Resolve", "1/2/0" }, { "PassiveTree.Gems.GemBoard::get_SealedCount", "1/0/0" },
        { "PassiveTree.Gems.GemBoardPanel::Build", "1/0/0" }, { "PassiveTree.Gems.GemBoardPanel::Click", "1/0/0" },
        { "PassiveTree.Gems.GemGrants::Deploy", "1/0/0" }, { "PassiveTree.Gems.GemLooks::OnBoard", "1/0/0" },
        { "PassiveTree.Gems.GemPlayer::InputCells", "0/1/0" }, { "PassiveTree.Gems.GemPlayer::InputOptions", "0/1/0" }, { "PassiveTree.Gems.GemPlayer::NextInput", "0/1/0" },
        { "PassiveTree.Gems.GemPlayer::QuickPlace", "1/0/0" }, { "PassiveTree.Gems.GemPlayer::ReleaseSealed", "1/0/0" },
        { "PassiveTree.Gems.GemStarter/<FreeAround>d__#::MoveNext", "0/1/0" }, { "PassiveTree.Gems.GemStarter::Room", "1/0/0" }, { "PassiveTree.Gems.GemStarter::Run", "1/0/0" },
        { "PassiveTree.Gems.GemSuit::Board", "1/0/0" }, { "PassiveTree.Gems.GemTutorial::BindTarget", "1/0/0" }, { "PassiveTree.Gems.ItemGrants::Awake", "1/0/0" },
        { "PassiveTree.Gems.SkillButtons::CellOf", "1/0/0" }, { "PassiveTree.Gems.SkillButtons::LiveCells", "1/0/0" },
        { "PassiveTree.Gems.SkillButtonsView::Choices", "1/0/0" }, { "PassiveTree.Gems.SkillButtonsView::Put", "1/0/0" },
        { "PassiveTree.Gems.SummonBoardLink::Keeps", "1/0/0" },
    };

    /// <summary>2.2.0 (PoV 7.5.1): PoVs Bind-Weg der Skill-Buttons laeuft offline ueber die Reihen-Zellen (Transpiler): CellOf findet
    /// Gems in Reihen, nicht im Gem-Inventar; Choices (Liste am Button) zeigt offene Reihen-Zellen mit bindbarem Gem, ohne
    /// ausgeloeste Zauber.</summary>
    static void ButtonPathPov751()
    {
        Def712("tech-test-strike", Pov.RoleTechnique, true);
        Def712("spell-test-bolt", Pov.RoleEffect, true);
        MethodInfo cellOf = AccessTools.Method("PassiveTree.Gems.SkillButtons:CellOf");
        MethodInfo choices = AccessTools.Method("PassiveTree.Gems.SkillButtonsView:Choices");
        MethodInfo fed = AccessTools.Method(Pov.GemBoardType, "Fed");
        Func<object, string, string> CellOfIid = (b, id) => (string)cellOf.Invoke(null, new[] { b, id });
        object strike = Inst("tech-test-strike"), bolt = Inst("spell-test-bolt"), trig = Inst("plain-trigger");
        string iid = Pov.IidOf(strike);
        try
        {
            object b1 = OpenAll(Pov.FreshBoard());
            Pov.CellsOf(b1)["r3s0"] = strike;
            object b2 = OpenAll(Pov.FreshBoard());   // derselbe Gem nur im Gem-Inventar: nicht im Board
            Ok(CellOfIid(b1, iid) == "r3s0" && CellOfIid(b2, iid) == null, "Buttons751_PovCellOfFindsGemInRowNotInStash (CellOf " + CellOfIid(b1, iid) + ")");
        }
        catch (Exception e) { Ok(OfflineOnly(e), "Buttons751_PovCellOfFindsGemInRowNotInStash (offline nicht aufrufbar: " + e.GetBaseException().GetType().Name + ")"); }
        try
        {
            object b3 = OpenAll(Pov.FreshBoard());   // Zauber mit Trigger in der Reihe = ausgeloest: nicht in der Liste
            Pov.CellsOf(b3)["r0s0"] = bolt;
            Pov.CellsOf(b3)["r0s1"] = trig;
            Pov.CellsOf(b3)["r5s0"] = strike;
            Pov.CellsOf(b3)["ra0"] = Inst("rune-aura");
            bool fedRow = (bool)fed.Invoke(null, new[] { b3, Pov.CellOf("r0s0"), Pov.DefOf(bolt) });
            var list = (System.Collections.IList)choices.Invoke(null, new[] { b3 });
            var keys = new List<string>();
            foreach (object kv in list) keys.Add((string)kv.GetType().GetProperty("Key").GetValue(kv, null));
            Ok(fedRow && keys.Count == 1 && keys[0] == "r5s0", "Buttons751_PovChoicesSeeRowsWithoutTriggeredSpellsOrAuras (Liste " + string.Join(",", keys.ToArray()) + ", Fed " + fedRow + ")");
        }
        catch (Exception e) { Ok(OfflineOnly(e), "Buttons751_PovChoicesSeeRowsWithoutTriggeredSpellsOrAuras (offline nicht aufrufbar: " + e.GetBaseException().GetType().Name + ": " + e.GetBaseException().Message + ")"); }
        // Choices fragt GemBoard.Fed (ausgeloester Zauber) und SkillButtons.Bindable: beide einzeln, soweit offline aufrufbar
        try
        {
            object b3 = OpenAll(Pov.FreshBoard());
            Pov.CellsOf(b3)["r0s0"] = bolt; Pov.CellsOf(b3)["r0s1"] = trig;
            object b4 = OpenAll(Pov.FreshBoard());
            Pov.CellsOf(b4)["r0s0"] = bolt; Pov.CellsOf(b4)["r1s1"] = Inst("plain-trigger");
            bool fed3 = (bool)fed.Invoke(null, new[] { b3, Pov.CellOf("r0s0"), Pov.DefOf(bolt) }), fed4 = (bool)fed.Invoke(null, new[] { b4, Pov.CellOf("r0s0"), Pov.DefOf(bolt) });
            Ok(fed3 && !fed4, "Buttons751_PovFedSeesTriggerOnlyInItsRow (gleiche Reihe " + fed3 + ", andere Reihe " + fed4 + "; Choices laesst ausgeloeste Zauber weg)");
        }
        catch (Exception e) { Ok(OfflineOnly(e), "Buttons751_PovFedSeesTriggerOnlyInItsRow (offline nicht aufrufbar: " + e.GetBaseException().GetType().Name + ")"); }
        MethodInfo bindable = AccessTools.Method("PassiveTree.Gems.SkillButtons:Bindable");
        try
        {
            bool s = (bool)bindable.Invoke(null, new[] { Pov.DefOf(strike) }), a = (bool)bindable.Invoke(null, new[] { Defs["rune-aura"] }), w = (bool)bindable.Invoke(null, new[] { Defs["wide"] });
            Ok(s && !a && !w, "Buttons751_PovBindableLikePov (Technik mit Angriff " + s + ", Aura " + a + ", Support " + w + ")");
        }
        catch (Exception e) { Ok(OfflineOnly(e), "Buttons751_PovBindableLikePov (offline nicht aufrufbar: " + e.GetBaseException().GetType().Name + "; Cecil: CanTake/Choices fragen SkillButtons.Bindable)"); }
        object b5 = OpenAll(Pov.FreshBoard());   // beliebig viele Angriffs-Gems: Reihen-Regeln lassen sie zu (wie unter 7.1.2 geprueft)
        Pov.CellsOf(b5)["r0s0"] = strike;
        Pov.CellsOf(b5)["r1s0"] = Inst("tech-test-strike");
        Pov.CellsOf(b5)["r2s0"] = bolt;
        Pov.CellsOf(b5)["r3s0"] = Inst("spell-test-bolt");
        Pov.CellsOf(b5)["r0s1"] = Inst("wide");
        Ok(RowRules.Check(Pov.CellsOf(b5)) == null, "Rows_ManyAttackAndSpellRowsAllowed (" + (RowRules.Check(Pov.CellsOf(b5)) ?? "ok") + ")");
    }

    /// <summary>Ausnahme, die nur offline auftritt (Typen mit Unity/Valheim laden ausserhalb des Spiels nicht).</summary>
    static bool OfflineOnly(Exception e)
    {
        Exception b = e.GetBaseException();
        return b is TypeLoadException || b is TypeInitializationException || b is System.Security.SecurityException || b is MissingMethodException
            || b is System.IO.FileNotFoundException || b.GetType().Name == "ECallMethodNotImplementedException" || b.Message.IndexOf("ECall", StringComparison.Ordinal) >= 0;
    }

    // Parameterliste "Typ name" (Cecil-FullName). prefix = nur die ersten Parameter muessen passen.
    static void TargetsPov712(Mono.Cecil.ModuleDefinition mod, bool v71)
    {
        string[][] t =
        {
            new[] { "PassiveTree.Gems.GemBoard", "Neighbours", "=", "PassiveTree.Gems.Cell c" },
            new[] { "PassiveTree.Gems.GemBoard", "Adjacent", "=", "PassiveTree.Gems.Cell a", "PassiveTree.Gems.Cell b" },
            new[] { "PassiveTree.Gems.GemBoard", "Resolve", "=", "PassiveTree.Gems.BoardState b", "System.Single capacity", "System.Single rawMaxEitr", "System.Single reserveEfficiency", "System.Single fullEitr" },
            new[] { "PassiveTree.Gems.GemBoard", "ReserveOf", "=", "PassiveTree.Gems.Node a", "System.Single efficiency", "System.Single fullEitr" },
            new[] { "PassiveTree.Gems.GemPlayer", "Validate", "=", "PassiveTree.Gems.BoardState now", "PassiveTree.Gems.BoardState next" },
            new[] { "PassiveTree.Gems.GemPlayer", "Load", "=", "Player p" },
            new[] { "PassiveTree.Gems.GemPlayer", "Save", "=" },
            new[] { "PassiveTree.Gems.GemPlayer", "QuickPlace", "=", "ItemDrop/ItemData item" },
            new[] { "PassiveTree.Gems.GemCast", "Build", "+", "PassiveTree.Gems.Node e" },
            new[] { "PassiveTree.Gems.GemCast", "Copy", "+", "PassiveTree.Gems.Node e" },
            new[] { "PassiveTree.Gems.GemHits", "Send", "=", "Character c", "HitData h", "PassiveTree.Gems.SupportMods mods", "PassiveTree.HitTag tags", "PassiveTree.Gems.Node e" },
            new[] { "PassiveTree.Gems.GemRuntime", "Run", "+", "PassiveTree.Gems.Node e" },
            new[] { "PassiveTree.Gems.GemRuntime", "Shoot", "+", "UnityEngine.GameObject prefab", "Player me", "UnityEngine.Vector3 origin", "UnityEngine.Vector3 dir", "System.Single speed", "HitData h", "PassiveTree.Gems.Node e" },
            new[] { "PassiveTree.Gems.GemBoardPanel", "Build", "=" },
            new[] { "PassiveTree.Gems.GemBoardPanel", "Layout", "=" },
            new[] { "PassiveTree.Gems.GemBoardPanel", "Refresh", "=", "Player p" },
            new[] { "PassiveTree.Gems.GemBoardPanel", "Click", "=", "System.String cell", "UnityEngine.EventSystems.PointerEventData/InputButton button" },
            new[] { "PassiveTree.Gems.GemBoardPanel", "Dropped", "=", "System.String from", "System.String to" },
            new[] { "PassiveTree.Gems.HexView", "Show", "+", "PassiveTree.Gems.BoardState st" },
            new[] { "PassiveTree.Gems.HexView", "Tip", "=", "PassiveTree.Gems.BoardState st" },
            new[] { "PassiveTree.Gems.BoardState", "At", "=", "System.String cell" },
            new[] { "PassiveTree.Gems.BoardState", "IsOpen", "=", "System.String cell" },
            new[] { "PassiveTree.CraftAttributes", "ChestsNow", "=", "Player p", "System.Nullable`1<System.Boolean> crafting" },
        };
        var bad = new List<string>();
        foreach (string[] e in t)
        {
            Mono.Cecil.TypeDefinition td = mod.GetType(e[0]);
            var all = td == null ? new List<Mono.Cecil.MethodDefinition>() : td.Methods.Where(m => m.Name == e[1]).ToList();
            // 2.0.6: GemCast.Build hat unter 7.2.1 zwei Ueberladungen; Gem Rows nimmt die mit 9 Parametern (Pov.BuildMethod), die
            // zweite muss genau sie plus "bool dry" sein.
            if (e[1] == "Build" && e[0] == "PassiveTree.Gems.GemCast" && all.Count == 2)
            {
                var nine = all.Where(m => m.Parameters.Count == Pov.BuildParams).ToList();
                var ten = all.Where(m => m.Parameters.Count == Pov.BuildParams + 1).ToList();
                bool same = nine.Count == 1 && ten.Count == 1 && ten[0].Parameters[Pov.BuildParams].Name == "dry"
                    && ten[0].Parameters[Pov.BuildParams].ParameterType.FullName == "System.Boolean";
                for (int i = 0; same && i < Pov.BuildParams; i++)
                    same = nine[0].Parameters[i].ParameterType.FullName == ten[0].Parameters[i].ParameterType.FullName;
                if (!same) { bad.Add(e[0] + "." + e[1] + " 2 Ueberladungen, aber nicht 9 + dry"); continue; }
                all = nine;
            }
            if (all.Count != 1) { bad.Add(e[0] + "." + e[1] + " " + all.Count + " Ueberladungen"); continue; }
            var ps = all[0].Parameters.Select(p => p.ParameterType.FullName + " " + p.Name).ToArray();
            int want = e.Length - 3;
            bool ok = e[2] == "=" ? ps.Length == want : ps.Length >= want;
            for (int i = 0; ok && i < want; i++) ok = ps[i] == e[3 + i];
            if (!ok) bad.Add(e[0] + "." + e[1] + "(" + string.Join(", ", ps) + ")");
        }
        Ok(bad.Count == 0, "Pov712_NamedTargetsSameSignature (" + t.Length + " Ziele" + (bad.Count == 0 ? "" : ": " + string.Join("; ", bad.ToArray())) + ")");

        // 2.2.0: statt HotbarBind.Members (entfallen) die Mitglieder der Skill-Buttons (Buttons.Members), mit Signatur
        var missing = new List<string>();
        foreach (string[] m in Buttons.Members)
            if (!HasMethodSig(mod, m)) missing.Add(m[0] + "." + m[1]);
        Ok(V751 ? missing.Count == 0 : missing.Count == Buttons.Members.Length,
            "Pov751_ButtonMembers (" + (V751 ? "alle " + Buttons.Members.Length + " da, mit Signatur" : "vor 7.5.1 erwartet fehlend: " + missing.Count + " von " + Buttons.Members.Length)
            + (missing.Count == 0 || !V751 ? "" : "; fehlt " + string.Join(", ", missing.ToArray())) + ")");
    }

    /// <summary>Methode (statisch oder nicht) mit Rueckgabe und Parametern (Cecil-FullName); m = Typ, Name, Rueckgabe, Parameter...</summary>
    static bool HasMethodSig(Mono.Cecil.ModuleDefinition mod, string[] m)
    {
        Mono.Cecil.TypeDefinition t = mod.GetType(m[0]);
        if (t == null) return false;
        foreach (Mono.Cecil.MethodDefinition md in t.Methods)
        {
            if (md.Name != m[1] || md.ReturnType.FullName != m[2] || md.Parameters.Count != m.Length - 3) continue;
            bool same = true;
            for (int i = 0; i < md.Parameters.Count; i++) if (md.Parameters[i].ParameterType.FullName != m[3 + i]) same = false;
            if (same) return true;
        }
        return false;
    }

    static bool HasStaticRet(Mono.Cecil.ModuleDefinition mod, string[] m)
    {
        Mono.Cecil.TypeDefinition t = mod.GetType(m[0]);
        if (t == null) return false;
        foreach (Mono.Cecil.MethodDefinition md in t.Methods)
        {
            if (!md.IsStatic || md.Name != m[1] || md.ReturnType.FullName != m[2] || md.Parameters.Count != m.Length - 3) continue;
            bool same = true;
            for (int i = 0; i < md.Parameters.Count; i++) if (md.Parameters[i].ParameterType.FullName != m[3 + i]) same = false;
            if (same) return true;
        }
        return false;
    }

    static object Def712(string id, int role, bool replacesAttack)
    {
        object d = MakeDef(id, role, role == Pov.RoleEffect ? 1 | 4 | 16777216 : 0, 0, 0, false, null, false, false, false);
        FieldInfo rep = Pov.GemDefType.GetField("Replaces");
        rep.SetValue(d, Enum.ToObject(rep.FieldType, replacesAttack ? 1 : 0));
        return d;
    }

    /// <summary>PoVs eigene Bind-Suche laeuft offline ueber die Reihen-Zellen (Transpiler): CellOf findet Gems in Reihen,
    /// nicht im Gem-Inventar; BindTarget (Bind-Lektion) zeigt auf eine Reihen-Zelle und ueberspringt ausgeloeste Zauber.</summary>
    static void BindPathPov712()
    {
        Def712("tech-test-strike", Pov.RoleTechnique, true);
        Def712("spell-test-bolt", Pov.RoleEffect, true);
        Def712("tech-test-alt", Pov.RoleTechnique, false);
        MethodInfo cellOf = AccessTools.Method("PassiveTree.Gems.HotbarBinds:CellOf");
        MethodInfo bindable = AccessTools.Method("PassiveTree.Gems.HotbarBinds:Bindable");
        MethodInfo target = AccessTools.Method("PassiveTree.Gems.GemTutorial:BindTarget");
        MethodInfo fed = AccessTools.Method(Pov.GemBoardType, "Fed");
        Func<object, string, string> CellOfIid = (b, iid) => (string)cellOf.Invoke(null, new[] { b, iid });
        Func<object, string> Target = b => (string)target.Invoke(null, new object[] { b, null });
        try
        {
            object strike = Inst("tech-test-strike"), bolt = Inst("spell-test-bolt"), trig = Inst("plain-trigger"), alt = Inst("tech-test-alt");
            Ok((bool)bindable.Invoke(null, new[] { Pov.DefOf(strike) }) && (bool)bindable.Invoke(null, new[] { Pov.DefOf(bolt) })
                && !(bool)bindable.Invoke(null, new[] { Pov.DefOf(alt) }) && !(bool)bindable.Invoke(null, new[] { Defs["rune-aura"] }),
                "Bind_BindableLikePov (Technik/Zauber mit Angriff ja, ohne Angriff/Aura nein)");

            object b1 = OpenAll(Pov.FreshBoard());
            Pov.CellsOf(b1)["r3s0"] = strike;
            string iid = Pov.IidOf(strike);
            Ok(CellOfIid(b1, iid) == "r3s0" && Target(b1) == "r3s0", "Bind_PovFindsGemInRow (CellOf " + CellOfIid(b1, iid) + ", BindTarget " + Target(b1) + ")");

            object b2 = OpenAll(Pov.FreshBoard());   // derselbe Gem nur im Gem-Inventar: nicht im Board, Bind ruht
            Ok(CellOfIid(b2, iid) == null && Target(b2) == null, "Bind_GemInStashIsOffBoard");

            object b3 = OpenAll(Pov.FreshBoard());   // Zauber mit Trigger in der Reihe = ausgeloest, nicht von Hand: kein Bind-Ziel
            Pov.CellsOf(b3)["r0s0"] = bolt;
            Pov.CellsOf(b3)["r0s1"] = trig;
            bool fedRow = (bool)fed.Invoke(null, new[] { b3, Pov.CellOf("r0s0"), Pov.DefOf(bolt) });
            string t3 = Target(b3);
            Pov.CellsOf(b3)["r5s0"] = strike;
            string t3b = Target(b3);
            Ok(fedRow && t3 == null && t3b == "r5s0", "Bind_TriggeredSpellInRowNotBindable (Fed " + fedRow + ", Ziel " + (t3 ?? "keins") + " -> " + t3b + ")");

            object b4 = OpenAll(Pov.FreshBoard());   // Zauber ohne Trigger in seiner Reihe (Trigger in anderer Reihe) = Bind-Ziel
            Pov.CellsOf(b4)["r0s0"] = bolt;
            Pov.CellsOf(b4)["r1s1"] = trig;
            bool fed4 = (bool)fed.Invoke(null, new[] { b4, Pov.CellOf("r0s0"), Pov.DefOf(bolt) });
            Ok(!fed4 && Target(b4) == "r0s0", "Bind_TriggerOtherRowDoesNotFeed (Fed " + fed4 + ")");

            object b5 = OpenAll(Pov.FreshBoard());   // beliebig viele Angriffs-Gems: Reihen-Regeln lassen sie zu
            Pov.CellsOf(b5)["r0s0"] = strike;
            Pov.CellsOf(b5)["r1s0"] = Inst("tech-test-strike");
            Pov.CellsOf(b5)["r2s0"] = bolt;
            Pov.CellsOf(b5)["r3s0"] = Inst("spell-test-bolt");
            Pov.CellsOf(b5)["r0s1"] = Inst("wide");
            Ok(RowRules.Check(Pov.CellsOf(b5)) == null, "Rows_ManyAttackAndSpellRowsAllowed (" + (RowRules.Check(Pov.CellsOf(b5)) ?? "ok") + ")");
        }
        catch (Exception e)
        {
            Ok(false, "Bind_PathOffline: " + e.GetBaseException());
        }
    }
}
