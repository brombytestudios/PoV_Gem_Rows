// PoV Gem Rows: Gem-Inventar mit 24 Plaetzen im Gem-Fenster (Entwurf Abschnitt 5).
// Gespeichert in Player.m_customData["senfdeckel.gemrows.stash"] als PoV-GemInstance.Raw je Platz, mit '|' getrennt.
// Bewusst NICHT in BoardState.Cells: dort sammeln Gems ueber Gem Extensions XP; im Gem-Inventar wirken sie nicht.
// Unbekannte Gem-IDs (entfernte Mod-Gems) bleiben als Rohtext stehen.
// Seit 1.0.1 (Wunsch des Nutzers 04.12.2026): Reicht beim Umzug der Platz nicht, waechst das Gem-Inventar voruebergehend um
// Extra-Reihen zu 6 Plaetzen (AddOverflow) statt Gems auf den Boden zu legen. Wird unter 24 Platz frei, ruecken die
// Extra-Gems nach, und leere Extra-Reihen verschwinden (Normalize, bei jedem Laden und Speichern). Neue Gems aus Tasche
// oder Reihe kommen nur auf die festen 24 Plaetze.
using System;
using System.Collections;
using System.Collections.Generic;

namespace Senfdeckel.PoVGemRows
{
    public class GemStash
    {
        public const int Size = 24, RowSize = 6;
        public const string Key = "senfdeckel.gemrows.stash";
        public readonly List<string> Slots = new List<string>();

        public int Count { get { return Slots.Count; } }

        public static GemStash Parse(string raw)
        {
            var s = new GemStash();
            string[] parts = string.IsNullOrEmpty(raw) ? new string[0] : raw.Split('|');
            for (int i = 0; i < Math.Max(Size, parts.Length); i++) s.Slots.Add(i < parts.Length ? parts[i] : "");
            s.Normalize();
            return s;
        }

        public string Serialize() { Normalize(); return string.Join("|", Slots.ToArray()); }

        /// <summary>Extra-Gems in frei gewordene feste Plaetze, leere Extra-Reihen weg, Extra-Plaetze auf ganze Reihen.</summary>
        public void Normalize()
        {
            for (int i = 0; i < Slots.Count; i++) if (Slots[i] == null) Slots[i] = "";
            while (Slots.Count < Size) Slots.Add("");
            for (int i = Size; i < Slots.Count; i++)
            {
                if (Slots[i] == "") continue;
                int free = FirstFree();
                if (free < 0) break;
                Slots[free] = Slots[i];
                Slots[i] = "";
            }
            int used = Slots.Count;
            while (used > Size && Slots[used - 1] == "") used--;
            int keep = used <= Size ? Size : Size + (used - Size + RowSize - 1) / RowSize * RowSize;
            if (Slots.Count > keep) Slots.RemoveRange(keep, Slots.Count - keep);
            while (Slots.Count < keep) Slots.Add("");
        }

        /// <summary>Nur fuer den Umzug: Gem auf einen Extra-Platz, bei Bedarf mit einer neuen Extra-Reihe.</summary>
        public void AddOverflow(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return;
            Normalize();
            for (int i = Size; i < Slots.Count; i++)
                if (Slots[i] == "") { Slots[i] = raw; return; }
            int at = Slots.Count;
            for (int i = 0; i < RowSize; i++) Slots.Add("");
            Slots[at] = raw;
        }

        /// <summary>Nimmt dieser Platz neue Gems aus Tasche oder Reihe an? Nur die festen 24.</summary>
        public static bool TakesNew(int slot) { return slot >= 0 && slot < Size; }

        public int FirstFree() { for (int i = 0; i < Size; i++) if (string.IsNullOrEmpty(Slots[i])) return i; return -1; }

        public int FreeCount { get { int n = 0; for (int i = 0; i < Size; i++) if (string.IsNullOrEmpty(Slots[i])) n++; return n; } }
        public static string IidOfRaw(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return null;
            string[] p = raw.Split('~');
            return p.Length > 1 ? p[1] : null;
        }

        public bool HasIid(string iid) { foreach (string s in Slots) if (iid != null && IidOfRaw(s) == iid) return true; return false; }

        /// <summary>Tauscht zwei Plaetze (auch mit einem leeren).</summary>
        public void Swap(int a, int b)
        {
            if (a < 0 || b < 0 || a >= Count || b >= Count || a == b) return;
            string t = Slots[a];
            Slots[a] = Slots[b];
            Slots[b] = t;
        }

        // ---- Laufzeit (nur im Spiel, lokaler Spieler) ----

        public static GemStash Load(Player p)
        {
            string raw;
            return Parse(p != null && p.m_customData.TryGetValue(Key, out raw) ? raw : null);
        }

        public static void Save(Player p, GemStash s) { if (p != null) p.m_customData[Key] = s.Serialize(); }

        static string Why(string key, string english) { return Pov.Refuse(Pov.L(key, english)); }

        public static string SwapSlots(int a, int b)
        {
            Player p = Player.m_localPlayer;
            if (p == null) return "no player";
            GemStash s = Load(p);
            s.Swap(a, b);
            Save(p, s);
            return null;
        }

        static string ExtraWhy() { return Why("gemrows.extra-slot", "Extra places only hold gems from the rebuild; they go away once there is room"); }

        static string CombatWhy() { return Why("gem.refuse.combat", "Gems leave the board only out of combat"); }

