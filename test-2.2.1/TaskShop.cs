// Aufgabe 7 des 2.0-Plans: Freischalten mit Stufe und Items (Bestand/Bedarf, zweiter Klick bestaetigt, nichts wird
// verbraucht, solange etwas fehlt).
using System;
using System.Collections.Generic;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void TaskShop()
    {
        System.Console.WriteLine("Freischalten 2.0");

        // Kall hat in diesem Modpack keine Trophaee (weder Valheim noch PoV noch Beyond kennen TrophyKall); Boss-Item ist die
        // Essenz, die PoV und Beyond fuer jeden Boss fuehren.
        string kall = UnlockDefaults.CostText(Step.Rows78);
        Ok(kall.StartsWith("PT_EssenceOfKall:1,") && !kall.Contains("TrophyKall"), "Defaults_KallUsesEssence (" + kall + ")");

        // Bestaetigung: zweiter Klick auf denselben Schritt innerhalb von 5 s
        var c1 = new UnlockConfirm();
        bool a1 = c1.Click(Step.Col2, 0f), a2 = c1.Click(Step.Col2, 3f), a3 = c1.Click(Step.Col2, 3.5f);
        Ok(!a1 && a2 && !a3, "Shop_ConfirmNeedsSecondClick");
        var c2 = new UnlockConfirm();
        bool b1 = c2.Click(Step.Col2, 0f), b2 = c2.Click(Step.Col2, 6f), b3 = c2.Click(Step.Col2, 7f);
        Ok(!b1 && !b2 && b3, "Shop_ConfirmExpiresAfter5s");
        var c3 = new UnlockConfirm();
        bool d1 = c3.Click(Step.Col2, 0f), d2 = c3.Click(Step.Col3, 1f), d3 = c3.Click(Step.Col3, 2f);
        Ok(!d1 && !d2 && d3, "Shop_ConfirmOtherStepRearms");
        // Pruefbefund 3: ein Doppelklick (zweiter Klick unter 0,4 s) kauft nicht
        var c4 = new UnlockConfirm();
        bool e1 = c4.Click(Step.Col2, 0f), e2 = c4.Click(Step.Col2, 0.1f), e3 = c4.Click(Step.Col2, 1f);
        Ok(!e1 && !e2 && e3, "Shop_DoubleClickDoesNotBuy");

        // Sperre: fehlende Stufe und Items in Reihenfolge der Kosten; bezahlbar = null; erledigt und Ring-Reihenfolge zuerst
        Cost cost = Cost.Parse(Step.Col5, 130, "TrophySeekerQueen:1,PT_BrandQueen:1,Eitr:10,BlackCore:5");
        var have = new Dictionary<string, int> { { "TrophySeekerQueen", 1 }, { "PT_BrandQueen", 0 }, { "Eitr", 10 }, { "BlackCore", 3 } };
        Func<string, int> count = k => { int n; return have.TryGetValue(k, out n) ? n : 0; };
        List<string> miss;
        string why = UnlockShop.Block(U(Step.Col1, Step.Col2, Step.Col3, Step.Col4), cost, count, 118, out miss);
        Ok(why == UnlockShop.MissingKey && string.Join(",", miss.ToArray()) == "level,PT_BrandQueen,BlackCore",
            "Shop_BlockListsMissing (" + why + ": " + string.Join(",", miss.ToArray()) + ")");
        have["PT_BrandQueen"] = 1;
        have["BlackCore"] = 7;
        why = UnlockShop.Block(U(Step.Col1), cost, count, 130, out miss);
        Ok(why == null && miss.Count == 0, "Shop_BlockNullWhenPayable");
        Ok(UnlockShop.Block(U(Step.Col5), cost, count, 200, out miss) == Unlocks.Done, "Shop_BlockDone");
        Ok(UnlockShop.Block(U(), UnlockConfig.CostOf(Step.Ring4), k => 99, 200, out miss) == Unlocks.RingOrder, "Shop_BlockRingOrder");

        // Zeilen fuer Tooltip und Meldung: Stufe zuerst, dann die Items mit Anzeigenamen
        List<UnlockLine> lines = UnlockShop.Lines(cost, count, 118, id => id == "PT_BrandQueen" ? "Queen's Brand" : id);
        Ok(lines.Count == 5 && lines[0].Key == Cost.LevelKey && lines[0].Have == 118 && lines[0].Need == 130 && !lines[0].Ok
            && lines[2].Name == "Queen's Brand" && lines[2].Ok && lines[4].Have == 7 && lines[4].Ok, "Shop_Lines");
        string tip = UnlockShop.TipText(lines);
        Ok(tip.Contains("118 / 130") && tip.Contains("Queen's Brand") && tip.Contains("7 / 5"), "Shop_TipShowsHaveAndNeed");

        // Titel je Schritt
        Ok(UnlockShop.Title(Step.Col5) == "Support column 5 · Mistlands" && UnlockShop.Title(Step.Rows78) == "Rows 7 and 8 · Deep North"
            && UnlockShop.Title(Step.Ring3) == "Ring cell 3 · Swamp", "Shop_Titles (" + UnlockShop.Title(Step.Col5) + ")");

        // Aura-Ueberschrift: belegte / offene Aura-Plaetze und Aufschlag der eingeschalteten
        // 2.2.1: dazu die Zahl der eingeschalteten ("3 on"), nur wenn eine Aura liegt
        Ok(UnlockShop.AuraCaption(3, 4, 3, 0.10f) == "3 / 4 open · 3 on · reserve +20 %" && UnlockShop.AuraCaption(0, 0, 0, 0.10f) == "0 / 0 open",
            "Shop_AuraCaption (" + UnlockShop.AuraCaption(3, 4, 3, 0.10f) + ")");
    }
}
