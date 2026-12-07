// PoV Gem Rows 2.1.3 (Befund 07.12.2026, Docs\Hotbar-Sockel-Befund.md): Hinweistexte im Reihen-Fenster und die Meldung am
// Hotbar-Sockel.
// Anlass: Ein Mitspieler wollte Fan of Knives in einen Hotbar-Sockel legen; danach war der Gem nicht mehr aktiv.
// - PoVs Texte im Fenster stimmen unter Gem Rows nicht: die Kopfzeile sagt "Right-click a gem to take it on the cursor", der
//   Tooltip "Right-click: take it on the cursor". Unter Gem Rows legt der Rechtsklick einen Gem aus einer Reihe ins Gem-Inventar
//   (seit 1.0, RowPanel.Click). Beide Texte werden ersetzt; verliehene Gems unter dem Board (home:) behalten PoVs Text, dort gilt
//   PoVs Weg.
// - In einen Hotbar-Sockel gehen nur Gems, die den Erstangriff ersetzen (PoVs HotbarBinds.Bindable: OnButton, Replaces == Attack,
//   keine Aura). Skills auf einer anderen Taste (Zweitangriff wie Fan of Knives, Block, Sprint mit Block, Hotbar-Taste der Waffe)
//   brauchen keinen Sockel: sie liegen in einer Reihe und loesen mit ihrer Taste und der passenden Waffe aus. Ihr Tooltip sagt das
//   jetzt mit PoVs Wort fuer die Taste ("Alternative attack: needs no hotbar socket"), und wer so einen Gem auf einen Sockel zieht
//   (HotbarSocket.ReleasedOnSocket, HotbarSocket.OnDropPostfix) oder ihn in der Reihe anklickt, um ihn zu binden (OnRowClick: PoV
//   waehlt nur bindbare Gems zum Binden aus), bekommt die Meldung "Fan of Knives is used with: Alternative attack. It needs no
//   hotbar socket".
// Alles nur beim Spieler, alles optional: fehlt ein Mitglied in PoV, bleibt PoVs Text stehen.
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace Senfdeckel.PoVGemRows
{
    public static class RowHints
    {
        // ---- PoVs Texte (Schluessel und englischer Standard, wie in PoV 7.0.2 bis 7.3.0; TaskHints prueft sie je Fassung) ----
        public const string PovHelpKey = "gem.ui.help-short", PovHelpText = "Right-click a gem to take it on the cursor; left-click a cell to put a gem there.";
        public const string PovLiftKey = "gem.click.lift", PovLiftText = "Right-click: take it on the cursor";
        public const string PovNotSkillKey = "gem.bind.not-skill", PovNotSkillText = "Only an attack skill's gem goes into a hotbar socket";

        // ---- eigene Texte (ueber PoVs Uebersetzung, Pov.L) ----
        public const string HelpKey = "gemrows.help.short", HelpText = "Drag a gem to move it; right-click sends it from a row to the gem inventory.";
        public const string OutRowKey = "gemrows.click.out", OutRowText = "Right-click: into the gem inventory";
        // Skill auf einer anderen Taste als dem Erstangriff: {0} = PoVs Wort fuer die Taste ("Alternative attack", "Block", ...)
        public const string KeyTipKey = "gemrows.tip.key-skill", KeyTipText = "{0}: needs no hotbar socket";
        public const string RefuseKeyKey = "gemrows.refuse.socket-key", RefuseKeyText = "{0} is used with: {1}. It needs no hotbar socket";
        public const string StashKey = "gemrows.refuse.socket-stash", StashText = "Only a gem in a row goes into a hotbar socket: place it in a row first";
        const string NoName = "This gem";

        /// <summary>Warum ein Gem nicht in einen Hotbar-Sockel geht: KindOk = er geht (bindbar).</summary>
        public const int KindOk = 0, KindStash = 1, KindKey = 2, KindNoSkill = 3;

        // PoVs ActionSlot: None 0, Attack 1, AltAttack 2, BlockSprint 3, BlockAlt 4, HotbarKey 5, Block 6 (TaskHints prueft die Werte)
        const int SlotAttack = 1, SlotAltAttack = 2, SlotBlock = 6;

        /// <summary>PoVs Schluessel und englische Standardtexte fuer die Taste eines Skills (GemTechniques.SlotWord), Index =
        /// ActionSlot. TaskHints vergleicht sie je Fassung mit PoV.</summary>
        public static readonly string[] SlotKeys = { null, "gem.slot.attack", "gem.slot.alt-attack", "gem.slot.block-sprint", "gem.slot.block-alt", "gem.slot.hotbar-key", "gem.slot.block" };
        public static readonly string[] SlotTexts = { null, "Attack", "Alternative attack", "Sprint with the block raised", "Alternative attack with the block held", "The weapon's hotbar key", "Block" };

        // ---- rein (offline geprueft, TaskHints) ----

        /// <summary>Kopfzeile des Fensters: nur PoVs Kurzhilfe wird ersetzt, jeder andere Text (Bind-Auswahl, Gem in der Hand,
        /// Freischalten) bleibt. povHelp = PoVs Text in der Sprache des Spielers.</summary>
        public static string Banner(string shown, string povHelp, string ours)
        {
            if (string.IsNullOrEmpty(shown) || string.IsNullOrEmpty(povHelp) || string.IsNullOrEmpty(ours)) return shown;
            return shown == povHelp ? ours : shown;
        }

        /// <summary>Ersetzt in den Tooltip-Zeilen PoVs Rechtsklick-Text durch unseren; Farbe und Rest der Zeile bleiben.
        /// Rueckgabe: Zahl der geaenderten Zeilen.</summary>
        public static int ReplaceLift(IList<string> rows, string povLift, string ours)
        {
            if (rows == null || string.IsNullOrEmpty(povLift) || string.IsNullOrEmpty(ours)) return 0;
            int n = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                string r = rows[i];
                int at = r == null ? -1 : r.IndexOf(povLift, StringComparison.Ordinal);
                if (at < 0) continue;
                rows[i] = r.Substring(0, at) + ours + r.Substring(at + povLift.Length);
                n++;
            }
            return n;
        }

        /// <summary>Fuegt row vor der Zeile before ein (fehlt sie: ans Ende). Steht row schon da, geschieht nichts.</summary>
        public static bool InsertBefore(IList<string> rows, string before, string row)
        {
            if (rows == null || string.IsNullOrEmpty(row) || rows.Contains(row)) return false;
            int at = before == null ? -1 : rows.IndexOf(before);
            if (at < 0) rows.Add(row); else rows.Insert(at, row);
            return true;
        }

        /// <summary>Skill auf einer anderen Taste als dem Erstangriff (ActionSlot AltAttack bis Block): Zweitangriff, Block,
        /// Sprint mit Block, Hotbar-Taste der Waffe. Er loest dort aus und braucht keinen Hotbar-Sockel.</summary>
        public static bool IsKeySkill(bool onButton, int replaces) { return onButton && replaces >= SlotAltAttack && replaces <= SlotBlock; }

        /// <summary>Wie PoVs HotbarBinds.Bindable (OnButton, Replaces == Attack, keine Aura), mit dem Grund fuer die Ablehnung.
        /// stash = der Gem liegt im Gem-Inventar (nicht im Board).</summary>
        public static int SocketKind(bool stash, bool onButton, int replaces, bool aura)
        {
            if (stash) return KindStash;
            if (onButton && replaces == SlotAttack && !aura) return KindOk;
            return IsKeySkill(onButton, replaces) ? KindKey : KindNoSkill;
        }

        static string Tr(Func<string, string, string> translate, string key, string english)
        {
            if (translate == null) return english;
            try { return translate(key, english) ?? english; }
            catch (Exception) { return english; }
        }

        /// <summary>PoVs Wort fuer die Taste ("Alternative attack", "Block", ...) in der Sprache des Spielers; null = keine
        /// andere Taste als der Erstangriff.</summary>
        public static string SlotWord(int replaces, Func<string, string, string> translate)
        {
            if (replaces < SlotAltAttack || replaces > SlotBlock) return null;
            return Tr(translate, SlotKeys[replaces], SlotTexts[replaces]);
        }

        /// <summary>Tooltip-Zeile eines Skills auf einer anderen Taste: "Alternative attack: needs no hotbar socket".</summary>
        public static string KeyTip(int replaces, Func<string, string, string> translate)
        {
            string word = SlotWord(replaces, translate);
            if (word == null) return null;
            try { return string.Format(Tr(translate, KeyTipKey, KeyTipText), word); }
            catch (FormatException) { return string.Format(KeyTipText, word); }
        }

        /// <summary>Meldung fuer den Spieler; null = keine (der Gem geht in den Sockel). replaces = PoVs ActionSlot des Gems
        /// (nur fuer KindKey), translate = PoVs L.Id.</summary>
        public static string SocketRefusal(int kind, string gemName, int replaces, Func<string, string, string> translate)
        {
            switch (kind)
            {
                case KindStash: return Tr(translate, StashKey, StashText);
                case KindNoSkill: return Tr(translate, PovNotSkillKey, PovNotSkillText);
                case KindKey:
                    string name = string.IsNullOrEmpty(gemName) ? NoName : gemName;
                    string word = SlotWord(replaces, translate) ?? SlotTexts[SlotAltAttack];
                    try { return string.Format(Tr(translate, RefuseKeyKey, RefuseKeyText), name, word); }
                    catch (FormatException) { return string.Format(RefuseKeyText, name, word); }
                default: return null;
            }
        }

        /// <summary>Linksklick auf einen Gem in einer Reihe: PoV waehlt einen bindbaren Gem zum Binden aus, bei jedem anderen
        /// geschieht nichts. Fuer einen Skill auf einer anderen Taste kommt dann der Hinweis - aber nur, wenn der Klick sonst
        /// nichts bedeutet (nichts in der Hand, keine Bind-Auswahl, kein Freischalten) und nicht zweimal kurz hintereinander
        /// fuer dieselbe Zelle.</summary>
        public static bool ClickNote(int kind, bool left, bool sockets, bool busy, string cell, string lastCell, float now, float lastTime, float pause)
        {
            if (kind != KindKey || !left || !sockets || busy || cell == null) return false;
            return cell != lastCell || now - lastTime >= pause || now < lastTime;
        }

        // ---- Bindung an PoV (optional) ----

        /// <summary>Art der Ablehnung fuer eine echte GemDef; def == null oder nicht lesbar = kein Angriffs-Skill.</summary>
        public static int KindOf(bool stash, object def)
        {
            if (stash) return KindStash;
            if (def == null) return KindNoSkill;
            try { return SocketKind(false, Pov.OnButton(def), Pov.ReplacesOf(def), Pov.RoleOf(def) == Pov.RoleAura); }
            catch (Exception) { return KindNoSkill; }
        }

        static int ReplacesOrNone(object def)
        {
            if (def == null) return 0;
            try { return Pov.ReplacesOf(def); }
            catch (Exception) { return 0; }
        }

        /// <summary>Meldung fuer den Gem in einer Zelle (Reihe oder Gem-Inventar); null = keine.</summary>
        public static string RefusalFor(int kind, object def)
        {
            return SocketRefusal(kind, def == null ? null : Pov.DefName(def), ReplacesOrNone(def), Pov.L);
        }

        const float ClickPause = 20f;   // die Meldung steht einige Sekunden; wer den Gem gleich noch einmal anklickt, hat sie eben gelesen
        static string noteCell;
        static float noteTime = -100f;

        /// <summary>Nach einem Linksklick auf eine offene Reihen-Zelle (RowPanel.Click, PoVs Click laeuft danach wie immer):
        /// Hinweis fuer einen Skill auf einer anderen Taste. busy = der Klick bedeutet gerade etwas anderes.</summary>
        public static void OnRowClick(string cell, bool left, bool busy)
        {
            try
            {
                if (!left || busy || cell == null || !Rows.IsRowCell(cell) || !HotbarSocket.ReleaseReady) return;
                object st = Pov.StateNow();
                object inst = st == null ? null : Pov.At(st, cell);
                object def = inst == null ? null : Pov.DefOf(inst);
                if (def == null) return;
                int kind = KindOf(false, def);
                float now = UnityEngine.Time.unscaledTime;
                if (!ClickNote(kind, left, true, busy, cell, noteCell, now, noteTime, ClickPause)) return;
                noteCell = cell; noteTime = now;
                Pov.Refuse(RefusalFor(kind, def));
                HotbarBind.Log(HotbarBind.Tag + "Klick auf " + Pov.DefId(def) + " in " + cell + ": Skill auf einer anderen Taste (ActionSlot " + ReplacesOrNone(def) + "), braucht keinen Sockel");
            }
            catch (Exception e) { Warn("Klick nicht lesbar: " + e.GetBaseException().Message); }
        }

        static bool bannerBound;
        static FieldInfo fBanner;

        /// <summary>Nach PoVs Refresh: steht in der Kopfzeile PoVs Kurzhilfe, kommt unser Text hinein.</summary>
        public static void FixBanner(object panel)
        {
            if (panel == null) return;
            try
            {
                if (!bannerBound) { bannerBound = true; fBanner = AccessTools.Field(Pov.PanelType, "banner"); }
                if (fBanner == null) return;
                var text = fBanner.GetValue(panel) as TMPro.TMP_Text;
                if (text == null) return;
                string now = text.text, next = Banner(now, Pov.L(PovHelpKey, PovHelpText), Pov.L(HelpKey, HelpText));
                if (!ReferenceEquals(now, next)) text.text = next;
            }
            catch (Exception e) { Warn("Kopfzeile nicht lesbar: " + e.GetBaseException().Message); }
        }

        /// <summary>PoVs GemText.BoardRows(List&lt;string&gt;, string): die Zeilen im Tooltip eines Gems auf dem Board. null = nicht
        /// eindeutig gefunden.</summary>
        public static MethodInfo BoardRowsTarget()
        {
            Type t = AccessTools.TypeByName("PassiveTree.Gems.GemText");
            if (t == null) return null;
            MethodInfo hit = null;
            foreach (MethodInfo m in t.GetMethods(Pov.S | BindingFlags.DeclaredOnly))
            {
                if (m.Name != "BoardRows") continue;
                ParameterInfo[] p;
                try { p = m.GetParameters(); }
                catch (Exception) { continue; }
                if (p.Length != 2 || p[0].ParameterType != typeof(List<string>) || p[1].ParameterType != typeof(string)) continue;
                if (hit != null) return null;
                hit = m;
            }
            return hit;
        }

        /// <summary>Tooltip eines Gems in einer Reihen- oder Aura-Zelle: Rechtsklick-Zeile wie Gem Rows es tut, und bei Skills des
        /// Zweitangriffs der Hinweis, dass sie keinen Hotbar-Sockel brauchen.</summary>
        static void BoardRowsPostfix(List<string> __0, string __1)
        {
            try
            {
                if (__0 == null || __1 == null || Rows.LegacyMode || PoVGemRowsPlugin.Dedicated || !Rows.IsBoardCell(__1)) return;
                string ours = Pov.L(OutRowKey, OutRowText);
                ReplaceLift(__0, Pov.L(PovLiftKey, PovLiftText), ours);
                object st = Pov.StateNow();
                object def = st == null ? null : Pov.DefOf(Pov.At(st, __1));
                if (def == null || KindOf(false, def) != KindKey) return;
                string tip = KeyTip(ReplacesOrNone(def), Pov.L);
                if (tip == null) return;
                const string colour = "<color=#c9dca8>", end = "</color>";
                InsertBefore(__0, colour + ours + end, colour + tip + end);
            }
            catch (Exception e) { Warn("Tooltip nicht lesbar: " + e.GetBaseException().Message); }
        }

        // ---- PoVs Gem-Karte (7.3.0+): keine Kapazitaets-Zeile ----
        // GemText.Card(ItemData) fuellt GemCard.Capacity mit "Capacity N" bzw. "Capacity N per link"; ItemTooltip.GemBody schreibt
        // das unten links auf die Karte. Unter Gem Rows gibt es keine Kapazitaet (RowRules.ResolvePrefix rechnet mit unendlich,
        // die Kopfzeile des Fensters zeigt sie seit 1.0 nicht): die Zeile nennte Kosten, die nichts kosten. Sie bleibt leer.

        static FieldInfo fCardCapacity;

        /// <summary>PoVs GemText.Card: genau eine statische Methode dieses Namens, deren Ergebnis ein Textfeld "Capacity" traegt.
        /// null = PoV ohne Gem-Karte (vor 7.3.0) oder nicht eindeutig. capacity = das Feld der Karte.</summary>
        public static MethodInfo CardTarget(out FieldInfo capacity)
        {
            capacity = null;
            Type t = AccessTools.TypeByName("PassiveTree.Gems.GemText");
            if (t == null) return null;
            MethodInfo hit = null;
            foreach (MethodInfo m in t.GetMethods(Pov.S | BindingFlags.DeclaredOnly))
            {
                if (m.Name != "Card") continue;
                if (hit != null) return null;
                hit = m;
            }
            if (hit == null || hit.ReturnType == null || !hit.ReturnType.IsClass) return null;
            FieldInfo f = hit.ReturnType.GetField("Capacity", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f == null || f.FieldType != typeof(string)) return null;
            capacity = f;
            return hit;
        }

        /// <summary>Leert die Kapazitaets-Zeile einer Karte (leerer Text, nicht null: PoVs Zeile liest ihn ohne Pruefung).
        /// true = geaendert.</summary>
        public static bool ClearCapacity(object card, FieldInfo capacity)
        {
            if (card == null || capacity == null) return false;
            if (string.IsNullOrEmpty(capacity.GetValue(card) as string)) return false;
            capacity.SetValue(card, "");
            return true;
        }

        static void CardPostfix(object __result)
        {
            try { if (!Rows.LegacyMode) ClearCapacity(__result, fCardCapacity); }
            catch (Exception e) { Warn("Gem-Karte nicht lesbar: " + e.GetBaseException().Message); }
        }

        static bool warned;
        static void Warn(string s)
        {
            if (warned || PoVGemRowsPlugin.log == null) return;
            warned = true;
            PoVGemRowsPlugin.log.LogWarning("Hinweistexte: " + s);
        }

        /// <summary>Patches auf GemText.BoardRows und (PoV 7.3.0+) GemText.Card; fehlt ein Ziel oder scheitert der Patch, bleibt
        /// dort nur PoVs Text stehen. Rueckgabe: Zahl.</summary>
        public static int Install(Harmony h)
        {
            if (PoVGemRowsPlugin.Dedicated) return 0;
            int n = 0;
            MethodInfo target = BoardRowsTarget();
            if (target == null)
            {
                if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogWarning("Hinweistexte: GemText.BoardRows fehlt, PoVs Tooltip-Text bleibt");
            }
            else n += Hook(h, target, "BoardRowsPostfix", "GemText.BoardRows");
            MethodInfo card = CardTarget(out fCardCapacity);
            if (card != null) n += Hook(h, card, "CardPostfix", "GemText.Card");   // vor 7.3.0 gibt es die Karte nicht: kein Hinweis noetig
            return n;
        }

        static int Hook(Harmony h, MethodInfo target, string postfix, string name)
        {
            try
            {
                h.Patch(target, null, new HarmonyMethod(AccessTools.Method(typeof(RowHints), postfix)));
                return 1;
            }
            catch (Exception e)
            {
                if (RowPatches.OfflineTest) RowPatches.OfflineSkipped.Add(name);
                else if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogWarning("Hinweistexte: Patch auf " + name + " fehlgeschlagen, PoVs Text bleibt: " + e.GetBaseException().Message);
                return 0;
            }
        }
    }
}
