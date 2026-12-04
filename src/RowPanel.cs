// PoV Gem Rows: PoVs Gem-Fenster (GemBoardPanel) als Reihen-Fenster (Entwurf Abschnitt 5).
// PoV baut das Fenster wie immer (Kopf, Holz, Sechsecke fuer GemBoard.Cells = Reihen-Zellen). Danach:
// - Build-Postfix: 24 Gem-Inventar-Plaetze als eigene HexView (Zellen gstash:0..23, auch in `hexes`, damit die
//   SeneaL-Bridge sie mit dem Gamepad findet), je Reihe Nummer, Status und DPS, Ueberschrift des Gem-Inventars.
// - Layout-Postfix: alles neu anordnen (Ablage verliehener Gems oben, 10 Reihen, Gem-Inventar 4 x 6 darunter; seit 1.0.1
//   mit voruebergehenden Extra-Reihen, StashViews legt deren Plaetze an und raeumt sie wieder ab). Seit 1.0.2 ist das
//   Board-Rechteck kompakt und hoechstens bildschirmhoch (RowLayout): die SeneaL-Bridge setzt die Fenstergroesse aus ihm.
// - Refresh-Postfix: Status, DPS, Schloesser; aendert sich die Zahl der Gem-Inventar-Plaetze, neu anordnen.
// - BoardState.At/IsOpen fuer gstash:-Zellen liefern das Gem des Gem-Inventars: so zeigen PoVs HexView.Show/Tip,
//   Ziehen und Tooltip die Plaetze ohne eigenen Zeichen-Code. Ins Board kommen gstash:-Zellen nie (RowRules.Check).
// - Click/Dropped/QuickPlace: Wege zwischen Tasche, Reihen und Gem-Inventar.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Senfdeckel.PoVGemRows
{
    /// <summary>PoV-Mitglieder, die nur Fenster und Spieler brauchen (spaet gebunden).</summary>
    public static class PovUi
    {
        static MethodInfo mScheme, mChisels, mIsGem, mInCombat, mLifted, mHandDrop, mSetupDrag, mDragging;
        static FieldInfo fLockOff, fDragItem;
        static bool bound;

        static void Bind()
        {
            if (bound) return;
            bound = true;
            mScheme = AccessTools.PropertyGetter(Pov.GemPlayerType, "Scheme");
            mChisels = Pov.M(Pov.GemPlayerType, "Chisels");
            mIsGem = FindIsGem();
            fLockOff = AccessTools.Field(Pov.GemPlayerType, "CombatLockOff");
            mInCombat = AccessTools.Method("PassiveTree.Spores:InCombat");
            Type hand = AccessTools.TypeByName("PassiveTree.Gems.GemHand");
            mLifted = hand == null ? null : AccessTools.PropertyGetter(hand, "Lifted");
            mHandDrop = hand == null ? null : AccessTools.Method(hand, "Drop");
            fDragItem = AccessTools.Field(typeof(InventoryGui), "m_dragItem");
            mSetupDrag = AccessTools.Method(typeof(InventoryGui), "SetupDragItem");
            mDragging = Pov.HexViewType == null ? null : AccessTools.PropertyGetter(Pov.HexViewType, "Dragging");
        }

        public static bool CanSeeDragging() { Bind(); return mDragging != null && mDragging.ReturnType == typeof(string); }
        /// <summary>Zelle, deren Gem gerade gezogen wird (HexView.Dragging); null = keine.</summary>
        public static string Dragging() { Bind(); return mDragging == null ? null : mDragging.Invoke(null, null) as string; }

        /// <summary>Ist ein Item ein Skill-Gem? (fuer das Ziehen aus der Tasche aufs Gem-Inventar). Liegt in PoV 7.0.x in
        /// GemItems, nicht in GemPlayer (bis 1.0.1 falsch gebunden: Ziehen aufs Gem-Inventar ging nicht).</summary>
        public static MethodInfo FindIsGem() { return Pov.M(Pov.GemItemsType, "IsGem", new[] { typeof(ItemDrop.ItemData) }); }

        public static object SchemeNow() { Bind(); return mScheme == null ? null : mScheme.Invoke(null, null); }
        public static int Chisels(Player p) { Bind(); return mChisels == null ? 0 : (int)mChisels.Invoke(null, new object[] { p }); }
        public static bool IsGemItem(ItemDrop.ItemData it) { Bind(); return it != null && mIsGem != null && (bool)mIsGem.Invoke(null, new object[] { it }); }
        public static string Lifted() { Bind(); return mLifted == null ? null : (string)mLifted.Invoke(null, null); }
        public static void DropHand() { Bind(); if (mHandDrop != null) mHandDrop.Invoke(null, null); }

        /// <summary>Wie PoVs GemPlayer.Remove: im Kampf verlassen Gems das Board nicht.</summary>
        public static bool CombatLocked(Player p)
        {
            Bind();
            if (p == null || mInCombat == null) return false;
            if (fLockOff != null && (bool)fLockOff.GetValue(null)) return false;
            return (bool)mInCombat.Invoke(null, new object[] { p });
        }

        public static ItemDrop.ItemData DragItem(InventoryGui gui) { Bind(); return gui == null || fDragItem == null ? null : (ItemDrop.ItemData)fDragItem.GetValue(gui); }
        public static void ClearDragItem(InventoryGui gui) { Bind(); if (gui != null && mSetupDrag != null) mSetupDrag.Invoke(gui, new object[] { null, null, 1 }); }
    }

    public static class RowPanel
    {
        public const string StashPrefix = "gstash:";

        public static bool IsStash(string id) { return id != null && id.StartsWith(StashPrefix, StringComparison.Ordinal); }

        public static int StashSlot(string id)
        {
            int n;
            return IsStash(id) && int.TryParse(id.Substring(StashPrefix.Length), out n) && n >= 0
                && id.Length == StashPrefix.Length + n.ToString().Length ? n : -1;
        }

        public static string StashId(int slot) { return StashPrefix + slot; }

        /// <summary>PoVs Kopfzeile ohne den Kapazitaetsteil (Kapazitaet gibt es bei den Reihen nicht); reserviertes Eitr und die
        /// Ausdauerkosten bleiben (Entscheidung des Nutzers 04.12.).</summary>
        public static string StripCapacity(string text)
        {
            // PoV: "<Kapazitaet>: <color=..>x / y</color>    <Reserviertes Eitr>: ...\n<Ausdauer>..."; die Beschriftung selbst kann
            // eigene </color> enthalten (Wiki-Link), darum erst das </color> mit den vier Leerzeichen danach.
            const string sep = "</color>    ";
            if (string.IsNullOrEmpty(text)) return text;
            int i = text.IndexOf(sep, StringComparison.Ordinal), nl = text.IndexOf('\n');
            // Nur in der ersten Zeile (Kapazitaet und Eitr): ein schon gekuerzter Text hat dort nur noch einen Wert.
            return i < 0 || (nl >= 0 && i > nl) ? text : text.Substring(i + sep.Length);
        }

        class Ui
        {
            public readonly TMP_Text[] Num = new TMP_Text[Rows.RowCount], Status = new TMP_Text[Rows.RowCount], Dps = new TMP_Text[Rows.RowCount];
            public readonly UITooltip[] DpsTip = new UITooltip[Rows.RowCount];
            public TMP_Text StashCaption, Total;
            public int ArrangedStash = -1;   // Zahl der Gem-Inventar-Plaetze bei der letzten Anordnung (Extra-Reihen, 1.0.1)
            public Color Body = Color.white, Accent = new Color(1f, 0.8f, 0.4f);
        }

        static readonly ConditionalWeakTable<object, Ui> uis = new ConditionalWeakTable<object, Ui>();

        static FieldInfo fRoot, fBoard, fBoardBox, fLinks, fBudget, fHexes, fHomes, fHomeCaption, fHomeFont, fHexR, fHexGap,
            fSeen, fBoxBottom, fBoxLeft, fBoxWidth, fBoardTopY, fUnlockMode, fGui, fCurrent, fHexCell, fHexRank;
        static MethodInfo mLabel, mBagSide, mHexPlace, mHexInit;
        static Type kindType;

        const float Sqrt3 = 1.732051f;

        // ---- Anzeige-Teile fuer Leuchten und Ziele (1.0.3), optional: fehlt eines, bleibt nur das Leuchten weg ----
        static FieldInfo fHover, fHexRim;
        static MethodInfo mFillSprite;
        static bool viewBound;

        static void BindView()
        {
            if (viewBound) return;
            viewBound = true;
            fHover = Pov.PanelType == null ? null : AccessTools.Field(Pov.PanelType, "hover");
            fHexRim = Pov.HexViewType == null ? null : AccessTools.Field(Pov.HexViewType, "rim");
            mFillSprite = Pov.PanelType == null ? null : AccessTools.PropertyGetter(Pov.PanelType, "Fill");
        }

        /// <summary>null = alle Anzeige-Teile in PoV gefunden, sonst die fehlenden.</summary>
        public static string ViewMissing()
        {
            BindView();
            var miss = new List<string>();
            if (fHover == null || fHover.FieldType != typeof(string)) miss.Add("GemBoardPanel.hover");
            if (fHexRim == null || fHexRim.FieldType != typeof(Image)) miss.Add("HexView.rim");
            if (mFillSprite == null || mFillSprite.ReturnType != typeof(Sprite)) miss.Add("GemBoardPanel.Fill");
            if (!PovUi.CanSeeDragging()) miss.Add("HexView.Dragging");
            return miss.Count == 0 ? null : string.Join(", ", miss.ToArray());
        }

        static FieldInfo F(Type t, string n, List<string> miss) { FieldInfo f = AccessTools.Field(t, n); if (f == null) miss.Add(t.Name + "." + n); return f; }

        static void BindPanel()
        {
            var miss = new List<string>();
            Type P = Pov.PanelType, H = Pov.HexViewType;
            fRoot = F(P, "root", miss); fBoard = F(P, "board", miss); fBoardBox = F(P, "boardBox", miss); fLinks = F(P, "links", miss);
            fBudget = F(P, "budget", miss); fHexes = F(P, "hexes", miss); fHomes = F(P, "homes", miss); fHomeCaption = F(P, "homeCaption", miss);
            fHomeFont = F(P, "homeFont", miss); fHexR = F(P, "hexR", miss); fHexGap = F(P, "hexGap", miss); fSeen = F(P, "seenChanges", miss);
            fBoxBottom = F(P, "boxBottom", miss); fBoxLeft = F(P, "boxLeft", miss); fBoxWidth = F(P, "boxWidth", miss);
            fBoardTopY = F(P, "boardTopY", miss); fUnlockMode = F(P, "UnlockMode", miss); fGui = F(P, "gui", miss); fCurrent = F(P, "Current", miss);
            fHexCell = F(H, "Cell", miss); fHexRank = F(H, "rank", miss);
            mLabel = Pov.M(P, "Label"); mBagSide = Pov.M(P, "BagIconSide"); mHexPlace = Pov.M(H, "Place"); mHexInit = Pov.M(H, "Init");
            if (mLabel == null) miss.Add("GemBoardPanel.Label"); else kindType = mLabel.GetParameters()[8].ParameterType;
            if (mBagSide == null) miss.Add("GemBoardPanel.BagIconSide");
            if (mHexPlace == null) miss.Add("HexView.Place");
            if (mHexInit == null) miss.Add("HexView.Init");
            if (miss.Count > 0) throw new Exception("Gem-Fenster: es fehlen " + string.Join(", ", miss.ToArray()));
        }

        /// <summary>Alle Zielmethoden der Fenster-Patches (fuer Install und den Test).</summary>
        public static List<MethodBase> Targets()
        {
            return new List<MethodBase>
            {
                Pov.M(Pov.PanelType, "Build"), Pov.M(Pov.PanelType, "Layout"), Pov.M(Pov.PanelType, "Refresh"),
                Pov.M(Pov.PanelType, "Click"), Pov.M(Pov.PanelType, "Dropped"), Pov.M(Pov.HexViewType, "Show"),
                Pov.M(Pov.BoardStateType, "At", new[] { typeof(string) }), Pov.M(Pov.BoardStateType, "IsOpen", new[] { typeof(string) }),
                Pov.M(Pov.GemPlayerType, "QuickPlace"),
            };
        }

        public static int Install(Harmony h)
        {
            BindPanel();
            string[] patches = { "BuildPostfix", "LayoutPostfix", "RefreshPostfix", "ClickPrefix", "DroppedPrefix", "ShowPostfix", "AtPrefix", "IsOpenPrefix", "QuickPlacePrefix" };
            List<MethodBase> targets = Targets();
            int n = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                MethodInfo m = AccessTools.Method(typeof(RowPanel), patches[i]);
                bool prefix = patches[i].EndsWith("Prefix", StringComparison.Ordinal);
                if (RowPatches.Patch(h, targets[i], prefix ? m : null, prefix ? null : m, null)) n++;
            }
            return n;
        }

        static bool Off { get { return Rows.LegacyMode || PoVGemRowsPlugin.Dedicated; } }

        static void Dirty(object panel)
        {
            if (panel == null && fCurrent != null) panel = fCurrent.GetValue(null);
            if (panel != null) fSeen.SetValue(panel, -1);
        }

        static void Put(RectTransform rt, float x, float y, float w, float h)
        {
            if (rt == null) return;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        static TMP_Text Label(object panel, Transform parent, string text, float size, TextAlignmentOptions align, int kind)
        {
            var t = (TMP_Text)mLabel.Invoke(panel, new object[] { parent, text, 0f, 0f, 10f, 10f, size, align, Enum.ToObject(kindType, kind) });
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Truncate;   // PoVs und SeneaLs Schriften haben kein Auslassungszeichen (Unity warnte und kuerzte ohnehin)
            t.raycastTarget = false;
            return t;
        }

        static Color LookColour(string field, Color fallback)
        {
            FieldInfo f = AccessTools.Field(AccessTools.TypeByName("PassiveTree.Gems.GemBoardLook"), field);
            return f == null ? fallback : (Color)f.GetValue(null);
        }

        // ---- Gem-Inventar als BoardState-Zellen ----

        static string cacheRaw;
        static GemStash cacheStash = GemStash.Parse(null);
        static readonly List<object> cacheInst = new List<object>();

        static void SyncStash()
        {
            Player p = Player.m_localPlayer;
            string raw = null;
            if (p != null) p.m_customData.TryGetValue(GemStash.Key, out raw);
            if (ReferenceEquals(raw, cacheRaw) && raw != null) return;
            cacheRaw = raw;
            cacheStash = GemStash.Parse(raw);
            cacheInst.Clear();
            for (int i = 0; i < cacheStash.Count; i++)
                cacheInst.Add(string.IsNullOrEmpty(cacheStash.Slots[i]) ? null : Pov.ParseInstance(cacheStash.Slots[i]));
        }

        static bool AtPrefix(string __0, ref object __result)
        {
            int s = StashSlot(__0);
            if (s < 0) return true;
            __result = null;
            if (Player.m_localPlayer != null) { SyncStash(); __result = s < cacheInst.Count ? cacheInst[s] : null; }
            return false;
        }

        static bool IsOpenPrefix(string __0, ref bool __result)
        {
            if (!IsStash(__0)) return true;
            __result = true;
            return false;
        }

        // ---- Aufbau ----

        static void BuildPostfix(object __instance)
        {
            if (Off) return;
            try
            {
                StashViews(__instance, GemStash.Size);
                var board = (RectTransform)fBoard.GetValue(__instance);
                var ui = new Ui();
                ui.Body = LookColour("BodyC", Color.white);
                ui.Accent = LookColour("AccentC", ui.Accent);
                GameObject tipSource = TooltipPrefab(__instance);
                for (int r = 0; r < Rows.RowCount; r++)
                {
                    ui.Num[r] = Label(__instance, board, (r + 1).ToString(), 13f, TextAlignmentOptions.Center, 1);
                    ui.Status[r] = Label(__instance, board, "", 12f, TextAlignmentOptions.Left, 2);
                    ui.Status[r].richText = true;   // "Active · Aura · 40 eitr" in drei Farben (1.0.3)
                    ui.Dps[r] = Label(__instance, board, "", 12f, TextAlignmentOptions.Right, 1);
                    if (tipSource != null)
                    {
                        ui.Dps[r].raycastTarget = true;
                        UITooltip tt = ui.Dps[r].gameObject.AddComponent<UITooltip>();
                        tt.m_tooltipPrefab = tipSource;
                        ui.DpsTip[r] = tt;
                    }
                }
                ui.StashCaption = Label(__instance, board, Pov.L("gemrows.stash", "Gem inventory"), 13f, TextAlignmentOptions.Center, 3);
                ui.Total = Label(__instance, board, "", 13f, TextAlignmentOptions.Center, 1);
                uis.Remove(__instance);
                uis.Add(__instance, ui);
            }
            catch (Exception e) { PoVGemRowsPlugin.log.LogError("Gem-Fenster (Aufbau): " + e); }
        }

        /// <summary>Sorgt fuer genau count Gem-Inventar-Plaetze (HexView, Zellen gstash:0..count-1, auch in `hexes`); die
        /// festen 24 bleiben immer, Extra-Plaetze (1.0.1) kommen und gehen mit dem Inhalt.</summary>
        static void StashViews(object panel, int count)
        {
            var board = (RectTransform)fBoard.GetValue(panel);
            var hexes = (IDictionary)fHexes.GetValue(panel);
            object font = fHomeFont.GetValue(panel);
            for (int i = 0; i < count; i++)
            {
                string id = StashId(i);
                if (hexes.Contains(id)) continue;
                object cell = Pov.NewCell(id, i % GemStash.RowSize, 200 + i / GemStash.RowSize, true, false);
                var go = new GameObject("Cell " + id, typeof(RectTransform));
                Component hv = go.AddComponent(Pov.HexViewType);
                mHexInit.Invoke(hv, new object[] { panel, cell, board, font });
                hexes[id] = hv;
            }
            for (int i = Math.Max(count, GemStash.Size); hexes.Contains(StashId(i)); i++)
            {
                var hv = hexes[StashId(i)] as Component;
                hexes.Remove(StashId(i));
                if (hv != null) UnityEngine.Object.Destroy(hv.gameObject);
            }
        }

        static GameObject TooltipPrefab(object panel)
        {
            var gui = fGui.GetValue(panel) as InventoryGui;
            if (gui == null || gui.m_playerGrid == null || gui.m_playerGrid.m_elementPrefab == null) return null;
            UITooltip t = gui.m_playerGrid.m_elementPrefab.GetComponentInChildren<UITooltip>(true);
            return t == null ? null : t.m_tooltipPrefab;
        }

        // ---- Anordnung ----

        static void PlaceHex(object hv, float x, float y, float R, float gap)
        {
            if (hv != null) mHexPlace.Invoke(hv, new object[] { new Vector2(x, y), R, gap });
        }

        static void LayoutPostfix(object __instance)
        {
            if (Off) return;
            Ui ui;
            if (!uis.TryGetValue(__instance, out ui)) return;
            try { Arrange(__instance, ui); }
            catch (Exception e) { PoVGemRowsPlugin.log.LogError("Gem-Fenster (Anordnung): " + e); }
        }

        static void Arrange(object panel, Ui ui)
        {
            var root = (RectTransform)fRoot.GetValue(panel);
            if (root == null) return;
            var budget = fBudget.GetValue(panel) as TMP_Text;
            if (budget != null) budget.gameObject.SetActive(true);   // Eitr und Ausdauer bleiben; den Kapazitaetsteil nimmt RefreshPostfix heraus

            var hexes = (IDictionary)fHexes.GetValue(panel);
            var homes = (IDictionary)fHomes.GetValue(panel);
            int homeCount = homes == null ? 0 : homes.Count;
            float gap = (float)fHexGap.GetValue(panel);
            float bag = (float)mBagSide.Invoke(panel, null) * 0.49f;

            // Gem-Inventar: 4 Zeilen zu 6, mit Extra-Reihen beim Umzug mehr (1.0.1); die Sechsecke werden dann kleiner.
            SyncStash();
            int stashCount = Math.Max(GemStash.Size, cacheStash.Count);
            StashViews(panel, stashCount);
            ui.ArrangedStash = stashCount;

            // Groesse (1.0.2): kompaktes Board in der Fenstermitte, Hoehe hoechstens so, dass das Fenster in den Bildschirm passt.
            // 1.0.3: unter der SeneaL-Bridge passt der Inhalt mit ihrer Vergroesserung ins jetzige Fenster (es waechst nie).
            var board = (RectTransform)fBoard.GetValue(panel);
            float scale = BridgeScale(panel, root, board);
            float rCap = bag + gap / Sqrt3, maxH = ScreenLimit(root, scale, homeCount > 0);
            RowBox b;
            if (scale > 1.001f)
            {
                // 1.0.4: unter der Bridge R nach ihrem Startfenster (wie 1.0.2 vor dem Wachsen), gedeckelt durch den Bildschirm.
                float openW, openH;
                BridgeOpening(out openW, out openH);
                b = RowLayout.ComputeBridge(root.sizeDelta.x, root.sizeDelta.y, openW, openH, rCap, maxH, homeCount, stashCount);
            }
            else b = RowLayout.Compute(root.sizeDelta.x, root.sizeDelta.y, rCap, maxH, homeCount, stashCount, scale);
            float R = b.R, Rm = R * RowLayout.MainK, numW = RowLayout.NumW, w = b.Width;
            fHexR.SetValue(panel, R);
            Put(board, b.Left, b.Top, w, b.Height);
            Put((RectTransform)fLinks.GetValue(panel), b.Left, b.Top, w, b.Height);

            float y = 0f;
            // Ablage verliehener Gems
            var caption = fHomeCaption.GetValue(panel) as TMP_Text;
            if (caption != null)
            {
                caption.gameObject.SetActive(homeCount > 0);
                if (homeCount > 0) Put(caption.rectTransform, b.Left, b.Top + y, w, 16f);
            }
            if (homeCount > 0)
            {
                y += 18f;
                var keys = new List<string>();
                foreach (DictionaryEntry e in homes) keys.Add((string)e.Key);
                keys.Sort(StringComparer.Ordinal);
                float step = Sqrt3 * R, x0 = w / 2f - step * (keys.Count - 1) / 2f;
                for (int i = 0; i < keys.Count; i++) PlaceHex(homes[keys[i]], x0 + step * i, y + R, R, gap);
                y += 2f * R + 6f;
            }

            // Reihen
            float rowsTop = y;
            float mainX = numW + Sqrt3 * Rm / 2f;
            float socket0 = numW + Sqrt3 * Rm + 6f;
            float textX = b.TextX;
            float dpsW = Mathf.Min(70f, b.TextW * 0.4f);
            float statusW = Mathf.Max(40f, w - textX - dpsW - 4f);
            for (int r = 0; r < Rows.RowCount; r++)
            {
                float cy = y + Rm + 1f;
                PlaceHex(hexes[Rows.Id(r, 0)], mainX, cy, Rm, gap);
                for (int s = 1; s < Rows.SlotCount; s++) PlaceHex(hexes[Rows.Id(r, s)], socket0 + Sqrt3 * R * (s - 1) + Sqrt3 * R / 2f, cy, R, gap);
                Put(ui.Num[r].rectTransform, 0f, cy - 9f, numW, 18f);
                Put(ui.Status[r].rectTransform, textX, cy - 9f, statusW, 18f);
                Put(ui.Dps[r].rectTransform, w - dpsW, cy - 9f, dpsW, 18f);
                y += 2f * Rm + 2f;
            }
            var box = (RectTransform)fBoardBox.GetValue(panel);
            Put(box, b.Left - 4f, b.Top + rowsTop - 4f, w + 8f, y - rowsTop + 8f);

            // Gem-Inventar: versetzte Zeilen zu 6 Plaetzen. Gesamt-DPS (1.0.3) als Zeile darunter, wenn es eng ist rechts in
            // der Ueberschrift (RowBox.TotalBelow).
            y += 6f;
            if (b.TotalBelow)
            {
                ui.StashCaption.alignment = TextAlignmentOptions.Center;
                Put(ui.StashCaption.rectTransform, 0f, y, w, 16f);
                ui.Total.alignment = TextAlignmentOptions.Center;
                ui.Total.fontSize = 13f;
                Put(ui.Total.rectTransform, 0f, RowLayout.TotalTop(b, homeCount, stashCount), w, RowLayout.TotalLineH);
            }
            else
            {
                ui.StashCaption.alignment = TextAlignmentOptions.Left;
                Put(ui.StashCaption.rectTransform, 0f, y, w * 0.35f, 16f);
                ui.Total.alignment = TextAlignmentOptions.Right;
                ui.Total.fontSize = 11f;
                Put(ui.Total.rectTransform, w * 0.35f, y, w * 0.65f, 16f);
            }
            y += 20f;
            float sx0 = (w - 6.5f * Sqrt3 * R) / 2f;
            for (int i = 0; i < stashCount; i++)
            {
                int row = i / GemStash.RowSize, col = i % GemStash.RowSize;
                PlaceHex(hexes[StashId(i)], sx0 + Sqrt3 * R * (col + (row % 2 == 1 ? 1f : 0.5f)), y + R + 1.5f * R * row, R, gap);
            }

            fBoxBottom.SetValue(panel, b.Top + y);
            fBoxLeft.SetValue(panel, b.Left);
            fBoxWidth.SetValue(panel, w);
            fBoardTopY.SetValue(panel, b.Top);
            Dirty(panel);
        }

        static readonly Vector3[] cornersRoot = new Vector3[4], cornersCanvas = new Vector3[4];

        /// <summary>Hoechste Inhaltshoehe, mit der das Fenster in den Bildschirm passt (RowLayout.MaxContentH): misst den
        /// freien Platz ueber und unter dem PoV-Fenster bis zum Rand der Leinwand. 0 = unbekannt.</summary>
        static float ScreenLimit(RectTransform root, float scale, bool homes)
        {
            Canvas cv = root.GetComponentInParent<Canvas>();
            var crt = cv == null ? null : cv.rootCanvas.transform as RectTransform;
            float s = root.lossyScale.y;
            if (crt == null || s <= 0f) return 0f;
            root.GetWorldCorners(cornersRoot);       // 0 unten links, 1 oben links
            crt.GetWorldCorners(cornersCanvas);
            float up = (cornersCanvas[1].y - cornersRoot[1].y) / s, down = (cornersRoot[0].y - cornersCanvas[0].y) / s;
            return RowLayout.MaxContentH(root.rect.height, up, down, scale, homes);
        }

        /// <summary>Seitenlaenge fuer den Gem in der Hand (wie PoVs Zieh-Bild: 1,4 x Radius), in Einheiten von space, mit der
        /// Vergroesserung des Boards (SeneaL-Bridge). 0 = kein Fenster.</summary>
        internal static float HandSide(Transform space)
        {
            object panel = fCurrent == null ? null : fCurrent.GetValue(null);
            var board = panel == null ? null : fBoard.GetValue(panel) as RectTransform;
            if (board == null || space == null || space.lossyScale.y <= 0f) return 0f;
            return (float)fHexR.GetValue(panel) * 1.4f * board.lossyScale.y / space.lossyScale.y;
        }

        static FieldInfo fGwIt, fGwBoard, fGwScale, fGwW, fGwH;
        static bool gwBound;

        /// <summary>PoV-Fenster beim Oeffnen unter der Bridge: ihr Dialog-Startwert (Window.W/H) minus Rahmen; sonst 584 x 668.</summary>
        static void BridgeOpening(out float w, out float h)
        {
            w = RowLayout.BridgeOpenW;
            h = RowLayout.BridgeOpenH;
            try
            {
                object it = fGwIt == null ? null : fGwIt.GetValue(null);
                if (it == null || fGwW == null || fGwH == null || fGwW.FieldType != typeof(float) || fGwH.FieldType != typeof(float)) return;
                float dw = (float)fGwW.GetValue(it) - RowLayout.BridgeFrameW, dh = (float)fGwH.GetValue(it) - RowLayout.BridgeFrameH;
                if (dw >= 300f && dh >= 400f) { w = dw; h = dh; }
            }
            catch (Exception e) { PoVGemRowsPlugin.log.LogWarning("SeneaL-Bridge: Startfenster nicht lesbar: " + e.GetBaseException().Message); fGwW = null; }
        }

        /// <summary>1 = PoVs eigenes Fenster; sonst die Vergroesserung, mit der die SeneaL-Bridge das Board zeigt
        /// (GemWindow.BoardScale, 1,25). Erkannt schon beim ersten Anordnen ueber GemWindow.It.Board == dieses Fenster
        /// (die Bridge haengt das Board erst nach dem ersten Fit um); sonst am umgehaengten Board.</summary>
        static float BridgeScale(object panel, RectTransform root, RectTransform board)
        {
            if (!gwBound)
            {
                gwBound = true;
                Type gw = AccessTools.TypeByName("SeneaLUI.PovSkills.GemWindow");
                if (gw != null)
                {
                    fGwIt = AccessTools.Field(gw, "It"); fGwBoard = AccessTools.Field(gw, "Board"); fGwScale = AccessTools.Field(gw, "BoardScale");
                    fGwW = AccessTools.Field(gw, "W"); fGwH = AccessTools.Field(gw, "H");   // geerbt von Window (Startgroesse des Dialogs)
                }
            }
            try
            {
                object it = fGwIt == null ? null : fGwIt.GetValue(null);
                if (it != null && fGwBoard != null && ReferenceEquals(fGwBoard.GetValue(it), panel))
                    return fGwScale != null && fGwScale.FieldType == typeof(float) ? Math.Max(1f, (float)fGwScale.GetValue(null)) : 1.25f;
            }
            catch (Exception e) { PoVGemRowsPlugin.log.LogWarning("SeneaL-Bridge nicht lesbar: " + e.GetBaseException().Message); fGwIt = null; }
            Transform holder = board == null ? null : board.parent;
            return holder != null && holder != root ? Math.Max(1f, holder.localScale.y) : 1f;
        }

        // ---- Anzeige ----

        static void RefreshPostfix(object __instance)
        {
            if (Off) return;
            Ui ui;
            if (!uis.TryGetValue(__instance, out ui)) return;
            try
            {
                var budget = fBudget.GetValue(__instance) as TMP_Text;
                if (budget != null) budget.text = StripCapacity(budget.text);
                SyncStash();
                if (Math.Max(GemStash.Size, cacheStash.Count) != ui.ArrangedStash) Arrange(__instance, ui);   // Extra-Reihen kamen oder gingen
                GemHandView.Ensure((Transform)fRoot.GetValue(__instance));   // Gem in der Hand (1.0.3), im Canvas des Fensters
                object st = Pov.StateNow();
                if (st == null) return;
                object sc = PovUi.SchemeNow();
                IDictionary nodes = sc == null ? null : Pov.NodesOf(sc);
                IDictionary cells = Pov.CellsOf(st);
                int next = RowUnlock.NextLocked(Pov.UnlockedOf(st));
                for (int r = 0; r < Rows.RowCount; r++)
                {
                    string main = Rows.Id(r, 0);
                    TMP_Text status = ui.Status[r], dps = ui.Dps[r];
                    if (!RowUnlock.IsRowOpen(st, r))
                    {
                        bool isNext = r == next;
                        status.text = isNext ? Pov.L("gemrows.status.next", "Locked · 1 chisel") : Pov.L("gemrows.status.locked", "Locked");
                        status.color = isNext ? ui.Accent : new Color(0.55f, 0.55f, 0.55f);
                        ui.Num[r].color = status.color;
                        dps.text = "";
                        if (ui.DpsTip[r] != null) ui.DpsTip[r].Set("", "", null, Vector2.zero);
                        continue;
                    }
                    ui.Num[r].color = ui.Body;
                    object node = nodes != null && nodes.Contains(main) ? nodes[main] : null;
                    object gem = cells.Contains(main) ? cells[main] : null;
                    object def = Pov.DefOf(gem);
                    bool works;
                    status.text = StatusOf(gem, node, out works) + StatusExtras(def, nodes, r);
                    status.color = works ? ui.Body : new Color(1f, 0.45f, 0.38f);
                    // DPS nur fuer Gems, die selbst treffen (oder in diesem Kampf schon trafen); Auren und Flueche bleiben leer
                    bool showDps = gem != null && (RowView.DealsDamage(def) || DpsMeter.Log.Stats(r) != null);
                    dps.text = showDps ? DpsMeter.Text(r) : "";
                    if (ui.DpsTip[r] != null)
                    {
                        string tip = showDps ? DpsMeter.Tip(r) : null;
                        if (!showDps) ui.DpsTip[r].Set("", "", null, Vector2.zero);
                        else ui.DpsTip[r].Set(tip == null ? "" : Pov.L("gemrows.dps", "Damage per second"),
                            tip ?? Pov.L("gemrows.dps.none", "No hits from this row in the last fight"), null, Vector2.zero);
                    }
                }
                if (ui.Total != null) ui.Total.text = DpsMeter.TotalLine();
                ShowLooks(__instance, st, nodes);
            }
            catch (Exception e) { PoVGemRowsPlugin.log.LogError("Gem-Fenster (Anzeige): " + e); }
        }

        /// <summary>" · Aura · 40 eitr" hinter dem Zustand (1.0.3): PoVs Art des Haupt-Gems und das Eitr, das die Reihe
        /// reserviert (aufgerundet wie PoVs "Reserved eitr").</summary>
        static string StatusExtras(object def, IDictionary nodes, int row)
        {
            if (def == null) return "";
            string kind = RowView.Kind(def), s = "";
            int eitr = Mathf.CeilToInt(RowView.Reserve(nodes, row));
            if (kind.Length > 0) s += "<color=#a99b80> · " + kind + "</color>";
            if (eitr > 0) s += "<color=#a99b80> · </color><color=#7fb6ff>" + string.Format(Pov.L("gemrows.eitr", "{0} eitr"), eitr) + "</color>";
            return s;
        }

        // ---- Leuchten statt Strich, Ziele des Gems in der Hand (1.0.3) ----

        static readonly ConditionalWeakTable<object, Image> glows = new ConditionalWeakTable<object, Image>();
        static readonly Color CSupport = new Color(0.33f, 0.86f, 0.80f), CTrigger = new Color(1f, 0.58f, 0.22f),
            CTarget = new Color(1f, 0.82f, 0.35f);
        static int viewReady;   // 0 = ungeprueft, 1 = ja, -1 = PoV-Teile fehlen

        /// <summary>Fenster neu zeichnen lassen (z. B. wenn ein Gem in die Hand kommt).</summary>
        internal static void Touch() { if (!Off && fSeen != null) Dirty(null); }

        static void ShowLooks(object panel, object st, IDictionary nodes)
        {
            if (viewReady == 0)
            {
                string miss = ViewMissing();
                viewReady = miss == null ? 1 : -1;
                if (miss != null) PoVGemRowsPlugin.log.LogWarning("Gem-Fenster: kein Leuchten, es fehlen " + miss);
            }
            if (viewReady < 0) return;
            // PoVs Verbindungsstriche: in Reihen ersetzt durch das Leuchten (Spieltest 04.12.: "nicht diesen strich")
            var links = fLinks.GetValue(panel) as RectTransform;
            if (links != null && links.gameObject.activeSelf) links.gameObject.SetActive(false);
            string cand = RowView.Candidate(PovUi.Dragging(), PovUi.Lifted(), fHover.GetValue(panel) as string);
            object held = cand == null ? null : Pov.DefOf(Pov.At(st, cand));
            Dictionary<string, int> looks = RowView.Looks(nodes, st, held);
            var hexes = (IDictionary)fHexes.GetValue(panel);
            foreach (DictionaryEntry e in hexes)
            {
                var hv = e.Value as Component;
                int look;
                if (hv != null) Paint(hv, looks.TryGetValue((string)e.Key, out look) ? look : 0);
            }
        }

        /// <summary>Schein hinter dem Sechseck (PoVs Sechseck-Flaeche, etwas groesser, halb durchsichtig) und Rand in der Farbe;
        /// freie Plaetze nur mit goldenem Rand. Den Rand setzt PoVs Show bei jedem Neuzeichnen zurueck.</summary>
        static void Paint(Component hv, int look)
        {
            Image glow;
            if (!glows.TryGetValue(hv, out glow) || glow == null)
            {
                if (look == 0) return;
                var go = new GameObject("PoVGemRows Glow", typeof(RectTransform));
                go.layer = hv.gameObject.layer;
                go.transform.SetParent(hv.transform, false);
                go.transform.SetAsFirstSibling();
                var rt = (RectTransform)go.transform;
                rt.anchorMin = new Vector2(-0.14f, -0.14f);
                rt.anchorMax = new Vector2(1.14f, 1.14f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                glow = go.AddComponent<Image>();
                glow.sprite = mFillSprite.Invoke(null, null) as Sprite;
                glow.raycastTarget = false;
                glows.Remove(hv);
                glows.Add(hv, glow);
            }
            if (look == 0) { if (glow.enabled) glow.enabled = false; return; }
            Color c = look == RowView.LookSupport ? CSupport : look == RowView.LookTrigger ? CTrigger : CTarget;
            glow.enabled = look != RowView.LookFree;
            glow.color = new Color(c.r, c.g, c.b, 0.55f);
            var rim = fHexRim.GetValue(hv) as Image;
            if (rim != null) rim.color = look == RowView.LookFree ? new Color(c.r, c.g, c.b, 0.8f) : c;
        }

        static string StatusOf(object gem, object node, out bool works)
        {
            works = false;
            if (gem == null) return Pov.L("gemrows.status.empty", "Empty");
            if (node == null) return Pov.L("gemrows.status.inactive", "Inactive");
            int state = Pov.NodeState(node);
            if (state == 0) { works = true; return Pov.L("gemrows.status.on", "Active"); }
            List<string> why = Pov.NodeWhy(node);
            if (why != null && why.Count > 0 && !string.IsNullOrEmpty(why[0])) return why[0];
            switch (state)
            {
                case 1: return Pov.L("gemrows.status.idle", "Idle");
                case 2: return Pov.L("gemrows.status.off", "Off");
                case 3: return Pov.L("gemrows.status.suspended", "Suspended");
                default: return Pov.L("gemrows.status.blocked", "Not working");
            }
        }

        // Unbekannte Gems im Gem-Inventar (Mod entfernt): Platz belegt, aber kein Gem - mit "?" markieren.
        static void ShowPostfix(object __instance)
        {
            if (Off) return;
            try
            {
                int s = StashSlot(Pov.CellId(fHexCell.GetValue(__instance)));
                if (s < 0) return;
                SyncStash();
                if (s >= cacheStash.Count || cacheInst[s] != null || string.IsNullOrEmpty(cacheStash.Slots[s])) return;
                var rank = fHexRank.GetValue(__instance) as TMP_Text;
                if (rank == null) return;
                rank.gameObject.SetActive(true);
                rank.text = "?";
            }
            catch (Exception e) { PoVGemRowsPlugin.log.LogWarning("Gem-Fenster (Platz): " + e.Message); }
        }

        // ---- Bedienung ----

        static bool ClickPrefix(object __instance, string __0, PointerEventData.InputButton __1)
        {
            if (Off) return true;
            try { return !Click(__instance, __0, __1); }
            catch (Exception e) { PoVGemRowsPlugin.log.LogError("Gem-Fenster (Klick): " + e); return false; }
        }

        /// <summary>true = erledigt, PoVs Click laeuft nicht.</summary>
        static bool Click(object panel, string cell, PointerEventData.InputButton button)
        {
            Player p = Player.m_localPlayer;
            if (p == null || cell == null) return false;
            bool unlockMode = (bool)fUnlockMode.GetValue(null);
            InventoryGui gui = InventoryGui.instance;
            ItemDrop.ItemData held = PovUi.DragItem(gui);
            int slot = StashSlot(cell);
            if (slot >= 0)
            {
                if (unlockMode) { fUnlockMode.SetValue(null, false); Dirty(panel); return true; }
                string lifted = PovUi.Lifted();
                if (lifted != null)
                {
                    PovUi.DropHand();
                    // 1.0.4: PoVs Drop leert nur die Hand; Valheims Zeigerbild blieb bis zum naechsten Klick stehen
                    // ("Drop item Fireball" im Log, ohne Wirkung). Danach erkennt PoVs KeepOnCursor den Gem nicht mehr als
                    // gehalten und laesst das Abraeumen zu.
                    PovUi.ClearDragItem(gui);
                    RowToStash(lifted, slot);
                }
                else if (button == PointerEventData.InputButton.Right) GemStash.ToBag(slot);
                else if (held != null && PovUi.IsGemItem(held)) { if (GemStash.FromBag(held, slot) == null) PovUi.ClearDragItem(gui); }
                Dirty(panel);
                return true;   // auch ein blosser Linksklick: PoVs Weg (Toggle, Auswahl) gilt nur fuer Board-Zellen
            }
            if (!Rows.IsRowCell(cell)) return false;
            object st = Pov.StateNow();
            if (st == null) return false;
            if (button == PointerEventData.InputButton.Right)
            {
                if (unlockMode || PovUi.Lifted() != null || held != null || !Pov.CellsOf(st).Contains(cell)) return false;
                GemStash.FromRow(cell, -1);
                Dirty(panel);
                return true;
            }
            if (!Pov.IsOpen(st, cell))
            {
                if (!unlockMode) return false;   // PoV meldet "gesperrt"
                RowUnlock.UnlockNext();
                if (PovUi.Chisels(p) <= 0) fUnlockMode.SetValue(null, false);
                Dirty(panel);
                return true;
            }
            return false;
        }

        /// <summary>Gem aus einer Reihe auf einen Platz; ist der Platz belegt, tauschen beide.</summary>
        static void RowToStash(string cell, int slot)
        {
            if (!Rows.IsRowCell(cell)) return;   // verliehene Gems (home:) bleiben in ihrer Zelle
            Player p = Player.m_localPlayer;
            GemStash s = p == null ? null : GemStash.Load(p);
            if (s != null && slot < s.Count && !string.IsNullOrEmpty(s.Slots[slot])) GemStash.ToRow(slot, cell);
            else GemStash.FromRow(cell, slot);
        }

        static bool DroppedPrefix(object __instance, string __0, string __1)
        {
            if (Off) return true;
            int fs = StashSlot(__0), ts = StashSlot(__1);
            if (__0 == null || (fs < 0 && ts < 0)) return true;
            try
            {
                if (fs >= 0 && __1 == null) GemStash.ToBag(fs);
                else if (fs >= 0 && ts >= 0) GemStash.SwapSlots(fs, ts);
                else if (fs >= 0) { if (Rows.IsRowCell(__1)) GemStash.ToRow(fs, __1); }
                else RowToStash(__0, ts);
            }
            catch (Exception e) { PoVGemRowsPlugin.log.LogError("Gem-Fenster (Ziehen): " + e); }
            Dirty(__instance);
            return false;
        }

        /// <summary>Rechtsklick auf einen Gem in der Tasche: ins Gem-Inventar statt in die erste freie Board-Zelle.</summary>
        static bool QuickPlacePrefix(ItemDrop.ItemData __0, ref string __result)
        {
            if (Off) return true;
            try { __result = GemStash.FromBag(__0, -1); }
            catch (Exception e) { PoVGemRowsPlugin.log.LogError("Gem-Inventar (Rechtsklick): " + e); __result = "error"; }
            Dirty(null);
            return false;
        }
    }
}
