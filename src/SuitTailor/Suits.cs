using System;
using System.Linq;
using GameNetcodeStuff;
using HarmonyLib;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>The "Tailored Suit" on the ship's rack. Everyone who puts it on wears their own design.</summary>
    internal static class Suits
    {
        public const string SuitName = "Tailored Suit";
        public static int SuitIndex = -1;       // its place in the unlockables list (the same on every machine)
        static UnlockableItem item;

        /// <summary>Adds the suit to the unlockables list once per game launch, like More Suits does.</summary>
        public static void Register(StartOfRound sor)
        {
            var list = sor.unlockablesList.unlockables;
            var original = list.FirstOrDefault(u => u.suitMaterial != null && u.alreadyUnlocked);
            if (original == null) { Plugin.Log.LogError("[ST] no default suit found; the Tailored Suit can't be added"); return; }
            Painter.SetTemplate(original.suitMaterial, gameSuit: true);
            if (SuitIndex >= 0 && SuitIndex < list.Count && list[SuitIndex].unlockableName == SuitName) return;
            item = JsonUtility.FromJson<UnlockableItem>(JsonUtility.ToJson(original));
            item.unlockableName = SuitName;
            item.suitMaterial = UnityEngine.Object.Instantiate(original.suitMaterial);
            item.alreadyUnlocked = true;
            item.hasBeenMoved = false;
            item.placedPosition = Vector3.zero;
            item.placedRotation = Vector3.zero;
            SuitIndex = list.Count;
            list.Add(item);
            Plugin.Log.LogInfo($"[ST] Tailored Suit registered as unlockable #{SuitIndex}");
        }

        public static Design DesignFor(PlayerControllerB p)
        {
            if (p == null) return null;
            if (p == GameNetworkManager.Instance?.localPlayerController) return Library.Worn;
            return Net.DesignOf(p.actualClientId) ?? Design.Default();
        }

        /// <summary>Paints a player in their design if they're wearing the Tailored Suit.</summary>
        public static void Apply(PlayerControllerB p)
        {
            if (p == null || SuitIndex < 0 || p.currentSuitID != SuitIndex) return;
            var d = DesignFor(p);
            Painter.Request(d, m =>
            {
                if (p == null || p.currentSuitID != SuitIndex) return;
                foreach (var r in new[] { p.thisPlayerModel, p.thisPlayerModelLOD1, p.thisPlayerModelLOD2, p.thisPlayerModelArms })
                    if (r != null) r.sharedMaterial = m;
                if (p.deadBody != null) PaintBody(p.deadBody, m);
            });
        }

        public static void ApplyAll()
        {
            var sor = StartOfRound.Instance;
            if (sor == null) return;
            foreach (var p in sor.allPlayerScripts) if (p != null && (p.isPlayerControlled || p.isPlayerDead)) Apply(p);
            RefreshRack();
        }

        /// <summary>The suit hanging on the rack shows your own design.</summary>
        public static void RefreshRack()
        {
            if (SuitIndex < 0) return;
            Painter.Request(Library.Worn, m =>
            {
                foreach (var s in UnityEngine.Object.FindObjectsOfType<UnlockableSuit>())
                    if (s.syncedSuitID.Value == SuitIndex && s.suitRenderer != null) s.suitRenderer.sharedMaterial = m;
            });
        }

        static void PaintBody(DeadBodyInfo body, Material m)
        {
            foreach (var r in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.sharedMaterial != null && (r.sharedMaterial == item?.suitMaterial || r.sharedMaterial.name.StartsWith("SuitTailor"))) r.sharedMaterial = m;
        }

        public static void PaintMasked(MaskedPlayerEnemy masked)
        {
            if (masked == null) return;
            var d = DesignFor(masked.mimickingPlayer) ?? Design.Default();
            Painter.Request(d, m =>
            {
                if (masked == null) return;
                foreach (var r in new[] { masked.rendererLOD0, masked.rendererLOD1, masked.rendererLOD2 })
                    if (r != null) r.sharedMaterial = m;
            });
        }
    }

    [HarmonyPatch(typeof(StartOfRound), "Start")]
    internal static class RegisterSuitPatch
    {
        [HarmonyPriority(Priority.Low)]   // after More Suits, so its suits keep their places
        static void Prefix(StartOfRound __instance)
        {
            try { Suits.Register(__instance); } catch (Exception e) { Plugin.Log.LogError($"[ST] {e}"); }
        }

        static void Postfix()
        {
            Net.Init();
            Suits.RefreshRack();
        }
    }

    [HarmonyPatch(typeof(UnlockableSuit), nameof(UnlockableSuit.SwitchSuitForPlayer))]
    internal static class SwitchSuitPatch
    {
        static void Postfix(PlayerControllerB player, int suitID)
        {
            if (suitID == Suits.SuitIndex) Suits.Apply(player);
        }
    }

    /// <summary>Suits are (re)hung on the rack after they spawn or someone buys one: repaint ours.</summary>
    [HarmonyPatch(typeof(StartOfRound), nameof(StartOfRound.PositionSuitsOnRack))]
    internal static class RackSuitPatch
    {
        static void Postfix() => Suits.RefreshRack();
    }

    [HarmonyPatch(typeof(PlayerControllerB), nameof(PlayerControllerB.SpawnDeadBody))]
    internal static class DeadBodyPatch
    {
        static void Postfix(PlayerControllerB __instance)
        {
            if (__instance.currentSuitID == Suits.SuitIndex) Suits.Apply(__instance);
        }
    }

    [HarmonyPatch(typeof(MaskedPlayerEnemy), nameof(MaskedPlayerEnemy.SetSuit))]
    internal static class MaskedSuitPatch
    {
        static void Postfix(MaskedPlayerEnemy __instance, int suitId)
        {
            if (suitId == Suits.SuitIndex) Suits.PaintMasked(__instance);
        }
    }
}
