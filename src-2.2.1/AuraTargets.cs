// PoV Gem Rows 2.1.0 (Auftrag 06.12.2026, Entwurf Docs\GemRows-AuraZiele-Entwurf.md): Ziele je Support im Aura-Bereich.
// Bis 2.0.6 galt jeder Support in rb0..rb5 fuer jede Aura in ra0..ra5. Wunsch des Nutzers: "wenn ich eine Aura z.B groesser
// machen moechte und die andere mit inner circle betreiben moechte, dann funktioniert das nicht weil inner circle die ja nur
// auf mich wirkt".
// Regel: Ohne Eintrag gilt ein Support fuer alle Auren des Bereichs (wie bisher; Bestands-Charaktere haben keinen Eintrag).
// Mit Eintrag gilt er genau fuer die genannten Auren. Schluessel ist PoVs Gem-Kennung (GemInstance.Iid, steht im Raw und
// bleibt ueber Speichern, Tasche und Gem-Inventar erhalten): die Zuordnung wandert beim Umziehen mit dem Gem. Es wird nichts
// eifrig geloescht - eine herausgenommene Aura bleibt vermerkt (kommt sie zurueck, wirkt der Support wieder bzw. weiter
// nicht), ein Support ohne anwesendes Ziel ruht und springt nie auf andere Auren. Dafuer merkt sich ein Eintrag neben den
// gewaehlten auch die abgewaehlten Auren: zurueck auf "alle" geht er erst, wenn nichts mehr abgewaehlt ist und alle
// anwesenden Auren gewaehlt sind. Hoechstens MaxEntries Eintraege (die aeltesten fallen weg; Supports im Bereich bleiben
// ueber Keep die juengsten) und MaxIds Kennungen je Liste.
// 2.1.2: Ein-Ziel-Supports (AuraLinks.SingleTarget) haben hoechstens eine gewaehlte Aura (SetOnly); ohne Eintrag gilt fuer sie
// die erste Aura der Reihe statt "alle". Das Textformat bleibt v1.
// Gespeichert je Charakter in Player.m_customData[Key] als "v1|<Support>=<Aura>,<Aura>!<abgewaehlt>,<abgewaehlt>|...".
using System;
using System.Collections.Generic;
using System.Text;

namespace Senfdeckel.PoVGemRows
{
    public sealed class AuraTargets
    {
        public const string Key = "senfdeckel.gemrows.auratargets";
        public const int MaxEntries = 24, MaxIds = 16;
        const string Version = "v1";

        // order: aeltester Eintrag zuerst (zuletzt geaendert = hinten); map = gewaehlte, off = abgewaehlte Auren je Support
        readonly List<string> order = new List<string>();
        readonly Dictionary<string, List<string>> map = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        readonly Dictionary<string, List<string>> off = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        public int Count { get { return order.Count; } }
        public bool Has(string support) { return support != null && map.ContainsKey(support); }

        /// <summary>Gewaehlte Auren des Supports; null = kein Eintrag (alle Auren).</summary>
        public List<string> Of(string support)
        {
            List<string> l;
            return support != null && map.TryGetValue(support, out l) ? new List<string>(l) : null;
        }

        /// <summary>Darf der Support auf die Aura wirken? Ohne Eintrag immer.</summary>
        public bool Allows(string support, string aura)
        {
            List<string> l;
            if (support == null || !map.TryGetValue(support, out l)) return true;
            return aura != null && l.Contains(aura);
        }

