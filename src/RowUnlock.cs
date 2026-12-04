// PoV Gem Rows: Reihen 4-10 oeffnen sich von oben nach unten, je 1 Awakening Chisel (Entwurf Abschnitt 4).
// Gespeichert in PoVs BoardState.Unlocked (alle 6 Zell-IDs der Reihe); die Startreihen sind ueber Cell.StartOpen offen.
using System.Collections.Generic;

namespace Senfdeckel.PoVGemRows
{
    public static class RowUnlock
    {
        /// <summary>Naechste gesperrte Reihe (3-9) oder -1, wenn alle offen sind.</summary>
        public static int NextLocked(HashSet<string> unlocked)
        {
            for (int r = Rows.OpenRows; r < Rows.RowCount; r++)
                if (!unlocked.Contains(Rows.Id(r, 0))) return r;
            return -1;
        }

        public static void AddRow(HashSet<string> unlocked, int row)
        {
            for (int s = 0; s < Rows.SlotCount; s++) unlocked.Add(Rows.Id(row, s));
        }

        public static bool IsRowOpen(object board, int row) { return Pov.IsOpen(board, Rows.Id(row, 0)); }

        /// <summary>Oeffnet die naechste gesperrte Reihe fuer 1 Awakening Chisel aus der Tasche. null = geoeffnet, sonst der Grund.</summary>
        public static string UnlockNext()
        {
            Player p = Player.m_localPlayer;
            object now = p == null ? null : Pov.StateNow();
            if (now == null) return "no player";
            int row = NextLocked(Pov.UnlockedOf(now));
            if (row < 0) return Pov.Refuse(Pov.L("gemrows.refuse.all-open", "All rows are open"));
            ItemDrop.ItemData chisel = null;
            foreach (ItemDrop.ItemData it in p.GetInventory().GetAllItems()) if (Pov.IsChisel(it)) { chisel = it; break; }
            if (chisel == null) return Pov.Refuse(Pov.L("gem.refuse.no-chisel", "No Awakening Chisel in the bag"));
            object next = Pov.Copy(now);
            AddRow(Pov.UnlockedOf(next), row);
            p.GetInventory().RemoveItem(chisel, 1);
            Pov.Adopt(next);
            return null;
        }
    }
}
