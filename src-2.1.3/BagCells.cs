// PoV Gem Rows 1.0.4: Gems in die Tasche ueber eine freie Zelle statt ueber Inventory.CanAddItem.
// Anlass (Spieltest 1.0.3, 04.12.2026): "No room in the bag", obwohl die Tasche freie Zellen hatte. PoV 7.0.2 ersetzt fuer
// die Spielertasche CanAddItem, GetEmptySlots und HaveEmptySlot (Gear.EquipRows/CanAdd, EmptySlots, HaveEmpty): frei ist dort
// "sichtbare Reihen x Breite minus Zahl der Items mit y < start" (UsedVisible). Das zaehlt Items, keine Zellen; liegen Items
// doppelt auf einer Zelle oder ausserhalb des Rasters, meldet PoV "voll" bei freien Zellen. Gem Rows sucht darum selbst eine
// freie Zelle in den sichtbaren Reihen (wie PoVs FindEmpty: unterste Reihe zuerst, links nach rechts) und legt den Gem genau
// dort ab. Die Reihen ab EquipRows.Visible sind PoVs Ausruestungszellen und bleiben tabu.
using System;
using System.Reflection;
using HarmonyLib;

namespace Senfdeckel.PoVGemRows
{
    public static class BagCells
    {
        /// <summary>Erste freie Zelle in den sichtbaren Reihen, unterste Reihe zuerst, darin links nach rechts; null = keine.</summary>
        public static int[] FirstFree(int width, int rows, Func<int, int, bool> taken)
        {
            for (int y = rows - 1; y >= 0; y--)
                for (int x = 0; x < width; x++)
                    if (!taken(x, y)) return new[] { x, y };
            return null;
        }

        public static int CountFree(int width, int rows, Func<int, int, bool> taken)
        {
            int n = 0;
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < width; x++)
                    if (!taken(x, y)) n++;
            return n;
        }

        // ---- Bindung an PoVs Ausruestungsreihen ----

        const string EquipRowsName = "PassiveTree.Gear.EquipRows";
        static bool bound, warned;
        static Type tEquipRows;
        static MethodInfo mOwns, mVisible;

        static void Bind()
        {
            if (bound) return;
            bound = true;
            tEquipRows = AccessTools.TypeByName(EquipRowsName);
            if (tEquipRows == null) return;
            mOwns = One(tEquipRows, "Owns", typeof(bool));
            mVisible = One(tEquipRows, "Visible", typeof(int));
        }

        static MethodInfo One(Type t, string name, Type ret)
        {
            foreach (MethodInfo m in t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                if (m.Name == name && m.ReturnType == ret && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType.Name == "Inventory")
                    return m;
            return null;
        }

        /// <summary>PoVs Ausruestungsreihen gefunden und vollstaendig gebunden.</summary>
        public static bool KnowsEquipRows { get { Bind(); return tEquipRows != null && mOwns != null && mVisible != null; } }

        /// <summary>null = PoVs Reihen-Bindung vollstaendig (oder PoV ohne Ausruestungsreihen); sonst was fehlt.</summary>
        public static string Missing()
        {
            Bind();
            if (tEquipRows == null) return null;
            if (mOwns == null && mVisible == null) return "EquipRows.Owns, EquipRows.Visible";
            if (mOwns == null) return "EquipRows.Owns";
            if (mVisible == null) return "EquipRows.Visible";
            return null;
        }

        /// <summary>Sichtbare Reihen der Tasche. Hat PoV Ausruestungsreihen, aber die Bindung fehlt: 0 (lieber "kein Platz"
        /// als ein Gem in einer Ausruestungszelle).</summary>
        public static int Rows(Inventory inv)
        {
            if (inv == null) return 0;
            Bind();
            if (tEquipRows == null) return inv.GetHeight();
            try
            {
                if (mOwns != null && mVisible != null)
                {
                    if (!(bool)mOwns.Invoke(null, new object[] { inv })) return inv.GetHeight();
                    return Math.Min(inv.GetHeight(), (int)mVisible.Invoke(null, new object[] { inv }));
                }
            }
            catch (Exception e) { Warn("Tasche: PoVs sichtbare Reihen nicht lesbar: " + e.Message); return 0; }
            Warn("Tasche: PoVs sichtbare Reihen nicht gefunden (" + Missing() + "), Gems bleiben im Gem-Inventar");
            return 0;
        }

        static void Warn(string msg)
        {
            if (warned) return;
            warned = true;
            if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogWarning(msg);
        }

        static bool Taken(Inventory inv, int x, int y) { return inv.GetItemAt(x, y) != null; }

        /// <summary>Legt das Item auf die erste freie sichtbare Zelle. false = keine frei oder Valheim lehnt ab.</summary>
        public static bool Put(Inventory inv, ItemDrop.ItemData item)
        {
            if (inv == null || item == null) return false;
            int[] c = FirstFree(inv.GetWidth(), Rows(inv), (x, y) => Taken(inv, x, y));
            return c != null && inv.AddItem(item, new Vector2i(c[0], c[1]));
        }

        public static int Free(Inventory inv)
        {
            return inv == null ? 0 : CountFree(inv.GetWidth(), Rows(inv), (x, y) => Taken(inv, x, y));
        }
    }
}
