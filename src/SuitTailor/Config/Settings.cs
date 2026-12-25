using BepInEx.Configuration;

namespace SuitTailor
{
    /// <summary>Suit Tailor's settings (BepInEx/config/nine78.suittailor.cfg). All apply straight away.</summary>
    internal static class Settings
    {
        public static ConfigEntry<bool> SavedSuitsOnRack;
        public static ConfigEntry<bool> ShareTextures, ReceiveTextures, DiskCache;
        public static ConfigEntry<int> MaxTextureSide, MaxTextureKB;
        public static ConfigEntry<bool> PaintWhenSeen, CompressSuits;
        public static ConfigEntry<int> MaxPaintedSuits;

        public static void Bind(ConfigFile c)
        {
            SavedSuitsOnRack = c.Bind("Shared suits", "SavedSuitsOnRack", true,
                "Needs More Suits (x753). Every player's saved suits (from My suits, not presets) hang on the ship's rack after all " +
                "the other suits, so anyone in the lobby can put them on. A suit you save shows up straight away. " +
                "If false, your suits aren't shared, and if the host has it false, nobody's are. Without More Suits it does nothing.");
            const string S = "Texture sharing";
            ShareTextures = c.Bind(S, "ShareMyTextures", true,
                "Send the custom textures (PNGs from your textures folder) your suits use to the other players, so they see them too. " +
                "Only the picture's grey levels are sent, re-encoded, and named by a hash of its pixels: never the file name, its path or anything else in the file. " +
                "If false, other players see those parts in colour 1.");
            ReceiveTextures = c.Bind(S, "ReceiveTextures", true,
                "Show other players' custom textures. If false, nothing is downloaded for you and their textured parts show in colour 1 " +
                "(as the host you still pass textures on to the others).");
            MaxTextureSide = c.Bind(S, "MaxTextureSide", 256, new ConfigDescription(
                "Largest width or height, in pixels, of a texture sent or shown. Your textures are scaled down to fit before they're sent; " +
                "bigger ones that arrive are scaled down for you.", new AcceptableValueRange<int>(16, 1024)));
            MaxTextureKB = c.Bind(S, "MaxTextureKB", 128, new ConfigDescription(
                "Largest texture sent or accepted, in kilobytes once compressed. Bigger ones aren't sent, and are refused when they arrive " +
                "(that part shows in colour 1).", new AcceptableValueRange<int>(8, 1024)));
            DiskCache = c.Bind(S, "DiskCache", true,
                "Keep textures you've received on disk (SuitTailor/texture-cache next to your saved suits, at most 200), so the same one " +
                "isn't downloaded again in a later lobby.");
            const string M = "Memory";
            PaintWhenSeen = c.Bind(M, "PaintRackSuitsWhenSeen", true,
                "Paint a saved suit on the rack only once its rack page is showing or someone wears it, instead of painting every player's saved suits " +
                "as soon as they're shared (5.6 MB of graphics memory each, 7 MB if it glows). A suit you see for the first time shows the plain suit for a " +
                "moment while it's painted. In orbit, suits nobody has worn or seen for 45 seconds go back to waiting. Off: every shared suit is painted " +
                "straight away and kept, as before 0.6.1. Only your own game.");
            MaxPaintedSuits = c.Bind(M, "MaxPaintedSuits", 16, new ConfigDescription(
                "How many painted suits are kept in memory. Above this, painted suits that nothing is showing are let go, oldest first, and painted again " +
                "if they're needed. Suits being worn or shown on the rack are always kept, so there can be more than this.", new AcceptableValueRange<int>(4, 128)));
            CompressSuits = c.Bind(M, "CompressSuitTextures", false,
                "Compress each painted suit in graphics memory: about 0.7 MB instead of 5.6 MB. Colours can band slightly on smooth shading, and painting a " +
                "suit takes a little longer, so it's off until you've compared the two. The designer's preview and rainbow glows are never compressed. " +
                "Only your own game; applies to suits painted after the change.");
        }
    }
}
