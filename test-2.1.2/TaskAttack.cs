// 1.0.4, Hauptchat 04.12. nach dem Befund zur ersten DPS-Zeile ("andere 7691 (8)"): Treffer aus Angriffs-Gems (Valheims
// Waffenangriff, den PoV ueber AltAttacks/GemTechniques ersetzt) zaehlen fuer ihre Reihe; normale Waffentreffer bleiben
// "andere" und zaehlen nur in der Gesamt-DPS. Valheims Attack/Projectile laden offline nicht: getestet wird die Rechnung
// ohne Valheim-Typen (Beginn/Ende eines Schlags mit Knoten, Projektil-Markierung, Einordnung) und PoVs Bindung.
using System;
using System.Collections;
using System.Collections.Generic;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void TaskAttack()
    {
        System.Console.WriteLine("Angriffs-Gems (1.0.4)");

        // PoVs Zuordnung Angriff -> Gem (AltAttacks.MadeBy, GemTechniques.NodeOfAttack) ist in PoV 7.0.2 vorhanden.
        string miss = DpsMeter.AttackMissing();
        Ok(miss == null, "Swing_BindsPov" + (miss == null ? "" : " (fehlt: " + miss + ")"));

        if (!Defs.ContainsKey("tech-strike")) MakeDef("tech-strike", Pov.RoleTechnique, 0, 0, 0, false, null, false, false, false);
        object b = Pov.FreshBoard();
        Pov.CellsOf(b)["r2s0"] = Inst("tech-strike");
        object node = Node(Pov.Resolve(b, 100f, 100f, 1f, 100f), "r2s0");
        var hit = new object();

        // Schlag mit Technik in Reihe 3: Treffer waehrend des Schlags gehoeren zu Reihe 3, danach wieder zu keiner.
        DpsMeter.Swing prev = DpsMeter.AttackBegin(true, node);
        int during = DpsMeter.RowFor(hit);
        bool weaponDuring = DpsMeter.WeaponNow;
        DpsMeter.SwingEnd(prev);
        Ok(node != null && during == 2 && weaponDuring && DpsMeter.RowFor(hit) == -1 && !DpsMeter.WeaponNow,
            "Swing_TechniqueRowDuringAttack (" + during + ")");

        // Normaler Schlag ohne Technik: keine Reihe, aber als Waffentreffer erkannt.
        prev = DpsMeter.AttackBegin(true, null);
        Ok(DpsMeter.RowFor(hit) == -1 && DpsMeter.WeaponNow, "Swing_PlainSwingIsWeapon");
        DpsMeter.SwingEnd(prev);

        // Schlaege anderer (Mitspieler, Gegner) aendern nichts.
        prev = DpsMeter.AttackBegin(false, node);
        Ok(DpsMeter.RowFor(hit) == -1 && !DpsMeter.WeaponNow, "Swing_NotMine");
        DpsMeter.SwingEnd(prev);

        // Projektil aus dem Schlag (Bogen, Wurf): traegt Reihe bzw. "Waffe" bis zum Einschlag.
        object arrow = new object(), plainArrow = new object();
        prev = DpsMeter.AttackBegin(true, node);
        DpsMeter.Shot(arrow);
        DpsMeter.SwingEnd(prev);
        prev = DpsMeter.AttackBegin(true, null);
        DpsMeter.Shot(plainArrow);
        DpsMeter.SwingEnd(prev);
        DpsMeter.Swing p1 = DpsMeter.ShotHitBegin(arrow);
        bool arrowOk = DpsMeter.RowFor(hit) == 2 && DpsMeter.WeaponNow;
        DpsMeter.SwingEnd(p1);
        DpsMeter.Swing p2 = DpsMeter.ShotHitBegin(plainArrow);
        bool plainOk = DpsMeter.RowFor(hit) == -1 && DpsMeter.WeaponNow;
        DpsMeter.SwingEnd(p2);
        Ok(arrowOk && plainOk && DpsMeter.RowFor(hit) == -1 && !DpsMeter.WeaponNow, "Swing_ShotKeepsRow");

        // Einordnung und Log-Zeile: Waffentreffer ohne Gem bleiben "andere" (nur Gesamt-DPS), die Zeile nennt sie extra.
        var f = new FightLog();
        DpsMeter.Count(f, 2, 300f, DpsMeter.KindRest, 0f);
        DpsMeter.Count(f, -1, 500f, DpsMeter.KindWeapon, 1f);
        DpsMeter.Count(f, -1, 200f, DpsMeter.KindRest, 1f);
        f.Tick(10f);
        string line = f.Summary();
        Ok(f.Dps(2) == 300f && f.TotalDps == 1000f && line.Contains("andere 700 (2") && line.Contains("Waffe ohne Gem 500 (1)"),
            "Fight_WeaponHitsStayOther (" + line + ")");

        // Spieltest 17:5x: "Reihe 1: 0 (1 Treffer)" - der Treffer hatte unter 0,5 Schaden (PoV nimmt den Grundschaden eines
        // Zaubers aus der Waffe in der Hand, nur dessen Schadensart). Kleine Werte mit einer Nachkommastelle, damit 0,4 nicht
        // wie 0 aussieht; grosse wie bisher ganz.
        var small = new FightLog();
        small.Hit(0, 0.4f, 0f);
        small.Other(1200f, DpsMeter.KindWeapon, 0.5f);
        small.Tick(10f);
        string sl = small.Summary();
        Ok(sl.Contains("Reihe 1: 0.4 (1 Treffer)") && sl.Contains("Reihen 0.4 [") && sl.Contains("Waffe ohne Gem 1200 (1)")
            && DpsMeter.Format(0.4f) == "DPS 0.4" && DpsMeter.Format(844.3f) == "DPS 844" && DpsMeter.Format(0f) == "DPS 0",
            "Fight_SmallDamageVisible (" + sl + " | " + DpsMeter.Format(0.4f) + ")");
    }
}
