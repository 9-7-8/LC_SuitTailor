using System.Collections.Generic;
using System.Linq;
using GameNetcodeStuff;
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
            Painter.SetTemplate(original.suitMaterial, Painter.TemplateFrom.Rack);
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

        /// <summary>Puts a suit material on a player's body: the three detail levels and the first-person arms.</summary>
        internal static void SetPlayerMaterial(PlayerControllerB p, Material m)
        {
            if (p.thisPlayerModel != null) p.thisPlayerModel.sharedMaterial = m;
            if (p.thisPlayerModelLOD1 != null) p.thisPlayerModelLOD1.sharedMaterial = m;
            if (p.thisPlayerModelLOD2 != null) p.thisPlayerModelLOD2.sharedMaterial = m;
            if (p.thisPlayerModelArms != null) p.thisPlayerModelArms.sharedMaterial = m;
        }

        /// <summary>Puts a suit material on a Masked's three detail levels.</summary>
        static void SetMaskedMaterial(MaskedPlayerEnemy masked, Material m)
        {
            if (masked.rendererLOD0 != null) masked.rendererLOD0.sharedMaterial = m;
            if (masked.rendererLOD1 != null) masked.rendererLOD1.sharedMaterial = m;
            if (masked.rendererLOD2 != null) masked.rendererLOD2.sharedMaterial = m;
        }

        public static Design DesignFor(PlayerControllerB p)
        {
            if (p == null) return null;
            if (p == GameNetworkManager.Instance?.localPlayerController) return Library.Worn;
            // an empty player slot keeps the client id of whoever had it last (or 0, the host's): never paint it as them
            if (!p.isPlayerControlled && !p.isPlayerDead) return null;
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
                SetPlayerMaterial(p, m);
                if (p.deadBody != null) PaintBody(p.deadBody, m);
                RepaintMasksOf(p);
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
                if (r.sharedMaterial != null && (r.sharedMaterial == item?.suitMaterial || r.sharedMaterial.name.StartsWith(Api.MaterialPrefix))) r.sharedMaterial = m;
        }

        // Masked in the Tailored Suit: which suit each was last given, and which player's paint that was meant for. A
        // paint job finishing late only counts if it is still the latest one for that Masked.
        class MaskedLook { public int Suit; public PlayerControllerB For; public int Job; }
        static readonly Dictionary<MaskedPlayerEnemy, MaskedLook> masks = new Dictionary<MaskedPlayerEnemy, MaskedLook>();
        static int jobs;

        /// <summary>The game's SetSuit was called on a Masked (MaskedSuitPatch).</summary>
        public static void MaskedSuitSet(MaskedPlayerEnemy masked, int suitId)
        {
            if (masked == null) return;
            foreach (var k in masks.Keys.Where(k => k == null).ToList()) masks.Remove(k);
            if (!masks.TryGetValue(masked, out var look)) masks[masked] = look = new MaskedLook();
            look.Suit = suitId;
            look.For = null;
            look.Job = ++jobs;   // anything still being painted for an earlier suit is dropped
            SharedSuits.Need(suitId);   // a shared suit nobody has looked at yet is painted now; its paint reaches this Masked through RepaintMasksInSuit
            PaintMasked(masked);
        }

        /// <summary>Whether a living Masked wears this suit.</summary>
        public static bool MaskedWears(int suitId)
        {
            foreach (var kv in masks) if (kv.Key != null && kv.Value.Suit == suitId) return true;
            return false;
        }

        /// <summary>Paints a Masked in the Tailored Suit the way the player it copies looks right now. The game's own
        /// order matters here: when a Masked takes a player, the game calls SetSuit before it sets mimickingPlayer, so
        /// this runs again once the player is known (SetEnemyOutside, MaskedOutsidePatch) and whenever that player's
        /// design arrives or changes (Net). Without a player there's nothing to copy: it keeps the plain suit the game
        /// gave it.</summary>
        public static void PaintMasked(MaskedPlayerEnemy masked)
        {
            if (masked == null || SuitIndex < 0 || !masks.TryGetValue(masked, out var look) || look.Suit != SuitIndex) return;
            var p = masked.mimickingPlayer;
            if (p == null || p == look.For) return;
            look.For = p;
            int job = look.Job = ++jobs;
            void Wear(Material m)
            {
                if (masked == null || m == null || look.Job != job || masked.mimickingPlayer != p) return;
                SetMaskedMaterial(masked, m);
            }
            // the player in the same suit already wears their painted suit: that's exactly what to copy
            var own = p.thisPlayerModel != null ? p.thisPlayerModel.sharedMaterial : null;
            if (p.currentSuitID == SuitIndex && Painter.IsPainted(own)) { Wear(own); return; }
            var d = DesignFor(p);
            if (d != null) Painter.Request(d, Wear);
        }

        /// <summary>A shared suit slot's paint arrived or changed: Masked wearing that slot (copying whoever wears it) follow.
        /// The game gave them the slot's material at SetSuit time, which may still have been the plain one.</summary>
        public static void RepaintMasksInSuit(int suitId, Material m)
        {
            if (m == null) return;
            foreach (var kv in masks.Where(k => k.Key != null && k.Value.Suit == suitId).ToList())
            {
                kv.Value.Job = ++jobs;
                SetMaskedMaterial(kv.Key, m);
            }
        }

        /// <summary>A player's design arrived or changed: Masked copying them follow.</summary>
        public static void RepaintMasksOf(PlayerControllerB p)
        {
            foreach (var kv in masks.Where(k => k.Key != null && k.Key.mimickingPlayer == p).ToList())
            {
                kv.Value.For = null;
                PaintMasked(kv.Key);
            }
        }
    }
}
