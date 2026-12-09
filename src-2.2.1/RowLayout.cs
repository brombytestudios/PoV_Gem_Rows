// PoV Gem Rows: Anordnung des Reihen-Fensters als reine Rechnung (offline testbar, Entwurf Abschnitt 14).
// Seit 1.0.2 ist das Board-Rechteck kompakt (nur so gross wie der Inhalt, in der Fenstermitte), wie bei PoVs eigenem Board.
// Grund: Die SeneaL-Bridge (SeneaLUI.PovSkills, GemWindow.Size) setzt in jedem Bild die Fenstergroesse aus der Board-Groesse
// (1,25 x Board + 148 bzw. + 20) und gibt sie per Fit an PoV zurueck. Ein Board so gross wie das Fenster liess das Fenster
// darum mit jedem Bild um ein Viertel wachsen (Spieltest 04.12.: "buggt komplett aus dem fenster des spiels raus").
// Seit 1.0.5 haengt die Groesse unter der Bridge nur an festen Werten (Messlauf 05.12., siehe Abschnitt 1.0.5 unten).
using System;

namespace Senfdeckel.PoVGemRows
{
    /// <summary>Board-Rechteck im PoV-Fenster (Wurzel-Koordinaten, y nach unten) und Sechseck-Radius.</summary>
    public struct RowBox
    {
        public float R, Left, Top, Width, Height, TextX, TextW;
        /// <summary>Gesamt-DPS als eigene Zeile unter dem Gem-Inventar; false = zu eng, sie steht rechts in dessen Ueberschrift.</summary>
        public bool TotalBelow;
        /// <summary>1.0.5: Zelle des Gem-Inventars (Raster StashCols breit: 12 seit 2.1.1, davor 8), Radius des Gem-Bilds darin, Lage des Rasters, Breite der Reihen.
        /// RowsH: Unterkante der Reihen.</summary>
        public float Cell, StashR, StashX, StashY, RowsW, RowsH;
        /// <summary>2.0.0 (Entwurf A): Hoehe der Freischalt-Leiste (ganz oben, mit den verliehenen Gems rechts), Oberkante der
        /// Reihen, Oberkante und Hoehe des Aura-Bereichs (Ueberschrift + Auren + Supports).</summary>
        public float BarH, RowsTop, AuraTop, AuraH;
        /// <summary>2.0.1 (Spieltest, Befund 3): Hoehe, die das Board der Bridge meldet (board.sizeDelta.y). Die Bridge rechnet
        /// fuer verliehene Gems HomeRow = 24 + (H - 16) / 4 darunter, Gem Rows zeigt sie aber oben in der Leiste. Mit
        /// Declared = (Height - 20) / 1,25 ist Declared + HomeRow = Height: der Dialog umrahmt genau den Inhalt, und
        /// ScaleBoard zentriert ihn richtig. Ohne verliehene Gems gleich Height.</summary>
        public float Declared;
        /// <summary>2.0.4 (Entwurf A): Oberkante der Freischalt-Leiste; darueber die Zeile der verliehenen Gems (ohne sie 0).</summary>
        public float BarTop;
        /// <summary>2.2.0 (PoV 7.5.1, Entscheidung des Nutzers "Eigener Platz"): PoVs Skill-Buttons in der Zeile der Gem-Inventar-
        /// Ueberschrift, rechts. ButtonsTop = Oberkante der Buttons, ButtonSide = Seite, ButtonPitch = Abstand der Mitten,
        /// ButtonsLeft = linker Rand des Buttons-Blocks, StashHeadW = Breite der Ueberschrift links davon (ohne Buttons: Width).
        /// Buttons = Zahl (0 = keine Zeile, PoV vor 7.5).</summary>
        public float ButtonsTop, ButtonSide, ButtonPitch, ButtonsLeft, StashHeadW;
        public int Buttons;
    }

    public static class RowLayout
    {
        public const float Top0 = 138f, MainK = 1.12f, NumW = 18f, MinR = 8f;
        const float Sqrt3 = 1.732051f;

        /// <summary>Rahmen des SeneaL-Dialogs um das PoV-Fenster (Dialog minus Host). Gemessen 05.12. in beiden Laeufen 56 x 170;
        /// die Hoehe liest Gem Rows im Spiel selbst (Panel - Host), 170 gilt nur, bis gemessen ist.</summary>
        public const float BridgeFrameW = 56f, BridgeFrameH = 170f;
        public const float TotalLineH = 18f;
        public const float CaptionH = 18f;   // 2.0.3: wie jede sichtbare Zeile; 16 war unter SeneaLs Schrift zu knapp (TMP-Truncate blendet die Zeile aus)

