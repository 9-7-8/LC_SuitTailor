using System;
using System.Collections.Generic;
using System.Linq;
using MoreCompany.Cosmetics;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuitTailor
{
    /// <summary>Adds "Cosmetics | Suits" tabs to MoreCompany's cosmetics screen (main menu and in-game). The Suits tab
    /// replaces the cosmetics list with the suit designer; the model on the right previews the design live.</summary>
    internal partial class TailorTab
    {
        readonly Transform screen;
        readonly List<GameObject> cosmeticsBits = new List<GameObject>();
        readonly Dictionary<GameObject, bool> wasActive = new Dictionary<GameObject, bool>();
        readonly SkinnedMeshRenderer[] display;
        RectTransform panel, listContent;
        ScrollRect scroll;
        readonly List<UiButton> rows = new List<UiButton>();
        UiButton tabCos, tabSuits, folderMine, folderPresets, saveBtn, deleteBtn, slotA, slotB, matchBtn;
        Image swatchA, swatchB;
        TMP_InputField nameField;
        TextMeshProUGUI status, optionLabel, partNote;
        Slider optionSlider, glowSlider;
        TextMeshProUGUI glowLabel;
        RectTransform optionSliderRt, patternRow, slotRow;
        readonly UiButton[] partTabs = new UiButton[7];
        UiButton patternBtn;
        RectTransform dropList;   // the pattern dropdown's open list (null when closed)
        ColorPicker picker;

        bool presets;           // which folder is showing
        int sel = -1;           // selected row in that folder
        Design draft;           // what's being edited
        bool dirty, quiet;
        int part;               // 0..5 = Design.Parts, 6 = visor
        const int Visor = 6;
        bool lastChanged;       // the last-picked suit changed and isn't saved yet (saved when the tab closes)
        float wearAt = -1;      // when to wear the draft (wearing waits a moment, so flicking through the list stays quick)
        int slot;               // 0 = colour 1, 1 = colour 2

        static readonly string[] PartLabels = { "Shirt", "Pants", "Straps", "Helmet", "Backpack", "Gloves &\nboots", "Visor" };
        static readonly string[] PatternLabels = { "Solid", "Vertical stripes", "Horizontal stripes", "Diagonal stripes (left)", "Diagonal stripes (right)", "Checkerboard", "Tanks + bands", "Rainbow", "Texture" };

        TailorTab(Transform screen)
        {
            this.screen = screen;
            var font = screen.Find("DisableCosmeticsText")?.GetComponent<TextMeshProUGUI>()?.font
                       ?? screen.GetComponentInChildren<TextMeshProUGUI>(true)?.font;
            if (font != null) Ui.Font = font;
            foreach (var n in new[] { "CosmeticsHolderBG", "CosmeticsHolderBorder", "Scrollbar", "CosmeticsHolder", "EnableButton", "DisableButton", "DisableCosmeticsText" })
            {
                var t = screen.Find(n);
                if (t != null) cosmeticsBits.Add(t.gameObject);
            }
            var model = CosmeticRegistry.displayGuy != null ? CosmeticRegistry.displayGuy.transform.parent : screen.Find("ObjectHolder/ScavengerModel");
            display = model != null ? model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.name.StartsWith("LOD")).ToArray() : new SkinnedMeshRenderer[0];
            // the game's own suit material if it's loaded (it can glow), else MoreCompany's menu copy
            var gameSuit = Resources.FindObjectsOfTypeAll<Material>().FirstOrDefault(x => x != null && x.name == "DefaultPlayerSuit" && x.IsKeywordEnabled("_MASKMAP"));
            if (gameSuit != null) Painter.SetTemplate(gameSuit, gameSuit: true);
            else if (display.Length > 0) Painter.SetTemplate(display[0].sharedMaterial);
            Build();
            ShowSuits(false);
            Painter.Request(Library.Worn, ShowOnModel);
        }

        public static void Attach()
        {
            try
            {
                var screen = CosmeticRegistry.cosmeticGUIGlobalScale?.Find("CosmeticsScreen");
                if (screen == null) { Plugin.Log.LogWarning("[ST] MoreCompany's cosmetics screen not found; no Suits tab"); return; }
                if (screen.Find("SuitTailorPanel") != null) return;
                new TailorTab(screen);   // kept alive by its own buttons' callbacks
                Plugin.Log.LogInfo("[ST] Suits tab added to MoreCompany's cosmetics screen");
            }
            catch (Exception e) { Plugin.Log.LogError($"[ST] couldn't add the Suits tab: {e}"); }
        }

        void ShowSuits(bool on)
        {
            if (on)
            {
                foreach (var go in cosmeticsBits) { wasActive[go] = go.activeSelf; go.SetActive(false); }
                panel.gameObject.SetActive(true);
                if (draft == null)
                {
                    // reopen on the suit picked last time (kept across restarts); before any, the one being worn
                    sel = -1;
                    var lastList = Library.LastPresets ? Library.Presets : Library.Mine;
                    if (Library.LastName != null && lastList.Exists(d => d.Name == Library.LastName)) ShowFolder(Library.LastPresets, selectName: Library.LastName);
                    else ShowFolder(Library.Mine.Count == 0, selectWorn: true);
                }
                else Painter.Preview(draft, ShowOnModel);
            }
            else
            {
                WearNow();
                foreach (var go in cosmeticsBits) if (wasActive.TryGetValue(go, out var a)) go.SetActive(a);
                panel.gameObject.SetActive(false);
                // keep showing the suit last picked in the Suits tab; before that, the one being worn
                if (draft != null) Painter.Preview(draft, ShowOnModel); else Painter.Request(Library.Worn, ShowOnModel);
            }
            Ui.SetOn(tabCos, !on); Ui.SetOn(tabSuits, on);
        }

        void ShowOnModel(Material m)
        {
            foreach (var r in display) if (r != null) r.sharedMaterial = m;
        }
    }
}
