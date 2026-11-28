using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace SuitTailor
{
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency("me.swipez.melonloader.morecompany")]
    [BepInDependency("x753.More_Suits", BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "nine78.suittailor", Name = "Suit Tailor", Version = "0.2.0";
        internal static ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            try
            {
                Painter.LoadRegions();
                Library.Load();
                Textures.Refresh();
                Library.WornChanged += Suits.ApplyAll;
                // patch class by class, so one patch the game no longer matches can't stop the rest
                var harmony = new Harmony(Guid);
                foreach (var t in typeof(Plugin).Assembly.GetTypes())
                {
                    if (t.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0) continue;
                    try { harmony.CreateClassProcessor(t).Patch(); }
                    catch (Exception e) { Log.LogError($"[ST] patch {t.Name} failed: {e.GetBaseException().Message}"); }
                }
                var go = new GameObject("SuitTailor");
                DontDestroyOnLoad(go);
                go.hideFlags = HideFlags.HideAndDontSave;
                go.AddComponent<Pump>();
                Log.LogInfo($"{Name} {Version} loaded");
            }
            catch (Exception e) { Log.LogError($"[ST] failed to start: {e}"); }
        }
    }

    /// <summary>Runs every frame: finishes paint jobs.</summary>
    internal class Pump : MonoBehaviour
    {
        void Update() => Painter.Pump();
    }
}