        /// <summary>PoVs eigenes Fenster (ohne Bridge): groesste Inhaltshoehe, mit der es in den Bildschirm passt. rootH: Hoehe
        /// des PoV-Fensters; up/down: freier Platz darueber und darunter (Einheiten des Fensters). 1.0.5: unter der Bridge gilt
        /// BridgeRoom (der Dialog haengt dort oben fest).</summary>
        public static float MaxContentH(float rootH, float up, float down)
        {
            return Math.Max(1f, rootH + 2f * Math.Min(up, down) - Top0 - 10f);
        }
        // ---- 1.0.5: Reihen oben, Gem-Inventar als Raster darunter (8 breit; seit 2.1.1 12 breit), feste Groesse ----
        // Messlauf 05.12. (Sonde, Testclient 2560 x 1440, Leinwand 2133 x 1200, Inventar-Massstab 0,96): Die Bridge setzt den
        // Dialog auf das Handwerksfenster, oben fest 32 unter dem Rand, waagrecht mittig; die Reiter verlangen 608 Breite.
        // Neben den Reihen ist fuer ein Raster in Inventargroesse kein Platz, darum darunter und hoechstens so breit wie der
        // Bridge-Standard (640).

        /// <summary>Hoechster Radius der Reihen. RGood und CellMinShare galten bis 2.1.0 (Zelle hatte Vorrang vor den Reihen).</summary>
        public const float MaxR = 20f, RGood = 9f;
        /// <summary>2.1.1 (Wunsch des Nutzers 06.12.2026: "das inventar etwas kleiner machen und dafuer das UI oben groesser, man
        /// erkennt oft die gems oben drin nicht richtig"; Auswahl: Inventar 12 breit): das Gem-Inventar steht in Zeilen zu 12
        /// (48 Plaetze = 4 Zeilen statt 6 zu 8). Nur die Anordnung; der Speicher waechst weiter in Extra-Reihen zu
        /// GemStash.RowSize. MaxR 20 statt 16: darueber ragen die Ring-Symbole der Leiste aus dem Board (451 breit).</summary>
        public const int StashCols = 12;
        /// <summary>Luft unter den Reihen; Ueberschrift des Rasters (16 + 4); Luft vor der Gesamt-DPS-Zeile.</summary>
        public const float RowsGap = 6f, StashHeadH = 20f, TotalGap = 4f;
        /// <summary>Breite fuer Status und DPS je Reihe; Zellen hoechstens bis CellMinShare kleiner fuer RGood, nie unter
        /// CellFloor. Das Gem-Bild in einer Zelle hat den Radius StashRK x Zelle.</summary>
        public const float TextMax = 220f, TextMin = 150f, CellMinShare = 0.85f, CellFloor = 16f, StashRK = 0.45f;
        /// <summary>2.2.1: wenn es mit MinR und CellFloor nicht passt: Zelle = TightCellK x R (wie CellFloor / MinR), R nie unter
        /// TightMinR.</summary>
        public const float TightCellK = 2f, TightMinR = 4f;
        /// <summary>SeneaL-Bridge (IL 4.6.x, GemWindow.Size): Board x 1,25, Kopf 148 ueber dem Board, PoV-Fenster mindestens 400
        /// hoch, 20 seitlich; Standardbreite des Dialogs (Window.W) 640.</summary>
        public const float BridgeK = 1.25f, BridgeHead = 148f, BridgeMinH = 400f, BridgeSide = 20f, BridgeW = 640f;
        /// <summary>Oberkante des Dialogs unter dem Leinwandrand, solange nicht gemessen (client-pov7 05.12.: 32, client-modtest:
        /// -1,35, haengt am Handwerksfenster der SeneaL-UI); Luft unten (Tastenleiste der SeneaL-UI).</summary>
        public const float BridgeTopFallback = 32f, ScreenMargin = 64f;
        /// <summary>Zellabstand des Spieler-Inventars, wenn er nicht messbar ist (Valheim InventoryGrid.m_elementSpace).</summary>
        public const float PitchFallback = 70f;

        const float RowK = Sqrt3 * (MainK + (Rows.SlotCount - 1));   // Breite je R: Hauptgem (Sqrt3 x 1,12 R) und 6 Sockel (je Sqrt3 R)
        const float RowFixW = NumW + 14f;           // Nummer, 6 zwischen Hauptgem und Sockeln, 8 vor dem Text

        // ---- 2.0.0 (Entwurf A) ----
        // Freischalt-Leiste 2 R + 4 hoch: Brand-Symbole (1,5 R) ueber den Support-Spalten, rechts daneben 4 Ring-Symbole, ganz
        // rechts die verliehenen Gems (Radius R; bis 1.x eine eigene Zeile, die unter der Bridge mit deren Ablage-Zuschlag zu
        // viel Hoehe kostete). Aura-Bereich unter den Reihen: Ueberschrift, Auren, Supports (je 2 R + 2), unter der Support-
        // Spalte gleicher Nummer.
        // 2.0.1: Felder mit Rahmen (BarSlotSide), das Symbol fuellt 85 %; links die Beschriftung "Unlock".
        public const float BarFix = 4f, BarIconShare = 0.85f;
        const float AuraLinesFix = AuraLinkH;   // 2.1.0: bis 2.0.6 je 2 Luft um Auren und Supports, jetzt der Streifen fuer die Punkte