        static bool IdOk(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            foreach (char c in id)
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '-' || c == '_')) return false;
            return true;
        }

        static List<string> Clean(IEnumerable<string> ids)
        {
            var l = new List<string>();
            if (ids != null) foreach (string a in ids) if (IdOk(a) && !l.Contains(a)) l.Add(a);
            while (l.Count > MaxIds) l.RemoveAt(0);
            return l;
        }

        /// <summary>Legt den Eintrag an oder ersetzt ihn (nichts abgewaehlt); er ist danach der juengste. Auch eine leere Auswahl
        /// ist ein Eintrag.</summary>
        public void Set(string support, IEnumerable<string> auras) { Put(support, auras, null); }

        void Put(string support, IEnumerable<string> chosen, IEnumerable<string> excluded)
        {
            if (!IdOk(support)) return;
            order.Remove(support);
            order.Add(support);
            map[support] = Clean(chosen);
            off[support] = Clean(excluded);
            while (order.Count > MaxEntries) { map.Remove(order[0]); off.Remove(order[0]); order.RemoveAt(0); }
        }

        public void Remove(string support)
        {
            if (support == null) return;
            order.Remove(support);
            map.Remove(support);
            off.Remove(support);
        }

        /// <summary>Macht die Eintraege dieser Supports zu den juengsten (Supports, die im Bereich liegen: die Obergrenze
        /// verdraengt dann nur Eintraege von Gems, die nicht da sind). Legt nichts an.</summary>
        public void Keep(IEnumerable<string> supports)
        {
            if (supports == null) return;
            foreach (string s in supports)
                if (s != null && map.ContainsKey(s)) { order.Remove(s); order.Add(s); }
        }

        /// <summary>Klick auf eine Aura in der Zielwahl. eligible: Auren im Bereich, die der Support nach PoVs Regel annehmen kann.
        /// Ohne Eintrag sind alle gewaehlt. Nur die angeklickte Aura wechselt die Seite (gewaehlt/abgewaehlt); Auren, die gerade
        /// nicht im Bereich liegen, bleiben, wie sie waren. Ist danach nichts mehr abgewaehlt und jede anwesende Aura gewaehlt,
        /// wird der Eintrag geloescht (wieder "alle", auch fuer spaeter dazugelegte Auren).</summary>
        public void Toggle(string support, string aura, IList<string> eligible)
        {
            if (!IdOk(support) || aura == null || eligible == null || !eligible.Contains(aura)) return;
            List<string> chosen, excluded;
            if (map.ContainsKey(support)) { chosen = new List<string>(map[support]); excluded = new List<string>(off[support]); }
            else { chosen = new List<string>(eligible); excluded = new List<string>(); }
            excluded.Remove(aura);
            if (chosen.Remove(aura)) excluded.Add(aura);
            else chosen.Add(aura);
            bool all = excluded.Count == 0;
            if (all) foreach (string e in eligible) if (!chosen.Contains(e)) { all = false; break; }
            if (all) Remove(support);
            else Put(support, chosen, excluded);
        }

        /// <summary>2.1.2, Ein-Ziel-Supports (AuraLinks.SingleTarget): genau diese Aura ist gewaehlt (aura == null: keine). Alles,
        /// was bisher gewaehlt oder abgewaehlt war, und jede anwesende Aura (eligible) ist danach abgewaehlt. Der Eintrag bleibt
        /// immer bestehen und wird nie zu "alle": das Ziel haengt an der Aura und springt nicht, wenn sie fehlt.</summary>
        public void SetOnly(string support, string aura, IList<string> eligible)
        {
            if (!IdOk(support)) return;
            var excluded = new List<string>();
            List<string> l;
            if (off.TryGetValue(support, out l)) excluded.AddRange(l);
            if (map.TryGetValue(support, out l)) foreach (string a in l) if (!excluded.Contains(a)) excluded.Add(a);
            if (eligible != null) foreach (string a in eligible) if (a != null && !excluded.Contains(a)) excluded.Add(a);
            if (aura != null) excluded.Remove(aura);
            Put(support, aura == null ? new string[0] : new[] { aura }, excluded);
        }

        public AuraTargets Copy()
        {
            var c = new AuraTargets();
            foreach (string s in order) { c.order.Add(s); c.map[s] = new List<string>(map[s]); c.off[s] = new List<string>(off[s]); }
            return c;
        }

        public string Serialize()
        {
            if (order.Count == 0) return "";
            var sb = new StringBuilder(Version);
            foreach (string s in order)
            {
                sb.Append('|').Append(s).Append('=').Append(string.Join(",", map[s].ToArray()));
                if (off[s].Count > 0) sb.Append('!').Append(string.Join(",", off[s].ToArray()));
            }
            return sb.ToString();
        }

        /// <summary>Liest den gespeicherten Text; Unlesbares wird uebergangen (dann gilt "alle").</summary>
        public static AuraTargets Parse(string raw)
        {
            var t = new AuraTargets();
            if (string.IsNullOrEmpty(raw)) return t;
            string[] parts = raw.Split('|');
            if (parts[0] != Version) return t;
            for (int i = 1; i < parts.Length; i++)
            {
                int eq = parts[i].IndexOf('=');
                if (eq <= 0) continue;
                string support = parts[i].Substring(0, eq);
                bool ok = IdOk(support);
                string[] sides = parts[i].Substring(eq + 1).Split('!');
                var lists = new[] { new List<string>(), new List<string>() };
                if (sides.Length > 2) ok = false;
                for (int side = 0; ok && side < sides.Length; side++)
                    foreach (string a in sides[side].Split(','))
                    {
                        if (a.Length == 0) continue;
                        if (!IdOk(a)) { ok = false; break; }
                        lists[side].Add(a);
                    }
                if (ok) t.Put(support, lists[0], lists[1]);
            }
            return t;
        }
    }
}
