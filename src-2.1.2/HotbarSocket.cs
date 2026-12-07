// PoV Gem Rows 2.0.6 (PoV 7.2.1, Pruefauftrag 06.12.2026): PoVs Hotbar-Sockel im Reihen-Fenster.
// PoV 7.2.1: Die Sockel (HotbarBindView, unter SeneaL auf den Taschenzellen der Hotbar-Reihe) sind in der offenen Tasche immer
// sichtbar. Ein Gem kommt per Klick (GemHand.Lifted) oder Ziehen (HexView.Dragging) hinein: Catch.OnPointerDown/OnDrop ->
// HotbarBindView.Take(Platz). Take bindet den getragenen Gem; liegt er "unter dem Board" (home:-Zelle, verliehene Gems), sucht
// Take zuerst die erste freie offene Board-Zelle (GemBoard.Cells, ueber den Reihen-Transpiler unsere 68 Zellen) und legt ihn dort ab.
// Was Gem Rows dazu tut (alles nur beim Spieler, alles optional, nie Abbruch):
// 1. Ziehen aus einer Reihe auf einen Sockel bindet (PoVs Weg). Danach ruft HexView.OnEndDrag aber Dropped(Zelle, null) - fuer PoV
//    "ausserhalb des Fensters losgelassen" -> GemPlayer.Remove, der Gem ginge in die Tasche (bei Gem-Inventar-Plaetzen: unser
//    DroppedPrefix -> GemStash.ToBag). Nach einem Loslassen auf einem Sockel (gleiches Bild, gleiche Zelle) schluckt Gem Rows
//    diesen Aufruf: der Gem bleibt, wo er ist.
// 2. Gems im Gem-Inventar sind nicht im Board (ihr Bind ruhte). Sie gehen nicht in einen Sockel: CanTake ist fuer sie false (die
//    Sockel leuchten nicht), ein Loslassen dort meldet "erst in eine Reihe legen".
// 3. Take sucht die freie Zelle fuer einen verliehenen Gem nur unter den Haupt-Sockeln der Reihen (rXs0): ein Angriffs-Gem darf in
//    keinen Support-Sockel und nicht in den Aura-Bereich (RowRules lehnte das sonst mit "nur Supports" ab).
// Jede Ausloesung schreibt eine Zeile "Hotbar-Bind: Sockel ...".
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace Senfdeckel.PoVGemRows
{
    public static class HotbarSocket
    {
        // ---- rein (offline geprueft, TaskPov721) ----

        /// <summary>PoVs Dropped(from, to) direkt nach einem Loslassen auf einem Hotbar-Sockel (gleiches Bild, gleiche Zelle):
        /// to == null hiesse fuer PoV "aus dem Fenster gezogen" (Gem in die Tasche). Dann nichts tun.</summary>
        public static bool Swallow(string from, string to, string socketCell, int socketFrame, int frame)
        {
            return to == null && from != null && socketCell != null && from == socketCell && frame == socketFrame;
        }

        /// <summary>Darf der getragene Gem in einen Sockel? Gem-Inventar-Plaetze nie (nicht im Board).</summary>
        public static bool CarryAllowed(string carried) { return carried == null || !RowPanel.IsStash(carried); }

        /// <summary>Zellen fuer Takes Suche nach einer freien Zelle (verliehener Gem): nur die Haupt-Sockel, Reihe 1 bis 8. Waehrend
        /// des Umzugs (LegacyMode) PoVs Original.</summary>
        public static Array TakeCells()
        {
            if (Rows.LegacyMode) return Pov.OriginalCells();
            if (takeCells != null) return takeCells;
            Array a = Array.CreateInstance(Pov.CellType, Rows.RowCount);
            for (int r = 0; r < Rows.RowCount; r++) a.SetValue(Rows.RowCell(r, 0), r);
            takeCells = a;
            return a;
        }
        static Array takeCells;

        public static string Slot(int col) { return HotbarBind.Slot(col); }

        /// <summary>Zeile nach PoVs Take: how = "Ziehen"/"Klick"; before/after = gebundener Gem des Platzes vorher/nachher.</summary>
        public static string TakeLine(int col, string how, string gem, string from, string to, string before, string after)
        {
            string s = HotbarBind.Tag + "Sockel " + Slot(col) + " (" + how + "): " + (gem ?? "?") + " aus " + (from ?? "?");
            if (to != null && to != from) s += " -> " + to;
            if (after != null && after != before) return s + ", Platz " + Slot(col) + " <- " + after + (before == null ? "" : " (vorher " + before + ")");
            return s + ", nicht gebunden (Platz " + Slot(col) + (after == null ? " leer" : " bleibt " + after) + ")";
        }

        /// <summary>Zeile, wenn ein Gem auf einen Sockel gezogen wurde, PoV aber nicht band (Take lief nicht).</summary>
        public static string DropLine(int col, string gem, string from, bool stash)
        {
            return HotbarBind.Tag + "Sockel " + Slot(col) + " (Ziehen): " + (gem ?? "?") + " aus " + (from ?? "?")
                + (stash ? ": Gem-Inventar, nicht gebunden (erst in eine Reihe legen)" : ": PoV bindet ihn nicht (kein Angriffs-Gem)")
                + ", der Gem bleibt liegen";
        }

        public static string SwallowLine(string from)
        {
            return HotbarBind.Tag + "Loslassen auf dem Sockel: PoVs Ablegen ausserhalb des Fensters fuer " + from + " uebersprungen (Gem bleibt)";
        }

        /// <summary>Ersetzt in HotbarBindView.Take die Zellen der freien-Zelle-Suche (Rows.CellsNow nach dem Reihen-Transpiler bzw.
        /// GemBoard.Cells) durch TakeCells.</summary>
        public static IEnumerable<CodeInstruction> TakeTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo now = AccessTools.Method(typeof(Rows), "CellsNow"), mine = AccessTools.Method(typeof(HotbarSocket), "TakeCells");
            FieldInfo cells = Pov.GemBoardType == null ? null : AccessTools.Field(Pov.GemBoardType, "Cells");
            foreach (CodeInstruction ci in instructions)
            {
                if (ci.opcode == OpCodes.Call && Equals(ci.operand, now)) { ci.operand = mine; TakeSites++; yield return ci; }
                else if (cells != null && ci.opcode == OpCodes.Ldsfld && Equals(ci.operand, cells))
                {
                    var c = new CodeInstruction(OpCodes.Call, mine);
                    c.labels.AddRange(ci.labels);
                    c.blocks.AddRange(ci.blocks);
                    TakeSites++;
                    yield return c;
                    yield return new CodeInstruction(OpCodes.Castclass, Pov.CellArrayType);
                }
                else yield return ci;
            }
        }

        /// <summary>Ersetzte Stellen (Log beim Start; erwartet 1).</summary>
        public static int TakeSites;

        // ---- Bindung an PoV 7.2.1 (optional) ----

        /// <summary>Namen fuer den Offline-Test: Typ, Methode, Rueckgabe, Parameter (nur PoV 7.2+).</summary>
        public static readonly string[][] Members =
        {
            new[] { "PassiveTree.Gems.HotbarBindView", "Take", "System.Void", "System.Int32" },
            new[] { "PassiveTree.Gems.HotbarBindView", "get_CanTake", "System.Boolean" },
            new[] { "PassiveTree.Gems.HotbarBindView", "get_Carried", "System.String" },
        };

        static bool bound;
        static MethodInfo mTake, mCanTake, mCarried, mOnDrop;
        static FieldInfo fCatchOf, fMiniCol;

        static void Bind()
        {
            if (bound) return;
            bound = true;
            Type view = AccessTools.TypeByName("PassiveTree.Gems.HotbarBindView");
            if (view == null) return;
            mTake = AccessTools.Method(view, "Take", new[] { typeof(int) });
            mCanTake = AccessTools.PropertyGetter(view, "CanTake");
            mCarried = AccessTools.PropertyGetter(view, "Carried");
            const BindingFlags nested = BindingFlags.Public | BindingFlags.NonPublic;
            Type ctch = view.GetNestedType("Catch", nested), mini = view.GetNestedType("Mini", nested);
            if (ctch != null)
            {
                foreach (MethodInfo m in ctch.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (m.Name == "OnDrop") mOnDrop = m;
                fCatchOf = AccessTools.Field(ctch, "Of");
            }
            fMiniCol = mini == null ? null : AccessTools.Field(mini, "Col");
        }

        /// <summary>PoV mit Sockeln zum Ziehen/Klicken (ab 7.2)?</summary>
        public static bool Present { get { Bind(); return mTake != null && mCarried != null && mOnDrop != null; } }

        static string Carried()
        {
            if (mCarried == null) return null;
            try { return mCarried.Invoke(null, null) as string; }
            catch (Exception) { return null; }
        }

        static bool Lifted()
        {
            try { return PovUi.Lifted() != null; }
            catch (Exception) { return false; }
        }

        static int ColOf(object ctch)
        {
            try
            {
                object mini = ctch == null || fCatchOf == null ? null : fCatchOf.GetValue(ctch);
                return mini == null || fMiniCol == null ? -1 : (int)fMiniCol.GetValue(mini);
            }
            catch (Exception) { return -1; }
        }

        static string GemAt(string cell)
        {
            try
            {
                object st = cell == null ? null : Pov.StateNow();
                object inst = st == null ? null : Pov.At(st, cell);
                return inst == null ? null : Pov.DefId(Pov.DefOf(inst));
            }
            catch (Exception) { return null; }
        }

        // Loslassen auf einem Sockel (Catch.OnDrop): Zelle und Bild fuer Swallow
        static string socketCell;
        static int socketFrame = int.MinValue, socketCol = -1;
        static bool takeRan;

        /// <summary>Aus RowPanel.DroppedPrefix: true = PoVs Dropped nicht ausfuehren (direkt nach einem Loslassen auf einem Sockel).</summary>
        public static bool AfterSocketDrop(string from, string to)
        {
            if (socketCell == null || to != null) return false;   // offline und ohne Sockel-Ziehen: nie Time anfassen
            bool swallow = Swallow(from, to, socketCell, socketFrame, Frame());
            socketCell = null;
            if (swallow) HotbarBind.Log(SwallowLine(from));
            return swallow;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static int Frame() { return UnityEngine.Time.frameCount; }

        // ---- Harmony (nur Spieler) ----

        static void OnDropPrefix(object __instance)
        {
            try
            {
                takeRan = false;
                socketCell = PovUi.Dragging();
                socketFrame = socketCell == null ? int.MinValue : Frame();
                socketCol = ColOf(__instance);
            }
            catch (Exception e) { Warn("Sockel nicht lesbar: " + e.GetBaseException().Message); }
        }

        static void OnDropPostfix()
        {
            try
            {
                if (takeRan || socketCell == null) return;
                bool stash = RowPanel.IsStash(socketCell);
                if (stash) Pov.Refuse(Pov.L("gemrows.refuse.socket-stash", "Only a gem in a row goes into a hotbar socket: place it in a row first"));
                HotbarBind.Log(DropLine(socketCol, GemAt(socketCell), socketCell, stash));
            }
            catch (Exception e) { Warn("Sockel nicht lesbar: " + e.GetBaseException().Message); }
        }

        static void CanTakePostfix(ref bool __result)
        {
            if (__result && !CarryAllowed(Carried())) __result = false;
        }

        const string Refused = "\u0001", Empty = "\u0000";

        static bool TakePrefix(int __0, out string __state)
        {
            __state = Empty;
            try
            {
                takeRan = true;
                string carried = Carried();
                if (!CarryAllowed(carried))
                {
                    __state = Refused;
                    Pov.Refuse(Pov.L("gemrows.refuse.socket-stash", "Only a gem in a row goes into a hotbar socket: place it in a row first"));
                    HotbarBind.Log(DropLine(__0, GemAt(carried), carried, true));
                    return false;
                }
                takeFrom = carried;
                takeGem = GemAt(carried);
                takeHow = Lifted() ? "Klick" : "Ziehen";
                __state = HotbarBind.BoundAt(__0) ?? Empty;
            }
            catch (Exception e) { Warn("Sockel nicht lesbar: " + e.GetBaseException().Message); }
            return true;
        }

        static string takeFrom, takeGem, takeHow;

        static void TakePostfix(int __0, string __state)
        {
            try
            {
                if (__state == Refused) return;
                string before = __state == Empty ? null : __state, after = HotbarBind.BoundAt(__0);
                string to = null;
                if (takeFrom != null && GemBoardIsHome(takeFrom)) to = HomeTarget(takeGem);
                HotbarBind.Log(TakeLine(__0, takeHow, takeGem, takeFrom, to, before, after));
            }
            catch (Exception e) { Warn("Sockel nicht lesbar: " + e.GetBaseException().Message); }
        }

        static bool GemBoardIsHome(string cell)
        {
            try { return Pov.IsHome(cell); }
            catch (Exception) { return false; }
        }

        /// <summary>Wohin Take einen verliehenen Gem gelegt hat (erste Reihen-Zelle mit diesem Gem-Typ); null = unbekannt.</summary>
        static string HomeTarget(string gem)
        {
            if (gem == null) return null;
            object st = Pov.StateNow();
            for (int r = 0; st != null && r < Rows.RowCount; r++)
            {
                object inst = Pov.At(st, Rows.Id(r, 0));
                if (inst != null && Pov.DefId(Pov.DefOf(inst)) == gem) return Rows.Id(r, 0);
            }
            return null;
        }

        static bool warned;
        static void Warn(string s)
        {
            if (warned || PoVGemRowsPlugin.log == null) return;
            warned = true;
            PoVGemRowsPlugin.log.LogWarning(HotbarBind.Tag + s);
        }

        /// <summary>Patches fuer PoVs Sockel (7.2+); fehlt etwas oder scheitert ein Patch, fehlt nur dieser Teil. Rueckgabe: Zahl.</summary>
        public static int Install(Harmony h)
        {
            if (PoVGemRowsPlugin.Dedicated) return 0;
            Bind();
            if (!Present)
            {
                if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogInfo(HotbarBind.Tag + "PoV ohne Sockel zum Ziehen/Klicken (vor 7.2), nichts zu tun");
                return 0;
            }
            int n = 0;
            n += Hook(h, mOnDrop, "OnDropPrefix", "OnDropPostfix", null, "HotbarBindView.Catch.OnDrop");
            n += Hook(h, mCanTake, null, "CanTakePostfix", null, "HotbarBindView.CanTake");
            n += Hook(h, mTake, "TakePrefix", "TakePostfix", null, "HotbarBindView.Take");
            int before = TakeSites;
            if (Hook(h, mTake, null, null, "TakeTranspiler", "HotbarBindView.Take (Haupt-Sockel zuerst)") > 0)
            {
                n++;
                if (TakeSites == before && PoVGemRowsPlugin.log != null)
                    PoVGemRowsPlugin.log.LogWarning(HotbarBind.Tag + "Take: keine Zellen-Suche gefunden, verliehene Gems nehmen PoVs Reihenfolge");
            }
            if (PoVGemRowsPlugin.log != null)
                PoVGemRowsPlugin.log.LogInfo(HotbarBind.Tag + "PoV-Sockel (7.2) erkannt, " + n + " Patches, Take-Zellen " + (TakeSites - before));
            return n;
        }

        static int Hook(Harmony h, MethodInfo target, string prefix, string postfix, string transpiler, string name)
        {
            if (target == null)
            {
                if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogWarning(HotbarBind.Tag + name + " fehlt");
                return 0;
            }
            try
            {
                Func<string, HarmonyMethod> hm = s => s == null ? null : new HarmonyMethod(AccessTools.Method(typeof(HotbarSocket), s));
                HarmonyMethod tr = hm(transpiler);
                if (tr != null) tr.priority = Priority.Last;   // nach Rows.RowsTranspiler
                h.Patch(target, hm(prefix), hm(postfix), tr);
                return 1;
            }
            catch (Exception e)
            {
                if (RowPatches.OfflineTest) RowPatches.OfflineSkipped.Add(name);
                else if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogWarning(HotbarBind.Tag + "Patch auf " + name + " fehlgeschlagen: " + e.GetBaseException().Message);
                return 0;
            }
        }
    }
}
