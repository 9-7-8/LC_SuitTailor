using System;
using System.Linq;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>The buttons: new suit, save, delete, copy and paste a share code.</summary>
    internal partial class TailorTab
    {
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
}
