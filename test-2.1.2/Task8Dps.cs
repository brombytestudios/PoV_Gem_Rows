// Aufgabe 8: DPS des letzten Kampfes je Reihe (nur der Rechenteil; die Zuordnung der Treffer laeuft nur im Spiel).
using System;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void Task8()
    {
        System.Console.WriteLine("Aufgabe 8");
        var log = new FightLog();
        log.Hit(0, 100f, 0f);
        log.Hit(0, 100f, 1f);
        log.Hit(0, 100f, 2f);
        log.Tick(7.1f);
        float? d0 = log.Dps(0), d1 = log.Dps(1);
        Ok(d0.HasValue && Math.Abs(d0.Value - 150f) < 0.001f && !d1.HasValue, "Fight_DpsOverFight (" + d0 + ", " + d1 + ")");

        log.Hit(0, 50f, 20f);
        float? d2 = log.Dps(0);
        Ok(d2.HasValue && Math.Abs(d2.Value - 50f) < 0.001f, "Fight_NewFightReplacesOld (" + d2 + ")");

        log.Hit(1, 30f, 23f);   // noch derselbe Kampf (3 s Pause): Dauer 20..23 = 3 s
        float? d3 = log.Dps(1);
        Ok(d3.HasValue && Math.Abs(d3.Value - 10f) < 0.001f && Math.Abs(log.Dps(0).Value - 50f / 3f) < 0.001f, "Fight_SharedDuration (" + d3 + ")");

        Ok(DpsMeter.Format(844.4f) == "DPS 844" && DpsMeter.Format(null) == "\u2013", "Dps_TextFormat (" + DpsMeter.Format(844.4f) + ")");
    }
}
