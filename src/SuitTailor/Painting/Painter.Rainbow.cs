using System.Collections.Generic;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>Rainbow glow (her call, 2026-12-04: "our own rainbow"): parts set to glow Rainbow get no fixed glow colour;
    /// instead their glow texels are recoloured a few times a second from a rainbow that flows over the suit, the same
    /// stripes as the Rainbow pattern, moving with time. Only the glow texture changes, so the suit keeps the game's own
    /// shader, folds and shading. Each painted design has one glow texture, shared by everyone wearing it.</summary>
    internal static partial class Painter
    {
        /// <summary>Glow texels that cycle: index into the uploaded glow texture, place on the rainbow (0..255), strength.</summary>
        internal class RainbowGlow { public int[] Index; public byte[] Phase, Gain; }

        /// <summary>A glow texture being recoloured. Still: the fixed glow under each cycling texel (same order as
        /// Rb.Index); the other texels never change, so nothing else of the picture is kept.</summary>
        class Cycling { public Texture2D Tex; public Color32[] Still; public RainbowGlow Rb; }

        const float RainbowSeconds = 4f;      // one trip round the colours
        const float RainbowStep = 1f / 15f;   // recolour 15 times a second
        static readonly List<Cycling> cycling = new List<Cycling>();
        static Color32[] rainbowLut;
        static float nextRainbow;

        /// <summary>Starts recolouring a glow texture (uploaded readable, from the painted pixels: in texture order,
        /// or top row first if topDown). With no rainbow, stops any cycling the texture had.</summary>
        static void StartCycling(Texture2D tex, Color32[] painted, RainbowGlow rb, bool topDown = false)
        {
            cycling.RemoveAll(c => c.Tex == tex);
            if (rb == null || rb.Index.Length == 0) return;
            if (!tex.isReadable || tex.format != TextureFormat.RGBA32)
            {
                Plugin.Log.LogWarning($"[ST] the glow texture '{tex.name}' can't be recoloured ({tex.format}, readable {tex.isReadable}): its rainbow glow stays still");
                return;
            }
            var still = new Color32[rb.Index.Length];
            for (int k = 0; k < still.Length; k++)
            {
                int e = rb.Index[k];
                still[k] = painted[topDown ? (EmisSize - 1 - e / EmisSize) * EmisSize + e % EmisSize : e];
            }
            cycling.Add(new Cycling { Tex = tex, Still = still, Rb = rb });
        }

        static void PumpRainbow()
        {
            if (cycling.Count == 0 || Time.unscaledTime < nextRainbow) return;
            nextRainbow = Time.unscaledTime + RainbowStep;
            if (rainbowLut == null)
            {
                rainbowLut = new Color32[256];
                for (int i = 0; i < 256; i++) rainbowLut[i] = PixelMath.Rainbow(i / 256f);
            }
            int shift = (int)(Time.unscaledTime / RainbowSeconds * 256f) & 255;
            for (int n = cycling.Count - 1; n >= 0; n--)
            {
                var c = cycling[n];
                if (c.Tex == null) { cycling.RemoveAt(n); continue; }   // its material was dropped
                var px = c.Tex.GetPixelData<Color32>(0);   // the texture's own pixels: only the cycling texels are rewritten
                var rb = c.Rb;
                for (int k = 0; k < rb.Index.Length; k++)
                {
                    var col = rainbowLut[(rb.Phase[k] - shift) & 255];   // minus: the colours flow up the suit
                    int g = rb.Gain[k];
                    var o = c.Still[k];
                    px[rb.Index[k]] = new Color32((byte)System.Math.Min(255, o.r + col.r * g / 255), (byte)System.Math.Min(255, o.g + col.g * g / 255),
                                                  (byte)System.Math.Min(255, o.b + col.b * g / 255), 255);
                }
                c.Tex.Apply(true, false);
            }
        }

#if DEBUG
        /// <summary>Self-test only: how many glow textures are cycling now.</summary>
        internal static int CyclingForTest => cycling.Count;
#endif
    }
}
