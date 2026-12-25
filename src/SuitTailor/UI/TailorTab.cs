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
        const int PartTabCount = Design.PartCount + 1;   // the six parts and the visor
        readonly UiButton[] partTabs = new UiButton[PartTabCount];
        UiButton patternBtn;
        RectTransform dropList;   // the pattern dropdown's open list (null when closed)
        ColorPicker picker;

        bool presets;           // which folder is showing
        int sel = -1;           // selected row in that folder
        bool srcPresets;        // where the draft came from: Presets or My suits, and its row there (-1: none)
        int srcSel = -1;        //   (differs from presets/sel after switching folders with unsaved edits)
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
            display = model != null ? model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.name.StartsWith("LOD")).ToArray() : Array.Empty<SkinnedMeshRenderer>();
            // the game's own suit material if it's loaded (it can glow), else MoreCompany's menu copy. Some mods load
            // their own copies under the same name; with more than one we can't tell which is the game's, so painting
            // waits for the lobby's rack suit to glow (see Painter.TemplateFrom).
            // The search walks every loaded material (tens of thousands in a big pack), so it's skipped once it
            // can't find anything better than the template there already is.
            if (!Painter.TemplateSettled)
            {
                var named = Resources.FindObjectsOfTypeAll<Material>().Where(x => x != null && x.name == "DefaultPlayerSuit" && x.IsKeywordEnabled("_MASKMAP")).ToList();
                if (named.Count > 1) Plugin.Log.LogInfo($"[ST] {named.Count} materials are called DefaultPlayerSuit (other mods' copies); glow shows once you're in a lobby");
                if (named.Count > 0) Painter.SetTemplate(named[0], named.Count == 1 ? Painter.TemplateFrom.NameGuessed : Painter.TemplateFrom.NameAmbiguous);
                else if (display.Length > 0) Painter.SetTemplate(display[0].sharedMaterial, Painter.TemplateFrom.MenuModel);
            }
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

        /// <summary>Self-test only: edit a preset without saving, look at My suits, come back: the edits must still be
        /// there. Leaves the saved designs and the last-picked suit as they were.</summary>
        internal string KeepEditsForTest()
        {
            bool lastPresets = Library.LastPresets; string lastName = Library.LastName;
            try
            {
                ShowFolder(true);
                if (Folder.Count < 2) return "fewer than 2 presets";
                Select(1);
                var original = draft.LookKey();
                draft.Parts[Design.Shirt].A = new Color32(1, 2, 3, 255);
                Dirty();
                var edited = draft.LookKey();
                if (edited == original) return "the edit didn't change the design";
                SwitchFolder(false);
                if (draft.LookKey() != edited) return "edits lost on switching to My suits";
                if (saveBtn.Label.text != "Save copy") return $"Save button says '{saveBtn.Label.text}' for an edited preset";
                SwitchFolder(true);
                if (draft.LookKey() != edited) return "edits lost on switching back to Presets";
                if (sel != 1) return $"the preset's row isn't picked again (row {sel})";
                Select(0);
                if (draft.LookKey() == edited) return "picking another suit kept the edits";
                return null;
            }
            finally { Library.LastPresets = lastPresets; Library.LastName = lastName; lastChanged = false; dirty = false; }
        }
#endif

        /// <summary>Own screen: it was opened (show the worn suit or the last picked one) or closed (wear and save).</summary>
        public void Opened(bool open) => ShowSuits(open);

        /// <summary>Tabs added by other mods (Api.AddTab), in the order they were added.</summary>
        internal static readonly List<(string label, Func<RectTransform, Transform, Action<bool>> build)> Extra = new List<(string, Func<RectTransform, Transform, Action<bool>>)>();
        /// <summary>This screen's add-on tabs: button, panel, and what to call when it's shown or hidden.</summary>
        readonly List<(UiButton btn, RectTransform panel, Action<bool> shown)> extras = new List<(UiButton, RectTransform, Action<bool>)>();
        int lastTab;            // own screen: the tab to reopen on
        bool cosHidden;

        void ShowSuits(bool on) => ShowTab(on ? (own ? lastTab : 0) : -1);

        /// <summary>-1 = MoreCompany's cosmetics (or the own screen closed), 0 = suits, 1.. = add-on tabs.</summary>
        void ShowTab(int t)
        {
            if (t > extras.Count) t = 0;
            if (t >= 0) lastTab = t;
            if (t >= 0 && !cosHidden)
            {
                cosHidden = true;
                foreach (var go in cosmeticsBits) { wasActive[go] = go.activeSelf; go.SetActive(false); }
            }
            if (t == 0)
            {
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
                panel.gameObject.SetActive(false);
                // keep showing the suit last picked in the Suits tab; before that, the one being worn
                if (draft != null) Painter.Preview(draft, ShowOnModel); else Painter.Request(Library.Worn, ShowOnModel);
            }
            for (int k = 0; k < extras.Count; k++)
            {
                bool vis = t == k + 1;
                if (extras[k].panel.gameObject.activeSelf == vis) continue;
                extras[k].panel.gameObject.SetActive(vis);
                try { extras[k].shown?.Invoke(vis); }
                catch (Exception e) { Plugin.Log.LogError($"[ST] the {Extra[k].label} tab (another mod's) failed: {e}"); }
                Ui.SetOn(extras[k].btn, vis);
            }
            if (t < 0 && cosHidden)
            {
                cosHidden = false;
                foreach (var go in cosmeticsBits) if (wasActive.TryGetValue(go, out var a)) go.SetActive(a);
            }
            if (tabCos != null) Ui.SetOn(tabCos, t < 0);
            if (tabSuits != null) Ui.SetOn(tabSuits, t == 0);
            for (int k = 0; k < extras.Count; k++) Ui.SetOn(extras[k].btn, t == k + 1);
        }

        void ShowOnModel(Material m)
        {
            foreach (var r in display) if (r != null) r.sharedMaterial = m;
        }
    }
}
