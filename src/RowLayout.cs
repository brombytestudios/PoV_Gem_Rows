// PoV Gem Rows: Anordnung des Reihen-Fensters als reine Rechnung (offline testbar, Entwurf Abschnitt 14).
// Seit 1.0.2 ist das Board-Rechteck kompakt (nur so gross wie der Inhalt, in der Fenstermitte), wie bei PoVs eigenem Board.
// Grund: Die SeneaL-Bridge (SeneaLUI.PovSkills, GemWindow.Size) setzt in jedem Bild die Fenstergroesse aus der Board-Groesse
// (1,25 x Board + 148 bzw. + 20) und gibt sie per Fit an PoV zurueck. Ein Board so gross wie das Fenster liess das Fenster
// darum mit jedem Bild um ein Viertel wachsen (Spieltest 04.12.: "buggt komplett aus dem fenster des spiels raus").
using System;

namespace Senfdeckel.PoVGemRows
{
    /// <summary>Board-Rechteck im PoV-Fenster (Wurzel-Koordinaten, y nach unten) und Sechseck-Radius.</summary>
    public struct RowBox
    {
        public float R, Left, Top, Width, Height, TextX, TextW;
        /// <summary>Gesamt-DPS als eigene Zeile unter dem Gem-Inventar; false = zu eng, sie steht rechts in dessen Ueberschrift.</summary>
        public bool TotalBelow;
    }

    public static class RowLayout
    {
        public const float Top0 = 138f, MainK = 1.12f, NumW = 18f, MinR = 8f;
        /// <summary>SeneaL-Dialograhmen um das PoV-Fenster (oben 26 + 30, unten 18 + 50 + 28) plus etwas Luft.</summary>
        public const float BridgeFrame = 104f;
        const float Sqrt3 = 1.732051f;

        /// <summary>rootW/rootH: PoV-Fenster (root.sizeDelta). rCap: groesster Radius (PoV: nach dem Taschen-Icon).
        /// maxH: hoechstens so hoch darf der Inhalt werden (0 = keine Grenze, siehe MaxContentH). scale: Vergroesserung des
        /// Boards durch die SeneaL-Bridge (1 = PoVs eigenes Fenster). Seit 1.0.3 passt der Inhalt mit dieser Vergroesserung in
        /// das jetzige Fenster: die Bridge rechnet daraus dieselbe (oder eine kleinere) Fenstergroesse, das Fenster waechst nie.</summary>
        public static RowBox Compute(float rootW, float rootH, float rCap, float maxH, int homeCount, int stashCount, float scale)
        {
            float W = Math.Max(300f, rootW), H = Math.Max(400f, rootH);
            float availH = H - Top0 - 10f, availW = W - 20f;
            float fitH = availH, fitW = availW;
            if (scale > 1.001f)
            {
                fitW = availW / scale;
                fitH = availH / scale;
                if (homeCount > 0) fitH = (fitH - 20f) / 1.25f;   // Bridge-Zuschlag fuer die Ablage: (Board - 16) / 4 + 24
            }
            int stashRows = (Math.Max(GemStash.Size, stashCount) + GemStash.RowSize - 1) / GemStash.RowSize;
            // Hoehe = fixedH + perR * R: Ablage (18 + 2R + 6), Reihen (je 2 R x 1,12 + 2), Abstand und Ueberschrift (26),
            // Gem-Inventar (versetzte Zeilen: R + 1,5 R je weitere Zeile + R), 4 Luft, Gesamt-DPS-Zeile (1.0.3, 18 + 4).
            // Reicht der Platz fuer die Gesamtzeile nur mit Sechsecken unter MinR, rueckt sie in die Ueberschrift des
            // Gem-Inventars (sonst wuerde das Fenster unter der Bridge wachsen).
            float fixedBase = (homeCount > 0 ? 24f : 0f) + 2f * Rows.RowCount + 26f + 4f;
            float perR = (homeCount > 0 ? 2f : 0f) + Rows.RowCount * 2f * MainK + 0.5f + 1.5f * stashRows;
            float rW = (fitW - NumW - 14f - 110f) / (Sqrt3 * MainK + 5f * Sqrt3);   // Status/DPS mindestens 110 breit
            float withLine = fixedBase + TotalLineH + 4f;
            float r = Radius(withLine, perR, fitH, rW, rCap, maxH);
            bool below = true;
            if (r < MinR)
            {
                float r2 = Radius(fixedBase, perR, fitH, rW, rCap, maxH);
                if (r2 > r) { r = r2; below = false; }
            }
            float fixedH = below ? withLine : fixedBase;
            var b = new RowBox();
            b.TotalBelow = below;
            b.R = Math.Max(MinR, r);
            b.TextX = NumW + Sqrt3 * b.R * MainK + 6f + 5f * Sqrt3 * b.R + 8f;
            // Status/DPS bekommen den Rest der Breite (110 bis 220), nicht einen Anteil der Fensterbreite: sonst wuerde das
            // Fenster unter der Bridge Bild fuer Bild schmaler (1.0.3).
            float textW = Math.Min(220f, Math.Max(110f, fitW - b.TextX));
            b.TextW = textW;
            b.Width = Math.Max(b.TextX + textW, 6.5f * Sqrt3 * b.R);
            b.Height = fixedH + perR * b.R;
            b.Left = 10f + (availW - b.Width) / 2f;
            b.Top = Top0 + Math.Max(0f, (availH - b.Height) / 2f);
            return b;
        }

