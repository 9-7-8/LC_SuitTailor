using HarmonyLib;
using MoreCompany.Cosmetics;

namespace SuitTailor
{
    [HarmonyPatch(typeof(CosmeticRegistry), nameof(CosmeticRegistry.SpawnCosmeticGUI))]
    internal static class CosmeticGuiPatch
    {
        static void Postfix() => TailorTab.Attach();
    }
}
