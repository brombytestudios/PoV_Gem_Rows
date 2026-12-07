// PoV Gem Rows 2.0.5 (PoV 7.1.1/7.1.2, Pruefauftrag 05.12.2026): PoVs Hotbar-Binds im Reihen-Fenster.
// PoVs Weg bleibt PoVs Code: Linksklick auf einen Angriffs-Gem in einer Reihe -> GemBoardPanel.Click -> HotbarBindView.Arm,
// dann die kleine Zelle eines Hotbar-Platzes (oder Taste 1-8) -> HotbarBindView.Press -> HotbarBinds.Set. Gem Rows laesst den
// Linksklick auf offene Reihen-Zellen schon immer zu PoV durch; PoVs HotbarBinds.CellOf/CellFor/Displaced lesen GemBoard.Cells
// und laufen ueber den Reihen-Transpiler (RowCells), finden also die Reihen-Zellen. Gespeichert wird in pt.hb ("Platz=Def~Iid"),
// das Gem Rows nicht anfasst; ein Gem im Gem-Inventar ist nicht im Board, sein Bind ruht (PoV zeigt ihn dunkel).
// Neu in 2.0.5: Rechtsklick waehrend der Auswahl bricht sie ab (wie in PoVs eigenem Fenster) statt den Gem ins Gem-Inventar zu
// legen; ein Klick ins Gem-Inventar beendet die Auswahl. Jede Ausloesung schreibt eine Diagnose-Zeile (Auswahl, Platz gebunden/
// geloest, Angriff mit Waffe -> Gem und Weg, Umzug eines gebundenen Gems, Ende der PoV-Lektionen).
// Alles optional: fehlt PoVs Hotbar-Bind (bis 7.1.0), tut diese Datei nichts. Diagnose-Patches brechen Gem Rows nie ab.
// 2.0.6 (PoV 7.2.1): Install haengt HotbarSocket an (Sockel zum Ziehen/Klicken, siehe HotbarSocket.cs).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;

namespace Senfdeckel.PoVGemRows
{
    public static class HotbarBind
    {
        public const string Tag = "Hotbar-Bind: ";

        // ---- rein (offline geprueft, TaskPov712) ----

        /// <summary>Rechtsklick, waehrend PoV einen Gem zum Binden haelt oder die Auswahl in diesem Bild abgebrochen hat: PoVs
        /// GemBoardPanel.Click bricht ab (Disarm). Gem Rows legt den Gem dann nicht ins Gem-Inventar.</summary>
        public static bool DeferRightClick(bool right, bool armed, bool justCancelled) { return right && (armed || justCancelled); }

        /// <summary>PoVs HotbarBinds.Why: 1 Bind des Platzes, 2 Gem des Items, 3 erster passender Gem im Board, sonst keiner.</summary>
        public static string WhyName(int why)
        {
            switch (why)
            {
                case 1: return "Bind";
                case 2: return "Item-Gem";
                case 3: return "erster passender Gem im Board";
                default: return "keiner";
            }
        }

        /// <summary>Hotbar-Platz fuer Menschen (1-8); -1 = nicht in der Hotbar.</summary>
        public static string Slot(int col) { return col < 0 ? "-" : (col + 1).ToString(CultureInfo.InvariantCulture); }

        public static string Slots(IList<int> cols)
        {
            if (cols == null || cols.Count == 0) return "keinem Platz";
            var s = new List<string>();
            foreach (int c in cols) s.Add(Slot(c));
            return (cols.Count == 1 ? "Platz " : "Plaetzen ") + string.Join(", ", s.ToArray());
        }

        public static string ArmLine(string gem, string cell, IList<int> cols)
        {
            return Tag + (gem ?? "?") + " in " + (cell ?? "?") + " gewaehlt (gebunden an " + Slots(cols) + "), wartet auf einen Hotbar-Platz";
        }

        /// <summary>Nach PoVs Press(Platz): before/after = gebundener Gem vorher/nachher (null = leer).</summary>
        public static string PressLine(int col, string before, string after, string armed)
        {
            string at = "Platz " + Slot(col);
            if (before != null && after == null) return Tag + at + " geloest (war " + before + ")";
            if (after != null && after != before) return Tag + at + " <- " + after + (before == null ? "" : " (vorher " + before + ")");
            if (after != null) return Tag + at + " bleibt " + after;
            return Tag + at + " gedrueckt, nichts gebunden" + (armed == null ? "" : " (" + armed + " nicht mehr im Board)");
        }

