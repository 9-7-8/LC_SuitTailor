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
        public const string Guid = "nine78.suittailor", Name = "Suit Tailor", Version = "0.1.0";
        internal static ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            try
            {
                Painter.LoadRegions();
                Library.Load();
                Library.WornChanged += Suits.ApplyAll;
                new Harmony(Guid).PatchAll();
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