        /// <summary>Mitte von Sockel s einer Reihe (0 = Hauptgem), waagrecht.</summary>
        public static float SocketX(RowBox b, int s)
        {
            float rm = b.R * MainK;
            if (s <= 0) return NumW + Sqrt3 * rm / 2f;
            return NumW + Sqrt3 * rm + 6f + Sqrt3 * b.R * (s - 1) + Sqrt3 * b.R / 2f;
        }

        /// <summary>Mitte von Reihe r, senkrecht.</summary>
        public static float RowCenterY(RowBox b, int r)
        {
            float rm = b.R * MainK;
            return b.RowsTop + r * (2f * rm + 2f) + rm + 1f;
        }

        /// <summary>Mitte von Aura-Platz k (support: der Support-Platz darunter); unter Support-Spalte k + 1.</summary>
        public static void AuraCenter(RowBox b, int k, bool support, out float x, out float y)
        {
            x = SocketX(b, k + 1);
            y = b.AuraTop + StashHeadH + b.R + (support ? 2f * b.R + AuraLinkH : 0f);   // 2.1.0: Streifen fuer die Punkte statt 2 + 2 Luft
        }

        /// <summary>2.1.0: Streifen zwischen einer Aura und dem Support darunter fuer die Punkte "welcher Support wirkt auf diese
        /// Aura" (je Support-Spalte einer). Er nimmt die 2 + 2 Luft, die bis 2.0.6 um die beiden Zeilen lag: der Aura-Bereich
        /// bleibt gleich hoch, das Fenster gleich gross.</summary>
        public const float AuraLinkH = 4f;

        /// <summary>Punkt i (Support-Spalte i) unter Aura k: linke obere Ecke und Groesse, zwischen Aura und Support.</summary>
        public static void AuraPip(RowBox b, int k, int i, out float x, out float y, out float w, out float h)
        {
            float ax, ay;
            AuraCenter(b, k, false, out ax, out ay);
            const float gap = 0.5f, side = 0.5f;
            float room = Sqrt3 * b.R - 2f * side;
            w = (room - gap * (Rows.AuraCount - 1)) / Rows.AuraCount;
            h = AuraLinkH - 1f;
            x = ax - room / 2f + i * (w + gap);
            y = ay + b.R + 0.5f;
        }

        /// <summary>2.0.1 (Spieltest, Befund 1): Rahmen um Auren und Supports, in Board-Koordinaten (er haengt am Board, das die
        /// Bridge mit 1,25 skaliert).</summary>
        public static void AuraFrame(RowBox b, out float x, out float y, out float w, out float h)
        {
            x = -4f;
            y = b.AuraTop + StashHeadH - 4f;
            w = b.Width + 8f;
            h = b.AuraH - StashHeadH + 8f;
        }

        public static float BarIconY(RowBox b) { return b.BarTop + b.R + 1f; }
        /// <summary>2.0.1 (Spieltest, Befund 2): Feld mit Rahmen, so breit wie ein Support-Sockel (2 Luft zum Nachbarn).</summary>
        public static float BarSlotSide(RowBox b) { return Sqrt3 * b.R - 2f; }
        /// <summary>Brand- bzw. Ring-Symbol im Feld.</summary>
        public static float BarIconSide(RowBox b) { return BarIconShare * BarSlotSide(b); }
        /// <summary>Breite der Beschriftung "Unlock" links der Leiste (ab x = 0, 4 Luft vor dem ersten Feld).</summary>
        public static float BarLabelW(RowBox b) { return BrandX(b, 1) - BarSlotSide(b) / 2f - 4f; }
        /// <summary>Brand-Symbol ueber Support-Spalte k (1-6).</summary>
        public static float BrandX(RowBox b, int k) { return SocketX(b, k); }
        /// <summary>Ring-Symbol i (0-3 = Ring-Zelle 3-6), rechts der Sockel.</summary>
        public static float RingX(RowBox b, int i) { return b.TextX + Sqrt3 * b.R * (i + 0.5f); }
        /// <summary>Rechte Kante der Ring-Symbole.</summary>
        public static float RingsRight(RowBox b) { return b.TextX + Sqrt3 * b.R * 4f; }

        /// <summary>Radius der n verliehenen Gems: R, bei Platzmangel kleiner (nie unter R/2).</summary>
        public static float HomeR(RowBox b, int n)
        {
            if (n <= 0) return b.R;
            float room = b.Width - 8f;
            return Math.Max(0.5f * b.R, Math.Min(HomeLineK / 2f * b.R, room / (n * Sqrt3)));
        }