        /// <summary>Unter der SeneaL-Bridge (seit 1.0.4): R richtet sich nach dem Startfenster der Bridge (openW/openH, PoV-Fenster
        /// beim Oeffnen) ohne deren Vergroesserung, wie 1.0.2 im ersten Bild; gedeckelt durch den Bildschirm (maxH, mit
        /// Vergroesserung und Ablage-Zuschlag der Bridge gerechnet, MaxContentH) und rCap. Das aktuelle Fenster (rootW/rootH)
        /// bestimmt nur die Lage. So haengt R nicht am Fenster, das die Bridge aus dem Board macht: sie vergroessert den Dialog
        /// einmal, danach steht alles. 1.0.3 passte den Inhalt mit 1,25 (und mit verliehenen Gems noch einmal 1,25) in das
        /// jetzige Fenster; mit verliehenen Gems landete R dabei auf dem Minimum (Spieltest 18:05 "klein geworden").</summary>
        public static RowBox ComputeBridge(float rootW, float rootH, float openW, float openH, float rCap, float maxH, int homeCount, int stashCount)
        {
            RowBox b = Compute(openW, openH, rCap, maxH, homeCount, stashCount, 1f);
            float availW = Math.Max(300f, rootW) - 20f, availH = Math.Max(400f, rootH) - Top0 - 10f;
            b.Left = 10f + (availW - b.Width) / 2f;
            b.Top = Top0 + Math.Max(0f, (availH - b.Height) / 2f);
            return b;
        }

        /// <summary>Startfenster der Bridge, wenn ihr Wert nicht lesbar ist: Dialog 640 x 820 (Window.W/H) minus Rahmen
        /// (Dialog.InnerW = W - 56, ContentH = H - 152).</summary>
        public const float BridgeOpenW = 584f, BridgeOpenH = 668f, BridgeFrameW = 56f, BridgeFrameH = 152f;

        static float Radius(float fixedH, float perR, float fitH, float rW, float rCap, float maxH)
        {
            float r = Math.Min(Math.Min((fitH - fixedH) / perR, rW), rCap);
            if (maxH > 0f) r = Math.Min(r, (maxH - fixedH) / perR);
            return r;
        }

        public const float TotalLineH = 18f;

        /// <summary>Oberkante der Gesamt-DPS-Zeile (1.0.3), 4 unter dem Gem-Inventar; gleiche Rechnung wie RowPanel.Arrange.</summary>
        public static float TotalTop(RowBox b, int homeCount, int stashCount)
        {
            int stashRows = (Math.Max(GemStash.Size, stashCount) + GemStash.RowSize - 1) / GemStash.RowSize;
            return (homeCount > 0 ? 24f + 2f * b.R : 0f) + Rows.RowCount * (2f * b.R * MainK + 2f) + 26f + 0.5f * b.R + 1.5f * b.R * stashRows + 4f;
        }

        /// <summary>Groesste Inhaltshoehe, mit der das Fenster in den Bildschirm passt. rootH: Hoehe des PoV-Fensters; up/down:
        /// freier Platz darueber und darunter bis zum Bildschirmrand (Einheiten des Fensters). scale: Vergroesserung des Boards
        /// durch die SeneaL-Bridge (1 = PoVs eigenes Fenster, dann gilt nur dessen Hoehe). Die Bridge waechst mittig, darum
        /// zaehlt der knappere Rand doppelt; mit verliehenen Gems rechnet sie noch eine Ablage-Zeile (Board - 16) / 4 + 24 dazu.
        /// 0 = keine Grenze.</summary>
        public static float MaxContentH(float rootH, float up, float down, float scale, bool homes)
        {
            bool bridge = scale > 1.001f;
            float rootMax = rootH + 2f * (Math.Min(up, down) - (bridge ? BridgeFrame : 0f));
            float area = rootMax - Top0 - 10f;
            if (!bridge) return Math.Max(1f, area);
            float h = area / scale;
            if (homes) h = (h - 20f) / 1.25f;   // h + (h - 16) / 4 + 24 = 1,25 h + 20
            return Math.Max(1f, h);
        }
    }
}
