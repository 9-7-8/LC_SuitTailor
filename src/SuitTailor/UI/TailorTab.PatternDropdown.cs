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
    }
}
