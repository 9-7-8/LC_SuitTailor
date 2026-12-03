using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuitTailor
{
    /// <summary>The pattern dropdown: the built-in patterns, then every texture in the textures folder.</summary>
    internal partial class TailorTab
    {
        void ToggleDropdown()
        {
            if (dropList != null) { CloseDropdown(); return; }
            var p = CurrentPart;
            if (p == null) return;
            Textures.Refresh();
            var options = new List<(string label, Pattern pat, string tex)>();
            for (int i = 0; i <= (int)Pattern.Checker; i++) options.Add((PatternLabels[i], (Pattern)i, ""));
            if (part == Design.Backpack) options.Add((PatternLabels[(int)Pattern.TwoTone], Pattern.TwoTone, ""));
            if (SkeletonMask.HasBones(part)) options.Add((PatternLabels[(int)Pattern.Skeleton], Pattern.Skeleton, ""));
            if (p.Pattern == Pattern.Rainbow) options.Add((PatternLabels[(int)Pattern.Rainbow], Pattern.Rainbow, ""));
            foreach (var n in Textures.Names) options.Add(($"Texture: {n}", Pattern.Texture, n));

            const float row = 26f;
            float h = Mathf.Min(options.Count * (row + 2) + 6, 300);
            dropList = Ui.TL("PatternList", panel, 192, 176, 260, h);
            Ui.ScrollList(dropList, new Color(0.08f, 0.08f, 0.09f, 0.98f), 260, (row + 2) * 3, out var content);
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
    }
}
