// PoV Gem Rows 2.1.3 (Entscheidung des Nutzers 07.12.2026: "Lektions-Gem frueh zulassen"): PoVs erste Gem-Lektion unter Gem Rows.
// PoV (GemStarter, 7.2.1 und 7.3.0): Beim ersten Kill bekommt ein neuer Charakter zwei Rohlinge (Skill und Support). Die Lektion
// zeigt sich nur, solange das Board Platz hat (Room: eine freie offene Zelle MIT freier offener Nachbarzelle), fuehrt durch
// Schneiden, Einsetzen und Verbinden und endet mit "Lesson done". PoV 7.3.0 gibt dabei immer Warm Hearth (renewal-aura, eine Aura)
// und Grove's Breath (support-aura-life); der Skill-Gem bleibt bis zum Ende der Lektion im Board (Pinned).
// Unter Gem Rows hatte vor dem ersten Spalten-Schritt (Eikthyr) keine offene Zelle einen offenen Nachbarn: offen sind nur die sechs
// Haupt-Sockel, ihre Support-Sockel und der ganze Aura-Bereich sind gesperrt. Room() war also falsch, die Lektion blieb verborgen;
// schnitt der Spieler den Rohling trotzdem, endete sie wortlos ("the skill blank left the bag" -> Finish -> "Lesson done"), ohne
// dass je ein Schritt zu sehen war. Belegt am IL von PoV 7.3.0, nie im Spiel gesehen.
// Die Ausnahme, so eng wie moeglich:
// - nur unter PoV mit der festen Lektion (GemStarter.LessonCut, ab 7.3.0); aeltere PoV: nichts aendert sich;
// - nur zwei Plaetze: Aura-Platz 1 (ra0) und sein Support-Platz (rb0);
// - nur vor dem ersten Spalten-Schritt (danach sind beide ohnehin offen);
// - nur fuer die beiden Gems der Lektion, erkannt an PoVs eigenem Merker (pt.tut.starter.skill / .support = Iid des Gems). Jeder
//   andere Gem bekommt dort "Before the first boss this place takes only the gem of your first lesson";
// - offen, solange die Lektion laeuft; danach nur der Platz, dessen Lektions-Gem es gibt (er soll nach der Lektion nicht
//   ausgesperrt sein, wenn man ihn einmal herausnimmt). Endet die Lektion ohne Gem (Rohling weggeworfen), geht der Platz wieder zu.
// Was offen ist, steht wie immer in PoVs BoardState.Unlocked (Unlocks.Mirror): beim Laden (Migration.AfterLoad), beim Kauf eines
// Schritts (UnlockShop) und im Spiel vor jedem Schritt der Lektion (Prefix auf GemStarter.Run -> Sync).
// Dazu zwei Dinge, die die Lektion unter Gem Rows sonst vorzeitig beenden:
// - der Rechtsklick ins Gem-Inventar (GemStash.FromRow) fragt PoVs Pinned;
// - PoVs Suche nach dem Lektions-Gem (GemStarter.Find: Board, Tasche) kennt unser Gem-Inventar nicht; ein Postfix sieht dort nach.
// Alles nur beim Spieler, alles optional: fehlt etwas in PoV, bleibt es bei der bisherigen Regel.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace Senfdeckel.PoVGemRows
{
    public static class Lesson
    {
        // PoVs Merker in Player.m_customData (GemStarter; TaskLesson prueft sie je Fassung)
        public const string GivenKey = "pt.tut.starter", DoneKey = "pt.tut.starter.done", SkillKey = "pt.tut.starter.skill", SupportKey = "pt.tut.starter.support";
        public const string OnlyKey = "gemrows.refuse.lesson-only", OnlyText = "Before the first boss this place takes only the gem of your first lesson";
        public const string PinnedKey = "gem.starter.pinned", PinnedText = "This gem stays on the board until the lesson ends";
        public const string Tag = "Erste-Gems-Lektion: ";

        /// <summary>PoV mit der festen Lektion (GemStarter.LessonCut, ab 7.3.0). Ohne: keine Ausnahme.</summary>
        public static bool Supported;

        public static string SkillCell { get { return Rows.AuraId(0); } }
        public static string SupportCell { get { return Rows.AuraSupportId(0); } }

        public static bool IsLessonCell(string id) { return id != null && (id == SkillCell || id == SupportCell || (Knockback && IsFirstSupport(id))); }

        // ---- rein (offline geprueft, TaskLesson) ----

        /// <summary>Ist ein Lektions-Platz ueber die Ausnahme offen? col1 = erster Spalten-Schritt gekauft (dann gilt die normale
        /// Regel), given = Lektion bekommen, done = beendet, iid = der Lektions-Gem fuer diesen Platz (null = nie geschnitten).</summary>
        public static bool CellOpen(bool supported, bool col1, bool given, bool done, string iid)
        {
            if (!supported || col1 || !given) return false;
            return !done || !string.IsNullOrEmpty(iid);
        }

        /// <summary>Plaetze, die die Lektion zusaetzlich oeffnet (leer = keine Ausnahme). get = Wert aus Player.m_customData
        /// oder null.</summary>
        public static List<string> OpenCells(bool supported, UnlockState u, Func<string, string> get)
        {
            var res = new List<string>();
            if (!supported || u == null || get == null || u.Has(Step.Col1)) return res;
            bool given = get(GivenKey) != null, done = get(DoneKey) != null;
            if (CellOpen(true, false, given, done, get(SkillKey))) res.Add(SkillCell);
            if (CellOpen(true, false, given, done, get(SupportKey))) res.Add(SupportCell);
            return res;
        }

        // ---- 2.2.0 (PoV 7.5.1, Entscheidung des Nutzers 09.12.2026 "Sonderregel") ----
        // PoV 7.5.1 gibt in der Lektion (ab Stufe 5, beim Kill) Mighty Blow (tech-heavy-strike, ein Angriff) und Knockback
        // (knockback, ein Support). Der Skill gehoert in einen Haupt-Sockel (offen); Knockback braucht einen offenen Nachbarn, und
        // die Support-Sockel sind vor dem ersten Spalten-Schritt (Eikthyr) zu. Sonderregel: vor Eikthyr nimmt der erste Support-
        // Sockel der Reihe, in der der Lektions-Skill liegt (rXs1), nur den Knockback der Lektion. Offen, solange die Lektion laeuft
        // und der Skill in einem Haupt-Sockel liegt; danach nur, solange der Knockback der Lektion dort liegt. Eine schon laufende
        // alte Lektion (Warm Hearth in ra0) behaelt die Regel von 2.1.3.

        /// <summary>PoV mit der Knockback-Lektion (GemStarter.SupportId = "knockback", 7.5.1).</summary>
        public static bool Knockback;

        /// <summary>Erster Support-Sockel der Reihe eines Haupt-Sockels (rXs0 -> rXs1); null fuer jede andere Zelle.</summary>
        public static string KnockbackCell(string skillCell)
        {
            int r, s;
            if (skillCell == null || !Rows.TryParse(skillCell, out r, out s) || s != 0) return null;
            return Rows.Id(r, 1);
        }

        static bool IsFirstSupport(string cell) { int r, s; return cell != null && Rows.TryParse(cell, out r, out s) && s == 1; }

        /// <summary>Wie OpenCells(supported, u, get), unter PoV mit der Knockback-Lektion (knockback) nach der Sonderregel.
        /// cellOf = Zelle des Gems mit dieser Iid im Board (null = nicht im Board).</summary>
        public static List<string> OpenCells(bool supported, bool knockback, UnlockState u, Func<string, string> get, Func<string, string> cellOf)
        {
            if (!knockback) return OpenCells(supported, u, get);
            var res = new List<string>();
            if (!supported || u == null || get == null || u.Has(Step.Col1) || get(GivenKey) == null) return res;
            string skill = get(SkillKey), support = get(SupportKey);
            string skillAt = string.IsNullOrEmpty(skill) || cellOf == null ? null : cellOf(skill);
            string supAt = string.IsNullOrEmpty(support) || cellOf == null ? null : cellOf(support);
            if (skillAt == SkillCell || supAt == SupportCell) return OpenCells(supported, u, get);   // alte Lektion (7.3.0) laeuft weiter
            string kc = get(DoneKey) == null ? KnockbackCell(skillAt) : null;
            if (kc != null) res.Add(kc);
            // 2.2.0 Korrektur (Suite 09.12.2026): Solange der Skill-Rohling noch nicht geschnitten ist, zeigt PoV 7.5.1 die Lektion nur
            // mit Room() (freie offene Zelle MIT freier offener Nachbarzelle; Run -> Hide, HoldsSuitable -> LessonCut). Ohne offenen
            // ersten Support-Sockel blieb die Lektion vor Eikthyr verborgen. Bis zum Schnitt stehen darum die ersten Support-Sockel der
            // offenen Reihen offen; Check laesst dort weiter nur den Knockback der Lektion zu (vor dem Schnitt also nichts).
            else if (get(DoneKey) == null && string.IsNullOrEmpty(skill))
                for (int r = 0; r < Rows.RowCount; r++)
                    if (Unlocks.CellOpen(u, Rows.Id(r, 0))) res.Add(Rows.Id(r, 1));
            if (IsFirstSupport(supAt) && !res.Contains(supAt)) res.Add(supAt);
            return res;
        }

        /// <summary>Wie Check(supported, u, get, nowIid, nextIid), unter PoV mit der Knockback-Lektion: vor dem ersten Spalten-
        /// Schritt nimmt ein erster Support-Sockel (rXs1) nur den Knockback der Lektion. Die alte Lektion (ra0/rb0) wie bisher.</summary>
        public static string Check(bool supported, bool knockback, UnlockState u, Func<string, string> get, Func<string, string> nowIid, Func<string, string> nextIid)
        {
            string old = Check(supported, u, get, nowIid, nextIid);
            if (old != null || !knockback || !supported || u == null || get == null || nextIid == null || u.Has(Step.Col1)) return old;
            for (int r = 0; r < Rows.RowCount; r++)
            {
                string cell = Rows.Id(r, 1), next = nextIid(cell);
                if (next == null || (nowIid != null && nowIid(cell) == next)) continue;
                if (!Allowed(next, get(SupportKey))) return OnlyKey;
            }
            return null;
        }

        /// <summary>Zellen, die die Ausnahme je oeffnen kann (fuer den Abgleich im laufenden Stand).</summary>
        public static List<string> Candidates(bool knockback)
        {
            var res = new List<string> { SkillCell, SupportCell };
            if (knockback) for (int r = 0; r < Rows.RowCount; r++) res.Add(Rows.Id(r, 1));
            return res;
        }

        /// <summary>Darf dieser Gem (Iid) auf den Lektions-Platz? Leer immer, sonst nur der Gem der Lektion.</summary>
        public static bool Allowed(string gemIid, string lessonIid)
        {
            return gemIid == null || (!string.IsNullOrEmpty(lessonIid) && gemIid == lessonIid);
        }

        /// <summary>null = erlaubt, sonst OnlyKey. Geprueft wird nur ein Lektions-Platz, dessen Inhalt sich aendert (ein Stand,
        /// der schon so ist, sperrt nie andere Aenderungen). nowIid/nextIid = Iid des Gems in einer Zelle vorher/nachher.</summary>
        public static string Check(bool supported, UnlockState u, Func<string, string> get, Func<string, string> nowIid, Func<string, string> nextIid)
        {
            if (!supported || u == null || get == null || nextIid == null || u.Has(Step.Col1)) return null;
            string[] cells = { SkillCell, SupportCell }, keys = { SkillKey, SupportKey };
            for (int i = 0; i < cells.Length; i++)
            {
                string next = nextIid(cells[i]);
                if (next == null || (nowIid != null && nowIid(cells[i]) == next)) continue;
                if (!Allowed(next, get(keys[i]))) return OnlyKey;
            }
            return null;
        }

        /// <summary>Zeile fuers Log, wenn die Plaetze auf- oder zugehen.</summary>
        public static string SyncLine(IList<string> open, bool given, bool done, string skill, string support)
        {
            return Tag + (open == null || open.Count == 0 ? "kein Platz ueber die Ausnahme offen" : "offen ueber die Ausnahme: " + string.Join(", ", new List<string>(open).ToArray()))
                + " (Lektion " + (!given ? "nicht bekommen" : done ? "beendet" : "laeuft") + ", Skill-Gem " + (string.IsNullOrEmpty(skill) ? "-" : skill)
                + ", Support-Gem " + (string.IsNullOrEmpty(support) ? "-" : support) + ")";
        }

        // ---- Bindung an PoV ----

        static MethodInfo mPinned, mFind, mRun;

        static string Get(Player p, string key)
        {
            string v;
            return p != null && p.m_customData != null && p.m_customData.TryGetValue(key, out v) ? v : null;
        }

        static string GetFrom(Dictionary<string, string> data, string key)
        {
            string v;
            return data != null && data.TryGetValue(key, out v) ? v : null;
        }

        /// <summary>Plaetze der Ausnahme fuer den gespeicherten Stand eines Charakters (beim Laden).</summary>
        public static List<string> OpenCells(UnlockState u, Dictionary<string, string> data, object state)
        {
            return OpenCells(Supported, Knockback, u, delegate (string k) { return GetFrom(data, k); }, delegate (string iid) { return CellOfIid(state, iid); });
        }

        /// <summary>2.2.0: Zelle des Gems mit dieser Iid im Board (Reihen und Aura-Bereich); null = nicht dort.</summary>
        public static string CellOfIid(object state, string iid)
        {
            if (state == null || string.IsNullOrEmpty(iid)) return null;
            foreach (DictionaryEntry e in Pov.CellsOf(state))
                if (e.Value != null && Pov.IidOf(e.Value) == iid) return (string)e.Key;
            return null;
        }

        /// <summary>Plaetze der Ausnahme fuer den Spieler (im Spiel).</summary>
        public static List<string> OpenCells(UnlockState u, Player p, object state)
        {
            return OpenCells(Supported, Knockback, u, delegate (string k) { return Get(p, k); }, delegate (string iid) { return CellOfIid(state, iid); });
        }

        static string IidAt(object state, string cell)
        {
            if (state == null) return null;
            IDictionary cells = Pov.CellsOf(state);
            object inst = cells.Contains(cell) ? cells[cell] : null;
            return inst == null ? null : Pov.IidOf(inst);
        }

        /// <summary>Fuer RowRules.ValidatePostfix: null = erlaubt, sonst der Text fuer den Spieler.</summary>
        public static string Why(object now, object next)
        {
            if (!Supported || next == null || PoVGemRowsPlugin.Dedicated) return null;
            try { return WhyLocal(now, next); }
            catch (Exception e) { Warn("Pruefung fehlgeschlagen: " + e.GetBaseException().Message); return null; }
        }

        // eigener Rumpf: nur im Spiel (Player), nie im Offline-Test
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static string WhyLocal(object now, object next)
        {
            Player p = Player.m_localPlayer;
            if (p == null) return null;
            string key = Check(true, Knockback, Unlocks.Of(p), delegate (string k) { return Get(p, k); },
                delegate (string c) { return IidAt(now, c); }, delegate (string c) { return IidAt(next, c); });
            if (key == null) return null;
            if (PoVGemRowsPlugin.log != null)
                PoVGemRowsPlugin.log.LogInfo(Tag + "abgelehnt: " + (Knockback ? "ein erster Support-Sockel nimmt" : "auf " + SkillCell + "/" + SupportCell + " gehen")
                    + " vor dem ersten Spalten-Schritt nur die Lektions-Gems (Lektion: " + (Get(p, SkillKey) ?? "-") + " / " + (Get(p, SupportKey) ?? "-") + ")");
            return Pov.L(OnlyKey, OnlyText);
        }

        static object syncedState;
        static string cGiven, cDone, cSkill, cSupport, cUnlock;

        /// <summary>Gleicht die beiden Plaetze im laufenden Stand mit der Regel ab (auf- oder zumachen). Ein Platz, in dem noch
        /// ein Gem liegt, geht nie zu. true = der Stand wurde geaendert.</summary>
        public static bool Sync(Player p)
        {
            if (!Supported || p == null || Rows.LegacyMode || Migration.SaveBlocked) return false;
            object state = Pov.StateNow();
            if (state == null) return false;
            string given = Get(p, GivenKey), done = Get(p, DoneKey), skill = Get(p, SkillKey), support = Get(p, SupportKey), unlock = Get(p, UnlockState.Key);
            if (ReferenceEquals(state, syncedState) && given == cGiven && done == cDone && skill == cSkill && support == cSupport && unlock == cUnlock) return false;
            syncedState = state; cGiven = given; cDone = done; cSkill = skill; cSupport = support; cUnlock = unlock;
            UnlockState u = UnlockState.Parse(unlock);
            if (u.Has(Step.Col1)) return false;
            List<string> want = OpenCells(u, p, state);
            HashSet<string> un = Pov.UnlockedOf(state);
            List<string> cand = Candidates(Knockback);   // 2.2.0: unter 7.5.1 auch die ersten Support-Sockel
            foreach (string cell in cand)
                if (!want.Contains(cell) && un.Contains(cell) && IidAt(state, cell) != null) want.Add(cell);   // belegt: bleibt offen
            bool same = true;
            foreach (string cell in cand) if (un.Contains(cell) != want.Contains(cell)) same = false;
            if (same) return false;
            object next = Pov.Copy(state);
            Unlocks.Mirror(next, u, want);
            Pov.Adopt(next);
            syncedState = Pov.StateNow();
            if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogInfo(SyncLine(want, given != null, done != null, skill, support));
            RowPanel.Touch();
            return true;
        }

        // Harmony: GemStarter.Run(Player, Sheet) - vor jedem Schritt der Lektion stehen die Plaetze so, wie die Regel sie will
        static void RunPrefix(Player __0)
        {
            try { if (__0 != null && __0 == Player.m_localPlayer) Sync(__0); }
            catch (Exception e) { Warn("Abgleich fehlgeschlagen: " + e.GetBaseException().Message); }
        }

        /// <summary>PoVs GemStarter.Pinned: der Skill-Gem der Lektion bleibt bis zu ihrem Ende im Board. false ohne PoVs Methode.</summary>
        public static bool Pinned(object inst)
        {
            if (mPinned == null || inst == null) return false;
            try { return (bool)mPinned.Invoke(null, new[] { inst }); }
            catch (Exception) { return false; }
        }

        public static string PinnedWhy() { return Pov.L(PinnedKey, PinnedText); }

        static string findRaw, findIid;
        static object findInst;

        /// <summary>Gem mit dieser Iid im Gem-Inventar (raw = gespeicherter Text des Gem-Inventars); null = nicht dort.</summary>
        public static object InStash(string raw, string iid)
        {
            if (string.IsNullOrEmpty(raw) || string.IsNullOrEmpty(iid) || raw.IndexOf(iid, StringComparison.Ordinal) < 0) return null;
            if (raw == findRaw && iid == findIid) return findInst;
            object hit = null;
            GemStash s = GemStash.Parse(raw);
            for (int i = 0; i < s.Count && hit == null; i++)
            {
                if (string.IsNullOrEmpty(s.Slots[i]) || GemStash.IidOfRaw(s.Slots[i]) != iid) continue;
                try { hit = Pov.ParseInstance(s.Slots[i]); }
                catch (Exception) { hit = null; }
            }
            findRaw = raw; findIid = iid; findInst = hit;
            return hit;
        }

        // Harmony: GemStarter.Find(Player, string iid) -> GemInstance. PoV sucht Board und Tasche; liegt der Lektions-Gem in
        // unserem Gem-Inventar, gaelte er sonst als verloren ("left the bag and the board") und die Lektion endete.
        static void FindPostfix(Player __0, string __1, ref object __result)
        {
            if (__result != null || __0 == null || __1 == null) return;
            try { __result = InStash(Get(__0, GemStash.Key), __1); }
            catch (Exception e) { Warn("Suche im Gem-Inventar fehlgeschlagen: " + e.GetBaseException().Message); }
        }

        static bool warned;
        static void Warn(string s)
        {
            if (warned || PoVGemRowsPlugin.log == null) return;
            warned = true;
            PoVGemRowsPlugin.log.LogWarning(Tag + s);
        }

        /// <summary>Was PoV fuer die Ausnahme haben muss: GemStarter.LessonCut (feste Lektion) und Run(Player, ...).</summary>
        public static void Bind()
        {
            Type starter = AccessTools.TypeByName("PassiveTree.Gems.GemStarter");
            mPinned = mFind = mRun = null;
            Supported = false;
            Knockback = false;
            if (starter == null) return;
            FieldInfo sup = AccessTools.Field(starter, "SupportId");   // 2.2.0: PoV 7.5.1, Knockback-Lektion
            try { Knockback = sup != null && sup.IsStatic && "knockback".Equals(sup.GetValue(null)); }
            catch (Exception) { Knockback = false; }
            const BindingFlags st = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            int lessonCut = 0;
            foreach (MethodInfo m in starter.GetMethods(st))
            {
                if (m.Name == "LessonCut") lessonCut++;
                else if (m.Name == "Pinned") mPinned = mPinned == null ? m : mPinned;
                else if (m.Name == "Find") mFind = mFind == null ? m : mFind;
                else if (m.Name == "Run") mRun = mRun == null ? m : mRun;
            }
            Supported = lessonCut == 1 && mRun != null;
        }

        /// <summary>Patches (nur beim Spieler, nie Abbruch). Rueckgabe: Zahl.</summary>
        public static int Install(Harmony h)
        {
            Bind();
            if (PoVGemRowsPlugin.Dedicated) return 0;
            int n = 0;
            if (Supported) n += Hook(h, mRun, "RunPrefix", null, "GemStarter.Run");
            if (mFind != null) n += Hook(h, mFind, null, "FindPostfix", "GemStarter.Find");
            if (PoVGemRowsPlugin.log != null)
                PoVGemRowsPlugin.log.LogInfo(Tag + (Supported && Knockback ? "PoV mit Knockback-Lektion (7.5.1): vor dem ersten Spalten-Schritt nimmt der erste Support-Sockel der Reihe des Lektions-Skills nur den Knockback der Lektion"
                    : Supported ? "PoV mit fester Lektion: Aura-Platz 1 und sein Support-Platz nehmen vor dem ersten Spalten-Schritt die beiden Lektions-Gems"
                    : "PoV ohne feste Lektion (vor 7.3.0), keine Ausnahme") + ", " + n + " Patches");
            return n;
        }

        static int Hook(Harmony h, MethodInfo target, string prefix, string postfix, string name)
        {
            try
            {
                h.Patch(target, prefix == null ? null : new HarmonyMethod(AccessTools.Method(typeof(Lesson), prefix)),
                    postfix == null ? null : new HarmonyMethod(AccessTools.Method(typeof(Lesson), postfix)));
                return 1;
            }
            catch (Exception e)
            {
                if (RowPatches.OfflineTest) RowPatches.OfflineSkipped.Add(name);
                else if (PoVGemRowsPlugin.log != null) PoVGemRowsPlugin.log.LogWarning(Tag + "Patch auf " + name + " fehlgeschlagen: " + e.GetBaseException().Message);
                return 0;
            }
        }
    }
}
