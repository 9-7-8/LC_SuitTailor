using UnityEngine;

namespace SuitTailor
{
    /// <summary>The part editor: part tabs, colour slots, pattern, stripe size / visor tint, glow.</summary>
    internal partial class TailorTab
    {
        const int MaxCount = 60;            // the most stripes or tiles the slider gives (the fewest: Part.MinCount)
        const byte TextureStartCount = 10;  // tiles start bigger than stripes
        const float WearAfterEdit = 1f, WearAfterPick = 0.35f;   // seconds before an edit, or a newly picked suit, is worn

        Part CurrentPart => part < Visor ? (part == Design.Pants && draft.PantsMatch ? draft.Parts[Design.Shirt] : draft.Parts[part]) : null;

        void ShowEditor()
        {
            if (draft == null) return;
            quiet = true;
            nameField.text = draft.Name;
            saveBtn.Label.text = srcPresets || srcSel < 0 ? "Save copy" : dirty ? "Save*" : "Save";
            saveBtn.Label.fontSize = srcPresets || srcSel < 0 ? 12 : 14;
            deleteBtn.Button.interactable = !presets && sel >= 0;
            deleteBtn.Paint();   // dims to 40% when it can't be used
            for (int i = 0; i < PartTabCount; i++) Ui.SetOn(partTabs[i], i == part);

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
            slotA.Label.text = visor ? "Visor colour" : p != null && p.Pattern == Pattern.TwoTone ? "Tanks" : p != null && p.Pattern == Pattern.Skeleton ? "Bones" : "Colour 1";
            slotB.Label.text = p != null && p.Pattern == Pattern.TwoTone ? "Bands" : p != null && p.Pattern == Pattern.Skeleton ? "Suit" : "Colour 2";
            Ui.SetOn(slotA, slot == 0); Ui.SetOn(slotB, slot == 1);
            swatchA.color = visor ? draft.Visor : p.A;
            if (p != null) swatchB.color = p.B;

            // option row
            matchBtn.Button.gameObject.SetActive(part == Design.Pants);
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
                optionSlider.wholeNumbers = true; optionSlider.minValue = Part.MinCount; optionSlider.maxValue = MaxCount;
                optionSlider.value = Part.MinCount + MaxCount - p.Count;   // right = bigger
            }
            if (!pantsLinked) picker.Set(visor ? draft.Visor : slot == 0 ? p.A : p.B);
            glowLabel.gameObject.SetActive(!pantsLinked);
            glowSlider.gameObject.SetActive(!pantsLinked);
            float g = visor ? draft.VisorGlow : p?.Glow ?? 0;
            glowSlider.value = g;
            glowLabel.text = GlowText(g);
            UpdateGlowWhich(visor, pantsLinked, p, two);
            quiet = false;
            if (p != null && p.Pattern == Pattern.Rainbow) Status("This part uses the rainbow pattern (presets only); pick another pattern to change it.");
            Painter.Preview(draft, ShowOnModel);
        }

        void Dirty()
        {
            dirty = true;
            if (!srcPresets && srcSel >= 0) saveBtn.Label.text = "Save*";
            Painter.Preview(draft, ShowOnModel);
            WearSoon(WearAfterEdit);   // you wear your edits too, a moment after you stop changing things
        }

        /// <summary>The "which colour glows" button: only for parts with two colours, once they glow.</summary>
        void UpdateGlowWhich(bool visor, bool pantsLinked, Part p, bool two)
        {
            bool show = !visor && !pantsLinked && p != null && p.Glow > 0;
            glowWhich.Button.gameObject.SetActive(show);
            if (!show) return;
            // one-colour patterns glow all over whatever the choice was, unless it's Rainbow
            glowWhich.Label.text = p.GlowOn == GlowOn.Rainbow ? "Rainbow" : !two ? "Colour"
                                 : p.GlowOn == GlowOn.First ? slotA.Label.text : p.GlowOn == GlowOn.Second ? slotB.Label.text : "Both";
        }

        void CycleGlowOn()
        {
            var p = CurrentPart;
            if (p == null || draft == null) return;
            bool two = p.Pattern != Pattern.Solid && p.Pattern != Pattern.Rainbow;
            // two colours: both / colour 1 / colour 2 / rainbow; one colour: its colour / rainbow
            p.GlowOn = two ? (GlowOn)(((int)p.GlowOn + 1) % 4) : p.GlowOn == GlowOn.Rainbow ? GlowOn.Both : GlowOn.Rainbow;
            ShowEditor();
            Dirty();
        }

        static string GlowText(float g) => g <= 0 ? "Glow: off" : $"Glow {Mathf.RoundToInt(g * 100)}%";

        void GlowChanged(float v)
        {
            if (quiet || draft == null) return;
            if (part == Visor) draft.VisorGlow = v;
            else { var p = CurrentPart; if (p == null) return; p.Glow = v; }
            glowLabel.text = GlowText(v);
            if (part != Visor)
            {
                var cp = CurrentPart;
                UpdateGlowWhich(false, part == Design.Pants && draft.PantsMatch, cp, cp != null && cp.Pattern != Pattern.Solid && cp.Pattern != Pattern.Rainbow);
            }
            Dirty();
        }

        void SetPattern(Pattern pat, string tex = "")
        {
            var p = CurrentPart;
            if (p == null) return;
            if (pat == Pattern.Texture && p.Pattern != Pattern.Texture) p.Count = TextureStartCount;
            else if (pat >= Pattern.Vertical && pat <= Pattern.Checker && p.Pattern == Pattern.Texture) p.Count = Part.DefaultCount;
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
            else { var p = CurrentPart; if (p == null) return; p.Count = (byte)Mathf.Clamp(Part.MinCount + MaxCount - Mathf.RoundToInt(v), Part.MinCount, MaxCount); }
            Dirty();
        }
    }
}
