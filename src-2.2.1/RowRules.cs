// PoV Gem Rows: Sockel-Regeln der Reihen (Entwurf Abschnitt 4) und Kapazitaet aus.
// Sockel 0 = Haupt-Gem (Technik, Aura, Effekt, verliehen; kein Support, kein Trigger).
// Sockel 1-5: Supports immer; ein Trigger nur neben einem Effekt; Curse Cast nur neben einem Fluch; Flueche nur neben
// Circle of Malice. Seit 2.0.0: Auren nur im Aura-Bereich (ra0-5), dort Supports nur in rb0-5; Circle of Malice darf als Haupt-Gem
// in eine Reihe. Hoechstens ein Werfer (Trigger oder Curse Cast) je Reihe, ausser Curse Cast + Meta-Trigger. Ohne Haupt-Gem ist jeder dieser Sockel-Gems
// erlaubt (man baut die Reihe Schritt fuer Schritt).
using System.Collections;
using HarmonyLib;

namespace Senfdeckel.PoVGemRows
{
    public static class RowRules
    {
        public const string Main = "gemrows.refuse.main", Socket = "gemrows.refuse.socket", Trigger = "gemrows.refuse.trigger",
            CurseCast = "gemrows.refuse.cursecast", Curse = "gemrows.refuse.curse", Caster = "gemrows.refuse.caster",
            AuraMain = "gemrows.refuse.aura-main", AuraSlot = "gemrows.refuse.aura-slot", AuraSupport = "gemrows.refuse.aura-support";

        public static string Text(string key)
        {
            switch (key)
            {
                case Main: return Pov.L(key, "This socket takes the row's main gem: no support or trigger");
                case Socket: return Pov.L(key, "This socket takes supports only");
                case Trigger: return Pov.L(key, "A trigger needs an effect as the row's main gem");
                case CurseCast: return Pov.L(key, "Curse Cast here needs a curse as the row's main gem");
                case Curse: return Pov.L(key, "Curses go beside Circle of Malice only");
                case Caster: return Pov.L(key, "A row takes one trigger or Curse Cast (Curse Cast may add one meta trigger)");
                case AuraMain: return Pov.L(key, "Auras go to the aura area below the rows");
                case AuraSlot: return Pov.L(key, "This place takes an aura only");
                case AuraSupport: return Pov.L(key, "This place takes a support for the auras only");
                default: return key;
            }
        }

        /// <summary>Werfer einer Reihe. Erlaubt ist einer (Trigger oder Curse Cast) - oder genau Curse Cast plus ein
        /// Meta-Trigger, der ihn ausloest (Entscheidung des Nutzers 04.12.).</summary>
        public class Casters
        {
            public int CurseCast, Trigger, MetaTrigger;
            public bool TooMany
            {
                get { return CurseCast + Trigger > 1 && !(CurseCast == 1 && Trigger == 1 && MetaTrigger == 1); }
            }
        }

        /// <summary>null = erlaubt, sonst der Schluessel der ersten verletzten Regel (Text ueber Text()).</summary>
        public static string Check(IDictionary cells)
        {
            foreach (DictionaryEntry e in cells) if (RowPanel.IsStash(e.Key as string)) return Socket;   // Gem-Inventar-Plaetze sind nie Board-Zellen
            for (int r = 0; r < Rows.RowCount; r++)
            {
                object main = DefAt(cells, Rows.Id(r, 0));
                if (main != null)
                {
                    int role = Pov.RoleOf(main);
                    if (role == Pov.RoleSupport || role == Pov.RoleTrigger) return Main;
                    if (role == Pov.RoleAura && !Pov.Malice(main)) return AuraMain;   // 2.0.0: Auren in den Aura-Bereich
                }
                var casters = new Casters();
                for (int s = 1; s < Rows.SlotCount; s++)
                {
                    object d = DefAt(cells, Rows.Id(r, s));
                    if (d == null) continue;
                    string why = SocketWhy(main, d, casters);
                    if (why != null) return why;
                }
                if (casters.TooMany) return Caster;
            }
            for (int k = 0; k < Rows.AuraCount; k++)
            {
                object a = DefAt(cells, Rows.AuraId(k));
                if (a != null && Pov.RoleOf(a) != Pov.RoleAura) return AuraSlot;
                object s = DefAt(cells, Rows.AuraSupportId(k));
                if (s != null && Pov.RoleOf(s) != Pov.RoleSupport) return AuraSupport;
            }
            return null;
        }

        /// <summary>Regel fuer einen Sockel-Gem d neben dem Haupt-Gem main; zaehlt Werfer in casters mit.</summary>
        internal static string SocketWhy(object main, object d, Casters casters)
        {
            int role = Pov.RoleOf(d);
            if (role == Pov.RoleSupport) return null;
            // Curse Cast: PoV 7.0.1 setzt ihn nachtraeglich auf Rolle Effekt (mit CurseHost); darum das Flag vor der Rolle pruefen.
            if (Pov.CurseHost(d))
            {
                casters.CurseCast++;
                return main == null || Pov.IsCurse(main) ? null : CurseCast;
            }
            if (role == Pov.RoleTrigger)
            {
                casters.Trigger++;
                if (Pov.Meta(d)) casters.MetaTrigger++;
                return main == null || Pov.RoleOf(main) == Pov.RoleEffect ? null : Trigger;
            }
            if (role == Pov.RoleEffect && Pov.IsCurse(d)) return main == null || Pov.Malice(main) ? null : Curse;
            return Socket;
        }

        static object DefAt(IDictionary cells, string id) { return cells.Contains(id) ? Pov.DefOf(cells[id]) : null; }

        // Harmony: GemBoard.Resolve(BoardState b, float capacity, ...) - Kapazitaet gibt es bei den Reihen nicht.
        static void ResolvePrefix(ref float capacity) { capacity = float.PositiveInfinity; }

        // Harmony: GemPlayer.Validate(BoardState now, BoardState next)
        /// <summary>null = Board darf sich aendern; sonst der Grund (Umzug in dieser Sitzung gescheitert).</summary>
        public static string Blocked()
        {
            return Migration.SaveBlocked
                ? Pov.L("gemrows.refuse.broken", "The skill board could not be rebuilt; it is locked until the next start")
                : null;
        }

        static void ValidatePostfix(object __0, object next, ref string __result)
        {
            if (__result != null || next == null) return;
            string blocked = Blocked();
            if (blocked != null) { __result = Pov.Refuse(blocked); return; }
            string key = Check(Pov.CellsOf(next));
            if (key != null) { __result = Pov.Refuse(Text(key)); return; }
            // 2.1.3: die zwei Plaetze der ersten Gem-Lektion nehmen vor dem ersten Spalten-Schritt nur die Lektions-Gems
            string lesson = Lesson.Why(__0, next);
            if (lesson != null) __result = Pov.Refuse(lesson);
        }

        public static int Install(Harmony h)
        {
            int n = 0;
            if (RowPatches.Patch(h, Pov.ResolveMethod, AccessTools.Method(typeof(RowRules), "ResolvePrefix"), null, null)) n++;
            if (RowPatches.Patch(h, Pov.M(Pov.GemPlayerType, "Validate"), null, AccessTools.Method(typeof(RowRules), "ValidatePostfix"), null)) n++;
            return n;
        }
    }
}