        public static string CancelLine(string cell) { return Tag + "Rechtsklick auf " + (cell ?? "?") + " bricht die Auswahl ab (PoV)"; }

        public static string StashClickLine(int slot) { return Tag + "Auswahl beendet (Klick auf Gem-Inventar-Platz " + (slot + 1) + ")"; }

        /// <summary>Angriff des Spielers: Waffe, Hotbar-Platz, Gem des Schlags (PoVs NodeOfAttack), Weg laut PoVs CellFor, Bind des
        /// Platzes.</summary>
        public static string AttackLine(string weapon, int col, string gem, string cell, int why, string povCell, string boundAt)
        {
            int row, slot;
            string where = cell == null ? "" : " in " + cell + (Rows.TryParse(cell, out row, out slot) ? " (Reihe " + (row + 1) + ")" : "");
            string s = Tag + "Angriff mit " + (weapon ?? "?") + (col < 0 ? " (nicht in der Hotbar)" : " (Hotbar " + Slot(col) + ")") + " -> "
                + (gem == null ? "kein Angriffs-Gem" : "Gem " + gem + where) + ", Weg: " + WhyName(why);
            if (col >= 0) s += boundAt == null ? ", Platz " + Slot(col) + " ohne Bind" : ", Platz " + Slot(col) + " gebunden an " + boundAt;
            if (povCell != cell) s += ", PoV-Handzelle " + (povCell ?? "keine");
            return s;
        }

        /// <summary>Ein gebundener Gem verlaesst das Board (ins Gem-Inventar) oder kommt zurueck.</summary>
        public static string MoveLine(string gem, IList<int> cols, string from, string to, bool toStash)
        {
            return Tag + (gem ?? "?") + " (" + Slots(cols) + ") " + (toStash
                ? "aus " + from + " ins Gem-Inventar: Bind ruht, bis der Gem wieder in einer Reihe liegt"
                : "aus dem Gem-Inventar nach " + to + ": Bind wieder aktiv");
        }

        /// <summary>2.1.3 (PoV 7.3.0: Rechtsklick auf einen gebundenen Sockel loest die Bindung): before/after = gebundener Gem des
        /// Platzes vor und nach PoVs Rechtsklick.</summary>
        public static string RightClickLine(int col, string before, string after)
        {
            return Tag + "Sockel " + Slot(col) + " (Rechtsklick): " + (before ?? "leer")
                + (after == null ? (before == null ? "" : " geloest") : after == before ? " bleibt gebunden (PoV brach nur die Auswahl ab)" : " -> " + after);
        }

        public static string LessonLine(string lesson, string detail)
        {
            return "Lektion: " + lesson + " beendet" + (string.IsNullOrEmpty(detail) ? "" : " (" + detail + ")");
        }

        // ---- Bindung an PoV (optional) ----

        static bool bound;
        static MethodInfo mArmed, mJustCancelled, mDisarm, mArm, mPress, mColumnsOf, mAt, mCellFor, mRevision, mFinishBind, mStarterFinish,
            mBoundUnder, mNoUse;
        static FieldInfo fBindDef;

        /// <summary>Namen, die Gem Rows in PoV 7.1.x anspricht (fuer den Offline-Test): Typ, Methode, Rueckgabe, Parameter.</summary>
        public static readonly string[][] Members =
        {
            new[] { "PassiveTree.Gems.HotbarBindView", "get_Armed", "System.Boolean" },
            new[] { "PassiveTree.Gems.HotbarBindView", "get_JustCancelled", "System.Boolean" },
            new[] { "PassiveTree.Gems.HotbarBindView", "Disarm", "System.Void" },
            new[] { "PassiveTree.Gems.HotbarBindView", "Arm", "System.Void", "PassiveTree.Gems.GemInstance" },
            new[] { "PassiveTree.Gems.HotbarBindView", "Press", "System.Void", "System.Int32" },
            new[] { "PassiveTree.Gems.HotbarBinds", "ColumnsOf", "System.Collections.Generic.List`1<System.Int32>", "System.String" },
            new[] { "PassiveTree.Gems.HotbarBinds", "At", "System.Nullable`1<PassiveTree.Gems.HotbarBinds/Bind>", "System.Int32" },
            new[] { "PassiveTree.Gems.HotbarBinds", "CellFor", "System.String", "PassiveTree.Gems.BoardState", "Player", "ItemDrop/ItemData", "PassiveTree.Gems.HotbarBinds/Why&" },
            new[] { "PassiveTree.Gems.HotbarBinds", "get_Revision", "System.Int32" },
            new[] { "PassiveTree.Gems.GemTutorial", "FinishBind", "System.Void", "Player" },
            new[] { "PassiveTree.Gems.GemStarter", "Finish", "System.Void", "Player", "System.String" },
        };

