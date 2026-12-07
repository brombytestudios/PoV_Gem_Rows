// 2.0.4 (Nutzer 05.12.2026 "Ja, angleichen", nach dem Abgleich mit Docs\GemRows-Freischaltung-Entwurf-A.png): das Gem-Fenster
// wie Entwurf A. Verliehene Gems mittig in einer eigenen Zeile ueber der Leiste; unter jedem Brand ein Haken (offen) oder ein
// Schloss (zu); keine Beschriftung "Unlock"; "Auras" und "Supports" links im Aura-Bereich; Ueberschriften in gesperrten
// Grossbuchstaben; Klick auf ein Schloss zeigt ein Kosten-Fenster mit Bestand und einem Unlock-Knopf, der erst geht, wenn
// alles da ist.
using System;
using System.Collections.Generic;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void TaskDesignA()
    {
        System.Console.WriteLine("Entwurf A angeglichen (2.0.4)");
        const float S3 = 1.732051f;
        float room = RowLayout.BridgeRoom(1250f, -1.35f), pitch = 57.1f / 0.96f;

        foreach (int homes in new[] { 0, 2, 5 })
        {
            RowBox b = RowLayout.ComputeBridge(584f, 668f, room, Frame, pitch, 36f, homes, GemStash.Size);
            string bad = "";
            float slot = RowLayout.BarSlotSide(b);
            // Reihenfolge: (verliehene Gems), Leiste, Reihen
            if (Math.Abs(b.RowsTop - (b.BarTop + b.BarH)) > 0.01f) bad += " RowsTop";
            if (Math.Abs(b.BarTop - (RowLayout.HomeLineK * b.R + 2f)) > 0.01f) bad += " BarTop";   // immer reserviert (Fenstergroesse haengt nicht an den Gems)
            if (RowLayout.BarIconY(b) - slot / 2f < b.BarTop - 0.01f || RowLayout.BarIconY(b) + slot / 2f > b.BarTop + b.BarH + 0.01f) bad += " Leiste";
            if (homes > 0)
            {
                float hr = RowLayout.HomeR(b, homes), y = RowLayout.HomeY(b);
                float mid = (RowLayout.HomeX(b, 0, homes) + RowLayout.HomeX(b, homes - 1, homes)) / 2f;
                float left = RowLayout.HomeX(b, 0, homes) - S3 * hr / 2f, right = RowLayout.HomeX(b, homes - 1, homes) + S3 * hr / 2f;
                if (Math.Abs(mid - b.Width / 2f) > 0.5f) bad += " mittig(" + mid.ToString("0") + "/" + (b.Width / 2f).ToString("0") + ")";
                if (y - hr < -0.01f || y + hr > b.BarTop + 0.01f) bad += " Zeile";
                if (left < -0.01f || right > b.Width + 0.01f || hr > b.R + 0.01f) bad += " Breite";
            }
            // Haken/Schloss mittig unter dem Brand, halb auf dem Feld, ganz in der Leiste
            float my = RowLayout.BarMarkY(b), ms = RowLayout.BarMarkSide(b);
            if (Math.Abs(my - (RowLayout.BarIconY(b) + slot / 2f)) > 0.01f || ms < 6f || my + ms / 2f > b.BarTop + b.BarH + 0.01f) bad += " Marke";
            // "Auras"/"Supports" links vor der ersten Aura-Spalte
            float lw = RowLayout.AuraLabelW(b);
            if (lw < 24f || lw + 4f > RowLayout.SocketX(b, 1) - S3 * b.R / 2f + 0.01f) bad += " AuraLabel(" + lw.ToString("0") + ")";
            // Kosten-Fenster unter der Leiste, im Board, lesbar breit; Anker je Schritt
            foreach (Step s in new[] { Step.Col1, Step.Col6, Step.Ring6, Step.Rows78 })
            {
                float ax = RowLayout.StepAnchorX(b, s), x, y, w, h;
                RowLayout.CostPanel(b, ax, 5, out x, out y, out w, out h);
                if (x < -0.01f || x + w > b.Width + 0.01f || y < b.RowsTop - 0.01f || y + h > b.Height + 0.01f || w < 200f || h < 120f)
                    bad += " Kosten" + s + "(" + x.ToString("0") + "," + y.ToString("0") + "," + w.ToString("0") + "," + h.ToString("0") + ")";
            }
            Ok(bad.Length == 0, "DesignA_Layout Ablage " + homes + " (R " + b.R.ToString("0.0") + ", Zelle " + b.Cell.ToString("0.0") + ")" + bad);
        }
        RowBox a = RowLayout.ComputeBridge(584f, 668f, room, Frame, pitch, 36f, 0, GemStash.Size);
        Ok(Math.Abs(RowLayout.StepAnchorX(a, Step.Col3) - RowLayout.BrandX(a, 3)) < 0.01f && Math.Abs(RowLayout.StepAnchorX(a, Step.Ring4) - RowLayout.RingX(a, 1)) < 0.01f
            && Math.Abs(RowLayout.StepAnchorX(a, Step.Rows78) - a.Width / 2f) < 0.01f, "DesignA_StepAnchor");

        // Haken offen, Schloss gold (bezahlbar), Schloss (zu)
        Ok(UnlockShop.MarkOf(true, false) == UnlockShop.MarkCheck && UnlockShop.MarkOf(true, true) == UnlockShop.MarkCheck
            && UnlockShop.MarkOf(false, true) == UnlockShop.MarkLockReady && UnlockShop.MarkOf(false, false) == UnlockShop.MarkLock, "DesignA_MarkKinds");

        // Ueberschriften wie "AURAS  3 / 4 open ..." und "GEM INVENTORY  12 / 48"
        string cap = UnlockShop.CaptionText("Auras", "3 / 4 open");
        Ok(cap.Contains("AURAS") && cap.Contains("<cspace=") && cap.Contains("<color=#7fb6ff>3 / 4 open</color>") && !cap.Contains("Auras"),
            "DesignA_CaptionStyle (" + cap + ")");

        // Kosten-Fenster: Knopf "Unlock" erst, wenn alles da ist; sonst sagt er, was fehlt
        var lines = new List<UnlockLine>
        {
            new UnlockLine { Key = Cost.LevelKey, Name = "Character level", Have = 118, Need = 130 },
            new UnlockLine { Key = "TrophySeekerQueen", Name = "The Queen trophy", Have = 1, Need = 1 },
            new UnlockLine { Key = "PT_BrandQueen", Name = "Queen's Brand", Have = 0, Need = 1 },
            new UnlockLine { Key = "Eitr", Name = "Refined eitr", Have = 10, Need = 10 },
            new UnlockLine { Key = "BlackCore", Name = "Black core", Have = 3, Need = 5 },
        };
        bool ready;
        string btn = UnlockShop.ButtonText(lines, out ready);
        Ok(!ready && btn == "Unlock · missing level 130, 1 Queen's Brand, 2 Black core", "DesignA_ButtonSaysWhatIsMissing (" + btn + ")");
        foreach (UnlockLine l in lines) l.Have = l.Need;
        btn = UnlockShop.ButtonText(lines, out ready);
        Ok(ready && btn == "Unlock", "DesignA_ButtonReadyWhenAllThere (" + btn + ")");
        string note = UnlockShop.CostNote(Step.Col5, 130);
        Ok(note.Contains("Opens socket 5") && note.Contains("130") && note.Contains("used up"), "DesignA_CostNote (" + note + ")");
    }
}
