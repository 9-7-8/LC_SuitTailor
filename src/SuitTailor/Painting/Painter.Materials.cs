using System.Linq;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>Textures and materials: making and uploading textures, setting the albedo and the glow on a copy of
    /// the template.</summary>
    internal static partial class Painter
    {
        /// <summary>Every painted suit's material name starts with this; the rest tells designs apart.</summary>
        const string MaterialName = "SuitTailor suit";
        const string TextureName = "SuitTailor_";

        static bool Compressing(bool keep) => !keep && Settings.CompressSuits.Value;

        /// <summary>A texture for painted pixels. keep: it will be painted again in place (the preview, a rainbow
        /// glow), so it stays readable and is never compressed.</summary>
        static Texture2D NewTex(int size, string name, bool keep) =>
            // without an alpha channel Texture2D.Compress picks DXT1, half the size of DXT5
            new Texture2D(size, size, Compressing(keep) ? TextureFormat.RGB24 : TextureFormat.RGBA32, true, false)
            { name = name, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };

        /// <summary>Sends painted pixels (rows in texture order) to the graphics card. Unless the texture is kept
        /// for repainting, its copy in system memory is let go, and with CompressSuitTextures it's compressed first.</summary>
        static void Upload(Texture2D tex, Color32[] px, bool keep)
        {
            tex.SetPixels32(px);
            if (!Compressing(keep)) { tex.Apply(true, !keep); return; }
            tex.Apply(true, false);     // mipmaps first: they can't be made from compressed pixels
            tex.Compress(false);
            tex.Apply(false, true);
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
        /// <summary>Starts a rainbow glow cycling on a glow texture (GlowSize square, RGBA32, uploaded readable; the
        /// painted pixels given top row first). With no rainbow, stops any cycling the texture had.</summary>
        internal static void CycleGlow(Texture2D tex, Color32[] paintedTopDown, RainbowGlow rb) => StartCycling(tex, paintedTopDown, rb, topDown: true);
    }
}
