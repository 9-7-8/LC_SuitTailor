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

        /// <summary>Every material and texture Suit Tailor makes has a name starting with this. A painted suit's
        /// material is "SuitTailor suit" plus eight hex digits for its design, its textures "SuitTailor_" plus the same
        /// digits ("_glow" for the glow texture). Since 0.6.1.</summary>
        public const string MaterialPrefix = "SuitTailor";

        /// <summary>True if the material is one of Suit Tailor's painted suits. Its textures are made in code, shared
        /// by everything showing that design, and freed by Suit Tailor itself once nothing shows it: a memory mod
        /// should leave them alone (they can't be loaded again from any file). Since 0.6.1.</summary>
        public static bool IsPaintedSuit(Material material) => Painter.IsPainted(material);

        /// <summary>Share codes for the built-in presets, and for the suits saved on this PC if includeSaved is true. Send
        /// a code to other players and everyone can paint the same suit. Codes include the suit's name. Since 0.6.0 custom
        /// textures in them are named by their shared id, so other players get the texture when they paint the code.</summary>
        public static string[] GetDesigns(bool includeSaved) =>
            Library.Presets.Concat(includeSaved ? Library.Mine : Enumerable.Empty<Design>()).Where(d => d != null).Select(d => d.NetCode()).ToArray();

        /// <summary>Adds a tab next to Suits in the tailor screen (MoreCompany's cosmetics screen, or Suit Tailor's own
        /// screen), for add-ons such as Armor Tailor. Call it from your plugin's Awake. Each time a tailor screen is built,
        /// "build" gets an empty panel (600 x 480, where the suit designer sits) and the preview model's root (null if
        /// there's none), and returns what to call when the tab is shown (true) or hidden (false). Since 0.5.0.</summary>
        public static void AddTab(string label, System.Func<RectTransform, Transform, System.Action<bool>> build)
        {
            if (string.IsNullOrEmpty(label) || build == null) return;
            TailorTab.Extra.Add((label, build));
            Plugin.Log.LogInfo($"[ST] another mod added the {label} tab");
        }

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
