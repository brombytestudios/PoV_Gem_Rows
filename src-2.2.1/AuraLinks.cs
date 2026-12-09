// PoV Gem Rows 2.1.0: Ziele je Support im Aura-Bereich - Wirkung, Ansicht und Bedienung als reine Rechnung (offline testbar).
// Wirkung: Rows.NeighboursOf/AdjacentOf fragen Linked(), solange GemBoard.Resolve laeuft (Board aus AuraCost.Current). PoV
// verknuepft dann nur die gewaehlten Paare; seine Tag-Regel (GemBoard.Supports), der Reserve-Aufschlag je Support-Verbindung
// (bis PoV 7.2.1 fest 5 Eitr, ab 7.3.0 +20 % der Aura-Reserve; beides rechnet PoVs GemBoard.ReserveOf aus Node.Supports) und Gem
// Extensions' Support-Aufschlaege (alle ueber Node.Supports) folgen von selbst. Resolve laeuft nur fuer das eigene Board
// (GemPlayer.ResolveNow und Validate), deshalb reicht die Zuordnung des lokalen Spielers.
// 2.1.2: Ein-Ziel-Supports (SingleTarget: Battle Hymn, Following Wind) - hoechstens eine Aura je Support, siehe Target().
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

        /// <summary>2.1.2 (Nutzer 06.12.2026: "der aura support der movement speed gibt soll nur einmal supporten koennen und
        /// nicht all"; Auswahl "Beide"): Supports (PoVs GemDef.Id), die im Aura-Bereich hoechstens EINE Aura unterstuetzen -
        /// Battle Hymn (Gem Extensions) und Following Wind (PoV). Fuer einen weiteren genuegt ein Eintrag hier.</summary>
        public static readonly string[] SingleTarget = { "senf-battle-hymn", "support-aura-movement" };

        public static bool IsSingle(object def)
        {
            if (def == null) return false;
            string id;
            try { id = Pov.DefId(def); }
            catch (Exception) { return false; }
            return id != null && Array.IndexOf(SingleTarget, id) >= 0;
        }

        /// <summary>Aura-Platz, den der Ein-Ziel-Support in supportCell unterstuetzt; null = keiner (kein Ein-Ziel-Support, leerer
        /// Platz, keine passende Aura, Ziel abgewaehlt oder nicht da). Ohne Eintrag: die erste eingeschaltete Aura der Reihe, die
        /// ihn annimmt, sonst die erste, die ihn annimmt. Mit Eintrag: die erste anwesende der gewaehlten Auren - so wirken auch
        /// Ziel-Mengen aus 2.1.0/2.1.1 als ein Ziel.</summary>
        public static string Target(object state, AuraTargets t, string supportCell)
        {
            if (state == null || supportCell == null) return null;
            object s = GemAt(state, supportCell);
            if (s == null || !IsSingle(Pov.DefOf(s))) return null;
            string iid = Pov.IidOf(s), first = null;
            bool entry = t != null && t.Has(iid);
            HashSet<string> on = null;
            if (!entry)
                try { on = Pov.OnOf(state); }
                catch (Exception) { on = null; }
            foreach (string id in Eligible(state, supportCell))
            {
                if (entry)
                {
                    if (t.Allows(iid, Pov.IidOf(GemAt(state, id)))) return id;
                    continue;
                }
                if (first == null) first = id;
                if (on != null && on.Contains(id)) return id;
            }
            return first;
        }

        /// <summary>Gespeicherte Ziel-Mengen aus 2.1.0/2.1.1: hat ein Ein-Ziel-Support im Bereich mehr als eine gewaehlte Aura,
        /// bleibt nur die, auf die er wirkt (liegt keine davon im Bereich: die erste der Liste). null = nichts zu kuerzen; t
        /// bleibt unveraendert. Was wirkt, aendert sich dadurch nicht (Target liefert vorher und nachher dasselbe).</summary>
        public static AuraTargets Trimmed(object state, AuraTargets t)
        {
            if (state == null || t == null || t.Count == 0) return null;
            AuraTargets next = null;
            for (int i = 0; i < Rows.AuraCount; i++)
            {
                string cell = Rows.AuraSupportId(i);
                object s = GemAt(state, cell);
                if (s == null || !IsSingle(Pov.DefOf(s))) continue;
                string iid = Pov.IidOf(s);
                List<string> chosen = t.Of(iid);
                if (chosen == null || chosen.Count <= 1) continue;
                string target = Target(state, t, cell);
                var ids = new List<string>();
                foreach (string id in Eligible(state, cell)) ids.Add(Pov.IidOf(GemAt(state, id)));
                if (next == null) next = t.Copy();
                next.SetOnly(iid, target != null ? Pov.IidOf(GemAt(state, target)) : chosen[0], ids);
            }
            return next;
        }

        /// <summary>Diagnosezeile zum Kuerzen: "Following Wind (rb1) 2 -> 1: Rune Veil; Battle Hymn (rb2) 3 -> 1: Rune Veil".</summary>
        public static string TrimLine(object state, AuraTargets before, AuraTargets after)
        {
            var parts = new List<string>();
            if (state == null || before == null || after == null) return "";
            for (int i = 0; i < Rows.AuraCount; i++)
            {
                string cell = Rows.AuraSupportId(i);
                object s = GemAt(state, cell);
                if (s == null) continue;
                List<string> was = before.Of(Pov.IidOf(s)), now = after.Of(Pov.IidOf(s));
                if (was == null || now == null || was.Count == now.Count) continue;
                string target = Target(state, after, cell);
                parts.Add(Pov.DefName(Pov.DefOf(s)) + " (" + cell + ") " + was.Count + " -> " + now.Count
                    + (target == null ? "" : ": " + Pov.DefName(Pov.DefOf(GemAt(state, target)))));
            }
            return string.Join("; ", parts.ToArray());
        }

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
            object s = GemAt(board, Rows.AuraSupportId(supportK)), a = GemAt(board, Rows.AuraId(auraK));
            if (s == null || a == null) return true;
            // 2.1.2: Ein-Ziel-Supports nur mit ihrem Ziel - auch ohne jeden Eintrag (dann die erste Aura der Reihe)
            if (IsSingle(Pov.DefOf(s))) return Rows.AuraId(auraK) == Target(board, t, Rows.AuraSupportId(supportK));
            if (t.Count == 0) return true;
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
            if (IsSingle(Pov.DefOf(s))) return Target(state, t, supportCell) == null ? 0 : 1;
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
                bool single = IsSingle(Pov.DefOf(s));
                string target = single ? Target(state, t, picking) : null;
                foreach (string id in Eligible(state, picking))
                    res[id] = (single ? id == target : t == null || t.Allows(Pov.IidOf(s), Pov.IidOf(GemAt(state, id)))) ? RowView.LookTarget : RowView.LookFree;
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

        /// <summary>2.1.2: Zeile rechts der Auren waehrend der Zielwahl, fuer jeden Support. Ein-Ziel-Supports nennen ihre eine
        /// Aura und sagen, dass sie nur eine unterstuetzen.</summary>
        public static string PickText(object state, AuraTargets t, string supportCell)
        {
            object s = state == null || supportCell == null ? null : GemAt(state, supportCell);
            if (s == null) return "";
            string name = Pov.DefName(Pov.DefOf(s));
            int eligible = Eligible(state, supportCell).Count;
            if (!IsSingle(Pov.DefOf(s))) return PickStatus(name, Chosen(state, t, supportCell), eligible, t == null || !t.Has(Pov.IidOf(s)));
            if (eligible <= 0) return PickStatus(name, 0, 0, false);
            string target = Target(state, t, supportCell);
            string what = target == null ? Pov.L("gemrows.aura.pick.single.none", "no aura chosen") : Pov.DefName(Pov.DefOf(GemAt(state, target)));
            return string.Format(Pov.L("gemrows.aura.pick.single", "{0}: {1} \u00b7 supports only one aura"), name, what);
        }

        /// <summary>2.1.2: Hinweis unter den Auren waehrend der Zielwahl.</summary>
        public static string PickNote(object state, string supportCell)
        {
            object s = state == null || supportCell == null ? null : GemAt(state, supportCell);
            if (s != null && IsSingle(Pov.DefOf(s))) return Pov.L("gemrows.aura.pick.how.single", "Click an aura to move it \u00b7 click support to end");
            return Pov.L("gemrows.aura.pick.how", "Click auras \u00b7 click support to end");
        }

        /// <summary>2.1.2: Tooltip-Text eines Gems im Aura-Bereich. Liegt in cell ein Ein-Ziel-Support, kommt der Satz "Supports
        /// only one aura." dazu - ausser der Text sagt es schon (Battle Hymn ab Gem Extensions 2.3.2).</summary>
        public static string TipHint(object state, string cell, string text)
        {
            if (state == null || cell == null || string.IsNullOrEmpty(text)) return text;
            bool sup; int k;
            if (!Rows.TryParseAura(cell, out sup, out k) || !sup) return text;
            object s = GemAt(state, cell);
            if (s == null || !IsSingle(Pov.DefOf(s))) return text;
            string hint = Pov.L("gemrows.aura.single", "Supports only one aura.");
            if (text.IndexOf("only one aura", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf(hint, StringComparison.OrdinalIgnoreCase) >= 0) return text;
            return text + "\n<color=#e6c98a>" + hint + "</color>";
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
            object sg = GemAt(state, supportCell);
            string aura = Pov.IidOf(GemAt(state, auraCell));
            // 2.1.2: ein Ein-Ziel-Support verlegt sein Ziel auf die angeklickte Aura; ein Klick auf das jetzige Ziel laesst ihn ruhen
            if (IsSingle(Pov.DefOf(sg))) next.SetOnly(Pov.IidOf(sg), Target(state, now, supportCell) == auraCell ? null : aura, ids);
            else next.Toggle(Pov.IidOf(sg), aura, ids);
            return next;
        }

        /// <summary>Diagnosezeile je Umschalten: "Aura-Ziele: Inner Circle (rb1) -> Rune Aura, Storm Aura (2 von 3)".</summary>
        public static string LogLine(object state, AuraTargets t, string supportCell)
        {
            object s = state == null ? null : GemAt(state, supportCell);
            if (s == null) return "Aura-Ziele: " + supportCell + " ist leer";
            List<string> el = Eligible(state, supportCell);
            var names = new List<string>();
            bool single = IsSingle(Pov.DefOf(s));
            string target = single ? Target(state, t, supportCell) : null;
            foreach (string id in el)
            {
                object a = GemAt(state, id);
                if (single ? id == target : t == null || t.Allows(Pov.IidOf(s), Pov.IidOf(a))) names.Add(Pov.DefName(Pov.DefOf(a)));
            }
            bool all = !single && (t == null || !t.Has(Pov.IidOf(s)));
            return "Aura-Ziele: " + Pov.DefName(Pov.DefOf(s)) + " (" + supportCell + ") -> " + (names.Count == 0 ? "keine" : string.Join(", ", names.ToArray()))
                + " (" + names.Count + " von " + el.Count + (all ? ", alle" : "") + (single ? ", ein Ziel" : "") + ")";
        }
    }
}
