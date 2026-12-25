using System;
using UnityEngine;
using static SuitTailor.PixelMath;

namespace SuitTailor
{
    /// <summary>The painting itself (worker thread): a design in, the suit's pixels (and glow) out.</summary>
    internal static partial class Painter
    {
        const int VisorRegion = 6, BandsRegion = 7;                  // region numbers in regions.bin (the full list is in PaintTopDown)
        const float QMax = 65535f;                                   // body coordinates are stored as 0..65535
        const float ShadeMin = 0.6f, ShadeMax = 1.35f;               // how far the suit's folds may darken or lighten a painted colour
        const float VisorShadeMin = 0.5f, VisorShadeMax = 1.6f;      // the glass keeps stronger highlights
        const float Diagonal = 0.7071f;                              // 1 / sqrt(2): diagonal stripes as wide as straight ones
        const float RainbowTurns = 2f;                               // times the rainbow repeats over the body's height

        /// <summary>Paints a design. The result's rows are in texture order (bottom row first), ready to upload.</summary>
        static Painted Paint(Design d)
        {
            var res = PaintTopDown(d);
            FlipRows(res.Albedo, Size);
            if (res.Emis != null) FlipRows(res.Emis, EmisSize);
            return res;
        }

        /// <summary>The region map, the skeleton mask and the template's pixels are all stored top row first, so the
        /// painting works that way round.</summary>
        static Painted PaintTopDown(Design d)
        {
            var outPx = (Color32[])basePx.Clone();
            bool glow = d.AnyGlow;
            // glow is made straight at its own size: each glow texel is the average of the ef x ef suit texels under
            // it, summed here per channel (4 x 255 fits a ushort) and divided at the end
            int ef = Size / EmisSize;
            var glowSum = glow ? new ushort[EmisSize * EmisSize * 3] : null;
            // rainbow glow (animated): per glow texel, how strong (summed over the texels it covers) and where on the rainbow
            float[] rbGain = null; float[] rbPhase = null;
            float height = RegionMap.UpMax - RegionMap.UpMin;
            var bp = d.Parts[Design.Backpack];
            // region -> part: 1 shirt, 2 pants, 3 straps, 4 helmet, 5 tanks, 7 tank bands, 8 air filters (straps), 9 gloves and boots
            var parts = new[] { null, d.Parts[Design.Shirt], d.PantsEffective, d.Parts[Design.Straps], d.Parts[Design.Helmet], bp, null, bp, d.Parts[Design.Straps], d.Parts[Design.Gear] };
            // per region: stripe / tile size and texture (looked up once; a missing texture draws colour 1)
            var size = new float[Regions];
            var texs = new Textures.Tex[Regions];
            byte[] bones = null;
            for (int r = 1; r < Regions; r++)
            {
                if (parts[r] == null) continue;
                size[r] = height / Math.Max((int)Part.MinCount, (int)parts[r].Count);
                if (parts[r].Pattern == Pattern.Texture) texs[r] = Textures.Get(parts[r].Tex);
                if (parts[r].Pattern == Pattern.Skeleton) bones = SkeletonMask.Bone;
            }
            int painted = 0;   // texels with a region so far: the index into the body coordinates
            for (int i = 0; i < RegionMap.Region.Length; i++)
            {
                int r = RegionMap.Region[i];
                if (r == 0) continue;
                int k = painted++;
                if (r >= Regions) continue;
                float shade = (float)Math.Sqrt(Lum(basePx[i]) / refL[r]);
                if (r == VisorRegion)
                {
                    // visor: tint the glass, keeping its reflections
                    float a = d.VisorAlpha;
                    if (a <= 0f) continue;
                    shade = Clamp(shade, VisorShadeMin, VisorShadeMax);
                    var o = basePx[i];
                    outPx[i] = new Color32(
                        Mix(o.r, d.Visor.r * shade, a), Mix(o.g, d.Visor.g * shade, a), Mix(o.b, d.Visor.b * shade, a), 255);
                    if (glow && d.VisorGlow > 0) AddGlow(glowSum, i, ef, Scale(d.Visor, d.VisorGlow * a));
                    continue;
                }
                shade = Clamp(shade, ShadeMin, ShadeMax);
                var p = parts[r];
                float u = RegionMap.UpMin + RegionMap.QUp[k] / QMax * height;
                float s = RegionMap.SideMin + RegionMap.QSide[k] / QMax * (RegionMap.SideMax - RegionMap.SideMin);
                float w = size[r];
                // a: how much of colour 1 (the rest is colour 2)
                float a1;
                switch (p.Pattern)
                {
                    case Pattern.Vertical: a1 = Odd(s / w) ? 0f : 1f; break;
                    case Pattern.Horizontal: a1 = Odd(u / w) ? 0f : 1f; break;
                    case Pattern.DiagonalL: a1 = Odd((u + s) * Diagonal / w) ? 0f : 1f; break;
                    case Pattern.DiagonalR: a1 = Odd((u - s) * Diagonal / w) ? 0f : 1f; break;
                    case Pattern.Checker: a1 = (Floor(u / w) + Floor(s / w)) % 2 != 0 ? 0f : 1f; break;
                    case Pattern.TwoTone: a1 = r == BandsRegion ? 0f : 1f; break;   // backpack: tanks / the bands round them
                    case Pattern.Texture:
                        var t = texs[r];
                        a1 = t == null ? 1f : Textures.Sample(t, s / w, u / w);   // white = colour 1, black = colour 2
                        break;
                    case Pattern.Skeleton: a1 = bones == null ? 1f : bones[i] / 255f; break;   // bones = colour 1
                    default: a1 = 1f; break;
                }
                Color32 c = p.Pattern == Pattern.Rainbow ? Rainbow((u - RegionMap.UpMin + s - RegionMap.SideMin) / height * RainbowTurns)
                          : a1 >= 1f ? p.A : a1 <= 0f ? p.B : Lerp(p.B, p.A, a1);
                outPx[i] = new Color32(B(c.r * shade), B(c.g * shade), B(c.b * shade), 255);
                if (glow && p.Glow > 0 && p.GlowOn == GlowOn.Rainbow)
                {
                    if (rbGain == null) { rbGain = new float[EmisSize * EmisSize]; rbPhase = new float[EmisSize * EmisSize]; }
                    int e = GlowTexel(i, ef);
                    rbGain[e] += p.Glow;
                    float ph = (u - RegionMap.UpMin + s - RegionMap.SideMin) / height * RainbowTurns;
                    rbPhase[e] = ph - (float)Math.Floor(ph);   // the same flow as the Rainbow pattern
                }
                else if (glow && p.Glow > 0)
                {
                    // only colour 1, only colour 2, or both glow (one-colour patterns: always)
                    float g = p.Pattern == Pattern.Solid || p.Pattern == Pattern.Rainbow || p.GlowOn == GlowOn.Both ? 1f
                            : p.GlowOn == GlowOn.First ? a1 : 1f - a1;
                    if (g > 0f) AddGlow(glowSum, i, ef, Scale(c, p.Glow * g));
                }
            }
            var res = new Painted { Albedo = outPx, Emis = glow ? Average(glowSum, ef * ef) : null };
            if (rbGain != null) res.Rainbow = RainbowTexels(rbGain, rbPhase, ef * ef);
            return res;
        }

