// 2.1.3 (Befund 07.12.2026, Docs\Hotbar-Sockel-Befund.md): Ein Mitspieler konnte Fan of Knives nicht in einen Hotbar-Sockel legen
// und hatte ihn danach nicht mehr aktiv. Ursache auf unserer Seite: PoVs Texte im Fenster ("Right-click a gem to take it on the
// cursor", "Right-click: take it on the cursor") stimmen unter Gem Rows nicht - der Rechtsklick legt einen Gem aus einer Reihe ins
// Gem-Inventar. Und ein nicht bindbarer Gem, der auf einen Sockel gezogen wird, bekam keine Meldung.
// Geprueft werden hier:
// 1. die reinen Regeln von RowHints (Banner, Tooltip-Zeile, Art der Ablehnung am Sockel, Texte),
// 2. die Tatsachen in PoV, auf die sich der Befund und die Korrektur stuetzen (Cecil, je PoV-Fassung): Schluessel und Standardtexte,
//    Patch-Ziel GemText.BoardRows, Fan of Knives ersetzt den Zweitangriff, Sockel nehmen nur den Erstangriff.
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
        System.Console.WriteLine("Hinweistexte und Sockel-Meldung (2.1.3)");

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

        // Skills auf einer anderen Taste: Zeile "<Taste>: needs no hotbar socket" direkt vor der Rechtsklick-Zeile, nur einmal
        Func<string, string, string> english = delegate (string key, string text) { return text; };
        string keyTip = RowHints.KeyTip(2, english);
        string alt = HintColour + keyTip + HintEnd, right = HintColour + outRow + HintEnd;
        var r2 = new List<string> { "Fan of Knives", right };
        bool inserted = RowHints.InsertBefore(r2, right, alt);
        Ok(inserted && r2.Count == 3 && r2[1] == alt && r2[2] == right, "Hints_AltNoteBeforeRightClickRow");
        Ok(!RowHints.InsertBefore(r2, right, alt) && r2.Count == 3, "Hints_AltNoteOnlyOnce");
        var r3 = new List<string> { "Fan of Knives" };
        Ok(RowHints.InsertBefore(r3, right, alt) && r3.Count == 2 && r3[1] == alt, "Hints_AltNoteAppendedWithoutRightClickRow");
        Ok(keyTip == "Alternative attack: needs no hotbar socket", "Hints_KeyTipNamesTheKeyAndSaysNoSocket (" + keyTip + ")");
        Ok(RowHints.KeyTip(6, english) == "Block: needs no hotbar socket" && RowHints.KeyTip(5, english).StartsWith("The weapon's hotbar key", StringComparison.Ordinal)
            && RowHints.KeyTip(1, english) == null && RowHints.KeyTip(0, english) == null && RowHints.KeyTip(7, english) == null && RowHints.KeyTip(2, null) == keyTip,
            "Hints_KeyTipOnlyForOtherKeys");
        Ok(RowHints.SlotWord(2, english) == "Alternative attack" && RowHints.SlotWord(3, english) == "Sprint with the block raised"
            && RowHints.SlotWord(4, english) == "Alternative attack with the block held" && RowHints.SlotWord(1, english) == null
            && RowHints.SlotWord(2, delegate (string key, string text) { return key == "gem.slot.alt-attack" ? "Zweitangriff" : text; }) == "Zweitangriff"
            && RowHints.SlotWord(2, delegate (string key, string text) { throw new InvalidOperationException(); }) == "Alternative attack",
            "Hints_SlotWordUsesPovKeysAndSurvivesABrokenTranslation");

        // Art der Ablehnung am Sockel: 0 = geht (bindbar), 1 = Gem-Inventar, 2 = Skill auf einer anderen Taste, 3 = kein Angriffs-Skill
        const int Attack = 1, AltAttack = 2, BlockSprint = 3, BlockAlt = 4, HotbarKey = 5, Block = 6;
        Ok(RowHints.SocketKind(false, true, Attack, false) == RowHints.KindOk, "Hints_AttackSkillGoesIntoSocket");
        Ok(RowHints.SocketKind(true, true, Attack, false) == RowHints.KindStash && RowHints.SocketKind(true, true, AltAttack, false) == RowHints.KindStash
            && RowHints.SocketKind(true, false, 0, false) == RowHints.KindStash, "Hints_GemInventoryFirst");
        Ok(RowHints.SocketKind(false, true, AltAttack, false) == RowHints.KindKey && RowHints.SocketKind(false, true, BlockAlt, false) == RowHints.KindKey,
            "Hints_AlternativeAttackSkillNeedsNoSocket");
        Ok(RowHints.SocketKind(false, true, BlockSprint, false) == RowHints.KindKey && RowHints.SocketKind(false, true, HotbarKey, false) == RowHints.KindKey
            && RowHints.SocketKind(false, true, Block, false) == RowHints.KindKey && RowHints.SocketKind(false, true, AltAttack, true) == RowHints.KindKey,
            "Hints_EverySkillOnAnotherKeyNeedsNoSocket (Block, Sprint mit Block, Hotbar-Taste)");
        Ok(RowHints.SocketKind(false, false, AltAttack, false) == RowHints.KindNoSkill && RowHints.SocketKind(false, true, 7, false) == RowHints.KindNoSkill
            && RowHints.SocketKind(false, false, 0, false) == RowHints.KindNoSkill
            && RowHints.SocketKind(false, false, Attack, false) == RowHints.KindNoSkill && RowHints.SocketKind(false, true, Attack, true) == RowHints.KindNoSkill
            && RowHints.SocketKind(false, true, 0, false) == RowHints.KindNoSkill, "Hints_EverythingElseIsNoAttackSkill");
        Ok(RowHints.IsKeySkill(true, AltAttack) && RowHints.IsKeySkill(true, BlockAlt) && !RowHints.IsKeySkill(true, Attack) && !RowHints.IsKeySkill(false, AltAttack)
            && !RowHints.IsKeySkill(true, 0) && RowHints.IsKeySkill(true, Block) && RowHints.IsKeySkill(true, BlockSprint) && RowHints.IsKeySkill(true, HotbarKey)
            && !RowHints.IsKeySkill(true, 7), "Hints_IsKeySkill");

        string tAlt = RowHints.SocketRefusal(RowHints.KindKey, "Fan of Knives", AltAttack, english), tNo = RowHints.SocketRefusal(RowHints.KindNoSkill, "Wide Arc", 0, english),
               tStash = RowHints.SocketRefusal(RowHints.KindStash, "Cyclone", Attack, english);
        Ok(tAlt != null && tAlt.StartsWith("Fan of Knives", StringComparison.Ordinal) && tAlt.IndexOf("alternative attack", StringComparison.OrdinalIgnoreCase) >= 0
            && tAlt.IndexOf("no hotbar socket", StringComparison.OrdinalIgnoreCase) >= 0 && tAlt.IndexOf("{0}", StringComparison.Ordinal) < 0,
            "Hints_RefusalForAlternativeAttackNamesTheGem (" + tAlt + ")");
        string tBlock = RowHints.SocketRefusal(RowHints.KindKey, "Resonating Shield", Block, english);
        Ok(tAlt == "Fan of Knives is used with: Alternative attack. It needs no hotbar socket" && tBlock == "Resonating Shield is used with: Block. It needs no hotbar socket",
            "Hints_RefusalNamesTheKey (" + tBlock + ")");
        Ok(RowHints.SocketRefusal(RowHints.KindKey, "x", 0, english).IndexOf("Alternative attack", StringComparison.Ordinal) > 0
            && RowHints.SocketRefusal(RowHints.KindKey, "Fan", AltAttack, delegate (string key, string text) { return key == RowHints.RefuseKeyKey ? "{0} kaputt {5}" : text; })
                == "Fan is used with: Alternative attack. It needs no hotbar socket", "Hints_RefusalSurvivesUnknownKeyAndBrokenTranslation");
        Ok(tNo == RowHints.PovNotSkillText && tStash != null && tStash.IndexOf("row", StringComparison.OrdinalIgnoreCase) >= 0
            && RowHints.SocketRefusal(RowHints.KindOk, "Cyclone", Attack, english) == null, "Hints_RefusalTextsForOtherKinds");
        var asked = new List<string>();
        RowHints.SocketRefusal(RowHints.KindKey, "x", AltAttack, delegate (string key, string text) { asked.Add(key); return text; });
        RowHints.SocketRefusal(RowHints.KindNoSkill, "x", 0, delegate (string key, string text) { asked.Add(key); return text; });
        RowHints.SocketRefusal(RowHints.KindStash, "x", 0, delegate (string key, string text) { asked.Add(key); return text; });
        Ok(asked.Count == 4 && asked[0] == "gem.slot.alt-attack" && asked[1] == RowHints.RefuseKeyKey && asked[2] == RowHints.PovNotSkillKey && asked[3] == "gemrows.refuse.socket-stash",
            "Hints_RefusalTextsGoThroughPovTranslation (" + string.Join(", ", asked.ToArray()) + ")");
        Ok(RowHints.SocketRefusal(RowHints.KindKey, null, AltAttack, english) != null && RowHints.SocketRefusal(RowHints.KindKey, "x", AltAttack, null) != null, "Hints_RefusalWithoutNameOrTranslation");

        // Linksklick auf einen Gem in der Reihe: Hinweis nur fuer Skills auf einer anderen Taste, nur wenn der Klick sonst nichts bedeutet
        Ok(RowHints.ClickNote(RowHints.KindKey, true, true, false, "r0s0", null, 10f, -100f, 4f), "Click_KeySkillGetsTheNote");
        Ok(!RowHints.ClickNote(RowHints.KindOk, true, true, false, "r0s0", null, 10f, -100f, 4f) && !RowHints.ClickNote(RowHints.KindNoSkill, true, true, false, "r0s0", null, 10f, -100f, 4f)
            && !RowHints.ClickNote(RowHints.KindStash, true, true, false, "r0s0", null, 10f, -100f, 4f), "Click_NoNoteForBindableSupportAuraOrGemInventory");
        Ok(!RowHints.ClickNote(RowHints.KindKey, false, true, false, "r0s0", null, 10f, -100f, 4f) && !RowHints.ClickNote(RowHints.KindKey, true, false, false, "r0s0", null, 10f, -100f, 4f)
            && !RowHints.ClickNote(RowHints.KindKey, true, true, true, "r0s0", null, 10f, -100f, 4f) && !RowHints.ClickNote(RowHints.KindKey, true, true, false, null, null, 10f, -100f, 4f),
            "Click_NoNoteOnRightClickWithoutSocketsWhileBusy");
        Ok(!RowHints.ClickNote(RowHints.KindKey, true, true, false, "r0s0", "r0s0", 12f, 10f, 4f) && RowHints.ClickNote(RowHints.KindKey, true, true, false, "r0s0", "r0s0", 14f, 10f, 4f)
            && RowHints.ClickNote(RowHints.KindKey, true, true, false, "r1s0", "r0s0", 11f, 10f, 4f) && RowHints.ClickNote(RowHints.KindKey, true, true, false, "r0s0", "r0s0", 1f, 10f, 4f),
            "Click_NoteNotTwiceInARowForTheSameCell");

        Ok(PoVGemRowsPlugin.PluginVersion == "2.1.3", "Hints_PluginVersion (" + PoVGemRowsPlugin.PluginVersion + ")");

        // ---- 2. PoV-Tatsachen (Cecil) ----
        var mod = Mono.Cecil.ModuleDefinition.ReadModule(argPov, new Mono.Cecil.ReaderParameters { ReadingMode = Mono.Cecil.ReadingMode.Deferred });
        bool hasBinds = mod.GetType("PassiveTree.Gems.HotbarBinds") != null;

        // Schluessel und englische Standardtexte, wie RowHints sie kennt (aendert PoV sie, greift die Korrektur nicht mehr)
        string helpAt = PairAfter(Find(mod, "PassiveTree.Gems.GemBoardPanel", "Refresh"), RowHints.PovHelpKey);
        Mono.Cecil.MethodDefinition boardRows = Find(mod, "PassiveTree.Gems.GemText", "BoardRows");
        string liftAt = PairAfter(boardRows, RowHints.PovLiftKey);
        Ok(helpAt == null || helpAt == RowHints.PovHelpText, "Hints_PovHelpTextAsKnown (" + (helpAt == null ? "PoV ohne den Schluessel" : "gleich") + ")");
        Ok(liftAt == null || liftAt == RowHints.PovLiftText, "Hints_PovLiftTextAsKnown (" + (liftAt == null ? "PoV ohne den Schluessel" : "gleich") + ")");
        Ok(!hasBinds || (helpAt != null && liftAt != null), "Hints_PovWithSocketsHasBothTexts");

        // Patch-Ziel: genau ein GemText.BoardRows(List<string>, string)
        int targets = 0;
        Mono.Cecil.TypeDefinition gemText = mod.GetType("PassiveTree.Gems.GemText");
        if (gemText != null)
            foreach (Mono.Cecil.MethodDefinition m in gemText.Methods)
                if (m.Name == "BoardRows" && m.IsStatic && m.Parameters.Count == 2 && m.Parameters[0].ParameterType.FullName == "System.Collections.Generic.List`1<System.String>"
                    && m.Parameters[1].ParameterType.FullName == "System.String") targets++;
        Ok(liftAt == null ? targets <= 1 : targets == 1, "Hints_BoardRowsTargetUnique (" + targets + ")");
        MethodInfo target = RowHints.BoardRowsTarget();
        Ok((target != null) == (targets == 1), "Hints_BoardRowsTargetFoundByReflection (" + (target == null ? "keins" : target.Name) + ")");

        // Sockel nehmen nur Gems, die den Erstangriff ersetzen: HotbarBinds.Bindable vergleicht GemDef.Replaces mit 1 (Attack)
        if (hasBinds)
        {
            Mono.Cecil.TypeDefinition slot = mod.GetType("PassiveTree.Gems.ActionSlot");
            Func<string, int> val = delegate (string name)
            {
                Mono.Cecil.FieldDefinition f = slot == null ? null : slot.Fields.FirstOrDefault(x => x.Name == name);
                return f == null || !f.HasConstant ? -1 : Convert.ToInt32(f.Constant);
            };
            Ok(val("Attack") == Attack && val("AltAttack") == AltAttack && val("BlockAlt") == BlockAlt, "Hints_PovActionSlotValues (Attack " + val("Attack") + ", AltAttack " + val("AltAttack") + ", BlockAlt " + val("BlockAlt") + ")");
            Mono.Cecil.MethodDefinition bindable = Find(mod, "PassiveTree.Gems.HotbarBinds", "Bindable");
            bool cmp = false;
            if (bindable != null)
            {
                var ins = bindable.Body.Instructions;
                for (int i = 0; i + 2 < ins.Count; i++)
                {
                    var f = ins[i].Operand as Mono.Cecil.FieldReference;
                    if (f != null && f.Name == "Replaces" && ins[i + 1].OpCode.Code == Mono.Cecil.Cil.Code.Ldc_I4_1
                        && (ins[i + 2].OpCode.Code == Mono.Cecil.Cil.Code.Bne_Un_S || ins[i + 2].OpCode.Code == Mono.Cecil.Cil.Code.Bne_Un)) cmp = true;
                }
            }
            Ok(cmp && Calls(bindable, "PassiveTree.Gems.GemDef", "get_OnButton") && Calls(bindable, "PassiveTree.Gems.GemDef", "get_IsAura"),
                "Hints_PovSocketsTakeOnlyAttackButtonSkills (Bindable: OnButton, Replaces == Attack, keine Aura)");
            // Fan of Knives: MeleeSkillsA.Tech("tech-fan-of-knives", "Fan of Knives", ActionSlot 2, "Knives", ...)
            int fan = -1;
            Mono.Cecil.TypeDefinition melee = mod.GetType("PassiveTree.Gems.MeleeSkillsA");
            if (melee != null)
                foreach (Mono.Cecil.TypeDefinition nt in melee.NestedTypes)
                    foreach (Mono.Cecil.MethodDefinition m in nt.Methods)
                    {
                        if (!m.HasBody) continue;
                        var ins = m.Body.Instructions;
                        for (int i = 0; i + 2 < ins.Count; i++)
                            if (ins[i].OpCode.Code == Mono.Cecil.Cil.Code.Ldstr && (string)ins[i].Operand == "tech-fan-of-knives"
                                && ins[i + 1].OpCode.Code == Mono.Cecil.Cil.Code.Ldstr)
                                fan = ins[i + 2].OpCode.Code == Mono.Cecil.Cil.Code.Ldc_I4_2 ? 2 : ins[i + 2].OpCode.Code == Mono.Cecil.Cil.Code.Ldc_I4_1 ? 1 : 0;
                    }
            Ok(fan == AltAttack, "Hints_PovFanOfKnivesReplacesAlternativeAttack (ActionSlot " + fan + ")");
            Ok(RowHints.SocketKind(false, true, fan, false) == RowHints.KindKey && RowHints.KeyTip(fan, english) == "Alternative attack: needs no hotbar socket", "Hints_FanOfKnivesGetsTheAlternativeAttackMessage");
            // PoVs Woerter fuer die Tasten (GemTechniques.SlotWord): Schluessel und Standardtexte wie RowHints sie kennt
            Mono.Cecil.MethodDefinition slotWord = Find(mod, "PassiveTree.Gems.GemTechniques", "SlotWord");
            string wrong = "";
            for (int i = 1; i < RowHints.SlotKeys.Length; i++)
                if (PairAfter(slotWord, RowHints.SlotKeys[i]) != RowHints.SlotTexts[i]) wrong += " " + i + "=" + (PairAfter(slotWord, RowHints.SlotKeys[i]) ?? "fehlt");
            Ok(slotWord == null ? true : wrong.Length == 0, "Hints_PovSlotWordsAsKnown (" + (slotWord == null ? "PoV ohne SlotWord" : wrong.Length == 0 ? "6 gleich" : "anders:" + wrong) + ")");
            Ok(val("None") == 0 && val("BlockSprint") == BlockSprint && val("HotbarKey") == HotbarKey && val("Block") == Block, "Hints_PovActionSlotValuesOtherKeys");
        }

        // Mitglieder, die RowHints im Spiel liest (alle optional): GemDef.OnButton, GemDef.Replaces, GemBoardPanel.banner
        Type def = Pov.GemDefType, panel = Pov.PanelType;
        PropertyInfo onButton = AccessTools.Property(def, "OnButton");
        FieldInfo replaces = AccessTools.Field(def, "Replaces"), banner = AccessTools.Field(panel, "banner");
        Ok(onButton != null && onButton.PropertyType == typeof(bool) && replaces != null && replaces.FieldType.IsEnum, "Hints_PovGemDefMembers (OnButton, Replaces)");
        Ok(banner != null, "Hints_PovPanelBanner");
        // echte GemDef: Technik auf dem Zweitangriff / dem Erstangriff / Aura - RowHints liest sie wie PoV
        object techAlt = MakeDef("tech-alt-test", Pov.RoleTechnique, 0, 0, 0, false, null, false, false, false);
        replaces.SetValue(techAlt, Enum.ToObject(replaces.FieldType, AltAttack));
        object techAtk = MakeDef("tech-attack-test", Pov.RoleTechnique, 0, 0, 0, false, null, false, false, false);
        replaces.SetValue(techAtk, Enum.ToObject(replaces.FieldType, Attack));
        Ok(RowHints.KindOf(false, techAlt) == RowHints.KindKey && RowHints.KindOf(false, techAtk) == RowHints.KindOk
            && RowHints.KindOf(false, Defs["wide"]) == RowHints.KindNoSkill && RowHints.KindOf(false, Defs["rune-aura"]) == RowHints.KindNoSkill
            && RowHints.KindOf(true, techAtk) == RowHints.KindStash && RowHints.KindOf(false, null) == RowHints.KindNoSkill,
            "Hints_KindOfReadsRealGemDef");
        if (hasBinds)
        {
            // Gegenprobe mit PoVs eigener Regel: bindbar genau dann, wenn RowHints "geht" sagt
            MethodInfo povBindable = AccessTools.Method(AccessTools.TypeByName("PassiveTree.Gems.HotbarBinds"), "Bindable", new[] { def });
            string diff = "";
            bool ran = false;
            try
            {
                foreach (object d in new[] { techAlt, techAtk, Defs["wide"], Defs["rune-aura"], Defs["spell-area"], Defs["activate-hit"] })
                {
                    bool pov = (bool)povBindable.Invoke(null, new[] { d });
                    ran = true;
                    if (pov != (RowHints.KindOf(false, d) == RowHints.KindOk)) diff += " " + Pov.DefId(d);
                }
                Ok(diff.Length == 0, "Hints_KindOfAgreesWithPovBindable" + (diff.Length == 0 ? "" : ": anders bei" + diff));
            }
            catch (Exception e)
            {
                // HotbarBinds traegt Felder mit Valheim-Typen: laedt der Typ ausserhalb von Unity nicht, bleibt die Cecil-Pruefung oben
                Ok(!ran, "Hints_KindOfAgreesWithPovBindable (PoVs Bindable offline nicht aufrufbar: " + e.GetBaseException().GetType().Name + ")");
            }
        }

        // ---- 3. Loslassen auf einem Hotbar-Sockel: der Gem bleibt, wo er ist ----
        // PoV schaltet den Faenger des Sockels (Catch) nur ein, wenn der getragene Gem bindbar ist (Mini.Show). Sonst erreicht das
        // Loslassen den Sockel nicht: HexView.OnEndDrag findet kein Hex unter dem Zeiger -> Dropped(Zelle, null) -> der Zeiger ist
        // ausserhalb des Gem-Fensters -> GemPlayer.Remove: der Gem verlaesst die Reihe und liegt als Item in der Tasche.
        Ok(HotbarSocket.KeepOnSocket("r0s0", null, "r0s0", 7, 7) && HotbarSocket.KeepOnSocket(RowPanel.StashId(2), null, RowPanel.StashId(2), 1, 1)
            && !HotbarSocket.KeepOnSocket("r0s0", null, "r0s0", 7, 8) && !HotbarSocket.KeepOnSocket("r0s0", "r1s0", "r0s0", 7, 7)
            && !HotbarSocket.KeepOnSocket("r0s0", null, "r1s0", 7, 7) && !HotbarSocket.KeepOnSocket("r0s0", null, null, 7, 7)
            && !HotbarSocket.KeepOnSocket(null, null, null, 7, 7) && !HotbarSocket.ReleasedOnSocket("r0s0", null),
            "Socket_ReleaseOverSocketKeepsTheGem");
        string rl = HotbarSocket.ReleaseLine(1, "tech-fan-of-knives", "r0s0", RowHints.KindKey);
        Ok(rl.StartsWith(HotbarBind.Tag, StringComparison.Ordinal) && rl.Contains("Sockel 2") && rl.Contains("tech-fan-of-knives") && rl.Contains("r0s0")
            && rl.Contains("Zweitangriff") && rl.Contains("bleibt"), "Socket_ReleaseLine (" + rl + ")");
        string rl2 = HotbarSocket.ReleaseLine(0, "wide", RowPanel.StashId(4), RowHints.KindStash), rl3 = HotbarSocket.ReleaseLine(-1, null, "r1s2", RowHints.KindNoSkill),
               rl4 = HotbarSocket.ReleaseLine(2, "tech-cyclone", "r0s0", RowHints.KindOk);
        Ok(rl2.Contains("Gem-Inventar") && rl3.Contains("kein Angriffs-Gem") && rl3.Contains("Sockel -") && rl4.Contains("bindbar") && rl2.Contains("bleibt") && rl4.Contains("bleibt"),
            "Socket_ReleaseLineKinds (" + rl2 + " | " + rl3 + " | " + rl4 + ")");
        Mono.Cecil.TypeDefinition viewDef = mod.GetType("PassiveTree.Gems.HotbarBindView");
        bool sockets = viewDef != null && viewDef.Methods.Any(m => m.Name == "Take");
        if (sockets)
        {
            Mono.Cecil.MethodDefinition show = Find(mod, "PassiveTree.Gems.HotbarBindView/Mini", "Show");
            Ok(Calls(show, "PassiveTree.Gems.HotbarBindView", "get_CanTake") && Calls(show, "UnityEngine.Behaviour", "set_enabled"),
                "Hints_PovSocketCatchOnlyOnForBindableGems (Mini.Show: Catch.enabled nach CanTake)");
            Mono.Cecil.MethodDefinition endDrag = Find(mod, "PassiveTree.Gems.HexView", "OnEndDrag");
            Ok(endDrag != null && endDrag.Parameters.Count == 1 && endDrag.Parameters[0].ParameterType.FullName == "UnityEngine.EventSystems.PointerEventData"
                && Calls(endDrag, "UnityEngine.EventSystems.PointerEventData", "get_pointerCurrentRaycast") && Calls(endDrag, "PassiveTree.Gems.GemBoardPanel", "Dropped"),
                "Hints_PovEndDragReportsAReleaseOutsideEveryHex");
            Ok(Calls(Find(mod, "PassiveTree.Gems.GemBoardPanel", "Dropped"), "PassiveTree.Gems.GemPlayer", "Remove"), "Hints_PovReleaseOutsideTheWindowTakesTheGemOffTheBoard");
            Mono.Cecil.TypeDefinition mini = AllTypes(mod).FirstOrDefault(x => x.FullName == "PassiveTree.Gems.HotbarBindView/Mini");
            Ok(mini != null && mini.Fields.Any(f => f.Name == "Col" && f.FieldType.FullName == "System.Int32")
                && mini.Fields.Any(f => f.Name == "OnHud" && f.FieldType.FullName == "System.Boolean"), "Hints_PovSocketMembers (Mini.Col, Mini.OnHud)");
        }
        Ok(HotbarSocket.ReleaseReady == sockets, "Socket_ReleaseGuardOnlyWithPovSockets (" + HotbarSocket.ReleaseReady + ")");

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
            Ok(ex == null && made + skipped == wantHints, "Hints_InstallPatchesBoardRowsAndCardOrSkips (" + (ex == null ? made + " angelegt, " + skipped + " uebersprungen" : ex.GetBaseException().Message) + ")");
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