        /// <summary>Mitte von verliehenem Gem i (von n). 2.0.4 (Entwurf A): mittig in einer eigenen Zeile ueber der Leiste (bis
        /// 2.0.3 rechtsbuendig in der Leiste).</summary>
        public static float HomeX(RowBox b, int i, int n)
        {
            float step = Sqrt3 * HomeR(b, n);
            return b.Width / 2f - step * n / 2f + step * (i + 0.5f);
        }

        // ---- 2.0.4: Entwurf A angeglichen ----
        /// <summary>Mitte der Zeile der verliehenen Gems (ueber der Leiste, nur wenn es welche gibt).</summary>
        public static float HomeY(RowBox b) { return HomeLineK * b.R / 2f + 1f; }
        /// <summary>Zeile der verliehenen Gems: 1,5 R + 2 hoch, Gems hoechstens 0,75 R (so gross wie die Brand-Symbole).</summary>
        public const float HomeLineK = 1.5f;
        /// <summary>Haken bzw. Schloss unter einem Brand: Mitte auf der Unterkante des Felds.</summary>
        public static float BarMarkY(RowBox b) { return BarIconY(b) + BarSlotSide(b) / 2f; }
        public static float BarMarkSide(RowBox b) { return Math.Max(6f, 0.55f * b.R); }
        /// <summary>Breite von "Auras"/"Supports" links vor der ersten Aura-Spalte (ab x = 0, 4 Luft).</summary>
        public static float AuraLabelW(RowBox b) { return SocketX(b, 1) - Sqrt3 * b.R / 2f - 4f; }
        /// <summary>Waagrechter Anker des Kosten-Fensters: das Symbol des Schritts in der Leiste; Reihen 7+8 mittig.</summary>
        public static float StepAnchorX(RowBox b, Step s)
        {
            if (s == Step.Rows78) return b.Width / 2f;
            if (s >= Step.Ring3) return RingX(b, (int)s - (int)Step.Ring3);
            return BrandX(b, (int)s - (int)Step.Col1 + 1);
        }

        /// <summary>Kosten-Fenster (Board-Koordinaten): Rand, Titel, Zeilen, Hinweis, Knopf.</summary>
        public const float CostPad = 8f, CostTitleH = 20f, CostLineH = 18f, CostGap = 6f, CostNoteH = 42f, CostButtonH = 30f, CostMaxW = 280f;
        /// <summary>Unter der Leiste, unter dem Symbol des Schritts, ganz im Board (es liegt ueber den Reihen).</summary>
        public static void CostPanel(RowBox b, float anchorX, int lines, out float x, out float y, out float w, out float h)
        {
            w = Math.Min(CostMaxW, b.Width - 8f);
            x = Math.Max(4f, Math.Min(b.Width - 4f - w, anchorX - w / 2f));
            y = b.RowsTop + 2f;
            h = 2f * CostPad + CostTitleH + lines * CostLineH + CostGap + CostNoteH + CostGap + CostButtonH;
        }

        static int StashRows(int stashCount)
        {
            return (Math.Max(GemStash.Size, stashCount) + StashCols - 1) / StashCols;
        }

        // ---- 2.2.0 (PoV 7.5.1): Zeile der Skill-Buttons ----
        // 2.2.1 (Spieltest 09.12.: "Attack" lief in "31 / 48"): eigene Zeile ueber die ganze Breite zwischen Aura-Bereich und der
        // Ueberschrift des Gem-Inventars, Buttons mittig; die Ueberschrift steht wieder allein und mittig wie ohne Buttons.
        /// <summary>Zahl der Skill-Buttons, fuer die Fit Platz macht (0 = keine Zeile; RowPanel setzt PoVs Zahl, 3 in 7.5.1).</summary>
        public static int ButtonCount;

        // ---- 2.2.1: Ablage-Zuschlag der Bridge ab 4.11 (mit PoV 7.5: GemBoardPanel.homeSide/homesPerRow) ----
        /// <summary>Spieltest 09.12. (Bridge 4.11.2, PoV 7.5.1): GemWindow.HomeRow rechnet, wenn PoV homeSide und homesPerRow hat und
        /// homeSide &gt; 0 ist, 24 + Zeilen x (homeSide + 6) - 6 (Zeilen = verliehene Gems / homesPerRow, aufgerundet) statt
        /// 24 + (H - 16) / 4. Gem Rows meldete die Hoehe nach der alten Formel: der Dialog wurde um 1,25 x die Differenz zu
        /// klein (im Spieltest rund 100), PoVs Reiter-Leiste lag ueber Reihe 3 und 4 des Gem-Inventars. RowPanel setzt beide Werte
        /// aus PoV, wenn die Bridge sie liest; 0 = alte Formel (Bridge bis 4.9 oder PoV ohne die Felder).</summary>
        public static float BridgeHomeSide;
        public static int BridgeHomesPerRow;

