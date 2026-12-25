using System;
using GameNetcodeStuff;
using HarmonyLib;

namespace SuitTailor
{
    // The game patches that put the Tailored Suit on the rack and paint whoever wears it. One class per patched
    // method: Plugin patches class by class, so one the game no longer matches can't stop the rest.

    /// <summary>The ship is starting: the Tailored Suit and the shared suit slots have to be in the unlockables list
    /// before the game spawns the rack's suits from it, and the lobby's messages are hooked up once it has.</summary>
    [HarmonyPatch(typeof(StartOfRound), "Start")]
    internal static class RegisterSuitPatch
    {
        [HarmonyPriority(Priority.Low)]   // after More Suits, so its suits keep their places
        // Before DawnLib's FreezeShipUnlockables (also a StartOfRound.Start prefix), which gives every suit already in
        // the list its save info. Added after it, the Tailored Suit logged "doesn't have a DawnUnlockableInfo" on save.
        [HarmonyBefore(DawnLibCompat.Guid)]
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

    /// <summary>Every suit change on every machine goes through here: the game has just put the suit's plain material
    /// on the player, so this is where the Tailored Suit gets that player's own paint.</summary>
    [HarmonyPatch(typeof(UnlockableSuit), nameof(UnlockableSuit.SwitchSuitForPlayer))]
    internal static class SwitchSuitPatch
    {
        static void Postfix(PlayerControllerB player, int suitID)
        {
            if (suitID == Suits.SuitIndex) Suits.Apply(player);
            else SharedSuits.Need(suitID);   // a shared suit nobody here has looked at yet is painted now
        }
    }

    /// <summary>The game ignores a click on the suit you already wear (SwitchSuitToThis checks currentSuitID). If
    /// anything has reset a player in the Tailored Suit to the plain look while they still "wear" it, clicking it
    /// would do nothing until another suit was put on first. So clicking one of our suits always puts it on
    /// again: painted here, and sent to everyone so they repaint too.</summary>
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

    /// <summary>A new body gets the suit's plain material from the game: paint it in the dead player's design.</summary>
    [HarmonyPatch(typeof(PlayerControllerB), nameof(PlayerControllerB.SpawnDeadBody))]
    internal static class DeadBodyPatch
    {
        static void Postfix(PlayerControllerB __instance)
        {
            if (__instance.currentSuitID == Suits.SuitIndex) Suits.Apply(__instance);
        }
    }

    /// <summary>The game dresses a Masked in a suit by number, with that suit's plain material: remember which suit, and
    /// give it the paint of the player it copies.</summary>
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
