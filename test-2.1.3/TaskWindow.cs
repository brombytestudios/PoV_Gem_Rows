// 1.0.2: Spieltest 04.12. "wenn ich es öffne buggt es komplett aus dem fenster des spiels raus".
// Ursache: Die SeneaL-Bridge (SeneaLUI.PovSkills 4.6.1, GemWindow.Size) setzt in jedem Bild die Fensterhoehe auf
// 1,25 x Board-Hoehe + 148 (+ 152 Dialograhmen) und gibt sie per Fit an PoV zurueck; Gem Rows machte das Board so gross wie
// das ganze Fenster. Die Tests rechnen diese Rueckkopplung nach (Modell aus dem IL der Bridge) und pruefen die Bindung von
// GemItems.IsGem (in PoV 7.0.1 und 7.0.2 nicht in GemPlayer).
using System;
using System.Reflection;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void TaskWindow()
    {
        System.Console.WriteLine("Fenster (1.0.2, Layout seit 1.0.5)");

        // Kern der Ursache: Das Board waechst nicht mit dem Fenster, sobald Sechsecke und Zellen ihre Hoechstgroesse haben.
        // Seit 1.0.5 gilt Compute nur noch fuer PoVs eigenes Fenster (ohne Bridge); unter der Bridge siehe TaskSize.
        RowBox a = RowLayout.Compute(800f, 2000f, Pitch, 20f, 0f, 0, GemStash.Size);
        RowBox b = RowLayout.Compute(800f, 3000f, Pitch, 20f, 0f, 0, GemStash.Size);
        Ok(Math.Abs(a.Height - b.Height) < 0.01f && Math.Abs(a.Width - b.Width) < 0.01f && a.Height < 1000f,
            "Layout_BoardDoesNotGrowWithWindow (" + a.Height.ToString("0") + " / " + b.Height.ToString("0") + ")");

        // PoVs eigenes Fenster (ohne Bridge): alles innerhalb des Fensters, auch wenn es schmal ist (Zellen werden kleiner).
        foreach (float rootW in new[] { 520f, 800f })
        {
            RowBox p = RowLayout.Compute(rootW, 700f, Pitch, 36f, RowLayout.MaxContentH(700f, 100f, 100f), 0, GemStash.Size);
            Ok(p.Left >= 10f - 0.01f && p.Top >= 138f - 0.01f && p.Left + p.Width <= rootW - 10f + 0.01f && p.Top + p.Height <= 690f + 0.01f && p.R >= 8f,
                "Layout_PovPanelInside " + rootW + " (R " + p.R.ToString("0.0") + ", Zelle " + p.Cell.ToString("0.0") + ", " + p.Width.ToString("0") + " x " + p.Height.ToString("0") + ")");
        }

        // Extra-Reihen (1.0.1, seit 1.0.5 zu 8): mehr Gem-Inventar-Reihen machen die Zellen kleiner, nicht das Board hoeher.
        RowBox p8 = RowLayout.Compute(800f, 700f, Pitch, 36f, 0f, 0, GemStash.Size);
        RowBox e = RowLayout.Compute(800f, 700f, Pitch, 36f, 0f, 0, GemStash.Size + 48);
        Ok(e.Top + e.Height <= 690f + 0.01f && e.Cell < p8.Cell, "Layout_ExtraRowsFit (Zelle " + e.Cell.ToString("0.0") + " statt " + p8.Cell.ToString("0.0") + ")");

        // Gesamt-DPS (1.0.3): eine Zeile unter dem Gem-Inventar, innerhalb des Boards, auch mit Ablage und Extra-Reihen.
        bool totalIn = true;
        string totalWhere = "";
        foreach (int homesN in new[] { 0, 3 })
            foreach (int stashN in new[] { GemStash.Size, GemStash.Size + 12 })
            {
                RowBox tb = RowLayout.Compute(800f, 700f, Pitch, 36f, 0f, homesN, stashN);
                float top = RowLayout.TotalTop(tb, stashN);
                int rowsN = (Math.Max(GemStash.Size, stashN) + RowLayout.StashCols - 1) / RowLayout.StashCols;   // 2.1.1: Zeilen zu 12
                if (top < tb.StashY + rowsN * tb.Cell - 0.01f || top + RowLayout.TotalLineH > tb.Height + 0.01f) { totalIn = false; totalWhere += " " + homesN + "/" + stashN; }
            }
        Ok(totalIn, "Layout_TotalLineInside" + totalWhere);
        MethodInfo isGem = PovUi.FindIsGem();
        Ok(isGem != null && isGem.ReturnType == typeof(bool) && isGem.DeclaringType == Pov.GemItemsType, "PovUi_IsGemBinds");

        // 1.0.3 ("Fenster bleibt in der Startgroesse") ist seit 1.0.4 ersetzt: unter der Bridge waechst der Dialog einmal auf
        // den Inhalt und steht dann (Spieltest 18:05 "klein geworden"); geprueft in TaskSize (Size_*).

        // Gem in der Hand (1.0.3): eigene Anzeige am Mauszeiger, ueber allem; braucht PoVs Gem-Bild und den Zustand von
        // Ziehen (HexView.Dragging) und Anheben (GemHand.Lifted).
        string miss = GemHandView.Missing();
        Ok(miss == null, "Hand_BindsPov" + (miss == null ? "" : " (fehlt: " + miss + ")"));
        Ok(GemHandView.Source("r1s2", "r0s0") == "r1s2" && GemHandView.Source(null, "r0s0") == "r0s0" && GemHandView.Source("", null) == null,
            "Hand_DragBeforeLift");
    }
}
