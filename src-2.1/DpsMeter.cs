// PoV Gem Rows: DPS je Reihe im letzten Kampf (Entwurf Abschnitt 5). Ein Kampf endet nach DpsFightGap (5 s) ohne Treffer,
// wie PoVs CombatMeter. Nur Anzeige, nur lokal, nichts gespeichert. Ohne zuordenbare Treffer steht "–".
using System;
using System.Collections.Generic;
using System.Reflection;

namespace Senfdeckel.PoVGemRows
{
    public class FightLog
    {
        public class RowStats { public float Total; public int Hits; }

        class Fight
        {
            public float Start, Last, OtherGem, OtherRest, OtherWeapon;
            public int OtherGemHits, OtherRestHits, OtherWeaponHits;
            public readonly Dictionary<int, RowStats> Rows = new Dictionary<int, RowStats>();
            public float Duration { get { return Math.Max(1f, Last - Start); } }
            public float RowsTotal { get { float t = 0f; foreach (RowStats s in Rows.Values) t += s.Total; return t; } }
        }

        public float Gap = 5f;
        Fight current, last;
        /// <summary>Zahl der beendeten Kaempfe (fuer die Zusammenfassung im Log, je Kampf einmal).</summary>
        public int Ended;

        void Begin(float now)
        {
            Tick(now);
            if (current == null) current = new Fight { Start = now, Last = now };
            current.Last = Math.Max(current.Last, now);
        }

        public void Hit(int row, float damage, float now)
        {
            if (damage <= 0f || row < 0) return;
            Tick(now);
            if (current == null) current = new Fight { Start = now, Last = now };
            current.Last = Math.Max(current.Last, now);
            RowStats s;
            if (!current.Rows.TryGetValue(row, out s)) current.Rows[row] = s = new RowStats();
            s.Total += damage;
            s.Hits++;
        }

        /// <summary>Treffer des Spielers ohne Reihe (Nahkampf, Diener ...): startet bzw. verlaengert den Kampf wie in PoVs
        /// CombatMeter, zaehlt aber fuer keine Reihe.</summary>
        public void Touch(float now)
        {
            Tick(now);
            if (current == null) current = new Fight { Start = now, Last = now };
            current.Last = Math.Max(current.Last, now);
        }

        /// <summary>Beendet den laufenden Kampf nach Gap Sekunden ohne Treffer; er wird zum letzten Kampf.</summary>
        public void Tick(float now)
        {
            if (current != null && now - current.Last > Gap) { last = current; current = null; Ended++; }
        }

        Fight Shown { get { return current ?? last; } }

        /// <summary>DPS der Reihe im laufenden Kampf, sonst im letzten; null ohne Treffer dieser Reihe.</summary>
        public float? Dps(int row)
        {
            Fight f = Shown;
            RowStats s;
            if (f == null || !f.Rows.TryGetValue(row, out s)) return null;
            return s.Total / f.Duration;
        }

        public RowStats Stats(int row)
        {
            Fight f = Shown;
            RowStats s;
            return f != null && f.Rows.TryGetValue(row, out s) ? s : null;
        }

        /// <summary>Treffer des Spielers ohne Reihe (1.0.3): zaehlt fuer die Gesamt-DPS. gemHit: PoV meldete einen Gem-Treffer
        /// (HitContext), der keiner Reihe zuzuordnen war (fuer die Zusammenfassung im Log).</summary>
        public void Other(float damage, bool gemHit, float now) { Other(damage, gemHit ? DpsMeter.KindGem : DpsMeter.KindRest, now); }

        /// <summary>kind: DpsMeter.KindGem / KindWeapon / KindRest. Waffentreffer ohne Angriffs-Gem gehoeren zu "andere"
        /// (nur Gesamt-DPS) und werden fuer die Log-Zeile zusaetzlich gezaehlt (1.0.4).</summary>
        public void Other(float damage, int kind, float now)
        {
            if (damage <= 0f) { Touch(now); return; }
            Begin(now);
            if (kind == DpsMeter.KindGem) { current.OtherGem += damage; current.OtherGemHits++; return; }
            current.OtherRest += damage;
            current.OtherRestHits++;
            if (kind == DpsMeter.KindWeapon) { current.OtherWeapon += damage; current.OtherWeaponHits++; }
        }

