// PoV Gem Rows 2.0.0: Freischaltung je Biom (Entwurf A, Entscheidungen des Nutzers 05.12.2026, Docs\GemRows-Freischaltung-Entwurf.md).
// Ein Schritt Col k oeffnet Support-Spalte k in allen Reihen und Aura-Spalte k (Aura- und Support-Platz), Rows78 die
// Reihen 7 und 8, Ring3..Ring6 die Ring-Zellen 3-6 (liest PoV Ring Cells aus demselben Schluessel). Kosten: Stufe des
// Charakters und Items (werden verbraucht). Gespeichert je Charakter in Player.m_customData[UnlockState.Key]; die offenen
// Zellen spiegelt Mirror in PoVs BoardState.Unlocked, damit PoV (Resolve, IsOpen, Fenster) sie wie eigene behandelt.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Senfdeckel.PoVGemRows
{
    public enum Step { Col1, Col2, Col3, Col4, Col5, Col6, Rows78, Ring3, Ring4, Ring5, Ring6 }

    public class UnlockState
    {
        public const string Key = "senfdeckel.gemrows.unlock", Version = "v1";
        public readonly HashSet<Step> Done = new HashSet<Step>();

        static readonly Dictionary<string, Step> byName = new Dictionary<string, Step>(StringComparer.Ordinal);
        static UnlockState() { foreach (Step s in Enum.GetValues(typeof(Step))) byName[s.ToString()] = s; }

        public bool Has(Step s) { return Done.Contains(s); }

        /// <summary>Offene Ring-Zellen: 2 + die Ring-Schritte ab Ring3 ohne Luecke.</summary>
        public int RingCount
        {
            get
            {
                int n = 2;
                for (Step s = Step.Ring3; s <= Step.Ring6 && Has(s); s++) n++;
                return n;
            }
        }

        public static UnlockState Parse(string raw)
        {
            var u = new UnlockState();
            if (string.IsNullOrEmpty(raw)) return u;
            string[] parts = raw.Split('|');
            if (parts.Length < 2 || parts[0] != Version) return u;
            foreach (string name in parts[1].Split(','))
            {
                Step s;
                if (byName.TryGetValue(name.Trim(), out s)) u.Done.Add(s);
            }
            return u;
        }

        public string Serialize()
        {
            var names = new List<string>();
            foreach (Step s in Enum.GetValues(typeof(Step))) if (Has(s)) names.Add(s.ToString());
            return Version + "|" + string.Join(",", names.ToArray());
        }
    }

    public static class Unlocks
    {
        public const string Done = "gemrows.unlock.done", RingOrder = "gemrows.unlock.ring-order";

        /// <summary>Schritt der Support-/Aura-Spalte k (1-6).</summary>
        public static Step ColumnStep(int k) { return (Step)((int)Step.Col1 + k - 1); }

        /// <summary>Ist die Zelle von Gem Rows offen? Andere Zellen (home:, Gem-Inventar) sind hier nie offen.</summary>
        public static bool CellOpen(UnlockState u, string id)
        {
            int r, s, k;
            bool support;
            if (Rows.TryParse(id, out r, out s))
            {
                if (r >= Rows.OpenRows && !u.Has(Step.Rows78)) return false;
                return s == 0 || u.Has(ColumnStep(s));
            }
            if (Rows.TryParseAura(id, out support, out k)) return u.Has(ColumnStep(k + 1));
            return false;
        }

        static bool StartOpen(string id) { int r, s; return Rows.TryParse(id, out r, out s) && s == 0 && r < Rows.OpenRows; }

        /// <summary>Alle offenen Zellen von Gem Rows ausser den ab Start offenen (Haupt-Sockel der Reihen 1-6).</summary>
        public static HashSet<string> OpenCells(UnlockState u)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            for (int r = 0; r < Rows.RowCount; r++)
                for (int s = 0; s < Rows.SlotCount; s++)
                {
                    string id = Rows.Id(r, s);
                    if (!StartOpen(id) && CellOpen(u, id)) set.Add(id);
                }
            for (int k = 0; k < Rows.AuraCount; k++)
            {
                if (CellOpen(u, Rows.AuraId(k))) set.Add(Rows.AuraId(k));
                if (CellOpen(u, Rows.AuraSupportId(k))) set.Add(Rows.AuraSupportId(k));
            }
            return set;
        }

        /// <summary>Schritt, der eine gesperrte Zelle als Naechstes oeffnet (Reihe 7/8 zuerst die Reihen); null = offen oder fremd.</summary>
        public static Step? StepForCell(UnlockState u, string id)
        {
            if (CellOpen(u, id)) return null;
            int r, s, k;
            bool support;
            if (Rows.TryParse(id, out r, out s))
            {
                if (r >= Rows.OpenRows && !u.Has(Step.Rows78)) return Step.Rows78;
                return s == 0 ? (Step?)null : ColumnStep(s);
            }
            if (Rows.TryParseAura(id, out support, out k)) return ColumnStep(k + 1);
            return null;
        }

        /// <summary>Spiegelt den Stand in PoVs BoardState.Unlocked: unsere Zellen genau nach dem Stand (ab Start offene traegt
        /// PoV selbst ein), alles andere (home:, fremde IDs) bleibt.</summary>
        public static void Mirror(object board, UnlockState u) { Mirror(board, u, null); }

        /// <summary>2.1.3: wie Mirror(board, u), dazu die Zellen, die eine Ausnahme oeffnet (Lesson.OpenCells: die zwei Plaetze
        /// der ersten Gem-Lektion vor dem ersten Spalten-Schritt). Fremde IDs in extra zaehlen nicht.</summary>
        public static void Mirror(object board, UnlockState u, IEnumerable<string> extra)
        {
            if (board == null || u == null) return;
            HashSet<string> un = Pov.UnlockedOf(board);
            un.RemoveWhere(id => Rows.IsBoardCell(id) && !StartOpen(id));
            un.UnionWith(OpenCells(u));
            if (extra != null) foreach (string id in extra) if (Rows.IsBoardCell(id)) un.Add(id);
        }

        /// <summary>Stand des lokalen Spielers (leer ohne Spieler).</summary>
        public static UnlockState Of(Player p)
        {
            string raw;
            return UnlockState.Parse(p != null && p.m_customData.TryGetValue(UnlockState.Key, out raw) ? raw : null);
        }

        /// <summary>null = kaufbar (ohne Kosten); sonst Uebersetzungsschluessel des Grundes.</summary>
        public static string CanBuy(UnlockState u, Step s)
        {
            if (u.Has(s)) return Done;
            if (s > Step.Ring3 && s <= Step.Ring6 && !u.Has(s - 1)) return RingOrder;
            return null;
        }
    }

    public class Cost
    {
        public const string LevelKey = "level";
        public Step Step;
        public int Level;
        public readonly List<KeyValuePair<string, int>> Items = new List<KeyValuePair<string, int>>();

        /// <summary>"Prefab:Anzahl,Prefab:Anzahl"; ohne Anzahl gilt 1, Unbrauchbares wird uebergangen.</summary>
        public static Cost Parse(Step s, int level, string text)
        {
            var c = new Cost { Step = s, Level = level };
            if (string.IsNullOrEmpty(text)) return c;
            foreach (string part in text.Split(','))
            {
                string[] kv = part.Split(':');
                string prefab = kv[0].Trim();
                if (prefab.Length == 0 || kv.Length > 2) continue;
                int n = 1;
                if (kv.Length == 2 && !int.TryParse(kv[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) continue;
                if (n <= 0) continue;
                c.Items.Add(new KeyValuePair<string, int>(prefab, n));
            }
            return c;
        }

        /// <summary>Was fehlt: LevelKey fuer die Stufe, sonst die Prefab-Namen. Leer = bezahlbar.</summary>
        public static List<string> Missing(Cost c, Func<string, int> have, int level)
        {
            var miss = new List<string>();
            if (level < c.Level) miss.Add(LevelKey);
            foreach (KeyValuePair<string, int> it in c.Items) if (have(it.Key) < it.Value) miss.Add(it.Key);
            return miss;
        }
    }

    /// <summary>Standardwerte (Entscheidungen des Nutzers 05.12.2026): Stufe = Levelbound-Stufe des Bioms; Kosten Trophaee +
    /// Brand + Material. Die Config (vom Server synchronisiert) kann alles ueberschreiben.</summary>
    public static class UnlockDefaults
    {
        public static int Level(Step s)
        {
            switch (s)
            {
                case Step.Col1: return 1;
                case Step.Col2: return 19;
                case Step.Col3: case Step.Ring3: return 43;
                case Step.Col4: case Step.Ring4: return 97;
                case Step.Col5: case Step.Ring5: return 130;
                case Step.Col6: case Step.Ring6: return 160;
                case Step.Rows78: return 190;
                default: return 1;
            }
        }

        public static string CostText(Step s)
        {
            switch (s)
            {
                case Step.Col1: return "TrophyEikthyr:1,PT_BrandEikthyr:1,Flint:10,DeerHide:5";
                case Step.Col2: return "TrophyTheElder:1,PT_BrandElder:1,Bronze:10,SurtlingCore:5";
                case Step.Col3: return "TrophyBonemass:1,PT_BrandBonemass:1,Iron:10,Guck:10";
                case Step.Col4: return "TrophyGoblinKing:1,PT_BrandYagluth:1,BlackMetal:10,LinenThread:10";
                case Step.Col5: return "TrophySeekerQueen:1,PT_BrandQueen:1,Eitr:10,BlackCore:5";
                case Step.Col6: return "TrophyFader:1,PT_BrandFader:1,FlametalNew:10,Blackwood:10";
                case Step.Rows78: return "PT_EssenceOfKall:1,PT_BrandKall:1,Frostwood:10,MooseHide:5";   // Kall hat keine Trophaee (weder Valheim noch PoV/Beyond): Boss-Essenz
                case Step.Ring3: return "TrophyBonemass:1,PT_BrandBonemass:1,Iron:10,Ooze:5";
                case Step.Ring4: return "TrophyGoblinKing:1,PT_BrandYagluth:1,BlackMetal:10,Barley:5";
                case Step.Ring5: return "TrophySeekerQueen:1,PT_BrandQueen:1,Eitr:10,Sap:5";
                case Step.Ring6: return "TrophyFader:1,PT_BrandFader:1,FlametalNew:10,CharcoalResin:5";
                default: return "";
            }
        }

        /// <summary>Biom und Boss je Schritt (Anzeige).</summary>
        public static string Biome(Step s)
        {
            switch (s)
            {
                case Step.Col1: return "Meadows";
                case Step.Col2: return "Black Forest";
                case Step.Col3: case Step.Ring3: return "Swamp";
                case Step.Col4: case Step.Ring4: return "Plains";
                case Step.Col5: case Step.Ring5: return "Mistlands";
                case Step.Col6: case Step.Ring6: return "Ashlands";
                default: return "Deep North";
            }
        }

        public static string Brand(Step s)
        {
            switch (s)
            {
                case Step.Col1: return "PT_BrandEikthyr";
                case Step.Col2: return "PT_BrandElder";
                case Step.Col3: case Step.Ring3: return "PT_BrandBonemass";
                case Step.Col4: case Step.Ring4: return "PT_BrandYagluth";
                case Step.Col5: case Step.Ring5: return "PT_BrandQueen";
                case Step.Col6: case Step.Ring6: return "PT_BrandFader";
                default: return "PT_BrandKall";
            }
        }
    }
}
