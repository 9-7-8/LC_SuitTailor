using System;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>Small colour and number helpers for the paint worker threads (no Unity objects, so thread-safe).</summary>
    internal static class PixelMath
    {
        /// <summary>Relative luminance, 0..1.</summary>
        public static float Lum(Color32 c) => (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) / 255f;

        public static Color32 Lerp(Color32 a, Color32 b, float t) =>
            new Color32(B(a.r + (b.r - a.r) * t), B(a.g + (b.g - a.g) * t), B(a.b + (b.b - a.b) * t), 255);

        public static Color32 Scale(Color32 c, float k) => new Color32(B(c.r * k), B(c.g * k), B(c.b * k), 255);

        public static int Floor(float x) => (int)Math.Floor(x) & 0x7fffffff;
        public static bool Odd(float x) => (Floor(x) & 1) == 1;
        public static float Clamp(float x, float lo, float hi) => x < lo ? lo : x > hi ? hi : x;
        /// <summary>A channel value rounded and clamped to 0..255.</summary>
        public static byte B(float x) => (byte)(x < 0 ? 0 : x > 255 ? 255 : x + 0.5f);
        public static byte Mix(byte o, float t, float a) => B(o * (1 - a) + t * a);

        const float RainbowSaturation = 0.85f;

        /// <summary>The rainbow's colour at h (any number; it repeats every 1).</summary>
        public static Color32 Rainbow(float h)
        {
            h -= (float)Math.Floor(h);
            Color c = Color.HSVToRGB(h, RainbowSaturation, 1f);
            return c;
        }
    }
}