        static bool HomeRowBySide(int homeCount) { return homeCount > 0 && BridgeHomeSide > 0f && BridgeHomesPerRow != 0; }

        static float HomeRowSide(int homeCount)
        {
            int per = Math.Max(1, BridgeHomesPerRow);
            int lines = (homeCount + per - 1) / per;
            return 24f + lines * (BridgeHomeSide + 6f) - 6f;
        }
        /// <summary>Seite eines Buttons: 2 R (wie ein Support-Sockel), zwischen ButtonMinSide und ButtonMaxSide; Beschriftung
        /// darunter ButtonCapH (PoVs 16, Schrift schrumpft bei Bedarf); ButtonPad oben und unten; Mindestbreite der Ueberschrift
        /// links (Gem-Inventar); groesster Mittenabstand wie bei PoV (Seite + 70).</summary>
        public const float ButtonMinSide = 28f, ButtonMaxSide = 40f, ButtonCapH = 16f, ButtonPad = 2f, StashHeadMinW = 130f, ButtonPitchAdd = 70f;

        public static float ButtonSideFor(float r) { return Math.Max(ButtonMinSide, Math.Min(ButtonMaxSide, 2f * r)); }

        /// <summary>Hoehe der Button-Zeile (0 ohne Buttons). 2.2.1: eine ganze eigene Zeile (bis 2.2.0 nur der Teil ueber der
        /// Gem-Inventar-Ueberschrift hinaus; Beschriftung und Ueberschrift lagen dort auf derselben Hoehe).</summary>
        public static float ButtonLineExtra(float r)
        {
            if (ButtonCount <= 0) return 0f;
            return ButtonPad + ButtonSideFor(r) + ButtonCapH + ButtonPad;
        }

        /// <summary>2.2.1: Buttons mittig in ihrer eigenen Zeile unter dem Aura-Bereich, ueber der Gem-Inventar-Ueberschrift
        /// (Width, AuraTop und AuraH muessen stehen). Die Ueberschrift hat wieder die ganze Breite (StashHeadW = Width).</summary>
        static void PlaceButtons(ref RowBox b)
        {
            b.Buttons = Math.Max(0, ButtonCount);
            b.StashHeadW = b.Width;
            if (b.Buttons == 0) { b.ButtonsLeft = b.Width; return; }
            b.ButtonSide = ButtonSideFor(b.R);
            b.ButtonPitch = Math.Max(b.ButtonSide + 4f, Math.Min(b.ButtonSide + ButtonPitchAdd, b.Width / b.Buttons));
            b.ButtonsLeft = (b.Width - b.Buttons * b.ButtonPitch) / 2f;
            b.ButtonsTop = b.AuraTop + b.AuraH + RowsGap + ButtonPad;
        }

        /// <summary>2.2.1: Unterkante der Button-Zeile samt Beschriftung (ohne Buttons: Oberkante der Ueberschrift).</summary>
        public static float ButtonsBottom(RowBox b)
        {
            return b.Buttons > 0 ? b.ButtonsTop + b.ButtonSide + ButtonCapH : b.StashY - StashHeadH;
        }

        /// <summary>Linke obere Ecke von Button i (Board-Einheiten).</summary>
        public static void ButtonAt(RowBox b, int i, out float x, out float y)
        {
            x = b.ButtonsLeft + (i + 0.5f) * b.ButtonPitch - b.ButtonSide / 2f;
            y = b.ButtonsTop;
        }

