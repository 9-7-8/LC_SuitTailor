using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>Paints suit textures from designs. The game's own suit texture is the starting point: every texel that
    /// belongs to a part (see tools/bake_regions.py) gets the design's colour, keeping the original's folds and
    /// shading; everything else (gloves, boots, buttons...) stays as it was. The work runs off the main thread.</summary>
    internal static class Painter
    {
        const int Size = 1024;
        const int MaxCached = 16;     // each painted suit is ~5 MB with mipmaps

        // regions.bin
        static byte[] region;
        static ushort[] qUp, qSide;
        static int[] coordIndex;            // texel -> index into qUp/qSide (-1 if none)
        static float upMin, upMax, sideMin, sideMax;

        // the vanilla suit, read back once
        static Color32[] basePx;
        static float[] baseL;
        static float[] refL = new float[7];
        static Material template;

        class Entry { public Material Mat; public Task<Color32[]> Work; public List<Action<Material>> Waiting = new List<Action<Material>>(); public float Used; }
        static readonly Dictionary<string, Entry> cache = new Dictionary<string, Entry>();

        public static bool Ready => basePx != null && template != null;

        public static void LoadRegions()
        {
            using (var s = typeof(Painter).Assembly.GetManifestResourceStream("SuitTailor.regions.bin"))
            using (var gz = new GZipStream(s, CompressionMode.Decompress))
            using (var ms = new MemoryStream())
            {
                gz.CopyTo(ms);
                var b = ms.ToArray();
                if (b[0] != 'S' || b[1] != 'T' || b[2] != 'R' || b[3] != '1') throw new Exception("regions.bin: bad header");
                int size = BitConverter.ToUInt16(b, 4);
                if (size != Size) throw new Exception($"regions.bin is {size}, expected {Size}");
                upMin = BitConverter.ToSingle(b, 6); upMax = BitConverter.ToSingle(b, 10);
                sideMin = BitConverter.ToSingle(b, 14); sideMax = BitConverter.ToSingle(b, 18);
                region = new byte[Size * Size];
                Buffer.BlockCopy(b, 22, region, 0, region.Length);
                int n = region.Count(r => r != 0), off = 22 + region.Length;
                qUp = new ushort[n]; qSide = new ushort[n];
                coordIndex = new int[region.Length];
                int k = 0;
                for (int i = 0; i < region.Length; i++)
                {
                    if (region[i] == 0) { coordIndex[i] = -1; continue; }
                    coordIndex[i] = k;
                    qUp[k] = BitConverter.ToUInt16(b, off + k * 4);
                    qSide[k] = BitConverter.ToUInt16(b, off + k * 4 + 2);
                    k++;
                }
                Plugin.Log.LogInfo($"[ST] regions loaded: {n} painted texels, body height {upMax - upMin:0.00}");
            }
        }

        /// <summary>Takes the vanilla suit material (from the ship's suit list, or MoreCompany's menu model) as the
        /// template for every painted suit. Reading the texture back has to happen on the main thread.</summary>
        public static void SetTemplate(Material m)
        {
            if (Ready || m == null) return;
            var tex = (m.HasProperty("_BaseColorMap") ? m.GetTexture("_BaseColorMap") : null) ?? m.mainTexture;
            if (tex == null) return;
            var rt = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            var read = new Texture2D(Size, Size, TextureFormat.RGBA32, false, false);
            read.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            read.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = read.GetPixels32();
            UnityEngine.Object.Destroy(read);
            // ReadPixels rows run bottom-up; the region map was baked top-down
            basePx = new Color32[px.Length];
            for (int y = 0; y < Size; y++) Array.Copy(px, (Size - 1 - y) * Size, basePx, y * Size, Size);
            baseL = new float[basePx.Length];
            for (int i = 0; i < basePx.Length; i++) baseL[i] = Lum(basePx[i]);
            var per = new List<float>[7];
            for (int r = 0; r < 7; r++) per[r] = new List<float>();
            for (int i = 0; i < region.Length; i++) if (region[i] != 0) per[region[i]].Add(baseL[i]);
            for (int r = 1; r < 7; r++)
            {
                per[r].Sort();
                refL[r] = per[r].Count > 0 ? Math.Max(per[r][per[r].Count / 2], 0.02f) : 0.5f;
            }
            template = m;
            Plugin.Log.LogInfo($"[ST] template '{m.name}' texture '{tex.name}' {tex.width}x{tex.height}; reference brightness " +
                               string.Join(" ", refL.Skip(1).Select(x => x.ToString("0.00"))));
        }

        static float Lum(Color32 c) => (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) / 255f;

        /// <summary>Calls back with the painted material for a design (straight away if it's already painted).</summary>
        public static void Request(Design d, Action<Material> done)
        {
            if (!Ready || d == null) return;
            var key = d.LookKey();
            if (cache.TryGetValue(key, out var e))
            {
                e.Used = Time.realtimeSinceStartup;
                if (e.Mat != null) done(e.Mat); else e.Waiting.Add(done);
                return;
            }
            var copy = d.Clone();
            e = new Entry { Used = Time.realtimeSinceStartup };
            e.Waiting.Add(done);
            e.Work = Task.Run(() => Paint(copy));
            cache[key] = e;
        }

        // ------------------------------------------------------------ live preview while editing
        // One texture and one material, repainted in place; only one job at a time, and only the latest edit counts.
        static Texture2D previewTex;
        static Material previewMat;
        static Task<Color32[]> previewJob;
        static Design previewNext;
        static Action<Material> previewDone;

        public static void Preview(Design d, Action<Material> done)
        {
            if (!Ready || d == null) return;
            previewNext = d.Clone();
            previewDone = done;
        }

        static void PumpPreview()
        {
            if (previewJob == null && previewNext != null)
            {
                var d = previewNext; previewNext = null;
                previewJob = Task.Run(() => Paint(d));
            }
            if (previewJob == null || !previewJob.IsCompleted) return;
            var job = previewJob; previewJob = null;
            if (job.IsFaulted) { Plugin.Log.LogError($"[ST] preview failed: {job.Exception?.GetBaseException()}"); return; }
            if (previewTex == null)
            {
                previewTex = new Texture2D(Size, Size, TextureFormat.RGBA32, true, false) { name = "SuitTailor_preview", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
                previewMat = new Material(template) { name = "SuitTailor preview" };
                if (previewMat.HasProperty("_BaseColorMap")) previewMat.SetTexture("_BaseColorMap", previewTex);
                if (previewMat.HasProperty("_MainTex")) previewMat.SetTexture("_MainTex", previewTex);
            }
            var px = job.Result;
            var flipped = new Color32[px.Length];
            for (int y = 0; y < Size; y++) Array.Copy(px, y * Size, flipped, (Size - 1 - y) * Size, Size);
            previewTex.SetPixels32(flipped);
            previewTex.Apply(true, false);
            try { previewDone?.Invoke(previewMat); } catch (Exception ex) { Plugin.Log.LogError($"[ST] {ex}"); }
        }

        /// <summary>Called every frame: turns finished paint jobs into materials.</summary>
        public static void Pump()
        {
            PumpPreview();
            if (cache.Count == 0) return;
            foreach (var kv in cache.ToList())
            {
                var e = kv.Value;
                if (e.Mat != null || e.Work == null || !e.Work.IsCompleted) continue;
                if (e.Work.IsFaulted)
                {
                    Plugin.Log.LogError($"[ST] painting failed: {e.Work.Exception?.GetBaseException()}");
                    cache.Remove(kv.Key);
                    continue;
                }
                var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true, false) { name = "SuitTailor_" + kv.Key.Substring(0, Math.Min(8, kv.Key.Length)), wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
                var px = e.Work.Result;
                var flipped = new Color32[px.Length];
                for (int y = 0; y < Size; y++) Array.Copy(px, y * Size, flipped, (Size - 1 - y) * Size, Size);
                tex.SetPixels32(flipped);
                tex.Apply(true, true);
                var m = new Material(template) { name = "SuitTailor suit" };
                if (m.HasProperty("_BaseColorMap")) m.SetTexture("_BaseColorMap", tex);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
                e.Mat = m;
                e.Work = null;
                foreach (var cb in e.Waiting) { try { cb(m); } catch (Exception ex) { Plugin.Log.LogError($"[ST] {ex}"); } }
                e.Waiting.Clear();
            }
            Trim();
        }

        static void Trim()
        {
            if (cache.Count <= MaxCached) return;
            var inUse = new HashSet<Material>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<SkinnedMeshRenderer>()) foreach (var m in r.sharedMaterials) if (m != null) inUse.Add(m);
            foreach (var kv in cache.Where(k => k.Value.Mat != null && !inUse.Contains(k.Value.Mat)).OrderBy(k => k.Value.Used).Take(cache.Count - MaxCached).ToList())
            {
                var tex = kv.Value.Mat.HasProperty("_BaseColorMap") ? kv.Value.Mat.GetTexture("_BaseColorMap") : null;
                UnityEngine.Object.Destroy(kv.Value.Mat);
                if (tex != null) UnityEngine.Object.Destroy(tex);
                cache.Remove(kv.Key);
            }
        }

        // ------------------------------------------------------------ the painting itself (worker thread)

        static Color32[] Paint(Design d)
        {
            var outPx = (Color32[])basePx.Clone();
            float height = upMax - upMin;
            float w = height / Math.Max(4, (int)d.StripeCount);
            var parts = new[] { null, d.Parts[0], d.PantsEffective, d.Parts[2], d.Parts[3], d.Parts[4] };
            for (int i = 0; i < region.Length; i++)
            {
                int r = region[i];
                if (r == 0) continue;
                int k = coordIndex[i];
                float L = baseL[i];
                float shade = (float)Math.Sqrt(L / refL[r]);
                if (r == 6)
                {
                    // visor: tint the glass, keeping its reflections
                    float a = d.VisorAlpha;
                    if (a <= 0f) continue;
                    shade = Clamp(shade, 0.5f, 1.6f);
                    var o = basePx[i];
                    outPx[i] = new Color32(
                        Mix(o.r, d.Visor.r * shade, a), Mix(o.g, d.Visor.g * shade, a), Mix(o.b, d.Visor.b * shade, a), 255);
                    continue;
                }
                shade = Clamp(shade, 0.6f, 1.35f);
                var p = parts[r];
                float u = upMin + qUp[k] / 65535f * height;
                float s = sideMin + qSide[k] / 65535f * (sideMax - sideMin);
                Color32 c;
                switch (p.Pattern)
                {
                    case Pattern.Vertical: c = Odd(s / w) ? p.B : p.A; break;
                    case Pattern.Horizontal: c = Odd(u / w) ? p.B : p.A; break;
                    case Pattern.DiagonalL: c = Odd((u + s) * 0.7071f / w) ? p.B : p.A; break;
                    case Pattern.DiagonalR: c = Odd((u - s) * 0.7071f / w) ? p.B : p.A; break;
                    case Pattern.Checker: c = (Floor(u / w) + Floor(s / w)) % 2 != 0 ? p.B : p.A; break;
                    case Pattern.TwoTone: c = L > refL[r] ? p.A : p.B; break;
                    case Pattern.Rainbow: c = Rainbow((u - upMin + s - sideMin) / height * 2f); break;
                    default: c = p.A; break;
                }
                outPx[i] = new Color32(B(c.r * shade), B(c.g * shade), B(c.b * shade), 255);
            }
            return outPx;
        }

        static int Floor(float x) => (int)Math.Floor(x) & 0x7fffffff;
        static bool Odd(float x) => (Floor(x) & 1) == 1;
        static float Clamp(float x, float lo, float hi) => x < lo ? lo : x > hi ? hi : x;
        static byte B(float x) => (byte)(x < 0 ? 0 : x > 255 ? 255 : x + 0.5f);
        static byte Mix(byte o, float t, float a) => B(o * (1 - a) + t * a);

        static Color32 Rainbow(float h)
        {
            h -= (float)Math.Floor(h);
            Color c = Color.HSVToRGB(h, 0.85f, 1f);
            return c;
        }
    }
}
