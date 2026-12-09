// PoV Gem Rows 2.2.0 (PoV 7.5.1): PoVs Skill-Buttons im Reihen-Fenster.
// PoV 7.5.1 ersetzt die Hotbar-Binds und -Sockel (7.1.1 bis 7.4) durch drei Skill-Buttons (SkillButtonsView.ButtonCell,
// "Attack", "Alternative attack", "Right mouse button") ueber dem Hex-Board. Jeder aktive Skill braucht einen Button. Gebunden wird
// per Klick auf den Button (Liste aus SkillButtonsView.Choices: alle offenen Board-Zellen, ueber den Reihen-Transpiler unsere
// Reihen) oder per Ziehen eines Gems auf den Button (ButtonCell.OnDrop -> CanTake -> Put -> Choose); gespeichert wird nach Iid.
// Gem Rows dazu:
// - Platz (Entscheidung des Nutzers 09.12.2026 "Eigener Platz"): die Buttons haengen im Board in einer eigenen Zeile zwischen
//   Aura-Bereich und Gem-Inventar, rechts neben dessen Ueberschrift (RowLayout.Fit: ButtonsTop/ButtonSide, RowPanel.PlaceButtons).
//   Nicht ueber den Reihen und nicht ueber der Freischalt-Leiste; die Hoehe dafuer kommt aus dem Gem-Inventar, nicht aus den Reihen.
// - Gems im Gem-Inventar wirken nicht und gehen nicht auf einen Button: CanTake ist fuer sie false (PoV laesst den Gem dann liegen),
//   beim Loslassen oder Ablegen auf dem Button liest der Spieler "erst in eine Reihe legen".
// - Ein verliehener Gem (home:) auf einem Button sucht bei PoV die erste freie offene Board-Zelle; unter Gem Rows nur unter den
//   Haupt-Sockeln (sonst laege ein Skill in einem Support-Sockel oder im Aura-Bereich, RowRules lehnte ab). Gilt fuer Put und den
//   Strg-Klick auf einen verliehenen Gem (GemBoardPanel.Click).
// - Legt man einen gebundenen Gem ins Gem-Inventar, bleibt die Bindung (PoV zeigt den Button als wartend); der Spieler liest einmal,
//   dass der Gem erst in einer Reihe wieder wirkt.
// Alles nur beim Spieler, alles optional: fehlt ein Mitglied (PoV vor 7.5), tut dieser Teil nichts.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace Senfdeckel.PoVGemRows
{
    public static class Buttons
    {
        public const string Tag = "Skill-Buttons: ";
        public const string StashKey = "gemrows.refuse.button-stash", StashText = "Only a gem in a row works on a skill button: place it in a row first";
        public const string WaitKey = "gemrows.button.waits", WaitText = "{0} is on {1}: it works again once it is back in a row";

        // ---- rein (offline geprueft) ----

        /// <summary>Darf der getragene Gem (Zelle) auf einen Button? Gem-Inventar-Plaetze nie (nicht im Board).</summary>
        public static bool CarryAllowed(string carried) { return carried == null || !RowPanel.IsStash(carried); }

        /// <summary>Zellen fuer PoVs Suche nach einer freien Zelle fuer einen verliehenen Skill-Gem: nur die Haupt-Sockel, Reihe 1
        /// bis 8. Waehrend des Umzugs (LegacyMode) PoVs Original.</summary>
        public static Array MainCells()
        {
            if (Rows.LegacyMode) return Pov.OriginalCells();
            if (mainCells != null) return mainCells;
            Array a = Array.CreateInstance(Pov.CellType, Rows.RowCount);
            for (int r = 0; r < Rows.RowCount; r++) a.SetValue(Rows.RowCell(r, 0), r);
            mainCells = a;
            return a;
        }
        static Array mainCells;

        /// <summary>Text, wenn ein gebundener Gem ins Gem-Inventar geht. names = PoVs Namen der Buttons.</summary>
        public static string WaitLine(string gem, IList<string> names, Func<string, string, string> translate)
        {
            if (names == null || names.Count == 0) return null;
            string fmt = WaitText;
            if (translate != null) { try { fmt = translate(WaitKey, WaitText) ?? WaitText; } catch (Exception) { fmt = WaitText; } }
            string list = string.Join(", ", new List<string>(names).ToArray());
            try { return string.Format(fmt, string.IsNullOrEmpty(gem) ? "This gem" : gem, list); }
            catch (FormatException) { return string.Format(WaitText, string.IsNullOrEmpty(gem) ? "This gem" : gem, list); }
        }

        /// <summary>Ersetzt in einer PoV-Methode die Zellen der freien-Zelle-Suche (Rows.CellsNow nach dem Reihen-Transpiler bzw.
        /// GemBoard.Cells) durch MainCells.</summary>
        public static IEnumerable<CodeInstruction> MainTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo now = AccessTools.Method(typeof(Rows), "CellsNow"), mine = AccessTools.Method(typeof(Buttons), "MainCells");
            FieldInfo cells = Pov.GemBoardType == null ? null : AccessTools.Field(Pov.GemBoardType, "Cells");
            foreach (CodeInstruction ci in instructions)
            {
                if (ci.opcode == OpCodes.Call && Equals(ci.operand, now)) { ci.operand = mine; MainSites++; yield return ci; }
                else if (cells != null && ci.opcode == OpCodes.Ldsfld && Equals(ci.operand, cells))
                {
                    var c = new CodeInstruction(OpCodes.Call, mine);
                    c.labels.AddRange(ci.labels);
                    c.blocks.AddRange(ci.blocks);
                    MainSites++;
                    yield return c;
                    yield return new CodeInstruction(OpCodes.Castclass, Pov.CellArrayType);
                }
                else yield return ci;
            }
        }

        /// <summary>Ersetzte Stellen (Log beim Start; erwartet 1 in Put und 1 in GemBoardPanel.Click).</summary>
        public static int MainSites;

        // ---- Bindung an PoV 7.5.1 (optional) ----

        /// <summary>Namen fuer den Offline-Test: Typ, Methode, Rueckgabe, Parameter.</summary>
        public static readonly string[][] Members =
        {
            new[] { "PassiveTree.Gems.SkillButtonsView", "Put", "System.Void", "System.Int32" },
            new[] { "PassiveTree.Gems.SkillButtonsView", "get_CanTake", "System.Boolean" },
            new[] { "PassiveTree.Gems.SkillButtonsView", "get_Carried", "System.String" },
            new[] { "PassiveTree.Gems.SkillButtonsView/ButtonCell", "OnDrop", "System.Void", "UnityEngine.EventSystems.PointerEventData" },
            new[] { "PassiveTree.Gems.SkillButtonsView/ButtonCell", "Place", "System.Void", "System.Single", "System.Single", "System.Single", "System.Single" },
            new[] { "PassiveTree.Gems.SkillButtons", "ButtonsOf", "System.Collections.Generic.List`1<System.Int32>", "System.String" },
            new[] { "PassiveTree.Gems.SkillButtons", "ButtonName", "System.String", "System.Int32" },
        };

        static bool bound;
        static MethodInfo mPut, mCanTake, mCarried, mOnDrop, mPlace, mButtonsOf, mButtonName, mClick;
        static FieldInfo fButtons, fCaption;
        public static Type ViewType, CellViewType;

        public static void Bind()
        {
            if (bound) return;
            bound = true;
            ViewType = AccessTools.TypeByName("PassiveTree.Gems.SkillButtonsView");
            CellViewType = AccessTools.TypeByName("PassiveTree.Gems.SkillButtonsView+ButtonCell");
            Type sb = AccessTools.TypeByName("PassiveTree.Gems.SkillButtons");
            if (ViewType == null || CellViewType == null || sb == null) return;
            mPut = AccessTools.Method(ViewType, "Put", new[] { typeof(int) });
            mCanTake = AccessTools.PropertyGetter(ViewType, "CanTake");
            mCarried = AccessTools.PropertyGetter(ViewType, "Carried");
            mOnDrop = AccessTools.Method(CellViewType, "OnDrop");
            mPlace = AccessTools.Method(CellViewType, "Place", new[] { typeof(float), typeof(float), typeof(float), typeof(float) });
            fCaption = AccessTools.Field(CellViewType, "caption");
            mButtonsOf = AccessTools.Method(sb, "ButtonsOf", new[] { typeof(string) });
            mButtonName = AccessTools.Method(sb, "ButtonName", new[] { typeof(int) });
            fButtons = Pov.PanelType == null ? null : AccessTools.Field(Pov.PanelType, "buttons");
            mClick = Pov.PanelType == null ? null : AccessTools.Method(Pov.PanelType, "Click");
        }

        /// <summary>PoV mit Skill-Buttons (7.5.1)?</summary>
        public static bool Present { get { Bind(); return mPut != null && mCanTake != null && mCarried != null && fButtons != null; } }

        /// <summary>PoVs Buttons eines Fensters (leer ohne).</summary>
        public static UnityEngine.Component[] Of(object panel)
        {
            if (!Present || panel == null) return new UnityEngine.Component[0];
            var a = fButtons.GetValue(panel) as Array;
            if (a == null) return new UnityEngine.Component[0];
            var res = new List<UnityEngine.Component>();
            foreach (object o in a) { var c = o as UnityEngine.Component; if (c != null) res.Add(c); }
            return res.ToArray();
        }

        /// <summary>Button an (x, y) im Board (obere linke Ecke, Board-Einheiten), Seite side, Beschriftung captionW breit.</summary>
        public static void Place(UnityEngine.Component button, float x, float y, float side, float captionW)
        {
            if (button == null || mPlace == null) return;
            mPlace.Invoke(button, new object[] { x, y, side, captionW });
            // PoVs Beschriftung (12 pt) ist fuer 70 + Seite gedacht; schmaler verkleinert TMP die Schrift statt abzuschneiden
            var cap = fCaption == null ? null : fCaption.GetValue(button) as TMPro.TMP_Text;
            if (cap != null && !cap.enableAutoSizing)
            {
                cap.fontSizeMax = cap.fontSize > 0f ? cap.fontSize : 12f;
                cap.fontSizeMin = 8f;
                cap.enableAutoSizing = true;
                cap.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            }
        }

        static string Carried()
        {
            try { return mCarried == null ? null : (string)mCarried.Invoke(null, null); }
            catch (Exception) { return null; }
        }

        static void CanTakePostfix(ref bool __result)
        {
            if (__result && !CarryAllowed(Carried())) __result = false;
        }

        static void Refuse()
        {
            Pov.Refuse(Pov.L(StashKey, StashText));
            Log(Tag + "Gem aus dem Gem-Inventar (" + Carried() + ") nicht gebunden: erst in eine Reihe legen");
        }

        // ButtonCell.OnDrop laeuft vor PoVs Ende des Ziehens: fuer einen Gem aus dem Gem-Inventar ist CanTake false, PoV beendet nur
        // das Ziehen (der Gem bleibt liegen) - hier kommt die Meldung dazu.
        static void OnDropPrefix()
        {
            try { if (!CarryAllowed(Carried())) Refuse(); }
            catch (Exception e) { Warn("Button nicht lesbar: " + e.GetBaseException().Message); }
        }

        static bool PutPrefix(int __0)
        {
            try
            {
                if (CarryAllowed(Carried())) return true;
                Refuse();
                return false;
            }
            catch (Exception e) { Warn("Button nicht lesbar: " + e.GetBaseException().Message); return true; }
        }

        static readonly HashSet<string> told = new HashSet<string>();

        /// <summary>Nach dem Umzug eines Gems ins Gem-Inventar (GemStash.FromRow/ToRow): ist er an einen Button gebunden, liest
        /// der Spieler einmal je Gem, dass er erst in einer Reihe wieder wirkt.</summary>
        public static void OnStashed(object inst)
        {
            try
            {
                if (inst == null || !Present || mButtonsOf == null || mButtonName == null || PoVGemRowsPlugin.Dedicated) return;
                string iid = Pov.IidOf(inst);
                var ks = mButtonsOf.Invoke(null, new object[] { iid }) as IList;
                if (ks == null || ks.Count == 0) return;
                var names = new List<string>();
                foreach (object k in ks) names.Add((string)mButtonName.Invoke(null, new[] { k }));
                string gem = Pov.DefName(Pov.DefOf(inst));
                Log(Tag + Pov.DefId(Pov.DefOf(inst)) + " (gebunden an " + string.Join(", ", names.ToArray()) + ") liegt jetzt im Gem-Inventar und wirkt nicht");
                if (!told.Add(iid)) return;
                Pov.Refuse(WaitLine(gem, names, Pov.L));
            }
            catch (Exception e) { Warn("Bindung nicht lesbar: " + e.GetBaseException().Message); }
        }

        public static void Log(string s) { if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogInfo(s); }

        static bool warned;
        static void Warn(string s)
        {
            if (warned || PoVGemRowsPlugin.log == null) return;
            warned = true;
            PoVGemRowsPlugin.log.LogWarning(Tag + s);
        }

        /// <summary>Patches fuer PoVs Skill-Buttons (7.5.1); fehlt etwas oder scheitert ein Patch, fehlt nur dieser Teil.</summary>
        public static int Install(Harmony h)
        {
            if (PoVGemRowsPlugin.Dedicated) return 0;
            Bind();
            if (!Present)
            {
                if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogInfo(Tag + "PoV ohne Skill-Buttons (vor 7.5), nichts zu tun");
                return 0;
            }
            int n = 0;
            n += Hook(h, mCanTake, null, "CanTakePostfix", null, "SkillButtonsView.CanTake");
            n += Hook(h, mPut, "PutPrefix", null, null, "SkillButtonsView.Put");
            n += Hook(h, mOnDrop, "OnDropPrefix", null, null, "ButtonCell.OnDrop");
            int before = MainSites;
            n += Hook(h, mPut, null, null, "MainTranspiler", "SkillButtonsView.Put (Haupt-Sockel)");
            n += Hook(h, mClick, null, null, "MainTranspiler", "GemBoardPanel.Click (Strg-Klick, Haupt-Sockel)");
            if (PoVGemRowsPlugin.log != null)
                PoVGemRowsPlugin.log.LogInfo(Tag + "PoV-Skill-Buttons (7.5) erkannt, " + n + " Patches, Haupt-Sockel-Stellen " + (MainSites - before));
            return n;
        }

        static int Hook(Harmony h, MethodInfo target, string prefix, string postfix, string transpiler, string name)
        {
            if (target == null)
            {
                if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogWarning(Tag + name + " fehlt");
                return 0;
            }
            try
            {
                Func<string, HarmonyMethod> hm = s => s == null ? null : new HarmonyMethod(AccessTools.Method(typeof(Buttons), s));
                HarmonyMethod tr = hm(transpiler);
                if (tr != null) tr.priority = Priority.Last;   // nach Rows.RowsTranspiler
                h.Patch(target, hm(prefix), hm(postfix), tr);
                return 1;
            }
            catch (Exception e)
            {
                if (RowPatches.OfflineTest) RowPatches.OfflineSkipped.Add(name);
                else if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogWarning(Tag + "Patch auf " + name + " fehlgeschlagen: " + e.GetBaseException().Message);
                return 0;
            }
        }
    }
}