        /// <summary>Reine Anordnung in einer Flaeche availW x availH (Board-Einheiten): Reihen oben, darunter das Raster.
        /// cellWant: Zelle hoechstens wie im Spieler-Inventar (und so, dass StashCols nebeneinander passen); rCap: groesster
        /// Radius nach PoVs Taschen-Icon. 2.1.1: Die Reihen bekommen die Hoehe, die das Raster nicht braucht, und sind nie
        /// kleiner als das Gem-Bild im Inventar (R >= StashRK x Zelle); reicht die Hoehe nicht, werden beide im festen
        /// Verhaeltnis kleiner, R nie unter MinR. minW: Board mindestens so breit (unter der Bridge die ganze Flaeche, damit
        /// der Dialog immer gleich breit ist). Left/Top bleiben 0.</summary>
        public static RowBox Fit(float availW, float availH, float cellWant, float rCap, int homeCount, int stashCount, float minW)
        {
            int rows = StashRows(stashCount);
            // 2.0.0: Leiste (2 R + 4, mit den verliehenen Gems), Reihen, Aura-Bereich (Ueberschrift + 2 x (2 R + 2)) ueber dem Raster
            // 2.0.4 (Entwurf A): verliehene Gems in einer eigenen Zeile ueber der Leiste (2 R + 2). Immer reserviert, auch ohne
            // verliehene Gems: sonst haengt die Fenstergroesse wieder an ihrer Zahl (Sprung beim ersten Oeffnen, wie bis 1.0.6).
            const float homeFix = 2f, homePerR = HomeLineK;   // Gems so gross wie die Brand-Symbole (Radius 0,75 R)
            float rowsFix = homeFix + BarFix + Rows.RowCount * 2f + RowsGap + StashHeadH + AuraLinesFix;
            float rowsPerR = homePerR + 2f + Rows.RowCount * 2f * MainK + 4f;
            float stashFix = RowsGap + StashHeadH + TotalGap + TotalLineH;
            float cellMax = Math.Max(CellFloor, Math.Min(cellWant, availW / StashCols));
            float rTop = Math.Min(Math.Min(MaxR, rCap), (availW - RowFixW - TextMin) / RowK);
            float free = availH - stashFix - rowsFix;
            // 2.1.1: Die Hoehe, die das Raster nicht braucht, geht an die Sockel oben. Sie sind nie kleiner als das Gem-Bild im
            // Inventar (R >= StashRK x Zelle): reicht die Hoehe dafuer nicht, werden beide im festen Verhaeltnis kleiner. (Bis
            // 2.1.0 hatte die Zelle Vorrang - so gross wie im Spieler-Inventar - und die Reihen bekamen den Rest: R 12 bei
            // Zelle 48.)
            float cell = cellMax, r = (free - rows * cell) / rowsPerR;
            if (r < StashRK * cell)
            {
                cell = free / (rows + rowsPerR * StashRK);
                r = StashRK * cell;
            }
            r = Math.Max(MinR, Math.Min(r, rTop));
            // 2.2.0: Die Zeile der Skill-Buttons (in der Ueberschrift des Gem-Inventars) nimmt ihre Hoehe aus dem Gem-Inventar, nicht
            // aus den Reihen (Nutzer: "Reihen moeglichst in voller Groesse"). Erst wenn die Zelle dafuer unter CellFloor fiele,
            // werden auch die Reihen kleiner.
            float extra = ButtonLineExtra(r);
            if (extra > 0f && (free - rowsPerR * r - extra) / rows < CellFloor)
            {
                r = Math.Max(MinR, Math.Min(r, (free - extra - rows * CellFloor) / rowsPerR));
                extra = ButtonLineExtra(r);
            }
            // Zelle aus dem, was die Reihen uebrig lassen; auch wenn R an einer Grenze endet, nie groesser als die Sockel erlauben
            cell = Math.Min((free - rowsPerR * r - extra) / rows, r / StashRK);
            cell = Math.Max(CellFloor, Math.Min(cellMax, cell));
            // 2.2.1 (Spieltest 09.12., Wunsch: "lieber kleiner als abgeschnitten"): passt es mit R >= MinR und Zelle >= CellFloor
            // nicht (kleine Leinwand, z. B. 900 unter der Bridge), werden Reihen und Zellen gemeinsam kleiner (Zelle = TightCellK x R,
            // Buttons in Mindestgroesse), bis alles in der Flaeche liegt; nie unter TightMinR. Bis 2.2.0 ragte das Fenster dann
            // ueber den Platz hinaus.
            if (rowsPerR * r + extra + rows * cell > free + 0.01f)
            {
                float side0 = ButtonCount > 0 ? ButtonPad + ButtonMinSide + ButtonCapH + ButtonPad : 0f;
                r = Math.Max(TightMinR, Math.Min(r, (free - side0) / (rowsPerR + rows * TightCellK)));
                extra = ButtonLineExtra(r);
                cell = Math.Max(TightCellK * TightMinR, Math.Min(cellMax, Math.Min(TightCellK * r, (free - rowsPerR * r - extra) / rows)));
            }
            var b = new RowBox();
            b.R = r;
            b.Cell = cell;
            b.StashR = StashRK * b.Cell;
            b.TextX = RowFixW + RowK * b.R;
            b.TextW = Math.Min(TextMax, Math.Max(TextMin, availW - b.TextX));
            b.RowsW = b.TextX + b.TextW;
            b.BarH = 2f * b.R + BarFix;
            b.BarTop = HomeLineK * b.R + 2f;
            b.RowsTop = b.BarTop + b.BarH;
            b.RowsH = b.RowsTop + Rows.RowCount * (2f * MainK * b.R + 2f);
            b.AuraTop = b.RowsH + RowsGap;
            b.AuraH = StashHeadH + 4f * b.R + AuraLinesFix;
            b.Width = Math.Max(minW, Math.Max(b.RowsW, StashCols * b.Cell));
            b.StashX = (b.Width - StashCols * b.Cell) / 2f;
            b.StashY = b.AuraTop + b.AuraH + RowsGap + StashHeadH + extra;
            PlaceButtons(ref b);
            b.Height = b.StashY + rows * b.Cell + TotalGap + TotalLineH;
            b.Declared = b.Height;
            b.TotalBelow = true;
            return b;
        }

