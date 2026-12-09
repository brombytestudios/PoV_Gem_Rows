// 2.1.1 (Wunsch des Nutzers 06.12.2026 ~17:05: "kannst du bitte bei den skill gems das inventar etwas kleiner machen und
// dafuer das UI oben groesser, man erkennt oft die gems oben drin nicht richtig"; Auswahl ~17:15: Inventar 12 breit).
// Das Gem-Inventar steht in 4 Zeilen zu 12 statt 6 zu 8; die gesparte Hoehe geht an Leiste, Reihen und Aura-Bereich. Die
// Sockel oben sind nie kleiner als das Gem-Bild im Inventar (R >= StashRK x Zelle). Speicherung und Extra-Reihen (zu 8)
// bleiben, wie sie sind.
using System;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void TaskGrid12()
    {
        System.Console.WriteLine("Fenster 2.1.1 (Sockel groesser, Gem-Inventar 12 x 4)");
        Ok(RowLayout.StashCols == 12 && GemStash.Size == 48 && GemStash.Size % RowLayout.StashCols == 0 && GemStash.RowSize == 8,
            "Grid12_Is12x4 (" + RowLayout.StashCols + " Spalten, " + GemStash.Size + " Plaetze, Extra-Reihen zu " + GemStash.RowSize + ")");

        // Spieler-Einstellung (Spieltest 05.12. 02:44: Leinwand 1250, Inventar-Zelle 57,1 / 0,96). Bis 2.1.0: R 12,19, Zelle 47,58.
        float userRoom = RowLayout.BridgeRoom(1250f, -1.35f), userPitch = 57.1f / 0.96f, boardW = (RowLayout.BridgeW - RowLayout.BridgeFrameW - RowLayout.BridgeSide) / RowLayout.BridgeK;
        RowBox u = new RowBox();
        foreach (int homes in new[] { 0, 2 })
        {
            u = RowLayout.ComputeBridge(584f, 668f, userRoom, Frame, userPitch, 36f, homes, GemStash.Size);
            float w, h;
            RowLayout.BridgeDialog(u, homes, Frame, out w, out h);
            Ok(u.R >= 17f && u.R <= RowLayout.MaxR + 0.01f && Math.Abs(u.Cell - boardW / 12f) < 0.05f && u.R >= RowLayout.StashRK * u.Cell - 0.01f
                && Math.Abs(w - 640f) < 0.5f && h <= userRoom + 0.5f,
                "Grid12_UserSetup Ablage " + homes + " (R " + u.R.ToString("0.00") + ", Zelle " + u.Cell.ToString("0.00") + ", Dialog " + w.ToString("0") + " x " + h.ToString("0.0") + ")");
        }
        Ok(u.R >= 12.19f * 1.35f && u.Cell >= 47.58f * 0.75f && u.Cell <= 47.58f * 0.85f,
            "Grid12_ClearlyLargerSocketsSomewhatSmallerCells (R x" + (u.R / 12.19f).ToString("0.00") + ", Zelle x" + (u.Cell / 47.58f).ToString("0.00") + ")");

        // Lage: 4 Zeilen zu 12, ganz im Board, unter dem Aura-Bereich, Gesamt-DPS darunter
        string bad = "";
        float x0, y0, x11, y11, x12, y12;
        RowLayout.StashCenter(u, 0, out x0, out y0);
        RowLayout.StashCenter(u, 11, out x11, out y11);
        RowLayout.StashCenter(u, 12, out x12, out y12);
        if (Math.Abs(y0 - y11) > 0.01f || Math.Abs(y12 - y0 - u.Cell) > 0.01f || Math.Abs(x12 - x0) > 0.01f || Math.Abs(x11 - x0 - 11f * u.Cell) > 0.01f) bad += " Raster";
        for (int i = 0; i < GemStash.Size; i++)
        {
            float x, y;
            RowLayout.StashCenter(u, i, out x, out y);
            if (x - u.Cell / 2f < -0.01f || x + u.Cell / 2f > u.Width + 0.01f) bad += " Breite" + i;
            if (y - u.Cell / 2f < u.StashY - 0.01f || y + u.Cell / 2f > u.StashY + 4f * u.Cell + 0.01f) bad += " Zeile" + i;
        }
        if (u.StashY - RowLayout.StashHeadH < u.AuraTop + u.AuraH - 0.01f) bad += " UnterAura";
        if (Math.Abs(RowLayout.TotalTop(u, GemStash.Size) - (u.StashY + 4f * u.Cell + RowLayout.TotalGap)) > 0.01f) bad += " TotalTop";
        if (RowLayout.TotalTop(u, GemStash.Size) + RowLayout.TotalLineH > u.Height + 0.01f) bad += " Hoehe";
        Ok(bad.Length == 0, "Grid12_FourRowsInsideTheBoard" + bad);

        // Extra-Reihen (Umzug: 8 Plaetze je Reihe im Speicher) fuellen die 5. Zeile nur zum Teil; sie liegt im Board
        RowBox ex = RowLayout.ComputeBridge(584f, 668f, userRoom, Frame, userPitch, 36f, 2, GemStash.Size + GemStash.RowSize);
        float ex55, ey55;
        RowLayout.StashCenter(ex, GemStash.Size + GemStash.RowSize - 1, out ex55, out ey55);
        Ok(Math.Abs(ey55 - (ex.StashY + 4.5f * ex.Cell)) < 0.01f && RowLayout.TotalTop(ex, GemStash.Size + GemStash.RowSize) >= ex.StashY + 5f * ex.Cell - 0.01f
            && RowLayout.TotalTop(ex, GemStash.Size + GemStash.RowSize) + RowLayout.TotalLineH <= ex.Height + 0.01f && ex.R >= RowLayout.StashRK * ex.Cell - 0.01f,
            "Grid12_ExtraRowIsFifthLine (R " + ex.R.ToString("0.00") + ", Zelle " + ex.Cell.ToString("0.00") + ")");

        // Jede Leinwand, mit und ohne verliehene Gems, mit und ohne Extra-Reihen, mit und ohne Bridge: die Sockel sind nie
        // kleiner als das Gem-Bild im Inventar, nichts unter den Mindestwerten, alles im Board und im Bildschirm
        bad = "";
        string sizes = "";
        foreach (float canvasH in new[] { 900f, 1080f, 1200f, 1250f, 1440f, 1600f, 2160f })
            foreach (int homes in new[] { 0, 2 })
                foreach (int stash in new[] { GemStash.Size, GemStash.Size + GemStash.RowSize, GemStash.Size + 3 * GemStash.RowSize })
                    for (int bridge = 0; bridge < 2; bridge++)
                    {
                        float room = RowLayout.BridgeRoom(canvasH, RowLayout.BridgeTopFallback);
                        RowBox c = bridge == 1 ? RowLayout.ComputeBridge(584f, 668f, room, Frame, RowLayout.PitchFallback, 36f, homes, stash)
                            : RowLayout.Compute(584f, 668f, RowLayout.PitchFallback, 36f, RowLayout.MaxContentH(668f, (canvasH - 668f) / 2f, (canvasH - 668f) / 2f), homes, stash);
                        string at = " " + canvasH + "/" + homes + "/" + stash + "/" + bridge;
                        if (c.R < RowLayout.StashRK * c.Cell - 0.01f) bad += at + ":kleiner";
                        // 2.2.1: passt es mit MinR/CellFloor nicht (Leinwand 900), werden beide gemeinsam kleiner (Zelle = TightCellK x R, R >= TightMinR)
                        bool tight = c.Cell < RowLayout.CellFloor - 0.01f;
                        if (tight ? (c.R < RowLayout.TightMinR - 0.01f || c.Cell > RowLayout.TightCellK * c.R + 0.01f || c.Cell < RowLayout.TightCellK * RowLayout.TightMinR - 0.01f)
                            : (c.R < RowLayout.MinR - 0.01f || c.R > RowLayout.MaxR + 0.01f || c.Cell < RowLayout.CellFloor - 0.01f)) bad += at + ":Grenzen";
                        if (c.Cell * RowLayout.StashCols > c.Width + 0.01f || c.TextX + c.TextW > c.Width + 0.01f || RowLayout.RingsRight(c) > c.Width + 0.01f) bad += at + ":Breite";
                        if (RowLayout.TotalTop(c, stash) + RowLayout.TotalLineH > c.Height + 0.01f) bad += at + ":Hoehe";
                        if (bridge == 1)
                        {
                            float w, h;
                            RowLayout.BridgeDialog(c, homes, Frame, out w, out h);
                            bool floor = c.R <= RowLayout.TightMinR + 0.01f;   // 2.2.1: ueber den Platz nur, wenn auch die enge Rechnung am Boden ist
                            if (Math.Abs(w - 640f) > 0.5f || (h > room + 0.5f && !floor)) bad += at + ":Dialog(" + h.ToString("0") + ">" + room.ToString("0") + ")";
                            if (homes == 2 && stash == GemStash.Size) sizes += " " + canvasH + ": R " + c.R.ToString("0.0") + " Zelle " + c.Cell.ToString("0.0");
                        }
                    }
        Ok(bad.Length == 0, "Grid12_SocketsNeverSmallerThanInventoryGem" + bad);
        System.Console.WriteLine("    Groessen unter der Bridge (Leinwand: Board-Einheiten):" + sizes);

        // Verliehene Gems aendern die Groessen nicht (die Zeile ist immer reserviert)
        RowBox h0 = RowLayout.ComputeBridge(584f, 668f, userRoom, Frame, userPitch, 36f, 0, GemStash.Size), h2 = RowLayout.ComputeBridge(584f, 668f, userRoom, Frame, userPitch, 36f, 2, GemStash.Size);
        Ok(Math.Abs(h0.R - h2.R) < 0.001f && Math.Abs(h0.Cell - h2.Cell) < 0.001f && Math.Abs(h0.Height - h2.Height) < 0.001f, "Grid12_SameSizeWithAndWithoutLentGems");
    }
}
