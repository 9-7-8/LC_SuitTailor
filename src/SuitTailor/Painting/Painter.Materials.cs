using System;
using System.Linq;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>Textures and materials: making and uploading textures, setting the albedo and the glow on a copy of
    /// the template, destroying a painted material with its textures.</summary>
    internal static partial class Painter
    {
        static void DestroyMat(Material m)
        {
            var tex = m.HasProperty("_BaseColorMap") ? m.GetTexture("_BaseColorMap") : null;
            var emis = m.HasProperty("_EmissiveColorMap") ? m.GetTexture("_EmissiveColorMap") : null;
            UnityEngine.Object.Destroy(m);
            if (tex != null) UnityEngine.Object.Destroy(tex);
            if (emis != null) UnityEngine.Object.Destroy(emis);
        }

        static Texture2D NewTex(int size, string name) =>
            new Texture2D(size, size, TextureFormat.RGBA32, true, false) { name = name, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };

        /// <summary>Paint() works top-down; textures are bottom-up.</summary>
        static void Upload(Texture2D tex, Color32[] px, int size, bool final)
        {
            var flipped = new Color32[px.Length];
            for (int y = 0; y < size; y++) Array.Copy(px, y * size, flipped, (size - 1 - y) * size, size);
            tex.SetPixels32(flipped);
            tex.Apply(true, final);
        }

        static void SetAlbedo(Material m, Texture tex)
        {
            if (m.HasProperty("_BaseColorMap")) m.SetTexture("_BaseColorMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        }

        // The game only ships the shader variants its own materials use. The suit's keywords (double-sided, mask map,
        // normal map) plus the emission map aren't one of them: switching the emission map on makes the WHOLE suit glow
        // white (tested 2026-11-27). The same set without double-sided is one (the Woodpecker's material uses exactly
        // _DISABLE_SSR_TRANSPARENT _EMISSIVE_COLOR_MAP _MASKMAP _NORMALMAP _NORMALMAP_TANGENT_SPACE), so a glowing suit drops
        // double-sided and culls back faces like the Woodpecker does.
        static string[] plainKeywords, glowKeywords;
        static bool glowMenuNoted;

        static void SetGlow(Material m, Texture emis)
        {
            if (!m.HasProperty("_EmissiveColor")) return;
            if (plainKeywords == null)
            {
                plainKeywords = template.shaderKeywords;
                glowKeywords = plainKeywords.Where(k => k != "_DOUBLESIDED_ON").Concat(new[] { "_EMISSIVE_COLOR_MAP" }).Distinct().OrderBy(k => k).ToArray();
                Plugin.Log.LogInfo($"[ST] suit keywords: {string.Join(" ", plainKeywords)}; glowing suits use: {string.Join(" ", glowKeywords)}");
            }
            bool on = emis != null && templateIsGame;
            if (emis != null && !templateIsGame && !glowMenuNoted)
            {
                glowMenuNoted = true;
                Plugin.Log.LogInfo("[ST] glow shows once you are in a lobby: the game's own suit material isn't known yet");
            }
            m.shaderKeywords = on ? glowKeywords : plainKeywords;
            m.SetTexture("_EmissiveColorMap", on ? emis : null);
            m.SetColor("_EmissiveColor", on ? Color.white * GlowStrength : Color.black);
            if (m.HasProperty("_EmissiveColorLDR")) m.SetColor("_EmissiveColorLDR", on ? Color.white : Color.black);
            foreach (var (prop, glowValue) in new[] { ("_DoubleSidedEnable", 0f), ("_CullMode", 2f), ("_CullModeForward", 2f) })
                if (m.HasProperty(prop)) m.SetFloat(prop, on ? glowValue : template.GetFloat(prop));
        }

        // ---------------- for Armor Tailor (InternalsVisibleTo, 0.5.0) ----------------
        /// <summary>The game's own suit material, which can glow; null until one is known (glow shows once in a lobby).</summary>
        internal static Material GlowTemplate => Ready && templateIsGame ? template : null;
        /// <summary>The template's keywords with the glow map on and double-sided off (see SetGlow for why).</summary>
        internal static string[] GlowKeywords =>
            template == null ? new string[0] : template.shaderKeywords.Where(k => k != "_DOUBLESIDED_ON").Concat(new[] { "_EMISSIVE_COLOR_MAP" }).Distinct().OrderBy(k => k).ToArray();
        /// <summary>Glow textures are this many texels square.</summary>
        internal const int GlowSize = EmisSize;
        /// <summary>Starts a rainbow glow cycling on a glow texture (GlowSize square, uploaded readable; painted top-down).</summary>
        internal static void CycleGlow(Texture2D tex, Color32[] paintedTopDown, RainbowGlow rb) => StartCycling(tex, paintedTopDown, rb);
    }
}
