// Gem Rows 2.2.1 (09.12.2026, Spieltest des Nutzers mit PoV 7.5.1 + SeneaL-Bridge 4.11.2):
// 1. Lage im Dialog der Bridge, nachgerechnet wie die Bridge rechnet (IL Bridge 4.11.2 / SeneaL UI 1.2.10, hier per Cecil
//    gegengeprueft): Board-Unterkante ueber der Reiter-Leiste, Dialog auf dem Bildschirm, Buttons in eigener Zeile ohne
//    Ueberlappung mit Ueberschriften - fuer die Einstellung des Nutzers, 1920 x 1080 (100 % und 125 %) und Leinwand 900.
// 2. Eitr-Anzeige des Aura-Bereichs = PoVs "Reserved eitr" (nur wirkende Auren), Ueberschrift mit "N on".
// Laeuft auch gegen die DLL von 2.2.0 (Build -Gegenprobe220, GEMROWS_ONLY=221): neue Mitglieder nur per Reflection, damit
// die Gegenprobe an der Sache rot wird und nicht am Laden.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void TaskV221()
    {
        System.Console.WriteLine("Gem Rows 2.2.1: Lage im Bridge-Dialog, Buttons in eigener Zeile, Eitr-Anzeige");
        BridgeIl411();
        int was = RowLayout.ButtonCount;
        try { Layout221(); }
        finally { RowLayout.ButtonCount = was; SetLayoutStatic("BridgeHomeSide", 0f); SetLayoutStatic("BridgeHomesPerRow", 0); }
        Eitr221();
    }

    // ---- Bridge 4.11.2 / SeneaL UI 1.2.10 (Konstanten aus dem IL, hier gegengeprueft) ----
    const float DlgContentTop = 74f, DlgHostFoot = 96f, DlgTabsUp = 71f, PovHeadY = 138f, BannerBottom = 134f;

    /// <summary>Setzt ein statisches Feld von RowLayout, wenn es das gibt (2.2.1); false = fehlt (2.2.0).</summary>
    static bool SetLayoutStatic(string name, object value)
    {
        FieldInfo f = typeof(RowLayout).GetField(name, BindingFlags.Public | BindingFlags.Static);
        if (f == null) return false;
        f.SetValue(null, value);
        return true;
    }

    /// <summary>GemWindow.HomeRow der Bridge 4.11.2: mit PoVs homeSide (&gt; 0) 24 + Zeilen x (homeSide + 6) - 6, sonst
    /// 24 + 2 x (H - 16) / 8.</summary>
    static float TrueHomeRow(float declared, int homes, float side, int perRow)
    {
        if (homes <= 0) return 0f;
        if (side > 0f) { int p = Math.Max(1, perRow); int lines = (homes + p - 1) / p; return 24f + lines * (side + 6f) - 6f; }
        return 24f + 2f * (declared - 16f) / 8f;
    }

    /// <summary>Wie die Bridge 4.11.2 das Board zeigt (Dialog-Einheiten ab Dialog-Oberkante): GemWindow.Size, Dialog.ContentH,
    /// Host = ContentH - Filter, ScaleBoard (Mitte auf 138 + (Wurzel - 148) / 2), FootTabs (H - 71).</summary>
    static void TrueView(RowBox b, int homes, float frame, float side, int perRow, out float h, out float top, out float bottom, out float hostTop,
        out float hostBottom, out float tabs)
    {
        float hr = TrueHomeRow(b.Declared, homes, side, perRow);
        h = Math.Max(400f, (b.Declared + hr) * 1.25f + 148f) + frame;
        float host = h - frame;
        hostTop = frame - DlgHostFoot;   // ContentTop 74 + Filterzeile (= Rahmen - 170)
        float rootH = Math.Max(400f, host);
        float anchor = PovHeadY + (rootH - 148f) * 0.5f;
        top = hostTop + anchor - 1.25f * (b.Declared + hr) / 2f;
        bottom = top + 1.25f * b.Height;
        hostBottom = hostTop + host;
        tabs = h - DlgTabsUp;
    }

    static void BridgeIl411()
    {
        string path = FindDownload("SatanicPanic-SeneaL_PoV_Bridge-4.11.2", @"extracted\SeneaLUI.PovSkills.dll");
        string ui = FindDownload("seneaL-SeneaL_UI-1.2.10", @"extracted\plugins\SeneaL-UI\SeneaL-UI.dll");
        if (path == null || ui == null) { Ok(false, "Bridge411_IlPresent (Bridge 4.11.2 oder SeneaL UI 1.2.10 fehlt im Download-Cache)"); return; }
        var rp = new Mono.Cecil.ReaderParameters { ReadingMode = Mono.Cecil.ReadingMode.Deferred };
        var bm = Mono.Cecil.ModuleDefinition.ReadModule(path, rp);
        var um = Mono.Cecil.ModuleDefinition.ReadModule(ui, rp);
        Func<Mono.Cecil.ModuleDefinition, string, string, Mono.Cecil.MethodDefinition> M = (mod, type, name) =>
        {
            Mono.Cecil.TypeDefinition t = AllTypes(mod).FirstOrDefault(x => x.FullName == type);
            return t == null ? null : t.Methods.FirstOrDefault(m => m.Name == name && m.HasBody);
        };
        Func<Mono.Cecil.MethodDefinition, float[], bool> R4 = (m, vs) => m != null && vs.All(v => m.Body.Instructions.Any(i =>
            i.OpCode.Code == Mono.Cecil.Cil.Code.Ldc_R4 && Math.Abs((float)i.Operand - v) < 0.001f));
        Func<Mono.Cecil.MethodDefinition, string, bool> Uses = (m, n) => m != null && m.Body.Instructions.Any(i =>
            i.Operand is Mono.Cecil.MemberReference && ((Mono.Cecil.MemberReference)i.Operand).Name == n);
        Mono.Cecil.MethodDefinition homeRow = M(bm, "SeneaLUI.PovSkills.GemWindow", "HomeRow"), scale = M(bm, "SeneaLUI.PovSkills.GemWindow", "ScaleBoard"),
            size = M(bm, "SeneaLUI.PovSkills.GemWindow", "Size"), foot = M(bm, "SeneaLUI.PovSkills.WindowGroup", "FootTabs"),
            cTop = M(um, "SeneaLUI.Components.Dialog", "get_ContentTop"), cH = M(um, "SeneaLUI.Components.Dialog", "get_ContentH");
        Ok(R4(homeRow, new[] { 24f, 6f, 16f, 8f }) && Uses(homeRow, "_homeSide") && Uses(homeRow, "_homesPerRow"),
            "Bridge411_HomeRowFromPovsHomeSide (24 + Zeilen x (homeSide + 6) - 6; sonst 24 + 2 x (H - 16) / 8)");
        Ok(R4(scale, new[] { 400f, PovHeadY, 148f, 0.5f, 1.25f }) && R4(size, new[] { 1.25f, 148f, 400f }) && Uses(size, "FootTabs"),
            "Bridge411_ScaleBoardAndSizeAsModelled (Mitte 138 + (Wurzel - 148) / 2, Dialog 1,25 x (H + HomeRow) + 148, mindestens 400)");
        Ok(R4(foot, new[] { 28f, 50f, 7f }) && R4(cTop, new[] { DlgContentTop }) && R4(cH, new[] { 18f, 50f, 28f }),
            "Bridge411_TabsBelowHost (Host endet 18 + 50 + 28 = 96, Reiter bei H - 71 ueber der Dialog-Unterkante)");
        // PoV 7.5.1 hat homeSide/homesPerRow (sonst rechnet die Bridge wie bisher)
        Type P = Pov.PanelType;
        FieldInfo hs = P == null ? null : P.GetField("homeSide", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public),
            hp = P == null ? null : P.GetField("homesPerRow", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Ok(!V751 || (hs != null && hs.FieldType == typeof(float) && hp != null && hp.FieldType == typeof(int)),
            "Pov751_HasHomeSideAndHomesPerRow (" + (hs == null ? "fehlt" : hs.FieldType.Name) + ", " + (hp == null ? "fehlt" : hp.FieldType.Name) + ")");
    }

    struct Case221 { public string Name; public float Room, Frame; }

    static void Layout221()
    {
        const float PitchU = 59.5f;
        // Leinwand in Einheiten des Dialogs (Inventar-Massstab 0,96): Valheim rechnet die Leinwand auf 1080 / GUI-Skalierung um,
        // unabhaengig von Aufloesung und Windows-Skalierung. 1920 x 1080 bei 100 % und 125 %: 1080 / 0,96 = 1125. Leinwand 900
        // (2.2.0-Meldung) = 1920 x 1080 mit 125 % als GUI-Faktor. Platz mit der Oberkante 32 (Rueckfallwert), Rahmen 250 gemessen.
        var cases = new[]
        {
            new Case221 { Name = "Nutzer 2560x1440 (Platz 1187,32 gemessen)", Room = 1187.32f, Frame = 250f },
            new Case221 { Name = "1920x1080 100 % (Leinwand 1125)", Room = RowLayout.BridgeRoom(1125f, RowLayout.BridgeTopFallback), Frame = 250f },
            new Case221 { Name = "1920x1080 125 % (Leinwand 1125)", Room = RowLayout.BridgeRoom(1125f, RowLayout.BridgeTopFallback), Frame = 250f },
            new Case221 { Name = "Leinwand 1000", Room = RowLayout.BridgeRoom(1000f, RowLayout.BridgeTopFallback), Frame = 250f },
            new Case221 { Name = "Leinwand 900", Room = RowLayout.BridgeRoom(900f, RowLayout.BridgeTopFallback), Frame = 250f },
            new Case221 { Name = "Leinwand 900, Rahmen 210", Room = RowLayout.BridgeRoom(900f, RowLayout.BridgeTopFallback), Frame = 210f },
        };
        // homeSide = Mathf.Min(BagIconSide, Breite - 32) in PoV 7.5.1 (Layout IL_027a-IL_0298); am Screenshot ~36 nachgerechnet
        float[] sides = { 36f, 48f, 70f };
        var badFit = new List<string>();
        var badHead = new List<string>();
        var badTop = new List<string>();
        var lines = new List<string>();
        bool hasStatics = SetLayoutStatic("BridgeHomeSide", 0f);
        foreach (Case221 c in cases)
            foreach (int homes in new[] { 0, 2, 9 })
                foreach (int stash in new[] { GemStash.Size, GemStash.Size + GemStash.RowSize })
                    foreach (float side in sides)
                    {
                        int per = Math.Max(1, (int)Math.Floor((584f - 20f - 12f + 6f) / (side + 6f)));
                        SetLayoutStatic("BridgeHomeSide", side);
                        SetLayoutStatic("BridgeHomesPerRow", per);
                        RowLayout.ButtonCount = 3;
                        RowBox b = RowLayout.ComputeBridge(584f, 668f, c.Room, c.Frame, PitchU, 36f, homes, stash);
                        RowLayout.ButtonCount = 0;
                        float h, top, bottom, hostTop, hostBottom, tabs;
                        TrueView(b, homes, c.Frame, side, per, out h, out top, out bottom, out hostTop, out hostBottom, out tabs);
                        string tag = c.Name + "/verliehen " + homes + "/Plaetze " + stash + "/homeSide " + side + ": ";
                        if (bottom > hostBottom + 0.5f || bottom > tabs + 0.5f)
                            badFit.Add(tag + "Board-Unterkante " + bottom.ToString("0") + " > Reiter-Leiste " + hostBottom.ToString("0") + " (um " + (bottom - hostBottom).ToString("0") + ")");
                        if (h > c.Room + 0.5f) badFit.Add(tag + "Dialog " + h.ToString("0") + " > Platz " + c.Room.ToString("0"));
                        if (RowLayout.TotalTop(b, stash) + RowLayout.TotalLineH > b.Height + 0.01f) badFit.Add(tag + "Gesamt-DPS unter dem Board");
                        if (top < hostTop + BannerBottom - 0.5f) badTop.Add(tag + "Board-Oberkante " + (top - hostTop).ToString("0") + " im Kopf von PoV (bis 134)");
                        // Buttons: eigene Zeile, unter dem Aura-Rahmen, Beschriftung ueber der Gem-Inventar-Ueberschrift, in der Breite
                        // PoV: Beschriftung 2 unter dem Button, 16 hoch (ButtonCell.Place); Ueberschrift ab StashY - 20
                        float capBottom = b.ButtonsTop + b.ButtonSide + 2f + RowLayout.ButtonCapH, headTop = b.StashY - RowLayout.StashHeadH;
                        float fx, fy, fw, fh;
                        RowLayout.AuraFrame(b, out fx, out fy, out fw, out fh);
                        float bx0, by0, bx2, by2;
                        RowLayout.ButtonAt(b, 0, out bx0, out by0);
                        RowLayout.ButtonAt(b, b.Buttons - 1, out bx2, out by2);
                        if (b.Buttons != 3) badHead.Add(tag + "Buttons " + b.Buttons);
                        else if (capBottom > headTop + 0.01f) badHead.Add(tag + "Beschriftung bis " + capBottom.ToString("0.0") + " in der Ueberschrift ab " + headTop.ToString("0.0"));
                        else if (b.ButtonsTop < fy + fh - 0.01f) badHead.Add(tag + "Buttons im Aura-Rahmen");
                        else if (b.StashHeadW < b.Width - 0.01f) badHead.Add(tag + "Ueberschrift nur " + b.StashHeadW.ToString("0") + " breit");
                        else if (bx0 - (b.ButtonPitch - b.ButtonSide) / 2f < -0.01f || bx2 + b.ButtonSide + (b.ButtonPitch - b.ButtonSide) / 2f > b.Width + 0.01f) badHead.Add(tag + "Buttons ausserhalb der Breite");
                        if (homes == 2 && stash == GemStash.Size && side == 36f && c.Name != cases[2].Name)
                            lines.Add(c.Name + ": R " + b.R.ToString("0.0") + ", Zelle " + b.Cell.ToString("0.0") + ", Button " + b.ButtonSide.ToString("0") + ", Dialog " + h.ToString("0")
                                + " (Platz " + c.Room.ToString("0") + "), Board-Unterkante " + bottom.ToString("0") + " / Reiter-Leiste " + hostBottom.ToString("0") + " (Reiter " + tabs.ToString("0") + ")");
                    }
        Ok(badFit.Count == 0, "Layout221_WindowEndsAboveTabBarAndFitsScreen (6 Faelle x verliehen 0/2/9 x 48/56 Plaetze x homeSide 36/48/70"
            + (hasStatics ? "" : "; RowLayout ohne BridgeHomeSide = 2.2.0") + (badFit.Count == 0 ? "" : "; " + badFit.Count + " zu hoch: " + string.Join("; ", badFit.Take(4).ToArray())) + ")");
        Ok(badHead.Count == 0, "Layout221_ButtonsOwnLineNoOverlapWithHeadings" + (badHead.Count == 0 ? "" : " (" + badHead.Count + ": " + string.Join("; ", badHead.Take(3).ToArray()) + ")"));
        Ok(badTop.Count == 0, "Layout221_BoardBelowPovsHeader" + (badTop.Count == 0 ? "" : " (" + string.Join("; ", badTop.Take(3).ToArray()) + ")"));
        System.Console.WriteLine("    Lage je Fall (Ablage 2, 48 Plaetze, homeSide 36; Dialog-Einheiten):");
        foreach (string l in lines) System.Console.WriteLine("      " + l);

        // Einstellung des Nutzers: Reihen voll gross wie in 2.2.0 (R 15,49), nur die Zellen geben die Button-Zeile her
        SetLayoutStatic("BridgeHomeSide", 36f);
        SetLayoutStatic("BridgeHomesPerRow", 14);
        RowLayout.ButtonCount = 0;
        RowBox u0 = RowLayout.ComputeBridge(584f, 668f, 1187.32f, 250f, PitchU, 36f, 2, GemStash.Size);
        RowLayout.ButtonCount = 3;
        RowBox u3 = RowLayout.ComputeBridge(584f, 668f, 1187.32f, 250f, PitchU, 36f, 2, GemStash.Size);
        RowLayout.ButtonCount = 0;
        Ok(Math.Abs(u0.R - u3.R) < 0.001f && u3.Cell >= RowLayout.CellFloor - 0.01f && u3.Cell < u0.Cell,
            "Layout221_UserSetupRowsFullSize (R " + u0.R.ToString("0.00") + " / " + u3.R.ToString("0.00") + ", Zelle " + u0.Cell.ToString("0.00") + " -> " + u3.Cell.ToString("0.00") + ")");

        // Gegenstueck zum Spieltest: 2.2.0-Rechnung (alte HomeRow-Formel) unter Bridge 4.11.2 - so sah es aus
        SetLayoutStatic("BridgeHomeSide", 0f);
        SetLayoutStatic("BridgeHomesPerRow", 0);
        RowLayout.ButtonCount = 3;
        RowBox old = RowLayout.ComputeBridge(584f, 668f, 1187.32f, 250f, PitchU, 36f, 2, GemStash.Size);
        RowLayout.ButtonCount = 0;
        float oh, ot, ob, oht, ohb, otb;
        TrueView(old, 2, 250f, 36f, 14, out oh, out ot, out ob, out oht, out ohb, out otb);
        System.Console.WriteLine("    Ohne homeSide (wie 2.2.0) unter Bridge 4.11.2, Einstellung des Nutzers: Dialog " + oh.ToString("0") + " statt " + (1.25f * old.Height + 398f).ToString("0")
            + ", Board-Unterkante " + ob.ToString("0") + ", Reiter-Leiste ab " + ohb.ToString("0") + " (Reiter " + otb.ToString("0") + "): " + (ob - ohb).ToString("0") + " verdeckt");
    }

    // ---- Eitr-Anzeige ----
    static void Eitr221()
    {
        if (!Defs.ContainsKey("res-aura"))
        {
            object ra = MakeDef("res-aura", Pov.RoleAura, 512 | 8388608, 0, 0, false, null, false, false, false);
            ((List<KeyValuePair<string, float>>)Pov.GemDefType.GetField("Params").GetValue(ra)).Add(new KeyValuePair<string, float>("reserve-share", 0.2f));
        }
        MethodInfo auraReserve = typeof(RowView).GetMethod("AuraReserve", BindingFlags.Public | BindingFlags.Static);
        object b = OpenAll(Pov.FreshBoard());
        for (int k = 0; k < 3; k++) Pov.CellsOf(b)[Rows.AuraId(k)] = Inst("res-aura");
        Pov.OnOf(b).Add(Rows.AuraId(0));
        Pov.OnOf(b).Add(Rows.AuraId(1));   // die dritte bleibt aus (Zustand 2)
        object sc = Pov.Resolve(b, 100f, 100f, 1f, 100f);
        IDictionary nodes = Pov.NodesOf(sc);
        float header = Pov.SchemeReserved(sc), all = 0f;
        var states = new List<string>();
        for (int k = 0; k < Rows.AuraCount; k++)
        {
            object n = nodes.Contains(Rows.AuraId(k)) ? nodes[Rows.AuraId(k)] : null;
            if (n == null) continue;
            all += Pov.NodeReserve(n);
            states.Add(Rows.AuraId(k) + "=" + Pov.NodeState(n));
        }
        float shown = auraReserve == null ? all : (float)auraReserve.Invoke(null, new object[] { nodes });
        Ok(auraReserve != null && header > 0f && Math.Abs(shown - header) < 0.01f && all > header + 0.01f,
            "Eitr221_ActiveEqualsPovsReservedEitr (PoV " + header.ToString("0.#") + ", angezeigt " + (auraReserve == null ? "wie 2.2.0: alle Plaetze " : "") + shown.ToString("0.#")
            + ", alle Plaetze " + all.ToString("0.#") + "; " + string.Join(" ", states.ToArray()) + ")");

        // ausgesetzt mangels Eitr (Zustand 3): wenig maximales Eitr
        object sc3 = Pov.Resolve(b, 100f, 25f, 1f, 100f);
        IDictionary n3 = Pov.NodesOf(sc3);
        var st3 = new List<string>();
        bool any3 = false;
        for (int k = 0; k < 3; k++) { object n = n3.Contains(Rows.AuraId(k)) ? n3[Rows.AuraId(k)] : null; if (n == null) continue; int s = Pov.NodeState(n); any3 |= s == 3; st3.Add(Rows.AuraId(k) + "=" + s); }
        float shown3 = auraReserve == null ? -1f : (float)auraReserve.Invoke(null, new object[] { n3 });
        Ok(auraReserve != null && Math.Abs(shown3 - Pov.SchemeReserved(sc3)) < 0.01f,
            "Eitr221_SuspendedAurasNotCounted (PoV " + Pov.SchemeReserved(sc3).ToString("0.#") + ", angezeigt " + shown3.ToString("0.#") + "; " + string.Join(" ", st3.ToArray())
            + (any3 ? "" : "; offline kein Zustand 3 erreicht") + ")");

        // Die Anzeige nimmt diese Summe (Cecil am geladenen Gem Rows: RefreshAuras ruft AuraReserve, nicht mehr Node.Reserve je Platz)
        var gm = Mono.Cecil.ModuleDefinition.ReadModule(typeof(RowLayout).Assembly.Location, new Mono.Cecil.ReaderParameters { ReadingMode = Mono.Cecil.ReadingMode.Deferred });
        Mono.Cecil.MethodDefinition ra2 = AllTypes(gm).Where(t => t.FullName == "Senfdeckel.PoVGemRows.RowPanel").SelectMany(t => t.Methods).FirstOrDefault(m => m.Name == "RefreshAuras" && m.HasBody);
        Func<string, bool> calls = n => ra2 != null && ra2.Body.Instructions.Any(i => i.Operand is Mono.Cecil.MethodReference && ((Mono.Cecil.MethodReference)i.Operand).Name == n);
        Ok(calls("AuraReserve") && !calls("NodeReserve"), "Eitr221_RefreshAurasUsesActiveSum (AuraReserve " + calls("AuraReserve") + ", NodeReserve direkt " + calls("NodeReserve") + ")");

        // Ueberschrift: Zahl der eingeschalteten; laengste Fassung passt in die schmalste Board-Breite (451 unter der Bridge)
        string cap = UnlockShop.AuraCaption(6, 6, 5, 0.10f), longest = UnlockShop.AuraCaption(6, 6, 6, 0.10f);
        // vorsichtige Schaetzung bei 13 pt: Titel in Grossbuchstaben mit 0,2 em Sperrung 0,95 em je Zeichen, Rest 0,6 em; am
        // Screenshot 09.12. ist die echte Breite rund 0,78 davon ("AURAS 6 / 6 open · reserve +40 %": 216 Board-Einheiten)
        float est = (5f * 0.95f + 2f * 0.3f + longest.Length * 0.6f) * 13f;
        Ok(cap == "6 / 6 open · 5 on · reserve +40 %" && est <= 451.2f,
            "Eitr221_CaptionShowsAurasOn (\"" + cap + "\"; laengste \"" + longest + "\" geschaetzt " + est.ToString("0") + " von 451, am Screenshot geeicht ~" + (est * 0.78f).ToString("0") + ")");
        Ok(UnlockShop.AuraCaption(0, 6, 0, 0.10f) == "0 / 6 open", "Eitr221_CaptionWithoutAurasUnchanged (" + UnlockShop.AuraCaption(0, 6, 0, 0.10f) + ")");
    }
}
