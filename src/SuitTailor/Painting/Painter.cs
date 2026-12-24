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
    /// The work runs off the main thread.
    /// This file: the cache of painted materials. Painter.Template.cs: the vanilla suit everything is painted onto.
    /// Painter.Preview.cs: the designer's live preview. Painter.Materials.cs: textures and shader setup.
    /// Painter.Paint.cs: the painting itself (worker thread).</summary>
    internal static partial class Painter
    {
        const int Size = RegionMap.Size;
        const int MaxCached = 16;     // each painted suit is ~5 MB with mipmaps (+1.4 MB if it glows, +2.4 MB more for a rainbow glow)
        const int EmisSize = 512;     // glow doesn't need full resolution
        const float GlowStrength = 1f;
        const int Regions = RegionMap.Count;

        /// <summary>A painted suit: its colours, and what glows (null if nothing does).</summary>
        class Painted { public Color32[] Albedo, Emis; public RainbowGlow Rainbow; }

#if DEBUG
        /// <summary>Self-test only: paint now on this thread and return the glow pixels (EmisSize square, or null).</summary>
        internal static Color32[] GlowForTest(Design d) => Paint(d).Emis;
        internal const int EmisSizeForTest = EmisSize;
        internal static int RainbowTexelsForTest(Design d) => Paint(d).Rainbow?.Index.Length ?? 0;
        internal static Material TemplateForTest => template;
        internal static bool TemplateCanGlowForTest => templateIsGame;
#endif

        /// <summary>A painted design. Missing: shared textures (TexShare ids) it was painted without, still on their way;
        /// when one arrives the design is painted again (Redo) and the new pixels go into the same material.</summary>
        class Entry
        {
            public Material Mat; public Task<Painted> Work, Redo; public List<Action<Material>> Waiting = new List<Action<Material>>(); public float Used;
            public Design Copy; public HashSet<string> Missing;
        }
        static readonly Dictionary<string, Entry> cache = new Dictionary<string, Entry>();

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
            e = new Entry { Used = Time.realtimeSinceStartup, Copy = copy, Missing = missing.Count > 0 ? missing : null };
            e.Waiting.Add(done);
            e.Work = Task.Run(() => Paint(copy));
            cache[key] = e;
        }

        /// <summary>A shared texture arrived (TexShare): designs painted without it are painted again.</summary>
        public static void TextureArrived(string id)
        {
            foreach (var e in cache.Values)
            {
                if (e.Missing == null || !e.Missing.Remove(id)) continue;
                if (e.Missing.Count == 0) e.Missing = null;
                var copy = e.Copy;
                if (e.Mat == null) e.Work = Task.Run(() => Paint(copy));   // still being painted: its callers get the new one
                else e.Redo = Task.Run(() => Paint(copy));
            }
        }

        /// <summary>Puts a repainted design's pixels into its existing material, so whatever shows it updates.</summary>
        static void Repaint(Entry e, Painted res, string key)
        {
            var m = e.Mat;
            var oldTex = m.HasProperty("_BaseColorMap") ? m.GetTexture("_BaseColorMap") : null;
            var oldEmis = m.HasProperty("_EmissiveColorMap") ? m.GetTexture("_EmissiveColorMap") : null;
            var tex = NewTex(Size, "SuitTailor_" + key.Substring(0, Math.Min(8, key.Length)));
            Upload(tex, res.Albedo, Size, true);
            SetAlbedo(m, tex);
            if (res.Emis != null)
            {
                var emis = NewTex(EmisSize, tex.name + "_glow");
                Upload(emis, res.Emis, EmisSize, res.Rainbow == null);
                StartCycling(emis, res.Emis, res.Rainbow);
                SetGlow(m, emis);
            }
            else SetGlow(m, null);
            if (oldTex != null && oldTex != tex) UnityEngine.Object.Destroy(oldTex);
            if (oldEmis != null) UnityEngine.Object.Destroy(oldEmis);   // its rainbow cycling stops by itself
        }

        /// <summary>Called every frame: turns finished paint jobs into materials.</summary>
        public static void Pump()
        {
            PumpPreview();
            PumpRainbow();
            if (cache.Count == 0) return;
            foreach (var kv in cache.ToList())
            {
                var e = kv.Value;
                if (e.Mat != null && e.Redo != null && e.Redo.IsCompleted)
                {
                    var redo = e.Redo; e.Redo = null;
                    if (redo.IsFaulted) Plugin.Log.LogError($"[ST] painting failed: {redo.Exception?.GetBaseException()}");
                    else Repaint(e, redo.Result, kv.Key);
                    continue;
                }
                if (e.Mat != null || e.Work == null || !e.Work.IsCompleted) continue;
                if (e.Work.IsFaulted)
                {
                    Plugin.Log.LogError($"[ST] painting failed: {e.Work.Exception?.GetBaseException()}");
                    cache.Remove(kv.Key);
                    continue;
                }
                var res = e.Work.Result;
                var tex = NewTex(Size, "SuitTailor_" + kv.Key.Substring(0, Math.Min(8, kv.Key.Length)));
                Upload(tex, res.Albedo, Size, true);
                var m = new Material(template) { name = "SuitTailor suit" };
                SetAlbedo(m, tex);
                if (res.Emis != null)
                {
                    var emis = NewTex(EmisSize, tex.name + "_glow");
                    Upload(emis, res.Emis, EmisSize, res.Rainbow == null);   // a rainbow glow stays readable: it's recoloured
                    StartCycling(emis, res.Emis, res.Rainbow);
                    SetGlow(m, emis);
                }
                else SetGlow(m, null);
                e.Mat = m;
                e.Work = null;
                foreach (var cb in e.Waiting) { try { cb(m); } catch (Exception ex) { Plugin.Log.LogError($"[ST] {ex}"); } }
                e.Waiting.Clear();
            }
            Trim();
        }

        /// <summary>Above MaxCached, drops the least recently used materials that no renderer is using.</summary>
        static void Trim()
        {
            if (cache.Count <= MaxCached) return;
            var inUse = new HashSet<Material>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<SkinnedMeshRenderer>(true)) foreach (var m in r.sharedMaterials) if (m != null) inUse.Add(m);
            foreach (var m in SharedSuits.Materials) inUse.Add(m);   // slots on the rack keep theirs even on a page nobody is looking at
            foreach (var kv in cache.Where(k => k.Value.Mat != null && !inUse.Contains(k.Value.Mat)).OrderBy(k => k.Value.Used).Take(cache.Count - MaxCached).ToList())
            {
                DestroyMat(kv.Value.Mat);
                cache.Remove(kv.Key);
            }
        }
    }
}
