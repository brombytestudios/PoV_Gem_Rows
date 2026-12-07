// PoV Gem Rows: legt alle Harmony-Patches an. Jede Aufgabe des Bauplans haengt ihre Patches hier ein.
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace Senfdeckel.PoVGemRows
{
    public static class RowPatches
    {
        /// <summary>Nur der Offline-Test setzt das: Methoden, die ausserhalb von Unity nicht kompilieren (Spieltypen), werden
        /// uebersprungen und in OfflineSkipped gesammelt. Im Spiel fuehrt jeder Fehler zum Abbruch.</summary>
        public static bool OfflineTest;
        public static readonly List<string> OfflineSkipped = new List<string>();

        /// <summary>Legt die Patches an und gibt ihre Zahl zurueck. Auf dem dedizierten Server werden sie nur angelegt
        /// (Pruefung, ob die Ziele passen); was einen Spieler oder ein Fenster braucht, laeuft dort nie.</summary>
        public static int Install(Harmony h, bool dedicated)
        {
            PoVGemRowsPlugin.Dedicated = dedicated;
            int n = 0;
            n += Rows.Install(h);
            n += RowRules.Install(h);
            n += AuraCost.Install(h);
            n += Migration.Install(h);
            n += DpsMeter.Install(h);
            n += RowPanel.Install(h);
            n += ChestDraw.Install(h);
            n += HotbarBind.Install(h);   // 2.0.5: nur Diagnose zu PoVs Hotbar-Binds (PoV 7.1.1+), nie Abbruch
            n += RowHints.Install(h);     // 2.1.3: Tooltip-Zeilen (Rechtsklick, Skills auf einer anderen Taste), nie Abbruch
            n += Lesson.Install(h);       // 2.1.3: PoVs erste Gem-Lektion (zwei Plaetze im Aura-Bereich), nie Abbruch
            return n;
        }

        /// <summary>Alles oder nichts: scheitert ein Patch, werden alle Patches dieses Plugins wieder entfernt (PoVs Hex-Board
        /// bleibt dann unveraendert). Rueckgabe: Zahl der Patches oder -1.</summary>
        public static int InstallSafe(Harmony h, bool dedicated, out Exception error)
        {
            error = null;
            try { return Install(h, dedicated); }
            catch (Exception e)
            {
                error = e;
                Exception u = UnpatchOwn(h);
                if (u != null) error = new AggregateException(e, u);
                Pov.ResetCellCache();
                return -1;
            }
        }

        /// <summary>Entfernt nur die Patches dieses Besitzers, Methode fuer Methode (HarmonyX-UnpatchSelf entfernt nach Patch-Methode,
        /// also auch fremde Patches mit derselben Methode, und bricht beim ersten Fehler ab). Rueckgabe: erster Fehler oder null.</summary>
        static Exception UnpatchOwn(Harmony h)
        {
            Exception first = null;
            foreach (MethodBase m in new List<MethodBase>(h.GetPatchedMethods()))
            {
                try { h.Unpatch(m, HarmonyPatchType.All, h.Id); }
                catch (Exception e) { if (first == null) first = e; }
            }
            return first;
        }

        /// <summary>Ein Patch. Fehlt das Ziel oder scheitert er, wirft das im Spiel (Install bricht ab); im Offline-Test wird
        /// er uebersprungen und vermerkt.</summary>
        public static bool Patch(Harmony h, MethodBase target, MethodInfo prefix, MethodInfo postfix, MethodInfo transpiler)
        {
            if (target == null) throw new Exception("Patch-Ziel fehlt (" + (prefix ?? postfix ?? transpiler) + ")");
            try
            {
                h.Patch(target, prefix == null ? null : new HarmonyMethod(prefix), postfix == null ? null : new HarmonyMethod(postfix),
                    transpiler == null ? null : new HarmonyMethod(transpiler));
                return true;
            }
            catch (Exception e)
            {
                string name = target.DeclaringType.FullName + "." + target.Name;
                if (!OfflineTest) throw new Exception("Patch auf " + name + " fehlgeschlagen", e);
                OfflineSkipped.Add(name);
                return false;
            }
        }
    }
}
