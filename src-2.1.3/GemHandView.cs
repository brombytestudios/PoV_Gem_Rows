// PoV Gem Rows: Gem in der Hand am Mauszeiger (1.0.3, Spieltest 04.12.: "beim drag and drrop der gems in die felder sieht man
// nicht das man den gem in der hand hat ... es wäre besser wenn man sieht das man ihn in der hand hat").
// PoV zeigt einen gehaltenen Gem auf zwei Wegen, die unter SeneaL UI beide nicht zu sehen sind:
// - Ziehen (HexView.OnBeginDrag): ein Bild "Drag" als letztes Kind des Wurzel-Canvas, ohne eigenen Canvas; die Fenster von
//   SeneaL liegen darueber.
// - Anheben per Klick (GemHand.Lift -> Hang): Valheims Drag-Item (InventoryGui.SetupDragItem); SeneaL zeichnet das
//   Vanilla-Inventar nicht.
// Darum ein eigenes Bild (PoVs Gem-Bild GemArt.Cut) auf einem verschachtelten Canvas mit hoechster Sortierung, das dem
// Mauszeiger folgt, solange ein Gem gezogen (HexView.Dragging) oder angehoben (GemHand.Lifted) ist. PoVs Zieh-Bild wird dabei
// ausgeblendet (kein Doppel ohne SeneaL).
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Senfdeckel.PoVGemRows
{
    public class GemHandView : MonoBehaviour
    {
        static MethodInfo mCut, mDragging, mLifted, mAt;
        static FieldInfo fGhost;
        static bool bound;

        static void Bind()
        {
            if (bound) return;
            bound = true;
            Type art = AccessTools.TypeByName("PassiveTree.Gems.GemArt");
            mCut = art == null || Pov.GemDefType == null ? null : AccessTools.Method(art, "Cut", new[] { Pov.GemDefType });
            mDragging = Pov.HexViewType == null ? null : AccessTools.PropertyGetter(Pov.HexViewType, "Dragging");
            fGhost = Pov.HexViewType == null ? null : AccessTools.Field(Pov.HexViewType, "ghost");
            Type hand = AccessTools.TypeByName("PassiveTree.Gems.GemHand");
            mLifted = hand == null ? null : AccessTools.PropertyGetter(hand, "Lifted");
            mAt = Pov.BoardStateType == null ? null : AccessTools.Method(Pov.BoardStateType, "At", new[] { typeof(string) });
        }

        /// <summary>null = alle PoV-Teile gefunden, sonst die fehlenden.</summary>
        public static string Missing()
        {
            Bind();
            var miss = new List<string>();
            if (mCut == null || mCut.ReturnType != typeof(Sprite)) miss.Add("GemArt.Cut");
            if (mDragging == null) miss.Add("HexView.Dragging");
            if (fGhost == null) miss.Add("HexView.ghost");
            if (mLifted == null) miss.Add("GemHand.Lifted");
            if (mAt == null) miss.Add("BoardState.At");
            return miss.Count == 0 ? null : string.Join(", ", miss.ToArray());
        }

        /// <summary>Welche Zelle gerade in der Hand ist: Ziehen vor Anheben; null = keine.</summary>
        public static string Source(string dragging, string lifted)
        {
            if (!string.IsNullOrEmpty(dragging)) return dragging;
            return string.IsNullOrEmpty(lifted) ? null : lifted;
        }

        static GemHandView instance;
        RectTransform area, gem;
        Image img;
        object shownDef;
        string lastCell;
        bool warned;

        /// <summary>Legt die Anzeige im Wurzel-Canvas des Fensters an bzw. zieht sie dorthin um.</summary>
        public static void Ensure(Transform anyUi)
        {
            Canvas cv = anyUi == null ? null : anyUi.GetComponentInParent<Canvas>();
            if (cv == null) return;
            Transform top = cv.rootCanvas.transform;
            if (instance != null)
            {
                if (instance.transform.parent != top) instance.transform.SetParent(top, false);
                return;
            }
            var go = new GameObject("PoVGemRows Hand", typeof(RectTransform));
            go.layer = top.gameObject.layer;
            go.transform.SetParent(top, false);
            var area = (RectTransform)go.transform;
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = area.offsetMax = Vector2.zero;
            Canvas c = go.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 32000;
            var view = go.AddComponent<GemHandView>();
            var g = new GameObject("Gem", typeof(RectTransform));
            g.layer = go.layer;
            g.transform.SetParent(go.transform, false);
            view.area = area;
            view.gem = (RectTransform)g.transform;
            view.gem.anchorMin = view.gem.anchorMax = view.gem.pivot = new Vector2(0.5f, 0.5f);
            view.img = g.AddComponent<Image>();
            view.img.raycastTarget = false;
            view.img.preserveAspect = true;
            g.SetActive(false);
            instance = view;
        }

        void Update()
        {
            bool show = false;
            try { show = Tick(); }
            catch (Exception e)
            {
                if (!warned) { warned = true; PoVGemRowsPlugin.log.LogWarning("Gem in der Hand: " + e.GetBaseException().Message); }
            }
            if (!show && gem != null && gem.gameObject.activeSelf) gem.gameObject.SetActive(false);
            try { RowPanel.WatchPick(); }   // 2.1.0: Fenster zu = Zielwahl im Aura-Bereich beendet
            catch (Exception) { }
        }

        bool Tick()
        {
            Bind();
            if (gem == null || Player.m_localPlayer == null || InventoryGui.instance == null || !InventoryGui.IsVisible()) { lastCell = null; return false; }
            string dragging = mDragging == null ? null : mDragging.Invoke(null, null) as string;
            string lifted = mLifted == null ? null : mLifted.Invoke(null, null) as string;
            string cell = Source(dragging, lifted);
            if (cell != lastCell) { lastCell = cell; RowPanel.Touch(); }   // Ziele des Gems in der Hand neu zeichnen (1.0.3)
            if (ZInput.IsGamepadActive()) return false;   // ohne Maus: SeneaLs Rahmen zeigt die Auswahl
            object st = cell == null ? null : Pov.StateNow();
            object inst = st == null || mAt == null ? null : mAt.Invoke(st, new object[] { cell });
            if (inst == null) return false;
            object def = Pov.DefOf(inst);
            if (!ReferenceEquals(def, shownDef))
            {
                shownDef = def;
                img.sprite = mCut == null || def == null ? null : mCut.Invoke(null, new[] { def }) as Sprite;
            }
            if (img.sprite == null) return false;
            if (!string.IsNullOrEmpty(dragging) && fGhost != null)
            {
                var ghost = fGhost.GetValue(null) as RectTransform;
                if (ghost != null && ghost.gameObject.activeSelf) ghost.gameObject.SetActive(false);
            }
            float side = RowPanel.HandSide(area);
            if (side <= 0f) side = 56f;
            gem.sizeDelta = new Vector2(side, side);
            Canvas root = area.GetComponentInParent<Canvas>().rootCanvas;
            Camera cam = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            Vector2 local;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(area, Input.mousePosition, cam, out local))
                gem.localPosition = local;
            if (!gem.gameObject.activeSelf) gem.gameObject.SetActive(true);
            return true;
        }
    }
}