        static void Bind()
        {
            if (bound) return;
            bound = true;
            Type view = AccessTools.TypeByName("PassiveTree.Gems.HotbarBindView"), binds = AccessTools.TypeByName("PassiveTree.Gems.HotbarBinds");
            if (view != null)
            {
                mArmed = AccessTools.PropertyGetter(view, "Armed");
                mJustCancelled = AccessTools.PropertyGetter(view, "JustCancelled");
                mDisarm = AccessTools.Method(view, "Disarm", Type.EmptyTypes);
                mArm = Pov.GemInstanceType == null ? null : AccessTools.Method(view, "Arm", new[] { Pov.GemInstanceType });
                mPress = AccessTools.Method(view, "Press", new[] { typeof(int) });
                // 2.1.3, nur PoV 7.3.0+: Rechtsklick ueber einem gebundenen Sockel (NoUse.Prefix -> BoundUnderCursor -> Clear)
                mBoundUnder = view.GetMethod("BoundUnderCursor", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);   // ohne AccessTools: fehlt unter 7.2.1, keine Warnung
                Type noUse = view.GetNestedType("NoUse", BindingFlags.Public | BindingFlags.NonPublic);
                mNoUse = mBoundUnder == null || mBoundUnder.ReturnType != typeof(int) || noUse == null ? null : noUse.GetMethod("Prefix", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            }
            if (binds != null)
            {
                mColumnsOf = AccessTools.Method(binds, "ColumnsOf", new[] { typeof(string) });
                mAt = AccessTools.Method(binds, "At", new[] { typeof(int) });
                mRevision = AccessTools.PropertyGetter(binds, "Revision");
                const BindingFlags nested = BindingFlags.Public | BindingFlags.NonPublic;
                Type why = binds.GetNestedType("Why", nested);
                if (why != null && Pov.BoardStateType != null)
                    mCellFor = FindCellFor(binds, why);
                Type b = binds.GetNestedType("Bind", nested);
                fBindDef = b == null ? null : AccessTools.Field(b, "Def");
            }
            Type tut = AccessTools.TypeByName("PassiveTree.Gems.GemTutorial"), starter = AccessTools.TypeByName("PassiveTree.Gems.GemStarter");
            mFinishBind = tut == null ? null : FindByName(tut, "FinishBind", 1);
            mStarterFinish = starter == null ? null : FindByName(starter, "Finish", 2);
        }

        // Parameter mit Valheim-Typen (Player, ItemData) erst beim Vergleich der Namen anfassen: ausserhalb von Unity laden sie nicht.
        static MethodInfo FindCellFor(Type binds, Type why)
        {
            foreach (MethodInfo m in binds.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (m.Name != "CellFor") continue;
                try
                {
                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length == 4 && ps[0].ParameterType == Pov.BoardStateType && ps[3].ParameterType == why.MakeByRefType()) return m;
                }
                catch (Exception) { }
            }
            return null;
        }

