// PoV Gem Rows: Zugriff auf Path of Valheiman 7.0.1 nur per Reflection. Bind() sucht alles, was das Plugin braucht;
// fehlt etwas, patcht das Plugin nichts (PoVs Hex-Board bleibt).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace Senfdeckel.PoVGemRows
{
    public static class Pov
    {
        public const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        public const BindingFlags I = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        // Rollen in PoV (PassiveTree.Gems.Role)
        public const int RoleTrigger = 0, RoleEffect = 1, RoleSupport = 2, RoleAura = 3, RoleTechnique = 4, RoleGift = 5;

        public static Type CellType, CellArrayType, GemBoardType, BoardStateType, GemInstanceType, GemDefType, GemCatalogType,
            GemItemsType, GemPlayerType, NodeType, SchemeType, PanelType, HexViewType, GemRuntimeType, LType;

        static ConstructorInfo cellCtor;
        static FieldInfo fCellId, fCellQ, fCellR, fCellStartOpen, fBoardCells, fBoardById;
        static FieldInfo fStateCells, fStateUnlocked, fStateDormant, fStateInput, fStateOn;
        static FieldInfo fGiDef, fGiIid, fGiRank, fDefId, fDefRole, fDefMeta, fDefCurseHost, fDefMalice;
        static FieldInfo fNodeCell, fNodeGem, fNodeState, fNodeWhy, fNodeInput, fNodeSupports, fSchemeNodes;
        static PropertyInfo pGiRaw, pDefGranted, pDefSpell, pDefCurse, pSchemeOver;
        static PropertyInfo pProgressCurrent;
        static FieldInfo fProgressLevel;
        static FieldInfo fNodeCurses, fNodeReserve, fSchemeReserved, fNodeEffects, fNodeSupporting;
        static MethodInfo mSupportsDef;
        static MethodInfo mFresh, mParse, mSerialize, mCopy, mIsOpen, mAt, mGiParse, mFind, mItemOf, mInstanceOf, mIsChisel,
            mState, mValidate, mAdopt, mRefuse, mL, mCellOf, mResolve, mIsHome, mRemove, mHomeOf, mQueue, mReserveOf;

        public static MethodInfo M(Type t, string name) { return t == null ? null : AccessTools.Method(t, name); }
        public static MethodInfo M(Type t, string name, Type[] args) { return t == null ? null : AccessTools.Method(t, name, args); }

        /// <summary>Parameterzahl von GemCast.Build bis PoV 7.1.2 (Node, Player, Character, DamageTypes, Vector3, Vector3, float,
        /// bool, bool).</summary>
        public const int BuildParams = 9;

        /// <summary>2.0.6 (PoV 7.2.1): GemCast.Build hat dort zwei Ueberladungen - die alte mit 9 Parametern (alle Treffer laufen
        /// darueber, sie ruft die neue mit dry = false) und eine mit "bool dry" (Vorschau im Attributfenster). Name allein ist
        /// mehrdeutig: AccessTools.Method(Typ, "Build") wirft AmbiguousMatchException, und Gem Rows 2.0.5 nahm darum unter 7.2.1
        /// alle Patches zurueck. Gilt die mit 9 Parametern; gibt es nur eine, die. null = nicht eindeutig.</summary>
        public static MethodInfo BuildMethod(Type cast) { return BuildMethod(cast, m => m.GetParameters().Length); }

        /// <summary>Wie BuildMethod(cast); paramCount liefert die Parameterzahl (der Offline-Test nimmt sie aus Cecil, weil
        /// GetParameters ausserhalb von Unity an Player scheitert).</summary>
        public static MethodInfo BuildMethod(Type cast, Func<MethodInfo, int> paramCount)
        {
            if (cast == null) return null;
            var named = new List<MethodInfo>();
            foreach (MethodInfo m in cast.GetMethods(S | BindingFlags.DeclaredOnly)) if (m.Name == "Build") named.Add(m);
            if (named.Count == 1) return named[0];
            MethodInfo hit = null;
            foreach (MethodInfo m in named)
            {
                int n;
                try { n = paramCount(m); }
                catch (Exception) { continue; }
                if (n != BuildParams) continue;
                if (hit != null) return null;
                hit = m;
            }
            return hit;
        }

        /// <summary>null = alles gefunden, sonst die fehlenden Mitglieder.</summary>
        public static string Bind()
        {
            var miss = new List<string>();
            Func<string, Type> T = delegate (string n) { Type t = AccessTools.TypeByName(n); if (t == null) miss.Add(n); return t; };
            CellType = T("PassiveTree.Gems.Cell"); GemBoardType = T("PassiveTree.Gems.GemBoard");
            BoardStateType = T("PassiveTree.Gems.BoardState"); GemInstanceType = T("PassiveTree.Gems.GemInstance");
            GemDefType = T("PassiveTree.Gems.GemDef"); GemCatalogType = T("PassiveTree.Gems.GemCatalog");
            GemItemsType = T("PassiveTree.Gems.GemItems"); GemPlayerType = T("PassiveTree.Gems.GemPlayer");
            NodeType = T("PassiveTree.Gems.Node"); SchemeType = T("PassiveTree.Gems.Scheme");
            PanelType = T("PassiveTree.Gems.GemBoardPanel"); HexViewType = T("PassiveTree.Gems.HexView");
            GemRuntimeType = T("PassiveTree.Gems.GemRuntime"); LType = T("PassiveTree.L");
            if (miss.Count > 0) return string.Join(", ", miss.ToArray());
            CellArrayType = CellType.MakeArrayType();

            Func<Type, string, FieldInfo> F = delegate (Type t, string n) { FieldInfo f = AccessTools.Field(t, n); if (f == null) miss.Add(t.Name + "." + n); return f; };
            Func<Type, string, PropertyInfo> P = delegate (Type t, string n) { PropertyInfo p = AccessTools.Property(t, n); if (p == null) miss.Add(t.Name + "." + n); return p; };
            Func<MethodInfo, string, MethodInfo> Need = delegate (MethodInfo m, string n) { if (m == null) miss.Add(n); return m; };

            cellCtor = CellType.GetConstructor(I, null, new[] { typeof(string), typeof(int), typeof(int), typeof(bool), typeof(bool) }, null);
            if (cellCtor == null) miss.Add("Cell(string,int,int,bool,bool)");
            fCellId = F(CellType, "Id"); fCellQ = F(CellType, "Q"); fCellR = F(CellType, "R"); fCellStartOpen = F(CellType, "StartOpen");
            fBoardCells = F(GemBoardType, "Cells"); fBoardById = F(GemBoardType, "byId");
            if (fBoardCells != null && fBoardCells.FieldType != CellArrayType) miss.Add("GemBoard.Cells als Cell[]");
            fStateCells = F(BoardStateType, "Cells"); fStateUnlocked = F(BoardStateType, "Unlocked"); fStateDormant = F(BoardStateType, "Dormant");
            fStateInput = F(BoardStateType, "Input"); fStateOn = F(BoardStateType, "On");
            fGiDef = F(GemInstanceType, "Def"); fGiIid = F(GemInstanceType, "Iid"); fGiRank = F(GemInstanceType, "Rank"); pGiRaw = P(GemInstanceType, "Raw");
            fDefId = F(GemDefType, "Id"); fDefRole = F(GemDefType, "Role"); fDefMeta = F(GemDefType, "Meta");
            fDefCurseHost = F(GemDefType, "CurseHost"); fDefMalice = F(GemDefType, "Malice");
            pDefGranted = P(GemDefType, "IsGranted"); pDefSpell = P(GemDefType, "IsSpell"); pDefCurse = P(GemDefType, "IsCurse");
            fNodeCell = F(NodeType, "Cell"); fNodeGem = F(NodeType, "Gem"); fNodeState = F(NodeType, "State"); fNodeWhy = F(NodeType, "Why");
            fNodeInput = F(NodeType, "Input"); fNodeSupports = F(NodeType, "Supports");
            fSchemeNodes = F(SchemeType, "Nodes"); pSchemeOver = P(SchemeType, "OverCapacity");
            // Nur fuer die Anzeige (1.0.3), darum optional: fehlt etwas, bleibt das Leuchten bzw. die Angabe weg.
            fNodeCurses = AccessTools.Field(NodeType, "Curses"); fNodeReserve = AccessTools.Field(NodeType, "Reserve");
            fNodeEffects = AccessTools.Field(NodeType, "Effects"); fNodeSupporting = AccessTools.Field(NodeType, "Supporting");
            fSchemeReserved = AccessTools.Field(SchemeType, "Reserved");
            mSupportsDef = M(GemBoardType, "Supports", new[] { GemDefType, GemDefType });
            // 2.2.0 (PoV 7.5.1): Schalter per Rechtsklick (GemPlayer.SwitchKind/Switch) und ausgeschaltete Meta- und Effekt-Gems
            // (BoardState.Off). Optional: aeltere PoV haben beides nicht, dann bleibt die Bedienung von 2.1.3.
            fStateOff = AccessTools.Field(BoardStateType, "Off");
            if (fStateOff != null && fStateOff.FieldType != typeof(HashSet<string>)) fStateOff = null;
            mSwitchKind = M(GemPlayerType, "SwitchKind", new[] { typeof(string) });
            if (mSwitchKind != null && mSwitchKind.ReturnType != typeof(string)) mSwitchKind = null;

            mFresh = Need(M(BoardStateType, "Fresh"), "BoardState.Fresh"); mParse = Need(M(BoardStateType, "Parse", new[] { typeof(string) }), "BoardState.Parse");
            mSerialize = Need(M(BoardStateType, "Serialize"), "BoardState.Serialize"); mCopy = Need(M(BoardStateType, "Copy"), "BoardState.Copy");
            mIsOpen = Need(M(BoardStateType, "IsOpen", new[] { typeof(string) }), "BoardState.IsOpen");
            mAt = Need(M(BoardStateType, "At", new[] { typeof(string) }), "BoardState.At");
            mGiParse = Need(M(GemInstanceType, "Parse", new[] { typeof(string) }), "GemInstance.Parse");
            mFind = Need(M(GemCatalogType, "Find", new[] { typeof(string) }), "GemCatalog.Find");
            mItemOf = Need(M(GemItemsType, "ItemOf", new[] { GemInstanceType }), "GemItems.ItemOf");
            mInstanceOf = Need(M(GemItemsType, "InstanceOf", new[] { typeof(ItemDrop.ItemData) }), "GemItems.InstanceOf");
            mIsChisel = Need(M(GemItemsType, "IsChisel", new[] { typeof(ItemDrop.ItemData) }), "GemItems.IsChisel");
            mState = Need(AccessTools.PropertyGetter(GemPlayerType, "State"), "GemPlayer.State");
            mValidate = Need(M(GemPlayerType, "Validate", new[] { BoardStateType, BoardStateType }), "GemPlayer.Validate");
            mAdopt = Need(M(GemPlayerType, "Adopt", new[] { BoardStateType }), "GemPlayer.Adopt");
            mRefuse = Need(M(GemPlayerType, "Refuse", new[] { typeof(string) }), "GemPlayer.Refuse");
            mRemove = Need(M(GemPlayerType, "Remove", new[] { typeof(string) }), "GemPlayer.Remove");
            mQueue = M(GemPlayerType, "Queue");   // optional (Player, string): ohne bleibt Ausstehendes ausstehend
            mL = Need(M(LType, "Id", new[] { typeof(string), typeof(string) }), "L.Id");
            mCellOf = Need(M(GemBoardType, "CellOf", new[] { typeof(string) }), "GemBoard.CellOf");
            mIsHome = Need(M(GemBoardType, "IsHome", new[] { typeof(string) }), "GemBoard.IsHome");
            mHomeOf = Need(M(GemBoardType, "HomeOf", new[] { GemInstanceType }), "GemBoard.HomeOf(GemInstance)");
            mResolve = Need(M(GemBoardType, "Resolve"), "GemBoard.Resolve");
            mReserveOf = Need(M(GemBoardType, "ReserveOf", new[] { NodeType, typeof(float), typeof(float) }), "GemBoard.ReserveOf(Node,float,float)");
            // 2.0.0: Stufe des Charakters fuer die Freischaltung (PassiveTree.Progress.Current.Level)
            Type progress = T("PassiveTree.Progress");
            if (progress != null) { pProgressCurrent = P(progress, "Current"); fProgressLevel = F(progress, "Level"); }
            if (mResolve != null && mResolve.GetParameters().Length != 5) miss.Add("GemBoard.Resolve(5 Parameter)");
            return miss.Count == 0 ? null : string.Join(", ", miss.ToArray());
        }

        // Zellen
        public static object NewCell(string id, int q, int r, bool open, bool sealedForGood) { return cellCtor.Invoke(new object[] { id, q, r, open, sealedForGood }); }
        public static string CellId(object cell) { return cell == null ? null : (string)fCellId.GetValue(cell); }
        public static bool CellStartOpen(object cell) { return (bool)fCellStartOpen.GetValue(cell); }
        public static Array OriginalCells() { return (Array)fBoardCells.GetValue(null); }
        public static void ResetCellCache() { fBoardById.SetValue(null, null); }
        public static object CellOf(string id) { return mCellOf.Invoke(null, new object[] { id }); }
        public static bool IsHome(string id) { return (bool)mIsHome.Invoke(null, new object[] { id }); }
        public static string HomeOf(object inst) { return (string)mHomeOf.Invoke(null, new object[] { inst }); }

        // Board-Zustand
        public static object FreshBoard() { return mFresh.Invoke(null, null); }
        public static object ParseBoard(string raw) { return mParse.Invoke(null, new object[] { raw }); }
        public static string SerializeBoard(object b) { return (string)mSerialize.Invoke(b, null); }
        public static object Copy(object b) { return mCopy.Invoke(b, null); }
        public static bool IsOpen(object b, string cell) { return (bool)mIsOpen.Invoke(b, new object[] { cell }); }
        /// <summary>Gem in der Zelle (auch Gem-Inventar, ueber RowPanel.AtPrefix); null = leer.</summary>
        public static object At(object b, string cell) { return b == null || cell == null ? null : mAt.Invoke(b, new object[] { cell }); }
        public static IDictionary CellsOf(object b) { return (IDictionary)fStateCells.GetValue(b); }
        public static HashSet<string> UnlockedOf(object b) { return (HashSet<string>)fStateUnlocked.GetValue(b); }
        public static IDictionary DormantOf(object b) { return (IDictionary)fStateDormant.GetValue(b); }
        public static IDictionary InputOf(object b) { return (IDictionary)fStateInput.GetValue(b); }
        public static HashSet<string> OnOf(object b) { return (HashSet<string>)fStateOn.GetValue(b); }
        static FieldInfo fStateOff;
        static MethodInfo mSwitchKind;
        /// <summary>2.2.0: PoVs ausgeschaltete Meta- und Effekt-Gems (BoardState.Off, PoV 7.5.1); null = PoV ohne Off.</summary>
        public static HashSet<string> OffOf(object b) { return fStateOff == null || b == null ? null : (HashSet<string>)fStateOff.GetValue(b); }
        public static bool HasOff { get { return fStateOff != null; } }
        /// <summary>2.2.0: PoV schaltet per Rechtsklick (GemPlayer.SwitchKind, PoV 7.5.1).</summary>
        public static bool HasSwitch { get { return mSwitchKind != null; } }
        /// <summary>2.2.0: "aura", "meta", "effect" = PoVs Rechtsklick schaltet diesen Gem; null = nicht schaltbar oder PoV ohne Schalter.</summary>
        public static string SwitchKind(string cell)
        {
            if (mSwitchKind == null || cell == null) return null;
            return (string)mSwitchKind.Invoke(null, new object[] { cell });
        }
        /// <summary>2.2.0: Schalter-Zustand eines Platzes (Input, On, Off) entfernen, wenn der Gem den Platz verlaesst.</summary>
        public static void ClearSwitches(object b, string cell)
        {
            if (b == null || cell == null) return;
            InputOf(b).Remove(cell);
            OnOf(b).Remove(cell);
            HashSet<string> off = OffOf(b);
            if (off != null) off.Remove(cell);
        }
        public static object StateNow() { return mState.Invoke(null, null); }
        public static string Validate(object now, object next) { return (string)mValidate.Invoke(null, new object[] { now, next }); }
        public static void Adopt(object next) { mAdopt.Invoke(null, new object[] { next }); }
        public static string Refuse(string why) { return (string)mRefuse.Invoke(null, new object[] { why }); }
        /// <summary>Stufe des Charakters (PoVs Progress.Current.Level); -1 = noch kein Spieler.</summary>
        public static int CharacterLevel()
        {
            object cur = pProgressCurrent == null ? null : pProgressCurrent.GetValue(null, null);
            return cur == null || fProgressLevel == null ? -1 : (int)fProgressLevel.GetValue(cur);
        }
        /// <summary>PoVs GemPlayer.Remove: Gem aus der Zelle in die Tasche (verliehene Gems in ihre Ablage).</summary>
        public static string RemoveFromBoard(string cell) { return (string)mRemove.Invoke(null, new object[] { cell }); }

        /// <summary>PoVs Liefer-Warteschlange pt.gb.queue ("gem:roh" oder "item:Prefab:Anzahl"): PoV legt es in die Tasche,
        /// sobald Platz ist, nie auf den Boden. false = nicht verfuegbar.</summary>
        public static bool Queue(Player p, string entry)
        {
            if (mQueue == null || p == null) return false;
            try { mQueue.Invoke(null, new object[] { p, entry }); return true; }
            catch (Exception e) { PoVGemRowsPlugin.log.LogWarning("GemPlayer.Queue: " + e.GetBaseException().Message); return false; }
        }
        public static MethodInfo ResolveMethod { get { return mResolve; } }
        public static MethodInfo ReserveOfMethod { get { return mReserveOf; } }
        public static object Resolve(object b, float capacity, float rawMaxEitr, float efficiency, float fullEitr)
        { return mResolve.Invoke(null, new object[] { b, capacity, rawMaxEitr, efficiency, fullEitr }); }

        // Scheme und Knoten
        public static IDictionary NodesOf(object scheme) { return (IDictionary)fSchemeNodes.GetValue(scheme); }
        public static float SchemeReserved(object scheme) { return fSchemeReserved == null || scheme == null ? 0f : (float)fSchemeReserved.GetValue(scheme); }
        public static IList NodeCurses(object node) { return fNodeCurses == null ? null : (IList)fNodeCurses.GetValue(node); }
        public static IList NodeEffects(object node) { return fNodeEffects == null ? null : (IList)fNodeEffects.GetValue(node); }
        public static IList NodeSupporting(object node) { return fNodeSupporting == null ? null : (IList)fNodeSupporting.GetValue(node); }
        public static float NodeReserve(object node) { return fNodeReserve == null ? 0f : (float)fNodeReserve.GetValue(node); }
        /// <summary>PoVs eigene Bezeichnung der Art wie GemCatalog.RoleLabel (Fluch, Zauber, sonst die Rolle) mit PoVs
        /// Uebersetzungsschluesseln. Nachgebildet statt aufgerufen: GemCatalog laedt ausserhalb von Unity nicht, und sein
        /// statischer Aufbau soll nicht vom Fenster ausgeloest werden.</summary>
        public static string RoleLabel(object def)
        {
            if (def == null) return "";
            if (IsCurse(def)) return L("gem.role.curse", "Curse");
            if (IsSpell(def)) return L("gem.role.spell", "Spell");
            switch (RoleOf(def))
            {
                case RoleTrigger: return L("gem.role.trigger", "Trigger");
                case RoleEffect: return L("gem.role.effect", "Effect");
                case RoleSupport: return L("gem.role.support", "Support");
                case RoleAura: return L("gem.role.aura", "Aura");
                case RoleTechnique: return L("gem.role.technique", "Attack");
                case RoleGift: return L("gem.role.gift", "Gift");
                default: return "";
            }
        }
        /// <summary>PoVs Regel "Support passt zu Ziel" (GemBoard.Supports; Gem Extensions erweitert sie per Patch).</summary>
        public static bool SupportsDef(object support, object target)
        { return mSupportsDef != null && support != null && target != null && (bool)mSupportsDef.Invoke(null, new[] { support, target }); }
        public static bool OverCapacity(object scheme) { return (bool)pSchemeOver.GetValue(scheme, null); }
        public static int NodeState(object node) { return Convert.ToInt32(fNodeState.GetValue(node)); }
        public static List<string> NodeWhy(object node) { return (List<string>)fNodeWhy.GetValue(node); }
        public static object NodeInput(object node) { return fNodeInput.GetValue(node); }
        public static object NodeCell(object node) { return fNodeCell.GetValue(node); }
        public static object NodeGem(object node) { return fNodeGem.GetValue(node); }
        public static IList NodeSupports(object node) { return (IList)fNodeSupports.GetValue(node); }

        // Gems
        public static object FindDef(string id) { return mFind.Invoke(null, new object[] { id }); }
        public static string DefId(object def) { return (string)fDefId.GetValue(def); }

        static MethodInfo mCatName;
        static FieldInfo fDefName;
        static bool nameBound;
        /// <summary>2.1.0: Anzeigename eines Gems (PoVs GemCatalog.Name, uebersetzt); ausserhalb von Unity und wenn die Methode
        /// fehlt das Feld GemDef.Name, sonst die Id. Nicht Teil von Bind(): fehlt es, leidet nur ein Text.</summary>
        public static string DefName(object def)
        {
            if (def == null) return "";
            if (!nameBound)
            {
                nameBound = true;
                mCatName = AccessTools.Method(GemCatalogType, "Name", new[] { GemDefType });
                fDefName = AccessTools.Field(GemDefType, "Name");
            }
            if (mCatName != null && !RowPatches.OfflineTest)
                try { string n = mCatName.Invoke(null, new[] { def }) as string; if (!string.IsNullOrEmpty(n)) return n; }
                catch (Exception) { mCatName = null; }
            string f = fDefName == null ? null : fDefName.GetValue(def) as string;
            return string.IsNullOrEmpty(f) ? DefId(def) : f;
        }
        public static int RoleOf(object def) { return Convert.ToInt32(fDefRole.GetValue(def)); }

        static PropertyInfo pDefOnButton;
        static FieldInfo fDefReplaces;
        static bool buttonBound;
        static void BindButton()
        {
            if (buttonBound) return;
            buttonBound = true;
            pDefOnButton = AccessTools.Property(GemDefType, "OnButton");
            fDefReplaces = AccessTools.Field(GemDefType, "Replaces");
        }
        /// <summary>2.1.3: Loest der Gem ueber eine Angriffstaste aus (PoVs GemDef.OnButton: Technik, oder Zauber mit Replaces)?
        /// Nicht Teil von Bind(): fehlt das Mitglied, gilt false (nur Hinweistexte haengen daran).</summary>
        public static bool OnButton(object def)
        {
            BindButton();
            return def != null && pDefOnButton != null && (bool)pDefOnButton.GetValue(def, null);
        }
        /// <summary>2.1.3: Welche Taste der Gem ersetzt (PoVs ActionSlot als Zahl: 0 keine, 1 Angriff, 2 Zweitangriff, ...).</summary>
        public static int ReplacesOf(object def)
        {
            BindButton();
            return def == null || fDefReplaces == null ? 0 : Convert.ToInt32(fDefReplaces.GetValue(def));
        }
        public static bool IsSpell(object def) { return (bool)pDefSpell.GetValue(def, null); }
        public static bool IsCurse(object def) { return (bool)pDefCurse.GetValue(def, null); }
        public static bool IsGranted(object def) { return (bool)pDefGranted.GetValue(def, null); }
        public static bool Meta(object def) { return (bool)fDefMeta.GetValue(def); }
        public static bool CurseHost(object def) { return (bool)fDefCurseHost.GetValue(def); }
        public static bool Malice(object def) { return (bool)fDefMalice.GetValue(def); }
        public static object ParseInstance(string raw) { return mGiParse.Invoke(null, new object[] { raw }); }
        public static string RawOf(object inst) { return (string)pGiRaw.GetValue(inst, null); }
        public static object DefOf(object inst) { return inst == null ? null : fGiDef.GetValue(inst); }
        public static string IidOf(object inst) { return (string)fGiIid.GetValue(inst); }
        public static int RankOf(object inst) { return (int)fGiRank.GetValue(inst); }
        public static ItemDrop.ItemData ItemOf(object inst) { return (ItemDrop.ItemData)mItemOf.Invoke(null, new object[] { inst }); }
        public static object InstanceOf(ItemDrop.ItemData item) { return mInstanceOf.Invoke(null, new object[] { item }); }
        public static bool IsChisel(ItemDrop.ItemData item) { return (bool)mIsChisel.Invoke(null, new object[] { item }); }

        // Texte ueber PoVs Uebersetzung
        public static string L(string key, string english)
        {
            try { return (string)mL.Invoke(null, new object[] { key, english }); }
            catch (Exception) { return english; }
        }
    }
}
