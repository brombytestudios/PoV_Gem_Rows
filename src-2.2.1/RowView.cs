// PoV Gem Rows: was das Fenster je Reihe zeigt (1.0.3, Wuensche aus dem Spieltest 04.12.), als Rechnung ueber PoVs Scheme
// und BoardState (offline testbar):
// - Glows: welche Sockel leuchten (statt PoVs Verbindungsstrich): Supports, die den Haupt-Gem wirklich unterstuetzen,
//   und der Trigger bzw. Curse Cast, der ihn ausloest. Nur innerhalb der Reihe.
// - Reserve: reserviertes Eitr der Reihe (Summe ueber alle Reihen = PoVs "Reserved eitr").
// - Kind: PoVs eigene Bezeichnung der Art (GemCatalog.RoleLabel).
// - Targets: fuer einen Support aus dem Gem-Inventar die Haupt-Gems, die er unterstuetzen koennte (GemBoard.Supports), und
//   die freien, offenen Plaetze in diesen Reihen.
using System.Collections;
using System.Collections.Generic;

namespace Senfdeckel.PoVGemRows
{
    public static class RowView
    {
        public const int GlowSupport = 1, GlowTrigger = 2, TargetMain = 1, TargetFree = 2;

        static bool Contains(IList list, object item)
        {
            if (list == null || item == null) return false;
            foreach (object o in list) if (ReferenceEquals(o, item)) return true;
            return false;
        }

        static int RowOfNode(object node, out string id)
        {
            id = node == null ? null : Pov.CellId(Pov.NodeCell(node));
            int r, s;
            return id != null && Rows.TryParse(id, out r, out s) ? r : -1;
        }

        public static Dictionary<string, int> Glows(IDictionary nodes, int row)
        {
            var res = new Dictionary<string, int>();
            string main = Rows.Id(row, 0);
            object m = nodes != null && nodes.Contains(main) ? nodes[main] : null;
            if (m == null) return res;
            foreach (DictionaryEntry e in nodes)
            {
                string id;
                if (e.Value == null || ReferenceEquals(e.Value, m) || RowOfNode(e.Value, out id) != row) continue;
                object n = e.Value;
                // Ausloeser: Trigger (Input des Haupt-Gems bzw. Effects des Triggers) oder Curse Cast (Curses des Werfers)
                if (ReferenceEquals(Pov.NodeInput(m), n) || Contains(Pov.NodeEffects(n), m) || Contains(Pov.NodeCurses(n), m))
                    res[id] = GlowTrigger;
                // Unterstuetzung: Supports des Haupt-Gems (bzw. Supporting des Supports) und Flueche im Kreis der Bosheit
                else if (Contains(Pov.NodeSupports(m), n) || Contains(Pov.NodeSupporting(n), m) || Contains(Pov.NodeCurses(m), n))
                    res[id] = GlowSupport;
            }
            return res;
        }

        /// <summary>Wie PoVs Summe in GemBoard.Resolve: Node.Reserve steht auch bei ausgeschalteten Gems (Zustand 2) und bei zu
        /// wenig Eitr (3) am Knoten, zaehlt dort aber nicht; ueber der Kapazitaet (5) setzt PoV "Reserved" ganz auf 0.</summary>
        public const int LookSupport = 1, LookTrigger = 2, LookTarget = 3, LookFree = 4;

        /// <summary>Zelle, deren Gem Ziele zeigt: gezogen, sonst angehoben, sonst die Maus ueber einem Platz im Gem-Inventar.</summary>
        public static string Candidate(string dragging, string lifted, string hover)
        {
            if (!string.IsNullOrEmpty(dragging)) return dragging;
            if (!string.IsNullOrEmpty(lifted)) return lifted;
            return RowPanel.IsStash(hover) ? hover : null;
        }

        /// <summary>Aussehen je Zelle: Leuchten aller Reihen (Supports, Ausloeser), darueber die Ziele des Gems in der Hand.</summary>
        public static Dictionary<string, int> Looks(IDictionary nodes, object state, object heldDef)
        {
            var res = new Dictionary<string, int>();
            for (int r = 0; r < Rows.RowCount; r++)
                foreach (KeyValuePair<string, int> g in Glows(nodes, r)) res[g.Key] = g.Value == GlowTrigger ? LookTrigger : LookSupport;
            if (heldDef != null)
                foreach (KeyValuePair<string, int> t in Targets(heldDef, state)) res[t.Key] = t.Value == TargetMain ? LookTarget : LookFree;
            return res;
        }