        /// <summary>Statische Methode nach Name; gibt es genau eine, gilt sie (ihre Parameter mit Valheim-Typen lassen sich
        /// ausserhalb von Unity nicht immer lesen), sonst die mit args Parametern.</summary>
        static MethodInfo FindByName(Type t, string name, int args)
        {
            var named = new List<MethodInfo>();
            foreach (MethodInfo m in t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                if (m.Name == name) named.Add(m);
            if (named.Count == 1) return named[0];
            foreach (MethodInfo m in named)
            {
                try { if (m.GetParameters().Length == args) return m; }
                catch (Exception) { }
            }
            return null;
        }

        /// <summary>PoV mit Hotbar-Binds (ab 7.1.1)?</summary>
        public static bool Present { get { Bind(); return mArmed != null && mColumnsOf != null; } }

        public static bool Armed() { Bind(); return Call(mArmed); }
        public static bool JustCancelled() { Bind(); return Call(mJustCancelled); }

        static bool Call(MethodInfo m)
        {
            if (m == null) return false;
            try { return (bool)m.Invoke(null, null); }
            catch (Exception) { return false; }
        }

        public static void Disarm()
        {
            Bind();
            if (mDisarm == null) return;
            try { mDisarm.Invoke(null, null); }
            catch (Exception e) { Warn("Disarm: " + e.GetBaseException().Message); }
        }

        /// <summary>Hotbar-Plaetze (0-basiert), an die PoV diesen Gem gebunden hat; leer ohne Bind oder ohne PoV-Binds.</summary>
        public static List<int> Columns(string iid)
        {
            Bind();
            var none = new List<int>();
            if (mColumnsOf == null || iid == null) return none;
            try { return (mColumnsOf.Invoke(null, new object[] { iid }) as List<int>) ?? none; }
            catch (Exception) { return none; }
        }

        /// <summary>Gem-ID, die PoV an Platz col gebunden hat; null = keiner.</summary>
        public static string BoundAt(int col)
        {
            Bind();
            if (mAt == null || fBindDef == null || col < 0) return null;
            try
            {
                object b = mAt.Invoke(null, new object[] { col });   // Nullable<Bind> geboxt: null oder Bind
                return b == null ? null : fBindDef.GetValue(b) as string;
            }
            catch (Exception) { return null; }
        }

        static int Revision()
        {
            if (mRevision == null) return 0;
            try { return (int)mRevision.Invoke(null, null); }
            catch (Exception) { return 0; }
        }

        /// <summary>PoVs HotbarBinds.CellFor(state, p, item, out why): Zelle des Gems, der mit diesem Item angreift; why siehe
        /// WhyName.</summary>
        static int CellFor(object state, Player p, ItemDrop.ItemData item, out string cell)
        {
            cell = null;
            if (mCellFor == null || state == null) return 0;
            object[] args = { state, p, item, null };
            cell = mCellFor.Invoke(null, args) as string;
            return args[3] == null ? 0 : Convert.ToInt32(args[3], CultureInfo.InvariantCulture);
        }

        static bool warned;
        static void Warn(string s)
        {
            if (warned || PoVGemRowsPlugin.log == null) return;
            warned = true;
            PoVGemRowsPlugin.log.LogWarning(Tag + s);
        }

        public static void Log(string line) { if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogInfo(line); }

        // ---- Laufzeit: Diagnose ----

        static object lastWeapon;
        static int lastCol = -2, lastRev = int.MinValue;
        static string lastCell;

        /// <summary>Aus DpsMeter (Attack.OnAttackTrigger, lokaler Spieler): eine Zeile, wenn sich Waffe, Platz, Gem des Schlags
        /// oder die Binds geaendert haben.</summary>
        public static void OnAttack(Player p, ItemDrop.ItemData weapon, object node)
        {
            if (p == null || weapon == null || !Present) return;
            try
            {
                string cell = node == null ? null : Pov.CellId(Pov.NodeCell(node));
                int col = weapon.m_gridPos.y == 0 ? weapon.m_gridPos.x : -1;
                int rev = Revision();
                if (ReferenceEquals(weapon, lastWeapon) && col == lastCol && cell == lastCell && rev == lastRev) return;
                lastWeapon = weapon; lastCol = col; lastCell = cell; lastRev = rev;
                string povCell;
                int why = CellFor(Pov.StateNow(), p, weapon, out povCell);
                object gem = node == null ? null : Pov.NodeGem(node);
                string id = gem == null ? null : Pov.DefId(Pov.DefOf(gem));
                string name = weapon.m_shared == null ? null : weapon.m_shared.m_name;
                Log(AttackLine(name, col, id, cell, why, povCell, col >= 0 ? BoundAt(col) : null));
            }
            catch (Exception e) { Warn("Angriff nicht lesbar: " + e.GetBaseException().Message); }
        }

        /// <summary>Aus GemStash.FromRow/ToRow: Zeile nur fuer gebundene Gems.</summary>
        public static void OnMove(object inst, string from, string to, bool toStash)
        {
            if (inst == null || !Present) return;
            try
            {
                List<int> cols = Columns(Pov.IidOf(inst));
                if (cols.Count > 0) Log(MoveLine(Pov.DefId(Pov.DefOf(inst)), cols, from, to, toStash));
            }
            catch (Exception e) { Warn("Umzug nicht lesbar: " + e.GetBaseException().Message); }
        }

        // ---- Harmony (nur Spieler, nur Diagnose) ----

        static void ArmPostfix(object __0)
        {
            try
            {
                if (__0 == null || !Armed()) return;
                string iid = Pov.IidOf(__0), cell = null;
                object st = Pov.StateNow();
                IDictionary cells = st == null ? null : Pov.CellsOf(st);
                if (cells != null)
                    foreach (DictionaryEntry e in cells)
                        if (e.Value != null && Pov.IidOf(e.Value) == iid) { cell = e.Key as string; break; }
                Log(ArmLine(Pov.DefId(Pov.DefOf(__0)), cell, Columns(iid)));
            }
            catch (Exception e) { Warn("Auswahl nicht lesbar: " + e.GetBaseException().Message); }
        }

        static void PressPrefix(int __0, out string __state) { __state = BoundAt(__0) ?? "\u0000"; }

        static void PressPostfix(int __0, string __state)
        {
            try
            {
                string before = __state == "\u0000" ? null : __state;
                string after = BoundAt(__0);
                if (before == null && after == null && !Armed()) return;   // Taste ohne Auswahl: PoV tat nichts
                Log(PressLine(__0, before, after, null));
            }
            catch (Exception e) { Warn("Platz nicht lesbar: " + e.GetBaseException().Message); }
        }

        /// <summary>PoV mit Rechtsklick-Loesen am Sockel (7.3.0+)?</summary>
        public static bool RightClickClears { get { Bind(); return mNoUse != null; } }

        // Harmony: HotbarBindView.NoUse.Prefix() - PoVs Prefix auf InventoryGui.OnRightClickItem. Vorher: welcher Platz liegt unter
        // dem Zeiger und was ist dort gebunden; nachher: ist es noch gebunden.
        static void NoUsePrefix(out string __state)
        {
            __state = null;
            try
            {
                if (mBoundUnder == null) return;
                int col = (int)mBoundUnder.Invoke(null, null);
                string gem = col < 0 ? null : BoundAt(col);
                if (gem != null) __state = col.ToString(CultureInfo.InvariantCulture) + "|" + gem;
            }
            catch (Exception e) { Warn("Rechtsklick nicht lesbar: " + e.GetBaseException().Message); }
        }

        static void NoUsePostfix(string __state)
        {
            if (__state == null) return;
            try
            {
                int bar = __state.IndexOf('|');
                int col = int.Parse(__state.Substring(0, bar), CultureInfo.InvariantCulture);
                Log(RightClickLine(col, __state.Substring(bar + 1), BoundAt(col)));
            }
            catch (Exception e) { Warn("Rechtsklick nicht lesbar: " + e.GetBaseException().Message); }
        }

        static void FinishBindPostfix() { Log(LessonLine("Bind-Lektion", "pt.tut.bind")); }

        static void StarterFinishPostfix(string __1) { Log(LessonLine("Erste-Gems-Lektion", __1)); }

        /// <summary>Diagnose-Patches; fehlt etwas oder scheitert ein Patch, fehlt nur die Log-Zeile.</summary>
        public static int Install(Harmony h)
        {
            if (PoVGemRowsPlugin.Dedicated) return 0;
            Bind();
            if (!Present)
            {
                if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogInfo(Tag + "PoV ohne Hotbar-Binds (vor 7.1.1), keine Diagnose");
                return 0;
            }
            int n = 0;
            n += Hook(h, mArm, null, "ArmPostfix", "HotbarBindView.Arm");
            n += Hook(h, mPress, "PressPrefix", "PressPostfix", "HotbarBindView.Press");
            n += Hook(h, mFinishBind, null, "FinishBindPostfix", "GemTutorial.FinishBind");
            n += Hook(h, mStarterFinish, null, "StarterFinishPostfix", "GemStarter.Finish");
            if (mNoUse != null) n += Hook(h, mNoUse, "NoUsePrefix", "NoUsePostfix", "HotbarBindView.NoUse.Prefix");   // 2.1.3: nur PoV 7.3.0+
            if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogInfo(Tag + "PoV-Binds erkannt, " + n + " Diagnose-Patches");
            return n + HotbarSocket.Install(h);   // 2.0.6: Sockel zum Ziehen/Klicken (PoV 7.2+)
        }

        static int Hook(Harmony h, MethodInfo target, string prefix, string postfix, string name)
        {
            if (target == null)
            {
                if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogWarning(Tag + name + " fehlt, keine Log-Zeile dafuer");
                return 0;
            }
            try
            {
                h.Patch(target, prefix == null ? null : new HarmonyMethod(AccessTools.Method(typeof(HotbarBind), prefix)),
                    postfix == null ? null : new HarmonyMethod(AccessTools.Method(typeof(HotbarBind), postfix)));
                return 1;
            }
            catch (Exception e)
            {
                if (RowPatches.OfflineTest) RowPatches.OfflineSkipped.Add(name);
                else if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogWarning(Tag + "Patch auf " + name + " fehlgeschlagen, nur die Log-Zeile fehlt: " + e.GetBaseException().Message);
                return 0;
            }
        }
    }
}