        /// <summary>Alle Treffer des Spielers im laufenden bzw. letzten Kampf je Sekunde; null ohne Kampf oder Schaden.</summary>
        public float? TotalDps
        {
            get
            {
                Fight f = Shown;
                if (f == null) return null;
                float t = f.RowsTotal + f.OtherGem + f.OtherRest;
                return t > 0f ? t / f.Duration : (float?)null;
            }
        }

        /// <summary>Nur die Treffer, die einer Reihe zugeordnet wurden, je Sekunde; null ohne Kampf.</summary>
        public float? RowsDps { get { Fight f = Shown; return f == null ? (float?)null : f.RowsTotal / f.Duration; } }

        /// <summary>Eine Zeile fuers Log ueber den letzten beendeten Kampf; null ohne.</summary>
        public string Summary()
        {
            Fight f = last;
            if (f == null) return null;
            var ic = System.Globalization.CultureInfo.InvariantCulture;
            var rows = new List<string>();
            var keys = new List<int>(f.Rows.Keys);
            keys.Sort();
            foreach (int r in keys) rows.Add("Reihe " + (r + 1) + ": " + Amount(f.Rows[r].Total) + " (" + f.Rows[r].Hits + " Treffer)");
            float all = f.RowsTotal + f.OtherGem + f.OtherRest;
            return "Kampf " + f.Duration.ToString("0.0", ic) + " s, " + Amount(all) + " Schaden; Reihen "
                + Amount(f.RowsTotal) + (rows.Count > 0 ? " [" + string.Join(", ", rows.ToArray()) + "]" : "")
                + "; Gem-Treffer ohne Reihe " + Amount(f.OtherGem) + " (" + f.OtherGemHits + ")"
                + "; andere " + Amount(f.OtherRest) + " (" + f.OtherRestHits
                + (f.OtherWeaponHits > 0 ? "; Waffe ohne Gem " + Amount(f.OtherWeapon) + " (" + f.OtherWeaponHits + ")" : "") + ")";
        }

        /// <summary>Zahl fuer Log und Fenster: 0 bleibt "0", unter 10 mit einer Nachkommastelle (sonst sah 0,4 wie 0 aus,
        /// Spieltest 04.12.), sonst ganz.</summary>
        public static string Amount(float v)
        {
            var ic = System.Globalization.CultureInfo.InvariantCulture;
            if (v <= 0f) return "0";
            return v < 9.95f ? v.ToString("0.0", ic) : Math.Round(v).ToString("0", ic);
        }

        public float Duration { get { Fight f = Shown; return f == null ? 0f : f.Duration; } }

        public bool Running { get { return current != null; } }
    }

    public static class DpsMeter
    {
        public static readonly FightLog Log = new FightLog();

        public static string Format(float? dps)
        {
            return dps.HasValue ? "DPS " + FightLog.Amount(dps.Value) : "–";
        }

        /// <summary>Ein Treffer des Spielers: mit Reihe zur Reihe, sonst in die Gesamt-DPS (Nahkampf, Gem-Treffer ohne Reihe).</summary>
        public static void Count(FightLog log, int row, float damage, bool gemHit, float now)
        {
            Count(log, row, damage, gemHit ? KindGem : KindRest, now);
        }

        /// <summary>Einordnung eines Treffers ohne Reihe: Gem-Treffer laut PoV, Waffenschlag ohne Angriffs-Gem, sonst.</summary>
        public const int KindRest = 0, KindGem = 1, KindWeapon = 2;

        /// <summary>Was gerade laeuft: Reihe (-1 = keine) und ob es ein Waffenschlag des Spielers ist.</summary>
        public struct Swing { public int Row; public bool Weapon; }

        public static void Count(FightLog log, int row, float damage, int kind, float now)
        {
            if (row >= 0 && damage > 0f) log.Hit(row, damage, now);
            else log.Other(damage, kind, now);
        }

        static Swing State() { return new Swing { Row = current, Weapon = weapon }; }

        /// <summary>Waffenschlag beginnt (Attack.OnAttackTrigger, 1.0.4). Nur Schlaege des lokalen Spielers zaehlen; node ist
        /// der Angriffs-Gem des Schlags (GemTechniques.NodeOfAttack), null = normaler Schlag. Gibt den alten Stand zurueck.</summary>
        public static Swing AttackBegin(bool mine, object node)
        {
            Swing prev = State();
            if (!mine) return prev;
            current = RowOfNode(node);
            weapon = true;
            return prev;
        }

        public static void SwingEnd(Swing prev) { current = prev.Row; weapon = prev.Weapon; }

