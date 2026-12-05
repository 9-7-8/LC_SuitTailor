using System;
using UnityEngine;
using static SuitTailor.PixelMath;

namespace SuitTailor
{
    /// <summary>The painting itself (worker thread): a design in, the suit's pixels (and glow) out.</summary>
    internal static partial class Painter
    {
        static Painted Paint(Design d)
        {
            var outPx = (Color32[])basePx.Clone();
            bool glow = d.AnyGlow;
            var glowPx = glow ? new Color32[basePx.Length] : null;
            // rainbow glow (animated): per glow texel, how strong (summed over the texels it covers) and where on the rainbow
            int ef = Size / EmisSize;
            float[] rbGain = null; float[] rbPhase = null;
            float height = RegionMap.UpMax - RegionMap.UpMin;
            var bp = d.Parts[Design.Backpack];
            // region -> part: 1 shirt, 2 pants, 3 straps, 4 helmet, 5 tanks, 7 tank bands, 8 air filters (straps), 9 gloves and boots
            var parts = new[] { null, d.Parts[Design.Shirt], d.PantsEffective, d.Parts[Design.Straps], d.Parts[Design.Helmet], bp, null, bp, d.Parts[Design.Straps], d.Parts[Design.Gear] };
            // per region: stripe / tile size and texture (looked up once; a missing texture draws colour 1)
            var size = new float[Regions];
            var texs = new Textures.Tex[Regions];
            for (int r = 1; r < Regions; r++)
            {
                if (parts[r] == null) continue;
                size[r] = height / Math.Max(2, (int)parts[r].Count);
                if (parts[r].Pattern == Pattern.Texture) texs[r] = Textures.Get(parts[r].Tex);
            }
            for (int i = 0; i < RegionMap.Region.Length; i++)
            {
                int r = RegionMap.Region[i];
                if (r == 0 || r >= Regions) continue;
                int k = RegionMap.CoordIndex[i];
                float L = baseL[i];
                float shade = (float)Math.Sqrt(L / refL[r]);
                if (r == 6)
                {
                    // visor: tint the glass, keeping its reflections
                    float a = d.VisorAlpha;
                    if (a <= 0f) continue;
                    shade = Clamp(shade, 0.5f, 1.6f);
                    var o = basePx[i];
                    outPx[i] = new Color32(
                        Mix(o.r, d.Visor.r * shade, a), Mix(o.g, d.Visor.g * shade, a), Mix(o.b, d.Visor.b * shade, a), 255);
                    if (glow && d.VisorGlow > 0) glowPx[i] = Scale(d.Visor, d.VisorGlow * a);
                    continue;
                }
                shade = Clamp(shade, 0.6f, 1.35f);
                var p = parts[r];
                float u = RegionMap.UpMin + RegionMap.QUp[k] / 65535f * height;
                float s = RegionMap.SideMin + RegionMap.QSide[k] / 65535f * (RegionMap.SideMax - RegionMap.SideMin);
                float w = size[r];
                // a: how much of colour 1 (the rest is colour 2)
                float a1;
                switch (p.Pattern)
                {
                    case Pattern.Vertical: a1 = Odd(s / w) ? 0f : 1f; break;
                    case Pattern.Horizontal: a1 = Odd(u / w) ? 0f : 1f; break;
                    case Pattern.DiagonalL: a1 = Odd((u + s) * 0.7071f / w) ? 0f : 1f; break;
                    case Pattern.DiagonalR: a1 = Odd((u - s) * 0.7071f / w) ? 0f : 1f; break;
                    case Pattern.Checker: a1 = (Floor(u / w) + Floor(s / w)) % 2 != 0 ? 0f : 1f; break;
                    case Pattern.TwoTone: a1 = r == 7 ? 0f : 1f; break;   // backpack: tanks / the bands round them
                    case Pattern.Texture:
                        var t = texs[r];
                        a1 = t == null ? 1f : Textures.Sample(t, s / w, u / w);   // white = colour 1, black = colour 2
                        break;
                    case Pattern.Skeleton: a1 = SkeletonMask.Bone == null ? 1f : SkeletonMask.Bone[i] / 255f; break;   // bones = colour 1
                    default: a1 = 1f; break;
                }
                Color32 c = p.Pattern == Pattern.Rainbow ? Rainbow((u - RegionMap.UpMin + s - RegionMap.SideMin) / height * 2f)
                          : a1 >= 1f ? p.A : a1 <= 0f ? p.B : Lerp(p.B, p.A, a1);
                outPx[i] = new Color32(B(c.r * shade), B(c.g * shade), B(c.b * shade), 255);
                if (glow && p.Glow > 0 && p.GlowOn == GlowOn.Rainbow)
                {
                    if (rbGain == null) { rbGain = new float[EmisSize * EmisSize]; rbPhase = new float[EmisSize * EmisSize]; }
                    int e = (i / Size / ef) * EmisSize + (i % Size) / ef;
                    rbGain[e] += p.Glow;
                    float ph = (u - RegionMap.UpMin + s - RegionMap.SideMin) / height * 2f;
                    rbPhase[e] = ph - (float)Math.Floor(ph);   // the same flow as the Rainbow pattern
                }
                else if (glow && p.Glow > 0)
                {
                    // only colour 1, only colour 2, or both glow (one-colour patterns: always)
                    float g = p.Pattern == Pattern.Solid || p.Pattern == Pattern.Rainbow || p.GlowOn == GlowOn.Both ? 1f
                            : p.GlowOn == GlowOn.First ? a1 : 1f - a1;
                    if (g > 0f) glowPx[i] = Scale(c, p.Glow * g);
                }
            }
            var res = new Painted { Albedo = outPx, Emis = glow ? Shrink(glowPx) : null };
            if (rbGain != null) res.Rainbow = RainbowTexels(rbGain, rbPhase, ef * ef);
            return res;
        }

        /// <summary>The glow texels that cycle, in texture order (bottom-up, as uploaded), with their strength and phase.</summary>
        static RainbowGlow RainbowTexels(float[] gain, float[] phase, int perTexel)
        {
            int n = 0;
            for (int e = 0; e < gain.Length; e++) if (gain[e] > 0) n++;
            var r = new RainbowGlow { Index = new int[n], Phase = new byte[n], Gain = new byte[n] };
            int k = 0;
            for (int e = 0; e < gain.Length; e++)
            {
                if (gain[e] <= 0) continue;
                int y = e / EmisSize, x = e % EmisSize;
                r.Index[k] = (EmisSize - 1 - y) * EmisSize + x;
                r.Phase[k] = (byte)(phase[e] * 255.99f);
                r.Gain[k] = PixelMath.B(Math.Min(1f, gain[e] / perTexel) * 255f);
                k++;
            }
            return r;
        }

        /// <summary>Size x Size -> EmisSize x EmisSize, averaging blocks.</summary>
        static Color32[] Shrink(Color32[] px)
        {
            int f = Size / EmisSize;
            var o = new Color32[EmisSize * EmisSize];
            for (int y = 0; y < EmisSize; y++)
                for (int x = 0; x < EmisSize; x++)
                {
                    int r = 0, g = 0, b = 0;
                    for (int dy = 0; dy < f; dy++)
                        for (int dx = 0; dx < f; dx++)
                        {
                            var c = px[(y * f + dy) * Size + x * f + dx];
                            r += c.r; g += c.g; b += c.b;
                        }
                    int n = f * f;
                    o[y * EmisSize + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
                }
            return o;
        }
    }
}
