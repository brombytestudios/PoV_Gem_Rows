// PoV Gem Rows: Hinweistexte im Reihen-Fenster.
// 2.1.3 (Befund 07.12.2026, Docs\Hotbar-Sockel-Befund.md): Kopfzeile und Tooltip sagten PoVs "Right-click: take it on the cursor",
// unter Gem Rows legte der Rechtsklick aber ins Gem-Inventar; dazu Hinweise fuer PoVs Hotbar-Sockel (7.2 bis 7.4).
// 2.2.0 (PoV 7.5.1, Entscheidung des Nutzers 09.12.2026 "Rechtsklick wie PoV"): PoV 7.5.1 hat keine Hotbar-Sockel mehr (Skill-
// Buttons, jeder aktive Skill braucht einen, auch der Zweitangriff: der Hinweis "needs no hotbar socket" ist entfallen) und
// schaltet per Rechtsklick (Auren, Meta-Gems, Effekt-Eingaenge); der Linksklick nimmt einen Gem auf den Zeiger, Strg+Klick legt
// ihn in die Tasche. Unter Gem Rows: Rechtsklick schaltet wie bei PoV, auf jeden anderen Gem legt er ins Gem-Inventar; Strg+Klick
// legt ins Gem-Inventar (RowPanel.ClickRoute). Kopfzeile (PoVs gem.ui.help-short2) und Tooltip sagen das.
// Alles nur beim Spieler, alles optional: fehlt ein Mitglied in PoV, bleibt PoVs Text stehen.
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace Senfdeckel.PoVGemRows
{
    public static class RowHints
    {
        // ---- PoVs Texte (Schluessel und englischer Standard; TaskHints prueft sie je Fassung) ----
        /// <summary>Kurzhilfe der Kopfzeile bis PoV 7.4 (2.1.3) und ab 7.5.1.</summary>
        public const string PovHelpKey = "gem.ui.help-short", PovHelpText = "Right-click a gem to take it on the cursor; left-click a cell to put a gem there.";
        public const string PovHelp2Key = "gem.ui.help-short2", PovHelp2Text = "Click a gem: on the cursor. Ctrl+click: to the bag. Right-click: on / off.";
        /// <summary>Tooltip-Zeile bis PoV 7.4 (in 7.5.1 entfallen).</summary>
        public const string PovLiftKey = "gem.click.lift", PovLiftText = "Right-click: take it on the cursor";
        /// <summary>Tooltip-Zeile ab PoV 7.5.1 fuer einen ausgeschalteten, schaltbaren Gem.</summary>
        public const string PovActivateKey = "gem.click.rmb-activate", PovActivateText = "Right-click: activate";

        // ---- eigene Texte (ueber PoVs Uebersetzung, Pov.L) ----
        public const string HelpKey = "gemrows.help.short", HelpText = "Drag a gem to move it; right-click sends it from a row to the gem inventory.";
        public const string Help2Key = "gemrows.help.short2", Help2Text = "Click a gem: on the cursor. Right-click: on / off, otherwise to the gem inventory.";
        public const string OutRowKey = "gemrows.click.out", OutRowText = "Right-click: into the gem inventory";
        public const string CtrlOutKey = "gemrows.click.ctrl-out", CtrlOutText = "Ctrl+click: into the gem inventory";
        public const string Colour = "<color=#c9dca8>", ColourEnd = "</color>";

        // ---- rein (offline geprueft, TaskHints) ----

        /// <summary>Kopfzeile des Fensters: nur PoVs Kurzhilfe wird ersetzt, jeder andere Text (Gem in der Hand, Warteliste,
        /// Freischalten) bleibt. povHelp = PoVs Text in der Sprache des Spielers.</summary>
        public static string Banner(string shown, string povHelp, string ours)
        {
            if (string.IsNullOrEmpty(shown) || string.IsNullOrEmpty(povHelp) || string.IsNullOrEmpty(ours)) return shown;
            return shown == povHelp ? ours : shown;
        }

        /// <summary>Ersetzt in den Tooltip-Zeilen PoVs Rechtsklick-Text durch unseren (PoV bis 7.4); Farbe und Rest der Zeile
        /// bleiben. Rueckgabe: Zahl der geaenderten Zeilen.</summary>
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

        /// <summary>2.2.0: unsere Tooltip-Zeile fuer einen Gem in einer Reihe oder im Aura-Bereich unter PoV mit Rechtsklick-
        /// Schalter (switches): schaltbar (kind != null) -> "Ctrl+click: into the gem inventory" (den Rechtsklick nennt PoV
        /// selbst), sonst "Right-click: into the gem inventory". Ohne Schalter (PoV bis 7.4) null: dort ersetzt ReplaceLift.</summary>
        public static string TipLine(bool switches, string kind, Func<string, string, string> translate)
        {
            if (!switches) return null;
            return kind != null ? Tr(translate, CtrlOutKey, CtrlOutText) : Tr(translate, OutRowKey, OutRowText);
        }

        /// <summary>Haengt die Zeile (in PoVs Farbe fuer Klick-Hinweise) einmal an; true = angehaengt.</summary>
        public static bool AddTip(IList<string> rows, string line)
        {
            if (rows == null || string.IsNullOrEmpty(line)) return false;
            return InsertBefore(rows, null, Colour + line + ColourEnd);
        }

        static string Tr(Func<string, string, string> translate, string key, string english)
        {
            if (translate == null) return english;
            try { return translate(key, english) ?? english; }
            catch (Exception) { return english; }
        }

        /// <summary>Kurzhilfe, die zu PoV passt: mit Rechtsklick-Schalter (7.5.1) PoVs help-short2 gegen unsere 2.2.0-Zeile, sonst
        /// wie 2.1.3. Rueckgabe: (PoVs Schluessel, PoVs Text, unser Schluessel, unser Text).</summary>
        public static string[] HelpPair(bool switches)
        {
            return switches ? new[] { PovHelp2Key, PovHelp2Text, Help2Key, Help2Text } : new[] { PovHelpKey, PovHelpText, HelpKey, HelpText };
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
                string[] h = HelpPair(Pov.HasSwitch);   // 2.2.0: PoV 7.5.1 hat eine neue Kurzhilfe
                string now = text.text, next = Banner(now, Pov.L(h[0], h[1]), Pov.L(h[2], h[3]));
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

        /// <summary>Tooltip eines Gems in einer Reihen- oder Aura-Zelle: was Rechtsklick und Strg+Klick hier tun. Bis PoV 7.4 ersetzt
        /// die Zeile PoVs "Right-click: take it on the cursor"; ab 7.5.1 kommt sie dazu (PoV nennt nur "Right-click: activate").</summary>
        static void BoardRowsPostfix(List<string> __0, string __1)
        {
            try
            {
                if (__0 == null || __1 == null || Rows.LegacyMode || PoVGemRowsPlugin.Dedicated || !Rows.IsBoardCell(__1)) return;
                if (!Pov.HasSwitch) { ReplaceLift(__0, Pov.L(PovLiftKey, PovLiftText), Pov.L(OutRowKey, OutRowText)); return; }
                object st = Pov.StateNow();
                if (st == null || Pov.At(st, __1) == null) return;
                AddTip(__0, TipLine(true, Pov.SwitchKind(__1), Pov.L));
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
