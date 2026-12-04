// Aufgabe 4: Reihen oeffnen.
using System.Collections.Generic;
using Senfdeckel.PoVGemRows;

public static partial class GemRowsTest
{
    static void Task4()
    {
        System.Console.WriteLine("Aufgabe 4");
        object b = Pov.FreshBoard();
        HashSet<string> u = Pov.UnlockedOf(b);
        int first = RowUnlock.NextLocked(u);
        RowUnlock.AddRow(u, first);
        int second = RowUnlock.NextLocked(u);
        bool open = Pov.IsOpen(b, "r3s5") && Pov.IsOpen(b, "r3s0") && !Pov.IsOpen(b, "r4s0");
        for (int r = 0; r < Rows.RowCount; r++) RowUnlock.AddRow(u, r);
        int none = RowUnlock.NextLocked(u);
        Ok(first == 3 && second == 4 && open && none == -1, "NextLocked_StartsAtRow4 (" + first + ", " + second + ", " + open + ", " + none + ")");
    }
}