        /// <summary>The glow texel over suit texel i (both counted top row first).</summary>
        static int GlowTexel(int i, int ef) => (i / Size / ef) * EmisSize + (i % Size) / ef;

        static void AddGlow(ushort[] sum, int i, int ef, Color32 c)
        {
            int e = GlowTexel(i, ef) * 3;
            sum[e] += c.r; sum[e + 1] += c.g; sum[e + 2] += c.b;
        }

        /// <summary>Channel sums -> glow pixels: each the average of the suit texels under it.</summary>
        static Color32[] Average(ushort[] sum, int perTexel)
        {
            var o = new Color32[sum.Length / 3];
            for (int e = 0; e < o.Length; e++)
                o[e] = new Color32((byte)(sum[e * 3] / perTexel), (byte)(sum[e * 3 + 1] / perTexel), (byte)(sum[e * 3 + 2] / perTexel), 255);
            return o;
        }

        /// <summary>Turns a square picture upside down in place (top row first to bottom row first, or back).</summary>
        static void FlipRows(Color32[] px, int size)
        {
            var row = new Color32[size];
            for (int y = 0; y < size / 2; y++)
            {
                int top = y * size, bottom = (size - 1 - y) * size;
                Array.Copy(px, top, row, 0, size);
                Array.Copy(px, bottom, px, top, size);
                Array.Copy(row, 0, px, bottom, size);
            }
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
    }
}
