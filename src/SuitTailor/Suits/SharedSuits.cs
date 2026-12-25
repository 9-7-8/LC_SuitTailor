using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Bootstrap;
using Unity.Netcode;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>With More Suits installed, everyone's saved suits hang on the ship's rack, so anyone can wear them.
    ///
    /// Every machine adds the same <see cref="SlotCount"/> empty suit slots to the end of the unlockables list (after the
    /// Tailored Suit, which comes after More Suits' suits), so suit numbers match everywhere. None is unlocked, so the game
    /// never spawns or saves them. Each player sends the host their saved designs; the host gives each one a slot, hangs a
    /// rack suit for it and tells everyone which design is in which slot. Each machine then paints the design into that
    /// slot's own suit material, so the rack suit, whoever wears it, their body and a Masked copying them all show it
    /// through the game's own code. More Suits (and TooManySuits) sort the rack by suit number, so these come last.
    ///
    /// A slot stays filled while anyone is wearing it, even after its owner leaves or deletes the design.
    ///
    /// Painting waits until a slot is needed (setting PaintRackSuitsWhenSeen): its rack suit is being drawn (with
    /// TooManySuits, its page is the one showing), or a player or a Masked wears it. Until then the slot keeps the
    /// plain suit material, which nobody can see. In orbit, a slot nobody has needed for a while gives its paint back
    /// (never on a moon: a body left there can still be wearing it).</summary>
    internal static class SharedSuits
    {
        public const int SlotCount = 64;
        const string MoreSuitsGuid = "x753.More_Suits";
        const string MSaved = "SuitTailor.Saved", MSlots = "SuitTailor.Slots";
        const int MaxCode = Net.MaxCode;

        public static bool Available => Chainloader.PluginInfos.ContainsKey(MoreSuitsGuid);
        public static int FirstSlot { get; private set; } = -1;

        static readonly List<UnlockableItem> items = new List<UnlockableItem>();
        static Material blank;

        const float WatchEvery = 0.25f;     // how often the slots are checked for being needed
        const float RackEvery = 1f;         // how often the rack's suits are looked up again
        const float UnpaintAfter = 45f;     // in orbit: seconds a slot goes unneeded before its paint is given back
        const float OrphanCheckEvery = 3f;  // host: how often slots kept only because someone wore them are looked at again
        // where the game itself hangs a rack suit (StartOfRound.SpawnUnlockable); More Suits then lines the rack up
        static readonly Vector3 RackOffset = new Vector3(-2.45f, 2.75f, -8.41f), RackTurn = new Vector3(0f, 90f, 0f);

        /// <summary>Asked: its paint was asked for (Mat arrives a moment later). Needed: when it was last seen or worn.</summary>
        class Slot { public ulong Owner; public string Code; public Design Design; public bool Asked; public Material Mat; public float Needed; }
        static readonly Dictionary<int, Slot> slots = new Dictionary<int, Slot>();               // every machine
        static readonly Dictionary<ulong, List<string>> offered = new Dictionary<ulong, List<string>>();   // host
        static readonly Dictionary<int, NetworkObject> spawned = new Dictionary<int, NetworkObject>();     // host
        static string lastSent;
#if DEBUG
        public static List<string> ExtraForTest;   // the self-test "saves" a suit without touching designs.json
#endif
        static float nextCheck, nextWatch, rackAt;
        static UnlockableSuit[] rack = Array.Empty<UnlockableSuit>();
        static bool warnedFull;

        static NetworkManager NM => NetworkManager.Singleton;
        static bool IsHost => NM != null && NM.IsServer;

        public static bool IsSlot(int suitId) => FirstSlot >= 0 && suitId >= FirstSlot && suitId < FirstSlot + SlotCount;
        public static Design DesignOf(int suitId) => slots.TryGetValue(suitId, out var s) ? s.Design : null;
        public static int Filled => slots.Count;

        /// <summary>The share code of the design in a slot, or null.</summary>
        public static string CodeOf(int suitId) => slots.TryGetValue(suitId, out var s) ? s.Code : null;

        /// <summary>The slot a design hangs in (this player's own copy first), or -1.</summary>
        public static int SlotOf(string code, ulong preferOwner)
        {
            int found = -1;
            foreach (var kv in slots)
            {
                if (kv.Value.Code != code) continue;
                if (kv.Value.Owner == preferOwner) return kv.Key;
                if (found < 0 || kv.Key < found) found = kv.Key;
            }
            return found;
        }

        /// <summary>The painted materials the slots hold now: the painter must keep these even if no renderer shows them.</summary>
        public static IEnumerable<Material> Materials => slots.Values.Where(s => s.Mat != null).Select(s => s.Mat);

        static string Placeholder(int i) => $"Shared suit {i + 1}";

        /// <summary>Adds the empty slots once per game launch (the list outlives each lobby).</summary>
        public static void Register(StartOfRound sor)
        {
            if (!Available) return;
            var list = sor.unlockablesList.unlockables;
            if (items.Count == SlotCount && FirstSlot >= 0 && FirstSlot + SlotCount <= list.Count && list[FirstSlot] == items[0]) return;
            var original = list.FirstOrDefault(u => u.suitMaterial != null && u.alreadyUnlocked);
            if (original == null) { Plugin.Log.LogError("[ST] no default suit found; no shared suit slots"); return; }
            blank = original.suitMaterial;
            items.Clear();
            FirstSlot = list.Count;
            for (int i = 0; i < SlotCount; i++)
            {
                var it = JsonUtility.FromJson<UnlockableItem>(JsonUtility.ToJson(original));
                it.unlockableName = Placeholder(i);
                it.suitMaterial = blank;
                it.alreadyUnlocked = false;            // never spawned or saved by the game
                it.hasBeenUnlockedByPlayer = false;
                it.hasBeenMoved = false;
                it.inStorage = false;
                it.placedPosition = Vector3.zero;
                it.placedRotation = Vector3.zero;
                items.Add(it);
                list.Add(it);
            }
            Plugin.Log.LogInfo($"[ST] {SlotCount} shared suit slots registered as unlockables #{FirstSlot}-#{FirstSlot + SlotCount - 1}");
            DawnLibCompat.RegisterSlots(items);
        }

        /// <summary>A new lobby: empty slots, and the messages hooked up again (called from Net.Init).</summary>
        public static void Init()
        {
            foreach (var id in slots.Keys.ToList()) Fill(id, null);
            offered.Clear(); spawned.Clear(); lastSent = null; warnedFull = false;
            WearAgainOnJoin.Begin();
            var cm = NM?.CustomMessagingManager;
            if (cm == null || FirstSlot < 0) return;
            cm.UnregisterNamedMessageHandler(MSaved);
            cm.UnregisterNamedMessageHandler(MSlots);
            cm.RegisterNamedMessageHandler(MSaved, (sender, r) =>
            {
                if (!IsHost) return;
                r.ReadValueSafe(out string s);
                foreach (var code in (s ?? "").Split('\n')) TexShare.Hint(code, sender);
                Offer(sender, s);
            });
            cm.RegisterNamedMessageHandler(MSlots, (sender, r) =>
            {
                if (IsHost) return;
                r.ReadValueSafe(out string s);
                ReadTable(s);
            });
            OfferMine(force: true);
        }

        // ---------------- every player: offering their saved suits ----------------

        /// <summary>Sends the host this player's saved designs (none if sharing is off). Only when they changed.</summary>
        public static void OfferMine(bool force = false)
        {
            if (FirstSlot < 0 || NM == null || !NM.IsListening) return;
            var codes = Settings.SavedSuitsOnRack.Value ? Library.Mine.Select(d => d.NetCode()).Where(c => c.Length <= MaxCode).Distinct().ToList() : new List<string>();
#if DEBUG
            if (ExtraForTest != null) codes.AddRange(ExtraForTest);
#endif
            var s = string.Join("\n", codes);
            if (!force && s == lastSent) return;
            lastSent = s;
            if (IsHost) Offer(NM.LocalClientId, s);
            else Net.Send(MSaved, NetworkManager.ServerClientId, s);
        }

        // ---------------- host: deciding what hangs where ----------------

        static void Offer(ulong owner, string s)
        {
            var codes = (s ?? "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries).Where(c => c.Length <= MaxCode).Distinct().Take(SlotCount).ToList();
            offered[owner] = codes;
            Plugin.Log.LogInfo($"[ST] client {owner} shares {codes.Count} saved suits");
            Arrange();
        }

        public static void Left(ulong client)
        {
            if (!IsHost || !offered.Remove(client)) return;
            Arrange();
        }

        static bool Worn(int id)
        {
            var sor = StartOfRound.Instance;
            return sor != null && sor.allPlayerScripts.Any(p => p != null && (p.isPlayerControlled || p.isPlayerDead) && p.currentSuitID == id);
        }

        /// <summary>Host: puts every shared design in a slot and takes down the ones nobody shares (or wears) any more.</summary>
        public static void Arrange()
        {
            if (!IsHost || FirstSlot < 0 || StartOfRound.Instance == null) return;
            bool on = Settings.SavedSuitsOnRack.Value;
            var connected = new HashSet<ulong>(NM.ConnectedClientsIds);
            var want = new List<(ulong owner, string code)>();
            if (on)
                foreach (var kv in offered.Where(k => connected.Contains(k.Key)).OrderBy(k => k.Key))
                    foreach (var c in kv.Value) want.Add((kv.Key, c));
            var wanted = new HashSet<(ulong, string)>(want);
            bool changed = false;
            foreach (var id in slots.Keys.ToList())
            {
                var s = slots[id];
                if (wanted.Contains((s.Owner, s.Code)) || Worn(id)) continue;
                TakeDown(id);
                Fill(id, null);
                changed = true;
            }
            var have = new HashSet<(ulong, string)>(slots.Values.Select(s => (s.Owner, s.Code)));
            foreach (var w in want)
            {
                if (have.Contains(w)) continue;
                if (slots.Count >= SlotCount)
                {
                    if (!warnedFull) Plugin.Log.LogWarning($"[ST] the rack's {SlotCount} shared suit slots are full; more saved suits aren't shown");
                    warnedFull = true;
                    break;
                }
                if (!Design.TryParse(w.code, out var d)) continue;
                int free = Enumerable.Range(FirstSlot, SlotCount).First(i => !slots.ContainsKey(i));
                Fill(free, new Slot { Owner = w.owner, Code = w.code, Design = d });
                HangUp(free);
                have.Add(w);
                changed = true;
            }
            if (!changed) return;
            Broadcast();
            StartOfRound.Instance.SyncSuitsServerRpc();   // everyone lines the rack up again (More Suits sorts it by number)
        }

        static void HangUp(int id)
        {
            var sor = StartOfRound.Instance;
            var go = UnityEngine.Object.Instantiate(sor.suitPrefab, sor.rightmostSuitPosition.position, sor.rightmostSuitPosition.rotation, null);
            go.GetComponent<UnlockableSuit>().syncedSuitID.Value = id;
            var no = go.GetComponent<NetworkObject>();
            no.Spawn();
            spawned[id] = no;
            var ap = go.GetComponent<AutoParentToShip>();
            if (ap != null) { ap.overrideOffset = true; ap.positionOffset = RackOffset; ap.rotationOffset = RackTurn; }
        }

        static void TakeDown(int id)
        {
            if (spawned.TryGetValue(id, out var no) && no != null && no.IsSpawned) no.Despawn(true);
            spawned.Remove(id);
        }

        static string Table() => string.Join("\n", slots.OrderBy(k => k.Key).Select(k => $"{k.Key}={k.Value.Owner}|{k.Value.Code}"));

        static void Broadcast()
        {
            var t = Table();
            foreach (var c in NM.ConnectedClientsIds) if (c != NM.LocalClientId) Net.Send(MSlots, c, t);
        }

        /// <summary>Host: someone joined: the whole table.</summary>
        public static void Joined(ulong client)
        {
            if (!IsHost || FirstSlot < 0 || client == NM.LocalClientId) return;
            Net.Send(MSlots, client, Table());
        }

        /// <summary>Every frame. Everyone: paints the slots that are needed (a few times a second). Host, every few
        /// seconds: frees slots that were only kept because someone was wearing them.</summary>
        public static void Tick()
        {
            if (FirstSlot < 0) return;
            Watch();
            if (!IsHost || Time.realtimeSinceStartup < nextCheck) return;
            nextCheck = Time.realtimeSinceStartup + OrphanCheckEvery;
            var connected = new HashSet<ulong>(NM.ConnectedClientsIds);
            bool orphan = slots.Values.Any(s => !connected.Contains(s.Owner) || !offered.TryGetValue(s.Owner, out var l) || !l.Contains(s.Code) || !Settings.SavedSuitsOnRack.Value);
            if (orphan) Arrange();
        }

        // ---------------- every machine: what's in each slot ----------------

        static void ReadTable(string s)
        {
            var seen = new HashSet<int>();
            foreach (var line in (s ?? "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int eq = line.IndexOf('='), bar = line.IndexOf('|');
                if (eq < 0 || bar < eq || !int.TryParse(line.Substring(0, eq), out var id) || !IsSlot(id)) continue;
                if (!ulong.TryParse(line.Substring(eq + 1, bar - eq - 1), out var owner)) continue;
                var code = line.Substring(bar + 1);
                seen.Add(id);
                if (slots.TryGetValue(id, out var old) && old.Code == code && old.Owner == owner) continue;
                if (code.Length > MaxCode || !Design.TryParse(code, out var d)) continue;
                Fill(id, new Slot { Owner = owner, Code = code, Design = d });
            }
            foreach (var id in slots.Keys.Where(k => !seen.Contains(k)).ToList()) Fill(id, null);
        }

        /// <summary>Puts a design in a slot (or empties it): its name on the rack, and its painted suit, straight
        /// away if the slot was showing one (or painting isn't set to wait), else once the slot is needed.</summary>
        static void Fill(int id, Slot s)
        {
            if (!IsSlot(id)) return;
            var item = items[id - FirstSlot];
            bool wasPainted = slots.TryGetValue(id, out var old) && old.Asked;
            if (s == null)
            {
                slots.Remove(id);
                item.unlockableName = Placeholder(id - FirstSlot);
                item.suitMaterial = blank;
                if (wasPainted) Painter.TrimSoon();
                return;
            }
            slots[id] = s;
            item.unlockableName = s.Design.Name;
            if (wasPainted || !Settings.PaintWhenSeen.Value) Paint(id, s);
        }

        static void Paint(int id, Slot s)
        {
            s.Asked = true;
            s.Needed = Time.realtimeSinceStartup;
            Painter.Request(s.Design, m =>
            {
                if (!slots.TryGetValue(id, out var now) || now != s || !s.Asked) return;
                s.Mat = m;
                items[id - FirstSlot].suitMaterial = m;
                Show(id, m);
            });
        }

        /// <summary>Gives a slot's paint back: the slot and its rack suit show the plain suit again, and the painter
        /// may let the painted one go (it's painted again when the slot is next needed).</summary>
        static void Unpaint(int id, Slot s)
        {
            s.Asked = false;
            s.Mat = null;
            items[id - FirstSlot].suitMaterial = blank;
            Show(id, blank);
            Painter.TrimSoon();
        }

        /// <summary>A suit is being put on (a player, a Masked): if it's a slot still waiting for its paint, paint it now.</summary>
        public static void Need(int suitId)
        {
            if (!slots.TryGetValue(suitId, out var s)) return;
            s.Needed = Time.realtimeSinceStartup;
            if (!s.Asked) Paint(suitId, s);
        }

        /// <summary>A few times a second: paints the slots whose rack suit is being drawn or that someone wears, and in
        /// orbit gives back the paint of slots nobody has needed for a while.</summary>
        static void Watch()
        {
            float now = Time.realtimeSinceStartup;
            if (slots.Count == 0 || now < nextWatch) return;
            nextWatch = now + WatchEvery;
            var sor = StartOfRound.Instance;
            if (sor == null) return;
            if (!Settings.PaintWhenSeen.Value)
            {
                foreach (var id in slots.Keys) Need(id);   // painting only changes a slot, never the table
                return;
            }
            if (now - rackAt > RackEvery) { rack = UnityEngine.Object.FindObjectsOfType<UnlockableSuit>(); rackAt = now; }
            foreach (var suit in rack)
                if (suit != null && suit.suitRenderer != null && suit.suitRenderer.enabled && suit.gameObject.activeInHierarchy) Need(suit.syncedSuitID.Value);
            foreach (var p in sor.allPlayerScripts)
                if (p != null && (p.isPlayerControlled || p.isPlayerDead)) Need(p.currentSuitID);
            foreach (var kv in slots)
            {
                if (Suits.MaskedWears(kv.Key)) Need(kv.Key);
                else if (sor.inShipPhase && kv.Value.Asked && now - kv.Value.Needed > UnpaintAfter) Unpaint(kv.Key, kv.Value);
            }
        }

        /// <summary>The painted suit on the rack, on whoever wears this slot, and on their bodies.</summary>
        static void Show(int id, Material m)
        {
            var name = items[id - FirstSlot].unlockableName;
            foreach (var rack in UnityEngine.Object.FindObjectsOfType<UnlockableSuit>())
            {
                if (rack.syncedSuitID.Value != id) continue;
                rack.suitMaterial = m;
                if (rack.suitRenderer != null) rack.suitRenderer.sharedMaterial = m;
                var trigger = rack.GetComponent<InteractTrigger>();
                if (trigger != null) trigger.hoverTip = "Change: " + name;
            }
            Suits.RepaintMasksInSuit(id, m);
            var sor = StartOfRound.Instance;
            if (sor == null) return;
            foreach (var p in sor.allPlayerScripts)
            {
                if (p == null || p.currentSuitID != id) continue;
                Suits.SetPlayerMaterial(p, m);
            }
        }
    }
}
