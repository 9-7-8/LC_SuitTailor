using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

// Armor Tailor (our add-on, 2026-12-10) reuses the designer's parts, colour picker and pattern painting.
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("ArmorTailor")]

namespace SuitTailor
{
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency("me.swipez.melonloader.morecompany", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("x753.More_Suits", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("ainavt.lc.lethalconfig", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(DawnLibCompat.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "nine78.suittailor", Name = "Suit Tailor", Version = "0.6.1";
        internal static ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            Settings.Bind(Config);
            LethalConfigSupport.TryRegister(Config, "Design your own suits, and share them with your crew.", Logger, "Shared suits/SavedSuitsOnRack",
                "Texture sharing/ShareMyTextures", "Texture sharing/ReceiveTextures", "Texture sharing/MaxTextureSide", "Texture sharing/MaxTextureKB", "Texture sharing/DiskCache",
                "Memory/PaintRackSuitsWhenSeen", "Memory/MaxPaintedSuits", "Memory/CompressSuitTextures");
            Settings.SavedSuitsOnRack.SettingChanged += (_, __) => { SharedSuits.OfferMine(); SharedSuits.Arrange(); };
            Settings.ShareTextures.SettingChanged += (_, __) => Net.SendAgain();
            Settings.MaxTextureSide.SettingChanged += (_, __) => Net.SendAgain();
            Settings.MaxTextureKB.SettingChanged += (_, __) => Net.SendAgain();
            Settings.MaxPaintedSuits.SettingChanged += (_, __) => Painter.TrimSoon();
            TexShare.Arrived += Painter.TextureArrived;
            try
            {
                Library.Load();
                Textures.Refresh();
                Library.WornChanged += Suits.ApplyAll;
                Library.MineChanged += () => SharedSuits.OfferMine();
                // patch class by class, so one patch the game no longer matches can't stop the rest
                var harmony = new Harmony(Guid);
                foreach (var t in typeof(Plugin).Assembly.GetTypes())
                {
                    try
                    {
                        if (t.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0) continue;
                        harmony.CreateClassProcessor(t).Patch();
                    }
                    catch (Exception e) { Log.LogError($"[ST] patch {t.Name} failed: {e.GetBaseException().Message}"); }
                }
                MoreCompanyUi.Hook(harmony);   // the Suits tab, only if MoreCompany is installed
                var go = new GameObject("SuitTailor");
                DontDestroyOnLoad(go);
                go.hideFlags = HideFlags.HideAndDontSave;
                go.AddComponent<Pump>();
#if DEBUG // the self-test is only in Debug builds; release builds have no test code
                SelfTest.Start(go);   // only with --st-selftest
                UiTest.Start(go);     // only with --st-ui
#endif
                Log.LogInfo($"{Name} {Version} loaded");
            }
            catch (Exception e) { Log.LogError($"[ST] failed to start: {e}"); }
        }
    }
}
