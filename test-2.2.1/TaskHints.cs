// Hinweistexte im Reihen-Fenster.
// 2.1.3 (Befund 07.12.2026, Docs\Hotbar-Sockel-Befund.md): PoVs Texte ("Right-click a gem to take it on the cursor", "Right-click:
// take it on the cursor") stimmten unter Gem Rows nicht - der Rechtsklick legt einen Gem aus einer Reihe ins Gem-Inventar.
// 2.2.0 (PoV 7.5.1, Entscheidung des Nutzers 09.12.2026 "Rechtsklick wie PoV"): PoV 7.5.1 hat keine Hotbar-Sockel mehr; die Kopfzeile
// heisst gem.ui.help-short2, der Tooltip nennt nur "Right-click: activate" (gem.click.rmb-activate). Gem Rows ersetzt die Kopfzeile
// (gemrows.help.short2) und haengt an den Tooltip eines Gems in Reihe/Aura-Bereich eine Zeile an (TipLine/AddTip). Die Sockel-Regeln
// von 2.1.3 (KeyTip, SlotWord, SocketKind, SocketRefusal, ClickNote, KindOf) sind mit HotbarBind/HotbarSocket entfallen.
// Geprueft werden hier:
// 1. die reinen Regeln von RowHints (Banner, ReplaceLift, InsertBefore, HelpPair, TipLine, AddTip, Texte),
// 2. die Tatsachen in PoV, auf die sich die Texte stuetzen (Cecil, je PoV-Fassung; fuer 7.5.1 ausdruecklich).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    const string HintColour = "<color=#c9dca8>", HintEnd = "</color>";

    static void TaskHints()
    {
        System.Console.WriteLine("Hinweistexte (2.1.3; 2.2.0 fuer PoV 7.5.1: Kopfzeile help-short2, Tooltip-Zeile Rechtsklick/Strg+Klick)");

        // ---- 1. reine Regeln ----
        string povHelp = RowHints.PovHelpText, ours = RowHints.HelpText;
        Ok(RowHints.Banner(povHelp, povHelp, ours) == ours, "Hints_BannerReplacesPovHelp");
        Ok(RowHints.Banner("Bind <color=#ffd36a>Cyclone</color>: click a small hotbar cell. Esc cancels", povHelp, ours).StartsWith("Bind ", StringComparison.Ordinal)
            && RowHints.Banner("Left-click a cell to put the gem there; a bag cell or the ground takes it too.", povHelp, ours).StartsWith("Left-click a cell", StringComparison.Ordinal)
            && RowHints.Banner(null, povHelp, ours) == null && RowHints.Banner("", povHelp, ours) == ""
            && RowHints.Banner(povHelp, null, ours) == povHelp && RowHints.Banner(povHelp, povHelp, null) == povHelp,
            "Hints_BannerLeavesEveryOtherText");
        // uebersetzt: verglichen wird mit dem Text, den PoVs L.Id fuer den Schluessel liefert, nicht mit dem englischen Standard
        Ok(RowHints.Banner("Rechtsklick nimmt den Gem auf den Zeiger", "Rechtsklick nimmt den Gem auf den Zeiger", ours) == ours, "Hints_BannerComparesWithTranslatedPovText");
        Ok(ours.IndexOf("gem inventory", StringComparison.OrdinalIgnoreCase) >= 0 && ours.IndexOf("cursor", StringComparison.OrdinalIgnoreCase) < 0
            && ours.Length <= povHelp.Length + 5, "Hints_HelpSaysGemInventoryAndFitsOneLine (" + ours.Length + " Zeichen, PoV " + povHelp.Length + ")");

        string lift = RowHints.PovLiftText, outRow = RowHints.OutRowText;
        var rows = new List<string> { "Fan of Knives", HintColour + "Left-click: bind to a hotbar slot" + HintEnd, HintColour + lift + HintEnd };
        int n = RowHints.ReplaceLift(rows, lift, outRow);
        Ok(n == 1 && rows.Count == 3 && rows[2] == HintColour + outRow + HintEnd && rows[0] == "Fan of Knives" && rows[1].Contains("bind to a hotbar slot"),
            "Hints_LiftRowReplacedColourKept (" + n + ": " + rows[rows.Count - 1] + ")");
        Ok(RowHints.ReplaceLift(rows, lift, outRow) == 0 && rows.Count == 3, "Hints_LiftReplaceTwiceChangesNothing");
        var none = new List<string> { "Fan of Knives", "Supports" };
        Ok(RowHints.ReplaceLift(none, lift, outRow) == 0 && none.Count == 2 && none[1] == "Supports"
            && RowHints.ReplaceLift(null, lift, outRow) == 0 && RowHints.ReplaceLift(none, null, outRow) == 0 && RowHints.ReplaceLift(none, "", outRow) == 0,
            "Hints_LiftRowMissingChangesNothing");
        Ok(outRow.IndexOf("gem inventory", StringComparison.OrdinalIgnoreCase) >= 0 && outRow.StartsWith("Right-click", StringComparison.Ordinal), "Hints_OutRowSaysGemInventory (" + outRow + ")");

        // InsertBefore (seit 2.1.3; 2.2.0 haengt damit die Tooltip-Zeile an): vor der Zeile before, sonst ans Ende, nur einmal
        Func<string, string, string> english = delegate (string key, string text) { return text; };
        string alt = HintColour + RowHints.CtrlOutText + HintEnd, right = HintColour + outRow + HintEnd;
        var r2 = new List<string> { "Fan of Knives", right };
        bool inserted = RowHints.InsertBefore(r2, right, alt);
        Ok(inserted && r2.Count == 3 && r2[1] == alt && r2[2] == right, "Hints_AltNoteBeforeRightClickRow (InsertBefore)");
        Ok(!RowHints.InsertBefore(r2, right, alt) && r2.Count == 3, "Hints_AltNoteOnlyOnce (InsertBefore)");
        var r3 = new List<string> { "Fan of Knives" };
        Ok(RowHints.InsertBefore(r3, right, alt) && r3.Count == 2 && r3[1] == alt, "Hints_AltNoteAppendedWithoutRightClickRow (InsertBefore)");

        // 2.2.0: Kopfzeile je PoV (mit Rechtsklick-Schalter: help-short2 gegen unsere 2.2.0-Zeile, sonst wie 2.1.3)
        string[] h2 = RowHints.HelpPair(true), h1 = RowHints.HelpPair(false);
        Ok(h2.Length == 4 && h2[0] == "gem.ui.help-short2" && h2[1] == RowHints.PovHelp2Text && h2[2] == RowHints.Help2Key && h2[3] == RowHints.Help2Text
            && h1[0] == RowHints.PovHelpKey && h1[1] == RowHints.PovHelpText && h1[2] == RowHints.HelpKey && h1[3] == RowHints.HelpText,
            "Hints220_HelpPairBySwitch (mit Schalter " + h2[0] + " -> " + h2[2] + ", ohne " + h1[0] + " -> " + h1[2] + ")");
        string help2 = RowHints.Help2Text, pov2 = RowHints.PovHelp2Text;
        Ok(RowHints.Banner(pov2, pov2, help2) == help2 && RowHints.Banner(povHelp, pov2, help2) == povHelp
            && RowHints.Banner("Left-click a cell to put the gem there", pov2, help2) == "Left-click a cell to put the gem there",
            "Hints220_BannerReplacesOnlyHelpShort2");
        Ok(help2.IndexOf("gem inventory", StringComparison.OrdinalIgnoreCase) >= 0 && help2.IndexOf("Right-click", StringComparison.Ordinal) >= 0
            && help2.IndexOf("on / off", StringComparison.Ordinal) >= 0 && help2.IndexOf("cursor", StringComparison.Ordinal) >= 0
            && help2.IndexOf("bag", StringComparison.OrdinalIgnoreCase) < 0,
            "Hints220_Help2SaysSwitchAndGemInventoryNoBag (" + help2 + ")");
        Ok(RowHints.TipLine(false, "aura", english) == null && RowHints.TipLine(false, null, english) == null,
            "Hints220_TipLineOnlyWithPovSwitch (ohne Schalter ersetzt ReplaceLift)");
        Ok(RowHints.TipLine(true, "aura", english) == RowHints.CtrlOutText && RowHints.TipLine(true, "meta", english) == RowHints.CtrlOutText
            && RowHints.TipLine(true, "effect", english) == RowHints.CtrlOutText && RowHints.TipLine(true, null, english) == RowHints.OutRowText,
            "Hints220_TipLineSwitchableCtrlElseRightClick (" + RowHints.CtrlOutText + " | " + RowHints.OutRowText + ")");
        var asked = new List<string>();
        RowHints.TipLine(true, "aura", delegate (string key, string text) { asked.Add(key); return text; });
        RowHints.TipLine(true, null, delegate (string key, string text) { asked.Add(key); return text; });
        Ok(asked.Count == 2 && asked[0] == RowHints.CtrlOutKey && asked[1] == RowHints.OutRowKey
            && RowHints.TipLine(true, "aura", delegate (string key, string text) { return key == RowHints.CtrlOutKey ? "Strg+Klick: ins Gem-Inventar" : text; }) == "Strg+Klick: ins Gem-Inventar"
            && RowHints.TipLine(true, null, delegate (string key, string text) { throw new InvalidOperationException(); }) == RowHints.OutRowText
            && RowHints.TipLine(true, "aura", null) == RowHints.CtrlOutText && RowHints.TipLine(true, null, delegate (string key, string text) { return null; }) == RowHints.OutRowText,
            "Hints220_TipLineThroughPovTranslationAndSurvivesBrokenOne (" + string.Join(", ", asked.ToArray()) + ")");
        Ok(RowHints.CtrlOutText.StartsWith("Ctrl+click", StringComparison.Ordinal) && RowHints.CtrlOutText.IndexOf("gem inventory", StringComparison.Ordinal) > 0
            && RowHints.OutRowText.StartsWith("Right-click", StringComparison.Ordinal), "Hints220_TipTexts");
        var tip = new List<string> { "Warm Hearth", HintColour + RowHints.PovActivateText + HintEnd };
        bool add1 = RowHints.AddTip(tip, RowHints.CtrlOutText), add2 = RowHints.AddTip(tip, RowHints.CtrlOutText);
        Ok(add1 && !add2 && tip.Count == 3 && tip[2] == RowHints.Colour + RowHints.CtrlOutText + RowHints.ColourEnd && tip[1] == HintColour + RowHints.PovActivateText + HintEnd,
            "Hints220_AddTipOnlyOnceAtTheEndInPovColour (" + tip.Count + " Zeilen)");
        Ok(!RowHints.AddTip(null, "x") && !RowHints.AddTip(tip, null) && !RowHints.AddTip(tip, "") && tip.Count == 3 && RowHints.Colour == HintColour && RowHints.ColourEnd == HintEnd,
            "Hints220_AddTipNothingWithoutLineOrRows");

        Ok(PoVGemRowsPlugin.PluginVersion == "2.2.1", "Hints_PluginVersion (" + PoVGemRowsPlugin.PluginVersion + ")");

        // ---- 2. PoV-Tatsachen (Cecil) ----
        var mod = Mono.Cecil.ModuleDefinition.ReadModule(argPov, new Mono.Cecil.ReaderParameters { ReadingMode = Mono.Cecil.ReadingMode.Deferred });
        bool hasBinds = mod.GetType("PassiveTree.Gems.HotbarBinds") != null;
        Mono.Cecil.MethodDefinition refresh = Find(mod, "PassiveTree.Gems.GemBoardPanel", "Refresh");
        Mono.Cecil.MethodDefinition boardRows = Find(mod, "PassiveTree.Gems.GemText", "BoardRows");
        string helpAt = PairAfter(refresh, RowHints.PovHelpKey), liftAt = PairAfter(boardRows, RowHints.PovLiftKey);
        string help2At = PairAfter(refresh, RowHints.PovHelp2Key), activateAt = PairAfter(boardRows, RowHints.PovActivateKey);
        if (V751)
        {
            // PoV 7.5.1: neue Kopfzeile und Tooltip-Zeile, die alten Schluessel gibt es nicht mehr
            Ok(help2At == RowHints.PovHelp2Text && helpAt == null, "Hints751_PovHelpShort2AsKnown (" + (help2At ?? "fehlt") + "; alte Kurzhilfe " + (helpAt == null ? "weg" : "noch da") + ")");
            Ok(activateAt == RowHints.PovActivateText && liftAt == null, "Hints751_PovRmbActivateAsKnown (" + (activateAt ?? "fehlt") + "; gem.click.lift " + (liftAt == null ? "weg" : "noch da") + ")");
            // Laenge unserer Kopfzeile: PoVs Kurzhilfe 7.5.1 ist kuerzer als die bis 7.4; das Feld zeigt aber auch PoVs laengere Texte
            // (Gem in der Hand, Kapazitaet). Massstab: der laengste englische Text, den PoVs Refresh in die Kopfzeile schreibt, + 5.
            int longest = 0;
            foreach (Mono.Cecil.Cil.Instruction i in refresh.Body.Instructions)
                if (i.OpCode.Code == Mono.Cecil.Cil.Code.Ldstr && ((string)i.Operand).Length > 30 && ((string)i.Operand).IndexOf('<') < 0) longest = Math.Max(longest, ((string)i.Operand).Length);
            Ok(longest >= RowHints.PovHelp2Text.Length && RowHints.Help2Text.Length <= longest + 5,
                "Hints751_Help2FitsLikePovsLongestBannerText (unsere " + RowHints.Help2Text.Length + " Zeichen, PoV-Kurzhilfe " + RowHints.PovHelp2Text.Length + ", laengster PoV-Text " + longest + ")");
            Ok(Calls(boardRows, "PassiveTree.Gems.GemPlayer", "SwitchKind") && Calls(boardRows, "PassiveTree.Gems.GemPlayer", "IsOff") && HasStr(boardRows, HintColour),
                "Hints751_PovTooltipUsesSwitchKindAndOurColour (BoardRows: SwitchKind, IsOff, " + HintColour + ")");
            // die alte Pruefung "PoV mit Sockeln hat beide Texte" ist fuer 7.5.1 hinfaellig: es gibt keine Hotbar-Sockel mehr
            Ok(!hasBinds && mod.GetType("PassiveTree.Gems.HotbarBindView") == null, "Hints_PovWithSocketsHasBothTexts entfaellt (7.5.1: HotbarBinds/HotbarBindView fehlen, geprueft)");
        }
        else
        {
            Ok(helpAt == null || helpAt == RowHints.PovHelpText, "Hints_PovHelpTextAsKnown (" + (helpAt == null ? "PoV ohne den Schluessel" : "gleich") + ")");
            Ok(liftAt == null || liftAt == RowHints.PovLiftText, "Hints_PovLiftTextAsKnown (" + (liftAt == null ? "PoV ohne den Schluessel" : "gleich") + ")");
            Ok(!hasBinds || (helpAt != null && liftAt != null), "Hints_PovWithSocketsHasBothTexts");
            Ok(help2At == null && activateAt == null, "Hints_PovOlderThan751HasNoNewTexts (vor 7.5.1: help-short2/rmb-activate fehlen)");
        }

        // Patch-Ziel: genau ein GemText.BoardRows(List<string>, string)
        int targets = 0;
        Mono.Cecil.TypeDefinition gemText = mod.GetType("PassiveTree.Gems.GemText");
        if (gemText != null)
            foreach (Mono.Cecil.MethodDefinition m in gemText.Methods)
                if (m.Name == "BoardRows" && m.IsStatic && m.Parameters.Count == 2 && m.Parameters[0].ParameterType.FullName == "System.Collections.Generic.List`1<System.String>"
                    && m.Parameters[1].ParameterType.FullName == "System.String") targets++;
        Ok(V751 || liftAt != null ? targets == 1 : targets <= 1, "Hints_BoardRowsTargetUnique (" + targets + (V751 ? ", 7.5.1: Pflicht" : "") + ")");
        MethodInfo target = RowHints.BoardRowsTarget();
        Ok((target != null) == (targets == 1), "Hints_BoardRowsTargetFoundByReflection (" + (target == null ? "keins" : target.Name) + ")");

        // Mitglieder, die RowHints im Spiel liest (optional): GemBoardPanel.banner
        Ok(AccessTools.Field(Pov.PanelType, "banner") != null, "Hints_PovPanelBanner");

        // Einbau: im Offline-Test kein Abbruch; Patch angelegt oder als uebersprungen vermerkt
        int before = RowPatches.OfflineSkipped.Count;
        int made = -1; Exception ex = null;
        try { made = RowHints.Install(harmony); } catch (Exception e) { ex = e; }
        Ok(ex == null && made == 0, "Hints_InstallNeverOnDedicated (" + (ex == null ? made.ToString() : ex.GetBaseException().Message) + ")");
        bool wasDedicated = PoVGemRowsPlugin.Dedicated;
        try
        {
            PoVGemRowsPlugin.Dedicated = false;
            made = -1; ex = null;
            try { made = RowHints.Install(harmony); } catch (Exception e) { ex = e; }
            int skipped = RowPatches.OfflineSkipped.Count - before;
            FieldInfo capField;
            int wantHints = (target == null ? 0 : 1) + (RowHints.CardTarget(out capField) == null ? 0 : 1);   // 7.3.0: dazu GemText.Card
            Ok(ex == null && made + skipped == wantHints && (!V751 || wantHints == 2),
                "Hints_InstallPatchesBoardRowsAndCardOrSkips (" + (ex == null ? made + " angelegt, " + skipped + " uebersprungen, erwartet " + wantHints : ex.GetBaseException().Message) + ")");
        }
        finally { PoVGemRowsPlugin.Dedicated = wasDedicated; }
    }

    /// <summary>Die Zeichenkette direkt nach ldstr key (PoVs L.Id(key, text)); null = Schluessel kommt nicht vor.</summary>
    static string PairAfter(Mono.Cecil.MethodDefinition m, string key)
    {
        if (m == null || !m.HasBody) return null;
        var ins = m.Body.Instructions;
        for (int i = 0; i + 1 < ins.Count; i++)
            if (ins[i].OpCode.Code == Mono.Cecil.Cil.Code.Ldstr && (string)ins[i].Operand == key && ins[i + 1].OpCode.Code == Mono.Cecil.Cil.Code.Ldstr)
                return (string)ins[i + 1].Operand;
        return null;
    }
}