        /// <summary>Reihe eines Treffers: markierte HitData, sonst was gerade laeuft; -1 = keine.</summary>
        public static int RowFor(object hit) { int r = RowOf(hit); return r >= 0 ? r : current; }

        public static bool WeaponNow { get { return weapon; } }

        /// <summary>Projektil entsteht (Projectile.Setup): traegt Reihe und "Waffe" des laufenden Schlags bis zum Einschlag.</summary>
        public static void Shot(object projectile)
        {
            if (projectile == null || (current < 0 && !weapon)) return;
            rowOf.Remove(projectile);
            rowOf.Add(projectile, new Box { Row = current, Weapon = weapon });
        }

        /// <summary>Projektil schlaegt ein (Projectile.OnHit): seine Markierung gilt waehrend des Treffers.</summary>
        public static Swing ShotHitBegin(object projectile)
        {
            Swing prev = State();
            Box b;
            if (projectile != null && rowOf.TryGetValue(projectile, out b))
            {
                if (b.Row >= 0) current = b.Row;
                weapon = b.Weapon;
            }
            return prev;
        }

        static MethodInfo mMadeBy, mNodeOfAttack;
        static FieldInfo fAttackChar, fAttackWeapon;
        static bool attackBound, attackWarned;

        static void BindAttack()
        {
            if (attackBound) return;
            attackBound = true;
            Type alt = HarmonyLib.AccessTools.TypeByName("PassiveTree.AltAttacks");
            Type tech = HarmonyLib.AccessTools.TypeByName("PassiveTree.Gems.GemTechniques");
            mMadeBy = alt == null ? null : HarmonyLib.AccessTools.Method(alt, "MadeBy");
            mNodeOfAttack = tech == null ? null : HarmonyLib.AccessTools.Method(tech, "NodeOfAttack");
        }

        /// <summary>null = PoVs Zuordnung Angriff -> Angriffs-Gem gefunden, sonst die fehlenden Teile.</summary>
        public static string AttackMissing()
        {
            BindAttack();
            var miss = new List<string>();
            if (mMadeBy == null || mMadeBy.ReturnType.Name != "Provider") miss.Add("AltAttacks.MadeBy");
            if (mNodeOfAttack == null || mNodeOfAttack.ReturnType != Pov.NodeType) miss.Add("GemTechniques.NodeOfAttack");
            return miss.Count == 0 ? null : string.Join(", ", miss.ToArray());
        }

        /// <summary>Zusammenfassung des letzten Kampfs, einmal je beendetem Kampf; sonst null.</summary>
        public static string TakeSummary(FightLog log, ref int seen)
        {
            if (log.Ended == seen) return null;
            seen = log.Ended;
            return log.Summary();
        }

        /// <summary>Zeile unten im Fenster: "Total DPS 1,410 · gems 1,254 · last fight 12.4 s" bzw. "Total DPS –".</summary>
        public static string TotalText(FightLog log)
        {
            var ic = System.Globalization.CultureInfo.InvariantCulture;
            string head = Pov.L("gemrows.dps.total", "Total DPS");
            float? all = log.TotalDps;
            if (!all.HasValue) return head + " –";
            float rows = log.RowsDps ?? 0f;
            return head + " " + Math.Round(all.Value).ToString("#,0", ic) + "  ·  " + Pov.L("gemrows.dps.gems", "gems") + " "
                + Math.Round(rows).ToString("#,0", ic) + "  ·  "
                + (log.Running ? Pov.L("gemrows.dps.now-short", "this fight") : Pov.L("gemrows.dps.last-short", "last fight")) + " "
                + log.Duration.ToString("0.0", ic) + " s";
        }

        /// <summary>Gesamtzeile fuer das Fenster (leer, wenn die DPS-Anzeige abgeschaltet ist).</summary>
        public static string TotalLine()
        {
            if (PoVGemRowsPlugin.cfgShowDps != null && !PoVGemRowsPlugin.cfgShowDps.Value) return "";
            Sync();
            return TotalText(Log);
        }

        static int summarized;

        static float Now() { return UnityEngine.Time.time; }

        /// <summary>DPS-Hooks gesetzt (nur dann prueft das Plugin auf Kampfende).</summary>
        public static bool Active;

        public static void Poll()
        {
            try { Sync(); }
            catch (Exception e) { Active = false; if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogWarning("DPS: " + e.Message); }
        }

