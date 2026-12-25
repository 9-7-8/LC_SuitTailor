using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>The template: the vanilla suit material every painted suit is a copy of, and its texture read back
    /// once as the starting point for painting.</summary>
    internal static partial class Painter
    {
        const float MinReferenceBrightness = 0.02f;       // keeps the shade (a division by it) finite on a black region
        const float DefaultReferenceBrightness = 0.5f;    // a region with no texels

        static Color32[] basePx;
        static readonly float[] refL = new float[Regions];   // each region's median brightness in the vanilla suit
        static Material template;
        static bool templateIsGame;   // the game's own suit material (MoreCompany's menu copy can't glow: its shader lacks the variants)
        static TemplateFrom templateFrom;

        /// <summary>Where a template came from, least to most sure it's the game's own suit material. Several mods
        /// (Crest, Outpost 31, FNAF Moon, Wesley's Enemy Variants, Blood Witch, Lategame Upgrades...) ship their own
        /// copy called DefaultPlayerSuit in their asset bundles, with their own copy of the shader that lacks the glow
        /// variant: painting onto one of those turns a glowing suit all white.</summary>
        public enum TemplateFrom
        {
            MenuModel,     // MoreCompany's or our preview model's material: can't glow
            NameGuessed,   // the only loaded material called DefaultPlayerSuit: almost surely the game's
            NameAmbiguous, // one of several called DefaultPlayerSuit (mods' copies): paints, but doesn't glow
            Rack,          // the default suit on the ship's rack: the game's own, can glow
        }

        static bool CanGlow(TemplateFrom f) => f == TemplateFrom.Rack || f == TemplateFrom.NameGuessed;
        static int Rank(TemplateFrom f) => f == TemplateFrom.Rack ? 3 : f == TemplateFrom.NameGuessed ? 2 : 1;

        public static bool Ready => basePx != null && template != null;

        /// <summary>The template is as sure as a search by name can make it: looking through the loaded materials
        /// again can't find a better one (only the lobby's rack suit can still replace it).</summary>
        public static bool TemplateSettled => Ready && Rank(templateFrom) >= Rank(TemplateFrom.NameGuessed);

        /// <summary>Takes the vanilla suit material (from the ship's suit list, or MoreCompany's menu model) as the
        /// template for every painted suit. Reading the texture back has to happen on the main thread.</summary>
        public static void SetTemplate(Material m, TemplateFrom from)
        {
            if (m == null) return;
            if (Ready)
            {
                // move to a surer template once there is one: in a lobby, always the rack's own suit material
                if (Rank(from) > Rank(templateFrom) || (from == TemplateFrom.Rack && m != template)) UseGameTemplate(m, from);
                return;
            }
            var tex = (m.HasProperty(BaseColorMap) ? m.GetTexture(BaseColorMap) : null) ?? m.mainTexture;
            if (tex == null) return;
            RegionMap.EnsureLoaded();
            var rt = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            var read = new Texture2D(Size, Size, TextureFormat.RGBA32, false, false);
            read.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            read.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = read.GetPixels32();
            UnityEngine.Object.Destroy(read);
            // ReadPixels rows run bottom-up; the region map was baked top-down
            basePx = new Color32[px.Length];
            for (int y = 0; y < Size; y++) Array.Copy(px, (Size - 1 - y) * Size, basePx, y * Size, Size);
            var per = new List<float>[Regions];
            for (int r = 0; r < Regions; r++) per[r] = new List<float>();
            for (int i = 0; i < RegionMap.Region.Length; i++) if (RegionMap.Region[i] != 0 && RegionMap.Region[i] < Regions) per[RegionMap.Region[i]].Add(PixelMath.Lum(basePx[i]));
            for (int r = 1; r < Regions; r++)
            {
                per[r].Sort();
                refL[r] = per[r].Count > 0 ? Math.Max(per[r][per[r].Count / 2], MinReferenceBrightness) : DefaultReferenceBrightness;
            }
            template = m;
            templateFrom = from;
            templateIsGame = CanGlow(from);
            Plugin.Log.LogInfo($"[ST] template '{m.name}' ({from}) texture '{tex.name}' {tex.width}x{tex.height}; reference brightness " +
                               string.Join(" ", refL.Skip(1).Select(x => x.ToString("0.00"))));
        }

        /// <summary>Switches every painted suit over to the game's own suit material (drops the cache; suits repaint).
        /// The texture read back at first stays the painting base (every copy is the same vanilla suit).</summary>
        static void UseGameTemplate(Material m, TemplateFrom from)
        {
            foreach (var e in cache.Values) Destroy(e);
            cache.Clear();
            queue.Clear();
            DropPreview();
            template = m;
            templateFrom = from;
            templateIsGame = CanGlow(from);
            plainKeywords = glowKeywords = null;
            Plugin.Log.LogInfo($"[ST] now painting onto '{m.name}' ({from}; {string.Join(" ", m.shaderKeywords)})");
        }
    }
}
