using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using Unity.Netcode;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>Debug builds only (the csproj leaves this folder out of release builds). Runs with --st-selftest, on top of
    /// the Modpack Builder two-client LAN driver (lan.py), which hosts, joins and later lands the ship. Once both players
    /// are in the ship it checks the shared suits on the rack from each side, has the client put one on, has the client
    /// "save" one more suit, and takes a picture of the rack. Results: BepInEx/SuitTailor-selftest.txt.</summary>
    internal class SelfTest : MonoBehaviour
    {
        static readonly List<string> lines = new List<string>();
        static int pass, fail;
        static string Out => Path.Combine(Paths.BepInExRootPath, "SuitTailor-selftest.txt");

        public static void Start(GameObject host)
        {
            if (!Environment.GetCommandLineArgs().Contains("--st-selftest")) return;
            File.WriteAllText(Out, "RUNNING\n");
            host.AddComponent<SelfTest>();
        }

        public static void CheckFor(string what, Func<string> problem) => Check(what, problem);

        static void Check(string what, Func<string> problem)
        {
            string p;
            try { p = problem(); } catch (Exception e) { p = "exception: " + e.GetBaseException().Message; }
            if (p == null) { pass++; lines.Add("PASS  " + what); } else { fail++; lines.Add($"FAIL  {what}  ({p})"); }
            Plugin.Log.LogInfo("[ST-TEST] " + lines.Last());
        }

        static void Note(string s) { lines.Add("NOTE  " + s); Plugin.Log.LogInfo("[ST-TEST] NOTE " + s); }

        static void Write(bool done)
        {
            var head = done ? (fail == 0 ? $"ALL PASSED: {pass} passed" : $"{fail} FAILED: {pass} passed, {fail} failed") : "RUNNING";
            File.WriteAllText(Out, head + $"  ({DateTime.Now:yyyy-MM-dd HH:mm:ss}, Suit Tailor {Plugin.Version}, {(IsHost ? "host" : "client")})\n" + string.Join("\n", lines) + "\n");
        }

        static bool IsHost => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
        static List<UnlockableItem> List => StartOfRound.Instance.unlockablesList.unlockables;
        static UnlockableSuit[] Rack => FindObjectsOfType<UnlockableSuit>().Where(s => s.NetworkObject != null && s.NetworkObject.IsSpawned).ToArray();
        static UnlockableSuit[] SharedRack => Rack.Where(s => SharedSuits.IsSlot(s.syncedSuitID.Value)).OrderBy(s => s.syncedSuitID.Value).ToArray();
        /// <summary>Being drawn on the rack (TooManySuits turns the renderers of the other pages off).</summary>
        static bool Showing(UnlockableSuit s) => s.suitRenderer != null && s.suitRenderer.enabled && s.gameObject.activeInHierarchy;

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static bool DawnRegistered(UnlockableItem it) => Dawn.UnlockableItemExtensions.GetDawnInfo(it)?.Key?.Namespace == "suit_tailor";

        IEnumerator Start()
        {
            // both players in the ship
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 240f)
            {
                var sor = StartOfRound.Instance;
                if (sor != null && sor.connectedPlayersAmount >= 1 && GameNetworkManager.Instance?.localPlayerController != null) break;
                yield return new WaitForSecondsRealtime(1f);
            }
            if (StartOfRound.Instance == null) { Check("reached the ship with two players", () => "no"); Write(true); yield break; }
            yield return new WaitForSecondsRealtime(8f);
            Note($"saved suits here: {Library.Mine.Count}; More Suits: {SharedSuits.Available}; TooManySuits: {BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey("verity.toomanysuits") || BepInEx.Bootstrap.Chainloader.PluginInfos.Keys.Any(k => k.ToLowerInvariant().Contains("toomanysuits"))}");

            Check("suits are painted onto the rack's own suit material (other mods' copies can't glow)", () =>
                Painter.TemplateForTest == List.First(u => u.suitMaterial != null && u.alreadyUnlocked).suitMaterial && Painter.TemplateCanGlowForTest ? null : $"template '{Painter.TemplateForTest?.name}', can glow {Painter.TemplateCanGlowForTest}");
            // shared suits need More Suits (its rack holds the extra slots); without it Suit Tailor adds none
            if (!SharedSuits.Available)
                Check("without More Suits: no shared slots, only the Tailored Suit is added (last)", () =>
                    SharedSuits.FirstSlot == -1 && Suits.SuitIndex == List.Count - 1 ? null : $"first {SharedSuits.FirstSlot}, Tailored {Suits.SuitIndex}, list {List.Count}");
            else
            {
                Check("shared slots registered after every other suit", () =>
                    SharedSuits.FirstSlot > Suits.SuitIndex && SharedSuits.FirstSlot + SharedSuits.SlotCount == List.Count ? null : $"first {SharedSuits.FirstSlot}, Tailored {Suits.SuitIndex}, list {List.Count}");
                Check("the shared slots are never unlocked (not spawned or saved by the game)", () =>
                    Enumerable.Range(SharedSuits.FirstSlot, SharedSuits.SlotCount).All(i => !List[i].alreadyUnlocked && !List[i].hasBeenUnlockedByPlayer) ? null : "one is");
                int expect = 2 * Library.Mine.Count;   // both copies read the same designs.json: each player shares the same ones
                Check($"every player's saved suits are on the rack ({expect})", () => SharedRack.Length == expect && SharedSuits.Filled == expect ? null : $"{SharedRack.Length} on the rack, {SharedSuits.Filled} slots filled");
                Check("they come after every other suit", () =>
                {
                    var others = Rack.Where(s => !SharedSuits.IsSlot(s.syncedSuitID.Value)).Select(s => s.syncedSuitID.Value).DefaultIfEmpty(-1).Max();
                    return SharedRack.All(s => s.syncedSuitID.Value > others) ? null : $"highest other #{others}";
                });
                // 0.6.1: a rack suit is painted once it's being drawn (with TooManySuits: its page is showing); the others wait
                Check("each rack suit that's showing has its painted design", () =>
                {
                    var bad = SharedRack.Where(s => s.suitRenderer == null || s.suitRenderer.sharedMaterial == null || s.suitRenderer.sharedMaterial != List[s.syncedSuitID.Value].suitMaterial
                        || (Showing(s) && !Painter.IsPainted(s.suitRenderer.sharedMaterial))).Select(s => $"#{s.syncedSuitID.Value}: {s.suitRenderer?.sharedMaterial?.name}").ToList();
                    return bad.Count == 0 ? null : string.Join(", ", bad);
                });
                Note($"shared rack suits painted: {SharedRack.Count(s => Painter.IsPainted(s.suitRenderer?.sharedMaterial))} of {SharedRack.Length} ({SharedRack.Count(Showing)} showing; PaintRackSuitsWhenSeen {Settings.PaintWhenSeen.Value})");
                Check("each rack suit is named after its design", () =>
                {
                    var bad = SharedRack.Where(s => SharedSuits.DesignOf(s.syncedSuitID.Value) == null
                        || s.GetComponent<InteractTrigger>().hoverTip != "Change: " + SharedSuits.DesignOf(s.syncedSuitID.Value).Name).Select(s => s.GetComponent<InteractTrigger>().hoverTip).ToList();
                    return bad.Count == 0 ? null : string.Join(", ", bad);
                });
                yield return Picture("rack");

                // the client puts on the first shared suit; the host should see it on them
                int first = SharedRack.Select(s => s.syncedSuitID.Value).DefaultIfEmpty(-1).First();
                if (!IsHost && first >= 0)
                {
                    SharedRack[0].SwitchSuitToThis(GameNetworkManager.Instance.localPlayerController);
                    yield return new WaitForSecondsRealtime(1f);
                    Check("client: wearing it paints you in the design", () =>
                    {
                        var p = GameNetworkManager.Instance.localPlayerController;
                        return p.currentSuitID == first && p.thisPlayerModel.sharedMaterial == List[first].suitMaterial ? null : $"suit #{p.currentSuitID}, {p.thisPlayerModel.sharedMaterial?.name}";
                    });
                }
                yield return new WaitForSecondsRealtime(4f);
                if (IsHost && first >= 0)
                    Check("host: the client is drawn in the shared suit they put on", () =>
                    {
                        var p = StartOfRound.Instance.allPlayerScripts.FirstOrDefault(x => x != null && x.isPlayerControlled && x != GameNetworkManager.Instance.localPlayerController);
                        return p == null ? "no client" : p.currentSuitID == first && p.thisPlayerModel.sharedMaterial == List[first].suitMaterial ? null : $"suit #{p.currentSuitID}, {p.thisPlayerModel.sharedMaterial?.name}";
                    });

                // the client saves one more suit: it should show up for both, last
                if (!IsHost)
                {
                    var d = (Library.Mine.FirstOrDefault() ?? Design.Default()).Clone();
                    d.Name = "Self-test suit";
                    d.Parts[Design.Shirt].A = new Color32(250, 40, 200, 255);
                    SharedSuits.ExtraForTest = new List<string> { d.ToCode() };
                    SharedSuits.OfferMine();
                }
                yield return new WaitForSecondsRealtime(6f);
                Check($"a newly saved suit shows up on the rack ({expect + 1})", () => SharedRack.Length == expect + 1 ? null : $"{SharedRack.Length}");
                Check("it hangs last", () => SharedSuits.DesignOf(SharedRack.Last().syncedSuitID.Value)?.Name == "Self-test suit" ? null : SharedSuits.DesignOf(SharedRack.Last().syncedSuitID.Value)?.Name);
                Check("it shows its painted design", () => SharedRack.Last().suitRenderer.sharedMaterial == List[SharedRack.Last().syncedSuitID.Value].suitMaterial && (!Showing(SharedRack.Last()) || Painter.IsPainted(SharedRack.Last().suitRenderer.sharedMaterial)) ? null : SharedRack.Last().suitRenderer.sharedMaterial?.name);
                yield return Picture("rack-after-save");

                // the client stops sharing it: it comes down again (nobody wears it)
                if (!IsHost) { SharedSuits.ExtraForTest = null; SharedSuits.OfferMine(); }
                yield return new WaitForSecondsRealtime(8f);
                Check("a suit nobody shares or wears any more comes down", () => SharedRack.Length == expect ? null : $"{SharedRack.Length}");
                Check("one still worn stays up", () => first < 0 || SharedRack.Any(s => s.syncedSuitID.Value == first) ? null : "it was taken down");
            }
            // the host puts on the Tailored Suit; then a ship sync (what a player joining causes) must not undo the paint
            if (IsHost)
            {
                var tailored = Rack.FirstOrDefault(s => s.syncedSuitID.Value == Suits.SuitIndex);
                if (tailored != null) tailored.SwitchSuitToThis(GameNetworkManager.Instance.localPlayerController);
                else Note("no Tailored Suit on the rack");
            }
            yield return new WaitForSecondsRealtime(4f);
            if (IsHost) StartOfRound.Instance.SyncShipUnlockablesServerRpc();
            yield return new WaitForSecondsRealtime(5f);
            Check("after a ship sync (someone joining), the host in the Tailored Suit is still painted", () =>
            {
                var p = IsHost ? GameNetworkManager.Instance.localPlayerController
                               : StartOfRound.Instance.allPlayerScripts.FirstOrDefault(x => x != null && x.isPlayerControlled && x != GameNetworkManager.Instance.localPlayerController);
                if (p == null) return "no host player";
                var m = p.thisPlayerModel.sharedMaterial;
                return p.currentSuitID == Suits.SuitIndex && Painter.IsPainted(m) ? null : $"suit #{p.currentSuitID} (Tailored #{Suits.SuitIndex}), {m?.name}";
            });
            yield return WearAgainTest();
            yield return MaskedTest();
            // rainbow glow (0.3.3): kept in share codes, painted as cycling glow, the texture really changes over time
            var rd = Design.Default(); rd.Name = "Rainbow test";
            rd.Parts[Design.Shirt].Glow = 1f; rd.Parts[Design.Shirt].GlowOn = GlowOn.Rainbow;
            Check("rainbow glow: the share code keeps it", () => Design.TryParse(rd.ToCode(), out var back) && back.Parts[Design.Shirt].GlowOn == GlowOn.Rainbow ? null : "lost");
            Check("rainbow glow: the shirt's glow texels cycle, none fixed", () =>
            {
                int n = Painter.RainbowTexelsForTest(rd);
                var still = Painter.GlowForTest(rd);
                int lit = still == null ? 0 : still.Count(c => c.r + c.g + c.b > 0);
                return n > 10000 && lit == 0 ? null : $"{n} cycling, {lit} fixed";
            });
            Material rm = null;
            Painter.Request(rd, m => rm = m);
            yield return new WaitForSecondsRealtime(3f);
            Color32[] glow0 = null;
            if (rm != null && rm.GetTexture("_EmissiveColorMap") is Texture2D et && et.isReadable) glow0 = et.GetPixels32();
            yield return new WaitForSecondsRealtime(0.7f);
            Check("rainbow glow: the glow texture changes colour over time", () =>
            {
                if (rm == null) return "not painted";
                var et2 = rm.GetTexture("_EmissiveColorMap") as Texture2D;
                if (et2 == null || glow0 == null) return "no readable glow texture";
                var now = et2.GetPixels32();
                int diff = 0; for (int k = 0; k < now.Length; k++) if (now[k].r != glow0[k].r || now[k].g != glow0[k].g || now[k].b != glow0[k].b) diff++;
                return diff > 1000 ? null : $"{diff} texels changed";
            });
            Check("rainbow glow: the suit keeps the game's own shader", () => rm != null && rm.shader == Painter.TemplateForTest.shader ? null : rm?.shader?.name);
            yield return GlowLookTest();
            if (DawnLibCompat.Present)
                Check("DawnLib: the shared suit slots are registered (no warning) and not for sale", () =>
                {
                    var bad = Enumerable.Range(SharedSuits.FirstSlot, SharedSuits.SlotCount).Where(i => !DawnRegistered(List[i]) || List[i].shopSelectionNode != null).ToList();
                    return bad.Count == 0 ? null : $"{bad.Count} not";
                });
            else Note("DawnLib isn't installed");
            if (!MoreCompanyUi.Present) yield return UiTest.QuickMenu(this);
            Write(true);
        }

        /// <summary>Masked copying a player in the Tailored Suit wear that player's own paint (her friends session,
        /// 2026-12-05: every Masked looked like one player). Both players put on the Tailored Suit in different designs;
        /// then, on each side, a Masked body (the network prefab, copied under an inactive parent: never spawned) takes
        /// each player in the game's order (SetSuit, then mimickingPlayer, then SetEnemyOutside) and in Mirage's order
        /// (mimickingPlayer, then SetSuit).</summary>
        IEnumerator MaskedTest()
        {
            var local = GameNetworkManager.Instance.localPlayerController;
            var tailored = Rack.FirstOrDefault(s => s.syncedSuitID.Value == Suits.SuitIndex);
            if (!IsHost)
            {
                if (tailored != null) tailored.SwitchSuitToThis(local);
                var d = Design.Default(); d.Name = "Masked test";
                d.Parts[Design.Shirt].A = new Color32(40, 200, 250, 255); d.Parts[Design.Pants].A = new Color32(40, 200, 250, 255);
                Library.WearForTest(d);
                Suits.ApplyAll();
            }
            yield return new WaitForSecondsRealtime(6f);
            var players = StartOfRound.Instance.allPlayerScripts.Where(p => p != null && p.isPlayerControlled).ToList();
            Check("Masked: both players wear the Tailored Suit in different paint", () =>
                players.Count == 2 && players.All(p => p.currentSuitID == Suits.SuitIndex && Painter.IsPainted(p.thisPlayerModel.sharedMaterial))
                && players[0].thisPlayerModel.sharedMaterial != players[1].thisPlayerModel.sharedMaterial ? null
                : string.Join(", ", players.Select(p => $"#{p.playerClientId} suit {p.currentSuitID} {p.thisPlayerModel.sharedMaterial?.name}")));
            MaskedPlayerEnemy prefab = null;
            foreach (var np in NetworkManager.Singleton.NetworkConfig.Prefabs.Prefabs)
                if (np?.Prefab != null && (prefab = np.Prefab.GetComponent<MaskedPlayerEnemy>()) != null) break;
            if (prefab == null) { Check("Masked: found the Masked prefab", () => "no"); yield break; }
            var hold = new GameObject("ST-MaskedTest"); hold.SetActive(false);
            foreach (var p in players)
            {
                foreach (var mirageOrder in new[] { false, true })
                {
                    var m = Instantiate(prefab.gameObject, hold.transform).GetComponent<MaskedPlayerEnemy>();
                    if (mirageOrder) { m.mimickingPlayer = p; m.SetSuit(p.currentSuitID); }
                    else
                    {
                        m.SetSuit(p.currentSuitID);                       // the game: suit first...
                        yield return new WaitForSecondsRealtime(0.5f);
                        m.mimickingPlayer = p;                            // ...then the player, then SetEnemyOutside
                        Suits.PaintMasked(m);                             // = MaskedOutsidePatch (SetEnemyOutside can't run on an unspawned copy)
                    }
                    yield return new WaitForSecondsRealtime(3f);          // anything still painting has finished
                    var who = p == local ? "you" : "the other player";
                    Check($"Masked ({(mirageOrder ? "Mirage's" : "the game's")} order) copying {who} wears that player's own paint", () =>
                    {
                        var want = p.thisPlayerModel.sharedMaterial;
                        var bad = new[] { m.rendererLOD0, m.rendererLOD1, m.rendererLOD2 }.Where(r => r != null && r.sharedMaterial != want).Select(r => r.sharedMaterial?.name ?? "none").ToList();
                        return bad.Count == 0 ? null : $"wears {string.Join("/", bad)}, player wears {want?.name}";
                    });
                    Destroy(m.gameObject);
                }
            }
            // her friends session (2026-12-06): many Masked looked like the other player. With the other player's design
            // the last one painted, Masked copying the host (in each order, and one wearing the host's suit with nobody to
            // copy yet) must still wear the host's paint, never the other player's.
            var host = players.FirstOrDefault(p => p.actualClientId == NetworkManager.ServerClientId);
            var other = players.FirstOrDefault(p => p != host);
            if (!IsHost)
            {
                var d2 = Design.Default(); d2.Name = "Masked test 2";
                d2.Parts[Design.Shirt].A = new Color32(250, 220, 30, 255); d2.Parts[Design.Helmet].A = new Color32(250, 220, 30, 255);
                Library.WearForTest(d2);
                Suits.ApplyAll();
            }
            yield return new WaitForSecondsRealtime(5f);
            if (host != null && other != null)
            {
                Check("Masked: the other player's new design arrived last and differs from the host's", () =>
                    Painter.IsPainted(other.thisPlayerModel.sharedMaterial) && other.thisPlayerModel.sharedMaterial != host.thisPlayerModel.sharedMaterial ? null
                    : $"other {other.thisPlayerModel.sharedMaterial?.name}, same as host {other.thisPlayerModel.sharedMaterial == host.thisPlayerModel.sharedMaterial}");
                hold = new GameObject("ST-MaskedTest2"); hold.SetActive(false);
                foreach (var order in new[] { "game (host side)", "game (client side) and Mirage", "suit with nobody yet" })
                {
                    var m = Instantiate(prefab.gameObject, hold.transform).GetComponent<MaskedPlayerEnemy>();
                    if (order.StartsWith("game (host")) { m.SetSuit(host.currentSuitID); yield return new WaitForSecondsRealtime(0.5f); m.mimickingPlayer = host; Suits.PaintMasked(m); }
                    else if (order.StartsWith("game (client")) { m.mimickingPlayer = host; m.SetSuit(host.currentSuitID); Suits.PaintMasked(m); }
                    else m.SetSuit(host.currentSuitID);
                    yield return new WaitForSecondsRealtime(3f);
                    bool none = order.StartsWith("suit with");
                    Check($"Masked copying the host ({order}) wears {(none ? "the plain suit, not the other player's paint" : "the host's paint, not the other player's")}", () =>
                    {
                        var want = host.thisPlayerModel.sharedMaterial;
                        var bad = new[] { m.rendererLOD0, m.rendererLOD1, m.rendererLOD2 }.Where(r => r != null && (none ? r.sharedMaterial == null || Painter.IsPainted(r.sharedMaterial) : r.sharedMaterial != want)).Select(r => r.sharedMaterial == other.thisPlayerModel.sharedMaterial ? "THE OTHER PLAYER'S" : r.sharedMaterial?.name ?? "none").ToList();
                        return bad.Count == 0 ? null : $"wears {string.Join("/", bad)}";
                    });
                    Destroy(m.gameObject);
                }
                Destroy(hold);
            }
            else Check("Masked: found the host and the other player", () => "no");
        }

        /// <summary>Her friends session (2026-12-05): clicking the Tailored Suit did nothing until another suit was put on
        /// first, because the game skips the suit you already wear and a join had reset the paint. The host "wears" the
        /// Tailored Suit in the plain look (both sides reset it), then clicks it: it must be worn and painted on both sides.</summary>
        IEnumerator WearAgainTest()
        {
            var tailored = Rack.FirstOrDefault(s => s.syncedSuitID.Value == Suits.SuitIndex);
            var host = StartOfRound.Instance.allPlayerScripts.FirstOrDefault(p => p != null && p.isPlayerControlled && p.actualClientId == NetworkManager.ServerClientId);
            if (tailored == null || host == null) { Check("wear again: Tailored Suit and host found", () => "no"); yield break; }
            var plain = List[Suits.SuitIndex].suitMaterial;
            foreach (var r in new[] { host.thisPlayerModel, host.thisPlayerModelLOD1, host.thisPlayerModelLOD2, host.thisPlayerModelArms }) if (r != null) r.sharedMaterial = plain;
            Check("wear again: the host wears the Tailored Suit in the plain look (the 0.3.2 state)", () =>
                host.currentSuitID == Suits.SuitIndex && host.thisPlayerModel.sharedMaterial == plain ? null : $"suit #{host.currentSuitID}, {host.thisPlayerModel.sharedMaterial?.name}");
            yield return new WaitForSecondsRealtime(3f);
            if (IsHost) tailored.SwitchSuitToThis(host);
            yield return new WaitForSecondsRealtime(4f);
            Check($"wear again: clicking the Tailored Suit already worn puts it on painted ({(IsHost ? "host's own view" : "seen from the client")})", () =>
            {
                var m = host.thisPlayerModel.sharedMaterial;
                return host.currentSuitID == Suits.SuitIndex && Painter.IsPainted(m) && host.thisPlayerModelArms.sharedMaterial == m ? null : $"suit #{host.currentSuitID}, {m?.name}";
            });
        }

        /// <summary>Pages the rack to the shared suits the way a player would (TooManySuits' arrow, if it's installed),
        /// then takes pictures of that page and of the first shared suit up close. Only suits the rack is showing are drawn.</summary>
        IEnumerator Picture(string name)
        {
            var pager = FindObjectsOfType<MonoBehaviour>().FirstOrDefault(m => m.GetType().Name == "PaginationController");
            if (pager != null)
            {
                var next = pager.GetType().GetMethod("NextPage", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                for (int i = 0; i < 20; i++) next?.Invoke(pager, null);
            }
            yield return new WaitForSecondsRealtime(1f);
            var shown = SharedRack.Where(s => s.suitRenderer != null && s.suitRenderer.enabled).ToArray();
            Check($"{name}: paging the rack shows the shared suits", () => shown.Length == SharedRack.Length ? null : $"{shown.Length} of {SharedRack.Length} showing");
            var page = Rack.Where(s => s.suitRenderer != null && s.suitRenderer.enabled).ToArray();
            if (page.Length == 0) yield break;
            try
            {
                var mid = page.Aggregate(Vector3.zero, (a, s) => a + s.suitRenderer.bounds.center) / page.Length;
                var side = StartOfRound.Instance.rightmostSuitPosition.forward;
                var look = Vector3.Cross(side, Vector3.up).normalized;
                Shoot($"SuitTailor-{name}-page-{(IsHost ? "host" : "client")}.png", mid + look * 1.9f, mid);
                if (shown.Length > 0)
                {
                    var c = shown.Last().suitRenderer.bounds.center;
                    Shoot($"SuitTailor-{name}-closeup-{(IsHost ? "host" : "client")}.png", c + look * 0.9f, c);
                }
            }
            catch (Exception e) { Note("picture failed: " + e.Message); }
        }

        /// <summary>5ig (2026-12-11, "making sure the suit tailor glow works and isn't pure white"): a copy of a rack suit,
        /// far below the map where no light reaches, painted twice: nothing glowing, then only a green shirt glowing.
        /// In the dark only glow shows, so the glowing picture must have green-lit pixels and few white ones.</summary>
        IEnumerator GlowLookTest()
        {
            var src = Rack.FirstOrDefault(s => s.suitRenderer != null)?.suitRenderer;
            if (src == null) { Note("glow look: no rack suit to copy"); yield break; }
            // A plain mesh at a dark spot, alone (run 2026-12-11: a copied SkinnedMeshRenderer kept the rack suit's bones, so it
            // drew at the rack in the lit ship, behind other suits, and the ship's white wall counted as "white glow").
            var copy = new GameObject("ST-GlowTest");
            copy.transform.position = new Vector3(0f, -900f, 0f);
            var mesh = new Mesh();
            if (src is SkinnedMeshRenderer smr) smr.BakeMesh(mesh); else mesh = src.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh == null) { Note("glow look: no mesh to copy"); Destroy(copy); yield break; }
            copy.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = copy.AddComponent<MeshRenderer>();
            var dark = Design.Default(); dark.Name = "Glow test dark";
            var green = Design.Default(); green.Name = "Glow test green";
            green.Parts[Design.Shirt].A = new Color(0.1f, 0.9f, 0.2f); green.Parts[Design.Shirt].Glow = 1f; green.Parts[Design.Shirt].GlowOn = GlowOn.Both;
            Material md = null, mg = null;
            Painter.Request(dark, m => md = m); Painter.Request(green, m => mg = m);
            yield return new WaitForSecondsRealtime(3f);
            if (md == null || mg == null) { Check("glow look: both test suits painted", () => "not painted"); Destroy(copy); yield break; }
            yield return null;
            var c0 = r.bounds.center; var from = c0 + Vector3.forward * 1.6f;
            r.sharedMaterial = md; yield return null;
            var pd = ShootPixels("SuitTailor-glow-dark.png", from, c0);
            r.sharedMaterial = mg; yield return null;
            var pg = ShootPixels("SuitTailor-glow-green-shirt.png", from, c0);
            Destroy(copy);
            // Only the pixels the glowing shirt changed count (anything else in view is the same in both pictures).
            var changed = Enumerable.Range(0, Math.Min(pd.Length, pg.Length))
                .Where(i => Math.Abs(pd[i].r - pg[i].r) + Math.Abs(pd[i].g - pg[i].g) + Math.Abs(pd[i].b - pg[i].b) > 30).Select(i => pg[i]).ToList();
            int litD = pd.Count(p => p.r + p.g + p.b > 90);
            int greenish = changed.Count(p => p.g > 60 && p.g > p.r * 1.4f && p.g > p.b * 1.4f);
            int white = changed.Count(p => p.r > 200 && p.g > 200 && p.b > 200);
            Note($"glow look: lit pixels with no glow {litD}; changed by the glowing shirt {changed.Count} (green {greenish}, white {white})");
            Check("glow look: the glowing shirt shows green in the dark", () => greenish > 300 ? null : $"{greenish} green pixels of {changed.Count} changed, {litD} lit with no glow");
            Check("glow look: the glowing suit isn't pure white", () => white * 4 < Math.Max(greenish, 1) ? null : $"{white} white pixels vs {greenish} green");
        }

        static Color32[] ShootPixels(string file, Vector3 from, Vector3 at)
        {
            Shoot(file, from, at);
            var t = new Texture2D(2, 2);
            t.LoadImage(File.ReadAllBytes(Path.Combine(Paths.BepInExRootPath, file)));
            var px = t.GetPixels32(); Destroy(t);
            return px;
        }

        static void Shoot(string file, Vector3 from, Vector3 at)
        {
            var go = new GameObject("ST-TestCam");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 60f; cam.nearClipPlane = 0.05f;
            var rt = new RenderTexture(960, 540, 24);
            cam.targetTexture = rt;
            go.transform.position = from;
            go.transform.LookAt(at);
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(Paths.BepInExRootPath, file), tex.EncodeToPNG());
            cam.targetTexture = null;
            Destroy(tex); Destroy(go); Destroy(rt);
        }
    }
}
