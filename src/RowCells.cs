// PoV Gem Rows: 60 Reihen-Zellen statt PoVs 19 Hex-Zellen. Nachbarn einer Reihen-Zelle sind die anderen Zellen derselben
// Reihe. GemBoard.Cells ist static readonly und wird NICHT ersetzt (Mono bettet static-readonly-Referenzen in JIT-Code ein);
// GemBoard.Neighbours/Adjacent sind so klein, dass der JIT sie in Aufrufer einbaut (Prefixe greifen dort nicht).
// Darum bekommt jede PoV-Methode, die Cells liest oder Neighbours/Adjacent aufruft, einen Transpiler auf unsere Fassung;
// die Prefixe auf Neighbours/Adjacent bleiben fuer Aufrufe per Reflection.
// Koordinaten: q = Sockel, r = 100 + 3 x Reihe. So ist auch nach PoVs Hex-Rechnung keine Zelle einer anderen Reihe benachbart.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace Senfdeckel.PoVGemRows
{
    public static class Rows
    {
        public const int RowCount = 10, SlotCount = 6, OpenRows = 3;

        /// <summary>Nur waehrend des Umzugs: CellsNow() liefert PoVs Original-Hex-Zellen.</summary>
        public static bool LegacyMode;

        static Array rowCells;
        static readonly Dictionary<string, object> byId = new Dictionary<string, object>();
        static FieldInfo fCells;
        static MethodInfo mNeighbours, mAdjacent;
        static Type enumCells;

        public static string Id(int row, int slot) { return "r" + row + "s" + slot; }

        public static bool TryParse(string id, out int row, out int slot)
        {
            row = slot = -1;
            if (id == null || id.Length != 4 || id[0] != 'r' || id[2] != 's') return false;
            int r = id[1] - '0', s = id[3] - '0';
            if (r < 0 || r >= RowCount || s < 0 || s >= SlotCount) return false;
            row = r; slot = s;
            return true;
        }

        public static bool IsRowCell(string id) { int r, s; return TryParse(id, out r, out s); }

        public static Array CellsNow() { return LegacyMode ? Pov.OriginalCells() : RowCellArray(); }

        static Array RowCellArray()
        {
            if (rowCells != null) return rowCells;
            Array a = Array.CreateInstance(Pov.CellType, RowCount * SlotCount);
            for (int r = 0; r < RowCount; r++)
                for (int s = 0; s < SlotCount; s++)
                {
                    object c = Pov.NewCell(Id(r, s), s, 100 + 3 * r, r < OpenRows, false);
                    a.SetValue(c, r * SlotCount + s);
                    byId[Id(r, s)] = c;
                }
            rowCells = a;
            return a;
        }

        public static object RowCell(int row, int slot) { RowCellArray(); return byId[Id(row, slot)]; }

        /// <summary>Ersatz fuer GemBoard.Neighbours: Reihen-Zellen -> gleiche Reihe, sonst PoVs Original.</summary>
        public static object NeighboursOf(object c)
        {
            int row, slot;
            if (!TryParse(Pov.CellId(c), out row, out slot)) return Original(mNeighbours, c);
            IList list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(Pov.CellType));
            for (int s = 0; s < SlotCount; s++) if (s != slot) list.Add(RowCell(row, s));
            return list;
        }

        /// <summary>Ersatz fuer GemBoard.Adjacent.</summary>
        public static bool AdjacentOf(object a, object b)
        {
            int ra, sa, rb, sb;
            bool rowA = TryParse(Pov.CellId(a), out ra, out sa), rowB = TryParse(Pov.CellId(b), out rb, out sb);
            if (!rowA && !rowB) return (bool)Original(mAdjacent, a, b);
            return rowA && rowB && ra == rb && sa != sb;
        }

        // Originale ohne unsere Prefixe aufrufen (Alt-Zellen beim Umzug)
        [ThreadStatic] static bool inOriginal;
        static object Original(MethodInfo m, params object[] args)
        {
            inOriginal = true;
            try { return m.Invoke(null, args); }
            finally { inOriginal = false; }
        }

        public static IEnumerable<CodeInstruction> RowsTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo now = AccessTools.Method(typeof(Rows), "CellsNow");
            MethodInfo nb = AccessTools.Method(typeof(Rows), "NeighboursOf");
            MethodInfo adj = AccessTools.Method(typeof(Rows), "AdjacentOf");
            foreach (CodeInstruction ci in instructions)
            {
                if (ci.opcode == OpCodes.Ldsfld && Equals(ci.operand, fCells))
                {
                    yield return Moved(ci, new CodeInstruction(OpCodes.Call, now));
                    yield return new CodeInstruction(OpCodes.Castclass, Pov.CellArrayType);
                }
                else if ((ci.opcode == OpCodes.Call || ci.opcode == OpCodes.Callvirt) && Equals(ci.operand, mNeighbours))
                {
                    yield return Moved(ci, new CodeInstruction(OpCodes.Call, nb));
                    yield return new CodeInstruction(OpCodes.Castclass, enumCells);
                }
                else if ((ci.opcode == OpCodes.Call || ci.opcode == OpCodes.Callvirt) && Equals(ci.operand, mAdjacent))
                    yield return Moved(ci, new CodeInstruction(OpCodes.Call, adj));
                else yield return ci;
            }
        }

        static CodeInstruction Moved(CodeInstruction from, CodeInstruction to)
        {
            to.labels.AddRange(from.labels);
            to.blocks.AddRange(from.blocks);
            return to;
        }

        /// <summary>Alle PoV-Methoden, die GemBoard.Cells lesen oder Neighbours/Adjacent aufrufen; ohne SelfTest,
        /// GemBoard..cctor, GemBoard.Build und Neighbours/Adjacent selbst.</summary>
        public static List<MethodBase> FindReaders()
        {
            var pats = new List<byte[]>
            {
                Pattern(0x7E, fCells.MetadataToken),
                Pattern(0x28, mNeighbours.MetadataToken), Pattern(0x6F, mNeighbours.MetadataToken),
                Pattern(0x28, mAdjacent.MetadataToken), Pattern(0x6F, mAdjacent.MetadataToken)
            };
            var found = new List<MethodBase>();
            Type[] types;
            try { types = Pov.GemBoardType.Assembly.GetTypes(); }
            catch (ReflectionTypeLoadException e) { types = e.Types; }
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (Type t in types)
            {
                if (t == null || t.FullName == null || t.FullName.StartsWith("PassiveTree.SelfTest", StringComparison.Ordinal)) continue;
                var methods = new List<MethodBase>();
                try { methods.AddRange(t.GetMethods(all)); methods.AddRange(t.GetConstructors(all)); }
                catch (Exception) { continue; }
                foreach (MethodBase m in methods)
                {
                    if (t == Pov.GemBoardType && (m.Name == ".cctor" || m.Name == "Build" || m.Name == "Neighbours" || m.Name == "Adjacent")) continue;
                    byte[] il;
                    try { MethodBody body = m.GetMethodBody(); il = body == null ? null : body.GetILAsByteArray(); }
                    catch (Exception) { continue; }
                    if (il == null) continue;
                    foreach (byte[] p in pats) if (Contains(il, p)) { found.Add(m); break; }
                }
            }
            return found;
        }

        static byte[] Pattern(byte op, int token) { return new[] { op, (byte)token, (byte)(token >> 8), (byte)(token >> 16), (byte)(token >> 24) }; }

        static bool Contains(byte[] il, byte[] pat)
        {
            for (int i = 0; i + pat.Length <= il.Length; i++)
            {
                if (il[i] != pat[0]) continue;
                int k = 1;
                while (k < pat.Length && il[i + k] == pat[k]) k++;
                if (k == pat.Length) return true;
            }
            return false;
        }

        // Harmony: GemBoard.Neighbours(Cell c) fuer Aufrufe, die nicht transpiliert sind (Reflection, andere Mods)
        static bool NeighboursPrefix(object c, ref object __result)
        {
            if (inOriginal || !IsRowCell(Pov.CellId(c))) return true;
            __result = NeighboursOf(c);
            return false;
        }

        // Harmony: GemBoard.Adjacent(Cell a, Cell b)
        static bool AdjacentPrefix(object a, object b, ref bool __result)
        {
            if (inOriginal || (!IsRowCell(Pov.CellId(a)) && !IsRowCell(Pov.CellId(b)))) return true;
            __result = AdjacentOf(a, b);
            return false;
        }

        public static int Install(Harmony h)
        {
            var watch = Stopwatch.StartNew();
            fCells = AccessTools.Field(Pov.GemBoardType, "Cells");
            mNeighbours = AccessTools.Method(Pov.GemBoardType, "Neighbours");
            mAdjacent = AccessTools.Method(Pov.GemBoardType, "Adjacent");
            enumCells = typeof(IEnumerable<>).MakeGenericType(Pov.CellType);
            List<MethodBase> readers = FindReaders();
            var t = new HarmonyMethod(AccessTools.Method(typeof(Rows), "RowsTranspiler"));
            int n = 0;
            var names = new List<string>();
            foreach (MethodBase m in readers)
            {
                string name = m.DeclaringType.FullName + "." + m.Name;
                try { h.Patch(m, null, null, t); n++; names.Add(m.DeclaringType.Name + "." + m.Name); }
                catch (Exception e)
                {
                    if (!RowPatches.OfflineTest) throw new Exception("Transpiler auf " + name + " fehlgeschlagen", e);
                    RowPatches.OfflineSkipped.Add(name);
                }
            }
            h.Patch(mNeighbours, new HarmonyMethod(AccessTools.Method(typeof(Rows), "NeighboursPrefix")));
            h.Patch(mAdjacent, new HarmonyMethod(AccessTools.Method(typeof(Rows), "AdjacentPrefix")));
            n += 2;
            Pov.ResetCellCache();
            PoVGemRowsPlugin.log.LogInfo("Reihen-Zellen: " + readers.Count + " PoV-Methoden umgeleitet (" + string.Join(", ", names.ToArray()) +
                "), Suche " + watch.ElapsedMilliseconds + " ms");
            return n;
        }
    }
}
