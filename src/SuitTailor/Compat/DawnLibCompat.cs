using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BepInEx.Bootstrap;
using Dawn;

namespace SuitTailor
{
    /// <summary>DawnLib is optional. When it takes stock of the ship's unlockables (its own StartOfRound.Start prefix,
    /// which runs after ours), any it doesn't know and that aren't unlocked and have no shop entry get the warning
    /// "Unlockable Shared suit N has no shop selection node and is not already unlocked" (64 of them, one per shared-suit
    /// slot). So the slots are registered with DawnLib first, under Suit Tailor's own keys (her call, 2026-12-04). Only the
    /// NoInlining method mentions DawnLib's types, and it only runs when DawnLib is installed.</summary>
    internal static class DawnLibCompat
    {
        public const string Guid = "com.github.teamxiaolan.dawnlib";
        public static bool Present => Chainloader.PluginInfos.ContainsKey(Guid);

        public static void RegisterSlots(List<UnlockableItem> slots)
        {
            if (!Present) return;
            try
            {
                int n = Register(slots);
                if (n > 0) Plugin.Log.LogInfo($"[ST] {n} shared suit slots registered with DawnLib");
            }
            catch (Exception e) { Plugin.Log.LogWarning($"[ST] couldn't register the shared suit slots with DawnLib (it will warn about them; they still work): {e.GetBaseException().Message}"); }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static int Register(List<UnlockableItem> slots)
        {
            if (LethalContent.Unlockables.IsFrozen) return 0;
            int n = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                var it = slots[i];
                if (UnlockableItemExtensions.GetDawnInfo(it) != null) continue;
                DawnLib.DefineUnlockable(NamespacedKey<DawnUnlockableItemInfo>.From("suit_tailor", $"shared_suit_{i + 1}"), it, new Action<UnlockableInfoBuilder>(Free));
                // DawnLib gives an unlockable that isn't unlocked a shop entry. The game would then put the slot in the
                // ship-decor rotation; the slots are never for sale, so it's taken off again (DawnLib keeps its copy
                // of it, which nothing in its store uses for these: its "ship upgrades" list only shows alwaysInStock).
                it.shopSelectionNode = null;
                n++;
            }
            return n;
        }

        /// <summary>A named method made into a delegate with `new`, never a lambda or a bare method group: those are cached
        /// in a static field of a hidden class, typed with DawnLib's builder. Without DawnLib that field's type can't load,
        /// and Unity's input system, which looks at every type in every mod, then failed to start (2026-12-05 run).</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Free(UnlockableInfoBuilder b) => b.SetCost(0);
    }
}
