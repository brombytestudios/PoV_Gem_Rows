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
    /// <summary>Bridge-Modell: Dialog mittig bei dy (Canvas-Mitte = 0, y nach oben), Rahmen 56 oben und 96 unten um das
    /// PoV-Fenster, Board-Vergroesserung 1,25 ab dem zweiten Bild (ScaleBoard haengt das Board erst nach dem ersten Fit um).</summary>
    static string SimBridge(float canvasH, float dy, int homes, out RowBox last, out float rootH)
    {
        float maxSeen;
        int frames;
        return SimBridge(canvasH, dy, homes, 700f, false, out last, out rootH, out maxSeen, out frames);
    }

    /// <summary>knownFromStart: Gem Rows erkennt die Bridge schon beim ersten Anordnen (1.0.3), sonst erst am umgehaengten
    /// Board ab dem zweiten Bild.</summary>
    static string SimBridge(float canvasH, float dy, int homes, float startH, bool knownFromStart, out RowBox last, out float rootH,
                            out float maxSeen, out int frames)
    {
        float rootW = 600f;
        rootH = startH;
        maxSeen = rootH;
        frames = 0;
        last = new RowBox();
        bool stable = false;
        for (int frame = 0; frame < 120 && !stable; frame++)
        {
            frames = frame + 1;
            float scale = frame == 0 && !knownFromStart ? 1f : 1.25f;
            float dialogH = rootH + 152f;
            float rootTop = dy + dialogH / 2f - 56f, rootBottom = dy - dialogH / 2f + 96f;
            float maxH = RowLayout.MaxContentH(rootH, canvasH / 2f - rootTop, rootBottom + canvasH / 2f, scale, homes > 0);
            last = RowLayout.Compute(rootW, rootH, 36f, maxH, homes, GemStash.Size, scale);
            float hr = homes > 0 ? 24f + (last.Height - 16f) / 4f : 0f;
            float newH = Math.Max(400f, (last.Height + hr) * 1.25f + 148f);
            float newW = Math.Max(300f, last.Width * 1.25f + 20f);
            stable = frame > 0 && Math.Abs(newH - rootH) < 0.5f && Math.Abs(newW - rootW) < 0.5f;
            rootH = newH;
            rootW = newW;
            maxSeen = Math.Max(maxSeen, rootH);
            if (rootH > 100000f) return "laeuft weg (Fensterhoehe " + rootH.ToString("0") + " nach " + frame + " Bildern)";
        }
        if (!stable) return "nicht stabil (Fensterhoehe " + rootH.ToString("0") + ")";
        float dlg = rootH + 152f;
        if (dy + dlg / 2f > canvasH / 2f + 0.5f || dy - dlg / 2f < -canvasH / 2f - 0.5f)
            return "Dialog " + dlg.ToString("0") + " hoch passt nicht in " + canvasH;
        float hrL = homes > 0 ? 24f + (last.Height - 16f) / 4f : 0f;
        if ((last.Height + hrL) * 1.25f > rootH - 148f + 0.5f || last.Width * 1.25f > rootW - 20f + 0.5f)
            return "vergroessertes Board passt nicht ins Fenster";
        return null;
    }

    static void TaskWindow()
    {
        System.Console.WriteLine("Fenster (1.0.2)");

        // Kern der Ursache: Das Board waechst nicht mit dem Fenster, sobald die Sechsecke ihre Hoechstgroesse haben.
        RowBox a = RowLayout.Compute(800f, 2000f, 20f, 0f, 0, GemStash.Size, 1f);
        RowBox b = RowLayout.Compute(800f, 3000f, 20f, 0f, 0, GemStash.Size, 1f);
        Ok(Math.Abs(a.Height - b.Height) < 0.01f && Math.Abs(a.Width - b.Width) < 0.01f && a.Height < 1000f,
            "Layout_BoardDoesNotGrowWithWindow (" + a.Height.ToString("0") + " / " + b.Height.ToString("0") + ")");

        RowBox last;
        float rootH;
        string why = SimBridge(1080f, -32f, 0, out last, out rootH);
        Ok(why == null && last.R >= 14f, "Bridge_SettlesOnScreen (" + (why ?? "R " + last.R.ToString("0.0") + ", Fenster " + rootH.ToString("0")) + ")");
        why = SimBridge(1080f, -32f, 3, out last, out rootH);
        Ok(why == null, "Bridge_SettlesOnScreenWithGrantedGems (" + (why ?? "R " + last.R.ToString("0.0")) + ")");
        why = SimBridge(1080f, -196f, 0, out last, out rootH);   // Bridge setzt den Dialog bei angehobenem Handwerk 196 tiefer
        Ok(why == null, "Bridge_SettlesLowDialog (" + (why ?? "R " + last.R.ToString("0.0")) + ")");

        // PoVs eigenes Fenster (ohne Bridge): alles innerhalb des Fensters, wie bisher.
        RowBox p = RowLayout.Compute(520f, 700f, 36f, RowLayout.MaxContentH(700f, 100f, 100f, 1f, false), 0, GemStash.Size, 1f);
        Ok(p.Left >= 10f - 0.01f && p.Top >= 138f - 0.01f && p.Left + p.Width <= 510f + 0.01f && p.Top + p.Height <= 690f + 0.01f && p.R >= 8f,
            "Layout_PovPanelInside (R " + p.R.ToString("0.0") + ", " + p.Width.ToString("0") + " x " + p.Height.ToString("0") + ")");

        // Extra-Reihen (1.0.1): mehr Gem-Inventar-Reihen machen die Sechsecke kleiner, nicht das Board hoeher.
        RowBox e = RowLayout.Compute(520f, 700f, 36f, 0f, 0, GemStash.Size + 12, 1f);
        Ok(e.Top + e.Height <= 690f + 0.01f && e.R < p.R, "Layout_ExtraRowsFit (R " + e.R.ToString("0.0") + ")");

        // Gesamt-DPS (1.0.3): eine Zeile unter dem Gem-Inventar, innerhalb des Boards, auch mit Ablage und Extra-Reihen.
        bool totalIn = true;
        string totalWhere = "";
        foreach (int homesN in new[] { 0, 3 })
            foreach (int stashN in new[] { GemStash.Size, GemStash.Size + 12 })
            {
                RowBox tb = RowLayout.Compute(520f, 700f, 36f, 0f, homesN, stashN, 1f);
                float top = RowLayout.TotalTop(tb, homesN, stashN);
                int rowsN = (Math.Max(GemStash.Size, stashN) + GemStash.RowSize - 1) / GemStash.RowSize;
                float stashBottom = (homesN > 0 ? 24f + 2f * tb.R : 0f) + Rows.RowCount * (2f * tb.R * RowLayout.MainK + 2f) + 26f + 0.5f * tb.R + 1.5f * tb.R * rowsN;
                if (!tb.TotalBelow || top < stashBottom - 0.01f || top + RowLayout.TotalLineH > tb.Height + 0.01f) { totalIn = false; totalWhere += " " + homesN + "/" + stashN + ": " + top.ToString("0") + "+18>" + tb.Height.ToString("0"); }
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
