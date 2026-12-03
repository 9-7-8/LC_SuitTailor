using BepInEx.Configuration;

namespace SuitTailor
{
    /// <summary>Suit Tailor's settings (BepInEx/config/nine78.suittailor.cfg). Both apply straight away.</summary>
    internal static class Settings
    {
        public static ConfigEntry<bool> SavedSuitsOnRack;

        public static void Bind(ConfigFile c)
        {
            SavedSuitsOnRack = c.Bind("Shared suits", "SavedSuitsOnRack", true,
                "Needs More Suits (x753). Every player's saved suits (from My suits, not presets) hang on the ship's rack after all " +
                "the other suits, so anyone in the lobby can put them on. A suit you save shows up straight away. " +
                "If false, your suits aren't shared, and if the host has it false, nobody's are. Without More Suits it does nothing.");
        }
    }
}
