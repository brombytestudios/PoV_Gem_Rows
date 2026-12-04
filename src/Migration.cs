// PoV Gem Rows: Umzug alter Hex-Boards, Sicherung und Wiederherstellung der Reihen, Reparatur regelwidriger Boards,
// Verteilen ausstehender Gems und Chisel, Konsolenbefehl gemrows_empty (Entwurf Abschnitte 7, 8, 10a).
// Alles, was nur mit Rohtexten und dem Profil-Woerterbuch arbeitet, ist offline testbar; was Items, Tasche oder PoVs
// Liefer-Warteschlange braucht, laeuft nur im Spiel beim lokalen Spieler. Seit 1.0.1 legt der Umzug nichts mehr auf den
// Boden: Rest in Extra-Plaetze des Gem-Inventars (GemStash.AddOverflow), Chisel und gemrows_empty-Rest ueber PoV.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVGemRows
{
    public static class Migration
    {
        public const string PtgbKey = "pt.gb", MarkerKey = "senfdeckel.gemrows.v", PendingKey = "senfdeckel.gemrows.pending",
            LegacyKey = "senfdeckel.gemrows.legacy", BoardKey = "senfdeckel.gemrows.board";
        public const string ChiselPrefab = "PT_GemPatternChisel";

        public class LegacyResult
        {
            public List<string> Gems = new List<string>();
            public List<KeyValuePair<string, string>> Homes = new List<KeyValuePair<string, string>>();
            public int Chisels;
            public string NewBoard;
        }

        public struct Split { public int Stash, Bag, Rest; }

        // ---- Rohtext von BoardState: v<Schema>|<Revision>|<Unlocked>|<Zelle=Gem;...>|<Input>|<On>|<Receipts> ----

        static string Section(string raw, int i)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string[] p = raw.Split('|');
            return i < p.Length ? p[i] : "";
        }

        /// <summary>Eintraege des Zellen-Teils als (Zelle, Wert).</summary>
        static List<KeyValuePair<string, string>> CellEntries(string raw)
        {
            var list = new List<KeyValuePair<string, string>>();
            foreach (string e in Section(raw, 3).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int eq = e.IndexOf('=');
                if (eq > 0 && eq < e.Length - 1) list.Add(new KeyValuePair<string, string>(e.Substring(0, eq), e.Substring(eq + 1)));
            }
            return list;
        }

        static bool IsHexId(string id)
        {
            return id != null && id.Length == 3 && id[0] == 'c' && char.IsDigit(id[1]) && char.IsDigit(id[2]);
        }

        static bool IsHomeKey(string id) { return id != null && id.StartsWith("home:", StringComparison.Ordinal); }

        /// <summary>Hex-Board: in Unlocked oder in den Zellen steht eine Hex-ID c00-c18. Auch ein leeres Hex-Board zaehlt
        /// (PoVs Fresh() traegt die Startzellen in Unlocked ein), damit per Chisel geoeffnete Zellen nie verloren gehen.</summary>
        public static bool IsLegacy(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return false;
            foreach (string id in Section(raw, 2).Split(',')) if (IsHexId(id)) return true;
            foreach (var e in CellEntries(raw)) if (IsHexId(e.Key)) return true;
            return false;
        }

        /// <summary>Per Chisel geoeffnete Hex-Zellen: Unlocked ohne Startzellen.</summary>
        public static int ChiselsIn(string raw)
        {
            var closed = new HashSet<string>();
            foreach (object c in Pov.OriginalCells()) if (!Pov.CellStartOpen(c)) closed.Add(Pov.CellId(c));
            int n = 0;
            foreach (string id in Section(raw, 2).Split(',')) if (closed.Contains(id)) n++;
            return n;
        }

        /// <summary>Gem-Rohtexte aus Nicht-home-Zellen. Jeder nicht leere Wert bleibt erhalten, auch unbekannte und
        /// ruhende (Dormant) Gems.</summary>
        static List<string> BoardGems(string raw)
        {
            var list = new List<string>();
            foreach (var e in CellEntries(raw)) if (!IsHomeKey(e.Key)) list.Add(e.Value);
            return list;
        }

        public static LegacyResult FromLegacy(string raw)
        {
            var res = new LegacyResult();
            res.Chisels = ChiselsIn(raw);
            var granted = new HashSet<string>();
            bool wasLegacy = Rows.LegacyMode;
            Rows.LegacyMode = true;
            Pov.ResetCellCache();
            try
            {
                object b = Pov.ParseBoard(raw);
                if (b == null) b = Pov.FreshBoard();
                IDictionary cells = Pov.CellsOf(b);
                var keys = new List<string>();
                foreach (DictionaryEntry e in cells) keys.Add((string)e.Key);
                foreach (string k in keys)
                {
                    if (IsHomeKey(k)) continue;
                    object inst = cells[k];
                    cells.Remove(k);
                    if (inst != null && Pov.IsGranted(Pov.DefOf(inst)))
                    {
                        string home = Pov.HomeOf(inst);
                        cells[home] = inst;
                        granted.Add(Pov.IidOf(inst));
                        res.Homes.Add(new KeyValuePair<string, string>(home, Pov.RawOf(inst)));
                    }
                }
                IDictionary dormant = Pov.DormantOf(b);
                var dk = new List<string>();
                foreach (DictionaryEntry e in dormant) if (!IsHomeKey((string)e.Key)) dk.Add((string)e.Key);
                foreach (string k in dk) dormant.Remove(k);
                Pov.UnlockedOf(b).Clear();     // die Reihen-Startzellen traegt PoVs Parse beim Laden selbst ein
                Pov.InputOf(b).Clear();
                Pov.OnOf(b).Clear();
                res.NewBoard = Pov.SerializeBoard(b);
            }
            finally
            {
                Rows.LegacyMode = wasLegacy;
                Pov.ResetCellCache();
            }
            foreach (string g in BoardGems(raw)) if (!granted.Contains(GemStash.IidOfRaw(g))) res.Gems.Add(g);
            return res;
        }

        // ---- Sicherung und Wiederherstellung ----

        /// <summary>Der Charakter war mit Reihen unterwegs (Marker), wurde aber einmal ohne dieses Plugin geladen: PoV hat
        /// die Reihen-Zellen verworfen und ein Hex-Board gespeichert. Die Sicherung ist ein Reihen-Board.</summary>
        public static bool NeedsRestore(bool marker, string ptgb, string backup)
        {
            return marker && !string.IsNullOrEmpty(backup) && IsLegacy(ptgb) && !IsLegacy(backup);
        }

        /// <summary>Liefert das Reihen-Board der Sicherung. stray = Gems, die im Hex-Board liegen, aber weder in der
        /// Sicherung noch im Gem-Inventar stehen (abgeglichen ueber die Iid).</summary>
        public static string Restore(string backup, string ptgb, GemStash stash, out List<string> stray)
        {
            stray = new List<string>();
            var known = new HashSet<string>();
            foreach (var e in CellEntries(backup)) { string iid = GemStash.IidOfRaw(e.Value); if (iid != null) known.Add(iid); }
            foreach (string g in BoardGems(ptgb))
            {
                string iid = GemStash.IidOfRaw(g);
                if (iid != null && (known.Contains(iid) || (stash != null && stash.HasIid(iid)))) continue;
                if (iid != null) known.Add(iid);
                object inst = Pov.ParseInstance(g);
                if (inst != null && Pov.IsGranted(Pov.DefOf(inst))) continue;   // verliehen: PoV legt ihn selbst in seine Ablage
                stray.Add(g);
            }
            return backup;
        }

        // ---- Reparatur ----

        /// <summary>Entfernt regelwidrige Gems (Sockel-Regeln, gesperrte Reihe) aus den Reihen und gibt ihre Rohtexte
        /// zurueck. Verliehene Gems gehen in ihre home:-Zelle statt in die Liste.</summary>
        public static List<string> Repair(object board)
        {
            var evicted = new List<string>();
            IDictionary cells = Pov.CellsOf(board);
            for (int r = 0; r < Rows.RowCount; r++)
            {
                string mainId = Rows.Id(r, 0);
                object main = DefAt(cells, mainId);
                if (main != null)
                {
                    int role = Pov.RoleOf(main);
                    if (!Pov.IsOpen(board, mainId) || role == Pov.RoleSupport || role == Pov.RoleTrigger)
                    {
                        Evict(board, mainId, evicted);
                        main = null;
                    }
                }
                var casters = new RowRules.Casters();
                for (int s = 1; s < Rows.SlotCount; s++)
                {
                    string id = Rows.Id(r, s);
                    object d = DefAt(cells, id);
                    if (d == null) continue;
                    int cc = casters.CurseCast, tr = casters.Trigger, mt = casters.MetaTrigger;
                    string why = Pov.IsOpen(board, id) ? RowRules.SocketWhy(main, d, casters) : "locked";
                    if (why != null || casters.TooMany)
                    {
                        Evict(board, id, evicted);
                        casters.CurseCast = cc; casters.Trigger = tr; casters.MetaTrigger = mt;
                    }
                }
            }
            return evicted;
        }

        static object DefAt(IDictionary cells, string id) { return cells.Contains(id) ? Pov.DefOf(cells[id]) : null; }

        /// <summary>Nimmt den Gem aus der Zelle samt Input (beide Richtungen) und On, wie PoVs ReleaseSealed.</summary>
        static void Unlink(object board, string id)
        {
            Pov.CellsOf(board).Remove(id);
            IDictionary input = Pov.InputOf(board);
            input.Remove(id);
            var feeds = new List<object>();
            foreach (DictionaryEntry e in input) if (id.Equals(e.Value)) feeds.Add(e.Key);
            foreach (object k in feeds) input.Remove(k);
            Pov.OnOf(board).Remove(id);
        }

        static void Evict(object board, string id, List<string> evicted)
        {
            IDictionary cells = Pov.CellsOf(board);
            object inst = cells[id];
            Unlink(board, id);
            if (inst == null) return;
            if (Pov.IsGranted(Pov.DefOf(inst))) cells[Pov.HomeOf(inst)] = inst;
            else evicted.Add(Pov.RawOf(inst));
        }

        // ---- Ausstehende Gems und Chisel: c=<Chisel>|<roh>|<roh>... ----

        public static string PendingText(int chisels, List<string> gems)
        {
            var parts = new List<string> { "c=" + chisels };
            foreach (string g in gems) if (!string.IsNullOrEmpty(g)) parts.Add(g);
            return string.Join("|", parts.ToArray());
        }

        public static List<string> ParsePending(string text, out int chisels)
        {
            chisels = 0;
            var list = new List<string>();
            if (string.IsNullOrEmpty(text)) return list;
            foreach (string p in text.Split('|'))
            {
                if (p.StartsWith("c=", StringComparison.Ordinal)) { int n; if (int.TryParse(p.Substring(2), out n)) chisels += n; }
                else if (p.Length > 0) list.Add(p);
            }
            return list;
        }

        public static void AddPending(Dictionary<string, string> data, int chisels, List<string> gems)
        {
            if (chisels <= 0 && (gems == null || gems.Count == 0)) return;
            string old;
            int had = 0;
            List<string> all = ParsePending(data.TryGetValue(PendingKey, out old) ? old : null, out had);
            if (gems != null) all.AddRange(gems);
            data[PendingKey] = PendingText(had + chisels, all);
        }

        public static Split Distribute(int count, int stashFree, int bagFree)
        {
            var s = new Split();
            s.Stash = Math.Max(0, Math.Min(count, stashFree));
            s.Bag = Math.Max(0, Math.Min(count - s.Stash, bagFree));
            s.Rest = count - s.Stash - s.Bag;
            return s;
        }

        // ---- Ablauf beim Laden (Profil-Woerterbuch, offline testbar) ----

        static string Get(Dictionary<string, string> data, string key)
        {
            string v;
            return data != null && data.TryGetValue(key, out v) ? v : null;
        }

        /// <summary>Umzug oder Wiederherstellung ist in dieser Sitzung gescheitert: PoV darf das Board weder speichern
        /// (GemPlayer.Save-Prefix) noch aendern (RowRules.Blocked), sonst ueberschriebe es den Alt-Stand mit einem leeren
        /// Reihen-Board. Der naechste Start versucht es wieder (kein Marker).</summary>
        public static bool SaveBlocked;

        /// <summary>Vor PoVs Load: einmaliger Umzug eines Hex-Boards bzw. Wiederherstellung nach einem Lauf ohne Plugin.</summary>
        public static void BeforeLoad(Dictionary<string, string> data) { BeforeLoad(data, FromLegacy); }

        /// <summary>Wie BeforeLoad(data); migrate ist der Umzug (austauschbar fuer den Test eines scheiternden Umzugs).</summary>
        public static void BeforeLoad(Dictionary<string, string> data, Func<string, LegacyResult> migrate)
        {
            if (data == null) return;
            string ptgb = Get(data, PtgbKey);
            bool marker = Get(data, MarkerKey) == "1";
            string backup = Get(data, BoardKey);
            if (NeedsRestore(marker, ptgb, backup))
            {
                List<string> stray;
                data[PtgbKey] = Restore(backup, ptgb, GemStash.Parse(Get(data, GemStash.Key)), out stray);
                int chisels = ChiselsIn(ptgb);
                AddPending(data, chisels, stray);
                Warn("Der Charakter war ohne PoV Gem Rows geladen: Reihen aus der Sicherung wiederhergestellt, " + stray.Count
                    + " Gems aus dem Hex-Board und " + chisels + " Chisel werden verteilt");
            }
            else if (IsLegacy(ptgb))
            {
                // Erster Start mit Reihen, oder Marker ohne brauchbare Sicherung: sonst verwuerfe PoVs Parse die Hex-Zellen samt Gems.
                if (!data.ContainsKey(LegacyKey)) data[LegacyKey] = ptgb;   // zuerst sichern
                LegacyResult res;
                try { res = migrate(ptgb); }
                catch (Exception e)
                {
                    SaveBlocked = true;
                    if (PoVGemRowsPlugin.log != null)
                        PoVGemRowsPlugin.log.LogError("Umzug des Hex-Boards fehlgeschlagen; Board bis zum naechsten Start gesperrt, Alt-Stand in "
                            + LegacyKey + ": " + e);
                    return;   // ohne Marker: der naechste Start versucht es wieder
                }
                data[PtgbKey] = data[BoardKey] = res.NewBoard;
                AddPending(data, res.Chisels, res.Gems);
                Log("Hex-Board umgezogen: " + res.Gems.Count + " Gems, " + res.Chisels + " Chisel, " + res.Homes.Count + " verliehene Gems zurueck",
                    res.Gems);
            }
            if (!marker) data[MarkerKey] = "1";
        }

        /// <summary>Nach PoVs Load: regelwidrige Gems raus, Ergebnis sofort ins Profil (sonst kaemen sie beim naechsten
        /// Laden ein zweites Mal in pending).</summary>
        public static void AfterLoad(Dictionary<string, string> data, object state)
        {
            if (data == null || state == null) return;
            List<string> evicted = Repair(state);
            if (evicted.Count == 0) return;
            AddPending(data, 0, evicted);
            data[PtgbKey] = data[BoardKey] = Pov.SerializeBoard(state);   // Sicherung mitziehen, sonst holte eine Wiederherstellung die Gems zurueck
            Warn("Reihen repariert: " + evicted.Count + " regelwidrige Gems werden verteilt");
        }

        static void Log(string msg, List<string> raws)
        {
            if (PoVGemRowsPlugin.log == null) return;
            if (raws != null && PoVGemRowsPlugin.cfgLogMigration != null && PoVGemRowsPlugin.cfgLogMigration.Value)
                msg += ": " + string.Join(", ", raws.ToArray());
            PoVGemRowsPlugin.log.LogInfo(msg);
        }

        static void Warn(string msg) { if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogWarning(msg); }

        // ---- Laufzeit (nur im Spiel, lokaler Spieler) ----

        /// <summary>Ziel fuer Gems, die nicht ins Gem-Inventar passen (im Spiel: Tasche des Spielers und PoVs Liefer-Warteschlange).</summary>
        public interface IDeliverySink
        {
            int BagFree { get; }
            /// <summary>true = in der Tasche; false = kein Platz.</summary>
            bool ToBag(object inst);
            /// <summary>PoVs Liefer-Warteschlange (pt.gb.queue): PoV legt den Gem in die Tasche, sobald Platz ist, auch ohne
            /// dieses Plugin. false = nicht verfuegbar.</summary>
            bool ToQueue(string raw);
        }

        public class DeliverResult
        {
            public int ToStash, ToBag, ToExtra, ToQueue;
            public readonly List<string> Left = new List<string>();
            public int Total { get { return ToStash + ToBag + ToExtra + ToQueue; } }
        }

        /// <summary>Verteilt Gem-Rohtexte: Gem-Inventar, dann Tasche, dann (seit 1.0.1) Extra-Plaetze im Gem-Inventar statt
        /// Boden. Ohne Gem-Inventar (gemrows_empty) geht der Rest in PoVs Liefer-Warteschlange. Schon vorhandene Iids (present,
        /// Gem-Inventar) werden uebersprungen. Unbekannte Gems (kein Item moeglich) gehen nur ins Gem-Inventar. Scheitert ein
        /// Gem, bleibt nur er in Left; die anderen laufen weiter.</summary>
        public static DeliverResult DeliverGems(List<string> gems, GemStash stash, bool useStash, HashSet<string> present, IDeliverySink sink)
        {
            var res = new DeliverResult();
            var known = new List<KeyValuePair<string, object>>();
            foreach (string raw in gems)
            {
                string iid = GemStash.IidOfRaw(raw);
                if (iid != null && (present.Contains(iid) || stash.HasIid(iid))) continue;   // schon da
                object inst = null;
                try { inst = Pov.ParseInstance(raw); } catch (Exception e) { Warn("Gem " + raw + " nicht lesbar: " + e.Message); }
                if (inst != null) { known.Add(new KeyValuePair<string, object>(raw, inst)); continue; }
                if (!useStash) { res.Left.Add(raw); continue; }
                int slot = stash.FirstFree();
                if (slot >= 0) { stash.Slots[slot] = raw; res.ToStash++; }
                else { stash.AddOverflow(raw); res.ToExtra++; }
            }
            Split sp = Distribute(known.Count, useStash ? stash.FreeCount : 0, sink.BagFree);
            for (int i = 0; i < known.Count; i++)
            {
                try
                {
                    if (i < sp.Stash) { stash.Slots[stash.FirstFree()] = known[i].Key; res.ToStash++; continue; }
                    if (i < sp.Stash + sp.Bag && sink.ToBag(known[i].Value)) { res.ToBag++; continue; }
                    if (useStash) { stash.AddOverflow(known[i].Key); res.ToExtra++; }
                    else if (sink.ToQueue(known[i].Key)) res.ToQueue++;
                    else res.Left.Add(known[i].Key);
                }
                catch (Exception e)
                {
                    res.Left.Add(known[i].Key);
                    Warn("Gem " + known[i].Key + " nicht verteilt, bleibt ausstehend: " + e.Message);
                }
            }
            return res;
        }

        /// <summary>Tasche des Spielers und PoVs Liefer-Warteschlange; nie der Boden.</summary>
        class PlayerSink : IDeliverySink
        {
            readonly Player p;
            readonly Inventory inv;
            public PlayerSink(Player pl) { p = pl; inv = pl.GetInventory(); }
            // 1.0.4: freie Zellen statt GetEmptySlots/CanAddItem (unter PoV 7 zaehlen beide Items statt Zellen), siehe BagCells.
            public int BagFree { get { return BagCells.Free(inv); } }
            static ItemDrop.ItemData Item(object inst)
            {
                ItemDrop.ItemData item = Pov.ItemOf(inst);
                if (item == null) throw new InvalidOperationException("kein Item");
                return item;
            }
            public bool ToBag(object inst)
            {
                return BagCells.Put(inv, Item(inst));
            }
            public bool ToQueue(string raw) { return Pov.Queue(p, "gem:" + raw); }
            /// <summary>Chisel in die Tasche; ist sie voll, in PoVs Liefer-Warteschlange (wie PoV selbst bei versiegelten
            /// Zellen). false = weder noch (bleibt ausstehend).</summary>
            public bool Chisel()
            {
                GameObject prefab = ObjectDB.instance == null ? null : ObjectDB.instance.GetItemPrefab(ChiselPrefab);
                if (prefab == null) return false;
                if (inv.CanAddItem(prefab, 1) && inv.AddItem(prefab, 1)) return true;
                return Pov.Queue(p, "item:" + ChiselPrefab + ":1");
            }
        }

        /// <summary>Verteilt pending: Gem-Inventar, dann Tasche, dann Extra-Plaetze im Gem-Inventar; Chisel in die Tasche, sonst
        /// PoVs Liefer-Warteschlange. Nie auf den Boden. Gem-Inventar
        /// und der Rest von pending werden immer gespeichert, auch wenn unterwegs etwas scheitert (sonst kaemen die schon
        /// verteilten Gems beim naechsten Spawnen noch einmal).</summary>
        public static void Deliver(Player p, bool useStash)
        {
            if (p == null) return;
            Dictionary<string, string> data = p.m_customData;
            int chisels;
            List<string> gems = ParsePending(Get(data, PendingKey), out chisels);
            if (gems.Count == 0 && chisels == 0) return;

            GemStash stash = GemStash.Load(p);
            DeliverResult res = null;
            int chiselsBack = 0;
            try
            {
                var present = new HashSet<string>();
                object state = Pov.StateNow();
                if (state != null) foreach (DictionaryEntry e in Pov.CellsOf(state)) if (e.Value != null) present.Add(Pov.IidOf(e.Value));
                var sink = new PlayerSink(p);
                res = DeliverGems(gems, stash, useStash, present, sink);
                for (int i = 0; i < chisels; i++)
                {
                    try { if (sink.Chisel()) chiselsBack++; else break; }
                    catch (Exception e) { Warn("Chisel nicht verteilt: " + e.Message); break; }
                }
            }
            finally
            {
                // Ohne Ergebnis (Fehler vor dem Verteilen) bleibt pending, wie es war.
                if (res != null)
                {
                    GemStash.Save(p, stash);
                    int chiselsLeft = chisels - chiselsBack;
                    if (res.Left.Count > 0 || chiselsLeft > 0) data[PendingKey] = PendingText(chiselsLeft, res.Left);
                    else data.Remove(PendingKey);
                }
            }
            string msg = string.Format(Pov.L("gemrows.moved2",
                "Skill board rebuilt: {0} gems to the gem inventory, {1} to the bag, {2} to extra gem inventory places, {3} chisels back"),
                res.ToStash, res.ToBag, res.ToExtra, chiselsBack);
            if (res.ToQueue > 0) msg += string.Format(Pov.L("gemrows.queued", "\n{0} gems follow into the bag as soon as there is room"), res.ToQueue);
            p.Message(MessageHud.MessageType.Center, msg, 0, null, false);
            Log(msg + (res.Left.Count > 0 ? " (" + res.Left.Count + " Gems warten auf Platz im Gem-Inventar)" : ""), null);
        }

        /// <summary>gemrows_empty: alle Gems aus den Reihen und dem Gem-Inventar in die Tasche, den Rest in PoVs
        /// Liefer-Warteschlange (PoV liefert ihn nach, auch ohne dieses Plugin).
        /// Verliehene Gems bleiben, unbekannte Gems bleiben im Gem-Inventar.</summary>
        public static string EmptyAll()
        {
            Player p = Player.m_localPlayer;
            object now = p == null ? null : Pov.StateNow();
            if (now == null) return "no player";
            if (PovUi.CombatLocked(p)) return Pov.Refuse(Pov.L("gem.refuse.combat", "Gems leave the board only out of combat"));
            var gems = new List<string>();
            object next = Pov.Copy(now);
            IDictionary cells = Pov.CellsOf(next);
            var keys = new List<string>();
            foreach (DictionaryEntry e in cells) if (Rows.IsRowCell((string)e.Key)) keys.Add((string)e.Key);
            foreach (string k in keys)
            {
                object inst = cells[k];
                if (inst == null || Pov.IsGranted(Pov.DefOf(inst))) continue;
                Unlink(next, k);
                gems.Add(Pov.RawOf(inst));
            }
            GemStash stash = GemStash.Load(p);
            for (int i = 0; i < stash.Count; i++)
                if (!string.IsNullOrEmpty(stash.Slots[i]) && Pov.ParseInstance(stash.Slots[i]) != null) { gems.Add(stash.Slots[i]); stash.Slots[i] = ""; }
            // erst pending und Gem-Inventar schreiben, dann das Board: ein Absturz dazwischen verdoppelt hoechstens
            AddPending(p.m_customData, 0, gems);
            GemStash.Save(p, stash);
            Pov.Adopt(next);
            Deliver(p, false);
            return null;
        }

        // ---- Harmony ----

        static void LoadPrefix(Player __0)
        {
            if (PoVGemRowsPlugin.Dedicated || __0 == null) return;
            SaveBlocked = false;   // gilt je geladenem Charakter
            try { BeforeLoad(__0.m_customData); }
            catch (Exception e)
            {
                SaveBlocked = true;
                PoVGemRowsPlugin.log.LogError("Umzug/Wiederherstellung fehlgeschlagen; Board bis zum naechsten Start gesperrt: " + e);
            }
        }

        static void LoadPostfix(Player __0, object __result)
        {
            if (PoVGemRowsPlugin.Dedicated || __0 == null) return;
            try { AfterLoad(__0.m_customData, __result); }
            catch (Exception e) { PoVGemRowsPlugin.log.LogError("Reparatur fehlgeschlagen: " + e); }
        }

        static bool SavePrefix() { return !SaveBlocked; }

        static void SavePostfix()
        {
            Player p = Player.m_localPlayer;
            if (PoVGemRowsPlugin.Dedicated || p == null) return;
            string ptgb = Get(p.m_customData, PtgbKey);
            if (!string.IsNullOrEmpty(ptgb) && !IsLegacy(ptgb)) p.m_customData[BoardKey] = ptgb;
        }

        static void SpawnPostfix(Player __instance)
        {
            if (PoVGemRowsPlugin.Dedicated || __instance == null || __instance != Player.m_localPlayer) return;
            try
            {
                Pov.StateNow();   // laedt das Board (Umzug), falls PoV es noch nicht getan hat
                if (SaveBlocked)
                    __instance.Message(MessageHud.MessageType.Center, Pov.L("gemrows.broken",
                        "The skill board could not be rebuilt and is locked until the next start (see BepInEx log)"), 0, null, false);
                Deliver(__instance, true);
            }
            catch (Exception e) { PoVGemRowsPlugin.log.LogError("Verteilen fehlgeschlagen: " + e); }
        }

        static void TerminalPostfix()
        {
            if (PoVGemRowsPlugin.Dedicated) return;
            new Terminal.ConsoleCommand("gemrows_empty", "PoV Gem Rows: all row gems and the gem inventory into the bag",
                new Terminal.ConsoleEvent(OnEmpty), false, false, false, false, false, false, null, false, false, false);
        }

        static void OnEmpty(Terminal.ConsoleEventArgs args)
        {
            string why = EmptyAll();
            if (why != null && args.Context != null) args.Context.AddString("gemrows_empty: " + why);
        }

        public static int Install(Harmony h)
        {
            try { return InstallHooks(h); }
            catch (TypeLoadException)
            {
                // Offline (ohne Unity) laesst sich Player nicht laden; im Spiel bricht der Fehler die Installation ab.
                if (!RowPatches.OfflineTest) throw;
                RowPatches.OfflineSkipped.Add("Migration (GemPlayer.Load/Save, Player.OnSpawned, Terminal.InitTerminal)");
                return 0;
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static int InstallHooks(Harmony h)
        {
            int n = 0;
            MethodBase load = Pov.M(Pov.GemPlayerType, "Load", new[] { typeof(Player) });
            if (RowPatches.Patch(h, load, AccessTools.Method(typeof(Migration), "LoadPrefix"), AccessTools.Method(typeof(Migration), "LoadPostfix"), null)) n++;
            if (RowPatches.Patch(h, Pov.M(Pov.GemPlayerType, "Save", Type.EmptyTypes), AccessTools.Method(typeof(Migration), "SavePrefix"), AccessTools.Method(typeof(Migration), "SavePostfix"), null)) n++;
            if (RowPatches.Patch(h, AccessTools.Method(typeof(Player), "OnSpawned"), null, AccessTools.Method(typeof(Migration), "SpawnPostfix"), null)) n++;
            if (RowPatches.Patch(h, AccessTools.Method(typeof(Terminal), "InitTerminal"), null, AccessTools.Method(typeof(Migration), "TerminalPostfix"), null)) n++;
            return n;
        }
    }
}