        static void Center(ref RowBox b, float rootW, float rootH)
        {
            float availW = Math.Max(300f, rootW) - 20f, availH = Math.Max(400f, rootH) - Top0 - 10f;
            b.Left = 10f + (availW - b.Width) / 2f;
            b.Top = Top0 + Math.Max(0f, (availH - b.Height) / 2f);
        }

        /// <summary>PoVs eigenes Fenster (ohne Bridge): Flaeche ist das PoV-Fenster unter dem Kopf, hoechstens maxH (0 = keine
        /// Grenze, siehe MaxContentH); Zellen so gross wie im Spieler-Inventar (pitch). Das Fenster waechst hier nicht mit.</summary>
        public static RowBox Compute(float rootW, float rootH, float pitch, float rCap, float maxH, int homeCount, int stashCount)
        {
            float availW = Math.Max(300f, rootW) - 20f, availH = Math.Max(400f, rootH) - Top0 - 10f;
            if (maxH > 0f) availH = Math.Min(availH, maxH);
            RowBox b = Fit(availW, availH, pitch > 0f ? pitch : PitchFallback, rCap, homeCount, stashCount, 0f);
            Center(ref b, rootW, rootH);
            return b;
        }

        /// <summary>Hoechste Dialoghoehe unter der Bridge: Leinwandhoehe minus Abstand der Dialog-Oberkante vom oberen Rand
        /// (der Dialog haengt oben fest und waechst nach unten) minus ScreenMargin. Alles in Einheiten des PoV-Fensters.</summary>
        public static float BridgeRoom(float canvasH, float top)
        {
            return canvasH - top - ScreenMargin;
        }

        /// <summary>Flaeche fuer das Board unter der Bridge: Breite so, dass der Dialog genau die Standardbreite 640 hat, Hoehe so,
        /// dass der Dialog in roomH passt. 2.0.1: auch mit verliehenen Gems die ganze Hoehe (deren Zuschlag deckt Declared ab).</summary>
        public static void BridgeArea(float roomH, int homeCount, float frameH, out float availW, out float availH)
        {
            availW = (BridgeW - BridgeFrameW - BridgeSide) / BridgeK;
            availH = (roomH - frameH - BridgeHead) / BridgeK;
        }

        /// <summary>Hoehe, die das Board der Bridge meldet (siehe RowBox.Declared).</summary>
        public static float DeclaredHeight(float height, int homeCount)
        {
            if (HomeRowBySide(homeCount)) return height - HomeRowSide(homeCount);   // 2.2.1: Bridge 4.11 mit PoV 7.5
            return homeCount > 0 ? (height - 20f) / 1.25f : height;
        }

        /// <summary>Zuschlag der Bridge fuer verliehene Gems (GemWindow.HomeRow) bei gemeldeter Hoehe declared. 2.2.1: ab Bridge 4.11
        /// mit PoV 7.5 aus homeSide/homesPerRow (BridgeHomeSide), sonst wie bisher.</summary>
        public static float HomeRow(float declared, int homeCount)
        {
            if (HomeRowBySide(homeCount)) return HomeRowSide(homeCount);
            return homeCount > 0 ? 24f + (declared - 16f) / 4f : 0f;
        }


        /// <summary>Unter der SeneaL-Bridge (1.0.5): Groessen nur aus festen Werten (Platz unter der festen Oberkante,
        /// Zellabstand des Spieler-Inventars in Einheiten des PoV-Fensters, Ablage, Raster-Reihen); das jetzige PoV-Fenster
        /// (rootW/rootH) bestimmt nur die Lage. Die Zelle im Board ist pitch / 1,25, auf dem Bildschirm also so gross wie im
        /// Spieler-Inventar.</summary>
        public static RowBox ComputeBridge(float rootW, float rootH, float roomH, float frameH, float pitch, float rCap, int homeCount, int stashCount)
        {
            float aw, ah;
            BridgeArea(roomH, homeCount, frameH, out aw, out ah);
            RowBox b = Fit(aw, ah, (pitch > 0f ? pitch : PitchFallback) / BridgeK, rCap, homeCount, stashCount, aw);
            b.Declared = DeclaredHeight(b.Height, homeCount);
            Center(ref b, rootW, rootH);
            return b;
        }