        static void Sync()
        {
            if (PoVGemRowsPlugin.cfgFightGap != null) Log.Gap = Math.Max(1f, PoVGemRowsPlugin.cfgFightGap.Value);
            Log.Tick(Now());
            string s = TakeSummary(Log, ref summarized);
            if (s != null && PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogInfo("DPS: " + s);
        }

        /// <summary>Text rechts neben der Reihe: "DPS 844" oder "–".</summary>
        public static string Text(int row)
        {
            if (PoVGemRowsPlugin.cfgShowDps != null && !PoVGemRowsPlugin.cfgShowDps.Value) return "";
            Sync();
            return Format(Log.Dps(row));
        }

        /// <summary>Tooltip zur Zahl: Gesamtschaden, Treffer, Kampfdauer. null ohne Treffer.</summary>
        public static string Tip(int row)
        {
            Sync();
            FightLog.RowStats s = Log.Stats(row);
            if (s == null) return null;
            return string.Format(Pov.L("gemrows.dps.tip", "{0}: {1} damage, {2} hits, {3} s"),
                Log.Running ? Pov.L("gemrows.dps.now", "This fight") : Pov.L("gemrows.dps.last", "Last fight"),
                Math.Round(s.Total), s.Hits, Math.Round(Log.Duration, 1));
        }

        // ---- Zuordnung Treffer -> Reihe (nur im Spiel) ----
        // 1. PoV baut Gem-Treffer ueber GemCast.Build/Copy(Node e, ...): die HitData bekommt die Reihe von e.
        // 2. Waehrend GemRuntime.Run(Node e, ...) gilt die Reihe von e als aktuelle Reihe (Treffer, die ein Gem ohne
        //    GemCast erzeugt, z. B. Gems anderer Mods ueber IGemExtension).
        // 3. GemRuntime.Shoot(..., HitData h, Node e, ...): das Projektil traegt die Reihe; waehrend Projectile.OnHit gilt sie.
        // Gezaehlt wird im Postfix von Character.Damage wie in PoVs CombatMeter: nur Treffer des lokalen Spielers auf
        // Gegner (keine Spieler, keine Zahmen), Schaden nach CreatureArmour.Through. Alles andere zaehlt nicht.

        class Box { public int Row; public bool Weapon; }
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, Box> rowOf =
            new System.Runtime.CompilerServices.ConditionalWeakTable<object, Box>();
        static int current = -1;
        static bool weapon;   // laeuft gerade ein Waffenschlag des Spielers (1.0.4)
        static System.Reflection.MethodInfo mThrough, mHitCurrent;
        const long HitTagGem = 134217728;   // PassiveTree.HitTag.Gem

        /// <summary>Laeuft gerade ein Gem-Treffer laut PoV (HitContext.Current)? Nur fuer die Log-Zeile.</summary>
        static bool GemHitNow()
        {
            if (mHitCurrent == null) return false;
            try { return (Convert.ToInt64(mHitCurrent.Invoke(null, null)) & HitTagGem) != 0; }
            catch (Exception) { return false; }
        }

        public static int RowOfNode(object node)
        {
            if (node == null) return -1;
            int r, s;
            return Rows.TryParse(Pov.CellId(Pov.NodeCell(node)), out r, out s) ? r : -1;
        }

        static void Tag(object key, int row)
        {
            if (key == null || row < 0) return;
            rowOf.Remove(key);
            rowOf.Add(key, new Box { Row = row });
        }

        static int RowOf(object key)
        {
            Box b;
            return key != null && rowOf.TryGetValue(key, out b) ? b.Row : -1;
        }

        static void BuildPostfix(object __0, object __result) { Tag(__result, RowOfNode(__0)); }

        // GemHits.Send(Character, HitData, SupportMods, HitTag, Node): Treffer, die nicht ueber GemCast entstanden sind
        static void SendPrefix(object __1, object __4) { if (RowOf(__1) < 0) Tag(__1, RowOfNode(__4)); }

        // Ein Gem laeuft (auch getriggert waehrend eines Schlags): seine Reihe, kein Waffentreffer.
        static void RunPrefix(object __0, out Swing __state) { __state = State(); current = RowOfNode(__0); weapon = false; }

        static void RunFinalizer(Swing __state) { SwingEnd(__state); }

        // 1.0.4: Waffenschlag des Spielers. Angriffs-Gems ersetzen Valheims Angriff (AltAttacks); PoV findet den Gem des
        // Schlags selbst ueber GemTechniques.NodeOfAttack (so rechnet es auch die Kosten, GemCost.OfAttack). Nahkampf,
        // Flaechenangriff und PoVs Zusatztreffer am Schlag (Postfixe auf OnAttackTrigger) laufen innerhalb dieses Aufrufs.
        static void TriggerPrefix(object __instance, out Swing __state)
        {
            __state = State();
            Player me = Player.m_localPlayer;
            if (me == null || fAttackChar == null || !ReferenceEquals(fAttackChar.GetValue(__instance), me)) return;
            object node = NodeOfAttack(__instance);
            __state = AttackBegin(true, node);
            // 2.0.5 (PoV 7.1.1 Hotbar-Binds): welcher Gem mit dieser Waffe angreift und warum - eine Zeile je Wechsel
            HotbarBind.OnAttack(me, fAttackWeapon.GetValue(__instance) as ItemDrop.ItemData, node);
        }

        static void TriggerFinalizer(Swing __state) { SwingEnd(__state); }

        static object NodeOfAttack(object attack)
        {
            try
            {
                object provider = mMadeBy.Invoke(null, new[] { attack });
                return mNodeOfAttack.Invoke(null, new[] { attack, provider, fAttackWeapon.GetValue(attack) });
            }
            catch (Exception e)
            {
                if (!attackWarned) { attackWarned = true; PoVGemRowsPlugin.log.LogWarning("DPS: Angriffs-Gem nicht lesbar: " + e.GetBaseException().Message); }
                return null;
            }
        }

        static void SetupPostfix(object __instance) { Shot(__instance); }

        static void ShootPostfix(object __5, object __6, object __result)
        {
            int row = RowOfNode(__6);
            Tag(__5, row);
            Tag(__result, row);
        }

        static void OnHitPrefix(object __instance, out Swing __state) { __state = ShotHitBegin(__instance); }

        static void DamagePostfix(Character __instance, HitData hit)
        {
            try
            {
                Player me = Player.m_localPlayer;
                if (me == null || __instance == null || hit == null || __instance.IsPlayer() || __instance.IsTamed()) return;
                if (hit.GetAttacker() != me) return;
                int row = RowFor(hit);
                HitData.DamageTypes d = hit.m_damage.Clone();
                if (mThrough != null)
                {
                    object[] args = { __instance, d };
                    mThrough.Invoke(null, args);
                    d = (HitData.DamageTypes)args[1];
                }
                // Ohne Reihe (Waffenschlag ohne Angriffs-Gem, Gem-Treffer ohne Knoten ...): zaehlt fuer die Gesamt-DPS,
                // nicht fuer eine Reihe; die Log-Zeile nennt Gem- und Waffentreffer getrennt.
                int kind = row >= 0 ? KindRest : GemHitNow() ? KindGem : weapon ? KindWeapon : KindRest;
                Count(Log, row, d.GetTotalDamage(), kind, UnityEngine.Time.time);
                Sync();
            }
            catch (Exception e) { PoVGemRowsPlugin.log.LogWarning("DPS: " + e.Message); }
        }

        public static int Install(HarmonyLib.Harmony h)
        {
            try { return InstallHooks(h); }
            catch (TypeLoadException)
            {
                if (!RowPatches.OfflineTest) throw;
                RowPatches.OfflineSkipped.Add("DpsMeter (Character.Damage, Projectile.OnHit)");
                return 0;
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static int InstallHooks(HarmonyLib.Harmony h)
        {
            mThrough = HarmonyLib.AccessTools.Method("PassiveTree.CreatureArmour:Through");
            mHitCurrent = HarmonyLib.AccessTools.PropertyGetter(HarmonyLib.AccessTools.TypeByName("PassiveTree.HitContext"), "Current");
            Type cast = HarmonyLib.AccessTools.TypeByName("PassiveTree.Gems.GemCast");
            Func<string, System.Reflection.MethodInfo> me = delegate (string name) { return HarmonyLib.AccessTools.Method(typeof(DpsMeter), name); };
            int n = 0;
            // 2.0.6 (PoV 7.2.1): Build hat zwei Ueberladungen; die mit 9 Parametern (alle Treffer, ohne die Vorschau "dry").
            // Fehlt sie, zaehlen Zauber-Treffer nur ohne Reihe (Warnung) statt dass Gem Rows sich ganz abschaltet.
            System.Reflection.MethodInfo build = Pov.BuildMethod(cast);
            if (build == null) PoVGemRowsPlugin.log.LogWarning("DPS: GemCast.Build (9 Parameter) nicht eindeutig, Zauber-Treffer ohne Reihe");
            else if (RowPatches.Patch(h, build, null, me("BuildPostfix"), null))
            {
                n++;
                int overloads = 0;
                foreach (System.Reflection.MethodInfo m in cast.GetMethods(Pov.S | System.Reflection.BindingFlags.DeclaredOnly)) if (m.Name == "Build") overloads++;
                if (overloads > 1) PoVGemRowsPlugin.log.LogInfo("DPS: GemCast.Build mit " + Pov.BuildParams + " Parametern gepatcht (" + overloads + " Ueberladungen, die Vorschau mit dry zaehlt nicht)");
            }
            if (RowPatches.Patch(h, Pov.M(cast, "Copy"), null, me("BuildPostfix"), null)) n++;
            if (RowPatches.Patch(h, Pov.M(HarmonyLib.AccessTools.TypeByName("PassiveTree.Gems.GemHits"), "Send"), me("SendPrefix"), null, null)) n++;
            var run = new HarmonyLib.HarmonyMethod(me("RunPrefix"));
            var fin = new HarmonyLib.HarmonyMethod(me("RunFinalizer"));
            foreach (System.Reflection.MethodInfo target in new[] { Pov.M(Pov.GemRuntimeType, "Run"),
                HarmonyLib.AccessTools.Method(typeof(Projectile), "OnHit") })
            {
                if (target == null) throw new Exception("DPS-Ziel fehlt");
                try { h.Patch(target, target.DeclaringType == typeof(Projectile) ? new HarmonyLib.HarmonyMethod(me("OnHitPrefix")) : run, null, null, fin, null); n++; }
                catch (Exception e)
                {
                    if (!RowPatches.OfflineTest) throw new Exception("Patch auf " + target.DeclaringType.Name + "." + target.Name + " fehlgeschlagen", e);
                    RowPatches.OfflineSkipped.Add(target.DeclaringType.FullName + "." + target.Name);
                }
            }
            if (RowPatches.Patch(h, Pov.M(Pov.GemRuntimeType, "Shoot"), null, me("ShootPostfix"), null)) n++;
            // 1.0.4: Angriffs-Gems (Waffenschlag) und Projektile aus dem Schlag. Fehlt PoVs Zuordnung, zaehlen Waffentreffer
            // wie bisher nur in der Gesamt-DPS.
            BindAttack();
            fAttackChar = HarmonyLib.AccessTools.Field(typeof(Attack), "m_character");
            fAttackWeapon = HarmonyLib.AccessTools.Field(typeof(Attack), "m_weapon");
            string attackMiss = AttackMissing();
            if (fAttackChar == null) attackMiss = (attackMiss == null ? "" : attackMiss + ", ") + "Attack.m_character";
            if (fAttackWeapon == null) attackMiss = (attackMiss == null ? "" : attackMiss + ", ") + "Attack.m_weapon";
            if (attackMiss != null) PoVGemRowsPlugin.log.LogWarning("DPS: Angriffs-Gems ohne Reihe, es fehlen " + attackMiss);
            else
            {
                System.Reflection.MethodInfo trigger = HarmonyLib.AccessTools.Method(typeof(Attack), "OnAttackTrigger");
                if (trigger == null) throw new Exception("DPS-Ziel fehlt: Attack.OnAttackTrigger");
                var pre = new HarmonyLib.HarmonyMethod(me("TriggerPrefix")) { priority = HarmonyLib.Priority.First };
                h.Patch(trigger, pre, null, null, new HarmonyLib.HarmonyMethod(me("TriggerFinalizer")), null);
                n++;
            }
            if (RowPatches.Patch(h, HarmonyLib.AccessTools.Method(typeof(Projectile), "Setup"), null, me("SetupPostfix"), null)) n++;
            if (RowPatches.Patch(h, HarmonyLib.AccessTools.Method(typeof(Character), "Damage", new[] { typeof(HitData) }), null, me("DamagePostfix"), null)) n++;
            if (mThrough == null && PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogWarning("DPS: CreatureArmour.Through fehlt, Schaden ohne Ruestung gezaehlt");
            Active = n > 0 && !RowPatches.OfflineTest;
            return n;
        }
    }
}
