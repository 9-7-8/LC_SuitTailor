using System;
using System.Runtime.CompilerServices;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>MoreCompany is optional. With it, the designer is a Suits tab in its cosmetics screen; without it, Suit
    /// Tailor has its own button and screen (<see cref="OwnMenu"/>). Only the NoInlining methods here mention
    /// MoreCompany's types, and they only run when it's installed, so the mod loads the same without it.</summary>
    internal static class MoreCompanyUi
    {
        const string Guid = "me.swipez.melonloader.morecompany";
        public static bool Present => Chainloader.PluginInfos.ContainsKey(Guid);

        /// <summary>Adds the Suits tab each time MoreCompany builds its cosmetics screen (main menu and quick menu).</summary>
        public static void Hook(Harmony harmony)
        {
            if (!Present) { Plugin.Log.LogInfo("[ST] MoreCompany isn't installed: Suit Tailor uses its own menu button"); return; }
            try
            {
                var target = AccessTools.Method("MoreCompany.Cosmetics.CosmeticRegistry:SpawnCosmeticGUI");
                if (target == null) { Plugin.Log.LogError("[ST] MoreCompany's SpawnCosmeticGUI wasn't found; no Suits tab"); return; }
                harmony.Patch(target, postfix: new HarmonyMethod(typeof(MoreCompanyUi), nameof(AfterSpawnGui)));
            }
            catch (Exception e) { Plugin.Log.LogError($"[ST] couldn't hook MoreCompany's cosmetics screen: {e.GetBaseException().Message}"); }
        }

        static void AfterSpawnGui()
        {
            try { if (FindScreen(out var screen, out var model)) TailorTab.Attach(screen, model); }
            catch (Exception e) { Plugin.Log.LogError($"[ST] couldn't add the Suits tab: {e}"); }
        }

        /// <summary>MoreCompany's cosmetics screen and its model on the right.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool FindScreen(out Transform screen, out Transform model)
        {
            screen = MoreCompany.Cosmetics.CosmeticRegistry.cosmeticGUIGlobalScale?.Find("CosmeticsScreen");
            model = null;
            if (screen == null) { Plugin.Log.LogWarning("[ST] MoreCompany's cosmetics screen not found; no Suits tab"); return false; }
            var guy = MoreCompany.Cosmetics.CosmeticRegistry.displayGuy;
            model = guy != null ? guy.transform.parent : screen.Find("ObjectHolder/ScavengerModel");
            return true;
        }
    }
}