        public static float Reserve(IDictionary nodes, int row)
        {
            float sum = 0f;
            if (nodes == null) return sum;
            foreach (DictionaryEntry e in nodes)
            {
                if (e.Value == null) continue;
                int st = Pov.NodeState(e.Value);
                if (st == 5) return 0f;
                string id;
                if (st == 2 || st == 3 || RowOfNode(e.Value, out id) != row) continue;
                sum += Pov.NodeReserve(e.Value);
            }
            return sum;
        }

        /// <summary>2.2.1: reserviertes Eitr des Aura-Bereichs wie PoVs Scheme.Reserved - nur Aura-Plaetze, die wirken (nicht
        /// ausgeschaltet = Zustand 2, nicht mangels Eitr ausgesetzt = 3), ueber der Kapazitaet (5) 0 wie bei Reserve. Bis 2.2.0
        /// zaehlte "Active · N eitr" Node.Reserve aller sechs Plaetze (Spieltest 09.12.: 386 statt PoVs 271).</summary>
        public static float AuraReserve(IDictionary nodes)
        {
            float sum = 0f;
            if (nodes == null) return sum;
            foreach (DictionaryEntry e in nodes)
            {
                if (e.Value != null && Pov.NodeState(e.Value) == 5) return 0f;
            }
            for (int k = 0; k < Rows.AuraCount; k++)
            {
                string id = Rows.AuraId(k);
                object n = nodes.Contains(id) ? nodes[id] : null;
                if (n == null) continue;
                int st = Pov.NodeState(n);
                if (st == 2 || st == 3) continue;
                sum += Pov.NodeReserve(n);
            }
            return sum;
        }

        public static string Kind(object def) { return Pov.RoleLabel(def); }

        /// <summary>Trifft der Gem selbst? (sonst bleibt die DPS-Spalte ohne Treffer leer statt "–")</summary>
        public static bool DealsDamage(object def)
        {
            if (def == null || Pov.IsCurse(def)) return false;
            if (Pov.IsSpell(def)) return true;
            int role = Pov.RoleOf(def);
            return role == Pov.RoleEffect || role == Pov.RoleTechnique;
        }

        public static Dictionary<string, int> Targets(object supportDef, object state)
        {
            var res = new Dictionary<string, int>();
            if (supportDef == null || state == null || Pov.RoleOf(supportDef) != Pov.RoleSupport) return res;
            IDictionary cells = Pov.CellsOf(state);
            for (int r = 0; r < Rows.RowCount; r++)
            {
                string main = Rows.Id(r, 0);
                object inst = cells.Contains(main) ? cells[main] : null;
                if (inst == null || !Pov.IsOpen(state, main) || !Pov.SupportsDef(supportDef, Pov.DefOf(inst))) continue;
                res[main] = TargetMain;
                for (int s = 1; s < Rows.SlotCount; s++)
                {
                    string id = Rows.Id(r, s);
                    if (Pov.IsOpen(state, id) && (!cells.Contains(id) || cells[id] == null)) res[id] = TargetFree;
                }
            }
            // 2.0.0: Aura-Bereich - Supports dort wirken auf jede Aura des Bereichs
            bool auras = false;
            for (int k = 0; k < Rows.AuraCount; k++)
            {
                string a = Rows.AuraId(k);
                object inst = cells.Contains(a) ? cells[a] : null;
                if (inst == null || !Pov.IsOpen(state, a) || !Pov.SupportsDef(supportDef, Pov.DefOf(inst))) continue;
                res[a] = TargetMain;
                auras = true;
            }
            if (auras)
                for (int k = 0; k < Rows.AuraCount; k++)
                {
                    string id = Rows.AuraSupportId(k);
                    if (Pov.IsOpen(state, id) && (!cells.Contains(id) || cells[id] == null)) res[id] = TargetFree;
                }
            return res;
        }
    }
}
