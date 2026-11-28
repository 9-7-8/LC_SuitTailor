using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MoreCompany.Cosmetics;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuitTailor
{
    /// <summary>Adds "Cosmetics | Suits" tabs to MoreCompany's cosmetics screen (main menu and in-game). The Suits tab
    /// replaces the cosmetics list with the suit designer; the model on the right previews the design live.</summary>
    internal class TailorTab
    {
        static TailorTab current;

        readonly Transform screen;
        readonly List<GameObject> cosmeticsBits = new List<GameObject>();
        readonly Dictionary<GameObject, bool> wasActive = new Dictionary<GameObject, bool>();
        readonly SkinnedMeshRenderer[] display;
        RectTransform panel, listContent;
        ScrollRect scroll;
        readonly List<Ui.Btn_> rows = new List<Ui.Btn_>();
        Ui.Btn_ tabCos, tabSuits, folderMine, folderPresets, saveBtn, deleteBtn, slotA, slotB, matchBtn;
        Image swatchA, swatchB;
        TMP_InputField nameField;
        TextMeshProUGUI status, optionLabel, partNote;
        Slider optionSlider, glowSlider;
        TextMeshProUGUI glowLabel;
        RectTransform optionSliderRt, patternRow, slotRow;
        readonly Ui.Btn_[] partTabs = new Ui.Btn_[7];
        Ui.Btn_ patternBtn;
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
                current = new TailorTab(screen);
                Plugin.Log.LogInfo("[ST] Suits tab added to MoreCompany's cosmetics screen");
            }
            catch (Exception e) { Plugin.Log.LogError($"[ST] couldn't add the Suits tab: {e}"); }
        }

        // ------------------------------------------------------------ building

        void Build()
        {
            // inside the visible area: the main menu shows this screen at twice the size, cropping its edges
            tabCos = Ui.Button(Ui.Rect("SuitTailorTabCosmetics", screen, -20, 245, 125, 32), "Cosmetics", () => ShowSuits(false), 16);
            tabSuits = Ui.Button(Ui.Rect("SuitTailorTabSuits", screen, 112, 245, 125, 32), "Suits", () => ShowSuits(true), 16);

            panel = Ui.Rect("SuitTailorPanel", screen, -140, -20, 600, 480);
            Ui.Box(panel, Ui.Panel);

            // left: folders and the list
            folderMine = Ui.Button(Ui.TL("Mine", panel, 10, 10, 82, 30), "My suits", () => ShowFolder(false), 14);
            folderPresets = Ui.Button(Ui.TL("Presets", panel, 98, 10, 82, 30), "Presets", () => ShowFolder(true), 14);
            var view = Ui.TL("List", panel, 10, 46, 152, 384);
            Ui.Box(view, Ui.Field);
            view.gameObject.AddComponent<RectMask2D>();
            listContent = Ui.TL("Content", view, 0, 0, 152, 0);
            var vl = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 2; vl.childControlHeight = false; vl.childControlWidth = true; vl.childForceExpandHeight = false;
            vl.padding = new RectOffset(3, 3, 3, 3);
            listContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = listContent; sr.viewport = view; sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 0;   // the wheel's raw value is ~120 per notch here; WheelStep scrolls by rows instead
            sr.inertia = false;
            view.gameObject.AddComponent<WheelStep>().Init(sr, listContent, 28f * 3);
            panel.gameObject.AddComponent<ArrowKeys>().Step = d => { if (sel >= 0) Select(Mathf.Clamp(sel + d, 0, Folder.Count - 1)); };
            var ticker = panel.gameObject.AddComponent<Ticker>();
            ticker.Tick = Tick;
            ticker.Stop = () => { WearNow(); if (lastChanged) { lastChanged = false; Library.Save(); } };
            sr.verticalScrollbar = Ui.Scrollbar(Ui.TL("ListScroll", panel, 164, 46, 16, 384));
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            scroll = sr;
            Ui.Button(Ui.TL("New", panel, 10, 438, 170, 32), "+ New suit", NewDesign, 15);

            // right: name, save, wear, share
            const float X = 192;
            nameField = Ui.Input(Ui.TL("Name", panel, X, 10, 230, 30), "Suit name", Design.MaxName, s => { if (!quiet && draft != null) { draft.Name = s; Dirty(); } });
            saveBtn = Ui.Button(Ui.TL("Save", panel, X + 236, 10, 76, 30), "Save", SaveDesign, 14);
            deleteBtn = Ui.Button(Ui.TL("Delete", panel, X + 318, 10, 80, 30), "Delete", DeleteDesign, 14);
            Ui.Button(Ui.TL("Copy", panel, X, 46, 196, 30), "Copy code", CopyCode, 14);
            Ui.Button(Ui.TL("Paste", panel, X + 202, 46, 196, 30), "Paste code", PasteCode, 14);
            status = Ui.Text(Ui.TL("Status", panel, X, 80, 398, 22), "", 13, TextAlignmentOptions.Left, Ui.TextCol);

            // parts
            for (int i = 0; i < 7; i++)
            {
                int k = i;
                partTabs[i] = Ui.Button(Ui.TL("Part" + i, panel, X + i * 57, 106, 53, 30), PartLabels[i], () => { part = k; slot = 0; ShowEditor(); }, i == 5 ? 10 : 12);
            }
            // patterns
            // pattern: a dropdown (solid, stripes, checks, then every texture in the textures folder)
            patternRow = Ui.TL("Patterns", panel, X, 144, 398, 30);
            patternBtn = Ui.Button(Ui.TL("Pattern", patternRow, 0, 0, 260, 30), "", ToggleDropdown, 13);
            patternBtn.Label.alignment = TextAlignmentOptions.Left;
            Ui.Button(Ui.TL("TexFolder", patternRow, 266, 0, 132, 30), "Textures folder", Textures.OpenFolder, 12);
            // colour slots
            slotRow = Ui.TL("Slots", panel, X, 182, 398, 30);
            slotA = Ui.Button(Ui.TL("A", slotRow, 0, 0, 130, 30), "Colour 1", () => { slot = 0; ShowEditor(); }, 13);
            swatchA = Ui.Box(Ui.TL("SwA", slotA.Button.transform, 100, 5, 24, 20), Color.white);
            slotB = Ui.Button(Ui.TL("B", slotRow, 136, 0, 130, 30), "Colour 2", () => { slot = 1; ShowEditor(); }, 13);
            swatchB = Ui.Box(Ui.TL("SwB", slotB.Button.transform, 100, 5, 24, 20), Color.white);
            slotA.Label.alignment = slotB.Label.alignment = TextAlignmentOptions.Left;
            partNote = Ui.Text(Ui.TL("Note", panel, X, 182, 398, 30), "", 13, TextAlignmentOptions.Left, Ui.TextCol);

            // option row: pants match toggle, stripe size or visor tint
            matchBtn = Ui.Button(Ui.TL("Match", panel, X, 220, 220, 28), "", ToggleMatch, 13);
            optionLabel = Ui.Text(Ui.TL("OptLabel", panel, X, 220, 150, 28), "", 13, TextAlignmentOptions.Left, Ui.TextCol);
            optionSliderRt = Ui.TL("OptSlider", panel, X + 156, 220, 242, 28);
            optionSlider = Ui.Slider(optionSliderRt, 0, 1, false, OptionChanged);

            picker = new ColorPicker(panel, X, 258, 200);
            picker.Changed += c => { if (!quiet) SetColour(c); };

            // glow, under the hex box and Random
            glowLabel = Ui.Text(Ui.TL("GlowLabel", panel, X + 246, 412, 152, 20), "Glow", 13, TextAlignmentOptions.Left, Ui.TextCol);
            glowSlider = Ui.Slider(Ui.TL("Glow", panel, X + 246, 434, 152, 22), 0, 1, false, GlowChanged);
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

        // ------------------------------------------------------------ list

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

        // ------------------------------------------------------------ editor

        Part CurrentPart => part < Visor ? (part == Design.Pants && draft.PantsMatch ? draft.Parts[Design.Shirt] : draft.Parts[part]) : null;

        void ShowEditor()
        {
            if (draft == null) return;
            quiet = true;
            nameField.text = draft.Name;
            saveBtn.Label.text = presets ? "Save copy" : dirty ? "Save*" : "Save";
            saveBtn.Label.fontSize = presets ? 12 : 14;
            deleteBtn.Button.interactable = !presets && sel >= 0;
            deleteBtn.Label.color = deleteBtn.Button.interactable ? Ui.TextBright : new Color(1, 1, 1, 0.3f);
            for (int i = 0; i < 7; i++) Ui.SetOn(partTabs[i], i == part);

            bool visor = part == Visor, pantsLinked = part == Design.Pants && draft.PantsMatch;
            var p = CurrentPart;
            patternRow.gameObject.SetActive(!visor && !pantsLinked);
            slotRow.gameObject.SetActive(!pantsLinked);
            partNote.gameObject.SetActive(pantsLinked);
            partNote.text = pantsLinked ? "The pants use the shirt's design. Turn this off to style them separately." : "";
            picker.SetVisible(!pantsLinked);
            CloseDropdown();
            if (!visor && !pantsLinked) patternBtn.Label.text = "Pattern: " + PatternName(p) + "  \u25BE";
            bool two = !visor && p != null && p.Pattern != Pattern.Solid && p.Pattern != Pattern.Rainbow;
            slotB.Button.gameObject.SetActive(two);
            if (!two) slot = 0;
            slotA.Label.text = visor ? "Visor colour" : p != null && p.Pattern == Pattern.TwoTone ? "Tanks" : "Colour 1";
            slotB.Label.text = p != null && p.Pattern == Pattern.TwoTone ? "Bands" : "Colour 2";
            Ui.SetOn(slotA, slot == 0); Ui.SetOn(slotB, slot == 1);
            swatchA.color = visor ? draft.Visor : p.A;
            if (p != null) swatchB.color = p.B;

            // option row
            matchBtn.Button.gameObject.SetActive(part == 1);
            matchBtn.Label.text = "Same as shirt: " + (draft.PantsMatch ? "Yes" : "No");
            Ui.SetOn(matchBtn, draft.PantsMatch);
            bool stripes = !visor && !pantsLinked && p != null && (p.Pattern >= Pattern.Vertical && p.Pattern <= Pattern.Checker || p.Pattern == Pattern.Texture);
            bool showSlider = part != Design.Pants && (visor || stripes);
            optionLabel.gameObject.SetActive(showSlider);
            optionSliderRt.gameObject.SetActive(showSlider);
            if (visor)
            {
                optionLabel.text = $"Tint {Mathf.RoundToInt(draft.VisorAlpha * 100)}%";
                optionSlider.minValue = 0; optionSlider.maxValue = 1; optionSlider.wholeNumbers = false;
                optionSlider.value = draft.VisorAlpha;
            }
            else if (stripes)
            {
                optionLabel.text = p.Pattern == Pattern.Texture ? "Texture size" : "Stripe size";
                optionSlider.wholeNumbers = true; optionSlider.minValue = 2; optionSlider.maxValue = 60;
                optionSlider.value = 62 - p.Count;   // right = bigger
            }
            if (!pantsLinked) picker.Set(visor ? draft.Visor : slot == 0 ? p.A : p.B);
            glowLabel.gameObject.SetActive(!pantsLinked);
            glowSlider.gameObject.SetActive(!pantsLinked);
            float g = visor ? draft.VisorGlow : p?.Glow ?? 0;
            glowSlider.value = g;
            glowLabel.text = GlowText(g);
            quiet = false;
            if (p != null && p.Pattern == Pattern.Rainbow) Status("This part uses the rainbow pattern (presets only); pick another pattern to change it.");
            Painter.Preview(draft, ShowOnModel);
        }

        void Dirty()
        {
            dirty = true;
            if (!presets) saveBtn.Label.text = "Save*";
            Painter.Preview(draft, ShowOnModel);
            WearSoon(1f);   // you wear your edits too, a moment after you stop changing things
        }

        static string GlowText(float g) => g <= 0 ? "Glow: off" : $"Glow {Mathf.RoundToInt(g * 100)}%";

        void GlowChanged(float v)
        {
            if (quiet || draft == null) return;
            if (part == Visor) draft.VisorGlow = v;
            else { var p = CurrentPart; if (p == null) return; p.Glow = v; }
            glowLabel.text = GlowText(v);
            Dirty();
        }

        void SetPattern(Pattern pat, string tex = "")
        {
            var p = CurrentPart;
            if (p == null) return;
            if (pat == Pattern.Texture && p.Pattern != Pattern.Texture) p.Count = 10;   // tiles start bigger than stripes
            else if (pat >= Pattern.Vertical && pat <= Pattern.Checker && p.Pattern == Pattern.Texture) p.Count = 28;
            p.Pattern = pat;
            p.Tex = pat == Pattern.Texture ? tex : "";
            Dirty(); ShowEditor();
        }

        static string PatternName(Part p)
        {
            if (p.Pattern == Pattern.Texture)
                return Textures.Get(p.Tex) != null ? $"Texture: {p.Tex}" : $"Texture: {p.Tex} (missing)";
            int i = (int)p.Pattern;
            return i < PatternLabels.Length ? PatternLabels[i] : "Solid";
        }

        // ------------------------------------------------------------ the pattern dropdown

        void ToggleDropdown()
        {
            if (dropList != null) { CloseDropdown(); return; }
            var p = CurrentPart;
            if (p == null) return;
            Textures.Refresh();
            var options = new List<(string label, Pattern pat, string tex)>();
            for (int i = 0; i <= (int)Pattern.Checker; i++) options.Add((PatternLabels[i], (Pattern)i, ""));
            if (part == Design.Backpack) options.Add((PatternLabels[(int)Pattern.TwoTone], Pattern.TwoTone, ""));
            if (p.Pattern == Pattern.Rainbow) options.Add((PatternLabels[(int)Pattern.Rainbow], Pattern.Rainbow, ""));
            foreach (var n in Textures.Names) options.Add(($"Texture: {n}", Pattern.Texture, n));

            const float row = 26f;
            float h = Mathf.Min(options.Count * (row + 2) + 6, 300);
            dropList = Ui.TL("PatternList", panel, 192, 176, 260, h);
            Ui.Box(dropList, new Color(0.08f, 0.08f, 0.09f, 0.98f));
            dropList.gameObject.AddComponent<RectMask2D>();
            var content = Ui.TL("Content", dropList, 0, 0, 260, 0);
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 2; vl.childControlHeight = false; vl.childControlWidth = true; vl.childForceExpandHeight = false;
            vl.padding = new RectOffset(3, 3, 3, 3);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = dropList.gameObject.AddComponent<ScrollRect>();
            sr.content = content; sr.viewport = dropList; sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 0; sr.inertia = false;
            dropList.gameObject.AddComponent<WheelStep>().Init(sr, content, (row + 2) * 3);
            foreach (var o in options)
            {
                var opt = o;
                var rt = Ui.Rect("Opt", content, 0, 0, 254, row);
                rt.gameObject.AddComponent<LayoutElement>().preferredHeight = row;
                var b = Ui.Button(rt, opt.label, () => { CloseDropdown(); SetPattern(opt.pat, opt.tex); }, 13);
                b.Label.alignment = TextAlignmentOptions.Left;
                Ui.SetOn(b, p.Pattern == opt.pat && (opt.pat != Pattern.Texture || string.Equals(p.Tex, opt.tex, StringComparison.OrdinalIgnoreCase)));
            }
            if (Textures.Names.Count == 0) Status("No textures yet: put black-and-white PNGs in the textures folder.");
        }

        void CloseDropdown()
        {
            if (dropList == null) return;
            UnityEngine.Object.Destroy(dropList.gameObject);
            dropList = null;
        }

        void SetColour(Color32 c)
        {
            if (part == Visor) draft.Visor = c;
            else
            {
                var p = CurrentPart;
                if (p == null) return;
                if (slot == 0) p.A = c; else p.B = c;
            }
            if (part == Visor || slot == 0) swatchA.color = c; else swatchB.color = c;
            Dirty();
        }

        void ToggleMatch()
        {
            draft.PantsMatch = !draft.PantsMatch;
            if (!draft.PantsMatch) draft.Parts[Design.Pants] = draft.Parts[Design.Shirt].Clone();   // start the pants from the shirt
            Dirty(); ShowEditor();
        }

        void OptionChanged(float v)
        {
            if (quiet || draft == null) return;
            if (part == Visor) { draft.VisorAlpha = v; optionLabel.text = $"Tint {Mathf.RoundToInt(v * 100)}%"; }
            else { var p = CurrentPart; if (p == null) return; p.Count = (byte)Mathf.Clamp(62 - Mathf.RoundToInt(v), 2, 60); }
            Dirty();
        }

        // ------------------------------------------------------------ actions

        void NewDesign()
        {
            var d = Design.Default();
            d.Name = Library.FreeName("New suit");
            Library.Mine.Add(d);
            Library.Save();
            presets = false;
            Ui.SetOn(folderMine, true); Ui.SetOn(folderPresets, false);
            RebuildList();
            Select(Library.Mine.Count - 1);
            Status($"Made '{d.Name}'. Pick a part, a pattern and colours.");
        }

        void SaveDesign()
        {
            if (draft == null) return;
            if (presets || sel < 0)
            {
                var copy = draft.Clone();
                copy.Name = Library.FreeName(draft.Name);
                Library.Mine.Add(copy);
                Library.Save();
                presets = false;
                Ui.SetOn(folderMine, true); Ui.SetOn(folderPresets, false);
                RebuildList();
                Select(Library.Mine.Count - 1);
                Status($"Saved '{copy.Name}' to My suits.");
                return;
            }
            var name = string.IsNullOrWhiteSpace(draft.Name) ? "Unnamed suit" : draft.Name.Trim();
            if (Library.Mine.Where((d, i) => i != sel).Any(d => d.Name == name)) name = Library.FreeName(name);
            draft.Name = name;
            Library.Mine[sel] = draft.Clone();
            Library.Save();
            dirty = false;
            if (CanWear) { wearAt = 0; WearNow(); }
            ShowEditor();
            Status($"Saved '{name}'.");
        }

        void DeleteDesign()
        {
            if (presets || sel < 0 || sel >= Library.Mine.Count) return;
            var name = Library.Mine[sel].Name;
            Library.Mine.RemoveAt(sel);
            Library.Save();
            RebuildList();
            if (Library.Mine.Count > 0) Select(Math.Min(sel, Library.Mine.Count - 1));
            else ShowFolder(false);
            Status($"Deleted '{name}'.");
        }

        void CopyCode()
        {
            if (draft == null) return;
            GUIUtility.systemCopyBuffer = draft.ToCode();
            Status("Code copied. Friends can use Paste code to get this suit.");
        }

        void PasteCode()
        {
            var text = GUIUtility.systemCopyBuffer ?? "";
            if (!Design.TryParse(text, out var d)) { Status("No suit code on the clipboard (they start with ST1-)."); return; }
            d.Name = Library.FreeName(d.Name);
            Library.Mine.Add(d);
            Library.Save();
            presets = false;
            Ui.SetOn(folderMine, true); Ui.SetOn(folderPresets, false);
            RebuildList();
            Select(Library.Mine.Count - 1);
            Status($"Added '{d.Name}' to My suits.");
        }

        void Status(string s) => status.text = s;
    }

    /// <summary>Runs the tab's per-frame work while it's open, and finishes it when it closes.</summary>
    internal class Ticker : MonoBehaviour
    {
        public System.Action Tick, Stop;
        void Update() => Tick?.Invoke();
        void OnDisable() => Stop?.Invoke();
    }

    /// <summary>Mouse wheel: a fixed number of rows per notch, whatever size the wheel reports.</summary>
    internal class WheelStep : MonoBehaviour, UnityEngine.EventSystems.IScrollHandler
    {
        ScrollRect sr; RectTransform content; float step;
        public void Init(ScrollRect s, RectTransform c, float px) { sr = s; content = c; step = px; }
        public void OnScroll(UnityEngine.EventSystems.PointerEventData e)
        {
            if (sr == null || Mathf.Approximately(e.scrollDelta.y, 0)) return;
            float view = ((RectTransform)sr.viewport).rect.height, total = content.rect.height;
            if (total <= view) return;
            var p = content.anchoredPosition;
            p.y = Mathf.Clamp(p.y - Mathf.Sign(e.scrollDelta.y) * step, 0, total - view);
            content.anchoredPosition = p;
        }
    }

    /// <summary>Up / down arrows step through the list (held: repeats), unless a text box is being typed in.</summary>
    internal class ArrowKeys : MonoBehaviour
    {
        public System.Action<int> Step;
        float next;
        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null || Step == null) return;
            var focus = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
            if (focus != null && focus.GetComponent<TMP_InputField>() != null && focus.GetComponent<TMP_InputField>().isFocused) return;
            int d = kb.upArrowKey.isPressed ? -1 : kb.downArrowKey.isPressed ? 1 : 0;
            if (d == 0) { next = 0; return; }
            bool first = kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame;
            if (first) { Step(d); next = Time.unscaledTime + 0.35f; }
            else if (Time.unscaledTime >= next) { Step(d); next = Time.unscaledTime + 0.07f; }
        }
    }

    [HarmonyPatch(typeof(CosmeticRegistry), nameof(CosmeticRegistry.SpawnCosmeticGUI))]
    internal static class CosmeticGuiPatch
    {
        static void Postfix() => TailorTab.Attach();
    }
}
