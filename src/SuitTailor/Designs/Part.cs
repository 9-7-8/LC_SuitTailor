using UnityEngine;

namespace SuitTailor
{
    /// <summary>One part of the suit: a pattern, its two colours (B is only used by patterns), how much it glows,
    /// how big its stripes / tiles are and, for the Texture pattern, which texture.</summary>
    internal class Part
    {
        /// <summary>Stripes or tiles per body height: what a new part starts with, and the fewest there can be.</summary>
        public const byte DefaultCount = 28, MinCount = 2;

        public Pattern Pattern;
        public Color32 A, B;
        public float Glow;            // 0..1
        public GlowOn GlowOn;         // which colour glows (patterns with two colours), or an animated rainbow
        public byte Count = DefaultCount;       // stripes or tiles per body height
        public string Tex = "";       // texture file name without .png (Pattern.Texture)
        public Part Clone() => new Part { Pattern = Pattern, A = A, B = B, Glow = Glow, GlowOn = GlowOn, Count = Count, Tex = Tex };
    }
}
