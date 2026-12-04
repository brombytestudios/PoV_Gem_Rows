// 1.0.4, Spieltest 18:05 (Hauptchat): "Das Menü ist irgendwie klein geworden.. bitte korrigieren". Wunsch: so gross wie
// 1.0.2 vor dem Wachsen, aber stabil.
// Ursache (IL SeneaL_PoV_Bridge, GemWindow.Size/ScaleBoard/HomeRow; SeneaL-UI Dialog): Die Bridge oeffnet den Dialog mit
// 640 x 820 (PoV-Fenster 584 x 668). 1.0.3 passte den Inhalt samt Bridge-Vergroesserung 1,25 in dieses Startfenster und
// teilte mit verliehenen Gems noch einmal durch 1,25 (HomeRow: (Board - 16) / 4 + 24). Mit den zwei Fireballs der Staebe
// landete R auf dem Minimum 8. 1.0.4: Unter der Bridge richtet sich R nach dem Startfenster ohne Vergroesserung (wie 1.0.2
// im ersten Bild), gedeckelt durch den Bildschirm (MaxContentH) und PoVs Taschen-Icon; das aktuelle Fenster zaehlt nur noch
// fuer die Lage. Damit haengt R nicht am Fenster: die Bridge vergroessert den Dialog einmal, danach bleibt alles stehen.
// Der Dialog ist mittig verankert (Ui.Center), waechst also nach oben und unten gleich.
using System;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    const float OpenW = 584f, OpenH = 668f;

    /// <summary>Bridge-Modell ab dem Oeffnen: Dialog mittig bei dy, Rahmen 56 oben und 96 unten, Breite mindestens die des
    /// Startfensters (Reiter-Leiste). Gem Rows rechnet mit ComputeBridge (Startfenster, Bildschirmgrenze, aktuelles Fenster).</summary>
    static string SimOpen(float canvasH, float dy, int homes, out RowBox last, out float rootH, out float maxSeen, out int frames)
    {
        float rootW = OpenW;
        rootH = OpenH;
        maxSeen = rootH;
        frames = 0;
        last = new RowBox();
        bool stable = false;
        for (int frame = 0; frame < 60 && !stable; frame++)
        {
            frames = frame + 1;
            float dialogH = rootH + 152f;
            float rootTop = dy + dialogH / 2f - 56f, rootBottom = dy - dialogH / 2f + 96f;
            float maxH = RowLayout.MaxContentH(rootH, canvasH / 2f - rootTop, rootBottom + canvasH / 2f, 1.25f, homes > 0);
            last = RowLayout.ComputeBridge(rootW, rootH, OpenW, OpenH, 36f, maxH, homes, GemStash.Size);
            float hr = homes > 0 ? 24f + (last.Height - 16f) / 4f : 0f;
            float newH = Math.Max(400f, (last.Height + hr) * 1.25f + 148f);
            float newW = Math.Max(OpenW, last.Width * 1.25f + 20f);
            stable = frame > 0 && Math.Abs(newH - rootH) < 0.5f && Math.Abs(newW - rootW) < 0.5f;
            rootH = newH;
            rootW = newW;
            maxSeen = Math.Max(maxSeen, rootH);
        }
        if (!stable) return "nicht stabil (Fensterhoehe " + rootH.ToString("0") + ")";
        float dlg = rootH + 152f;
        if (dy + dlg / 2f > canvasH / 2f + 0.5f || dy - dlg / 2f < -canvasH / 2f - 0.5f)
            return "Dialog " + dlg.ToString("0") + " hoch passt nicht in " + canvasH;
        if (last.Left < 10f - 0.01f || last.Left + last.Width > rootW - 10f + 0.01f) return "Board breiter als das Fenster";
        return null;
    }

    static string SizeNote(string why, RowBox last, float rootH, float maxSeen, int frames)
    {
        return why ?? ("R " + last.R.ToString("0.0") + ", Fenster " + rootH.ToString("0") + ", hoechstens " + maxSeen.ToString("0") + ", " + frames + " Bilder");
    }

    static void TaskSize()
    {
        System.Console.WriteLine("Fenstergroesse (1.0.4)");
        RowBox last;
        float rootH, maxSeen;
        int frames;

        // Spieltest: zwei verliehene Fireballs, 1080 hoch. 1.0.3 kam auf R 8 (Minimum). Hier begrenzt der Bildschirm (die
        // Bridge rechnet fuer die Ablage (Board - 16) / 4 + 24 dazu): R 10,9, der Dialog nutzt die Bildschirmhoehe.
        string why = SimOpen(1080f, -32f, 2, out last, out rootH, out maxSeen, out frames);
        Ok(why == null && last.R >= 10.5f && frames <= 3 && maxSeen <= rootH + 0.5f, "Size_BigWithGrantedGems (" + SizeNote(why, last, rootH, maxSeen, frames) + ")");

        why = SimOpen(1080f, -32f, 0, out last, out rootH, out maxSeen, out frames);
        Ok(why == null && last.R >= 15f && frames <= 3 && maxSeen <= rootH + 0.5f, "Size_BigWithoutGrantedGems (" + SizeNote(why, last, rootH, maxSeen, frames) + ")");

        // Wie 1.0.2 vor dem Wachsen: auf einem hohen Bildschirm genau so gross wie PoVs Startfenster ohne Vergroesserung.
        RowBox first102 = RowLayout.Compute(OpenW, OpenH, 36f, 0f, 2, GemStash.Size, 1f);
        why = SimOpen(1440f, -32f, 2, out last, out rootH, out maxSeen, out frames);
        Ok(why == null && Math.Abs(last.R - first102.R) < 0.05f && frames <= 3,
            "Size_Like102FirstFrame (1.0.2 R " + first102.R.ToString("0.0") + "; " + SizeNote(why, last, rootH, maxSeen, frames) + ")");

        // Kleiner Bildschirm: kleiner, aber der Dialog bleibt auf dem Bildschirm und steht still.
        why = SimOpen(900f, -32f, 2, out last, out rootH, out maxSeen, out frames);
        Ok(why == null && frames <= 3, "Size_SmallScreenFits (" + SizeNote(why, last, rootH, maxSeen, frames) + ")");

        // Handwerk angehoben (Bridge setzt den Dialog 196 tiefer): passt und steht still. Mit verliehenen Gems passt der
        // Dialog dort selbst mit R 8 nicht (Bridge-Zuschlag fuer die Ablage), wie schon in 1.0.2/1.0.3; geprueft wie in 1.0.2 ohne.
        why = SimOpen(1080f, -196f, 0, out last, out rootH, out maxSeen, out frames);
        Ok(why == null && frames <= 3, "Size_LowDialogFits (" + SizeNote(why, last, rootH, maxSeen, frames) + ")");

        // R haengt nicht am aktuellen Fenster: ein groesseres oder kleineres Fenster aendert nur die Lage.
        RowBox s1 = RowLayout.ComputeBridge(584f, 668f, OpenW, OpenH, 36f, 500f, 2, GemStash.Size);
        RowBox s2 = RowLayout.ComputeBridge(700f, 900f, OpenW, OpenH, 36f, 500f, 2, GemStash.Size);
        Ok(Math.Abs(s1.R - s2.R) < 0.001f && Math.Abs(s1.Height - s2.Height) < 0.01f && Math.Abs((s2.Left + s2.Width / 2f) - 350f) < 0.01f,
            "Size_IndependentOfCurrentWindow (R " + s1.R.ToString("0.0") + " / " + s2.R.ToString("0.0") + ")");
    }
}
