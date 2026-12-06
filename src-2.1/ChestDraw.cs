// 2.0.1 (Nutzer ueber den Hauptchat 05.12.2026: "Du hast auch das skill inventar nicht an die chest craft reach
// angeschlossen"): Freischalt-Kosten zaehlen und verbrauchen wie PoVs Crafting auch aus Kisten in Reichweite.
// 2.0.2 (Spieltest 2.0.1: "geht, aber ging nicht mit craft aus kisten"): 2.0.1 fragte nur PoVs altes Talent 219
// ("From Nearby Chests"); PoV 7 schaltet Kisten auch ueber Teil-Talente frei (637 Bauen, 638-642 Waffen, Ruestung, Munition,
// Kochen, Brauen). Jetzt PoVs eigene Bedingung CraftAttributes.AnyChests (219 oder irgendein Teil-Talent).
// Nur PoVs eigene Logik, per Reflection (IL 7.0.2/7.0.3):
// - Bedingung: CraftAttributes.AnyChests; ohne Kisten-Talent nur die Tasche.
// - Zaehlen: Conveniences.CountEverywhere(Player, Name, Conveniences.Chests(Player)) - Tasche plus Kisten und Karren in
//   PoVs Reichweite (Werkbank in der Naehe oder nicht: "Chest reach at a workbench" / "without a workbench").
// - Verbrauchen: Valheims Player.ConsumeResources; PoVs Prefix/Finalizer (Conveniences.Player_ConsumeResources_Chests)
//   nimmt erst aus der Tasche und den Rest aus den Kisten - wie beim Craften. PoVs Prefix fragt dafuer
//   CraftAttributes.ChestsNow (219, sonst das gewaehlte Rezept im Handwerksfenster); waehrend Gem Rows selbst zahlt, sagt
//   ein Postfix dort ja, wenn AnyChests gilt. Sonst zaehlte die Leiste die Kisten, bezahlt wuerde aber nur aus der Tasche.
// Fehlt etwas davon (anderes PoV), gilt nur die Tasche; das steht einmal im Log.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVGemRows
{
    public static class ChestDraw
    {
        /// <summary>PoV-Methoden, die ChestDraw nutzt: Typ, Methode, Rueckgabe, Parameter (FullName wie in Cecil); offline per
        /// Cecil gegen die PoV-DLL geprueft (TaskChests).</summary>
        public static readonly string[][] Members =
        {
            new[] { "PassiveTree.CraftAttributes", "get_AnyChests", "System.Boolean" },
            new[] { "PassiveTree.CraftAttributes", "ChestsNow", "System.Boolean", "Player", "System.Nullable`1<System.Boolean>" },
            new[] { "PassiveTree.Conveniences", "Chests", "System.Collections.Generic.List`1<Container>", "Player" },
            new[] { "PassiveTree.Conveniences", "CountEverywhere", "System.Int32", "Player", "System.String", "System.Collections.Generic.List`1<Container>" },
        };

        /// <summary>Nur fuer die Log-Zeile beim Klick (Werkbank, Reichweite); fehlen sie, steht dort "?".</summary>
        public static readonly string[][] Diag =
        {
            new[] { "PassiveTree.ChestRadius", "StationOf", "CraftingStation", "Player" },
            new[] { "PassiveTree.ChestRadius", "Building", "System.Boolean", "Player" },
            new[] { "PassiveTree.ChestRadius", "ReachForContext", "System.Single", "CraftingStation", "System.Boolean" },
        };

        /// <summary>PoVs Patch auf Player.ConsumeResources, der aus Kisten nimmt.</summary>
        public const string ConsumePatch = "PassiveTree.Conveniences/Player_ConsumeResources_Chests";

        static bool bound, broken, patched, consuming;
        static MethodInfo mAny, mChests, mCount, mStation, mBuilding, mReach;

        /// <summary>Was PoVs ChestsNow zurueckgibt: PoVs Wert, waehrend Gem Rows zahlt mit Kisten-Talent immer ja.</summary>
        public static bool ForceChests(bool consuming, bool anyChests, bool povResult) { return povResult || (consuming && anyChests); }

        /// <summary>Log-Zeile beim Klick auf eine Freischaltung; items je Zeile: Name, Tasche, mit Kisten, noetig.</summary>
        public static string Report(string step, bool talent, bool station, float reach, int chests, string[][] items)
        {
            var parts = new List<string>();
            if (items != null) foreach (string[] it in items) if (it != null && it.Length >= 4) parts.Add(it[0] + " " + it[1] + "/" + it[2] + "/" + it[3]);
            string r = reach < 0f ? "?" : reach.ToString("0.#", CultureInfo.InvariantCulture);
            return "Kisten fuer " + step + ": Kisten-Talent " + (talent ? "ja" : "nein") + ", Werkbank " + (station ? "ja" : "nein")
                + ", Reichweite " + r + " m, " + (chests < 0 ? "?" : chests.ToString(CultureInfo.InvariantCulture)) + " Kisten in Reichweite; "
                + (parts.Count == 0 ? "keine Items" : string.Join(", ", parts.ToArray())) + " (Tasche/mit Kisten/noetig)";
        }

        /// <summary>2.0.3: eine Kiste, die ein fehlendes Item hat, fuer das Log (warum PoV es nicht nahm).</summary>
        public static string HolderLine(string prefab, float dist, int count, bool owner, bool inUse, bool openByMe, int itemWorldLevel, int worldLevel)
        {
            return prefab + " " + dist.ToString("0.0", CultureInfo.InvariantCulture) + " m: " + count + "x, Besitzer " + (owner ? "ja" : "nein")
                + ", in Benutzung " + (inUse ? "ja" : "nein") + ", offen bei mir " + (openByMe ? "ja" : "nein")
                + ", Weltstufe " + itemWorldLevel + "/" + worldLevel;
        }

        /// <summary>ZNetView.IsOwner der Kiste, per Reflection (ZNetView braucht beim Kompilieren eine weitere Valheim-DLL).</summary>
        static bool Owner(Container c)
        {
            Component nv = c.GetComponent("ZNetView");
            MethodInfo m = nv == null ? null : nv.GetType().GetMethod("IsOwner", Type.EmptyTypes);
            return m != null && (bool)m.Invoke(nv, null);
        }

        /// <summary>2.0.3: alle Kisten in PoVs Reichweite mit diesem Item ins Log (auch Items unter der Weltstufe).</summary>
        public static void LogHolders(Player p, string sharedName)
        {
            Bind();
            if (broken || p == null) return;
            try
            {
                var list = mChests.Invoke(null, new object[] { p }) as List<Container>;
                var lines = new List<string>();
                Container open = null;
                if (InventoryGui.instance != null && InventoryGui.IsVisible())
                    open = AccessTools.Field(typeof(InventoryGui), "m_currentContainer").GetValue(InventoryGui.instance) as Container;
                if (list != null)
                    foreach (Container c in list)
                    {
                        if (c == null || c.GetInventory() == null) continue;
                        int n = 0, wl = int.MaxValue;
                        foreach (ItemDrop.ItemData it in c.GetInventory().GetAllItems())
                            if (it.m_shared.m_name == sharedName) { n += it.m_stack; wl = Math.Min(wl, it.m_worldLevel); }
                        if (n == 0) continue;
                        lines.Add(HolderLine(c.name, Vector3.Distance(p.transform.position, c.transform.position), n, Owner(c),
                            c.IsInUse(), c == open, wl, Game.m_worldLevel));
                    }
                PoVGemRowsPlugin.log.LogWarning("Kisten mit " + sharedName + ": " + (lines.Count == 0 ? "keine in Reichweite" : string.Join("; ", lines.ToArray())));
            }
            catch (Exception e)
            {
                Exception inner = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
                PoVGemRowsPlugin.log.LogWarning("Kisten (Log-Zeile): " + inner.Message);
            }
        }

        static void Bind()
        {
            if (bound) return;
            bound = true;
            Type ca = AccessTools.TypeByName("PassiveTree.CraftAttributes"), cv = AccessTools.TypeByName("PassiveTree.Conveniences");
            Type cr = AccessTools.TypeByName("PassiveTree.ChestRadius");
            try
            {
                if (ca != null) mAny = AccessTools.PropertyGetter(ca, "AnyChests");
                if (cv != null)
                {
                    mChests = AccessTools.Method(cv, "Chests", new[] { typeof(Player) });
                    mCount = AccessTools.Method(cv, "CountEverywhere", new[] { typeof(Player), typeof(string), typeof(List<Container>) });
                }
                if (cr != null)
                {
                    mStation = AccessTools.Method(cr, "StationOf", new[] { typeof(Player) });
                    mBuilding = AccessTools.Method(cr, "Building", new[] { typeof(Player) });
                    mReach = AccessTools.Method(cr, "ReachForContext", new[] { typeof(CraftingStation), typeof(bool) });
                }
            }
            catch (Exception e) { PoVGemRowsPlugin.log.LogWarning("Kisten (Freischalt-Kosten): " + e.Message); }
            if (mAny == null || mAny.ReturnType != typeof(bool) || mChests == null || mCount == null || mCount.ReturnType != typeof(int))
            {
                broken = true;
                PoVGemRowsPlugin.log.LogWarning("Kisten (Freischalt-Kosten): PoVs Kisten-Methoden fehlen (anderes Update?); Freischalt-Kosten nur aus der Tasche.");
            }
        }

        /// <summary>Postfix auf PoVs CraftAttributes.ChestsNow; nur auf Clients. Scheitert er, gilt nur die Tasche (kein Abbruch
        /// von Gem Rows). Rueckgabe: Zahl der Patches.</summary>
        public static int Install(Harmony h)
        {
            if (PoVGemRowsPlugin.Dedicated) return 0;
            MethodInfo now;
            try { now = FindChestsNow(); }
            catch (TypeLoadException)
            {
                // Offline (ohne Unity) laesst sich Player nicht laden (wie Migration.Install)
                if (!RowPatches.OfflineTest) throw;
                RowPatches.OfflineSkipped.Add("CraftAttributes.ChestsNow");
                return 0;
            }
            if (now == null || now.ReturnType != typeof(bool))
            {
                PoVGemRowsPlugin.log.LogWarning("Kisten (Freischalt-Kosten): PoVs ChestsNow fehlt (anderes Update?); Freischalt-Kosten nur aus der Tasche.");
                return 0;
            }
            try
            {
                h.Patch(now, null, new HarmonyMethod(AccessTools.Method(typeof(ChestDraw), "ChestsNowPostfix")));
                patched = true;
                return 1;
            }
            catch (Exception e)
            {
                if (RowPatches.OfflineTest) RowPatches.OfflineSkipped.Add("CraftAttributes.ChestsNow");
                else PoVGemRowsPlugin.log.LogWarning("Kisten (Freischalt-Kosten): Patch auf ChestsNow fehlgeschlagen, nur die Tasche: " + e.Message);
                return 0;
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static MethodInfo FindChestsNow()
        {
            Type ca = AccessTools.TypeByName("PassiveTree.CraftAttributes");
            return ca == null ? null : AccessTools.Method(ca, "ChestsNow", new[] { typeof(Player), typeof(bool?) });
        }

        static void ChestsNowPostfix(ref bool __result)
        {
            if (!consuming || __result) return;
            __result = ForceChests(consuming, AnyChests(), __result);
        }

        static bool AnyChests()
        {
            Bind();
            if (broken) return false;
            try { return (bool)mAny.Invoke(null, null); }
            catch (Exception e) { Fail(e); return false; }
        }

        /// <summary>true = der Charakter hat ein Kisten-Talent von PoV (AnyChests) und Gem Rows kann aus Kisten zahlen; dann
        /// zaehlen Kisten in Reichweite mit.</summary>
        public static bool On(Player p)
        {
            if (p == null || !patched) return false;
            return AnyChests();
        }

        /// <summary>Tasche plus Kisten in PoVs Reichweite (PoVs CountEverywhere).</summary>
        public static int Count(Player p, string name)
        {
            Bind();
            if (broken || p == null) return p == null ? 0 : p.GetInventory().CountItems(name);
            try { return (int)mCount.Invoke(null, new object[] { p, name, mChests.Invoke(null, new object[] { p }) }); }
            catch (Exception e) { Fail(e); return p.GetInventory().CountItems(name); }
        }

        /// <summary>Verbraucht wie beim Craften (Valheims ConsumeResources; mit PoVs Patch erst Tasche, dann Kisten).</summary>
        public static void Consume(Player p, List<KeyValuePair<ItemDrop, int>> items)
        {
            var reqs = new List<Piece.Requirement>();
            foreach (KeyValuePair<ItemDrop, int> it in items)
                if (it.Key != null && it.Value > 0) reqs.Add(new Piece.Requirement { m_resItem = it.Key, m_amount = it.Value, m_amountPerLevel = 0, m_recover = false });
            consuming = true;
            try { p.ConsumeResources(reqs.ToArray(), 1, -1, 1); }
            finally { consuming = false; }
        }

        /// <summary>Werkbank, Reichweite und Zahl der Kisten nach PoV (nur fuer das Log); unbekannt: false bzw. -1.</summary>
        public static void Where(Player p, out bool station, out float reach, out int chests)
        {
            station = false; reach = -1f; chests = -1;
            Bind();
            if (p == null) return;
            try
            {
                if (mStation != null && mBuilding != null && mReach != null)
                {
                    object st = mStation.Invoke(null, new object[] { p });
                    station = st as CraftingStation != null;
                    reach = (float)mReach.Invoke(null, new[] { st, mBuilding.Invoke(null, new object[] { p }) });
                }
                if (!broken)
                {
                    var list = mChests.Invoke(null, new object[] { p }) as List<Container>;
                    chests = list == null ? 0 : list.Count;
                }
            }
            catch (Exception e)
            {
                Exception inner = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
                PoVGemRowsPlugin.log.LogWarning("Kisten (Log-Zeile): " + inner.Message);
            }
        }

        static void Fail(Exception e)
        {
            broken = true;
            Exception inner = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
            PoVGemRowsPlugin.log.LogWarning("Kisten (Freischalt-Kosten) abgeschaltet, nur noch die Tasche: " + inner.GetType().Name + ": " + inner.Message);
        }
    }
}
