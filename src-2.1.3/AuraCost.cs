// PoV Gem Rows 2.0.0: Eitr-Aufschlag im Aura-Bereich (Wunsch des Nutzers 05.12.2026: "fuer jede Aura die dort liegt, steigen
// die Eitr kosten um eine %zahl"). Reserve jeder Aura im Bereich x (1 + Pct x (n - 1)), n = eingeschaltete Auren dort
// (BoardState.On). Abgestimmt mit Gem Extensions 2.0.11: Postfix auf GemBoard.ReserveOf mit Priority.Low, also nach Gem
// Extensions' fester Reserve, Support-Aufschlaegen und Quiet Mind; die Support-Verbindungen zaehlen nach PoVs Regel.
// ReserveOf bekommt kein Board: ein Prefix auf GemBoard.Resolve merkt es sich, ein Finalizer vergisst es wieder.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace Senfdeckel.PoVGemRows
{
    public static class AuraCost
    {
        /// <summary>Aufschlag je weitere Aura (0,10 = 10 %); kommt aus der Config.</summary>
        public static float Pct = 0.10f;

        /// <summary>Board des laufenden GemBoard.Resolve (nur waehrend des Aufrufs).</summary>
        [ThreadStatic] public static object Current;

        public static float Factor(int onAuras, float pct)
        {
            if (onAuras <= 1 || pct <= 0f) return 1f;
            return 1f + pct * (onAuras - 1);
        }

        /// <summary>Eingeschaltete Auren im Aura-Bereich: Aura-Platz belegt und in BoardState.On.</summary>
        public static int CountOn(object board)
        {
            if (board == null) return 0;
            IDictionary cells = Pov.CellsOf(board);
            HashSet<string> on = Pov.OnOf(board);
            int n = 0;
            for (int k = 0; k < Rows.AuraCount; k++)
            {
                string id = Rows.AuraId(k);
                if (on.Contains(id) && cells.Contains(id) && cells[id] != null) n++;
            }
            return n;
        }

        // Harmony: GemBoard.ReserveOf(Node node, float eff, float fullEitr), Priority.Low
        public static void ReservePostfix(object __0, ref float __result)
        {
            object board = Current;
            if (board == null || __0 == null || __result <= 0f) return;
            bool support;
            int k;
            if (!Rows.TryParseAura(Pov.CellId(Pov.NodeCell(__0)), out support, out k) || support) return;
            __result *= Factor(CountOn(board), Pct);
        }

        // Harmony: GemBoard.Resolve(BoardState b, ...)
        static void ResolveBoardPrefix(object __0) { Current = __0; }
        static Exception ResolveBoardFinalizer(Exception __exception) { Current = null; return __exception; }

        public static int Install(Harmony h)
        {
            MethodInfo reserve = Pov.ReserveOfMethod;
            if (reserve == null) throw new Exception("GemBoard.ReserveOf(Node, float, float) fehlt");
            int n = 0;
            try
            {
                h.Patch(Pov.ResolveMethod, prefix: new HarmonyMethod(AccessTools.Method(typeof(AuraCost), "ResolveBoardPrefix")),
                    finalizer: new HarmonyMethod(AccessTools.Method(typeof(AuraCost), "ResolveBoardFinalizer")));
                n++;
                h.Patch(reserve, null, new HarmonyMethod(AccessTools.Method(typeof(AuraCost), "ReservePostfix")) { priority = Priority.Low });
                n++;
            }
            catch (Exception e)
            {
                if (!RowPatches.OfflineTest) throw new Exception("Aura-Aufschlag: Patch fehlgeschlagen", e);
                RowPatches.OfflineSkipped.Add("AuraCost");
            }
            return n;
        }
    }
}
