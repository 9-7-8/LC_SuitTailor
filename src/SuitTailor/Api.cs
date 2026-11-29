using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>For other mods: put Suit Tailor designs on anything that uses the player model. Call these from the main
    /// thread. Names and parameters here won't change, so it's safe to find them by reflection ("SuitTailor.Api").</summary>
    public static class Api
    {
        /// <summary>The Tailored Suit's name in the game's suit list. Each player's own design goes on it, so on its own
        /// it's only a placeholder.</summary>
        public const string SuitName = Suits.SuitName;

        /// <summary>Share codes for the built-in presets, and for the suits saved on this PC if includeSaved is true. Send
        /// a code to other players and everyone can paint the same suit. Codes include the suit's name.</summary>
        public static string[] GetDesigns(bool includeSaved) =>
            Library.Presets.Concat(includeSaved ? Library.Mine : Enumerable.Empty<Design>()).Where(d => d != null).Select(d => d.ToCode()).ToArray();

        /// <summary>Paints a design onto a renderer (soon after, if it hasn't been painted yet). Returns false if the code
        /// can't be read or the game's suit hasn't loaded yet. The painted suit is kept while the renderer uses it.</summary>
        public static bool Paint(Renderer renderer, string code)
        {
            if (renderer == null || !Painter.Ready || !Design.TryParse(code, out var d)) return false;
            Painter.Request(d, m => { if (renderer != null) renderer.sharedMaterial = m; });
            return true;
        }
    }
}
