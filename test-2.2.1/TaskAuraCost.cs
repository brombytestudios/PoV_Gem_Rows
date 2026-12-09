// Aufgabe 4 des 2.0-Plans: Eitr-Aufschlag im Aura-Bereich (+pct je weitere eingeschaltete Aura).
using System;
using System.Collections.Generic;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void TaskAuraCost()
    {
        System.Console.WriteLine("Aura-Aufschlag");
        Func<float, float, bool> Near = delegate (float x, float y) { return Math.Abs(x - y) < 0.0001f; };
        Ok(Near(AuraCost.Factor(1, 0.1f), 1f) && Near(AuraCost.Factor(2, 0.1f), 1.1f) && Near(AuraCost.Factor(3, 0.1f), 1.2f)
            && Near(AuraCost.Factor(6, 0.1f), 1.5f) && Near(AuraCost.Factor(6, 0.15f), 1.75f), "Factor_Table");
        Ok(Near(AuraCost.Factor(0, 0.1f), 1f) && Near(AuraCost.Factor(-3, 0.1f), 1f) && Near(AuraCost.Factor(4, -1f), 1f), "Factor_ZeroAndNegative");

        object b = OpenAll(Pov.FreshBoard());
        Pov.CellsOf(b)["ra0"] = Inst("rune-aura");
        Pov.CellsOf(b)["ra1"] = Inst("rune-aura");
        Pov.CellsOf(b)["ra2"] = Inst("rune-aura");
        Pov.CellsOf(b)["r0s0"] = Inst("aura-curses");
        Pov.CellsOf(b)["rb0"] = Inst("aura-reach");
        HashSet<string> on = Pov.OnOf(b);
        on.Add("ra0"); on.Add("ra2"); on.Add("r0s0"); on.Add("rb0"); on.Add("ra4");   // ra4 ist leer
        Ok(AuraCost.CountOn(b) == 2, "Count_OnlyOnAurasInArea (" + AuraCost.CountOn(b) + ")");

        object sc = Pov.Resolve(b, 100f, 200f, 1f, 200f);
        object node = Node(sc, "ra0"), row = Node(sc, "r0s0"), sup = Node(sc, "rb0");
        float r1 = 40f, r2 = 40f, r3 = 40f;
        AuraCost.Current = b;
        try
        {
            AuraCost.ReservePostfix(node, ref r1);
            AuraCost.ReservePostfix(row, ref r2);
            AuraCost.ReservePostfix(sup, ref r3);
        }
        finally { AuraCost.Current = null; }
        float r4 = 40f;
        AuraCost.ReservePostfix(node, ref r4);   // ohne laufendes Resolve: unveraendert
        Ok(node != null && Near(r1, 44f) && Near(r2, 40f) && Near(r3, 40f) && Near(r4, 40f),
            "Postfix_ScalesAuraCellsOnly (" + r1 + ", Reihe " + r2 + ", Support " + r3 + ", ohne Board " + r4 + ")");
    }
}
