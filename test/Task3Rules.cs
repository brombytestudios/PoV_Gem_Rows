// Aufgabe 3: Kapazitaet aus, Sockel-Regeln.
using System;
using System.Collections;
using System.Collections.Generic;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    /// <summary>Board mit den Gems "zelle=gem-id" (ohne Iid-Dopplungen).</summary>
    static IDictionary Cells(params string[] pairs)
    {
        object b = Pov.FreshBoard();
        IDictionary c = Pov.CellsOf(b);
        foreach (string p in pairs) { string[] kv = p.Split('='); c[kv[0]] = Inst(kv[1]); }
        return c;
    }

    static void Rule(string name, string expected, params string[] pairs)
    {
        string got = RowRules.Check(Cells(pairs));
        Ok(got == expected, name + (got == expected ? "" : " (erwartet " + (expected ?? "erlaubt") + ", bekommen " + (got ?? "erlaubt") + ")"));
    }

    static void Task3()
    {
        System.Console.WriteLine("Aufgabe 3");
        Rule("Check_SupportInMainRefused", RowRules.Main, "r0s0=wide");
        Rule("Check_TriggerInMainRefused", RowRules.Main, "r1s0=activate-hit");
        Rule("Check_SupportBesideAuraOk", null, "ra0=rune-aura", "rb0=wide");
        Rule("Check_TriggerBesideEffectOk", null, "r0s0=spell-area", "r0s1=activate-hit", "r0s2=wide", "r0s3=meta-spare");
        Rule("Check_TriggerBesideAuraRefused", RowRules.AuraSupport, "ra0=rune-aura", "rb0=activate-hit");
        Rule("Check_TwoTriggersRefused", RowRules.Caster, "r0s0=spell-area", "r0s1=activate-hit", "r0s2=activate-hit");
        Rule("Check_CurseCastBesideCurseOk", null, "r0s0=curse-armour", "r0s1=tech-curse-cast");
        Rule("Check_TriggerBesideCurseOk", null, "r0s0=curse-armour", "r0s1=activate-hit");
        Rule("Check_CurseCastBesideSpellRefused", RowRules.CurseCast, "r0s0=spell-area", "r0s1=tech-curse-cast");
        // Entscheidung des Nutzers 04.12.: Fluch + Curse Cast + Meta-Trigger (der Trigger loest Curse Cast aus) ist erlaubt.
        Rule("Check_MetaTriggerWithCurseCastOk", null, "r0s0=curse-armour", "r0s1=activate-hit", "r0s2=tech-curse-cast");
        Rule("Check_PlainTriggerAndCurseCastRefused", RowRules.Caster, "r0s0=curse-armour", "r0s1=plain-trigger", "r0s2=tech-curse-cast");
        Rule("Check_TwoCurseCastsRefused", RowRules.Caster, "r0s0=curse-armour", "r0s1=tech-curse-cast", "r0s2=tech-curse-cast");
        Rule("Check_TwoMetaTriggersWithCurseCastRefused", RowRules.Caster, "r0s0=curse-armour", "r0s1=activate-hit", "r0s2=tech-curse-cast", "r0s3=activate-hit");
        Rule("Check_CursesBesideMaliceOk", null, "r0s0=aura-curses", "r0s1=curse-armour", "r0s2=curse-time", "r0s3=wide");
        Rule("Check_CurseBesideSpellRefused", RowRules.Curse, "r0s0=spell-area", "r0s1=curse-armour");
        Rule("Check_SpellInSocketRefused", RowRules.Socket, "r0s0=spell-area", "r0s1=spell-area");
        Rule("Check_AuraInSocketRefused", RowRules.Socket, "r0s0=spell-area", "r0s5=rune-aura");
        Rule("Check_GrantedInMainOk", null, "r2s0=spell-granted", "r2s1=wide");
        Rule("Check_EmptyMainAllowsSockets", null, "r0s1=activate-hit", "r0s2=curse-armour");
        Rule("Check_RowsAreSeparate", null, "r0s0=spell-area", "r0s1=activate-hit", "r1s0=spell-area", "r1s1=activate-hit");

        // 2.0.0: Auren nur im Aura-Bereich (Circle of Malice darf als Haupt-Gem in eine Reihe).
        Rule("Check_AuraInRowMainRefused", RowRules.AuraMain, "r0s0=rune-aura");
        Rule("Check_MaliceInRowMainOk", null, "r3s0=aura-curses", "r3s1=curse-time");
        Rule("Check_AurasInAuraSlotsOk", null, "ra0=rune-aura", "ra5=aura-curses", "rb3=aura-reach", "rb5=wide");
        Rule("Check_SpellInAuraSlotRefused", RowRules.AuraSlot, "ra1=spell-area");
        Rule("Check_SupportInAuraSlotRefused", RowRules.AuraSlot, "ra0=wide");
        Rule("Check_TriggerInAuraSupportRefused", RowRules.AuraSupport, "rb0=activate-hit");
        Rule("Check_AuraInAuraSupportRefused", RowRules.AuraSupport, "rb0=rune-aura");
        Rule("Check_Socket6LikeOthers", null, "r0s0=spell-area", "r0s6=activate-hit", "r0s5=wide");
        Rule("Check_AuraInSocket6Refused", RowRules.Socket, "r0s0=spell-area", "r0s6=rune-aura");

        object b = OpenAll(Pov.FreshBoard());
        Pov.CellsOf(b)["ra0"] = Inst("rune-aura");
        Pov.CellsOf(b)["rb0"] = Inst("aura-reach");
        object sc = Pov.Resolve(b, 0f, 100f, 1f, 100f);
        Ok(!Pov.OverCapacity(sc) && Pov.NodeState(Node(sc, "ra0")) != 5, "Resolve_CapacityIgnored (Zustand " + Pov.NodeState(Node(sc, "ra0")) + ")");
    }
}
