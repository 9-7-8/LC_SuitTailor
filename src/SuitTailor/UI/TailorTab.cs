using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuitTailor
{
    /// <summary>The suit designer. With MoreCompany it's a Suits tab in MoreCompany's cosmetics screen (main menu and
    /// in-game): "Cosmetics | Suits" tabs, and the Suits tab replaces the cosmetics list. Without it, it's the whole of
    /// Suit Tailor's own screen (<see cref="OwnMenu"/>). Either way the model on the right previews the design live.</summary>
    internal partial class TailorTab
    {
        readonly Transform screen;
        readonly List<GameObject> cosmeticsBits = new List<GameObject>();
        readonly Dictionary<GameObject, bool> wasActive = new Dictionary<GameObject, bool>();
        readonly SkinnedMeshRenderer[] display;
        readonly bool own;      // Suit Tailor's own screen (no MoreCompany): no tabs, the designer is always showing
        RectTransform panel, listContent;
        ScrollRect scroll;
        readonly List<UiButton> rows = new List<UiButton>();
        UiButton tabCos, tabSuits, folderMine, folderPresets, saveBtn, deleteBtn, slotA, slotB, matchBtn;
        Image swatchA, swatchB;
        TMP_InputField nameField;
        TextMeshProUGUI status, optionLabel, partNote;
        Slider optionSlider, glowSlider;
        TextMeshProUGUI glowLabel;
        UiButton glowWhich;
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
        static readonly string[] PatternLabels = { "Solid", "Vertical stripes", "Horizontal stripes", "Diagonal stripes (left)", "Diagonal stripes (right)", "Checkerboard", "Tanks + bands", "Rainbow", "Texture", "Skeleton" };

        TailorTab(Transform screen, Transform model, bool own)
        {
            this.screen = screen;
            this.own = own;
            var font = screen.Find("DisableCosmeticsText")?.GetComponent<TextMeshProUGUI>()?.font
                       ?? screen.GetComponentInChildren<TextMeshProUGUI>(true)?.font;
            if (font != null) Ui.Font = font;
            foreach (var n in new[] { "CosmeticsHolderBG", "CosmeticsHolderBorder", "Scrollbar", "CosmeticsHolder", "EnableButton", "DisableButton", "DisableCosmeticsText" })
            {
                var t = screen.Find(n);
                if (t != null) cosmeticsBits.Add(t.gameObject);
            }
            display = model != null ? model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.name.StartsWith("LOD")).ToArray() : new SkinnedMeshRenderer[0];
            // the game's own suit material if it's loaded (it can glow), else MoreCompany's menu copy
            var gameSuit = Resources.FindObjectsOfTypeAll<Material>().FirstOrDefault(x => x != null && x.name == "DefaultPlayerSuit" && x.IsKeywordEnabled("_MASKMAP"));
            if (gameSuit != null) Painter.SetTemplate(gameSuit, gameSuit: true);
            else if (display.Length > 0) Painter.SetTemplate(display[0].sharedMaterial);
            Build();
            ShowSuits(own);
            Painter.Request(Library.Worn, ShowOnModel);
        }

        /// <summary>The Suits tab in MoreCompany's cosmetics screen (see MoreCompanyUi).</summary>
        public static void Attach(Transform screen, Transform model)
        {
            if (screen.Find("SuitTailorPanel") != null) return;
            new TailorTab(screen, model, own: false);   // kept alive by its own buttons' callbacks
            Plugin.Log.LogInfo("[ST] Suits tab added to MoreCompany's cosmetics screen");
        }

        /// <summary>The designer filling Suit Tailor's own screen (see OwnMenu).</summary>
        public static TailorTab AttachOwn(Transform screen, Transform model)
        {
            var tab = new TailorTab(screen, model, own: true);
            Plugin.Log.LogInfo("[ST] suit designer added to Suit Tailor's own screen");
            return tab;
        }

#if DEBUG
        /// <summary>Self-test only: show a design in the editor and on the model (not saved or worn).</summary>
        internal void ShowForTest(Design d) { draft = d; ShowEditor(); }
#endif

        /// <summary>Own screen: it was opened (show the worn suit or the last picked one) or closed (wear and save).</summary>
        public void Opened(bool open) => ShowSuits(open);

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
            if (!own) { Ui.SetOn(tabCos, !on); Ui.SetOn(tabSuits, on); }
        }

        void ShowOnModel(Material m)
        {
            foreach (var r in display) if (r != null) r.sharedMaterial = m;
        }
    }
}
