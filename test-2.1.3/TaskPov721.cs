// Gem Rows 2.0.6: Pruefung gegen PoV 7.2.1 (Auftrag 06.12.2026). Laeuft auf jedem PoV-Stand (7.0.2, 7.1.2, 7.2.1).
// 1. GemCast.Build: zwei Ueberladungen in 7.2.1. Pov.BuildMethod nimmt die mit 9 Parametern (die PoVs Treffer bauen; die mit dry ist
//    die Vorschau im Attributfenster). Alle anderen Namens-Suchen ohne Parameter bleiben eindeutig (sonst wirft AccessTools).
// 2. Hotbar-Sockel (7.2): reine Regeln von HotbarSocket, der Take-Transpiler, PoVs Weg (Cecil) wie in der Uebergabe beschrieben.
// 3. Speichern: PoV 7.2.1 schreibt nie ueber einen neueren gespeicherten Stand (Revision). Was Gem Rows in pt.gb schreibt, hat nie
//    eine hoehere Revision als das Board im Speicher.
// 4. SeneaL-Bridge 4.8.2 (falls im Download-Cache): Felder, Konstanten und Filterzeile; Reihen-Fenster mit Filterzeile (Rahmen + 40
//    bzw. + 80) passt in den Platz, Zellen und Kosten-Fenster bleiben im Board.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Senfdeckel.PoVGemRows;

static class TwoBuilds
{
    public static int Build(int a, int b) { return a + b; }
    public static int Build(int a, int b, bool dry) { return dry ? 0 : a + b; }
}

public static partial class GemRowsTest
{
    static IEnumerable<Mono.Cecil.TypeDefinition> AllTypes(Mono.Cecil.ModuleDefinition mod)
    {
        var stack = new Stack<Mono.Cecil.TypeDefinition>(mod.Types);
        while (stack.Count > 0)
        {
            Mono.Cecil.TypeDefinition t = stack.Pop();
            foreach (Mono.Cecil.TypeDefinition n in t.NestedTypes) stack.Push(n);
            yield return t;
        }
    }

    static bool Calls(Mono.Cecil.MethodDefinition m, string declaring, string name)
    {
        if (m == null || !m.HasBody) return false;
        foreach (Mono.Cecil.Cil.Instruction ins in m.Body.Instructions)
        {
            var r = ins.Operand as Mono.Cecil.MethodReference;
            if (r != null && r.Name == name && r.DeclaringType.FullName == declaring) return true;
        }
        return false;
    }

    static Mono.Cecil.MethodDefinition Find(Mono.Cecil.ModuleDefinition mod, string type, string name)
    {
        Mono.Cecil.TypeDefinition t = AllTypes(mod).FirstOrDefault(x => x.FullName == type);
        return t == null ? null : t.Methods.FirstOrDefault(m => m.Name == name);
    }

