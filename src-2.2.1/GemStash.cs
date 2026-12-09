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
        /// <summary>Seit 1.0.5 (Wunsch des Nutzers 05.12.: "richtiges Inventar raster mit 8x4") 8 x 4 Plaetze, Extra-Reihen zu 8.
        /// Seit 2.0.0 8 x 6 = 48 (alle Gems kommen einmal zurueck); Format v2 bleibt, ein 1.x-Stand mit Extra-Plaetzen rueckt ein.</summary>
        public const int Size = 48, RowSize = 8;
        /// <summary>Bis 1.0.4: 24 Plaetze zu 6 je Reihe, Extra-Reihen zu 6, gespeichert ohne Kennung.</summary>
        public const int OldSize = 24, OldRowSize = 6;
        /// <summary>Kennung vorn im gespeicherten Text (seit 1.0.5). Ein Gem-Rohtext enthaelt immer '~', kann also nie so heissen.</summary>
        public const string Version = "v2";
        public const string Key = "senfdeckel.gemrows.stash";
        public readonly List<string> Slots = new List<string>();

        public int Count { get { return Slots.Count; } }

        public static GemStash Parse(string raw)
        {
            var s = new GemStash();
            string[] parts = string.IsNullOrEmpty(raw) ? new string[0] : raw.Split('|');
            if (parts.Length > 0 && parts[0] == Version)
                for (int i = 1; i < parts.Length; i++) s.Slots.Add(parts[i]);
            else s.FromOld(parts);
            s.Normalize();
            return s;
        }

        /// <summary>Alter Stand (bis 1.0.4): jeder Gem behaelt Reihe und Spalte (alter Index r*6+c -> r*8+c); alte Extra-Gems
        /// kommen auf die ersten freien Plaetze (die neuen Spalten 7 und 8), was dann noch uebrig ist, auf Extra-Reihen zu 8.</summary>
        void FromOld(string[] parts)
        {
            for (int i = 0; i < Size; i++) Slots.Add("");
            var extra = new List<string>();
            for (int i = 0; i < parts.Length; i++)
            {
                if (string.IsNullOrEmpty(parts[i])) continue;
                if (i < OldSize) Slots[i / OldRowSize * RowSize + i % OldRowSize] = parts[i];
                else extra.Add(parts[i]);
            }
            foreach (string g in extra)
            {
                int free = FirstFree();
                if (free >= 0) Slots[free] = g;
                else AddOverflow(g);
            }
        }

        public string Serialize() { Normalize(); return Version + "|" + string.Join("|", Slots.ToArray()); }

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

        /// <summary>2.0.1 (Spieltest, Befund 4): Tooltip fuer einen Gem, den das Spiel nicht mehr kennt (Mod entfernt oder Gem
        /// gestrichen, z. B. senf-capacity seit Gem Extensions 2.0). Er bleibt liegen; null = leerer Platz.</summary>
        public static string UnknownTip(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return null;
            int cut = raw.IndexOf('~');
            string id = cut > 0 ? raw.Substring(0, cut) : raw;
            return string.Format(Pov.L("gemrows.unknown.tip", "Unknown gem \"{0}\": it no longer exists in the game (its mod was removed or changed). It stays here and takes no effect."), id);
        }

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

        /// <summary>Pruefbefund 6: null = darf als Item in die Tasche; verliehene Gems nie (das waere eine zweite, echte Kopie
        /// neben der Leihgabe der Waffe). Rueckgabe: Uebersetzungsschluessel.</summary>
        public static string BagRefusal(object inst)
        {
            object def = inst == null ? null : Pov.DefOf(inst);
            return def != null && Pov.IsGranted(def) ? "gemrows.refuse.granted-bag" : null;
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
            if (BagRefusal(inst) != null) return Why(BagRefusal(inst), "Granted gems stay with their weapon: place it in a row");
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
            if (!Rows.IsBoardCell(cellId)) return "no row";
            object inst = Pov.ParseInstance(s.Slots[slot]);
            if (inst == null) return Why("gemrows.unknown", "This gem no longer exists in the game");
            if (!Pov.IsOpen(now, cellId)) return Why("gemrows.refuse.locked", "This cell is locked: unlock it in the bar above the rows (level and items of its biome)");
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
            if (prev != null && Lesson.Pinned(prev)) return Pov.Refuse(Lesson.PinnedWhy());   // 2.1.3: PoVs Lektions-Gem bleibt im Board
            if (prev != null && PovUi.CombatLocked(p)) return CombatWhy();
            cells[cellId] = inst;
            Pov.InputOf(next).Remove(cellId);
            HashSet<string> off = Pov.OffOf(next);   // 2.2.0 (PoV 7.5.1): ein neu gelegter Gem startet eingeschaltet, wie bei PoVs Insert
            if (off != null) off.Remove(cellId);
            string why = Pov.Validate(now, next);
            if (why != null) return why;
            s.Slots[slot] = prev == null ? "" : Pov.RawOf(prev);
            Save(p, s);
            Pov.Adopt(next);
            if (prev != null) Buttons.OnStashed(prev);   // 2.2.0: ein gebundener Gem liegt jetzt im Gem-Inventar: Hinweis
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
            // 2.1.3: der Skill-Gem von PoVs erster Gem-Lektion bleibt bis zu ihrem Ende im Board (GemStarter.Pinned, wie PoVs
            // eigenes Remove); im Gem-Inventar saehe PoV ihn sonst als verloren an und beendete die Lektion
            if (Lesson.Pinned(inst)) return Pov.Refuse(Lesson.PinnedWhy());
            object next = Pov.Copy(now);
            Pov.CellsOf(next).Remove(cellId);
            Pov.ClearSwitches(next, cellId);   // Input, On und (2.2.0, PoV 7.5.1) Off des Platzes
            s.Slots[slot] = Pov.RawOf(inst);
            Save(p, s);   // erst das Inventar, dann das Board: ein Absturz dazwischen verdoppelt hoechstens, verliert nichts
            Pov.Adopt(next);
            Buttons.OnStashed(inst);   // 2.2.0: ein gebundener Gem liegt jetzt im Gem-Inventar: Hinweis
            return null;
        }
    }
}
