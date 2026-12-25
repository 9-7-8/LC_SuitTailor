using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>Custom textures for everyone in the lobby. A design sent over the network names each custom
    /// texture by an id made from its pixels ("~" + 16 characters of a SHA-256 hash), never by its file name. Whoever
    /// paints a design with an id it doesn't have asks for it: clients ask the host, the host sends it if it has it,
    /// and otherwise asks the player whose design uses it, then passes it on. What's sent is only the texture's grey
    /// levels (scaled down to MaxTextureSide, deflated), in chunks of 4 KB, a few per frame. The receiver checks the
    /// pixels against the id, keeps the texture in memory under its id (so it's never sent twice) and, if DiskCache is
    /// on, on disk. When one arrives, every suit painted without it is painted again in place (Painter.TextureArrived),
    /// so players, bodies, Masked, the rack and other mods' renderers all update. The examples (heart, star) that come
    /// with the mod keep their names, so older versions still show them.</summary>
    internal static class TexShare
    {
        public const char Mark = '~';
        const int IdBytes = 12;   // of the SHA-256 hash
        const int IdChars = 16;   // those bytes in base64url
        const int DiskHeader = 12;   // a cache file: "STX1", width, height (4 bytes each), then the deflated grey levels
        const float RetryEvery = 2f;   // how often the unanswered requests are looked at
        const string MWant = "SuitTailor.TexWant", MPart = "SuitTailor.TexPart";
        const int Chunk = 4096, ChunksPerFrame = 4, HardSide = 1024, MaxInMemory = 128, MaxOnDisk = 200, MaxTries = 3;
        const float AskAgainAfter = 20f;

        internal class Shared { public string Id; public int W, H; public byte[] Blob; public bool Own; public Textures.Tex Paint; public long Added; }
        class Incoming { public int W, H, Got; public byte[] Buf; }
        class Job { public ulong To; public string Id; public int Offset; }
        class Ask { public float At; public int Tries; }

        static readonly Dictionary<string, Shared> store = new Dictionary<string, Shared>(StringComparer.Ordinal);
        static readonly Dictionary<Textures.Tex, (int side, Shared s)> ownOf = new Dictionary<Textures.Tex, (int, Shared)>();
        static readonly Dictionary<(ulong, string), Incoming> incoming = new Dictionary<(ulong, string), Incoming>();
        static readonly List<Job> outgoing = new List<Job>();
        static readonly Dictionary<string, HashSet<ulong>> waiters = new Dictionary<string, HashSet<ulong>>();   // host: who asked
        static readonly Dictionary<string, HashSet<ulong>> hints = new Dictionary<string, HashSet<ulong>>();     // host: whose designs use it
        static readonly Dictionary<string, Ask> asked = new Dictionary<string, Ask>();   // client: asked the host; host: asked the owners
        static readonly HashSet<string> refused = new HashSet<string>();
        static long added;
        static float nextRetry;

        /// <summary>A texture arrived and can be painted with (main thread). Argument: its id.</summary>
        public static event Action<string> Arrived;

        static NetworkManager NM => NetworkManager.Singleton;
        static bool IsHost => NM != null && NM.IsServer;
        static string CacheFolder => Path.Combine(Application.persistentDataPath, "SuitTailor", "texture-cache");

        // ---------------- ids ----------------

        public static bool IsId(string s)
        {
            if (s == null || s.Length != IdChars + 1 || s[0] != Mark) return false;
            for (int i = 1; i < s.Length; i++)
            {
                char c = s[i];
                if (!(c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '-' || c == '_')) return false;
            }
            return true;
        }

        static string MakeId(int w, int h, byte[] grey)
        {
            using (var sha = SHA256.Create())
            {
                var head = new byte[] { (byte)w, (byte)(w >> 8), (byte)h, (byte)(h >> 8) };
                sha.TransformBlock(head, 0, head.Length, null, 0);
                sha.TransformFinalBlock(grey, 0, grey.Length);
                var b = new byte[IdBytes];
                Array.Copy(sha.Hash, b, IdBytes);
                return Mark + Convert.ToBase64String(b).Replace('+', '-').Replace('/', '_');
            }
        }

        /// <summary>The ids of the shared textures a design uses.</summary>
        public static IEnumerable<string> IdsIn(Design d) =>
            d == null ? Enumerable.Empty<string>() : d.Parts.Where(p => p != null && p.Pattern == Pattern.Texture && IsId(p.Tex)).Select(p => p.Tex).Distinct();

        // ---------------- your own textures ----------------

        /// <summary>What to call a texture in a design sent to others: its id, a built-in example's own name, or "" (a
        /// texture that isn't sent; others see colour 1). Main thread.</summary>
        public static string NetName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            if (name[0] == Mark) return IsId(name) ? name : "";
            var t = Textures.Get(name);
            if (t == null) return "";
            if (t.Stock) return t.Name;
            if (!Settings.ShareTextures.Value) return "";
            return Own(t)?.Id ?? "";
        }

        /// <summary>The network copy of one of your textures: scaled to fit MaxTextureSide, deflated, given its id.</summary>
        static Shared Own(Textures.Tex t)
        {
            int side = Settings.MaxTextureSide.Value;
            if (ownOf.TryGetValue(t, out var have) && have.side == side) return have.s;
            foreach (var gone in ownOf.Keys.Where(k => Textures.Get(k.Name) != k).ToList()) ownOf.Remove(gone);
            var grey = Fit(t.Grey, t.W, t.H, side, out int w, out int h);
            var blob = Deflate(grey);
            Shared s = null;
            if (blob.Length > Settings.MaxTextureKB.Value * 1024)
                Plugin.Log.LogWarning($"[ST] texture '{t.Name}' is {blob.Length / 1024} KB even at {w}x{h}, over MaxTextureKB ({Settings.MaxTextureKB.Value}): not sent, others see colour 1");
            else
            {
                s = new Shared { Id = MakeId(w, h, grey), W = w, H = h, Blob = blob, Own = true, Added = ++added };
                s.Paint = new Textures.Tex { Name = s.Id, W = w, H = h, Grey = grey };
                lock (store) store[s.Id] = s;
                Plugin.Log.LogInfo($"[ST] texture '{t.Name}' is shared as {s.Id} ({w}x{h}, {blob.Length / 1024 + 1} KB)");
            }
            ownOf[t] = (side, s);
            return s;
        }

        // ---------------- painting ----------------

        /// <summary>The texture for an id, if it's here and may be shown. Any thread.</summary>
        public static Textures.Tex Resolve(string id)
        {
            lock (store)
                return store.TryGetValue(id, out var s) && (s.Own || Settings.ReceiveTextures.Value) ? s.Paint : null;
        }

        static bool Has(string id) { lock (store) return store.ContainsKey(id); }
        static Shared Find(string id) { lock (store) return store.TryGetValue(id, out var s) ? s : null; }

        /// <summary>A design needs this texture: true if it can be painted with now; otherwise it's asked for (or loaded
        /// from the disk cache) and <see cref="Arrived"/> follows. Main thread.</summary>
        public static bool Want(string id)
        {
            if (!IsId(id)) return false;
            if (Resolve(id) != null) return true;
            if (!Settings.ReceiveTextures.Value || refused.Contains(id)) return false;
            if (FromDisk(id)) return Resolve(id) != null;
            if (NM == null || !NM.IsListening || NM.CustomMessagingManager == null) return false;
            if (IsHost) Fetch(id);
            else if (!asked.ContainsKey(id)) { asked[id] = new Ask { At = Time.unscaledTime, Tries = 1 }; SendWant(NetworkManager.ServerClientId, id); }
            return false;
        }

        // ---------------- the lobby ----------------

        /// <summary>A new lobby: the messages hooked up (called from Net.Init). Textures already here stay.</summary>
        public static void Init()
        {
            incoming.Clear(); outgoing.Clear(); waiters.Clear(); hints.Clear(); asked.Clear(); refused.Clear();
            var cm = NM?.CustomMessagingManager;
            if (cm == null) return;
            cm.UnregisterNamedMessageHandler(MWant);
            cm.UnregisterNamedMessageHandler(MPart);
            cm.RegisterNamedMessageHandler(MWant, OnWant);
            cm.RegisterNamedMessageHandler(MPart, OnPart);
        }

        /// <summary>Host: a player's design (share code) arrived; remember who has its textures.</summary>
        public static void Hint(string code, ulong owner)
        {
            if (IsHost && Design.TryParse(code, out var d)) HintIds(IdsIn(d), owner);
        }

        /// <summary>Host: these texture ids are this player's (for add-ons such as Armor Tailor).</summary>
        public static void HintIds(IEnumerable<string> ids, ulong owner)
        {
            if (!IsHost || ids == null) return;
            foreach (var id in ids.Where(IsId))
            {
                if (!hints.TryGetValue(id, out var set)) hints[id] = set = new HashSet<ulong>();
                set.Add(owner);
            }
        }

        public static void Left(ulong client)
        {
            foreach (var k in incoming.Keys.Where(k => k.Item1 == client).ToList())
            {
                incoming.Remove(k);
                asked.Remove(k.Item2);   // ask someone else
                if (IsHost && waiters.ContainsKey(k.Item2)) Fetch(k.Item2);
            }
            outgoing.RemoveAll(j => j.To == client);
            foreach (var w in waiters.Values) w.Remove(client);
            foreach (var h in hints.Values) h.Remove(client);
        }

        /// <summary>Host: get a texture from the players whose designs use it (or everyone, if nobody is known).</summary>
        static void Fetch(string id)
        {
            if (Has(id) || refused.Contains(id)) return;
            if (asked.TryGetValue(id, out var a) && Time.unscaledTime - a.At < AskAgainAfter) return;
            if (a == null) asked[id] = a = new Ask();
            a.At = Time.unscaledTime; a.Tries++;
            var connected = new HashSet<ulong>(NM.ConnectedClientsIds);
            var from = hints.TryGetValue(id, out var set) ? set.Where(c => c != NM.LocalClientId && connected.Contains(c)).ToList() : new List<ulong>();
            if (from.Count == 0) from = connected.Where(c => c != NM.LocalClientId).ToList();
            foreach (var c in from) SendWant(c, id);
        }

        static void OnWant(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out string id);
            if (!IsId(id)) return;
            var s = Find(id);
            bool mayGive = s != null && (!s.Own || Settings.ShareTextures.Value);
            if (IsHost)
            {
                if (mayGive) Queue(sender, id);
                else if (s == null)
                {
                    if (!waiters.TryGetValue(id, out var w)) waiters[id] = w = new HashSet<ulong>();
                    w.Add(sender);
                    Fetch(id);
                }
            }
            else if (mayGive) Queue(NetworkManager.ServerClientId, id);   // the host asks for one of ours
        }

        static void Queue(ulong to, string id)
        {
            if (outgoing.Any(j => j.To == to && j.Id == id)) return;
            outgoing.Add(new Job { To = to, Id = id });
        }

        /// <summary>Every frame: send a few chunks, and ask again for textures that didn't come.</summary>
        public static void Tick()
        {
            if (NM == null || !NM.IsListening || NM.CustomMessagingManager == null) { outgoing.Clear(); return; }
            int budget = ChunksPerFrame;
            while (budget > 0 && outgoing.Count > 0)
            {
                var j = outgoing[0];
                var s = Find(j.Id);
                bool there = j.To == NetworkManager.ServerClientId && !IsHost || IsHost && NM.ConnectedClientsIds.Contains(j.To);
                if (s == null || !there || j.Offset >= s.Blob.Length) { outgoing.RemoveAt(0); continue; }
                int n = Math.Min(Chunk, s.Blob.Length - j.Offset);
                using (var w = new FastBufferWriter(n + 128, Allocator.Temp))
                {
                    w.WriteValueSafe(j.Id);
                    w.WriteValueSafe(s.W); w.WriteValueSafe(s.H); w.WriteValueSafe(s.Blob.Length); w.WriteValueSafe(j.Offset); w.WriteValueSafe(n);
                    w.WriteBytesSafe(s.Blob, n, j.Offset);
                    NM.CustomMessagingManager.SendNamedMessage(MPart, j.To, w, NetworkDelivery.ReliableFragmentedSequenced);
                }
                j.Offset += n;
                if (j.Offset >= s.Blob.Length) outgoing.RemoveAt(0);
                budget--;
            }
            if (Time.unscaledTime < nextRetry || asked.Count == 0) return;
            nextRetry = Time.unscaledTime + RetryEvery;
            foreach (var kv in asked.ToList())
            {
                if (Has(kv.Key) || kv.Value.Tries >= MaxTries) continue;
                if (Time.unscaledTime - kv.Value.At < AskAgainAfter || incoming.Keys.Any(k => k.Item2 == kv.Key)) continue;
                if (IsHost) Fetch(kv.Key);
                else { kv.Value.At = Time.unscaledTime; kv.Value.Tries++; SendWant(NetworkManager.ServerClientId, kv.Key); }
            }
        }

        static void SendWant(ulong to, string id)
        {
            using (var w = new FastBufferWriter(64, Allocator.Temp))
            {
                w.WriteValueSafe(id);
                NM.CustomMessagingManager.SendNamedMessage(MWant, to, w, NetworkDelivery.ReliableSequenced);
            }
        }

        static void OnPart(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out string id);
            r.ReadValueSafe(out int w); r.ReadValueSafe(out int h); r.ReadValueSafe(out int total); r.ReadValueSafe(out int offset); r.ReadValueSafe(out int n);
            var key = (sender, id);
            if (!IsId(id) || Has(id)) { incoming.Remove(key); return; }
            int maxBytes = Settings.MaxTextureKB.Value * 1024;
            if (w < 1 || h < 1 || w > HardSide || h > HardSide || total < 1 || n < 0 || n > Chunk || offset < 0 || offset + n > total)
            { incoming.Remove(key); return; }
            if (total > maxBytes)
            {
                incoming.Remove(key);
                if (refused.Add(id)) Plugin.Log.LogWarning($"[ST] texture {id} is {total / 1024} KB, over MaxTextureKB ({Settings.MaxTextureKB.Value}): refused, that part shows in colour 1");
                return;
            }
            if (offset == 0) incoming[key] = new Incoming { W = w, H = h, Buf = new byte[total] };
            if (!incoming.TryGetValue(key, out var inc) || inc.Buf.Length != total || inc.W != w || inc.H != h || inc.Got != offset) { incoming.Remove(key); return; }
            r.ReadBytesSafe(ref inc.Buf, n, offset);
            inc.Got += n;
            if (inc.Got < total) return;
            incoming.Remove(key);
            Accept(id, w, h, inc.Buf, false);
        }

        /// <summary>A whole texture is here (from the network or the disk cache): check it, keep it, pass it on.</summary>
        static bool Accept(string id, int w, int h, byte[] blob, bool fromDisk)
        {
            var grey = Inflate(blob, w * h);
            if (grey == null || grey.Length != w * h || MakeId(w, h, grey) != id)
            {
                Plugin.Log.LogWarning($"[ST] texture {id} didn't match its id; dropped");
                if (fromDisk) try { File.Delete(DiskPath(id)); } catch { }   // still there: it's only read and refused again next time
                return false;
            }
            var paintGrey = Fit(grey, w, h, Settings.MaxTextureSide.Value, out int pw, out int ph);
            var s = new Shared { Id = id, W = w, H = h, Blob = blob, Added = ++added, Paint = new Textures.Tex { Name = id, W = pw, H = ph, Grey = paintGrey } };
            lock (store)
            {
                store[id] = s;
                var extra = store.Values.Where(x => !x.Own).OrderBy(x => x.Added).ToList();
                foreach (var old in extra.Take(Math.Max(0, extra.Count - MaxInMemory))) store.Remove(old.Id);
            }
            if (!fromDisk && Settings.DiskCache.Value) ToDisk(s);
            Plugin.Log.LogInfo($"[ST] texture {id} {(fromDisk ? "from the disk cache" : "arrived")} ({w}x{h}, {blob.Length / 1024 + 1} KB)");
            asked.Remove(id);
            if (IsHost && waiters.TryGetValue(id, out var ws)) { foreach (var c in ws) Queue(c, id); waiters.Remove(id); }
            if (Settings.ReceiveTextures.Value)
                try { Arrived?.Invoke(id); } catch (Exception e) { Plugin.Log.LogError($"[ST] {e}"); }
            return true;
        }

        // ---------------- disk cache ----------------

        static string DiskPath(string id)
        {
            var b = Convert.FromBase64String(id.Substring(1).Replace('-', '+').Replace('_', '/'));
            return Path.Combine(CacheFolder, BitConverter.ToString(b).Replace("-", "").ToLowerInvariant() + ".stx");
        }

        static bool FromDisk(string id)
        {
            if (!Settings.DiskCache.Value) return false;
            try
            {
                var path = DiskPath(id);
                if (!File.Exists(path)) return false;
                var b = File.ReadAllBytes(path);
                if (b.Length < DiskHeader || b[0] != 'S' || b[1] != 'T' || b[2] != 'X' || b[3] != '1') return false;
                int w = BitConverter.ToInt32(b, 4), h = BitConverter.ToInt32(b, 8);
                if (w < 1 || h < 1 || w > HardSide || h > HardSide) return false;
                var blob = new byte[b.Length - DiskHeader];
                Array.Copy(b, DiskHeader, blob, 0, blob.Length);
                File.SetLastWriteTimeUtc(path, DateTime.UtcNow);
                return Accept(id, w, h, blob, true);
            }
            catch (Exception e) { Plugin.Log.LogWarning($"[ST] texture cache: {e.Message}"); return false; }
        }

        static void ToDisk(Shared s)
        {
            try
            {
                Directory.CreateDirectory(CacheFolder);
                using (var f = File.Create(DiskPath(s.Id)))
                {
                    f.Write(new byte[] { (byte)'S', (byte)'T', (byte)'X', (byte)'1' }, 0, 4);
                    f.Write(BitConverter.GetBytes(s.W), 0, 4);
                    f.Write(BitConverter.GetBytes(s.H), 0, 4);
                    f.Write(s.Blob, 0, s.Blob.Length);
                }
                var files = new DirectoryInfo(CacheFolder).GetFiles("*.stx");
                foreach (var old in files.OrderBy(f => f.LastWriteTimeUtc).Take(Math.Max(0, files.Length - MaxOnDisk))) old.Delete();
            }
            catch (Exception e) { Plugin.Log.LogWarning($"[ST] texture cache: {e.Message}"); }
        }

        // ---------------- pixels ----------------

        /// <summary>Scales grey levels down (box filter) to fit side x side, keeping the shape. Unchanged if they fit.</summary>
        internal static byte[] Fit(byte[] grey, int w, int h, int side, out int nw, out int nh)
        {
            side = Math.Max(1, Math.Min(HardSide, side));
            if (w <= side && h <= side) { nw = w; nh = h; return grey; }
            float k = (float)side / Math.Max(w, h);
            nw = Math.Max(1, (int)Math.Round(w * k)); nh = Math.Max(1, (int)Math.Round(h * k));
            var sum = new int[nw * nh]; var cnt = new int[nw * nh];
            for (int y = 0; y < h; y++)
            {
                int dy = Math.Min(nh - 1, y * nh / h);
                for (int x = 0; x < w; x++)
                {
                    int i = dy * nw + Math.Min(nw - 1, x * nw / w);
                    sum[i] += grey[y * w + x]; cnt[i]++;
                }
            }
            var o = new byte[nw * nh];
            for (int i = 0; i < o.Length; i++) o[i] = (byte)(cnt[i] == 0 ? 0 : (sum[i] + cnt[i] / 2) / cnt[i]);
            return o;
        }

        static byte[] Deflate(byte[] data)
        {
            using (var ms = new MemoryStream())
            {
                using (var z = new DeflateStream(ms, CompressionMode.Compress, true)) z.Write(data, 0, data.Length);
                return ms.ToArray();
            }
        }

        /// <summary>Inflates at most max bytes; null if it's longer (or broken).</summary>
        static byte[] Inflate(byte[] blob, int max)
        {
            try
            {
                using (var z = new DeflateStream(new MemoryStream(blob), CompressionMode.Decompress))
                {
                    var o = new byte[max + 1];
                    int got = 0, n;
                    while (got < o.Length && (n = z.Read(o, got, o.Length - got)) > 0) got += n;
                    if (got != max) return null;
                    Array.Resize(ref o, max);
                    return o;
                }
            }
            catch { return null; }   // not deflate data: the caller drops the texture and says so
        }
    }
}
