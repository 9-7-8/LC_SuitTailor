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
                Color32 c;
                switch (p.Pattern)
                {
                    case Pattern.Vertical: c = Odd(s / w) ? p.B : p.A; break;
                    case Pattern.Horizontal: c = Odd(u / w) ? p.B : p.A; break;
                    case Pattern.DiagonalL: c = Odd((u + s) * 0.7071f / w) ? p.B : p.A; break;
                    case Pattern.DiagonalR: c = Odd((u - s) * 0.7071f / w) ? p.B : p.A; break;
                    case Pattern.Checker: c = (Floor(u / w) + Floor(s / w)) % 2 != 0 ? p.B : p.A; break;
                    case Pattern.TwoTone: c = r == 7 ? p.B : p.A; break;   // backpack: tanks / the bands round them
                    case Pattern.Rainbow: c = Rainbow((u - RegionMap.UpMin + s - RegionMap.SideMin) / height * 2f); break;
                    case Pattern.Texture:
                        var t = texs[r];
                        c = t == null ? p.A : Lerp(p.B, p.A, Textures.Sample(t, s / w, u / w));   // white = colour 1, black = colour 2
                        break;
                    case Pattern.Skeleton: c = SkeletonMask.Bone == null ? p.A : Lerp(p.B, p.A, SkeletonMask.Bone[i] / 255f); break;   // bones = colour 1
                    default: c = p.A; break;
                }
                outPx[i] = new Color32(B(c.r * shade), B(c.g * shade), B(c.b * shade), 255);
                if (glow && p.Glow > 0) glowPx[i] = Scale(c, p.Glow);
            }
            return new Painted { Albedo = outPx, Emis = glow ? Shrink(glowPx) : null };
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
