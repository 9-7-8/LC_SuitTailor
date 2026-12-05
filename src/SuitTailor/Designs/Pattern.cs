namespace SuitTailor
{
    /// <summary>How a part is coloured. The numbers are stored in share codes: never renumber them.</summary>
    internal enum Pattern : byte { Solid = 0, Vertical = 1, Horizontal = 2, DiagonalL = 3, DiagonalR = 4, Checker = 5, TwoTone = 6, Rainbow = 7, Texture = 8, Skeleton = 9 }

    /// <summary>Which of a part's two colours glows, or Rainbow: the whole part glows in a rainbow that flows over the
    /// suit (animated; her call 2026-12-04, "our own rainbow"). Stored in share codes in the pattern byte's top two bits;
    /// Suit Tailor 0.3.1-0.3.2 read Rainbow (3) as Both, so they see the part glow in its own colours.</summary>
    internal enum GlowOn : byte { Both = 0, First = 1, Second = 2, Rainbow = 3 }
}
