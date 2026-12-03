using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuitTailor
{
    /// <summary>The folder list (My suits / Presets) and wearing what's picked.</summary>
    internal partial class TailorTab
    {
        List<Design> Folder => presets ? Library.Presets : Library.Mine;

        void ShowFolder(bool showPresets, bool selectWorn = false, string selectName = null)
        {
            presets = showPresets;
            Ui.SetOn(folderMine, !presets); Ui.SetOn(folderPresets, presets);
            int want = 0;
            if (selectName != null) want = Math.Max(0, Folder.FindIndex(d => d.Name == selectName));
            else if (selectWorn)
            {
                var key = Library.Worn.LookKey();
                var i = Folder.FindIndex(d => d.LookKey() == key && d.Name == Library.Worn.Name);
                if (i >= 0) want = i;
            }
            RebuildList();
            scroll.verticalNormalizedPosition = 1f;
            if (Folder.Count > 0) Select(want);
            else { sel = -1; draft = Library.Worn.Clone(); dirty = false; ShowEditor(); Status(presets ? "" : "No saved suits yet: make one with + New suit, or save a copy of a preset."); }
        }

        void RebuildList()
        {
            for (int i = listContent.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(listContent.GetChild(i).gameObject);
            rows.Clear();
            var wornKey = Library.Worn.LookKey();
            for (int i = 0; i < Folder.Count; i++)
            {
                int k = i;
                var d = Folder[i];
                var rt = Ui.Rect("Row" + i, listContent, 0, 0, 146, 26);
                rt.gameObject.AddComponent<LayoutElement>().preferredHeight = 26;
                var b = Ui.Button(rt, RowText(d, wornKey), () => Select(k), 13);
                b.Label.alignment = TextAlignmentOptions.Left;
                Ui.SetOn(b, i == sel);
                rows.Add(b);
            }
        }

        static string RowText(Design d, string wornKey) => (d.LookKey() == wornKey && d.Name == Library.Worn.Name ? "• " : "") + d.Name;

        /// <summary>Highlights the selected row and marks the worn one, without rebuilding the list (so it doesn't jump).</summary>
        void Highlight()
        {
            var wornKey = Library.Worn.LookKey();
            for (int i = 0; i < rows.Count && i < Folder.Count; i++) { Ui.SetOn(rows[i], i == sel); rows[i].Label.text = RowText(Folder[i], wornKey); }
        }

        /// <summary>Scrolls just enough to show the selected row.</summary>
        void ScrollToSelected()
        {
            if (sel < 0 || scroll == null) return;
            Canvas.ForceUpdateCanvases();
            float row = 28f, view = ((RectTransform)scroll.viewport).rect.height;
            float total = Mathf.Max(listContent.rect.height, rows.Count * row + 6);
            if (total <= view) return;
            float top = 3 + sel * row, y = listContent.anchoredPosition.y;
            if (top < y) y = top;
            else if (top + row > y + view) y = top + row - view;
            scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(y / (total - view));
        }

        void Select(int i)
        {
            if (i < 0 || i >= Folder.Count) return;
            sel = i;
            draft = Folder[i].Clone();
            if (Library.LastPresets != presets || Library.LastName != draft.Name) { Library.LastPresets = presets; Library.LastName = draft.Name; lastChanged = true; }
            dirty = false;
            if (rows.Count != Folder.Count) RebuildList(); else Highlight();
            ScrollToSelected();
            ShowEditor();
            Status("");
            WearSoon(0.35f);
        }

        // ------------------------------------------------------------ wearing: whatever is picked (and its edits) is worn

        /// <summary>Only in a lobby: the main menu's Suits tab is for making suits, not for changing the one you wear.</summary>
        static bool CanWear => StartOfRound.Instance != null;

        void WearSoon(float delay) { if (CanWear) wearAt = Time.unscaledTime + delay; }

        void Tick()
        {
            if (wearAt >= 0 && Time.unscaledTime >= wearAt) WearNow();
        }

        void WearNow()
        {
            if (wearAt < 0 || draft == null) return;
            wearAt = -1;
            Library.Wear(draft);
            Highlight();
        }
    }
}
