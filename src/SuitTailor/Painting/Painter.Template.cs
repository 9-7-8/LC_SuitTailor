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
        static Color32[] basePx;
        static float[] baseL;
        static float[] refL = new float[Regions];
        static Material template;
        static bool templateIsGame;   // the game's own suit material (MoreCompany's menu copy can't glow: its shader lacks the variants)

        public static bool Ready => basePx != null && template != null;

        /// <summary>Takes the vanilla suit material (from the ship's suit list, or MoreCompany's menu model) as the
        /// template for every painted suit. Reading the texture back has to happen on the main thread.</summary>
        public static void SetTemplate(Material m, bool gameSuit = false)
        {
            if (m == null) return;
            if (Ready)
            {
                // upgrade from MoreCompany's menu copy to the game's own suit material once it's available
                if (gameSuit && !templateIsGame) UseGameTemplate(m);
                return;
            }
            var tex = (m.HasProperty("_BaseColorMap") ? m.GetTexture("_BaseColorMap") : null) ?? m.mainTexture;
            if (tex == null) return;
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
            baseL = new float[basePx.Length];
            for (int i = 0; i < basePx.Length; i++) baseL[i] = PixelMath.Lum(basePx[i]);
            var per = new List<float>[Regions];
            for (int r = 0; r < Regions; r++) per[r] = new List<float>();
            for (int i = 0; i < RegionMap.Region.Length; i++) if (RegionMap.Region[i] != 0 && RegionMap.Region[i] < Regions) per[RegionMap.Region[i]].Add(baseL[i]);
            for (int r = 1; r < Regions; r++)
            {
                per[r].Sort();
                refL[r] = per[r].Count > 0 ? Math.Max(per[r][per[r].Count / 2], 0.02f) : 0.5f;
            }
            template = m;
            templateIsGame = gameSuit;
            Plugin.Log.LogInfo($"[ST] template '{m.name}' texture '{tex.name}' {tex.width}x{tex.height}; reference brightness " +
                               string.Join(" ", refL.Skip(1).Select(x => x.ToString("0.00"))));
        }

        /// <summary>Switches every painted suit over to the game's own suit material (drops the cache; suits repaint).</summary>
        static void UseGameTemplate(Material m)
        {
            foreach (var e in cache.Values) if (e.Mat != null) DestroyMat(e.Mat);
            cache.Clear();
            DropPreview();
            template = m;
            templateIsGame = true;
            plainKeywords = glowKeywords = null;
            Plugin.Log.LogInfo($"[ST] now painting onto the game's own suit material '{m.name}' ({string.Join(" ", m.shaderKeywords)})");
        }
    }
}
