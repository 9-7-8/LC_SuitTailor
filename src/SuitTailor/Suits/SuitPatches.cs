using System;
using GameNetcodeStuff;
using HarmonyLib;

namespace SuitTailor
{
    // The game patches that put the Tailored Suit on the rack and paint whoever wears it. One class per patched
    // method: Plugin patches class by class, so one the game no longer matches can't stop the rest.

    [HarmonyPatch(typeof(StartOfRound), "Start")]
    internal static class RegisterSuitPatch
    {
        [HarmonyPriority(Priority.Low)]   // after More Suits, so its suits keep their places
        // Before DawnLib's FreezeShipUnlockables (also a StartOfRound.Start prefix), which gives every suit already in
        // the list its save info. Added after it, the Tailored Suit logged "doesn't have a DawnUnlockableInfo" on save.
        [HarmonyBefore("com.github.teamxiaolan.dawnlib")]
        static void Prefix(StartOfRound __instance)
        {
            try { Suits.Register(__instance); } catch (Exception e) { Plugin.Log.LogError($"[ST] {e}"); }
            try { SharedSuits.Register(__instance); } catch (Exception e) { Plugin.Log.LogError($"[ST] {e}"); }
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
            else SharedSuits.Need(suitID);   // a shared suit nobody here has looked at yet is painted now
        }
    }

    /// <summary>The game ignores a click on the suit you already wear (SwitchSuitToThis checks currentSuitID). In 0.3.2 a
    /// player joining reset everyone in the Tailored Suit to the plain look while they still "wore" it, so clicking it
    /// did nothing until another suit was put on first (her friends session, 2026-12-05). Clicking one of our suits now
    /// always puts it on again: painted here, and sent to everyone so they repaint too.</summary>
    [HarmonyPatch(typeof(UnlockableSuit), nameof(UnlockableSuit.SwitchSuitToThis))]
    internal static class WearAgainPatch
    {
        static void Prefix(UnlockableSuit __instance, PlayerControllerB playerWhoTriggered)
        {
            try
            {
                var p = playerWhoTriggered != null ? playerWhoTriggered : GameNetworkManager.Instance?.localPlayerController;
                int id = __instance.suitID;
                if (p == null || id < 0 || p.currentSuitID != id || (id != Suits.SuitIndex && !SharedSuits.IsSlot(id))) return;
                UnlockableSuit.SwitchSuitForPlayer(p, id, false);   // SwitchSuitPatch paints the Tailored Suit; a slot's material is already painted
                __instance.SwitchSuitServerRpc((int)p.playerClientId);
            }
            catch (Exception e) { Plugin.Log.LogError($"[ST] {e}"); }
        }
    }

    /// <summary>Suits are (re)hung on the rack after they spawn or someone buys one: repaint ours.</summary>
    [HarmonyPatch(typeof(StartOfRound), nameof(StartOfRound.PositionSuitsOnRack))]
    internal static class RackSuitPatch
    {
        static void Postfix() => Suits.RefreshRack();
    }

    /// <summary>When someone joins, the host re-sends everyone's suit, and at the end the game sets each player's model
    /// straight to that suit's plain material (not through SwitchSuitForPlayer), so everyone in the Tailored Suit
    /// looked like the default suit again on every screen. Paint them again afterwards.</summary>
    [HarmonyPatch(typeof(StartOfRound), nameof(StartOfRound.SyncShipUnlockablesClientRpc))]
    internal static class SyncSuitsPatch
    {
        static void Postfix()
        {
            try { Suits.ApplyAll(); } catch (Exception e) { Plugin.Log.LogError($"[ST] {e}"); }
        }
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
            try { Suits.MaskedSuitSet(__instance, suitId); } catch (Exception e) { Plugin.Log.LogError($"[ST] {e}"); }
        }
    }

    /// <summary>When a Masked takes a player, the game calls SetSuit first and sets mimickingPlayer after, then calls
    /// SetEnemyOutside (Mirage does the same): paint it again now that the player is known.</summary>
    [HarmonyPatch(typeof(MaskedPlayerEnemy), nameof(MaskedPlayerEnemy.SetEnemyOutside))]
    internal static class MaskedOutsidePatch
    {
        static void Postfix(MaskedPlayerEnemy __instance)
        {
            try { Suits.PaintMasked(__instance); } catch (Exception e) { Plugin.Log.LogError($"[ST] {e}"); }
        }
    }
}
