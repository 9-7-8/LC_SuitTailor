using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>Paints suit textures from designs. The game's own suit texture is the starting point: every texel that
    /// belongs to a part (see tools/bake_regions.py) gets the design's colour, keeping the original's folds and
    /// shading; everything else (buttons, lamps...) stays as it was. Parts that glow also get an emission texture.
    /// The work runs off the main thread, a few designs at a time; the rest wait their turn.
    /// This file: the cache of painted materials. Painter.Template.cs: the vanilla suit everything is painted onto.
    /// Painter.Preview.cs: the designer's live preview. Painter.Materials.cs: textures and shader setup.
    /// Painter.Paint.cs: the painting itself (worker thread).</summary>
    internal static partial class Painter
    {
        const int Size = RegionMap.Size;
        const int EmisSize = 512;     // glow doesn't need full resolution
        const float GlowStrength = 1f;
        const int Regions = RegionMap.Count;
        const int MaxJobs = 2;        // designs painted at the same time: each holds about 5 MB of pixels until its texture is made
        const float TrimEvery = 10f;  // over the limit with every suit in use: look again this often

        /// <summary>A painted suit: its colours, and what glows (null if nothing does). Rows in texture order.</summary>
        class Painted { public Color32[] Albedo, Emis; public RainbowGlow Rainbow; }

#if DEBUG
        /// <summary>Self-test only: paint now on this thread and return the glow pixels (EmisSize square, top row first, or null).</summary>
        internal static Color32[] GlowForTest(Design d) => PaintTopDown(d).Emis;
        internal const int EmisSizeForTest = EmisSize;
        internal static int RainbowTexelsForTest(Design d) => PaintTopDown(d).Rainbow?.Index.Length ?? 0;
        internal static Material TemplateForTest => template;
        internal static bool TemplateCanGlowForTest => templateIsGame;
#endif

        /// <summary>A painted design: one material and its textures, shared by everything that shows the design.
        /// Missing: shared textures (TexShare ids) it was painted without, still on their way; when one arrives the
        /// design is painted again and the new pixels go into the same material.</summary>
        class Entry
        {
            public string Key; public Design Copy; public HashSet<string> Missing;
            public Material Mat; public Texture2D Tex, Emis;
            public Task<Painted> Work;
            /// <summary>Queued: waiting for a paint job. Again: a texture arrived while it was being painted.
            /// Dropped: no longer in the cache (a job still running for it is thrown away).</summary>
            public bool Queued, Again, Dropped;
            public List<Action<Material>> Waiting = new List<Action<Material>>(); public float Used;
        }
        static readonly Dictionary<string, Entry> cache = new Dictionary<string, Entry>();
        static readonly Queue<Entry> queue = new Queue<Entry>();        // waiting to be painted, oldest first
        static readonly List<Entry> painting = new List<Entry>();       // being painted now: at most MaxJobs
        static readonly List<Material> shared = new List<Material>();   // scratch for Trim
        static float trimAt;

        /// <summary>Calls back with the painted material for a design (straight away if it's already painted).</summary>
        public static void Request(Design d, Action<Material> done)
        {
            if (!Ready || d == null) return;
            var key = d.LookKey();
            if (cache.TryGetValue(key, out var e))
            {
                e.Used = Time.realtimeSinceStartup;
                if (e.Missing != null) foreach (var id in e.Missing.ToList()) TexShare.Want(id);   // asks again if it was given up on
                if (e.Mat != null) done(e.Mat); else e.Waiting.Add(done);
                return;
            }
            var copy = d.Clone();
            var missing = new HashSet<string>(TexShare.IdsIn(copy).Where(id => !TexShare.Want(id)));
            e = new Entry { Key = key, Used = Time.realtimeSinceStartup, Copy = copy, Missing = missing.Count > 0 ? missing : null };
            e.Waiting.Add(done);
            cache[key] = e;
            Enqueue(e);
        }

        /// <summary>Whether a material is one of the painted suits in the cache (not a copy of one).</summary>
        public static bool IsPainted(Material m)
        {
            if (m == null) return false;
            foreach (var e in cache.Values) if (e.Mat == m) return true;
            return false;
        }

        /// <summary>A shared texture arrived (TexShare): designs painted without it are painted again.</summary>
        public static void TextureArrived(string id)
        {
            foreach (var e in cache.Values)
            {
                if (e.Missing == null || !e.Missing.Remove(id)) continue;
                if (e.Missing.Count == 0) e.Missing = null;
                if (e.Work != null) e.Again = true; else Enqueue(e);
            }
        }

        /// <summary>Something stopped using painted suits: check the cache limit on the next frame.</summary>
        public static void TrimSoon() => trimAt = 0f;

        static void Enqueue(Entry e)
        {
            if (e.Queued) return;
            e.Queued = true;
            queue.Enqueue(e);
        }

        /// <summary>Called every frame: starts waiting paint jobs and turns a finished one into a material.</summary>
        public static void Pump()
        {
            PumpPreview();
            PumpRainbow();
            while (painting.Count < MaxJobs && queue.Count > 0)
            {
                var e = queue.Dequeue();
                e.Queued = false;
                if (e.Dropped) continue;
                var copy = e.Copy;
                e.Work = Task.Run(() => Paint(copy));
                painting.Add(e);
            }
            // one a frame: sending a 1024 x 1024 texture with its mipmaps to the graphics card takes a moment
            for (int i = 0; i < painting.Count; i++)
            {
                var e = painting[i];
                if (!e.Work.IsCompleted) continue;
                painting.RemoveAt(i);
                Finish(e);
                break;
            }
            if (cache.Count > Settings.MaxPaintedSuits.Value && Time.realtimeSinceStartup >= trimAt) Trim();
        }

        /// <summary>A paint job is done: its pixels become the design's textures, in a new material the first time
        /// and in the same one after that, so whatever shows it updates.</summary>
        static void Finish(Entry e)
        {
            var work = e.Work; e.Work = null;
            if (e.Dropped) return;
            if (work.IsFaulted)
            {
                Plugin.Log.LogError($"[ST] painting failed: {work.Exception?.GetBaseException()}");
                if (e.Mat == null) { cache.Remove(e.Key); e.Dropped = true; }
                return;
            }
            if (e.Again) { e.Again = false; Enqueue(e); }
            bool first = e.Mat == null;
            string id = ShortId(e.Key);
            if (first) e.Mat = new Material(template) { name = MaterialName + " " + id };
            var res = work.Result;
            var oldTex = e.Tex; var oldEmis = e.Emis;
            e.Tex = NewTex(Size, TextureName + id, keep: false);
            Upload(e.Tex, res.Albedo, keep: false);
            SetAlbedo(e.Mat, e.Tex);
            e.Emis = null;
            if (res.Emis != null)
            {
                bool cycles = res.Rainbow != null;   // a rainbow glow stays readable: it's recoloured
                e.Emis = NewTex(EmisSize, TextureName + id + "_glow", cycles);
                Upload(e.Emis, res.Emis, cycles);
                StartCycling(e.Emis, res.Emis, res.Rainbow);
            }
            SetGlow(e.Mat, e.Emis);
            if (oldTex != null) UnityEngine.Object.Destroy(oldTex);
            if (oldEmis != null) UnityEngine.Object.Destroy(oldEmis);   // its rainbow cycling stops by itself
            if (!first) return;
            foreach (var cb in e.Waiting) { try { cb(e.Mat); } catch (Exception ex) { Plugin.Log.LogError($"[ST] {ex}"); } }
            e.Waiting.Clear();
            TrimSoon();
        }

        /// <summary>Eight hex digits that tell one design's material and textures from another's in a memory tool or
        /// another mod's list (a hash of the whole look, so two designs with the same shirt still differ).</summary>
        static string ShortId(string key)
        {
            const uint FnvOffset = 2166136261, FnvPrime = 16777619;   // FNV-1a, 32 bits
            uint h = FnvOffset;
            foreach (char c in key) h = (h ^ c) * FnvPrime;
            return h.ToString("x8");
        }

        /// <summary>Destroys a painted design's material and textures. The caller takes it out of the cache.</summary>
        static void Destroy(Entry e)
        {
            e.Dropped = true;
            if (e.Mat != null) UnityEngine.Object.Destroy(e.Mat);
            if (e.Tex != null) UnityEngine.Object.Destroy(e.Tex);
            if (e.Emis != null) UnityEngine.Object.Destroy(e.Emis);
            e.Mat = null; e.Tex = e.Emis = null;
        }

        /// <summary>Above MaxPaintedSuits, drops the least recently used painted suits that nothing is showing: no
        /// renderer has them and no rack slot holds them. Suits in use stay, so the cache can be over the limit.</summary>
        static void Trim()
        {
            trimAt = Time.realtimeSinceStartup + TrimEvery;
            int over = cache.Count - Settings.MaxPaintedSuits.Value;
            var inUse = new HashSet<Material>(SharedSuits.Materials);
            foreach (var r in UnityEngine.Object.FindObjectsOfType<SkinnedMeshRenderer>(true))
            {
                r.GetSharedMaterials(shared);
                foreach (var m in shared) if (m != null) inUse.Add(m);
            }
            shared.Clear();
            var spare = cache.Values.Where(e => e.Mat != null && !inUse.Contains(e.Mat)).OrderBy(e => e.Used).Take(over).ToList();
            foreach (var e in spare)
            {
                cache.Remove(e.Key);
                Destroy(e);
            }
            if (spare.Count > 0) Plugin.Log.LogInfo($"[ST] let go of {spare.Count} painted suits nothing was showing; {cache.Count} kept (MaxPaintedSuits {Settings.MaxPaintedSuits.Value})");
        }
    }
}
