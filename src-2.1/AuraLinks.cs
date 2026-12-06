// PoV Gem Rows 2.1.0: Ziele je Support im Aura-Bereich - Wirkung, Ansicht und Bedienung als reine Rechnung (offline testbar).
// Wirkung: Rows.NeighboursOf/AdjacentOf fragen Linked(), solange GemBoard.Resolve laeuft (Board aus AuraCost.Current). PoV
// verknuepft dann nur die gewaehlten Paare; seine Tag-Regel (GemBoard.Supports), die 5 Eitr je Support-Verbindung und Gem
// Extensions' Support-Aufschlaege (alle ueber Node.Supports) folgen von selbst. Resolve laeuft nur fuer das eigene Board
// (GemPlayer.ResolveNow und Validate), deshalb reicht die Zuordnung des lokalen Spielers.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Senfdeckel.PoVGemRows
{
    public static class AuraLinks
    {
        static readonly AuraTargets Empty = new AuraTargets();

        /// <summary>Gilt statt der gespeicherten Zuordnung: Probe vor GemPlayer.Validate und die Offline-Tests.</summary>
        [ThreadStatic] public static AuraTargets Override;

        /// <summary>Probe fuer genau ein Board (die Kopie, die GemPlayer.Validate gegen den jetzigen Stand prueft): Validate
        /// rechnet beide Boards, das jetzige muss dabei die gespeicherte Zuordnung behalten.</summary>
        [ThreadStatic] public static object ProbeBoard;
        [ThreadStatic] public static AuraTargets ProbeTargets;
        /// <summary>Wie oft die Probe gefragt wurde (0 nach GemPlayer.Validate = PoV hat eine andere Kopie gerechnet).</summary>
        [ThreadStatic] public static int ProbeHits;

        static string cachedRaw;
        static AuraTargets cached = Empty;

        /// <summary>Zuordnung des lokalen Spielers (auf dem Server und ohne Spieler: leer = alle).</summary>
        public static AuraTargets Now()
        {
            if (Override != null) return Override;
            if (PoVGemRowsPlugin.Dedicated) return Empty;
            try { return FromPlayer(); }
            catch (Exception) { return Empty; }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static AuraTargets FromPlayer() { return Load(Player.m_localPlayer); }

        public static AuraTargets Load(Player p)
        {
            string raw;
            if (p == null || !p.m_customData.TryGetValue(AuraTargets.Key, out raw)) raw = "";
            return Cached(raw);
        }

        /// <summary>Gelesene Zuordnung zum gespeicherten Text; derselbe Text liefert dieselbe Zuordnung (nicht aendern, nur
        /// kopieren). Der Schluessel ist der Text selbst, verschiedene Charaktere koennen sich nicht mischen.</summary>
        public static AuraTargets Cached(string raw)
        {
            if (raw == null) raw = "";
            if (raw != cachedRaw) { cachedRaw = raw; cached = AuraTargets.Parse(raw); }
            return cached;
        }

        public static void Save(Player p, AuraTargets t)
        {
            if (p == null || t == null) return;
            string raw = t.Serialize();
            if (raw.Length == 0) p.m_customData.Remove(AuraTargets.Key);
            else p.m_customData[AuraTargets.Key] = raw;
            cachedRaw = null;
        }

        static object GemAt(object board, string cell)
        {
            IDictionary cells = Pov.CellsOf(board);
            return cells.Contains(cell) ? cells[cell] : null;
        }

        /// <summary>Sind Support-Platz rb{supportK} und Aura-Platz ra{auraK} auf diesem Board verknuepfbar? Leere Plaetze und ein
        /// fehlendes Board schraenken nichts ein.</summary>
        public static bool Linked(object board, int supportK, int auraK)
        {
            if (board == null) return true;
            bool probe = ProbeTargets != null && ReferenceEquals(board, ProbeBoard);
            if (probe) ProbeHits++;
            AuraTargets t = probe ? ProbeTargets : Now();
            if (t.Count == 0) return true;
            object s = GemAt(board, Rows.AuraSupportId(supportK)), a = GemAt(board, Rows.AuraId(auraK));
            if (s == null || a == null) return true;
            return t.Allows(Pov.IidOf(s), Pov.IidOf(a));
        }

        // ---- Ansicht ----

        /// <summary>Aura-Plaetze (offen, belegt), deren Aura den Support in supportCell nach PoVs Regel annehmen kann.</summary>
        public static List<string> Eligible(object state, string supportCell)
        {
            var res = new List<string>();
            bool sup; int k;
            if (state == null || !Rows.TryParseAura(supportCell, out sup, out k) || !sup) return res;
            object s = GemAt(state, supportCell);
            if (s == null) return res;
            for (int i = 0; i < Rows.AuraCount; i++)
            {
                string id = Rows.AuraId(i);
                object a = GemAt(state, id);
                if (a != null && Pov.IsOpen(state, id) && Pov.SupportsDef(Pov.DefOf(s), Pov.DefOf(a))) res.Add(id);
            }
            return res;
        }

        /// <summary>Wie viele der moeglichen Auren sind fuer den Support in supportCell gewaehlt?</summary>
        public static int Chosen(object state, AuraTargets t, string supportCell)
        {
            object s = state == null ? null : GemAt(state, supportCell);
            if (s == null) return 0;
            int n = 0;
            foreach (string id in Eligible(state, supportCell))
                if (t == null || t.Allows(Pov.IidOf(s), Pov.IidOf(GemAt(state, id)))) n++;
            return n;
        }

        static bool Contains(IList list, object item)
        {
            if (list == null || item == null) return false;
            foreach (object o in list) if (ReferenceEquals(o, item)) return true;
            return false;
        }

        static object NodeAt(IDictionary nodes, string cell) { return nodes != null && nodes.Contains(cell) ? nodes[cell] : null; }

        /// <summary>Punkte unter Aura k: [i] = der Support in Spalte i wirkt laut PoVs Scheme auf diese Aura.</summary>
        public static bool[] Pips(IDictionary nodes, int auraK)
        {
            var res = new bool[Rows.AuraCount];
            object a = NodeAt(nodes, Rows.AuraId(auraK));
            if (a == null) return res;
            IList sup = Pov.NodeSupports(a);
            for (int i = 0; i < Rows.AuraCount; i++) res[i] = Contains(sup, NodeAt(nodes, Rows.AuraSupportId(i)));
            return res;
        }

        /// <summary>Wirkt der Support in Spalte k auf mindestens eine Aura des Bereichs?</summary>
        public static bool Acts(IDictionary nodes, int supportK)
        {
            object s = NodeAt(nodes, Rows.AuraSupportId(supportK));
            if (s == null) return false;
            for (int i = 0; i < Rows.AuraCount; i++)
            {
                object a = NodeAt(nodes, Rows.AuraId(i));
                if (a != null && Contains(Pov.NodeSupports(a), s)) return true;
            }
            return false;
        }

        /// <summary>Aussehen im Aura-Bereich. Zielwahl (picking = Support-Platz): der Support wie ein Ausloeser, gewaehlte Auren
        /// als Ziel, waehlbare mit Rand. Sonst unter der Maus: ein Support zeigt seine Auren, eine Aura ihre Supports (nach PoVs
        /// Scheme, also was wirklich wirkt).</summary>
        public static Dictionary<string, int> Looks(object state, IDictionary nodes, string picking, string hover, AuraTargets t)
        {
            var res = new Dictionary<string, int>();
            bool sup; int k;
            if (state != null && picking != null && Rows.TryParseAura(picking, out sup, out k) && sup && GemAt(state, picking) != null)
            {
                object s = GemAt(state, picking);
                res[picking] = RowView.LookTrigger;
                foreach (string id in Eligible(state, picking))
                    res[id] = t == null || t.Allows(Pov.IidOf(s), Pov.IidOf(GemAt(state, id))) ? RowView.LookTarget : RowView.LookFree;
                return res;
            }
            if (nodes == null || !Rows.TryParseAura(hover, out sup, out k)) return res;
            if (sup)
            {
                object s = NodeAt(nodes, hover);
                for (int i = 0; s != null && i < Rows.AuraCount; i++)
                {
                    object a = NodeAt(nodes, Rows.AuraId(i));
                    if (a != null && Contains(Pov.NodeSupports(a), s)) res[Rows.AuraId(i)] = RowView.LookSupport;
                }
            }
            else
            {
                bool[] pips = Pips(nodes, k);
                for (int i = 0; i < Rows.AuraCount; i++) if (pips[i]) res[Rows.AuraSupportId(i)] = RowView.LookSupport;
            }
            return res;
        }

        /// <summary>Zeile rechts der Auren waehrend der Zielwahl.</summary>
        public static string PickStatus(string name, int chosen, int eligible, bool all)
        {
            if (eligible <= 0) return string.Format(Pov.L("gemrows.aura.pick.none-fit", "{0}: no aura takes it"), name);
            if (all) return string.Format(Pov.L("gemrows.aura.pick.all", "{0}: all auras"), name);
            if (chosen <= 0) return string.Format(Pov.L("gemrows.aura.pick.none", "{0}: no aura chosen"), name);
            return string.Format(Pov.L("gemrows.aura.pick.some", "{0}: {1} of {2} auras"), name, chosen, eligible);
        }

        // ---- Bedienung ----

        public const int ClickPass = 0, ClickStart = 1, ClickEnd = 2, ClickToggle = 3, ClickRefuse = 4, ClickEndPass = 5;

        /// <summary>Was ein Klick fuer die Zielwahl bedeutet. picking: Support-Platz in der Zielwahl oder null; busy: Gem in der
        /// Hand, Item am Zeiger, Freischalt- oder Bind-Auswahl. Pass = PoV bzw. der uebrige Klick-Weg; EndPass = Zielwahl beenden
        /// und den Klick normal behandeln.</summary>
        public static int ClickKind(object state, string picking, string cell, bool left, bool busy)
        {
            bool on = picking != null;
            if (state == null || cell == null) return on ? ClickEndPass : ClickPass;
            if (busy) return on ? ClickEndPass : ClickPass;
            if (!left) return on ? ClickEnd : ClickPass;
            bool sup; int k;
            // liegt der Support der Zielwahl nicht mehr an seinem Platz, zaehlt der Klick wie ohne Zielwahl (und beendet sie)
            bool live = on && Rows.TryParseAura(picking, out sup, out k) && sup && GemAt(state, picking) != null;
            if (!Rows.TryParseAura(cell, out sup, out k) || !Pov.IsOpen(state, cell) || GemAt(state, cell) == null) return on ? ClickEndPass : ClickPass;
            if (sup) return live && cell == picking ? ClickEnd : ClickStart;
            if (!live) return on ? ClickEndPass : ClickPass;
            return Eligible(state, picking).Contains(cell) ? ClickToggle : ClickRefuse;
        }

        /// <summary>Zuordnung nach einem Klick auf die Aura in auraCell fuer den Support in supportCell (now bleibt unveraendert);
        /// null = kein Support, keine Aura oder die Aura nimmt ihn nicht an.</summary>
        public static AuraTargets Toggled(object state, AuraTargets now, string supportCell, string auraCell)
        {
            if (state == null) return null;
            List<string> el = Eligible(state, supportCell);
            if (!el.Contains(auraCell)) return null;
            var ids = new List<string>();
            foreach (string id in el) ids.Add(Pov.IidOf(GemAt(state, id)));
            AuraTargets next = (now ?? Empty).Copy();
            // Supports, die im Bereich liegen, bleiben die juengsten Eintraege (die Obergrenze verdraengt sie nie)
            var here = new List<string>();
            for (int i = 0; i < Rows.AuraCount; i++)
            {
                object s = GemAt(state, Rows.AuraSupportId(i));
                if (s != null) here.Add(Pov.IidOf(s));
            }
            next.Keep(here);
            next.Toggle(Pov.IidOf(GemAt(state, supportCell)), Pov.IidOf(GemAt(state, auraCell)), ids);
            return next;
        }

        /// <summary>Diagnosezeile je Umschalten: "Aura-Ziele: Inner Circle (rb1) -> Rune Aura, Storm Aura (2 von 3)".</summary>
        public static string LogLine(object state, AuraTargets t, string supportCell)
        {
            object s = state == null ? null : GemAt(state, supportCell);
            if (s == null) return "Aura-Ziele: " + supportCell + " ist leer";
            List<string> el = Eligible(state, supportCell);
            var names = new List<string>();
            foreach (string id in el)
            {
                object a = GemAt(state, id);
                if (t == null || t.Allows(Pov.IidOf(s), Pov.IidOf(a))) names.Add(Pov.DefName(Pov.DefOf(a)));
            }
            bool all = t == null || !t.Has(Pov.IidOf(s));
            return "Aura-Ziele: " + Pov.DefName(Pov.DefOf(s)) + " (" + supportCell + ") -> " + (names.Count == 0 ? "keine" : string.Join(", ", names.ToArray()))
                + " (" + names.Count + " von " + el.Count + (all ? ", alle" : "") + ")";
        }
    }
}
