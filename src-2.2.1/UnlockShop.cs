// PoV Gem Rows 2.0.0: Freischalten mit Stufe und Items (Aufgabe 7 des 2.0-Plans). Klick auf ein Symbol der Freischalt-Leiste
// oder eine gesperrte Zelle oeffnet (2.0.4, Entwurf A) das Kosten-Fenster mit Bestand je Posten; sein Unlock-Knopf geht erst,
// wenn Stufe und Items da sind, verbraucht die Items und schaltet frei (bis 2.0.3: zweiter Klick binnen 5 s). Die Tooltips der
// Leiste zeigen Bestand und Bedarf.
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Senfdeckel.PoVGemRows
{
    /// <summary>Eine Zeile der Kosten: Stufe (Key = Cost.LevelKey) oder ein Item, mit Bestand und Bedarf.</summary>
    public class UnlockLine
    {
        public string Key, Name;
        public int Have, Need;
        public bool Ok { get { return Have >= Need; } }
    }

    /// <summary>Zweiter Klick auf denselben Schritt binnen Window Sekunden bestaetigt; ein anderer Schritt oder spaeter
    /// beginnt neu.</summary>
    public class UnlockConfirm
    {
        public const float Window = 5f, MinGap = 0.4f;
        Step? armed;
        float at;

        public bool Click(Step s, float now)
        {
            if (armed.HasValue && armed.Value == s)
            {
                float d = now - at;
                if (d >= 0f && d < MinGap) return false;   // Doppelklick zaehlt als ein Klick (Pruefbefund 3)
                if (d <= Window) { armed = null; return true; }
            }
            armed = s;
            at = now;
            return false;
        }

        public void Reset() { armed = null; }
    }

    public static class UnlockShop
    {
        public const string MissingKey = "gemrows.unlock.missing";

        /// <summary>null = kaufbar; sonst Unlocks.Done, Unlocks.RingOrder oder MissingKey (missing: Stufe "level" und Prefabs).</summary>
        public static string Block(UnlockState u, Cost c, Func<string, int> have, int level, out List<string> missing)
        {
            missing = new List<string>();
            string why = Unlocks.CanBuy(u, c.Step);
            if (why != null) return why;
            missing = Cost.Missing(c, have, level);
            return missing.Count > 0 ? MissingKey : null;
        }

        public static List<UnlockLine> Lines(Cost c, Func<string, int> have, int level, Func<string, string> name)
        {
            var lines = new List<UnlockLine>();
            lines.Add(new UnlockLine { Key = Cost.LevelKey, Name = Pov.L("gemrows.unlock.level", "Character level"), Have = level, Need = c.Level });
            foreach (KeyValuePair<string, int> it in c.Items)
                lines.Add(new UnlockLine { Key = it.Key, Name = name(it.Key), Have = have(it.Key), Need = it.Value });
            return lines;
        }

        public static string TipText(List<UnlockLine> lines)
        {
            var sb = new StringBuilder();
            foreach (UnlockLine l in lines)
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(l.Name).Append(": <color=").Append(l.Ok ? "#8fd18f" : "#ff7a6b").Append('>')
                  .Append(l.Have).Append(" / ").Append(l.Need).Append("</color>");
            }
            return sb.ToString();
        }

        public static string Title(Step s)
        {
            string what;
            if (s == Step.Rows78) what = Pov.L("gemrows.unlock.rows78", "Rows 7 and 8");
            else if (s >= Step.Ring3) what = string.Format(Pov.L("gemrows.unlock.ring", "Ring cell {0}"), (int)s - (int)Step.Ring3 + 3);
            else what = string.Format(Pov.L("gemrows.unlock.column", "Support column {0}"), (int)s - (int)Step.Col1 + 1);
            return what + " · " + UnlockDefaults.Biome(s);
        }

        /// <summary>Was der Schritt oeffnet (Tooltip).</summary>
        public static string Opens(Step s)
        {
            if (s == Step.Rows78) return Pov.L("gemrows.unlock.rows78-what", "Opens rows 7 and 8.");
            if (s >= Step.Ring3) return string.Format(Pov.L("gemrows.unlock.ring-what", "Opens ring cell {0} (needs the ring cells before it)."), (int)s - (int)Step.Ring3 + 3);
            int k = (int)s - (int)Step.Col1 + 1;
            return string.Format(Pov.L("gemrows.unlock.column-what", "Opens socket {0} in every row and aura column {0}."), k);
        }

        /// <summary>Ueberschrift des Aura-Bereichs: belegte / offene Aura-Plaetze, Aufschlag der eingeschalteten Auren.</summary>
        public static string AuraCaption(int placed, int open, int on, float pct)
        {
            string s = placed + " / " + open + " " + Pov.L("gemrows.aura.open", "open");
            // 2.2.1 (Spieltest 09.12.): wie viele davon eingeschaltet sind; der Aufschlag haengt an dieser Zahl
            if (placed > 0) s += " · " + string.Format(Pov.L("gemrows.aura.on", "{0} on"), on);
            float f = AuraCost.Factor(on, pct);
            if (f > 1.0001f) s += " · " + string.Format(Pov.L("gemrows.aura.reserve", "reserve +{0} %"), (int)Math.Round((f - 1f) * 100f));
            return s;
        }

        /// <summary>2.0.1: Bestand eines Kosten-Items. Mit PoVs Talent "From Nearby Chests" Tasche plus Kisten in Reichweite
        /// (everywhere), sonst nur die Tasche; ohne Talent wird in Kisten gar nicht gesucht.</summary>
        public static int SourceCount(bool chestsOn, int bag, Func<int> everywhere) { return chestsOn ? everywhere() : bag; }

        /// <summary>2.0.3 (Spieltest 2.0.2, Col4 trotz Fehlbetrag frei): Nach dem Bezahlen. Alles genommen: true (freischalten).
        /// Sonst giveBack(i, n) fuer jedes Item, von dem etwas weg ist (hoechstens seine Kosten), und false.</summary>
        // ---- 2.0.4: Entwurf A angeglichen ----
        /// <summary>Marke unter einem Symbol der Leiste: Haken (offen), Schloss gold (bezahlbar), Schloss.</summary>
        public const int MarkCheck = 0, MarkLockReady = 1, MarkLock = 2;
        public static int MarkOf(bool open, bool payable) { return open ? MarkCheck : payable ? MarkLockReady : MarkLock; }

        /// <summary>Ueberschrift wie im Entwurf: Titel in gesperrten Grossbuchstaben, dahinter rest in Blau.</summary>
        public static string CaptionText(string title, string rest)
        {
            string s = "<cspace=0.2em>" + (title ?? "").ToUpperInvariant() + "</cspace>";
            return string.IsNullOrEmpty(rest) ? s : s + "  <color=#7fb6ff>" + rest + "</color>";
        }

        /// <summary>Text des Unlock-Knopfs im Kosten-Fenster; ready = alles da (Stufe und Items).</summary>
        public static string ButtonText(List<UnlockLine> lines, out bool ready)
        {
            var miss = new List<string>();
            foreach (UnlockLine l in lines)
            {
                if (l.Ok) continue;
                if (l.Key == Cost.LevelKey) miss.Add(string.Format(Pov.L("gemrows.unlock.miss-level", "level {0}"), l.Need));
                else miss.Add((l.Need - l.Have) + " " + l.Name);
            }
            ready = miss.Count == 0;
            string unlock = Pov.L("gemrows.unlock.button", "Unlock");
            return ready ? unlock : unlock + " · " + Pov.L("gemrows.unlock.button-missing", "missing") + " " + string.Join(", ", miss.ToArray());
        }

        /// <summary>Hinweis im Kosten-Fenster: was der Schritt oeffnet, Stufe, Verbrauch.</summary>
        public static string CostNote(Step s, int level)
        {
            return Opens(s) + " " + string.Format(Pov.L("gemrows.unlock.note", "Needs level {0}. Trophy, brand and materials are used up."), level);
        }

        public static bool Settle(int[] need, int[] took, Action<int, int> giveBack)
        {
            bool full = true;
            for (int i = 0; i < need.Length; i++) if (took[i] < need[i]) full = false;
            if (full) return true;
            for (int i = 0; i < need.Length; i++)
            {
                int n = Math.Min(Math.Max(took[i], 0), need[i]);
                if (n > 0) giveBack(i, n);
            }
            return false;
        }

        /// <summary>Zeile im Tooltip, wenn Kisten mitzaehlen; sonst null.</summary>
        public static string SourceNote(bool chestsOn)
        {
            return chestsOn ? Pov.L("gemrows.unlock.chests", "Counts chests and carts in reach too (your chest talents, same reach as crafting).") : null;
        }

        // ---- im Spiel ----

        static bool checkedPrefabs;

        static ItemDrop.ItemData.SharedData Shared(string prefab)
        {
            GameObject go = ObjectDB.instance != null && !string.IsNullOrEmpty(prefab) ? ObjectDB.instance.GetItemPrefab(prefab) : null;
            ItemDrop d = go == null ? null : go.GetComponent<ItemDrop>();
            return d == null || d.m_itemData == null ? null : d.m_itemData.m_shared;
        }

        /// <summary>Wie viele davon da sind: Tasche, mit PoVs Talent "From Nearby Chests" auch Kisten in Reichweite (2.0.1);
        /// unbekanntes Prefab: 0.</summary>
        public static int Have(Player p, string prefab)
        {
            ItemDrop.ItemData.SharedData sh = Shared(prefab);
            if (p == null || sh == null) return 0;
            return SourceCount(ChestDraw.On(p), p.GetInventory().CountItems(sh.m_name), () => ChestDraw.Count(p, sh.m_name));
        }

        static ItemDrop DropOf(string prefab)
        {
            GameObject go = ObjectDB.instance != null && !string.IsNullOrEmpty(prefab) ? ObjectDB.instance.GetItemPrefab(prefab) : null;
            return go == null ? null : go.GetComponent<ItemDrop>();
        }

        public static string DisplayName(string prefab)
        {
            ItemDrop.ItemData.SharedData sh = Shared(prefab);
            if (sh == null) return prefab;
            return Localization.instance != null ? Localization.instance.Localize(sh.m_name) : sh.m_name;
        }

        public static Sprite Icon(string prefab)
        {
            GameObject go = ObjectDB.instance != null && !string.IsNullOrEmpty(prefab) ? ObjectDB.instance.GetItemPrefab(prefab) : null;
            ItemDrop d = go == null ? null : go.GetComponent<ItemDrop>();
            return d == null || d.m_itemData == null ? null : d.m_itemData.GetIcon();
        }

        /// <summary>Einmal je Start: Prefabs der Kosten, die es nicht gibt, ins Log (Config-Tippfehler, fehlende Mods).</summary>
        static void CheckPrefabs()
        {
            if (checkedPrefabs || ObjectDB.instance == null) return;
            checkedPrefabs = true;
            var miss = new List<string>();
            foreach (Step s in Enum.GetValues(typeof(Step)))
                foreach (KeyValuePair<string, int> it in UnlockConfig.CostOf(s).Items)
                    if (Shared(it.Key) == null && !miss.Contains(it.Key)) miss.Add(it.Key);
            if (miss.Count > 0)
                PoVGemRowsPlugin.log.LogWarning("Freischaltung: diese Items gibt es nicht, die Schritte damit sind nicht bezahlbar: " + string.Join(", ", miss.ToArray()));
        }

        public static List<UnlockLine> LinesNow(Player p, Step s)
        {
            return Lines(UnlockConfig.CostOf(s), k => Have(p, k), Pov.CharacterLevel(), DisplayName);
        }

        /// <summary>Tooltip eines Symbols der Leiste.</summary>
        public static void Tip(Player p, Step s, out string topic, out string text)
        {
            topic = Title(s);
            UnlockState u = Unlocks.Of(p);
            if (u.Has(s)) { text = Opens(s) + "\n<color=#8fd18f>" + Pov.L("gemrows.unlock.is-open", "Unlocked") + "</color>"; return; }
            text = TipText(LinesNow(p, s)) + "\n\n" + Opens(s) + "\n" + Pov.L("gemrows.unlock.how2", "Click for the costs and the Unlock button.");
            string chests = SourceNote(ChestDraw.On(p));
            if (chests != null) text += "\n" + chests;
            if (Unlocks.CanBuy(u, s) == Unlocks.RingOrder) text += "\n<color=#ff7a6b>" + Pov.L(Unlocks.RingOrder, "Unlock the ring cells in order.") + "</color>";
        }

        static readonly Dictionary<Step, KeyValuePair<float, string[]>> tipCache = new Dictionary<Step, KeyValuePair<float, string[]>>();

        /// <summary>Wie Tip, aber hoechstens zweimal je Sekunde je Schritt neu gerechnet (Tooltips gesperrter Zellen).</summary>
        public static void TipCached(Player p, Step s, out string topic, out string text)
        {
            KeyValuePair<float, string[]> c;
            float now = Time.unscaledTime;
            if (tipCache.TryGetValue(s, out c) && now - c.Key < 0.5f) { topic = c.Value[0]; text = c.Value[1]; return; }
            Tip(p, s, out topic, out text);
            tipCache[s] = new KeyValuePair<float, string[]>(now, new[] { topic, text });
        }

        static void Say(Player p, string text) { p.Message(MessageHud.MessageType.Center, text); }

        /// <summary>2.0.4 (Entwurf A): Klick auf ein Symbol der Leiste oder eine gesperrte Zelle. true = Kosten-Fenster zeigen;
        /// offen oder Ringe in falscher Reihenfolge: nur eine Meldung.</summary>
        public static bool Open(Step s)
        {
            Player p = Player.m_localPlayer;
            if (p == null) return false;
            CheckPrefabs();
            string why = Unlocks.CanBuy(Unlocks.Of(p), s);
            if (why == Unlocks.Done) { Say(p, Title(s) + ": " + Pov.L("gemrows.unlock.is-open", "Unlocked")); return false; }
            if (why == Unlocks.RingOrder) { Say(p, Pov.L(Unlocks.RingOrder, "Unlock the ring cells in order.")); return false; }
            return true;
        }

        /// <summary>2.0.4: Unlock-Knopf im Kosten-Fenster. Prueft noch einmal und kauft; true = freigeschaltet.</summary>
        public static bool TryBuy(Step s)
        {
            Player p = Player.m_localPlayer;
            if (p == null) return false;
            UnlockState u = Unlocks.Of(p);
            Cost c = UnlockConfig.CostOf(s);
            int level = Pov.CharacterLevel();
            List<string> miss;
            LogChests(p, s, c);
            string why = Block(u, c, k => Have(p, k), level, out miss);
            if (why == Unlocks.Done) { Say(p, Title(s) + ": " + Pov.L("gemrows.unlock.is-open", "Unlocked")); return false; }
            if (why == Unlocks.RingOrder) { Say(p, Pov.L(Unlocks.RingOrder, "Unlock the ring cells in order.")); return false; }
            if (why != null)
            {
                var parts = new List<string>();
                foreach (UnlockLine l in Lines(c, k => Have(p, k), level, DisplayName))
                    if (!l.Ok) parts.Add(l.Name + " " + l.Have + " / " + l.Need);
                Say(p, Title(s) + "\n" + Pov.L("gemrows.unlock.missing", "Missing") + ": " + string.Join(", ", parts.ToArray()));
                return false;
            }
            return Buy(p, s, c);
        }

        /// <summary>2.0.2: eine Log-Zeile je Klick, damit ein Spieltest zeigt, ob und woraus Kisten zaehlen.</summary>
        static void LogChests(Player p, Step s, Cost c)
        {
            if (c.Items.Count == 0) return;
            bool station; float reach; int chests;
            ChestDraw.Where(p, out station, out reach, out chests);
            var rows = new List<string[]>();
            foreach (KeyValuePair<string, int> it in c.Items)
            {
                ItemDrop.ItemData.SharedData sh = Shared(it.Key);
                int bag = sh == null ? 0 : p.GetInventory().CountItems(sh.m_name);
                rows.Add(new[] { it.Key, bag.ToString(), Have(p, it.Key).ToString(), it.Value.ToString() });
            }
            PoVGemRowsPlugin.log.LogInfo(ChestDraw.Report(s.ToString(), ChestDraw.On(p), station, reach, chests, rows.ToArray()));
        }

        /// <summary>2.0.3: gibt n Stueck zurueck, stapelweise: Tasche, sonst ausgeruesteter Rucksack, sonst PoVs
        /// Liefer-Warteschlange (wie die Chisel). Nie Boden.</summary>
        static void GiveBack(Player p, string prefab, int n)
        {
            GameObject go = ObjectDB.instance == null ? null : ObjectDB.instance.GetItemPrefab(prefab);
            ItemDrop d = go == null ? null : go.GetComponent<ItemDrop>();
            if (d == null || d.m_itemData == null) { PoVGemRowsPlugin.log.LogError("Zurueckgeben: " + prefab + " x" + n + " - Prefab fehlt"); return; }
            Inventory inv = p.GetInventory();
            int max = Math.Max(1, d.m_itemData.m_shared.m_maxStackSize);
            var where = new List<string>();
            while (n > 0)
            {
                int k = Math.Min(n, max);
                int to = Migration.ChiselTo(
                    () => inv.CanAddItem(go, k) && inv.AddItem(go, k),
                    () => { Inventory pack = Backpack.Equipped(p); return pack != null && pack != inv && pack.CanAddItem(go, k) && pack.AddItem(go, k); },
                    () => Pov.Queue(p, "item:" + prefab + ":" + k));
                if (to == Migration.ChiselNone) { PoVGemRowsPlugin.log.LogError("Zurueckgeben: " + prefab + " x" + k + " ging nirgends hin (Tasche, Rucksack, Warteschlange)"); return; }
                where.Add(k + (to == Migration.ChiselBag ? " Tasche" : to == Migration.ChiselPack ? " Rucksack" : " kommt nach"));
                n -= k;
            }
            PoVGemRowsPlugin.log.LogInfo("Zurueckgegeben: " + prefab + " (" + string.Join(", ", where.ToArray()) + ")");
        }

        /// <summary>Bezahlen und freischalten; true = freigeschaltet (2.0.3: nur bei voller Zahlung).</summary>
        static bool Buy(Player p, Step s, Cost c)
        {
            // 2.0.1: wie beim Craften ueber Valheims ConsumeResources - mit PoVs Kisten-Patch erst Tasche, dann Kisten in Reichweite
            var items = new List<KeyValuePair<ItemDrop, int>>();
            var before = new List<int>();
            foreach (KeyValuePair<string, int> it in c.Items)
            {
                items.Add(new KeyValuePair<ItemDrop, int>(DropOf(it.Key), it.Value));
                before.Add(Have(p, it.Key));
            }
            ChestDraw.Consume(p, items);
            // 2.0.2: was wirklich weg ist (Tasche + Kisten); weniger als noetig = PoVs Kisten-Verbrauch griff nicht
            var paid = new List<string>();
            var need = new int[c.Items.Count];
            var took = new int[c.Items.Count];
            bool short_ = false;
            for (int i = 0; i < c.Items.Count; i++)
            {
                need[i] = c.Items[i].Value;
                took[i] = before[i] - Have(p, c.Items[i].Key);
                if (took[i] < need[i]) short_ = true;
                paid.Add(c.Items[i].Key + " " + took[i] + "/" + need[i]);
            }
            if (paid.Count > 0)
            {
                string line = "Bezahlt " + s + ": " + string.Join(", ", paid.ToArray());
                if (short_) PoVGemRowsPlugin.log.LogWarning(line + " - weniger als noetig (Kisten-Verbrauch?)");
                else PoVGemRowsPlugin.log.LogInfo(line);
            }
            // 2.0.3: nur bei voller Zahlung freischalten; sonst das Genommene zurueck (Tasche, Rucksack, sonst kommt es nach)
            if (!Settle(need, took, (i, n) => GiveBack(p, c.Items[i].Key, n)))
            {
                var missing = new List<string>();
                for (int i = 0; i < c.Items.Count; i++)
                    if (took[i] < need[i])
                    {
                        missing.Add(DisplayName(c.Items[i].Key));
                        ItemDrop.ItemData.SharedData sh = Shared(c.Items[i].Key);
                        if (sh != null) ChestDraw.LogHolders(p, sh.m_name);
                    }
                tipCache.Clear();
                PoVGemRowsPlugin.log.LogWarning("Nicht freigeschaltet: " + s + " (nicht alles genommen: " + string.Join(", ", missing.ToArray()) + ")");
                Say(p, Title(s) + "\n" + string.Format(Pov.L("gemrows.unlock.short", "Could not take {0} from the chests. Nothing unlocked; what was taken is back in your bag."),
                    string.Join(", ", missing.ToArray())));
                RowPanel.Touch();
                return false;
            }
            UnlockState u = Unlocks.Of(p);
            u.Done.Add(s);
            p.m_customData[UnlockState.Key] = u.Serialize();
            object now = Pov.StateNow();
            if (now != null)
            {
                object next = Pov.Copy(now);
                Unlocks.Mirror(next, u, Lesson.OpenCells(u, p, next));   // 2.1.3: die Plaetze der ersten Gem-Lektion bleiben, wie sie sind
                Pov.Adopt(next);
            }
            tipCache.Clear();
            PoVGemRowsPlugin.log.LogInfo("Freigeschaltet: " + s + " (" + u.Serialize() + ")");
            Say(p, Title(s) + ": " + Pov.L("gemrows.unlock.is-open", "Unlocked"));
            RowPanel.Touch();
            return true;
        }
    }
}