        /// <summary>Gem aus der Tasche auf einen Platz (slot -1 = erster freier). null = erledigt.</summary>
        public static string FromBag(ItemDrop.ItemData item, int slot)
        {
            Player p = Player.m_localPlayer;
            if (p == null || item == null || !p.GetInventory().ContainsItem(item)) return "no item";
            object inst = Pov.InstanceOf(item);
            if (inst == null) return Why("gem.refuse.not-gem", "Only skill gems go on the board");
            if (Pov.IsGranted(Pov.DefOf(inst))) return Why("gemrows.refuse.granted", "Granted gems stay in their own cell");
            GemStash s = Load(p);
            if (slot < 0) slot = s.FirstFree();
            if (slot < 0) return Why("gemrows.stash-full", "The gem inventory is full");
            if (!TakesNew(slot)) return ExtraWhy();
            if (!string.IsNullOrEmpty(s.Slots[slot])) return Why("gemrows.slot-taken", "That place is taken");
            s.Slots[slot] = Pov.RawOf(inst);
            Save(p, s);
            p.GetInventory().RemoveItem(item);
            return null;
        }

        /// <summary>Gem von Platz slot hinaus: erst put (z. B. in die Tasche), dann den Platz leeren. false = put scheiterte,
        /// der Gem bleibt auf seinem Platz.</summary>
        public static bool TakeOut(GemStash s, int slot, Func<bool> put)
        {
            if (s == null || slot < 0 || slot >= s.Count || string.IsNullOrEmpty(s.Slots[slot])) return false;
            if (!put()) return false;
            s.Slots[slot] = "";
            return true;
        }

        /// <summary>Gem von einem Platz in die Tasche. Seit 1.0.4 ueber eine freie sichtbare Zelle (BagCells) statt
        /// CanAddItem, das unter PoV 7 Items statt Zellen zaehlt; der Platz wird erst geleert, wenn der Gem in der Tasche liegt.</summary>
        public static string ToBag(int slot)
        {
            Player p = Player.m_localPlayer;
            if (p == null) return "no player";
            GemStash s = Load(p);
            if (slot < 0 || slot >= s.Count || string.IsNullOrEmpty(s.Slots[slot])) return "empty";
            object inst = Pov.ParseInstance(s.Slots[slot]);
            if (inst == null) return Why("gemrows.unknown", "This gem no longer exists in the game");
            ItemDrop.ItemData item = Pov.ItemOf(inst);
            Inventory inv = p.GetInventory();
            if (item == null || !TakeOut(s, slot, () => BagCells.Put(inv, item))) return Why("gemrows.bag-full", "No room in the bag");
            Save(p, s);
            return null;
        }

        /// <summary>Gem von einem Platz in eine Reihen-Zelle; ein Gem, der dort lag, kommt auf den Platz.</summary>
        public static string ToRow(int slot, string cellId)
        {
            Player p = Player.m_localPlayer;
            object now = p == null ? null : Pov.StateNow();
            if (now == null) return "no player";
            GemStash s = Load(p);
            if (slot < 0 || slot >= s.Count || string.IsNullOrEmpty(s.Slots[slot])) return "empty";
            if (!Rows.IsRowCell(cellId)) return "no row";
            object inst = Pov.ParseInstance(s.Slots[slot]);
            if (inst == null) return Why("gemrows.unknown", "This gem no longer exists in the game");
            if (!Pov.IsOpen(now, cellId)) return Why("gem.refuse.locked", "The cell is locked: a Awakening Chisel opens it");
            string iid = Pov.IidOf(inst);
            foreach (DictionaryEntry e in Pov.CellsOf(now))
                if (e.Value != null && Pov.IidOf(e.Value) == iid)
                {
                    s.Slots[slot] = "";   // Doppel (Absturz zwischen zwei Speichervorgaengen): der Gem liegt schon auf dem Board
                    Save(p, s);
                    return Why("gem.refuse.same", "This gem is already on the board");
                }
            object next = Pov.Copy(now);
            IDictionary cells = Pov.CellsOf(next);
            object prev = cells.Contains(cellId) ? cells[cellId] : null;
            if (prev != null && Pov.IsGranted(Pov.DefOf(prev))) return Why("gemrows.refuse.granted", "Granted gems stay in their own cell");
            if (prev != null && PovUi.CombatLocked(p)) return CombatWhy();
            cells[cellId] = inst;
            Pov.InputOf(next).Remove(cellId);
            string why = Pov.Validate(now, next);
            if (why != null) return why;
            s.Slots[slot] = prev == null ? "" : Pov.RawOf(prev);
            Save(p, s);
            Pov.Adopt(next);
            return null;
        }

        /// <summary>Gem aus einer Reihen-Zelle auf einen Platz (slot -1 = erster freier). Ist das Gem-Inventar voll oder der
        /// Gem verliehen, geht PoVs eigener Weg (Tasche bzw. Ablage).</summary>
        public static string FromRow(string cellId, int slot)
        {
            Player p = Player.m_localPlayer;
            object now = p == null ? null : Pov.StateNow();
            if (now == null) return "no player";
            IDictionary cells = Pov.CellsOf(now);
            object inst = cells.Contains(cellId) ? cells[cellId] : null;
            if (inst == null) return "empty";
            GemStash s = Load(p);
            if (slot < 0) slot = s.FirstFree();
            else if (!TakesNew(slot)) return ExtraWhy();
            if (Pov.IsGranted(Pov.DefOf(inst)) || slot < 0 || !string.IsNullOrEmpty(s.Slots[slot])) return Pov.RemoveFromBoard(cellId);
            if (PovUi.CombatLocked(p)) return CombatWhy();
            object next = Pov.Copy(now);
            Pov.CellsOf(next).Remove(cellId);
            Pov.InputOf(next).Remove(cellId);
            Pov.OnOf(next).Remove(cellId);
            s.Slots[slot] = Pov.RawOf(inst);
            Save(p, s);   // erst das Inventar, dann das Board: ein Absturz dazwischen verdoppelt hoechstens, verliert nichts
            Pov.Adopt(next);
            return null;
        }
    }
}
