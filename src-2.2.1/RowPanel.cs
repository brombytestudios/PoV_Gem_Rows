// PoV Gem Rows: PoVs Gem-Fenster (GemBoardPanel) als Reihen-Fenster (Entwurf Abschnitt 5).
// PoV baut das Fenster wie immer (Kopf, Holz, Sechsecke fuer GemBoard.Cells = Reihen-Zellen). Danach:
// - Build-Postfix: 32 Gem-Inventar-Plaetze als eigene HexView (Zellen gstash:0..31, auch in `hexes`, damit die
//   SeneaL-Bridge sie mit dem Gamepad findet), je Reihe Nummer, Status und DPS, Ueberschrift des Gem-Inventars.
// - Layout-Postfix: alles neu anordnen (Ablage verliehener Gems oben, 10 Reihen, Gem-Inventar darunter, seit 1.0.5 als Raster
//   8 x 4 mit quadratischen Plaetzen in Inventargroesse; seit 1.0.1
//   mit voruebergehenden Extra-Reihen, StashViews legt deren Plaetze an und raeumt sie wieder ab). Seit 1.0.2 ist das
//   Board-Rechteck kompakt und hoechstens bildschirmhoch (RowLayout): die SeneaL-Bridge setzt die Fenstergroesse aus ihm.
//   Seit 1.0.5 haengt diese Groesse nur an festen Werten, und Gem Rows belegt Window.W/H der Bridge vor (feste Groesse ab Bild 0).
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
            // 2.0.0: Freischalt-Leiste (0-5 Support-Spalten 1-6, 6-9 Ring-Zellen 3-6) und Aura-Bereich
            public readonly BarIcon[] Bar = new BarIcon[BarCount];
            public TMP_Text AuraCaption, AuraStatus, AuraNote;
            public RectTransform AuraBox;
            // 2.0.4 (Entwurf A): "Auras"/"Supports" links im Aura-Bereich, Kosten-Fenster, letzte Anordnung
            public TMP_Text AuraLabel, SupportLabel;
            public CostWin Cost;
            public RowBox Box;
            public bool HasBox;
            public float BarSeen = -1f;
            // 2.1.0: Ziele je Support im Aura-Bereich. Pips[Aura k, Support-Spalte i]; Picking = Support-Platz in der Zielwahl
            // (rb0..5) oder null, PickingIid = sein Gem beim Start (zieht er um oder geht er, endet die Zielwahl).
            public readonly Image[,] Pips = new Image[Rows.AuraCount, Rows.AuraCount];
            public string Picking, PickingIid;
            public RectTransform Root;
            public object Panel;   // das PoV-Fenster (Schluessel der Tabelle uis; ein Wert dort haelt ihn nicht am Leben)
        }

        // 2.1.0: feste Farbe je Support-Spalte des Aura-Bereichs (Rand des Supports, Punkte unter den Auren)
        static readonly Color[] SlotColours =
        {
            new Color(0.35f, 0.66f, 1f), new Color(1f, 0.62f, 0.26f), new Color(0.73f, 0.5f, 1f),
            new Color(0.48f, 0.85f, 0.56f), new Color(1f, 0.44f, 0.68f), new Color(0.91f, 0.88f, 0.78f)
        };
        static readonly Color PipOff = new Color(0.33f, 0.3f, 0.25f, 0.95f);

        /// <summary>2.0.4: Haken (zwei Balken, keine Schrift noetig), Kreuz oder PoVs Schloss.</summary>
        class Glyph
        {
            public RectTransform Rt;
            public Image A, B, Lock;
            public float Side = 12f;
        }
        const int GlyphCheck = 0, GlyphLock = 1, GlyphCross = 2;

        /// <summary>2.0.4 (Entwurf A): Kosten-Fenster unter der Leiste - Titel, je Posten Bild, Name, Bestand / Bedarf und Haken
        /// oder Kreuz, Hinweis, Unlock-Knopf.</summary>
        class CostWin
        {
            public GameObject Go;
            public RectTransform Rt, Frame, ButtonRt;
            public TMP_Text Title, Note, ButtonLabel;
            public Button Button;
            public readonly CostRow[] Rows = new CostRow[CostRowsMax];
            public Step? Step;
            public int Lines;
        }
        class CostRow
        {
            public Image Icon;
            public TMP_Text Name, Value;
            public Glyph Tick;
        }
        const int CostRowsMax = 7;

        // 2.0.2 (Spieltest 2.0.1, 05.12.): PoVs Beschriftungsart Accent (3) kopiert unter SeneaL Schrift und Material eines
        // Textes, der dort nicht sichtbar rendert - "Auras" und "Gem inventory" fehlten in beiden Screenshots. Name (1) wie
        // "Total DPS" ist sichtbar und ebenfalls golden.
        const int CaptionKind = 1;

        const int BarCount = 10;

        /// <summary>Symbol der Freischalt-Leiste: Feld mit Rahmen wie ein Taschenplatz (2.0.1, hellt beim Zeigen auf), darin das
        /// Bild (Brand bzw. Ring), Strich unten (gruen offen, gold bezahlbar, sonst dunkel), bei Ringen die Nummer.</summary>
        class BarIcon
        {
            public Step Step;
            public RectTransform Rt;
            public Image Frame, Icon;
            public Glyph Mark;   // 2.0.4: Haken oder Schloss (bis 2.0.3 Farbstrich)
            public TMP_Text Badge;
            public UITooltip Tip;
        }

        static Step BarStep(int i) { return i < 6 ? Unlocks.ColumnStep(i + 1) : Step.Ring3 + (i - 6); }

        static readonly ConditionalWeakTable<object, Ui> uis = new ConditionalWeakTable<object, Ui>();

        static FieldInfo fRoot, fBoard, fBoardBox, fLinks, fBudget, fHexes, fHomes, fHomeCaption, fHomeFont, fHexR, fHexGap,
            fSeen, fBoxBottom, fBoxLeft, fBoxWidth, fBoardTopY, fUnlockMode, fGui, fCurrent, fHexCell, fHexRank, fHexTip;
        static MethodInfo mLabel, mBagSide, mHexPlace, mHexInit;
        static Type kindType;

        const float Sqrt3 = 1.732051f;

        // ---- Anzeige-Teile fuer Leuchten und Ziele (1.0.3), optional: fehlt eines, bleibt nur das Leuchten weg ----
        static FieldInfo fHover, fHexRim, fHexFill;
        static MethodInfo mFillSprite;
        static bool viewBound;

        static void BindView()
        {
            if (viewBound) return;
            viewBound = true;
            fHover = Pov.PanelType == null ? null : AccessTools.Field(Pov.PanelType, "hover");
            fHexRim = Pov.HexViewType == null ? null : AccessTools.Field(Pov.HexViewType, "rim");
            fHexFill = Pov.HexViewType == null ? null : AccessTools.Field(Pov.HexViewType, "fill");
            mFillSprite = Pov.PanelType == null ? null : AccessTools.PropertyGetter(Pov.PanelType, "Fill");
        }

        /// <summary>null = alle Anzeige-Teile in PoV gefunden, sonst die fehlenden.</summary>
        public static string ViewMissing()
        {
            BindView();
            var miss = new List<string>();
            if (fHover == null || fHover.FieldType != typeof(string)) miss.Add("GemBoardPanel.hover");
            if (fHexRim == null || fHexRim.FieldType != typeof(Image)) miss.Add("HexView.rim");
            if (fHexFill == null || fHexFill.FieldType != typeof(Image)) miss.Add("HexView.fill");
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
            fHexCell = F(H, "Cell", miss); fHexRank = F(H, "rank", miss); fHexTip = F(H, "tip", miss);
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
                Pov.M(Pov.GemPlayerType, "QuickPlace"), Pov.M(Pov.HexViewType, "Tip"),
            };
        }

        public static int Install(Harmony h)
        {
            BindPanel();
            string[] patches = { "BuildPostfix", "LayoutPostfix", "RefreshPostfix", "ClickPrefix", "DroppedPrefix", "ShowPostfix", "AtPrefix", "IsOpenPrefix", "QuickPlacePrefix", "TipPostfix" };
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
            __result = StashAt(s);
            return false;
        }

        // 2.0.5: eigene Methode, damit BoardState.At fuer Reihen-Zellen ohne Player auskommt (Offline-Test von PoVs Bind-Suche;
        // im Spiel gleich wie bisher)
        [MethodImpl(MethodImplOptions.NoInlining)]
        static object StashAt(int s)
        {
            if (Player.m_localPlayer == null) return null;
            SyncStash();
            return s < cacheInst.Count ? cacheInst[s] : null;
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
                ui.StashCaption = Label(__instance, board, Pov.L("gemrows.stash", "Gem inventory"), 13f, TextAlignmentOptions.Center, CaptionKind);
                ui.StashCaption.richText = true;
                ui.StashCaption.overflowMode = TextOverflowModes.Overflow;   // 2.0.3: Truncate blendete die Zeile aus, wenn sie nicht in die Hoehe passte
                ui.Total = Label(__instance, board, "", 13f, TextAlignmentOptions.Center, 1);
                // 2.0.0: Aura-Bereich (Ueberschrift, Zustand rechts der Auren, Hinweis rechts der Supports, eigener Rahmen)
                ui.AuraCaption = Label(__instance, board, "", 13f, TextAlignmentOptions.Left, CaptionKind);
                ui.AuraCaption.richText = true;
                ui.AuraCaption.overflowMode = TextOverflowModes.Overflow;
                ui.AuraStatus = Label(__instance, board, "", 12f, TextAlignmentOptions.Left, 2);
                ui.AuraStatus.richText = true;
                // 2.1.0: neuer Schluessel (bis 2.0.6 "Supports here work on every aura here" - gilt nur noch ohne gewaehlte Ziele)
                ui.AuraNote = Label(__instance, board, Pov.L(AuraNoteKey, AuraNoteEn), 11f, TextAlignmentOptions.Left, 2);
                for (int k = 0; k < Rows.AuraCount; k++)
                    for (int i = 0; i < Rows.AuraCount; i++)
                    {
                        ui.Pips[k, i] = GlyphBar(board, "PoVGemRows AuraPip");
                        ui.Pips[k, i].enabled = false;
                    }
                ui.Root = fRoot.GetValue(__instance) as RectTransform;
                ui.Panel = __instance;
                var frame = fBoardBox.GetValue(__instance) as RectTransform;
                if (frame != null)
                {
                    // 2.0.1 (Spieltest, Befund 1): am Board, nicht an der PoV-Wurzel - die Bridge skaliert nur board, boardBox
                    // und links (ScaleBoard); ganz hinten, damit Sechsecke und Texte darueber liegen
                    GameObject copy = UnityEngine.Object.Instantiate(frame.gameObject, board, false);
                    copy.name = "PoVGemRows AuraBox";
                    copy.transform.SetAsFirstSibling();
                    foreach (Graphic g in copy.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
                    ui.AuraBox = (RectTransform)copy.transform;
                }
                // 2.0.4 (Entwurf A): "Auras"/"Supports" links vor den Spalten (schrumpft bei kleinen Zellen)
                ui.AuraLabel = SideLabel(__instance, board, Pov.L("gemrows.aura.label", "Auras"));
                ui.SupportLabel = SideLabel(__instance, board, Pov.L("gemrows.aura.supports", "Supports"));
                for (int i = 0; i < BarCount; i++) ui.Bar[i] = MakeBarIcon(__instance, board, BarStep(i), tipSource, i >= 6 ? (i - 3).ToString() : null, ui);
                ui.Cost = MakeCost(__instance, board, ui);   // zuletzt: liegt ueber allem
                uis.Remove(__instance);
                uis.Add(__instance, ui);
            }
            catch (Exception e) { PoVGemRowsPlugin.log.LogError("Gem-Fenster (Aufbau): " + e); }
        }

        // ---- Freischalt-Leiste (2.0.0) ----

        static readonly Color MarkOpen = new Color(0.45f, 0.85f, 0.45f), MarkLocked = new Color(0.85f, 0.52f, 0.25f, 0.95f),
            MarkMissing = new Color(1f, 0.48f, 0.42f), Selected = new Color(1f, 0.86f, 0.5f);

        static BarIcon MakeBarIcon(object panel, RectTransform board, Step s, GameObject tipSource, string badge, Ui ui)
        {
            var go = new GameObject("PoVGemRows Unlock " + s, typeof(RectTransform));
            go.layer = board.gameObject.layer;
            go.transform.SetParent(board, false);
            var bi = new BarIcon { Step = s, Rt = (RectTransform)go.transform };
            // 2.0.1 (Spieltest, Befund 2): Rahmen wie ein Platz im Gem-Inventar, damit man sieht, dass man klicken kann
            bi.Frame = go.AddComponent<Image>();
            Sprite sp;
            Color col;
            SlotLook(panel, out sp, out col);
            bi.Frame.sprite = sp;
            bi.Frame.type = sp != null && sp.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            bi.Frame.color = Color.white;   // die Farbe kommt aus der Tonung des Buttons (normal = Platzfarbe)
            bi.Frame.raycastTarget = true;
            var icon = new GameObject("Icon", typeof(RectTransform));
            icon.layer = go.layer;
            icon.transform.SetParent(go.transform, false);
            bi.Icon = icon.AddComponent<Image>();
            bi.Icon.preserveAspect = true;
            bi.Icon.raycastTarget = false;
            var button = go.AddComponent<Button>();
            button.targetGraphic = bi.Frame;
            button.transition = Selectable.Transition.ColorTint;   // beim Zeigen golden aufhellen
            ColorBlock cb = button.colors;
            Color gold = new Color(0.95f, 0.75f, 0.35f, Mathf.Max(col.a, 0.85f));
            cb.normalColor = col;
            cb.highlightedColor = Color.Lerp(col, gold, 0.55f);
            cb.pressedColor = Color.Lerp(col, gold, 0.35f);
            cb.selectedColor = col;
            cb.disabledColor = col;
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            button.colors = cb;
            button.navigation = new Navigation { mode = Navigation.Mode.None };   // Gamepad: Ringe und Spalten nur per Maus (Ruling)
            button.onClick.AddListener(delegate { OnStep(ui, s); });   // 2.0.4: Kosten-Fenster (Entwurf A)
            if (tipSource != null)
            {
                bi.Tip = go.AddComponent<UITooltip>();
                bi.Tip.m_tooltipPrefab = tipSource;
            }
            bi.Mark = MakeGlyph(go.transform);
            if (badge != null)
            {
                bi.Badge = Label(panel, go.transform, badge, 10f, TextAlignmentOptions.TopRight, 1);   // 2.0.4: oben rechts, unten sitzt die Marke
                bi.Badge.fontStyle = FontStyles.Bold;
            }
            return bi;
        }

        static void PlaceBar(Ui ui, RowBox b)
        {
            float slot = RowLayout.BarSlotSide(b), side = RowLayout.BarIconSide(b), y = RowLayout.BarIconY(b), pad = (slot - side) / 2f, ms = RowLayout.BarMarkSide(b);
            for (int i = 0; i < BarCount; i++)
            {
                BarIcon bi = ui.Bar[i];
                if (bi == null) continue;
                float x = i < 6 ? RowLayout.BrandX(b, i + 1) : RowLayout.RingX(b, i - 6);
                Put(bi.Rt, x - slot / 2f, y - slot / 2f, slot, slot);
                Put(bi.Icon.rectTransform, pad, pad, side, side);
                // 2.0.4 (Entwurf A): Haken bzw. Schloss mittig auf der Unterkante des Felds, Ring-Nummer oben rechts
                Put(bi.Mark.Rt, slot / 2f - ms / 2f, slot - ms / 2f, ms, ms);
                bi.Mark.Side = ms;
                if (bi.Badge != null) Put(bi.Badge.rectTransform, 0f, 0f, slot - 2f, slot * 0.55f);
            }
        }

        static float barForced;
        static void ForceBar() { barForced = 1f; Touch(); }

        /// <summary>Bild, Farbe, Strich und Tooltip der Leiste; hoechstens zweimal je Sekunde (zaehlt Items in der Tasche).</summary>
        static void RefreshBar(Ui ui, Player p)
        {
            if (p == null) return;
            float now = Time.unscaledTime;
            if (barForced == 0f && ui.BarSeen >= 0f && now - ui.BarSeen < 0.5f) return;
            ui.BarSeen = now;
            barForced = 0f;
            UnlockState u = Unlocks.Of(p);
            int level = Pov.CharacterLevel();
            for (int i = 0; i < BarCount; i++)
            {
                BarIcon bi = ui.Bar[i];
                if (bi == null) continue;
                if (bi.Icon.sprite == null)
                {
                    Sprite sp = i >= 6 ? UnlockShop.Icon("PT_RingIron") : null;
                    bi.Icon.sprite = sp ?? UnlockShop.Icon(UnlockDefaults.Brand(bi.Step));
                }
                bool open = u.Has(bi.Step);
                List<string> miss;
                bool payable = !open && UnlockShop.Block(u, UnlockConfig.CostOf(bi.Step), k => UnlockShop.Have(p, k), level, out miss) == null;
                bi.Icon.color = open ? Color.white : payable ? new Color(1f, 1f, 1f, 0.9f) : new Color(0.55f, 0.55f, 0.55f, 0.55f);
                int mk = UnlockShop.MarkOf(open, payable);   // 2.0.4 (Entwurf A): Haken offen, Schloss zu (gold = bezahlbar)
                ShowGlyph(bi.Mark, mk == UnlockShop.MarkCheck ? GlyphCheck : GlyphLock, mk == UnlockShop.MarkCheck ? MarkOpen : mk == UnlockShop.MarkLockReady ? ui.Accent : MarkLocked);
                bi.Frame.color = ui.Cost != null && ui.Cost.Step.HasValue && ui.Cost.Step.Value == bi.Step ? Selected : Color.white;
                if (bi.Badge != null) bi.Badge.color = open ? MarkOpen : ui.Body;
                if (bi.Tip != null)
                {
                    string topic, text;
                    UnlockShop.Tip(p, bi.Step, out topic, out text);
                    bi.Tip.Set(topic, text, null, Vector2.zero);
                }
            }
            RefreshCost(ui, p);
        }

        // ---- 2.0.4 (Entwurf A): Haken/Schloss und Kosten-Fenster ----

        static Image GlyphBar(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();   // ohne Sprite: gefuelltes Rechteck, gefaerbt
            img.raycastTarget = false;
            return img;
        }

        static Glyph MakeGlyph(Transform parent)
        {
            var go = new GameObject("PoVGemRows Mark", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var g = new Glyph { Rt = (RectTransform)go.transform };
            g.A = GlyphBar(go.transform, "A");
            g.B = GlyphBar(go.transform, "B");
            g.Lock = GlyphBar(go.transform, "Lock");
            g.Lock.preserveAspect = true;
            return g;
        }

        /// <summary>Balken mit Mitte (cx, cy) als Anteil der Seite (y nach unten), Laenge als Anteil, Winkel in Grad.</summary>
        static void PlaceGlyphBar(Image img, float side, float cx, float cy, float len, float angle)
        {
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(cx * side, -cy * side);
            rt.sizeDelta = new Vector2(len * side, Mathf.Max(1.5f, 0.17f * side));
            rt.localEulerAngles = new Vector3(0f, 0f, angle);
        }

        static Sprite lockSprite;
        static int lockTries;
        /// <summary>PoVs Schloss der gesperrten Zellen (GemBoardPanel.LockGlyph), sonst UiKit.Padlock; null = keins.</summary>
        static Sprite LockSprite()
        {
            if (lockSprite != null || lockTries >= 3) return lockSprite;   // hoechstens drei Versuche (PoV legt es spaet an)
            lockTries++;
            foreach (string[] src in new[] { new[] { "PassiveTree.Gems.GemBoardPanel", "LockGlyph" }, new[] { "PassiveTree.UI.UiKit", "Padlock" } })
            {
                try
                {
                    Type t = AccessTools.TypeByName(src[0]);
                    MethodInfo m = t == null ? null : AccessTools.PropertyGetter(t, src[1]);
                    lockSprite = m == null ? null : m.Invoke(null, null) as Sprite;
                }
                catch (Exception e) { PoVGemRowsPlugin.log.LogWarning("Schloss-Bild (" + src[0] + "): " + e.Message); }
                if (lockSprite != null) break;
            }
            return lockSprite;
        }

        /// <summary>Haken, Kreuz oder Schloss (ohne PoVs Schloss-Bild: ein kurzer Strich).</summary>
        static void ShowGlyph(Glyph g, int kind, Color c)
        {
            if (g == null) return;
            float s = g.Side;
            Sprite lk = kind == GlyphLock ? LockSprite() : null;
            bool lockImg = kind == GlyphLock && lk != null;
            g.Lock.gameObject.SetActive(lockImg);
            g.A.gameObject.SetActive(!lockImg);
            g.B.gameObject.SetActive(kind == GlyphCheck || kind == GlyphCross);
            g.A.color = g.B.color = g.Lock.color = c;
            if (lockImg)
            {
                g.Lock.sprite = lk;
                RectTransform rt = g.Lock.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(s, s);
                rt.localEulerAngles = Vector3.zero;
            }
            else if (kind == GlyphCheck)
            {
                PlaceGlyphBar(g.A, s, 0.26f, 0.64f, 0.40f, -45f);
                PlaceGlyphBar(g.B, s, 0.65f, 0.50f, 0.75f, 48f);
            }
            else if (kind == GlyphCross)
            {
                PlaceGlyphBar(g.A, s, 0.5f, 0.5f, 0.8f, 45f);
                PlaceGlyphBar(g.B, s, 0.5f, 0.5f, 0.8f, -45f);
            }
            else PlaceGlyphBar(g.A, s, 0.5f, 0.5f, 0.7f, 0f);
        }

        static TMP_Text SideLabel(object panel, Transform parent, string text)
        {
            TMP_Text t = Label(panel, parent, text, 11f, TextAlignmentOptions.Right, 2);
            t.enableAutoSizing = true;
            t.fontSizeMin = 7f;
            t.fontSizeMax = 11f;
            return t;
        }

        static CostWin MakeCost(object panel, RectTransform board, Ui ui)
        {
            var go = new GameObject("PoVGemRows Cost", typeof(RectTransform));
            go.layer = board.gameObject.layer;
            go.transform.SetParent(board, false);
            var cw = new CostWin { Go = go, Rt = (RectTransform)go.transform };
            Image back = go.AddComponent<Image>();
            back.color = new Color(0.075f, 0.062f, 0.05f, 0.97f);
            back.raycastTarget = true;   // Klicks auf das Fenster gehen nicht an die Zellen darunter
            var frame = fBoardBox.GetValue(panel) as RectTransform;
            if (frame != null)
            {
                GameObject copy = UnityEngine.Object.Instantiate(frame.gameObject, go.transform, false);
                copy.name = "Frame";
                foreach (Graphic g in copy.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
                cw.Frame = (RectTransform)copy.transform;
            }
            cw.Title = Label(panel, go.transform, "", 13f, TextAlignmentOptions.Left, 1);
            cw.Title.overflowMode = TextOverflowModes.Overflow;
            for (int i = 0; i < CostRowsMax; i++)
            {
                var row = new CostRow();
                var icon = new GameObject("Icon" + i, typeof(RectTransform));
                icon.layer = go.layer;
                icon.transform.SetParent(go.transform, false);
                row.Icon = icon.AddComponent<Image>();
                row.Icon.preserveAspect = true;
                row.Icon.raycastTarget = false;
                row.Name = Label(panel, go.transform, "", 11f, TextAlignmentOptions.Left, 2);
                row.Value = Label(panel, go.transform, "", 11f, TextAlignmentOptions.Right, 1);
                row.Value.richText = true;
                row.Tick = MakeGlyph(go.transform);
                cw.Rows[i] = row;
            }
            cw.Note = Label(panel, go.transform, "", 10f, TextAlignmentOptions.TopLeft, 2);
            cw.Note.textWrappingMode = TextWrappingModes.Normal;
            cw.Note.overflowMode = TextOverflowModes.Overflow;
            var bgo = new GameObject("Unlock", typeof(RectTransform));
            bgo.layer = go.layer;
            bgo.transform.SetParent(go.transform, false);
            cw.ButtonRt = (RectTransform)bgo.transform;
            Image bf = bgo.AddComponent<Image>();
            Sprite sp;
            Color col;
            SlotLook(panel, out sp, out col);
            bf.sprite = sp;
            bf.type = sp != null && sp.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            bf.color = Color.white;
            bf.raycastTarget = true;
            cw.Button = bgo.AddComponent<Button>();
            cw.Button.targetGraphic = bf;
            cw.Button.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = cw.Button.colors;
            Color gold = new Color(0.95f, 0.75f, 0.35f, Mathf.Max(col.a, 0.85f));
            cb.normalColor = col;
            cb.highlightedColor = Color.Lerp(col, gold, 0.55f);
            cb.pressedColor = Color.Lerp(col, gold, 0.35f);
            cb.selectedColor = col;
            cb.disabledColor = new Color(col.r, col.g, col.b, col.a * 0.5f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            cw.Button.colors = cb;
            cw.Button.navigation = new Navigation { mode = Navigation.Mode.None };
            cw.Button.onClick.AddListener(delegate { CostBuy(ui); });
            cw.ButtonLabel = Label(panel, bgo.transform, "", 11f, TextAlignmentOptions.Center, 1);
            cw.ButtonLabel.textWrappingMode = TextWrappingModes.Normal;
            cw.ButtonLabel.overflowMode = TextOverflowModes.Overflow;
            go.SetActive(false);
            return cw;
        }

        /// <summary>Lage des Kosten-Fensters aus der letzten Anordnung (RowLayout.CostPanel); geschlossen: aus.</summary>
        static void PlaceCost(Ui ui)
        {
            CostWin cw = ui.Cost;
            if (cw == null) return;
            bool show = cw.Step.HasValue && ui.HasBox;
            if (cw.Go.activeSelf != show) cw.Go.SetActive(show);
            if (!show) return;
            RowBox b = ui.Box;
            float x, y, w, h, p = RowLayout.CostPad;
            RowLayout.CostPanel(b, RowLayout.StepAnchorX(b, cw.Step.Value), cw.Lines, out x, out y, out w, out h);
            Put(cw.Rt, x, y, w, h);
            cw.Rt.SetAsLastSibling();
            if (cw.Frame != null) Put(cw.Frame, -2f, -2f, w + 4f, h + 4f);
            float cy = p;
            Put(cw.Title.rectTransform, p, cy, w - 2f * p, RowLayout.CostTitleH);
            cy += RowLayout.CostTitleH;
            const float valueW = 66f, tick = 12f;
            for (int i = 0; i < CostRowsMax; i++)
            {
                CostRow row = cw.Rows[i];
                bool on = i < cw.Lines;
                row.Icon.gameObject.SetActive(on);
                row.Name.gameObject.SetActive(on);
                row.Value.gameObject.SetActive(on);
                row.Tick.Rt.gameObject.SetActive(on);
                if (!on) continue;
                float ly = cy + i * RowLayout.CostLineH;
                Put(row.Icon.rectTransform, p, ly + 1f, 16f, 16f);
                Put(row.Name.rectTransform, p + 22f, ly, w - 2f * p - 22f - valueW - tick - 8f, RowLayout.CostLineH);
                Put(row.Value.rectTransform, w - p - tick - 4f - valueW, ly, valueW, RowLayout.CostLineH);
                Put(row.Tick.Rt, w - p - tick, ly + 3f, tick, tick);
                row.Tick.Side = tick;
            }
            cy += cw.Lines * RowLayout.CostLineH + RowLayout.CostGap;
            Put(cw.Note.rectTransform, p, cy, w - 2f * p, RowLayout.CostNoteH);
            cy += RowLayout.CostNoteH + RowLayout.CostGap;
            Put(cw.ButtonRt, p, cy, w - 2f * p, RowLayout.CostButtonH);
            Put(cw.ButtonLabel.rectTransform, 4f, 0f, w - 2f * p - 8f, RowLayout.CostButtonH);
        }

        /// <summary>Inhalt des Kosten-Fensters (Bestand zaehlt Tasche und Kisten wie die Leiste); offen geworden: zu.</summary>
        static void RefreshCost(Ui ui, Player p)
        {
            CostWin cw = ui.Cost;
            if (cw == null || !cw.Step.HasValue || p == null) return;
            Step s = cw.Step.Value;
            UnlockState u = Unlocks.Of(p);
            if (u.Has(s)) { CloseCost(ui); return; }
            Cost c = UnlockConfig.CostOf(s);
            List<UnlockLine> lines = UnlockShop.LinesNow(p, s);
            int n = Math.Min(lines.Count, CostRowsMax);
            if (n != cw.Lines) { cw.Lines = n; PlaceCost(ui); }
            cw.Title.text = UnlockShop.Title(s);
            cw.Title.color = ui.Accent;
            for (int i = 0; i < n; i++)
            {
                UnlockLine l = lines[i];
                CostRow row = cw.Rows[i];
                Sprite sp = l.Key == Cost.LevelKey ? null : UnlockShop.Icon(l.Key);
                row.Icon.sprite = sp;
                row.Icon.enabled = sp != null;
                row.Name.text = l.Name;
                row.Value.text = "<color=" + (l.Ok ? "#8fd18f" : "#ff7a6b") + ">" + l.Have + " / " + l.Need + "</color>";
                ShowGlyph(row.Tick, l.Ok ? GlyphCheck : GlyphCross, l.Ok ? MarkOpen : MarkMissing);
            }
            cw.Note.text = UnlockShop.CostNote(s, c.Level);
            bool ready;
            string label = UnlockShop.ButtonText(lines, out ready);
            if (Unlocks.CanBuy(u, s) == Unlocks.RingOrder) { ready = false; label = Pov.L(Unlocks.RingOrder, "Unlock the ring cells in order."); }
            cw.ButtonLabel.text = label;
            cw.ButtonLabel.color = ready ? ui.Accent : new Color(0.6f, 0.6f, 0.6f);
            cw.Button.interactable = ready;
        }

        static void CloseCost(Ui ui)
        {
            if (ui.Cost == null) return;
            ui.Cost.Step = null;
            if (ui.Cost.Go.activeSelf) ui.Cost.Go.SetActive(false);
        }

        /// <summary>Klick auf ein Symbol der Leiste oder eine gesperrte Zelle: Kosten-Fenster auf bzw. wieder zu.</summary>
        static void OnStep(Ui ui, Step s)
        {
            try
            {
                EndPickNow();   // 2.1.0: ein Klick in die Leiste beendet die Zielwahl im Aura-Bereich
                if (ui == null || ui.Cost == null) return;
                if (ui.Cost.Step.HasValue && ui.Cost.Step.Value == s) { CloseCost(ui); return; }
                if (!UnlockShop.Open(s)) { CloseCost(ui); return; }
                ui.Cost.Step = s;
                ui.Cost.Lines = Math.Min(CostRowsMax, 1 + UnlockConfig.CostOf(s).Items.Count);
                PlaceCost(ui);
                RefreshCost(ui, Player.m_localPlayer);
            }
            catch (Exception e) { PoVGemRowsPlugin.log.LogError("Kosten-Fenster (" + s + "): " + e); }
            finally { ForceBar(); }
        }

        /// <summary>Unlock-Knopf: kaufen; gelungen: Fenster zu, sonst bleibt es mit neuem Bestand.</summary>
        static void CostBuy(Ui ui)
        {
            if (ui == null || ui.Cost == null || !ui.Cost.Step.HasValue) return;
            Step s = ui.Cost.Step.Value;
            try
            {
                if (UnlockShop.TryBuy(s)) CloseCost(ui);
                else RefreshCost(ui, Player.m_localPlayer);
            }
            catch (Exception e) { PoVGemRowsPlugin.log.LogError("Freischalten (" + s + "): " + e); }
            ForceBar();
        }

        /// <summary>Gesperrte Reihen- und Aura-Zellen: Tooltip mit dem Schritt, der sie oeffnet (statt PoVs Meissel-Text).</summary>
        static void TipPostfix(object __instance)
        {
            if (Off || fHexTip == null) return;
            try
            {
                string id = Pov.CellId(fHexCell.GetValue(__instance));
                int si = StashSlot(id);
                if (si >= 0)
                {
                    // 2.0.1 (Spieltest, Befund 4): unbekannter Gem im Gem-Inventar - sagen, welcher es ist
                    SyncStash();
                    var st = fHexTip.GetValue(__instance) as UITooltip;
                    if (st == null || si >= cacheStash.Count || cacheInst[si] != null) return;
                    string ut = GemStash.UnknownTip(cacheStash.Slots[si]);
                    if (ut != null) st.Set(Pov.L("gemrows.unknown.title", "Unknown gem"), ut, null, Vector2.zero);
                    return;
                }
                if (!Rows.IsBoardCell(id)) return;
                Player p = Player.m_localPlayer;
                if (p == null) return;
                Step? s = Unlocks.StepForCell(Unlocks.Of(p), id);
                // 2.1.3: ein Platz, der ueber die Lektions-Ausnahme offen ist, ist nicht gesperrt (sonst stuende hier der Preis des
                // ersten Spalten-Schritts statt des Tooltips des Lektions-Gems)
                if (s.HasValue && Lesson.IsLessonCell(id)) { object now = Pov.StateNow(); if (now != null && Pov.IsOpen(now, id)) s = null; }
                var tip = fHexTip.GetValue(__instance) as UITooltip;
                // 2.1.2: Ein-Ziel-Support im Aura-Bereich - der Tooltip sagt, dass er nur eine Aura unterstuetzt
                if (!s.HasValue && tip != null && Rows.IsAuraCell(id))
                {
                    string hinted = AuraLinks.TipHint(Pov.StateNow(), id, tip.m_text);
                    if (!ReferenceEquals(hinted, tip.m_text)) tip.m_text = hinted;
                }
                if (!s.HasValue || tip == null) return;
                string topic, text;
                UnlockShop.TipCached(p, s.Value, out topic, out text);
                tip.Set(topic, text, null, Vector2.zero);
            }
            catch (Exception e) { PoVGemRowsPlugin.log.LogWarning("Gem-Fenster (Tooltip): " + e.Message); }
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
                object cell = Pov.NewCell(id, i % RowLayout.StashCols, 200 + i / RowLayout.StashCols, true, false);   // 2.1.1: Zeilen zu 12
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

            // Groesse (1.0.5): nur aus festen Werten. Unter der SeneaL-Bridge haengt der Dialog oben fest; Gem Rows rechnet den Platz
            // darunter, nimmt die Zelle des Spieler-Inventars und belegt Window.W/H vor, damit schon das erste Bild stimmt.
            var board = (RectTransform)fBoard.GetValue(panel);
            Component[] buttons = Buttons.Of(panel);   // 2.2.0: PoVs Skill-Buttons (7.5.1), eigene Zeile im Board
            RowLayout.ButtonCount = buttons.Length;
            float scale = BridgeScale(panel, root, board);
            float rCap = bag + gap / Sqrt3, pitch = InventoryPitch(panel, root);
            RowBox b;
            if (scale > 1.001f)
            {
                BridgeHomes(panel);   // 2.2.1: Ablage-Zuschlag der Bridge 4.11 (homeSide) vor jeder Rechnung
                WindowMemo m = BridgeMeasure(panel, root);
                b = RowLayout.ComputeBridge(root.sizeDelta.x, root.sizeDelta.y, m.Room, m.Frame, m.Pitch, rCap, homeCount, stashCount);
                PresetBridge(b, homeCount, root, m);
            }
            else b = RowLayout.Compute(root.sizeDelta.x, root.sizeDelta.y, pitch, rCap, ScreenLimit(root), homeCount, stashCount);
            float R = b.R, Rm = R * RowLayout.MainK, numW = RowLayout.NumW, w = b.Width;
            fHexR.SetValue(panel, R);
            Put(board, b.Left, b.Top, w, b.Declared);   // 2.0.1: die Bridge liest diese Hoehe (siehe RowBox.Declared)
            Put((RectTransform)fLinks.GetValue(panel), b.Left, b.Top, w, b.Height);

            // 2.0.4 (Entwurf A): ueber der Leiste eine eigene Zeile, darin die verliehenen Gems mittig (bis 2.0.3 rechts in der
            // Leiste); PoVs Ueberschrift der Ablage zeigt der Entwurf nicht
            ui.Box = b;
            ui.HasBox = true;
            PlaceBar(ui, b);
            float homeY = RowLayout.HomeY(b), homeR = RowLayout.HomeR(b, homeCount);
            var caption = fHomeCaption.GetValue(panel) as TMP_Text;
            if (homeCount > 0)
            {
                var keys = new List<string>();
                foreach (DictionaryEntry e in homes) keys.Add((string)e.Key);
                keys.Sort(StringComparer.Ordinal);
                for (int i = 0; i < keys.Count; i++) PlaceHex(homes[keys[i]], RowLayout.HomeX(b, i, keys.Count), homeY, homeR, gap);
            }
            if (caption != null) caption.gameObject.SetActive(false);

            // Reihen (8 zu 1 + 6)
            float textX = b.TextX;
            float dpsW = Mathf.Min(70f, b.TextW * 0.4f);
            float statusW = Mathf.Max(40f, w - textX - dpsW - 4f);
            for (int r = 0; r < Rows.RowCount; r++)
            {
                float cy = RowLayout.RowCenterY(b, r);
                PlaceHex(hexes[Rows.Id(r, 0)], RowLayout.SocketX(b, 0), cy, Rm, gap);
                for (int s = 1; s < Rows.SlotCount; s++) PlaceHex(hexes[Rows.Id(r, s)], RowLayout.SocketX(b, s), cy, R, gap);
                Put(ui.Num[r].rectTransform, 0f, cy - 9f, numW, 18f);
                Put(ui.Status[r].rectTransform, textX, cy - 9f, statusW, 18f);
                Put(ui.Dps[r].rectTransform, w - dpsW, cy - 9f, dpsW, 18f);
            }
            var box = (RectTransform)fBoardBox.GetValue(panel);
            Put(box, b.Left - 4f, b.Top + b.RowsTop - 4f, w + 8f, b.RowsH - b.RowsTop + 8f);

            // Aura-Bereich: Ueberschrift, Auren, darunter ihre Supports (je unter der Support-Spalte gleicher Nummer)
            Put(ui.AuraCaption.rectTransform, 0f, b.AuraTop, w, RowLayout.CaptionH);
            float auraY = 0f, supportY = 0f;
            for (int k = 0; k < Rows.AuraCount; k++)
            {
                float ax;
                RowLayout.AuraCenter(b, k, false, out ax, out auraY);
                PlaceHex(hexes[Rows.AuraId(k)], ax, auraY, R, gap);
                RowLayout.AuraCenter(b, k, true, out ax, out supportY);
                PlaceHex(hexes[Rows.AuraSupportId(k)], ax, supportY, R, gap);
                // 2.1.0: Punkte zwischen Aura und Support (je Support-Spalte einer)
                for (int i = 0; i < Rows.AuraCount; i++)
                {
                    float px, py, pw, ph;
                    RowLayout.AuraPip(b, k, i, out px, out py, out pw, out ph);
                    if (ui.Pips[k, i] != null) Put(ui.Pips[k, i].rectTransform, px, py, pw, ph);
                }
            }
            Put(ui.AuraStatus.rectTransform, textX, auraY - 9f, w - textX, 18f);
            Put(ui.AuraNote.rectTransform, textX, supportY - 9f, w - textX, 18f);
            // 2.0.4 (Entwurf A): "Auras"/"Supports" links vor der ersten Aura-Spalte
            float labelW = RowLayout.AuraLabelW(b);
            if (ui.AuraLabel != null) Put(ui.AuraLabel.rectTransform, 0f, auraY - 9f, labelW, 18f);
            if (ui.SupportLabel != null) Put(ui.SupportLabel.rectTransform, 0f, supportY - 9f, labelW, 18f);
            if (ui.AuraBox != null)
            {
                float fx, fy, fw, fh;
                RowLayout.AuraFrame(b, out fx, out fy, out fw, out fh);
                Put(ui.AuraBox, fx, fy, fw, fh);
            }

            // Gem-Inventar (1.0.5; seit 2.1.1 12 breit und kleiner als im Spieler-Inventar): Raster unter den Reihen, quadratische Plaetze; das Gem-Bild
            // ist PoVs Sechseck ohne Flaeche und Rand (ShowPostfix). Gesamt-DPS (1.0.3) als Zeile darunter.
            // 2.2.1: die Skill-Buttons haben eine eigene Zeile darueber; die Ueberschrift steht wieder mittig ueber die ganze Breite
            ui.StashCaption.alignment = TextAlignmentOptions.Center;
            Put(ui.StashCaption.rectTransform, 0f, b.StashY - RowLayout.StashHeadH, w, RowLayout.CaptionH);
            PlaceButtons(board, buttons, b);
            ui.Total.alignment = TextAlignmentOptions.Center;
            ui.Total.fontSize = 13f;
            Put(ui.Total.rectTransform, 0f, RowLayout.TotalTop(b, stashCount), w, RowLayout.TotalLineH);
            List<Image> slots = SlotBackgrounds(panel, board, stashCount);
            float side = b.Cell * SlotShare;
            for (int i = 0; i < stashCount; i++)
            {
                float sx, sy;
                RowLayout.StashCenter(b, i, out sx, out sy);
                PlaceHex(hexes[StashId(i)], sx, sy, b.StashR, gap);
                if (slots != null && i < slots.Count) Put(slots[i].rectTransform, sx - side / 2f, sy - side / 2f, side, side);
            }

            fBoxBottom.SetValue(panel, b.Top + b.StashY);
            fBoxLeft.SetValue(panel, b.Left);
            fBoxWidth.SetValue(panel, w);
            fBoardTopY.SetValue(panel, b.Top);
            PlaceCost(ui);   // 2.0.4: offenes Kosten-Fenster bleibt unter seinem Symbol und ueber allem (auch neuen Platz-Bildern)
            Dirty(panel);
        }

        /// <summary>2.2.0: PoVs Skill-Buttons ins Board (sie skalieren dann wie alles andere mit der Bridge und liegen in Board-
        /// Einheiten), ueber die Sechsecke, an ihren Platz aus RowLayout. PoVs Liste (Picker) haengt am Elternteil des Buttons und
        /// oeffnet darunter.</summary>
        static void PlaceButtons(RectTransform board, Component[] buttons, RowBox b)
        {
            if (board == null || buttons == null) return;
            for (int i = 0; i < buttons.Length && i < b.Buttons; i++)
            {
                var c = buttons[i];
                if (c == null) continue;
                if (c.transform.parent != board) { c.transform.SetParent(board, false); c.gameObject.layer = board.gameObject.layer; }
                c.transform.SetAsLastSibling();
                float x, y;
                RowLayout.ButtonAt(b, i, out x, out y);
                Buttons.Place(c, x, y, b.ButtonSide, b.ButtonPitch - 4f);
            }
        }

        // ---- Plaetze des Gem-Inventars (1.0.5) ----

        /// <summary>Anteil der Zelle, den ein Platz-Hintergrund fuellt (Rest = Fuge wie im Spieler-Inventar).</summary>
        const float SlotShare = 0.92f;
        static readonly ConditionalWeakTable<object, List<Image>> slotBgs = new ConditionalWeakTable<object, List<Image>>();
        static readonly Color SlotFallback = new Color(0f, 0f, 0f, 0.45f);

        /// <summary>Genau count Platz-Hintergruende im Board, hinter allen Sechsecken; Bild und Farbe vom Platz des Spieler-
        /// Inventars (InventoryGrid.m_elementPrefab), sonst ein dunkles Quadrat.</summary>
        static List<Image> SlotBackgrounds(object panel, RectTransform board, int count)
        {
            if (board == null) return null;
            List<Image> list;
            if (!slotBgs.TryGetValue(panel, out list)) { list = new List<Image>(); slotBgs.Add(panel, list); }
            list.RemoveAll(x => x == null);
            while (list.Count < count)
            {
                var go = new GameObject("PoVGemRows Slot", typeof(RectTransform));
                go.layer = board.gameObject.layer;
                go.transform.SetParent(board, false);
                go.transform.SetAsFirstSibling();
                var img = go.AddComponent<Image>();
                img.raycastTarget = false;
                Sprite sp;
                Color col;
                SlotLook(panel, out sp, out col);
                img.sprite = sp;
                img.type = sp != null && sp.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                img.color = col;
                list.Add(img);
            }
            for (int i = 0; i < list.Count; i++) if (list[i].gameObject.activeSelf != (i < count)) list[i].gameObject.SetActive(i < count);
            return list;
        }

        static void SlotLook(object panel, out Sprite sprite, out Color color)
        {
            sprite = null;
            color = SlotFallback;
            var gui = fGui.GetValue(panel) as InventoryGui ?? InventoryGui.instance;
            GameObject pre = gui == null || gui.m_playerGrid == null ? null : gui.m_playerGrid.m_elementPrefab;
            if (pre == null) return;
            Image bg = pre.GetComponent<Image>();
            if (bg == null || bg.sprite == null)
                foreach (Image im in pre.GetComponentsInChildren<Image>(true)) if (im.sprite != null) { bg = im; break; }
            if (bg == null || bg.sprite == null) return;
            sprite = bg.sprite;
            color = bg.color;
        }

        /// <summary>Platz-Hintergrund in der Farbe des Ziels faerben (wie das Leuchten der Reihen), sonst Grundfarbe.</summary>
        static void PaintSlot(object panel, int slot, int look)
        {
            List<Image> list;
            if (slot < 0 || !slotBgs.TryGetValue(panel, out list) || slot >= list.Count || list[slot] == null) return;
            Sprite sp;
            Color baseC;
            SlotLook(panel, out sp, out baseC);
            Color c = look == 0 || look == RowView.LookFree ? baseC
                : Color.Lerp(baseC, look == RowView.LookSupport ? CSupport : look == RowView.LookTrigger ? CTrigger : CTarget, 0.55f);
            if (list[slot].color != c) list[slot].color = c;
        }

        // ---- Messen (1.0.5) ----

        /// <summary>Zellabstand des Spieler-Inventars in Einheiten des PoV-Fensters (gemessen 05.12.: 70). Verhaeltnis der
        /// Massstaebe, damit eine gemeinsame Oeffnungs-Animation nichts aendert.</summary>
        static float InventoryPitch(object panel, RectTransform root)
        {
            var gui = fGui.GetValue(panel) as InventoryGui ?? InventoryGui.instance;
            InventoryGrid g = gui == null ? null : gui.m_playerGrid;
            float rs = root.lossyScale.x;
            if (g == null || rs <= 0f || g.m_elementSpace <= 0f) return RowLayout.PitchFallback;
            float p = g.m_elementSpace * g.transform.lossyScale.x / rs;
            return p >= 20f && p <= 200f ? p : RowLayout.PitchFallback;
        }

        static WindowMemo memo;   // Messwerte des Bridge-Dialogs (gemessen oder aus der Config)
        static bool memoLoaded;
        static readonly Vector3[] cornersDlg = new Vector3[4];

        /// <summary>Messwerte fuer die Groesse unter der Bridge. Gemessen wird nur, wenn die Bridge den Dialog hingestellt hat
        /// (BridgeSettled): Platz von der Dialog-Oberkante bis ScreenMargin ueber dem unteren Rand, Rahmen = Dialog - Host,
        /// Zelle des Spieler-Inventars. Die Werte merkt Gem Rows in der Config (WindowMemo); davor gelten die gemerkten, beim
        /// allerersten Start Rueckfallwerte. So rechnet auch das erste Anordnen eines Spielstarts mit festen Werten.</summary>
        static WindowMemo BridgeMeasure(object panel, RectTransform root)
        {
            if (!memoLoaded)
            {
                memoLoaded = true;
                WindowMemo saved;
                if (PoVGemRowsPlugin.cfgWindow != null && WindowMemo.TryParse(PoVGemRowsPlugin.cfgWindow.Value, out saved)) memo = saved;
            }
            Canvas cv = root.GetComponentInParent<Canvas>();
            var crt = cv == null ? null : cv.rootCanvas.transform as RectTransform;
            float canvasH = crt == null ? 0f : crt.rect.height;
            try
            {
                object it = fGwIt == null ? null : fGwIt.GetValue(null);
                object dlg = it == null || fGwDlg == null ? null : fGwDlg.GetValue(it);
                var dlgPanel = dlg == null || fDlgPanel == null ? null : fDlgPanel.GetValue(dlg) as RectTransform;
                var host = it == null || fGwHost == null ? null : fGwHost.GetValue(it) as RectTransform;
                if (crt != null && dlgPanel != null && host != null && dlgPanel.lossyScale.y > 0f && BridgeSettled(root))
                {
                    crt.GetWorldCorners(cornersCanvas);
                    dlgPanel.GetWorldCorners(cornersDlg);
                    var m = new WindowMemo();
                    m.CanvasH = canvasH;
                    m.Room = (cornersDlg[1].y - cornersCanvas[0].y) / dlgPanel.lossyScale.y - RowLayout.ScreenMargin;
                    m.Frame = dlgPanel.sizeDelta.y - host.sizeDelta.y;
                    m.Pitch = InventoryPitch(panel, root);
                    m.MinW = memo != null && memo.Fits(canvasH) ? memo.MinW : 0f;
                    if (memo != null && memo.Fits(canvasH)) { m.LastW = memo.LastW; m.LastH = memo.LastH; }
                    bool sane = m.CanvasH >= 100f && m.Room >= 300f && m.Frame >= 20f && m.Frame <= 400f && m.Pitch >= 20f;
                    if (sane && (memo == null || !memo.Fits(canvasH) || Math.Abs(memo.Room - m.Room) > 0.5f || Math.Abs(memo.Frame - m.Frame) > 0.5f
                        || Math.Abs(memo.Pitch - m.Pitch) > 0.05f)) Remember(m);
                }
            }
            catch (Exception e) { PoVGemRowsPlugin.log.LogWarning("SeneaL-Bridge: Fenster nicht messbar: " + e.GetBaseException().Message); fDlgPanel = null; }
            if (memo != null && memo.Fits(canvasH)) return memo;
            var f = new WindowMemo { CanvasH = canvasH, Frame = RowLayout.BridgeFrameH, Pitch = InventoryPitch(panel, root) };
            float rs = root.lossyScale.y;
            if (crt != null && rs > 0f)
            {
                crt.GetWorldCorners(cornersCanvas);
                f.Room = RowLayout.BridgeRoom((cornersCanvas[1].y - cornersCanvas[0].y) / rs, RowLayout.BridgeTopFallback);
            }
            else f.Room = RowLayout.BridgeRoom(1250f, RowLayout.BridgeTopFallback);
            return f;
        }

        static void Remember(WindowMemo m)
        {
            memo = m;
            if (PoVGemRowsPlugin.cfgWindow != null) PoVGemRowsPlugin.cfgWindow.Value = m.Format();
        }

        static bool BridgeSettled(RectTransform root)
        {
            try
            {
                object it = fGwIt == null ? null : fGwIt.GetValue(null);
                return it != null && fGwSnug != null && fGwSnug.FieldType == typeof(bool) && (bool)fGwSnug.GetValue(it) && root.gameObject.activeInHierarchy;
            }
            catch { return false; }
        }

        /// <summary>Window.W/H der Bridge auf die Groesse setzen, die sie aus diesem Board macht (RowLayout.BridgeDialog, mit dem
        /// gemessenen Rahmen). Sind ihre Reiter breiter (andere Sprache), lernt Gem Rows die Breite aus GemWindow._curW einer
        /// stehenden Oeffnung und merkt sie.</summary>
        static void PresetBridge(RowBox b, int homeCount, RectTransform root, WindowMemo m)
        {
            try
            {
                object it = fGwIt == null ? null : fGwIt.GetValue(null);
                if (it == null || fGwW == null || fGwH == null || fGwW.FieldType != typeof(float) || fGwH.FieldType != typeof(float)) return;
                float w, h;
                RowLayout.BridgeDialog(b, homeCount, m.Frame, out w, out h);
                bool settled = BridgeSettled(root);
                if (settled && fGwCurW != null && fGwCurW.FieldType == typeof(float) && m == memo)
                {
                    float cw = (float)fGwCurW.GetValue(it);
                    if (cw > w + 0.5f && cw < 4000f && Math.Abs(cw - memo.MinW) > 0.5f) { WindowMemo k = memo.Clone(); k.MinW = cw; Remember(k); m = k; }
                }
                // 1.0.7: Vor dem Hinstellen (Bau des Fensters, verliehene Gems noch nicht geladen) die letzte stehende Groesse.
                RowLayout.PresetSize(settled, memo, m.CanvasH, w, h, out w, out h);
                if (settled && m == memo && (Math.Abs(memo.LastW - w) > 0.5f || Math.Abs(memo.LastH - h) > 0.5f))
                {
                    WindowMemo k = memo.Clone();
                    k.LastW = w;
                    k.LastH = h;
                    Remember(k);
                }
                if (Math.Abs((float)fGwW.GetValue(it) - w) > 0.01f) fGwW.SetValue(it, w);
                if (Math.Abs((float)fGwH.GetValue(it) - h) > 0.01f) fGwH.SetValue(it, h);
            }
            catch (Exception e) { PoVGemRowsPlugin.log.LogWarning("SeneaL-Bridge: Fenstergroesse nicht setzbar: " + e.GetBaseException().Message); fGwW = null; }
        }
        static readonly Vector3[] cornersRoot = new Vector3[4], cornersCanvas = new Vector3[4];

        /// <summary>PoVs eigenes Fenster (ohne Bridge): hoechste Inhaltshoehe, mit der es in den Bildschirm passt
        /// (RowLayout.MaxContentH), aus dem freien Platz ueber und unter dem PoV-Fenster. 0 = unbekannt.</summary>
        static float ScreenLimit(RectTransform root)
        {
            Canvas cv = root.GetComponentInParent<Canvas>();
            var crt = cv == null ? null : cv.rootCanvas.transform as RectTransform;
            float s = root.lossyScale.y;
            if (crt == null || s <= 0f) return 0f;
            root.GetWorldCorners(cornersRoot);       // 0 unten links, 1 oben links
            crt.GetWorldCorners(cornersCanvas);
            float up = (cornersCanvas[1].y - cornersRoot[1].y) / s, down = (cornersRoot[0].y - cornersCanvas[0].y) / s;
            return RowLayout.MaxContentH(root.rect.height, up, down);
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

        static FieldInfo fGwIt, fGwBoard, fGwScale, fGwW, fGwH, fGwHost, fGwSnug, fGwCurW, fGwDlg, fDlgPanel;
        static bool gwBound;

        // 2.2.1: Bridge ab 4.11 rechnet den Ablage-Zuschlag aus PoVs homeSide/homesPerRow (GemWindow._homeSide/_homesPerRow)
        static FieldInfo fPovHomeSide, fPovHomesPerRow;
        static bool homesBound, homesBySide;

        /// <summary>2.2.1: RowLayout.BridgeHomeSide/BridgeHomesPerRow so setzen, wie GemWindow.HomeRow rechnet: hat die Bridge die
        /// Felder _homeSide und _homesPerRow und PoV homeSide (float) und homesPerRow (int), gilt 24 + Zeilen x (homeSide + 6) - 6,
        /// sonst (0) die alte Formel 24 + (H - 16) / 4.</summary>
        static void BridgeHomes(object panel)
        {
            if (!homesBound)
            {
                homesBound = true;
                Type gw = AccessTools.TypeByName("SeneaLUI.PovSkills.GemWindow");
                fPovHomeSide = Pov.PanelType == null ? null : AccessTools.Field(Pov.PanelType, "homeSide");
                fPovHomesPerRow = Pov.PanelType == null ? null : AccessTools.Field(Pov.PanelType, "homesPerRow");
                homesBySide = gw != null && AccessTools.Field(gw, "_homeSide") != null && AccessTools.Field(gw, "_homesPerRow") != null
                    && fPovHomeSide != null && fPovHomeSide.FieldType == typeof(float) && fPovHomesPerRow != null && fPovHomesPerRow.FieldType == typeof(int);
                PoVGemRowsPlugin.log.LogInfo("SeneaL-Bridge: Ablage-Zuschlag " + (homesBySide ? "aus PoVs homeSide (Bridge 4.11+)" : "nach der alten Formel"));
            }
            float side = 0f;
            int per = 0;
            try
            {
                if (homesBySide) { side = (float)fPovHomeSide.GetValue(panel); per = (int)fPovHomesPerRow.GetValue(panel); }
            }
            catch (Exception e) { PoVGemRowsPlugin.log.LogWarning("SeneaL-Bridge: homeSide nicht lesbar: " + e.GetBaseException().Message); homesBySide = false; }
            RowLayout.BridgeHomeSide = side > 0f ? side : 0f;
            RowLayout.BridgeHomesPerRow = side > 0f ? Math.Max(1, per) : 0;   // die Bridge rechnet mit Mathf.Max(1, homesPerRow)
        }

        /// <summary>1 = PoVs eigenes Fenster; sonst die Vergroesserung, mit der die SeneaL-Bridge das Board zeigt
        /// (GemWindow.BoardScale, 1,25). Erkannt schon beim ersten Anordnen: GemWindow.It.Board == dieses Fenster oder (1.0.5,
        /// waehrend PoV das Fenster im Host der Bridge baut, bevor Board gesetzt ist) PoV-Wurzel im GemWindow.Host; sonst am
        /// umgehaengten Board.</summary>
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
                    fGwHost = AccessTools.Field(gw, "Host"); fGwSnug = AccessTools.Field(gw, "_snug"); fGwCurW = AccessTools.Field(gw, "_curW");
                    fGwDlg = AccessTools.Field(gw, "Dlg"); fDlgPanel = fGwDlg == null ? null : AccessTools.Field(fGwDlg.FieldType, "Panel");
                }
            }
            try
            {
                object it = fGwIt == null ? null : fGwIt.GetValue(null);
                if (it != null && ((fGwBoard != null && ReferenceEquals(fGwBoard.GetValue(it), panel))
                    || (fGwHost != null && root.parent != null && ReferenceEquals(fGwHost.GetValue(it), root.parent))))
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
                RowHints.FixBanner(__instance);   // 2.1.3: PoVs Kurzhilfe ("Right-click ... on the cursor") stimmt hier nicht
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
                Player p = Player.m_localPlayer;
                RefreshBar(ui, p);
                for (int r = 0; r < Rows.RowCount; r++)
                {
                    string main = Rows.Id(r, 0);
                    TMP_Text status = ui.Status[r], dps = ui.Dps[r];
                    if (!Pov.IsOpen(st, main))
                    {
                        // 2.0.0: nur Reihe 7 und 8 sind gesperrt; sie oeffnet der Deep-North-Schritt (Klick auf eine Zelle)
                        status.text = Pov.L("gemrows.status.rows78", "Deep North · Kall");
                        status.color = new Color(0.55f, 0.55f, 0.55f);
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
                RefreshAuras(ui, st, cells, nodes);
                int filled = 0;
                for (int i = 0; i < cacheStash.Count; i++) if (!string.IsNullOrEmpty(cacheStash.Slots[i])) filled++;
                ui.StashCaption.text = UnlockShop.CaptionText(Pov.L("gemrows.stash", "Gem inventory"), filled + " / " + Math.Max(GemStash.Size, cacheStash.Count));   // 2.0.4: wie Entwurf A
                ShowLooks(__instance, st, nodes);
            }
            catch (Exception e) { PoVGemRowsPlugin.log.LogError("Gem-Fenster (Anzeige): " + e); }
        }

        /// <summary>Aura-Bereich (2.0.0): Ueberschrift mit belegt / offen und Aufschlag, Zustand mit dem reservierten Eitr.</summary>
        static void RefreshAuras(Ui ui, object st, IDictionary cells, IDictionary nodes)
        {
            if (ui.AuraCaption == null) return;
            TrimSingles(st);
            int placed = 0, open = 0, on = AuraCost.CountOn(st);
            for (int k = 0; k < Rows.AuraCount; k++)
            {
                string id = Rows.AuraId(k);
                if (Pov.IsOpen(st, id)) open++;
                if (cells.Contains(id) && cells[id] != null) placed++;
            }
            float eitr = RowView.AuraReserve(nodes);   // 2.2.1: nur wirkende Auren, wie PoVs "Reserved eitr"
            ui.AuraCaption.text = UnlockShop.CaptionText(Pov.L("gemrows.aura.title", "Auras"), UnlockShop.AuraCaption(placed, open, on, AuraCost.Pct));
            if (open == 0) { ui.AuraStatus.text = Pov.L("gemrows.aura.locked", "Opens with support column 1"); ui.AuraStatus.color = new Color(0.55f, 0.55f, 0.55f); }
            else if (on == 0) { ui.AuraStatus.text = placed == 0 ? Pov.L("gemrows.status.empty", "Empty") : Pov.L("gemrows.status.off", "Off"); ui.AuraStatus.color = new Color(1f, 0.45f, 0.38f); }
            else
            {
                int e = Mathf.CeilToInt(eitr);
                ui.AuraStatus.text = Pov.L("gemrows.status.on", "Active") + (e > 0 ? "<color=#a99b80> · </color><color=#7fb6ff>" + string.Format(Pov.L("gemrows.eitr", "{0} eitr"), e) + "</color>" : "");
                ui.AuraStatus.color = ui.Body;
            }
            ui.AuraNote.color = new Color(0.66f, 0.61f, 0.5f);

            // 2.1.0: Punkte unter jeder Aura - Spalte i farbig, wenn der Support dort laut PoVs Scheme auf sie wirkt; matt, wenn
            // dort ein Support liegt, der hier nicht wirkt; nichts ohne Aura oder ohne Support.
            for (int k = 0; k < Rows.AuraCount; k++)
            {
                bool aura = cells.Contains(Rows.AuraId(k)) && cells[Rows.AuraId(k)] != null;
                bool[] acts = AuraLinks.Pips(nodes, k);
                for (int i = 0; i < Rows.AuraCount; i++)
                {
                    Image pip = ui.Pips[k, i];
                    if (pip == null) continue;
                    bool there = aura && cells.Contains(Rows.AuraSupportId(i)) && cells[Rows.AuraSupportId(i)] != null;
                    if (pip.enabled != there) pip.enabled = there;
                    if (there) pip.color = acts[i] ? SlotColours[i] : PipOff;
                }
            }

            // Zielwahl: endet, wenn der Support nicht mehr an seinem Platz liegt; sonst Zustand und Hinweis dazu
            if (ui.Picking != null)
            {
                object s = cells.Contains(ui.Picking) ? cells[ui.Picking] : null;
                if (s == null || Pov.IidOf(s) != ui.PickingIid) EndPick(ui);
                else
                {
                    // 2.1.2: Ein-Ziel-Supports (Battle Hymn, Following Wind) nennen ihre eine Aura und den Hinweis dazu
                    ui.AuraStatus.text = AuraLinks.PickText(st, AuraLinks.Now(), ui.Picking);
                    ui.AuraStatus.color = CTarget;
                    ui.AuraNote.text = AuraLinks.PickNote(st, ui.Picking);
                    ui.AuraNote.color = ui.Body;
                    return;
                }
            }
            ui.AuraNote.text = Pov.L(AuraNoteKey, AuraNoteEn);
        }

        /// <summary>2.1.2: Ziel-Mengen aus 2.1.0/2.1.1 fuer Ein-Ziel-Supports im Bereich auf ihr eines Ziel kuerzen (beim Zeichnen
        /// des Fensters; gewirkt hat schon vorher nur dieses eine, AuraLinks.Target). Aendert nichts, was wirkt, deshalb ohne
        /// PoVs Pruefung und ohne Neuberechnung.</summary>
        static void TrimSingles(object st)
        {
            try
            {
                Player p = Player.m_localPlayer;
                if (p == null || st == null) return;
                AuraTargets now = AuraLinks.Load(p);
                AuraTargets cut = AuraLinks.Trimmed(st, now);
                if (cut == null) return;
                string line = AuraLinks.TrimLine(st, now, cut);
                AuraLinks.Save(p, cut);
                PoVGemRowsPlugin.log.LogInfo("Aura-Ziele: auf ein Ziel gekuerzt - " + line);
            }
            catch (Exception e) { PoVGemRowsPlugin.log.LogWarning("Aura-Ziele (Kuerzen): " + e.Message); }
        }

        // ---- 2.1.0: Ziele je Support im Aura-Bereich (Zielwahl) ----

        const string AuraNoteKey = "gemrows.aura.note.pick", AuraNoteEn = "Click a support to pick its auras";
        static Ui pickUi;   // Fenster in der Zielwahl (hoechstens eins)

        // PoVs eigene Auswahl (GemBoardPanel.selected, ein Klick auf eine Zelle schaltet sie um). Die Zielwahl fuehrt sie mit,
        // damit beide nie auseinanderlaufen; fehlt das Feld, laeuft PoVs Click fuer Start und Ende weiter.
        static FieldInfo fSelected;
        static bool selectedBound;

        static bool SelectedKnown()
        {
            if (!selectedBound)
            {
                selectedBound = true;
                FieldInfo f = Pov.PanelType == null ? null : AccessTools.Field(Pov.PanelType, "selected");
                fSelected = f != null && f.FieldType == typeof(string) && !f.IsStatic ? f : null;
            }
            return fSelected != null;
        }

        static void StartPick(Ui ui, object st, string supportCell)
        {
            object s = Pov.At(st, supportCell);
            if (s == null) return;
            EndPick(ui);
            ui.Picking = supportCell;
            ui.PickingIid = Pov.IidOf(s);
            pickUi = ui;
            if (SelectedKnown() && ui.Panel != null) fSelected.SetValue(ui.Panel, supportCell);
        }

        static void EndPick(Ui ui)
        {
            if (ui == null) return;
            string was = ui.Picking;
            ui.Picking = ui.PickingIid = null;
            if (ReferenceEquals(pickUi, ui)) pickUi = null;
            try
            {
                if (was != null && SelectedKnown() && ui.Panel != null && (fSelected.GetValue(ui.Panel) as string) == was) fSelected.SetValue(ui.Panel, null);
            }
            catch (Exception) { }
        }

        /// <summary>Beendet eine laufende Zielwahl (Ziehen eines Gems, Klick in die Freischalt-Leiste).</summary>
        static void EndPickNow()
        {
            if (pickUi == null) return;
            EndPick(pickUi);
            Touch();
        }

        /// <summary>Je Bild (GemHandView.Update): ist das Inventar oder das Gem-Fenster zu, endet die Zielwahl.</summary>
        internal static void WatchPick()
        {
            Ui ui = pickUi;
            if (ui == null) return;
            if (InventoryGui.instance != null && InventoryGui.IsVisible() && ui.Root != null && ui.Root.gameObject.activeInHierarchy) return;
            EndPick(ui);
            Touch();
        }

        /// <summary>Klick auf eine Aura in der Zielwahl: Zuordnung umschalten. Wie PoVs Ein-/Ausschalten einer Aura: Probe mit
        /// GemPlayer.Validate (reicht das Eitr mit der neuen Verbindung?), dann speichern und GemPlayer.Adopt (rechnet neu).</summary>
        static void TogglePick(Ui ui, Player p, object st, string auraCell)
        {
            AuraTargets now = AuraLinks.Load(p);
            AuraTargets next = AuraLinks.Toggled(st, now, ui.Picking, auraCell);
            if (next == null) return;
            object copy = Pov.Copy(st);
            string why;
            AuraLinks.ProbeBoard = copy;
            AuraLinks.ProbeTargets = next;
            AuraLinks.ProbeHits = 0;
            try { why = Pov.Validate(st, copy); }
            finally { AuraLinks.ProbeBoard = null; AuraLinks.ProbeTargets = null; }
            // PoV 7.2.1 (IL): Validate gibt die Kopie unveraendert an ResolveNow/Resolve. Rechnete PoV einmal eine eigene Kopie,
            // saehe es die neue Zuordnung nicht und pruefte das Eitr der neuen Verbindung nicht - dann steht das hier im Log.
            if (AuraLinks.ProbeHits == 0)
                PoVGemRowsPlugin.log.LogWarning("Aura-Ziele: PoVs Pruefung (GemPlayer.Validate) hat die neue Zuordnung nicht gesehen - Eitr und Kapazitaet der Aenderung ungeprueft");
            if (why != null)
            {
                Pov.Refuse(why);
                PoVGemRowsPlugin.log.LogInfo(AuraLinks.LogLine(st, now, ui.Picking) + " - unveraendert, PoV lehnt ab: " + why);
                return;
            }
            AuraLinks.Save(p, next);
            try { Pov.Adopt(copy); }
            catch (Exception e)
            {
                AuraLinks.Save(p, now);   // PoV hat den Stand nicht uebernommen: Zuordnung wie vorher
                PoVGemRowsPlugin.log.LogError("Aura-Ziele: PoV hat die Aenderung nicht uebernommen, Zuordnung zurueckgesetzt: " + e.GetBaseException().Message);
                return;
            }
            PoVGemRowsPlugin.log.LogInfo(AuraLinks.LogLine(st, next, ui.Picking) + " (Probe " + AuraLinks.ProbeHits + "x)");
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
            // 2.1.0: Aura-Bereich - in der Zielwahl der Support und seine Auren, sonst (ohne Gem in der Hand) unter der Maus:
            // ein Support zeigt seine Auren, eine Aura ihre Supports
            Ui ui;
            if (!uis.TryGetValue(panel, out ui)) ui = null;
            string picking = ui == null ? null : ui.Picking;
            if (picking != null || cand == null)
                foreach (KeyValuePair<string, int> a in AuraLinks.Looks(st, nodes, picking, cand == null ? fHover.GetValue(panel) as string : null, AuraLinks.Now()))
                    looks[a.Key] = a.Value;
            var hexes = (IDictionary)fHexes.GetValue(panel);
            foreach (DictionaryEntry e in hexes)
            {
                var hv = e.Value as Component;
                int look;
                if (!looks.TryGetValue((string)e.Key, out look)) look = 0;
                if (IsStash((string)e.Key)) { PaintSlot(panel, StashSlot((string)e.Key), look); continue; }   // 1.0.5: Quadrat statt Sechseck
                if (hv == null) continue;
                Paint(hv, look);
                if (look == 0) TintAuraSupport(hv, (string)e.Key, nodes);
            }
        }

        /// <summary>2.1.0: Rand eines Supports im Aura-Bereich in der Farbe seiner Spalte, solange er auf mindestens eine Aura
        /// wirkt (die Punkte unter den Auren tragen dieselbe Farbe). Sonst bleibt PoVs Rand; PoVs Show setzt ihn bei jedem
        /// Neuzeichnen zurueck.</summary>
        static void TintAuraSupport(Component hv, string cell, IDictionary nodes)
        {
            bool support;
            int k;
            if (!Rows.TryParseAura(cell, out support, out k) || !support || !AuraLinks.Acts(nodes, k)) return;
            var rim = fHexRim.GetValue(hv) as Image;
            if (rim != null) rim.color = SlotColours[k];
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

        static void Unseen(Image img) { if (img != null && img.color.a > 0f) img.color = new Color(img.color.r, img.color.g, img.color.b, 0f); }

        // Unbekannte Gems im Gem-Inventar (Mod entfernt): Platz belegt, aber kein Gem - mit "?" markieren.
        static void ShowPostfix(object __instance)
        {
            if (Off) return;
            try
            {
                int s = StashSlot(Pov.CellId(fHexCell.GetValue(__instance)));
                if (s < 0) return;
                // 1.0.5: Plaetze des Gem-Inventars sind Quadrate (eigener Hintergrund); PoVs Sechseck-Flaeche und Rand unsichtbar.
                Unseen(fHexFill == null ? null : fHexFill.GetValue(__instance) as Image);
                Unseen(fHexRim == null ? null : fHexRim.GetValue(__instance) as Image);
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
            // 2.2.0: Die Hotbar-Binds und -Sockel von PoV 7.1.1 bis 7.4 gibt es in 7.5.1 nicht mehr (Skill-Buttons, Buttons.cs).
            bool unlockMode = (bool)fUnlockMode.GetValue(null);
            InventoryGui gui = InventoryGui.instance;
            ItemDrop.ItemData held = PovUi.DragItem(gui);
            // 2.1.0: Zielwahl im Aura-Bereich. Linksklick auf einen Support dort startet sie (PoVs Click laeuft weiter und merkt
            // sich nur seine Auswahl), ein Klick auf eine Aura schaltet sie fuer diesen Support um (statt PoVs Ein/Aus), alles
            // andere beendet die Zielwahl.
            Ui pu;
            if (uis.TryGetValue(panel, out pu))
            {
                object pst = Pov.StateNow();
                bool left = button == PointerEventData.InputButton.Left;
                // 2.2.0: Strg+Linksklick legt ins Gem-Inventar (ClickRoute) und startet keine Zielwahl
                bool busy = unlockMode || held != null || PovUi.Lifted() != null || (left && Pov.HasSwitch && Ctrl());
                switch (AuraLinks.ClickKind(pst, pu.Picking, cell, left, busy))
                {
                    case AuraLinks.ClickStart:
                        StartPick(pu, pst, cell);
                        PoVGemRowsPlugin.log.LogInfo("Aura-Ziele: Zielwahl fuer " + AuraLinks.LogLine(pst, AuraLinks.Load(p), cell).Substring("Aura-Ziele: ".Length));
                        Dirty(panel);
                        return SelectedKnown();   // PoVs Auswahl ist gesetzt (StartPick); ohne das Feld setzt sie PoVs Click
                    case AuraLinks.ClickEnd:
                        EndPick(pu);
                        Dirty(panel);
                        return SelectedKnown() || !left;   // PoVs Auswahl ist aufgehoben (EndPick); ohne das Feld tut das PoVs Click beim Linksklick
                    case AuraLinks.ClickToggle:
                        TogglePick(pu, p, pst, cell);
                        Dirty(panel);
                        return true;
                    case AuraLinks.ClickRefuse:
                        Pov.Refuse(Pov.L("gemrows.aura.pick.refuse", "This aura can't take that support"));
                        return true;
                    case AuraLinks.ClickEndPass:
                        EndPick(pu);
                        Dirty(panel);
                        break;
                }
            }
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
            if (!Rows.IsBoardCell(cell)) return false;
            object st = Pov.StateNow();
            if (st == null) return false;
            if (!Pov.IsOpen(st, cell))
            {
                // 2.0.0: Gem-Rows-Zellen oeffnen nur mit Stufe und Items (Freischalt-Leiste), nie mit PoVs Meissel
                if (unlockMode) fUnlockMode.SetValue(null, false);
                Step? step = Unlocks.StepForCell(Unlocks.Of(p), cell);
                // Pruefbefund 3: mit einem Gem in der Hand nur melden, nie einen Kauf vorbereiten
                if (held != null || PovUi.Lifted() != null)
                    Pov.Refuse(Pov.L("gemrows.refuse.locked", "This cell is locked: unlock it in the bar above the rows (level and items of its biome)"));
                else if (step.HasValue && button == PointerEventData.InputButton.Left) { Ui cu; if (uis.TryGetValue(panel, out cu)) OnStep(cu, step.Value); }   // 2.0.4: Kosten-Fenster
                Dirty(panel);
                return true;
            }
            bool free = !unlockMode && PovUi.Lifted() == null && held == null && Pov.CellsOf(st).Contains(cell);
            switch (ClickRoute(button == PointerEventData.InputButton.Right, button == PointerEventData.InputButton.Left, Ctrl(), free,
                Pov.HasSwitch, free && Pov.HasSwitch ? Pov.SwitchKind(cell) : null))
            {
                case RouteStash:
                    GemStash.FromRow(cell, -1);
                    Dirty(panel);
                    return true;
                case RouteSwitch:
                    Dirty(panel);
                    return false;   // PoVs Click schaltet (GemPlayer.Switch)
                default:
                    return false;
            }
        }

        // ---- 2.2.0 (Entscheidung des Nutzers 09.12.2026: "Rechtsklick wie PoV") ----
        /// <summary>Was ein Klick auf einen belegten Reihen- oder Aura-Platz tut: RoutePov = PoVs Click wie immer (Linksklick:
        /// auf den Zeiger), RouteSwitch = PoVs Rechtsklick schaltet (Aura an/aus, Meta-Gem an/aus, Effekt-Eingang weiter),
        /// RouteStash = ins Gem-Inventar (Rechtsklick auf jeden anderen Gem, Strg+Linksklick auf jeden Gem; ist es voll, geht er
        /// wie bei PoV in die Tasche).</summary>
        public const int RoutePov = 0, RouteSwitch = 1, RouteStash = 2;

        /// <summary>right/left = Maustaste, ctrl = Strg gedrueckt, free = nichts in der Hand, kein Freischalten, Gem im Platz;
        /// switches = PoV schaltet per Rechtsklick (7.5.1+); kind = PoVs SwitchKind des Platzes (null = nicht schaltbar). Vor
        /// 7.5.1 (switches = false) wie 2.1.3: Rechtsklick ins Gem-Inventar, Linksklick an PoV.</summary>
        public static int ClickRoute(bool right, bool left, bool ctrl, bool free, bool switches, string kind)
        {
            if (!free) return RoutePov;
            if (right) return switches && kind != null ? RouteSwitch : RouteStash;
            if (left && ctrl && switches) return RouteStash;
            return RoutePov;
        }

        static MethodInfo mCtrl;
        static bool ctrlBound;
        /// <summary>Strg wie PoV es liest (GemBoardPanel.Ctrl, mit PoVs Testschalter); ohne PoVs Eigenschaft beide Strg-Tasten.</summary>
        static bool Ctrl()
        {
            if (!ctrlBound) { ctrlBound = true; mCtrl = AccessTools.PropertyGetter(Pov.PanelType, "Ctrl"); }
            try { if (mCtrl != null) return (bool)mCtrl.Invoke(null, null); }
            catch (Exception) { }
            return UnityEngine.Input.GetKey(UnityEngine.KeyCode.LeftControl) || UnityEngine.Input.GetKey(UnityEngine.KeyCode.RightControl);
        }

        /// <summary>Gem aus einer Reihe auf einen Platz; ist der Platz belegt, tauschen beide.</summary>
        static void RowToStash(string cell, int slot)
        {
            if (!Rows.IsBoardCell(cell)) return;   // verliehene Gems (home:) bleiben in ihrer Zelle
            Player p = Player.m_localPlayer;
            GemStash s = p == null ? null : GemStash.Load(p);
            if (s != null && slot < s.Count && !string.IsNullOrEmpty(s.Slots[slot])) GemStash.ToRow(slot, cell);
            else GemStash.FromRow(cell, slot);
        }

        static bool DroppedPrefix(object __instance, string __0, string __1)
        {
            if (Off) return true;
            EndPickNow();   // 2.1.0: ein gezogener Gem beendet die Zielwahl im Aura-Bereich
            // 2.2.0: Loslassen auf einem Skill-Button erledigt PoV selbst (ButtonCell.OnDrop beendet das Ziehen vor OnEndDrag)
            int fs = StashSlot(__0), ts = StashSlot(__1);
            if (__0 == null || (fs < 0 && ts < 0)) return true;
            try
            {
                if (fs >= 0 && __1 == null) GemStash.ToBag(fs);
                else if (fs >= 0 && ts >= 0) GemStash.SwapSlots(fs, ts);
                else if (fs >= 0) { if (Rows.IsBoardCell(__1)) GemStash.ToRow(fs, __1); }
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