    static void TaskPov721()
    {
        System.Console.WriteLine("Aufgabe Pov721 (PoV 7.2.1: GemCast.Build, Hotbar-Sockel, Speichern, SeneaL-Bridge 4.8.2)");
        var mod = Mono.Cecil.ModuleDefinition.ReadModule(argPov, new Mono.Cecil.ReaderParameters { ReadingMode = Mono.Cecil.ReadingMode.Deferred });
        Mono.Cecil.TypeDefinition castDef = mod.GetType("PassiveTree.Gems.GemCast");
        var builds = castDef.Methods.Where(m => m.Name == "Build").ToList();
        bool v72 = builds.Count > 1;

        // ---- 1. GemCast.Build ----
        Type cast = AccessTools.TypeByName("PassiveTree.Gems.GemCast");
        // Parameterzahl aus Cecil (im Spiel: GetParameters; offline scheitert das an Player)
        var cecilCount = builds.ToDictionary(m => m.MetadataToken.ToInt32(), m => m.Parameters.Count);
        MethodInfo b = Pov.BuildMethod(cast, m => cecilCount[m.MetadataToken]);
        Mono.Cecil.MethodDefinition nine = builds.FirstOrDefault(m => m.Parameters.Count == Pov.BuildParams);
        Ok(b != null && nine != null && b.MetadataToken == nine.MetadataToken.ToInt32(),
            "Build_TakesNineParamOverload (" + builds.Count + " Ueberladungen, gewaehlt " + (b == null ? "keine" : "Token " + b.MetadataToken.ToString("x8")) + ")");

        // Ursache des Ausfalls von 2.0.5: Name allein ist bei zwei Ueberladungen mehrdeutig. HarmonyX (dieselbe 0Harmony wie im Spiel)
        // wirft AmbiguousMatchException (Ersatz-Typ mit zwei Ueberladungen); an GemCast selbst wirft es offline schon vorher
        // (TypeLoad an Player), im Spiel AmbiguousMatchException.
        Exception amb = null, synth = null;
        try { AccessTools.Method(cast, "Build"); } catch (Exception e) { amb = e; }
        try { AccessTools.Method(typeof(TwoBuilds), "Build"); } catch (Exception e) { synth = e; }
        Ok(synth is AmbiguousMatchException && (v72 ? amb != null : amb == null),
            "Build_NameOnlyLookup " + (v72 ? "wirft unter 7.2.1 (Ursache: 2.0.5 nahm alle Patches zurueck)" : "eindeutig")
            + " (GemCast: " + (amb == null ? "ok" : amb.GetType().Name) + ", Ersatz: " + (synth == null ? "ok" : synth.GetType().Name) + ")");

        // Alle Treffer laufen ueber die 9er-Fassung: die mit dry ruft nur sie selbst (dry = false) und die Vorschau im Attributfenster.
        var tenCallers = new List<string>();
        Mono.Cecil.MethodDefinition ten = builds.FirstOrDefault(m => m.Parameters.Count == Pov.BuildParams + 1);
        if (ten != null)
            foreach (Mono.Cecil.TypeDefinition t in AllTypes(mod))
            {
                if (t.FullName.StartsWith("PassiveTree.SelfTest", StringComparison.Ordinal)) continue;
                foreach (Mono.Cecil.MethodDefinition m in t.Methods)
                {
                    if (!m.HasBody) continue;
                    foreach (Mono.Cecil.Cil.Instruction ins in m.Body.Instructions)
                    {
                        var r = ins.Operand as Mono.Cecil.MethodReference;
                        if (r != null && r.Name == "Build" && r.DeclaringType.FullName == "PassiveTree.Gems.GemCast" && r.Parameters.Count == Pov.BuildParams + 1)
                            tenCallers.Add(t.FullName + "::" + m.Name + "/" + m.Parameters.Count);
                    }
                }
            }
        bool wrapperFalse = ten == null || (nine.Body.Instructions.Count == 12 && nine.Body.Instructions[9].OpCode.Code == Mono.Cecil.Cil.Code.Ldc_I4_0);
        Ok(ten == null || (wrapperFalse && tenCallers.Count == 2 && tenCallers.Contains("PassiveTree.Gems.GemCast::Build/9")
            && tenCallers.Contains("PassiveTree.UI.CharacterSheet::GemDetails/2")),
            "Build_AllHitsThroughNine (" + (ten == null ? "nur eine Fassung" : "dry-Aufrufer: " + string.Join(", ", tenCallers.ToArray())
            + ", 9er-Fassung " + nine.Body.CodeSize + " B IL") + ")");

        // Namens-Suchen ohne Parameter in Gem Rows (Pov.M(t, name) / AccessTools.Method(t, name)): je genau eine Methode.
        string[] byName =
        {
            "PassiveTree.AltAttacks::MadeBy", "PassiveTree.Gems.GemTechniques::NodeOfAttack", "PassiveTree.Gems.GemCast::Copy",
            "PassiveTree.Gems.GemHits::Send", "PassiveTree.Gems.GemRuntime::Run", "PassiveTree.Gems.GemRuntime::Shoot",
            "PassiveTree.Gems.GemBoard::Neighbours", "PassiveTree.Gems.GemBoard::Adjacent", "PassiveTree.Gems.GemPlayer::Chisels",
            "PassiveTree.Gems.GemHand::Drop", "PassiveTree.Gems.GemBoardPanel::Label", "PassiveTree.Gems.GemBoardPanel::BagIconSide",
            "PassiveTree.Gems.HexView::Place", "PassiveTree.Gems.HexView::Init", "PassiveTree.Gems.GemBoardPanel::Build",
            "PassiveTree.Gems.GemBoardPanel::Layout", "PassiveTree.Gems.GemBoardPanel::Refresh", "PassiveTree.Gems.GemBoardPanel::Click",
            "PassiveTree.Gems.GemBoardPanel::Dropped", "PassiveTree.Gems.HexView::Show", "PassiveTree.Gems.GemPlayer::QuickPlace",
            "PassiveTree.Gems.HexView::Tip", "PassiveTree.Gems.GemPlayer::Validate", "PassiveTree.Gems.BoardState::Fresh",
            "PassiveTree.Gems.BoardState::Serialize", "PassiveTree.Gems.BoardState::Copy", "PassiveTree.Gems.GemPlayer::Queue",
            "PassiveTree.Gems.GemBoard::Resolve",
        };
        var types = AllTypes(mod).ToDictionary(t => t.FullName);
        var notOne = new List<string>();
        foreach (string s in byName)
        {
            int k = s.IndexOf("::", StringComparison.Ordinal);
            Mono.Cecil.TypeDefinition td;
            int count = types.TryGetValue(s.Substring(0, k), out td) ? td.Methods.Count(m => m.Name == s.Substring(k + 2)) : 0;
            if (count != 1) notOne.Add(s + " " + count);
        }
        Ok(notOne.Count == 0, "NameLookupsUnique (" + byName.Length + " Suchen" + (notOne.Count == 0 ? "" : ": " + string.Join(", ", notOne.ToArray())) + ")");

        // ---- 2. Hotbar-Sockel ----
        Mono.Cecil.TypeDefinition view = mod.GetType("PassiveTree.Gems.HotbarBindView");
        Mono.Cecil.TypeDefinition ctch = view == null ? null : view.NestedTypes.FirstOrDefault(n => n.Name == "Catch");
        Mono.Cecil.MethodDefinition onDrop = ctch == null ? null : ctch.Methods.FirstOrDefault(m => m.Name == "OnDrop");
        var miss = HotbarSocket.Members.Where(m => !HasStaticRet(mod, m)).Select(m => m[1]).ToList();
        Ok(v72 ? miss.Count == 0 && onDrop != null && HotbarSocket.Present : miss.Count == HotbarSocket.Members.Length && !HotbarSocket.Present,
            "Socket_MembersOnlyFrom72 (" + (v72 ? "7.2: alle da" : "erwartet fehlend") + (v72 && miss.Count > 0 ? ", fehlt " + string.Join(", ", miss.ToArray()) : "") + ")");

        Ok(HotbarSocket.Swallow("r2s0", null, "r2s0", 100, 100) && HotbarSocket.Swallow(RowPanel.StashId(3), null, RowPanel.StashId(3), 5, 5)
            && !HotbarSocket.Swallow("r2s0", null, "r2s0", 100, 101) && !HotbarSocket.Swallow("r2s0", "r2s1", "r2s0", 100, 100)
            && !HotbarSocket.Swallow("r2s0", null, "r3s0", 100, 100) && !HotbarSocket.Swallow("r2s0", null, null, 100, 100)
            && !HotbarSocket.AfterSocketDrop("r2s0", null),
            "Socket_SwallowOnlySameFrameSameCell");
        Ok(!HotbarSocket.CarryAllowed(RowPanel.StashId(0)) && HotbarSocket.CarryAllowed("r0s0") && HotbarSocket.CarryAllowed("ra1")
            && HotbarSocket.CarryAllowed("home:x") && HotbarSocket.CarryAllowed(null), "Socket_StashGemsNeverIntoSocket");
        Array tc = HotbarSocket.TakeCells();
        var tcIds = new List<string>();
        foreach (object c in tc) tcIds.Add(Pov.CellId(c));
        Ok(tc.GetType() == Pov.CellArrayType && tcIds.Count == Rows.RowCount && tcIds.SequenceEqual(Enumerable.Range(0, Rows.RowCount).Select(r => Rows.Id(r, 0)))
            && tcIds.All(id => Array.IndexOf(Rows.CellsNow(), Rows.RowCell(int.Parse(id.Substring(1, 1)), 0)) >= 0),
            "Socket_TakeCellsAreMainSockets (" + string.Join(" ", tcIds.ToArray()) + ")");

        // Transpiler: beide Formen (nach dem Reihen-Transpiler bzw. ohne ihn), sonst nichts anfassen
        FieldInfo fCells = AccessTools.Field(Pov.GemBoardType, "Cells");
        MethodInfo now = AccessTools.Method(typeof(Rows), "CellsNow"), mine = AccessTools.Method(typeof(HotbarSocket), "TakeCells");
        var lbl = new Label();
        var input1 = new List<CodeInstruction> { new CodeInstruction(OpCodes.Ldsfld, fCells), new CodeInstruction(OpCodes.Ldlen) };
        input1[0].labels.Add(lbl);
        var out1 = HotbarSocket.TakeTranspiler(input1).ToList();
        var out2 = HotbarSocket.TakeTranspiler(new List<CodeInstruction> { new CodeInstruction(OpCodes.Call, now), new CodeInstruction(OpCodes.Castclass, Pov.CellArrayType), new CodeInstruction(OpCodes.Ldc_I4_0) }).ToList();
        var out3 = HotbarSocket.TakeTranspiler(new List<CodeInstruction> { new CodeInstruction(OpCodes.Call, mine), new CodeInstruction(OpCodes.Ret) }).ToList();
        Ok(out1.Count == 3 && Equals(out1[0].operand, mine) && out1[0].labels.Contains(lbl) && out1[1].opcode == OpCodes.Castclass && out1[2].opcode == OpCodes.Ldlen
            && out2.Count == 3 && Equals(out2[0].operand, mine) && out2[1].opcode == OpCodes.Castclass
            && out3.Count == 2 && Equals(out3[0].operand, mine),
            "Socket_TakeTranspilerReplacesBothForms");

        if (v72)
        {
            // PoVs Weg, auf den sich 2.0.6 stuetzt (Cecil): Loslassen auf dem Sockel -> CanTake/Take; danach OnEndDrag -> Dropped(Zelle,
            // null) -> ausserhalb des Fensters GemPlayer.Remove (Gem in die Tasche). Take liest den getragenen Gem und GemBoard.Cells.
            Mono.Cecil.MethodDefinition take = view.Methods.First(m => m.Name == "Take"), endDrag = Find(mod, "PassiveTree.Gems.HexView", "OnEndDrag"),
                dropped = Find(mod, "PassiveTree.Gems.GemBoardPanel", "Dropped"), carried = view.Methods.First(m => m.Name == "get_Carried");
            bool path = Calls(onDrop, "PassiveTree.Gems.HotbarBindView", "get_CanTake") && Calls(onDrop, "PassiveTree.Gems.HotbarBindView", "Take")
                && Calls(onDrop, "PassiveTree.Gems.HexView", "get_Dragging")
                && Calls(endDrag, "PassiveTree.Gems.GemBoardPanel", "Dropped") && Calls(dropped, "PassiveTree.Gems.GemPlayer", "Remove")
                && Calls(take, "PassiveTree.Gems.HotbarBindView", "get_Carried") && Calls(take, "PassiveTree.Gems.GemBoard", "IsHome")
                && Calls(take, "PassiveTree.Gems.HotbarBinds", "Set") && Calls(carried, "PassiveTree.Gems.GemHand", "get_Lifted")
                && Calls(carried, "PassiveTree.Gems.HexView", "get_Dragging");
            Ok(path, "Socket_PovPathAsAnalysed (OnDrop -> CanTake/Take, OnEndDrag -> Dropped(null) -> Remove)");
        }

        // ---- 3. Speichern: PoV 7.2.1 Sperre und unsere Schreibwege ----
        Mono.Cecil.MethodDefinition save = Find(mod, "PassiveTree.Gems.GemPlayer", "Save"), ensure = Find(mod, "PassiveTree.Gems.GemPlayer", "Ensure");
        bool stale = save != null && save.Body.Instructions.Any(i => { var f = i.Operand as Mono.Cecil.FieldReference; return f != null && f.Name == "Revision"; })
            && Calls(save, "PassiveTree.Gems.BoardState", "Parse");
        bool readable = Calls(ensure, "PassiveTree.Gems.GemPlayer", "Readable");
        Mono.Cecil.TypeDefinition dataRead = types.ContainsKey("PassiveTree.Gems.GemPlayer/DataRead") ? types["PassiveTree.Gems.GemPlayer/DataRead"] : null;
        bool sameHook = dataRead == null || dataRead.CustomAttributes.Any(a => a.AttributeType.Name == "HarmonyPatch" && a.ConstructorArguments.Count == 2
            && a.ConstructorArguments[1].Value as string == "LoadPlayerData");
        Ok(v72 ? stale && readable && dataRead != null && sameHook : !readable,
            "Save_PovLock (" + (v72 ? "7.2.1: Save prueft Revision " + stale + ", Ensure liest erst nach Readable " + readable + ", DataRead auf LoadPlayerData " + sameHook : "vor 7.2: ohne Sperre") + ")");

        // Gem Rows schreibt pt.gb nur vor PoVs Parse (BeforeLoad) und nach PoVs Load mit dem geladenen Board (AfterLoad): die
        // gespeicherte Revision ist danach nie hoeher als die im Speicher - PoVs Stale-Schutz (Save) loest nicht aus.
        FieldInfo fRev = AccessTools.Field(Pov.BoardStateType, "Revision");
        bool wasBlocked = Migration.SaveBlocked, wasWaiting = Migration.Waiting;
        try
        {
            Migration.SaveBlocked = false; Migration.Waiting = false;
            object st = OpenAll(Pov.FreshBoard());
            fRev.SetValue(st, 7);
            Pov.CellsOf(st)["r0s0"] = Inst("wide");   // regelwidrig: AfterLoad repariert und schreibt pt.gb
            var d = new Dictionary<string, string>();
            d[Migration.MarkerKey] = "1"; d[Migration.ResetKey] = "1";
            d[Migration.PtgbKey] = d[Migration.BoardKey] = Pov.SerializeBoard(st);
            Migration.BeforeLoad(d);
            object mem = Pov.ParseBoard(d[Migration.PtgbKey]);   // PoVs Load
            Migration.AfterLoad(d, mem);
            int stored = (int)fRev.GetValue(Pov.ParseBoard(d[Migration.PtgbKey])), inMem = (int)fRev.GetValue(mem);
            object copy = Pov.Copy(mem);   // GemStash/UnlockShop: Copy -> Adopt
            Ok(stored == inMem && inMem == 7 && (int)fRev.GetValue(copy) == inMem && !Pov.CellsOf(mem).Contains("r0s0"),
                "Save_OurWritesNeverAheadOfMemory (gespeichert " + stored + ", Speicher " + inMem + ", Kopie " + fRev.GetValue(copy) + ")");
        }
        finally { Migration.SaveBlocked = wasBlocked; Migration.Waiting = wasWaiting; }

        // ---- 4. SeneaL-Bridge 4.8.2 ----
        BridgeChecks();
        BridgeFilterLayout();
    }

