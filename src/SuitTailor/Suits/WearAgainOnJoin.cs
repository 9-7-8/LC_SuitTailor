using System;
using System.Linq;
using BepInEx.Bootstrap;
using GameNetcodeStuff;
using HarmonyLib;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>Suit Saver (Hexnet) puts your last suit back on when you join, but it looks for the suit once, by name,
    /// right after you connect. A shared suit isn't on the rack yet then: the host hangs it only after the joining player
    /// has sent their designs. So anyone whose last suit was a shared one came back in the default suit.
    /// With Suit Saver installed, this remembers the shared suit's design and puts it on once it hangs on
    /// the rack. Choosing any suit by hand ends the wait. Without Suit Saver it does nothing: the game itself doesn't
    /// keep suits between lobbies.</summary>
    internal static class WearAgainOnJoin
    {
        const string SuitSaverGuid = "Hexnet.lethalcompany.suitsaver";
        const float WaitSeconds = 120f;     // after the local player is in the ship
        const float SettleSeconds = 10f;    // the host's "everyone's suits" message can still arrive and undo it
        const int MaxTries = 5;
        const float TryEvery = 0.5f;

        static bool Wanted => Chainloader.PluginInfos.ContainsKey(SuitSaverGuid);

        static string pending;      // the design's share code, or null: nothing to put on
        static float giveUp, settled, nextTry;
        static int tries;

        /// <summary>A new lobby (called when the shared slots are emptied).</summary>
        public static void Begin()
        {
            pending = Wanted ? Library.LastShared : null;
            giveUp = settled = nextTry = 0f;
            tries = 0;
        }

        /// <summary>The player chose a suit on the rack: remember it if it's a shared one, and stop waiting.</summary>
        public static void Chosen(int suitId)
        {
            pending = null;
            if (Wanted) Library.RememberShared(SharedSuits.CodeOf(suitId));
        }

        public static void Tick()
        {
            if (pending == null || Time.realtimeSinceStartup < nextTry) return;
            float now = Time.realtimeSinceStartup;
            nextTry = now + TryEvery;
            var p = GameNetworkManager.Instance?.localPlayerController;
            if (p == null || !p.isPlayerControlled || StartOfRound.Instance == null) return;
            if (giveUp == 0f) giveUp = now + WaitSeconds;
            if (now > giveUp) { Plugin.Log.LogInfo("[ST] your last shared suit isn't on this ship's rack"); pending = null; return; }

            if (SharedSuits.CodeOf(p.currentSuitID) == pending)
            {
                if (settled == 0f) settled = now + SettleSeconds;
                else if (now > settled) pending = null;
                return;
            }
            settled = 0f;
            int id = SharedSuits.SlotOf(pending, p.actualClientId);
            if (id < 0) return;
            var rack = UnityEngine.Object.FindObjectsOfType<UnlockableSuit>().FirstOrDefault(s => s.IsSpawned && s.suitID == id && s.syncedSuitID.Value == id);
            if (rack == null) return;
            if (++tries > MaxTries) { Plugin.Log.LogWarning("[ST] something keeps taking your last shared suit off again; leaving it"); pending = null; return; }
            UnlockableSuit.SwitchSuitForPlayer(p, id, false);
            rack.SwitchSuitServerRpc((int)p.playerClientId);
            Plugin.Log.LogInfo($"[ST] put your last shared suit back on (#{id} '{SharedSuits.DesignOf(id)?.Name}')");
        }
    }

    /// <summary>SwitchSuitToThis is the rack's click, so it only runs for the player who chose the suit.</summary>
    [HarmonyPatch(typeof(UnlockableSuit), nameof(UnlockableSuit.SwitchSuitToThis))]
    internal static class SuitChosenPatch
    {
        static void Postfix(UnlockableSuit __instance, PlayerControllerB playerWhoTriggered)
        {
            try
            {
                var local = GameNetworkManager.Instance?.localPlayerController;
                if (local == null || (playerWhoTriggered != null && playerWhoTriggered != local)) return;
                WearAgainOnJoin.Chosen(__instance.suitID);
            }
            catch (Exception e) { Plugin.Log.LogError($"[ST] {e}"); }
        }
    }
}