        /// <summary>Dialoggroesse, die die Bridge aus diesem Board macht (GemWindow.Size, ohne die Mindestbreite der Reiter):
        /// fuer Window.W/H vor dem Oeffnen.</summary>
        public static void BridgeDialog(RowBox b, int homeCount, float frameH, out float w, out float h)
        {
            h = Math.Max(BridgeMinH, BridgeK * (b.Declared + HomeRow(b.Declared, homeCount)) + BridgeHead) + frameH;
            w = BridgeK * b.Width + BridgeSide + BridgeFrameW;
        }

        /// <summary>Mitte von Platz i im Raster (Board-Koordinaten, y nach unten): Reihe fuer Reihe zu StashCols (12).</summary>
        public static void StashCenter(RowBox b, int i, out float x, out float y)
        {
            int row = i / StashCols, col = i % StashCols;
            x = b.StashX + (col + 0.5f) * b.Cell;
            y = b.StashY + (row + 0.5f) * b.Cell;
        }

        /// <summary>Vorgabe fuer Window.W/H (1.0.7). Hat die Bridge den Dialog noch nicht hingestellt (Bau des Fensters beim
        /// ersten Oeffnen nach dem Start, PoVs verliehene Gems noch nicht geladen), gilt die zuletzt stehende Groesse aus der
        /// Config; sonst die gerechnete. Gelernte Reiterbreite (MinW) gilt immer. Gleiche Leinwand vorausgesetzt.</summary>
        public static void PresetSize(bool settled, WindowMemo memo, float canvasH, float computedW, float computedH, out float w, out float h)
        {
            bool fits = memo != null && memo.Fits(canvasH);
            float minW = fits ? memo.MinW : 0f;
            if (!settled && fits && memo.LastH > 0f) { w = Math.Max(memo.LastW, minW); h = memo.LastH; return; }
            w = Math.Max(computedW, minW);
            h = computedH;
        }

        /// <summary>Oberkante der Gesamt-DPS-Zeile (1.0.3): 4 unter dem Raster.</summary>
        public static float TotalTop(RowBox b, int stashCount)
        {
            return b.StashY + StashRows(stashCount) * b.Cell + TotalGap;
        }
    }

    /// <summary>Messwerte des Bridge-Dialogs, die Gem Rows in seiner Config merkt (1.0.5): so rechnet schon das erste Anordnen
    /// eines Spielstarts (bevor die Bridge den Dialog hinstellt) mit denselben Werten wie jedes spaetere. CanvasH: Hoehe der
    /// Leinwand in ihren eigenen Einheiten (haengt an der GUI-Skalierung); Room, Frame, Pitch, MinW in Einheiten des
    /// PoV-Fensters (Platz unter der Oberkante, Rahmen Dialog - Host, Zelle des Spieler-Inventars, Breite der Reiter).
    /// Seit 1.0.7 auch LastW/LastH: die letzte stehende Dialoggroesse (Format v2; v1 aus 1.0.6 wird weiter gelesen).</summary>
    public class WindowMemo
    {
        const string Tag = "v2", TagV1 = "v1";
        public float CanvasH, Room, Frame, Pitch, MinW, LastW, LastH;

        public string Format()
        {
            var c = System.Globalization.CultureInfo.InvariantCulture;
            return Tag + ";" + CanvasH.ToString("0.##", c) + ";" + Room.ToString("0.##", c) + ";" + Frame.ToString("0.##", c) + ";"
                + Pitch.ToString("0.##", c) + ";" + MinW.ToString("0.##", c) + ";" + LastW.ToString("0.##", c) + ";" + LastH.ToString("0.##", c);
        }

        public WindowMemo Clone()
        {
            return new WindowMemo { CanvasH = CanvasH, Room = Room, Frame = Frame, Pitch = Pitch, MinW = MinW, LastW = LastW, LastH = LastH };
        }

        /// <summary>Nur fuer dieselbe Leinwand (andere GUI-Skalierung oder Aufloesung: neu messen).</summary>
        public bool Fits(float canvasH) { return Math.Abs(canvasH - CanvasH) < 0.5f; }

        public static bool TryParse(string s, out WindowMemo m)
        {
            m = null;
            if (string.IsNullOrEmpty(s)) return false;
            string[] p = s.Split(';');
            int n = p.Length == 8 && p[0] == Tag ? 7 : p.Length == 6 && p[0] == TagV1 ? 5 : 0;
            if (n == 0) return false;
            var v = new float[7];
            var c = System.Globalization.CultureInfo.InvariantCulture;
            for (int i = 0; i < n; i++)
                if (!float.TryParse(p[i + 1], System.Globalization.NumberStyles.Float, c, out v[i]) || float.IsNaN(v[i]) || v[i] < 0f || v[i] > 10000f) return false;
            if (v[0] < 100f || v[1] < 100f || v[2] < 20f || v[3] < 10f) return false;
            m = new WindowMemo { CanvasH = v[0], Room = v[1], Frame = v[2], Pitch = v[3], MinW = v[4], LastW = v[5], LastH = v[6] };
            return true;
        }
    }
}