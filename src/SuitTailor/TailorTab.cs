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
        Ui.Btn_ tabCos, tabSuits, folderMine, folderPresets, saveBtn, deleteBtn, slotA, slotB, matchBtn;
        Image swatchA, swatchB;
        TMP_InputField nameField;
        TextMeshProUGUI status, optionLabel, partNote;
        Slider optionSlider;
        RectTransform optionSliderRt, patternRow, slotRow;
        readonly Ui.Btn_[] partTabs = new Ui.Btn_[6];
        readonly Ui.Btn_[] patternBtns = new Ui.Btn_[7];
        ColorPicker picker;

        bool presets;           // which folder is showing
        int sel = -1;           // selected row in that folder
        Design draft;           // what's being edited
        bool dirty, quiet;
        int part;               // 0..4 = Design.Parts, 5 = visor
        int slot;               // 0 = colour 1, 1 = colour 2

        static readonly string[] PartLabels = { "Shirt", "Pants", "Straps", "Helmet", "Backpack", "Visor" };
        static readonly string[] PatternLabels = { "Solid", "Vert", "Horiz", "Diag L", "Diag R", "Check", "2-tone" };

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
            if (!Painter.Ready && display.Length > 0) Painter.SetTemplate(display[0].sharedMaterial);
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
            tabCos = Ui.Button(Ui.Rect("SuitTailorTabCosmetics", screen, -370, 300, 130, 34), "Cosmetics", () => ShowSuits(false), 17);
            tabSuits = Ui.Button(Ui.Rect("SuitTailorTabSuits", screen, -235, 300, 130, 34), "Suits", () => ShowSuits(true), 17);

            panel = Ui.Rect("SuitTailorPanel", screen, -140, -20, 600, 480);
            Ui.Box(panel, Ui.Panel);

            // left: folders and the list
            folderMine = Ui.Button(Ui.TL("Mine", panel, 10, 10, 82, 30), "My suits", () => ShowFolder(false), 14);
            folderPresets = Ui.Button(Ui.TL("Presets", panel, 98, 10, 82, 30), "Presets", () => ShowFolder(true), 14);
            var view = Ui.TL("List", panel, 10, 46, 170, 384);
            Ui.Box(view, Ui.Field);
            view.gameObject.AddComponent<RectMask2D>();
            listContent = Ui.TL("Content", view, 0, 0, 170, 0);
            var vl = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 2; vl.childControlHeight = false; vl.childControlWidth = true; vl.childForceExpandHeight = false;
            vl.padding = new RectOffset(3, 3, 3, 3);
            listContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = listContent; sr.viewport = view; sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 28;
            Ui.Button(Ui.TL("New", panel, 10, 438, 170, 32), "+ New suit", NewDesign, 15);

            // right: name, save, wear, share
            const float X = 192;
            nameField = Ui.Input(Ui.TL("Name", panel, X, 10, 230, 30), "Suit name", Design.MaxName, s => { if (!quiet && draft != null) { draft.Name = s; Dirty(); } });
            saveBtn = Ui.Button(Ui.TL("Save", panel, X + 236, 10, 76, 30), "Save", SaveDesign, 14);
            deleteBtn = Ui.Button(Ui.TL("Delete", panel, X + 318, 10, 80, 30), "Delete", DeleteDesign, 14);
            Ui.Button(Ui.TL("Wear", panel, X, 46, 150, 30), "Wear this suit", WearDesign, 14);
            Ui.Button(Ui.TL("Copy", panel, X + 156, 46, 118, 30), "Copy code", CopyCode, 14);
            Ui.Button(Ui.TL("Paste", panel, X + 280, 46, 118, 30), "Paste code", PasteCode, 14);
            status = Ui.Text(Ui.TL("Status", panel, X, 80, 398, 22), "", 13, TextAlignmentOptions.Left, Ui.TextCol);

            // parts
            for (int i = 0; i < 6; i++)
            {
                int k = i;
                partTabs[i] = Ui.Button(Ui.TL("Part" + i, panel, X + i * 67, 106, 62, 30), PartLabels[i], () => { part = k; slot = 0; ShowEditor(); }, 13);
            }
            // patterns
            patternRow = Ui.TL("Patterns", panel, X, 144, 398, 30);
            for (int i = 0; i < 7; i++)
            {
                int k = i;
                patternBtns[i] = Ui.Button(Ui.TL("Pat" + i, patternRow, i * 57, 0, 53, 30), PatternLabels[i], () => SetPattern((Pattern)k), 12);
            }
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
        }

        void ShowSuits(bool on)
        {
            if (on)
            {
                foreach (var go in cosmeticsBits) { wasActive[go] = go.activeSelf; go.SetActive(false); }
                panel.gameObject.SetActive(true);
                if (draft == null) { presets = Library.Mine.Count == 0; sel = -1; ShowFolder(presets, selectWorn: true); }
                else Painter.Preview(draft, ShowOnModel);
            }
            else
            {
                foreach (var go in cosmeticsBits) if (wasActive.TryGetValue(go, out var a)) go.SetActive(a);
                panel.gameObject.SetActive(false);
                Painter.Request(Library.Worn, ShowOnModel);
            }
            Ui.SetOn(tabCos, !on); Ui.SetOn(tabSuits, on);
        }

        void ShowOnModel(Material m)
        {
            foreach (var r in display) if (r != null) r.sharedMaterial = m;
        }

        // ------------------------------------------------------------ list

        List<Design> Folder => presets ? Library.Presets : Library.Mine;

        void ShowFolder(bool showPresets, bool selectWorn = false)
        {
            presets = showPresets;
            Ui.SetOn(folderMine, !presets); Ui.SetOn(folderPresets, presets);
            int want = 0;
            if (selectWorn)
            {
                var key = Library.Worn.LookKey();
                var i = Folder.FindIndex(d => d.LookKey() == key && d.Name == Library.Worn.Name);
                if (i >= 0) want = i;
            }
            RebuildList();
            if (Folder.Count > 0) Select(want);
            else { sel = -1; draft = Library.Worn.Clone(); dirty = false; ShowEditor(); Status(presets ? "" : "No saved suits yet: make one with + New suit, or save a copy of a preset."); }
        }

        void RebuildList()
        {
            for (int i = listContent.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(listContent.GetChild(i).gameObject);
            var wornKey = Library.Worn.LookKey();
            for (int i = 0; i < Folder.Count; i++)
            {
                int k = i;
                var d = Folder[i];
                var rt = Ui.Rect("Row" + i, listContent, 0, 0, 164, 26);
                rt.gameObject.AddComponent<LayoutElement>().preferredHeight = 26;
                var b = Ui.Button(rt, (d.LookKey() == wornKey && d.Name == Library.Worn.Name ? "• " : "") + d.Name, () => Select(k), 13);
                b.Label.alignment = TextAlignmentOptions.Left;
                Ui.SetOn(b, i == sel);
            }
        }

        void Select(int i)
        {
            if (i < 0 || i >= Folder.Count) return;
            sel = i;
            draft = Folder[i].Clone();
            dirty = false;
            RebuildList();
            ShowEditor();
            Status("");
        }

        // ------------------------------------------------------------ editor

        Part CurrentPart => part < 5 ? (part == 1 && draft.PantsMatch ? draft.Parts[0] : draft.Parts[part]) : null;

        void ShowEditor()
        {
            if (draft == null) return;
            quiet = true;
            nameField.text = draft.Name;
            saveBtn.Label.text = presets ? "Save copy" : dirty ? "Save*" : "Save";
            saveBtn.Label.fontSize = presets ? 12 : 14;
            deleteBtn.Button.interactable = !presets && sel >= 0;
            deleteBtn.Label.color = deleteBtn.Button.interactable ? Ui.TextBright : new Color(1, 1, 1, 0.3f);
            for (int i = 0; i < 6; i++) Ui.SetOn(partTabs[i], i == part);

            bool visor = part == 5, pantsLinked = part == 1 && draft.PantsMatch;
            var p = CurrentPart;
            patternRow.gameObject.SetActive(!visor && !pantsLinked);
            slotRow.gameObject.SetActive(!pantsLinked);
            partNote.gameObject.SetActive(pantsLinked);
            partNote.text = pantsLinked ? "The pants use the shirt's design. Turn this off to style them separately." : "";
            picker.SetVisible(!pantsLinked);
            if (!visor && !pantsLinked)
            {
                for (int i = 0; i < 7; i++)
                {
                    patternBtns[i].Button.gameObject.SetActive(i < 6 || part == 4 || p.Pattern == Pattern.TwoTone);
                    Ui.SetOn(patternBtns[i], (int)p.Pattern == i);
                }
            }
            bool two = !visor && p != null && p.Pattern != Pattern.Solid && p.Pattern != Pattern.Rainbow;
            slotB.Button.gameObject.SetActive(two);
            if (!two) slot = 0;
            slotA.Label.text = visor ? "Visor colour" : p != null && p.Pattern == Pattern.TwoTone ? "Light parts" : "Colour 1";
            slotB.Label.text = p != null && p.Pattern == Pattern.TwoTone ? "Dark parts" : "Colour 2";
            Ui.SetOn(slotA, slot == 0); Ui.SetOn(slotB, slot == 1);
            swatchA.color = visor ? draft.Visor : p.A;
            if (p != null) swatchB.color = p.B;

            // option row
            matchBtn.Button.gameObject.SetActive(part == 1);
            matchBtn.Label.text = "Same as shirt: " + (draft.PantsMatch ? "Yes" : "No");
            Ui.SetOn(matchBtn, draft.PantsMatch);
            bool stripes = !visor && !pantsLinked && p != null && p.Pattern >= Pattern.Vertical && p.Pattern <= Pattern.Checker;
            bool showSlider = part != 1 && (visor || stripes) || part == 1 && !draft.PantsMatch && stripes;
            optionLabel.gameObject.SetActive(showSlider && part != 1);
            optionSliderRt.gameObject.SetActive(showSlider && part != 1);
            if (visor)
            {
                optionLabel.text = $"Tint {Mathf.RoundToInt(draft.VisorAlpha * 100)}%";
                optionSlider.minValue = 0; optionSlider.maxValue = 1; optionSlider.wholeNumbers = false;
                optionSlider.value = draft.VisorAlpha;
            }
            else if (stripes)
            {
                optionLabel.text = $"Stripe size";
                optionSlider.wholeNumbers = true; optionSlider.minValue = 8; optionSlider.maxValue = 60;
                optionSlider.value = 68 - draft.StripeCount;   // right = wider stripes
            }
            if (!pantsLinked) picker.Set(visor ? draft.Visor : slot == 0 ? p.A : p.B);
            quiet = false;
            if (p != null && p.Pattern == Pattern.Rainbow) Status("This part uses the rainbow pattern (presets only); pick another pattern to change it.");
            Painter.Preview(draft, ShowOnModel);
        }

        void Dirty()
        {
            dirty = true;
            if (!presets) saveBtn.Label.text = "Save*";
            Painter.Preview(draft, ShowOnModel);
        }

        void SetPattern(Pattern pat)
        {
            var p = CurrentPart;
            if (p == null) return;
            p.Pattern = pat;
            Dirty(); ShowEditor();
        }

        void SetColour(Color32 c)
        {
            if (part == 5) draft.Visor = c;
            else
            {
                var p = CurrentPart;
                if (p == null) return;
                if (slot == 0) p.A = c; else p.B = c;
            }
            if (part == 5) swatchA.color = c; else if (slot == 0) swatchA.color = c; else swatchB.color = c;
            Dirty();
        }

        void ToggleMatch()
        {
            draft.PantsMatch = !draft.PantsMatch;
            if (!draft.PantsMatch) draft.Parts[1] = draft.Parts[0].Clone();   // start the pants from the shirt
            Dirty(); ShowEditor();
        }

        void OptionChanged(float v)
        {
            if (quiet || draft == null) return;
            if (part == 5) { draft.VisorAlpha = v; optionLabel.text = $"Tint {Mathf.RoundToInt(v * 100)}%"; }
            else draft.StripeCount = (byte)Mathf.Clamp(68 - Mathf.RoundToInt(v), 8, 60);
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
            var wasWorn = Library.Mine[sel].Name == Library.Worn.Name && Library.Mine[sel].LookKey() == Library.Worn.LookKey();
            Library.Mine[sel] = draft.Clone();
            Library.Save();
            dirty = false;
            if (wasWorn) Library.Wear(draft);   // keep wearing the saved version
            RebuildList(); ShowEditor();
            Status($"Saved '{name}'." + (wasWorn ? " You're wearing the new version." : ""));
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

        void WearDesign()
        {
            if (draft == null) return;
            Library.Wear(draft);
            RebuildList();
            Status(StartOfRound.Instance != null
                ? $"Wearing '{draft.Name}' when you put on the Tailored Suit (on the ship's rack)."
                : $"You'll wear '{draft.Name}' when you put on the Tailored Suit (on the ship's rack).");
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

    [HarmonyPatch(typeof(CosmeticRegistry), nameof(CosmeticRegistry.SpawnCosmeticGUI))]
    internal static class CosmeticGuiPatch
    {
        static void Postfix() => TailorTab.Attach();
    }
}
