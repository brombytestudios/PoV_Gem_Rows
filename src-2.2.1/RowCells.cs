// PoV Gem Rows: 60 Reihen-Zellen statt PoVs 19 Hex-Zellen. Nachbarn einer Reihen-Zelle sind die anderen Zellen derselben
// Reihe. GemBoard.Cells ist static readonly und wird NICHT ersetzt (Mono bettet static-readonly-Referenzen in JIT-Code ein);
// GemBoard.Neighbours/Adjacent sind so klein, dass der JIT sie in Aufrufer einbaut (Prefixe greifen dort nicht).
// Darum bekommt jede PoV-Methode, die Cells liest oder Neighbours/Adjacent aufruft, einen Transpiler auf unsere Fassung;
// die Prefixe auf Neighbours/Adjacent bleiben fuer Aufrufe per Reflection.
// Koordinaten: q = Sockel, r = 100 + 3 x Reihe. So ist auch nach PoVs Hex-Rechnung keine Zelle einer anderen Reihe benachbart.
// Seit 2.0.0 (Entwurf A, Nutzer 05.12.2026): 8 Reihen zu 7 Sockeln (Haupt + 6 Supports), ab Start nur die Haupt-Sockel der
// Reihen 1-6 offen; dazu der Aura-Bereich: 6 Aura-Plaetze "ra0".."ra5" und 6 Support-Plaetze "rb0".."rb5", alle 12 sind
// untereinander Nachbarn (ein Support wirkt auf jede Aura dort). Was offen ist, spiegelt Unlocks in BoardState.Unlocked.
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
        public const int RowCount = 8, SlotCount = 7, OpenRows = 6, AuraCount = 6;
        public const int CellCount = RowCount * SlotCount + 2 * AuraCount;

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

        public static string AuraId(int k) { return "ra" + k; }
        public static string AuraSupportId(int k) { return "rb" + k; }

        /// <summary>Aura-Bereich: "ra0".."ra5" (Aura, support = false) und "rb0".."rb5" (Support, support = true).</summary>
        public static bool TryParseAura(string id, out bool support, out int k)
        {
            support = false; k = -1;
            if (id == null || id.Length != 3 || id[0] != 'r' || (id[1] != 'a' && id[1] != 'b')) return false;
            int n = id[2] - '0';
            if (n < 0 || n >= AuraCount) return false;
            support = id[1] == 'b'; k = n;
            return true;
        }

        public static bool IsAuraCell(string id) { bool s; int k; return TryParseAura(id, out s, out k); }

        /// <summary>Reihen- oder Aura-Zelle von Gem Rows.</summary>
        public static bool IsBoardCell(string id) { return IsRowCell(id) || IsAuraCell(id); }

        public static Array CellsNow() { return LegacyMode ? Pov.OriginalCells() : RowCellArray(); }

        static Array RowCellArray()
        {
            if (rowCells != null) return rowCells;
            Array a = Array.CreateInstance(Pov.CellType, CellCount);
            int i = 0;
            for (int r = 0; r < RowCount; r++)
                for (int s = 0; s < SlotCount; s++)
                {
                    object c = Pov.NewCell(Id(r, s), s, 100 + 3 * r, r < OpenRows && s == 0, false);
                    a.SetValue(c, i++);
                    byId[Id(r, s)] = c;
                }
            for (int side = 0; side < 2; side++)
                for (int k = 0; k < AuraCount; k++)
                {
                    string id = side == 0 ? AuraId(k) : AuraSupportId(k);
                    object c = Pov.NewCell(id, k, 100 + 3 * (RowCount + side), false, false);
                    a.SetValue(c, i++);
                    byId[id] = c;
                }
            rowCells = a;
            return a;
        }

        public static object RowCell(int row, int slot) { RowCellArray(); return byId[Id(row, slot)]; }
        public static object AuraCell(int k, bool support) { RowCellArray(); return byId[support ? AuraSupportId(k) : AuraId(k)]; }

        /// <summary>Ersatz fuer GemBoard.Neighbours: Reihen-Zellen -> gleiche Reihe, Aura-Zellen -> ganzer Aura-Bereich,
        /// sonst PoVs Original.</summary>
        public static object NeighboursOf(object c)
        {
            int row, slot;
            string id = Pov.CellId(c);
            bool aura = IsAuraCell(id);
            if (!aura && !TryParse(id, out row, out slot)) return Original(mNeighbours, c);
            IList list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(Pov.CellType));
            if (aura)
            {
                // 2.1.0: waehrend GemBoard.Resolve (Board aus AuraCost.Current) zaehlen Support-Platz und Aura-Platz nur als
                // Nachbarn, wenn die Ziele des Supports es erlauben (AuraLinks). Ausserhalb bleibt es die ganze Flaeche.
                object board = AuraCost.Current;
                bool mySupport; int myK;
                TryParseAura(id, out mySupport, out myK);
                for (int side = 0; side < 2; side++)
                    for (int k = 0; k < AuraCount; k++)
                    {
                        object n = AuraCell(k, side == 1);
                        if (Pov.CellId(n) == id) continue;
                        if (board != null && (side == 1) != mySupport && !AuraLinks.Linked(board, mySupport ? myK : k, mySupport ? k : myK)) continue;
                        list.Add(n);
                    }
                return list;
            }
            TryParse(id, out row, out slot);
            for (int s = 0; s < SlotCount; s++) if (s != slot) list.Add(RowCell(row, s));
            return list;
        }

        /// <summary>Ersatz fuer GemBoard.Adjacent.</summary>
        public static bool AdjacentOf(object a, object b)
        {
            string ia = Pov.CellId(a), ib = Pov.CellId(b);
            bool auraA = IsAuraCell(ia), auraB = IsAuraCell(ib);
            if (auraA || auraB)
            {
                if (!auraA || !auraB || ia == ib) return false;
                // 2.1.0: wie NeighboursOf - Paare Support/Aura nur, wenn die Ziele es erlauben (nur waehrend Resolve)
                object board = AuraCost.Current;
                bool supA, supB; int ka, kb;
                TryParseAura(ia, out supA, out ka);
                TryParseAura(ib, out supB, out kb);
                return board == null || supA == supB || AuraLinks.Linked(board, supA ? ka : kb, supA ? kb : ka);
            }
            int ra, sa, rb, sb;
            bool rowA = TryParse(ia, out ra, out sa), rowB = TryParse(ib, out rb, out sb);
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
            if (inOriginal || !IsBoardCell(Pov.CellId(c))) return true;
            __result = NeighboursOf(c);
            return false;
        }

        // Harmony: GemBoard.Adjacent(Cell a, Cell b)
        static bool AdjacentPrefix(object a, object b, ref bool __result)
        {
            if (inOriginal || (!IsBoardCell(Pov.CellId(a)) && !IsBoardCell(Pov.CellId(b)))) return true;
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
