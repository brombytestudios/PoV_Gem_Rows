// Reihenfolge der Testgruppen und gemeinsame Hilfen.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    internal static int installed;
    internal static string argPov, argManaged, argCore;   // 2.0.1: Pfade fuer Cecil-Pruefungen (PoV-DLL, Valheim Managed)

    static partial void RunMore()
    {
        MakeFixtures();
        // 2.2.1: GEMROWS_ONLY=221 = nur die neuen Tests (Gegenprobe gegen die DLL von 2.2.0, Build -Gegenprobe220)
        if (Environment.GetEnvironmentVariable("GEMROWS_ONLY") == "221") { TaskV221(); return; }
        Task2();
        Task3();
        Task4();
        Task5();
        Task6();
        Task7(harmony);
        Task8();
        TaskFixes();
        TaskUser();
        TaskWindow();
        TaskView();
        TaskAttack();
        TaskBag();
        TaskSize();
        TaskGrid();
        TaskAuraCost();
        TaskAuraTargets();   // 2.1.0: Ziele je Support im Aura-Bereich
        TaskSingleTarget();   // 2.1.2: Battle Hymn und Following Wind unterstuetzen nur eine Aura
        TaskGrid12();   // 2.1.1: Sockel groesser, Gem-Inventar 12 x 4
        TaskReset();
        TaskMirror();
        TaskConfig();
        TaskLayout2();
        TaskShop();
        TaskChests(argPov, argManaged);
        TaskDesignA();
        TaskPov712();   // 2.0.5: PoV 7.1.2 (Transpiler-Stellen, Patch-Ziele, Hotbar-Binds, Lektionen)
        TaskPov721();   // 2.0.6: PoV 7.2.1 (GemCast.Build, Hotbar-Sockel, Speichern, SeneaL-Bridge 4.8.2)
        TaskHints();    // 2.1.3: Hinweistexte (Rechtsklick legt ins Gem-Inventar) und Meldung am Hotbar-Sockel
        TaskLesson();   // 2.1.3 fuer PoV 7.3.0: erste Gem-Lektion, Gem-Karte, Reserve, Murder
        TaskV220();     // 2.2.0 fuer PoV 7.5.1: Klickwege, Skill-Buttons, Off, Anordnung mit Buttons
        TaskLesson751(); // 2.2.0 fuer PoV 7.5.1: Lektion mit Knockback (Sonderregel)
        TaskV221();     // 2.2.1: Layout (Buttons eigene Zeile, Bridge-Ablage-Zuschlag, kleine Leinwaende), Eitr-Anzeige
    }

    static Type T(string n) { return pov.GetType(n, true); }

    /// <summary>Oeffnet alle Reihen- und Aura-Zellen (Tests der Regeln ohne Freischaltung).</summary>
    internal static object OpenAll(object b) { foreach (object c in Rows.CellsNow()) Pov.UnlockedOf(b).Add(Pov.CellId(c)); return b; }

    // PoVs Gem-Katalog laedt ausserhalb von Unity nicht (Valheim-Typen mit Standard-Schnittstellenmethoden). Die Tests bauen
    // darum Gems mit denselben Feldern nach; PoVs Regeln (Resolve, WhyNotFeed, Supports) laufen unveraendert darauf.
    internal static readonly Dictionary<string, object> Defs = new Dictionary<string, object>();

    internal static object MakeDef(string id, int role, long tags, int provides, long accepts, bool meta, string curse, bool curseHost, bool malice, bool granted)
    {
        Type t = Pov.GemDefType;
        object d = Activator.CreateInstance(t, true);
        t.GetField("Id").SetValue(d, id);
        t.GetField("Name").SetValue(d, id);
        t.GetField("Role").SetValue(d, Enum.ToObject(t.GetField("Role").FieldType, role));
        // Pruefung PoV 7.3.0 (07.12.2026): GemDef.Tags ist dort eine Property (Feld OwnTags, Getter = GemTagRows.Of(OwnTags)); bis 7.2.1 ein Feld.
        { FieldInfo ft = t.GetField("Tags") ?? t.GetField("OwnTags"); ft.SetValue(d, Enum.ToObject(ft.FieldType, tags)); }
        t.GetField("Provides").SetValue(d, Enum.ToObject(t.GetField("Provides").FieldType, provides));
        t.GetField("Accepts").SetValue(d, Enum.ToObject(t.GetField("Accepts").FieldType, accepts));
        t.GetField("Meta").SetValue(d, meta);
        t.GetField("Curse").SetValue(d, curse);
        t.GetField("CurseHost").SetValue(d, curseHost);
        t.GetField("Malice").SetValue(d, malice);
        if (granted)
        {
            FieldInfo g = t.GetField("GrantedBy");
            Type stat = Nullable.GetUnderlyingType(g.FieldType);
            g.SetValue(d, Activator.CreateInstance(g.FieldType, Enum.ToObject(stat, 1)));
        }
        Defs[id] = d;
        return d;
    }

    /// <summary>Nachgebaute Gems mit den Rollen und Merkmalen der PoV-Gems gleichen Namens.</summary>
    internal static void MakeFixtures()
    {
        MakeDef("activate-hit", Pov.RoleTrigger, 0, 1 | 2 | 4, 0, true, null, false, false, false);
        MakeDef("plain-trigger", Pov.RoleTrigger, 0, 1 | 2 | 4, 0, false, null, false, false, false);   // Trigger ohne Meta
        MakeDef("wide", Pov.RoleSupport, 0, 0, 4, false, null, false, false, false);
        MakeDef("aura-reach", Pov.RoleSupport, 0, 0, 8388608, false, null, false, false, false);   // Aura-Support (wie Far Reach)
        MakeDef("meta-spare", Pov.RoleSupport, 0, 0, 0, true, null, false, false, false);
        object rune = MakeDef("rune-aura", Pov.RoleAura, 512 | 8388608, 0, 0, false, null, false, false, false);
        ((List<KeyValuePair<string, float>>)Pov.GemDefType.GetField("Params").GetValue(rune)).Add(new KeyValuePair<string, float>("capacity", 3f));
        // PoV 7.0.1 macht Curse Cast im GemCatalog-cctor nachtraeglich zum Effekt (Tags 16777216, ByRows, CurseHost).
        MakeDef("tech-curse-cast", Pov.RoleEffect, 16777216, 0, 0, false, null, true, false, false);
        MakeDef("curse-armour", Pov.RoleEffect, 32768, 0, 0, false, "armour", false, false, false);
        MakeDef("curse-time", Pov.RoleEffect, 32768, 0, 0, false, "time", false, false, false);
        MakeDef("aura-curses", Pov.RoleAura, 8388608, 0, 0, false, null, false, true, false);
        MakeDef("spell-area", Pov.RoleEffect, 1 | 4 | 16777216, 0, 0, false, null, false, false, false);
        MakeDef("spell-granted", Pov.RoleEffect, 1 | 16777216, 0, 0, false, null, false, false, true);
    }

    /// <summary>Neue GemInstance mit eigener Iid, Rang 1.</summary>
    internal static object Inst(string defId)
    {
        object def;
        if (!Defs.TryGetValue(defId, out def)) throw new Exception("Gem fehlt in den Test-Gems: " + defId);
        return InstOf(def);
    }

    static int iidCounter;
    internal static object InstOf(object def)
    {
        object gi = Activator.CreateInstance(Pov.GemInstanceType, true);
        Pov.GemInstanceType.GetField("Def").SetValue(gi, def);
        Pov.GemInstanceType.GetField("Iid").SetValue(gi, (0x1000000000000000L + (++iidCounter)).ToString("x16"));
        Pov.GemInstanceType.GetField("Rank").SetValue(gi, 1);
        return gi;
    }

    internal static string WhyNotFeed(object trigger, object effect)
    { return (string)AccessTools.Method(Pov.GemBoardType, "WhyNotFeed").Invoke(null, new[] { trigger, effect }); }

    internal static bool Supports(object support, object target)
    { return (bool)AccessTools.Method(Pov.GemBoardType, "Supports").Invoke(null, new[] { support, target }); }

    internal static object Node(object scheme, string cell)
    {
        IDictionary nodes = Pov.NodesOf(scheme);
        return nodes.Contains(cell) ? nodes[cell] : null;
    }
}