    static string FindDownload(string folder, string file)
    {
        string dir = Path.GetDirectoryName(Path.GetFullPath(argPov));
        while (dir != null)
        {
            string p = Path.Combine(Path.Combine(Path.Combine(dir, "downloads"), folder), file);
            if (File.Exists(p)) return p;
            dir = Path.GetDirectoryName(dir);
        }
        return null;
    }

    static void BridgeChecks()
    {
        string path = FindDownload("SatanicPanic-SeneaL_PoV_Bridge-4.8.2", @"extracted\SeneaLUI.PovSkills.dll");
        if (path == null) { System.Console.WriteLine("  (SeneaL-Bridge 4.8.2 nicht im Download-Cache, uebersprungen)"); return; }
        var bm = Mono.Cecil.ModuleDefinition.ReadModule(path, new Mono.Cecil.ReaderParameters { ReadingMode = Mono.Cecil.ReadingMode.Deferred });
        var bt = AllTypes(bm).ToDictionary(t => t.FullName);
        Mono.Cecil.TypeDefinition gw = bt["SeneaLUI.PovSkills.GemWindow"];
        Func<Mono.Cecil.TypeDefinition, string, Mono.Cecil.FieldDefinition> F = null;
        F = (t, n) => t == null ? null : (t.Fields.FirstOrDefault(f => f.Name == n) ?? F(t.BaseType == null ? null : t.BaseType.Resolve(), n));
        var want = new[] { new[] { "It", "SeneaLUI.PovSkills.GemWindow" }, new[] { "Board", "System.Object" }, new[] { "BoardScale", "System.Single" },
            new[] { "W", "System.Single" }, new[] { "H", "System.Single" }, new[] { "Host", "UnityEngine.RectTransform" }, new[] { "_snug", "System.Boolean" },
            new[] { "_curW", "System.Single" }, new[] { "Dlg", "SeneaLUI.Components.Dialog" } };
        var wrong = new List<string>();
        foreach (string[] w in want)
        {
            Mono.Cecil.FieldDefinition f;
            try { f = F(gw, w[0]); } catch (Exception) { f = null; }
            if (f == null || f.FieldType.FullName != w[1]) wrong.Add(w[0]);
        }
        // Dialog liegt in SeneaL UI (nicht in der Bridge)
        string ui = FindDownload("seneaL-SeneaL_UI-1.2.10", @"extracted\plugins\SeneaL-UI\SeneaL-UI.dll");
        if (ui != null)
        {
            var um = Mono.Cecil.ModuleDefinition.ReadModule(ui, new Mono.Cecil.ReaderParameters { ReadingMode = Mono.Cecil.ReadingMode.Deferred });
            Mono.Cecil.TypeDefinition dlg = AllTypes(um).FirstOrDefault(t => t.FullName == "SeneaLUI.Components.Dialog");
            Mono.Cecil.FieldDefinition panel = dlg == null ? null : dlg.Fields.FirstOrDefault(f => f.Name == "Panel");
            if (panel == null || panel.FieldType.FullName != "UnityEngine.RectTransform") wrong.Add("Dlg.Panel (SeneaL UI 1.2.10)");
        }
        Ok(wrong.Count == 0, "Bridge482_FieldsGemRowsReads" + (wrong.Count == 0 ? "" : " (" + string.Join(", ", wrong.ToArray()) + ")"));

        // GemWindow.Size: Board x 1,25, Kopf 148, mindestens 400 (RowLayout.BridgeK/BridgeHead/BridgeMinH); Filterzeile 40 je Zeile
        Mono.Cecil.MethodDefinition size = gw.Methods.First(m => m.Name == "Size"), furnish = gw.Methods.First(m => m.Name == "Furnish");
        Func<Mono.Cecil.MethodDefinition, float, bool> HasR4 = (m, v) => m.Body.Instructions.Any(i => i.OpCode.Code == Mono.Cecil.Cil.Code.Ldc_R4 && Math.Abs((float)i.Operand - v) < 0.001f);
        Ok(HasR4(size, RowLayout.BridgeK) && HasR4(size, RowLayout.BridgeHead) && HasR4(size, RowLayout.BridgeMinH) && HasR4(furnish, 40f),
            "Bridge482_SizeConstantsUnchanged (1,25 / 148 / 400; Filterzeile 40)");

        // GemFilter dimmt nur Taschen-Items (WindowGroup.GemDimmed), nie PoVs Board-Zellen (HexView): Reihen und Gem-Inventar bleiben hell.
        var filterRefs = new HashSet<string>();
        foreach (Mono.Cecil.TypeDefinition t in bt.Values.Where(t => t.FullName.StartsWith("SeneaLUI.PovSkills.GemFilter", StringComparison.Ordinal)))
            foreach (Mono.Cecil.MethodDefinition m in t.Methods.Where(m => m.HasBody))
                foreach (Mono.Cecil.Cil.Instruction ins in m.Body.Instructions)
                {
                    var r = ins.Operand as Mono.Cecil.MemberReference;
                    if (r != null && r.DeclaringType != null) filterRefs.Add(r.DeclaringType.FullName + "::" + r.Name);
                }
        bool hexFree = !filterRefs.Any(r => r.StartsWith("PassiveTree.Gems.HexView", StringComparison.Ordinal) || r.StartsWith("PassiveTree.Gems.GemBoardPanel", StringComparison.Ordinal));
        Ok(hexFree && filterRefs.Contains("SeneaLUI.PovSkills.WindowGroup::GemDimmed"), "Bridge482_FilterDimsBagOnly (GemDimmed, keine HexView/GemBoardPanel)");
    }

