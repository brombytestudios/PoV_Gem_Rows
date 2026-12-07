// 2.0.2 (Spieltest 2.0.1, Hauptchat 05.12.2026): ausgeruesteter Rucksack von AdventureBackpacks (Vapok) als Ziel, wenn die
// Tasche voll ist (Chisel beim Zuruecklegen). Nur ueber die oeffentliche API ABAPI.TryGetEquippedBackpackInventory, per
// Reflection und erst bei Bedarf gesucht; AdventureBackpacks speichert den Rucksack selbst bei jeder Aenderung
// (InventoryChangedPatch -> BackpackComponent.Save). Ohne die Mod: null.
using System;
using System.Reflection;
using HarmonyLib;

namespace Senfdeckel.PoVGemRows
{
    public static class Backpack
    {
        public const string ApiType = "AdventureBackpacks.API.ABAPI", ApiMethod = "TryGetEquippedBackpackInventory";

        static bool looked;
        static MethodInfo mTry;

        /// <summary>Inventar des ausgeruesteten Rucksacks; null = keiner, Mod fehlt oder Fehler.</summary>
        public static Inventory Equipped(Player p)
        {
            if (p == null) return null;
            if (!looked)
            {
                looked = true;
                Type ab = AccessTools.TypeByName(ApiType);
                if (ab != null) mTry = AccessTools.Method(ab, ApiMethod, new[] { typeof(Player), typeof(Inventory).MakeByRefType() });
                if (mTry != null && mTry.ReturnType != typeof(bool)) mTry = null;
            }
            if (mTry == null) return null;
            try
            {
                object[] args = { p, null };
                return (bool)mTry.Invoke(null, args) ? args[1] as Inventory : null;
            }
            catch (Exception e)
            {
                mTry = null;
                Exception inner = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
                PoVGemRowsPlugin.log.LogWarning("Rucksack (AdventureBackpacks) nicht nutzbar: " + inner.Message);
                return null;
            }
        }
    }
}
