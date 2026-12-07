// Aufgabe 8 des 2.0-Plans: Fenster nach Entwurf A. Von oben: Freischalt-Leiste (Brands ueber den Support-Spalten, rechts
// die 4 Ring-Symbole, ganz rechts die verliehenen Gems), 8 Reihen zu 1 + 6, Aura-Bereich (Auren oben, Supports darunter,
// je unter der Support-Spalte gleicher Nummer), Gem-Inventar 8 x 6, Gesamt-DPS. Alles im Board, nichts ueberlappt.
using System;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void TaskLayout2()
    {
        System.Console.WriteLine("Fenster 2.0 (Entwurf A)");
        const float S3 = 1.732051f;
        float userRoom = RowLayout.BridgeRoom(1250f, -1.35f), userPitch = 57.1f / 0.96f;
        foreach (int homes in new[] { 0, 2, 5 })
        {
            RowBox b = RowLayout.ComputeBridge(584f, 668f, userRoom, Frame, userPitch, 36f, homes, GemStash.Size);
            string bad = "";
            // Reihenfolge von oben: Leiste, Reihen, Aura-Bereich, Gem-Inventar, Gesamt-DPS
            if (b.BarH < 2f * b.R) bad += " Leiste";
            if (Math.Abs(b.RowsTop - (b.BarTop + b.BarH)) > 0.01f) bad += " RowsTop";   // 2.0.4: Zeile der verliehenen Gems darueber
            if (Math.Abs(b.RowsH - (b.RowsTop + Rows.RowCount * (2f * b.R * RowLayout.MainK + 2f))) > 0.01f) bad += " RowsH";
            if (b.AuraTop < b.RowsH + RowLayout.RowsGap - 0.01f) bad += " AuraTop";
            float aura1;
            float ax, ay;
            RowLayout.AuraCenter(b, 5, true, out ax, out aura1);
            if (aura1 + b.R > b.AuraTop + b.AuraH + 0.01f) bad += " AuraH";
            if (b.StashY - RowLayout.StashHeadH < b.AuraTop + b.AuraH - 0.01f) bad += " StashY";
            if (RowLayout.TotalTop(b, GemStash.Size) + RowLayout.TotalLineH > b.Height + 0.01f) bad += " Total";
            // 7 Sockel je Reihe, Text rechts daneben
            if (RowLayout.SocketX(b, Rows.SlotCount - 1) + S3 * b.R / 2f > b.TextX + 0.01f) bad += " Sockel";
            if (b.RowsW > b.Width + 0.01f) bad += " Breite";
            // Auren und ihre Supports unter der Support-Spalte gleicher Nummer
            for (int k = 0; k < Rows.AuraCount; k++)
            {
                float x1, y1, x2, y2;
                RowLayout.AuraCenter(b, k, false, out x1, out y1);
                RowLayout.AuraCenter(b, k, true, out x2, out y2);
                if (Math.Abs(x1 - RowLayout.SocketX(b, k + 1)) > 0.01f || Math.Abs(x2 - x1) > 0.01f || y2 - y1 < 2f * b.R - 0.01f || y1 - b.R < b.AuraTop + RowLayout.StashHeadH - 0.01f)
                    bad += " Aura" + k;
            }
            // Leiste: Brand k ueber Support-Spalte k; Ringe rechts davon; verliehene Gems rechts, ohne Ueberlappung, im Board
            for (int k = 1; k < Rows.SlotCount; k++)
                if (Math.Abs(RowLayout.BrandX(b, k) - RowLayout.SocketX(b, k)) > 0.01f) bad += " Brand" + k;
            float side = RowLayout.BarIconSide(b);
            if (RowLayout.BarIconY(b) + side / 2f > b.BarTop + b.BarH + 0.01f || RowLayout.BarIconY(b) - side / 2f < b.BarTop - 0.01f) bad += " Symbolhoehe";
            float ringLeft = RowLayout.RingX(b, 0) - side / 2f, ringRight = RowLayout.RingX(b, 3) + side / 2f;
            if (ringLeft < RowLayout.BrandX(b, 6) + side / 2f - 0.01f) bad += " Ringe";
            if (homes > 0)
            {
                float hr = RowLayout.HomeR(b, homes);
                float left = RowLayout.HomeX(b, 0, homes) - S3 * hr / 2f, right = RowLayout.HomeX(b, homes - 1, homes) + S3 * hr / 2f;
                // 2.0.4 (Entwurf A): mittig in eigener Zeile ueber der Leiste (bis 2.0.3 rechts in der Leiste)
                if (left < -0.01f || right > b.Width + 0.01f || hr > b.R + 0.01f || hr < 0.5f * b.R) bad += " Ablage(" + left.ToString("0") + "-" + right.ToString("0") + ", R " + hr.ToString("0.0") + ")";
                if (RowLayout.HomeY(b) + hr > b.BarTop + 0.01f) bad += " Ablagehoehe";
            }
            Ok(bad.Length == 0, "Layout2_Order Ablage " + homes + " (R " + b.R.ToString("0.0") + ", Zelle " + b.Cell.ToString("0.0") + ")" + bad);
        }

        // Spieler-Einstellung (Spieltest 02:44) mit zwei verliehenen Gems. Bis 2.1.0: Zellen hoechstens 15 % kleiner als im
        // Inventar (47,6 bei R 12,2). 2.1.1 (Wunsch des Nutzers 06.12., Inventar 12 breit): Zelle = Board-Breite / 12 = 37,6,
        // R ueber 17; der Dialog fuellt den Platz und bleibt 640 breit.
        RowBox u = RowLayout.ComputeBridge(584f, 668f, userRoom, Frame, userPitch, 36f, 2, GemStash.Size);
        float w, h;
        RowLayout.BridgeDialog(u, 2, Frame, out w, out h);
        Ok(Math.Abs(u.Cell - 451.2f / RowLayout.StashCols) < 0.05f && u.R >= 17f && Math.Abs(w - 640f) < 0.5f && h <= userRoom + 0.5f,
            "Layout2_UserSetupFits (Zelle " + u.Cell.ToString("0.0") + ", R " + u.R.ToString("0.0") + ", Dialog " + w.ToString("0") + " x " + h.ToString("0.0") + ")");

        // Spieltest 2.0.0, Befund 1: leerer Rahmen ueber dem Gem-Inventar. Der Aura-Rahmen hing an der PoV-Wurzel; die Bridge
        // skaliert aber nur board, boardBox und links (ScaleBoard). Er haengt jetzt am Board und steht in Board-Koordinaten:
        // um Auren und Supports, unter der Aura-Ueberschrift, ueber der Gem-Inventar-Ueberschrift; Left/Top zaehlen nicht.
        RowBox f = u;
        f.Left = 37f;
        f.Top = 150f;
        float fx, fy, fw, fh, a0x, a0y, s5x, s5y;
        RowLayout.AuraFrame(f, out fx, out fy, out fw, out fh);
        RowLayout.AuraCenter(f, 0, false, out a0x, out a0y);
        RowLayout.AuraCenter(f, 5, true, out s5x, out s5y);
        Ok(fx <= a0x - S3 * f.R / 2f && fx + fw >= s5x + S3 * f.R / 2f && fy <= a0y - f.R && fy + fh >= s5y + f.R
            && fy >= f.AuraTop + 12f && fy + fh <= f.StashY - RowLayout.StashHeadH + 0.01f && fx >= -6f && fx + fw <= f.Width + 6f,
            "Layout2_AuraFrameInBoardSpace (" + fx.ToString("0") + "," + fy.ToString("0") + " " + fw.ToString("0") + " x " + fh.ToString("0") + ")");

        // Spieltest 2.0.0, Befund 2: Leiste winzig, man sieht nicht, dass man klicken kann. Jetzt Felder mit Rahmen (so breit wie
        // ein Support-Sockel, mit 2 Luft zum Nachbarn), Symbol darin. 2.0.4 (Entwurf A): ohne die Beschriftung "Unlock".
        float slot = RowLayout.BarSlotSide(u), icon = RowLayout.BarIconSide(u);
        Ok(slot >= S3 * u.R - 2.01f && slot <= S3 * u.R - 1f && icon >= 0.8f * slot && icon <= 0.9f * slot && slot >= 19f   // 2.0.4: Zeile der verliehenen Gems kostet ~6 % (R 13,0 -> 12,2); 2.0.1 war R 8,3
            && RowLayout.BarIconY(u) - slot / 2f >= u.BarTop - 0.01f && RowLayout.BarIconY(u) + slot / 2f <= u.BarTop + u.BarH + 0.01f,
            "Layout2_BarFramed (Feld " + slot.ToString("0.0") + ", Symbol " + icon.ToString("0.0") + ", R " + u.R.ToString("0.00") + ")");

        // 2.0.3 (Spieltest 2.0.2: "Auras ..." und "Gem inventory ..." weiter unsichtbar): Die Ueberschriften hatten 16 px Hoehe,
        // jede sichtbare Zeile 18 (Nummern 13 pt, "Total DPS"). Mit TMP-Truncate verschwindet eine Zeile ganz, die nicht in die
        // Hoehe passt. Ueberschriften so hoch wie die anderen Zeilen und nicht hoeher als ihr Kopfbereich.
        Ok(RowLayout.CaptionH >= RowLayout.TotalLineH && RowLayout.CaptionH <= RowLayout.StashHeadH,
            "Captions_TallEnoughForTheirLine (" + RowLayout.CaptionH + " von " + RowLayout.StashHeadH + ", Zeile " + RowLayout.TotalLineH + ")");

        // Ziele beim Halten eines Supports: ein Aura-Support markiert die Auren im Aura-Bereich und dessen freie Support-Plaetze
        object st = Pov.FreshBoard();
        OpenAll(st);
        Pov.CellsOf(st)["ra0"] = Inst("rune-aura");
        Pov.CellsOf(st)["rb1"] = Inst("aura-reach");
        var t = RowView.Targets(Defs["aura-reach"], st);
        int ta;
        Ok(t.TryGetValue("ra0", out ta) && ta == RowView.TargetMain && t.ContainsKey("rb0") && t.ContainsKey("rb5") && !t.ContainsKey("rb1") && !t.ContainsKey("ra1"),
            "View_AuraSupportTargets (" + string.Join(",", new System.Collections.Generic.List<string>(t.Keys).ToArray()) + ")");
        Ok(!RowView.Targets(Defs["wide"], st).ContainsKey("rb0"), "View_OtherSupportNoAuraTargets");
    }
}