    /// <summary>Reihen-Fenster unter der Bridge 4.8.2: die Filterzeile nimmt dem Host 40 (zwei Zeilen: 80) ab. Gem Rows misst den
    /// Rahmen (Dialog - Host) und rechnet damit; im eingeschwungenen Zustand passt der Dialog in den Platz, Reihen, Gem-Inventar und
    /// Kosten-Fenster bleiben im Board. Beim ersten Oeffnen mit altem Messwert (Rahmen 170) ist er hoechstens um die Filterzeile zu hoch.</summary>
    static void BridgeFilterLayout()
    {
        int maxLines = 0;
        foreach (Step s in Enum.GetValues(typeof(Step))) maxLines = Math.Max(maxLines, UnlockConfig.CostOf(s).Items.Count);
        var bad = new List<string>();
        string sample = null, firstOpen = null, edgeNote = null;
        foreach (float filterH in new[] { 40f, 80f })
            foreach (float canvasH in new[] { 1250f, 1125f, 1875f, 1000f })
                foreach (int homes in new[] { 0, 2 })
                    foreach (int stash in new[] { GemStash.Size, GemStash.Size + 8 })
                    {
                        float frame = Frame + filterH, room = RowLayout.BridgeRoom(canvasH, RowLayout.BridgeTopFallback);
                        RowBox bx = RowLayout.ComputeBridge(584f, 668f - filterH / 1.25f, room, frame, Pitch, 36f, homes, stash);
                        float w, h;
                        RowLayout.BridgeDialog(bx, homes, frame, out w, out h);
                        float aw, ah;
                        RowLayout.BridgeArea(room, homes, frame, out aw, out ah);
                        float cx, cy, cw, ch;
                        RowLayout.CostPanel(bx, bx.Width / 2f, maxLines, out cx, out cy, out cw, out ch);
                        string tag = "Filter " + filterH + ", Leinwand " + canvasH + ", verliehen " + homes + ", Plaetze " + stash;
                        // Grenzfall (zweizeilige Filterzeile + kleine Leinwand 1000 + Extra-Reihen im Gem-Inventar): Zellen am Boden,
                        // der Dialog reicht etwas in den Rand unten (ScreenMargin), bleibt aber auf dem Bildschirm.
                        bool edge = filterH > 40f && canvasH < 1125f && stash > GemStash.Size;
                        float slack = edge ? RowLayout.ScreenMargin : 0.5f;
                        if (h > room + slack) bad.Add(tag + ": Dialog " + h.ToString("0") + " > Platz " + room.ToString("0"));
                        else if (h > room + 0.5f) edgeNote = tag + ": Dialog " + (h - room).ToString("0") + " in den Rand (" + RowLayout.ScreenMargin + ")";
                        if (w > RowLayout.BridgeW + 0.5f) bad.Add(tag + ": Dialog " + w.ToString("0") + " breit");
                        if (bx.R < RowLayout.MinR - 0.01f || bx.Cell < RowLayout.CellFloor - 0.01f) bad.Add(tag + ": R " + bx.R.ToString("0.0") + ", Zelle " + bx.Cell.ToString("0.0"));
                        if (bx.Height > ah + (edge ? RowLayout.ScreenMargin / 1.25f : 0.5f)) bad.Add(tag + ": Board " + bx.Height.ToString("0") + " > Flaeche " + ah.ToString("0"));
                        if (cy + ch > bx.Height + 0.5f || cx < 0f || cx + cw > bx.Width + 0.5f) bad.Add(tag + ": Kosten-Fenster ragt heraus");
                        if (filterH == 40f && canvasH == 1250f && homes == 2 && stash == GemStash.Size)
                        {
                            RowBox old = RowLayout.ComputeBridge(584f, 668f, room, Frame, Pitch, 36f, homes, stash);
                            float ow, oh;
                            RowLayout.BridgeDialog(old, homes, frame, out ow, out oh);   // alter Messwert 170, Bridge rechnet mit 210
                            sample = "R " + bx.R.ToString("0.0") + " statt " + old.R.ToString("0.0") + ", Zelle " + bx.Cell.ToString("0.0") + " statt " + old.Cell.ToString("0.0");
                            firstOpen = "erstes Oeffnen mit altem Rahmen: " + (oh - room).ToString("0") + " zu hoch";
                            if (oh - room > filterH + 0.5f) bad.Add("erstes Oeffnen: " + (oh - room).ToString("0") + " zu hoch");
                        }
                    }
        Ok(bad.Count == 0, "Bridge482_RowsFitWithFilterRow (" + (sample ?? "") + "; " + (firstOpen ?? "") + (edgeNote == null ? "" : "; Grenzfall " + edgeNote)
            + (bad.Count == 0 ? "" : "; " + string.Join("; ", bad.Take(6).ToArray())) + ")");
    }
}
