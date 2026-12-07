// PoV Gem Rows 2.0.0: Freischalt-Kosten, Stufen und Aura-Aufschlag als Config. Im Mehrspieler gilt der Wert des Servers
// (Jotunn-Sync wie Gem Extensions 1.4.2; das Plugin muss dafuer auch auf dem Server liegen). Ohne Bind (Offline-Test) gelten
// die Standardwerte aus UnlockDefaults.
using System;
using System.Collections.Generic;
using BepInEx.Configuration;

namespace Senfdeckel.PoVGemRows
{
    public static class UnlockConfig
    {
        public const string Section = "2 - Unlocks", AuraSection = "3 - Auras", AuraPctKey = "Reserve per extra aura (%)";

        static readonly Dictionary<Step, ConfigEntry<int>> level = new Dictionary<Step, ConfigEntry<int>>();
        static readonly Dictionary<Step, ConfigEntry<string>> cost = new Dictionary<Step, ConfigEntry<string>>();
        static ConfigEntry<float> auraPct;

        public static bool Bound { get { return level.Count > 0; } }

        static string What(Step s)
        {
            switch (s)
            {
                case Step.Rows78: return "rows 7 and 8";
                case Step.Ring3: case Step.Ring4: case Step.Ring5: case Step.Ring6: return "ring cell " + ((int)s - (int)Step.Ring3 + 3);
                default: return "support column " + ((int)s - (int)Step.Col1 + 1) + " and aura column " + ((int)s - (int)Step.Col1 + 1);
            }
        }

        /// <summary>synced liefert die Beschreibung (im Spiel mit Jotunns Admin-only-Markierung).</summary>
        public static void Bind(ConfigFile cfg, Func<string, ConfigDescription> synced)
        {
            Unbind();
            foreach (Step s in Enum.GetValues(typeof(Step)))
            {
                string biome = UnlockDefaults.Biome(s);
                level[s] = cfg.Bind(Section, s + " level", UnlockDefaults.Level(s),
                    synced("Character level needed to unlock " + What(s) + " (" + biome + ")."));
                cost[s] = cfg.Bind(Section, s + " cost", UnlockDefaults.CostText(s),
                    synced("Items used up to unlock " + What(s) + " (" + biome + "): Prefab:Amount, comma separated."));
            }
            auraPct = cfg.Bind(AuraSection, AuraPctKey, 10f,
                synced("Eitr reserve of every aura in the aura area grows by this much per extra switched-on aura there (10 = 6 auras cost x1.5)."));
            AuraCost.Pct = auraPct.Value / 100f;
            auraPct.SettingChanged += delegate { AuraCost.Pct = auraPct.Value / 100f; };
        }

        public static void Unbind() { level.Clear(); cost.Clear(); auraPct = null; }

        public static Cost CostOf(Step s)
        {
            ConfigEntry<int> lv;
            ConfigEntry<string> tx;
            int l = level.TryGetValue(s, out lv) ? lv.Value : UnlockDefaults.Level(s);
            string t = cost.TryGetValue(s, out tx) ? tx.Value : UnlockDefaults.CostText(s);
            return Cost.Parse(s, l, t);
        }
    }
}
