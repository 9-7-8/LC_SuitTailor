using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuitTailor
{
    /// <summary>Builds the tab buttons and the panel (called once, from the constructor).</summary>
    internal partial class TailorTab
    {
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
    }
}
