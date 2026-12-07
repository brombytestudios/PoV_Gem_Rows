// 1.0.5, Nutzer 05.12. (ueber den Hauptchat): "Die 'inventar' Sockel im Skill Fenster sind außerdem zu klein. Vielleicht
// doch daraus ein richtiges Inventar raster machen mit 8x4. Es tut auch immernoch größer oder kleiner werden wenn man es
// öffnet als ob es keine feste größe hätte."
// Messlauf 05.12. 02:16 (Sonde mit Gem Rows 1.0.4, 5 Oeffnungen, je 60 Bilder): Jede Oeffnung beginnt mit dem Startwert der
// Bridge 640 x 820 (Window.W/H), springt im naechsten Bild auf 608 x 845 und waechst dann jedes Bild um 4 nach unten
// (Bild 59: 1077, R 8 -> 12,2). Ursache: Der Dialog haengt oben fest (GemWindow.Placed: am Handwerksfenster, 32 unter dem
// Rand) und waechst nach unten; 1.0.4 nahm den knapperen Rand doppelt (mittig verankert gedacht), die Grenze stieg also mit
// jeder Hoehe mit.
// 1.0.5: Die Groesse haengt nur an festen Werten (Platz unter der festen Oberkante, Zellabstand des Spieler-Inventars,
// Ablage, Raster-Reihen). Reihen oben, Gem-Inventar als Raster 8 x 4 darunter, Dialog hoechstens 640 breit. Gem Rows setzt
// Window.W/H auf die Groesse, die die Bridge daraus macht: schon das erste Bild hat die endgueltige Groesse.
using System;
using System.Collections.Generic;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    const float Pitch = 70f;    // Valheim InventoryGrid.m_elementSpace in Einheiten des PoV-Fensters (gemessen: 70 x 0,96 / 0,96)
    // Rahmen des Bridge-Dialogs um das PoV-Fenster: Dialog minus Host, gemessen in beiden Laeufen 170 hoch (nicht 152 wie
    // aus dem IL gelesen; Spieltest 05.12. 02:44: darum +18 im Bild 1) und 56 breit.
    const float Frame = 170f;

    /// <summary>Platz unter der Oberkante (gemessen: Leinwand 1200 / 0,96 = 1250 hoch, Oberkante 32).</summary>
    static float Room(float canvasH) { return RowLayout.BridgeRoom(canvasH, RowLayout.BridgeTopFallback); }

    /// <summary>Bridge-Modell (oben fest): Bild 0 hat die Groesse Window.W/H (preset), ab Bild 1 rechnet die Bridge aus dem
    /// Board (W mindestens tabsW fuer die Reiter). Gem Rows ordnet in jedem Bild mit dem jetzigen PoV-Fenster an.</summary>
    static string SimOpen(float roomH, int homes, int stash, float presetW, float presetH, float tabsW, out RowBox last,
                          out float dlgW, out float dlgH, out bool steady)
    {
        dlgW = presetW;
        dlgH = presetH;
        steady = true;
        last = new RowBox();
        for (int frame = 0; frame < 60; frame++)
        {
            last = RowLayout.ComputeBridge(dlgW - 56f, dlgH - Frame, roomH, Frame, Pitch, 36f, homes, stash);
            float newH = BridgeH(last, homes);
            float newW = Math.Max(tabsW, 1.25f * last.Width + 20f + 56f);
            if (Math.Abs(newH - dlgH) > 0.5f || Math.Abs(newW - dlgW) > 0.5f) steady = false;
            dlgW = newW;
            dlgH = newH;
        }
        if (dlgH > roomH + 0.5f) return "Dialog " + dlgH.ToString("0") + " hoch, Platz " + roomH.ToString("0");
        if (dlgW > Math.Max(tabsW, RowLayout.BridgeW) + 0.5f) return "Dialog " + dlgW.ToString("0") + " breiter als " + RowLayout.BridgeW;
        return null;
    }

    /// <summary>Wie die Bridge (GemWindow.Size, IL): max(400, 1,25 x (board.sizeDelta.y + HomeRow) + 148) + Rahmen, HomeRow =
    /// 24 + (H - 16) / 4 bei verliehenen Gems. Das Board meldet seit 2.0.1 b.Declared.</summary>
    static float BridgeH(RowBox b, int homes)
    {
        float hr = homes > 0 ? 24f + (b.Declared - 16f) / 4f : 0f;
        return Math.Max(400f, 1.25f * (b.Declared + hr) + 148f) + Frame;
    }

    static string Preset(float roomH, int homes, int stash, out float w, out float h)
    {
        RowBox b = RowLayout.ComputeBridge(584f, 668f, roomH, Frame, Pitch, 36f, homes, stash);
        RowLayout.BridgeDialog(b, homes, Frame, out w, out h);
        return "R " + b.R.ToString("0.0") + ", Zelle " + b.Cell.ToString("0.0") + ", Dialog " + w.ToString("0") + " x " + h.ToString("0");
    }

    static void TaskSize()
    {
        System.Console.WriteLine("Feste Fenstergroesse, Gem-Inventar 8 x 4 (1.0.5)");
        RowBox last;
        float w, h, dw, dh;
        bool steady;

        // Fest ab dem ersten Bild. Die Leinwand haengt nur an Valheims GUI-Skalierung (gemessen 1200 bei 1440p, also 0,9),
        // im PoV-Fenster 1250; mit Skalierung 1,0 sind es 1125, gross 1875. Mit und ohne verliehene Gems und mit Extra-Reihen.
        // Reiter 608 breit (gemessen).
        foreach (float canvasH in new[] { 1250f, 1125f, 1875f })
            foreach (int homes in new[] { 0, 2 })
                foreach (int stash in new[] { GemStash.Size, GemStash.Size + 16 })
                {
                    string note = Preset(Room(canvasH), homes, stash, out w, out h);
                    string why = SimOpen(Room(canvasH), homes, stash, w, h, 608.3f, out last, out dw, out dh, out steady);
                    Ok(why == null && steady && Math.Abs(dw - w) < 0.5f && Math.Abs(dh - h) < 0.5f,
                        "Size_FixedFromFirstFrame Leinwand " + canvasH + " Ablage " + homes + " Plaetze " + stash + " (" + (why ?? note) + (steady ? "" : ", wandert") + ")");
                }

        // Ohne Vorgabe (Bridge-Startwert 640 x 820) springt das Fenster einmal und steht dann (nicht mehr Bild fuer Bild).
        Preset(Room(1250f), 2, GemStash.Size, out w, out h);
        SimOpen(Room(1250f), 2, GemStash.Size, 640f, 820f, 608.3f, out last, out dw, out dh, out steady);
        Ok(!steady && Math.Abs(dw - w) < 0.5f && Math.Abs(dh - h) < 0.5f, "Size_WithoutPresetJumpsOnce (" + dw.ToString("0") + " x " + dh.ToString("0") + ")");

        // Bis 2.1.0: Gem-Inventar wie das Spieler-Inventar (Zelle 70 im PoV-Fenster, im Board durch 1,25 also 56) und R 9.
        // 2.1.1 (Wunsch des Nutzers 06.12.2026, Auswahl "Inventar 12 breit"): das Gem-Inventar ist bewusst kleiner (12 x 4), die
        // Sockel oben dafuer groesser und nie kleiner als das Gem-Bild im Inventar (Spieler-Einstellung: TaskLayout2, TaskGrid12).
        RowBox n0 = RowLayout.ComputeBridge(584f, 668f, Room(1250f), Frame, Pitch, 36f, 0, GemStash.Size);
        Ok(n0.Cell <= 0.7f * 56f && n0.Cell >= 0.6f * 56f && n0.R >= 16f && n0.R >= RowLayout.StashRK * n0.Cell - 0.01f,
            "Size_SocketsLargerInventorySmaller (Zelle " + n0.Cell.ToString("0.0") + ", R " + n0.R.ToString("0.0") + ")");
        RowBox n2 = RowLayout.ComputeBridge(584f, 668f, Room(1250f), Frame, Pitch, 36f, 2, GemStash.Size);
        Ok(n2.Cell >= 0.6f * 56f - 0.01f && n2.R >= RowLayout.MinR - 0.01f,
            "Size_GrantedGemsStayUsable (Zelle " + n2.Cell.ToString("0.0") + ", R " + n2.R.ToString("0.0") + ")");

        // Sehr kleiner Platz (GUI-Skalierung 1,2+): passt mit verliehenen Gems nicht mehr ganz (Rahmen und Ablage-Zuschlag der
        // Bridge), steht aber still; Reihen auf MinR, Zellen nie unter CellFloor.
        string sn = Preset(Room(900f), 2, GemStash.Size, out w, out h);
        SimOpen(Room(900f), 2, GemStash.Size, w, h, 608.3f, out last, out dw, out dh, out steady);
        Ok(steady && last.R >= RowLayout.MinR && last.Cell >= RowLayout.CellFloor, "Size_SmallRoomStillSteady (" + sn + ")");

        // Haengt nicht am jetzigen Fenster: anderes PoV-Fenster, gleiche Groessen; die Lage bleibt mittig.
        RowBox a1 = RowLayout.ComputeBridge(584f, 668f, Room(1250f), Frame, Pitch, 36f, 2, GemStash.Size);
        RowBox a2 = RowLayout.ComputeBridge(900f, 1000f, Room(1250f), Frame, Pitch, 36f, 2, GemStash.Size);
        Ok(a1.R == a2.R && a1.Cell == a2.Cell && a1.Width == a2.Width && a1.Height == a2.Height && Math.Abs(a2.Left + a2.Width / 2f - 450f) < 0.01f,
            "Size_IndependentOfCurrentWindow");

        // Ueber mehrere Oeffnungen: die zweite Oeffnung startet mit der gelernten Groesse der ersten und steht ebenfalls.
        Preset(Room(1250f), 2, GemStash.Size, out w, out h);
        SimOpen(Room(1250f), 2, GemStash.Size, w, h, 608.3f, out last, out dw, out dh, out steady);
        float lw = dw, lh = dh;
        SimOpen(Room(1250f), 2, GemStash.Size, lw, lh, 608.3f, out last, out dw, out dh, out steady);
        Ok(steady && dw == lw && dh == lh, "Size_SameAcrossOpenings");

        // Breitere Reiter (andere Sprache): die erste Oeffnung lernt die Breite (GemWindow._curW), danach steht auch sie still.
        Preset(Room(1250f), 2, GemStash.Size, out w, out h);
        SimOpen(Room(1250f), 2, GemStash.Size, Math.Max(w, 700f), h, 700f, out last, out dw, out dh, out steady);
        Ok(steady && dw == 700f && Math.Abs(w - RowLayout.BridgeW) < 0.01f, "Size_WiderTabsLearned (Dialog " + w.ToString("0") + " -> " + dw.ToString("0") + ")");

        // Raster: 12 Spalten (2.1.1; bis 2.1.0 8), quadratisch, Reihe fuer Reihe, unter den Reihen, alles im Board.
        RowBox g = RowLayout.ComputeBridge(584f, 668f, Room(1250f), Frame, Pitch, 36f, 0, GemStash.Size + 8);
        bool grid = true;
        string gridBad = "";
        var seen = new HashSet<string>();
        for (int i = 0; i < GemStash.Size + 8; i++)
        {
            float x, y;
            RowLayout.StashCenter(g, i, out x, out y);
            int row = i / RowLayout.StashCols, col = i % RowLayout.StashCols;
            bool ok = Math.Abs(x - (g.StashX + (col + 0.5f) * g.Cell)) < 0.01f && Math.Abs(y - (g.StashY + (row + 0.5f) * g.Cell)) < 0.01f
                && y - g.Cell / 2f >= g.RowsH - 0.01f && x - g.Cell / 2f >= -0.01f && x + g.Cell / 2f <= g.Width + 0.01f && y + g.Cell / 2f <= g.Height + 0.01f
                && seen.Add(x.ToString("0.0") + "/" + y.ToString("0.0"));
            if (!ok) { grid = false; gridBad += " " + i; }
        }
        Ok(grid && Math.Abs(g.StashR - 0.45f * g.Cell) < 0.01f, "Size_StashGrid12Columns" + gridBad);

        // Gesamt-DPS-Zeile unter dem Raster, im Board, auch mit Extra-Reihen und Ablage.
        bool totalIn = true;
        string totalWhere = "";
        foreach (int homes in new[] { 0, 3 })
            foreach (int stash in new[] { GemStash.Size, GemStash.Size + 16 })
            {
                RowBox t = RowLayout.ComputeBridge(584f, 668f, Room(1250f), Frame, Pitch, 36f, homes, stash);
                int rows = (stash + RowLayout.StashCols - 1) / RowLayout.StashCols;
                float top = RowLayout.TotalTop(t, stash);
                if (top < t.StashY + rows * t.Cell - 0.01f || top + RowLayout.TotalLineH > t.Height + 0.01f) { totalIn = false; totalWhere += " " + homes + "/" + stash; }
            }
        Ok(totalIn, "Size_TotalLineInside" + totalWhere);

        // Spieltest 05.12. 02:44 (client-modtest, Sonde): Dialog-Oberkante 1,35 ueber dem Leinwandrand, Inventar-Zelle 70 x 0,8
        // = 57,1 auf der Leinwand, also 58,3 im PoV-Fenster (Massstab 0,96). Ab Bild 1 stand der Dialog bei 640 x 1187,3. Mit
        // Rahmen 170 und dem gemessenen Platz muss schon die Vorgabe (Bild 0) genau das sein.
        float roomMt = RowLayout.BridgeRoom(1250f, -1.35f);
        RowBox mt = RowLayout.ComputeBridge(584f, 668f, roomMt, Frame, 57.1f / 0.96f, 36f, 2, GemStash.Size);
        RowLayout.BridgeDialog(mt, 2, Frame, out w, out h);
        Ok(Math.Abs(w - 640f) < 0.5f && Math.Abs(h - 1187.3f) < 0.6f && mt.R >= RowLayout.MinR - 0.01f,
            "Size_MatchesPlaytest0244 (Dialog " + w.ToString("0.0") + " x " + h.ToString("0.0") + ", R " + mt.R.ToString("0.0") + ")");

        // Spieltest 2.0.0, Befund 3: unter "Total DPS" ~300 px leer. Das war der Ablage-Zuschlag der Bridge (HomeRow), obwohl die
        // verliehenen Gems seit 2.0.0 oben in der Leiste stehen. Das Board meldet eine Hoehe, mit der die Bridge genau den
        // Inhalt umrahmt; der Platz geht an groessere Reihen.
        float bridgeMt = BridgeH(mt, 2), contentMt = 1.25f * mt.Height + 148f + Frame;
        Ok(Math.Abs(bridgeMt - contentMt) < 1f && bridgeMt <= roomMt + 0.5f && Math.Abs(bridgeMt - h) < 0.01f && mt.R >= 12f,
            "Size_NoEmptyHomeReserve (Bridge " + bridgeMt.ToString("0.0") + ", Inhalt " + contentMt.ToString("0.0") + ", R " + mt.R.ToString("0.0")
            + ", Zelle " + mt.Cell.ToString("0.0") + ")");

        // Gemerkte Messwerte (Config): Hin und zurueck gleich; Unsinn und andere Leinwand werden verworfen.
        var memo = new WindowMemo { CanvasH = 1200f, Room = 1187.35f, Frame = 170f, Pitch = 59.48f, MinW = 0f };
        WindowMemo back;
        Ok(WindowMemo.TryParse(memo.Format(), out back) && back.CanvasH == 1200f && Math.Abs(back.Room - 1187.35f) < 0.01f && back.Frame == 170f
            && Math.Abs(back.Pitch - 59.48f) < 0.01f && back.MinW == 0f, "Memo_RoundTrip (" + memo.Format() + ")");
        Ok(!WindowMemo.TryParse("", out back) && !WindowMemo.TryParse("v1;abc;1;2;3;4", out back) && !WindowMemo.TryParse("v1;1200;-5;170;59;0", out back)
            && !WindowMemo.TryParse("v9;1200;1187;170;59;0", out back), "Memo_RejectsBad");
        Ok(memo.Fits(1200f) && !memo.Fits(1080f), "Memo_OnlySameCanvas");

        // 1.0.7, Spieltest 1.0.6 (05.12. ~03:30): Die erste Oeffnung je Spielstart begann bei 1089 und stand ab Bild 1 bei
        // 1187,3. Beim Bau des Fensters fehlen PoVs verliehene Gems noch (Ablage leer), die Vorgabe rechnete ohne sie. Neu:
        // Gem Rows merkt die letzte stehende Groesse und gibt sie vor, solange die Bridge den Dialog nicht hingestellt hat.
        var v2 = new WindowMemo { CanvasH = 1200f, Room = 1187.32f, Frame = 170f, Pitch = 59.5f, MinW = 0f, LastW = 640f, LastH = 1187.3f };
        Ok(WindowMemo.TryParse(v2.Format(), out back) && back.LastW == 640f && Math.Abs(back.LastH - 1187.3f) < 0.01f && back.Format() == v2.Format(),
            "Memo_RoundTripWithLastSize (" + v2.Format() + ")");
        Ok(WindowMemo.TryParse("v1;1200;1187.32;170;59.5;0", out back) && back.LastW == 0f && back.LastH == 0f && Math.Abs(back.Room - 1187.32f) < 0.01f,
            "Memo_ReadsV1From106");

        float pw, ph;
        RowLayout.PresetSize(false, v2, 1200f, 640f, 1089f, out pw, out ph);
        Ok(pw == 640f && Math.Abs(ph - 1187.3f) < 0.01f, "Preset_UnsettledUsesLastSize (" + pw + " x " + ph + ")");
        RowLayout.PresetSize(true, v2, 1200f, 640f, 1100f, out pw, out ph);
        Ok(pw == 640f && ph == 1100f, "Preset_SettledUsesComputed (" + pw + " x " + ph + ")");
        RowLayout.PresetSize(false, null, 1200f, 640f, 1089f, out pw, out ph);
        Ok(pw == 640f && ph == 1089f, "Preset_UnsettledWithoutMemoComputes");
        RowLayout.PresetSize(false, v2, 1080f, 640f, 1089f, out pw, out ph);
        Ok(ph == 1089f, "Preset_OtherCanvasComputes");
        var wide = new WindowMemo { CanvasH = 1200f, Room = 1187.32f, Frame = 170f, Pitch = 59.5f, MinW = 700f, LastW = 700f, LastH = 1187.3f };
        RowLayout.PresetSize(true, wide, 1200f, 640f, 1187.3f, out pw, out ph);
        Ok(pw == 700f, "Preset_KeepsLearnedTabsWidth");

        // Erste Oeffnung nach dem Start: Bild 0 nach der Vorgabe aus dem Bau (Ablage noch leer, nicht hingestellt), ab Bild 1
        // rechnet die Bridge aus dem Board mit Ablage. Mit gemerkter Groesse steht schon Bild 0, ohne springt es (wie 1.0.6).
        // 2.0: Bei Leinwand 1250 fuellen beide Faelle den Platz (kein Sprung mehr); gezeigt mit Leinwand 1500 (Raum fuer R 16 ohne Ablage).
        float roomU = RowLayout.BridgeRoom(1500f, -1.35f), pitchU = 57.1f / 0.96f;
        RowBox built = RowLayout.ComputeBridge(584f, 668f, roomU, Frame, pitchU, 36f, 0, GemStash.Size);
        RowBox shown = RowLayout.ComputeBridge(584f, 1017f, roomU, Frame, pitchU, 36f, 2, GemStash.Size);
        float bw, bh, sw, sh;
        RowLayout.BridgeDialog(built, 0, Frame, out bw, out bh);
        RowLayout.BridgeDialog(shown, 2, Frame, out sw, out sh);
        var lastMemo = new WindowMemo { CanvasH = 1440f, Room = roomU, Frame = Frame, Pitch = pitchU, LastW = sw, LastH = sh };
        RowLayout.PresetSize(false, lastMemo, 1440f, bw, bh, out pw, out ph);
        float noW, noH;
        RowLayout.PresetSize(false, null, 1440f, bw, bh, out noW, out noH);
        // 2.0.1: Die Groesse haengt nicht mehr an der Ablage (Declared deckt den HomeRow-Zuschlag); auch ohne Merken kein Sprung.
        Ok(Math.Abs(ph - sh) < 0.01f && Math.Abs(noH - sh) < 0.5f && Math.Abs(bh - sh) < 0.5f,
            "Size_FirstOpeningAfterStart (Bild 0 " + ph.ToString("0.0") + ", Bild 1 " + sh.ToString("0.0") + ", ohne Merken " + noH.ToString("0.0") + ")");
    }
}