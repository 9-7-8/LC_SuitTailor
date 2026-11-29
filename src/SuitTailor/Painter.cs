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
    /// shading; everything else (buttons, lamps...) stays as it was. Parts that glow also get an emission texture.
    /// The work runs off the main thread.</summary>
    internal static class Painter
    {
        const int Size = 1024;
        const int MaxCached = 16;     // each painted suit is ~5 MB with mipmaps (+1.4 MB if it glows)
        const int EmisSize = 512;     // glow doesn't need full resolution
        const float GlowStrength = 1f;
        const int Regions = 10;       // see tools/bake_regions.py

        /// <summary>A painted suit: its colours, and what glows (null if nothing does).</summary>
        class Painted { public Color32[] Albedo, Emis; }

        // regions.bin
        static byte[] region;
        static ushort[] qUp, qSide;
        static int[] coordIndex;            // texel -> index into qUp/qSide (-1 if none)
        static float upMin, upMax, sideMin, sideMax;

        // the vanilla suit, read back once
        static Color32[] basePx;
        static float[] baseL;
        static float[] refL = new float[Regions];
        static Material template;
        static bool templateIsGame;   // the game's own suit material (MoreCompany's menu copy can't glow: its shader lacks the variants)

        class Entry { public Material Mat; public Task<Painted> Work; public List<Action<Material>> Waiting = new List<Action<Material>>(); public float Used; }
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
        public static void SetTemplate(Material m, bool gameSuit = false)
        {
            if (m == null) return;
            if (Ready)
            {
                // upgrade from MoreCompany's menu copy to the game's own suit material once it's available
                if (gameSuit && !templateIsGame) UseGameTemplate(m);
                return;
            }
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
            var per = new List<float>[Regions];
            for (int r = 0; r < Regions; r++) per[r] = new List<float>();
            for (int i = 0; i < region.Length; i++) if (region[i] != 0 && region[i] < Regions) per[region[i]].Add(baseL[i]);
            for (int r = 1; r < Regions; r++)
            {
                per[r].Sort();
                refL[r] = per[r].Count > 0 ? Math.Max(per[r][per[r].Count / 2], 0.02f) : 0.5f;
            }
            template = m;
            templateIsGame = gameSuit;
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
        static Texture2D previewTex, previewEmis;
        static Material previewMat;
        static Task<Painted> previewJob;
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
                previewTex = NewTex(Size, "SuitTailor_preview");
                previewEmis = NewTex(EmisSize, "SuitTailor_preview_glow");
                previewMat = new Material(template) { name = "SuitTailor preview" };
                SetAlbedo(previewMat, previewTex);
            }
            var res = job.Result;
            Upload(previewTex, res.Albedo, Size, false);
            if (res.Emis != null) { Upload(previewEmis, res.Emis, EmisSize, false); SetGlow(previewMat, previewEmis); }
            else SetGlow(previewMat, null);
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
                var res = e.Work.Result;
                var tex = NewTex(Size, "SuitTailor_" + kv.Key.Substring(0, Math.Min(8, kv.Key.Length)));
                Upload(tex, res.Albedo, Size, true);
                var m = new Material(template) { name = "SuitTailor suit" };
                SetAlbedo(m, tex);
                if (res.Emis != null)
                {
                    var emis = NewTex(EmisSize, tex.name + "_glow");
                    Upload(emis, res.Emis, EmisSize, true);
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

        /// <summary>Switches every painted suit over to the game's own suit material (drops the cache; suits repaint).</summary>
        static void UseGameTemplate(Material m)
        {
            foreach (var e in cache.Values) if (e.Mat != null) DestroyMat(e.Mat);
            cache.Clear();
            if (previewMat != null) { UnityEngine.Object.Destroy(previewMat); previewMat = null; }
            if (previewTex != null) { UnityEngine.Object.Destroy(previewTex); previewTex = null; }
            if (previewEmis != null) { UnityEngine.Object.Destroy(previewEmis); previewEmis = null; }
            template = m;
            templateIsGame = true;
            plainKeywords = glowKeywords = null;
            Plugin.Log.LogInfo($"[ST] now painting onto the game's own suit material '{m.name}' ({string.Join(" ", m.shaderKeywords)})");
        }

        static void DestroyMat(Material m)
        {
            var tex = m.HasProperty("_BaseColorMap") ? m.GetTexture("_BaseColorMap") : null;
            var emis = m.HasProperty("_EmissiveColorMap") ? m.GetTexture("_EmissiveColorMap") : null;
            UnityEngine.Object.Destroy(m);
            if (tex != null) UnityEngine.Object.Destroy(tex);
            if (emis != null) UnityEngine.Object.Destroy(emis);
        }

        static Texture2D NewTex(int size, string name) =>
            new Texture2D(size, size, TextureFormat.RGBA32, true, false) { name = name, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };

        /// <summary>Paint() works top-down; textures are bottom-up.</summary>
        static void Upload(Texture2D tex, Color32[] px, int size, bool final)
        {
            var flipped = new Color32[px.Length];
            for (int y = 0; y < size; y++) Array.Copy(px, y * size, flipped, (size - 1 - y) * size, size);
            tex.SetPixels32(flipped);
            tex.Apply(true, final);
        }

        static void SetAlbedo(Material m, Texture tex)
        {
            if (m.HasProperty("_BaseColorMap")) m.SetTexture("_BaseColorMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        }

        // The game only ships the shader variants its own materials use. The suit's keywords (double-sided, mask map,
        // normal map) plus the emission map aren't one of them: switching the emission map on makes the WHOLE suit glow
        // white (tested 2026-11-27). The same set without double-sided is one (the Woodpecker's material uses exactly
        // _DISABLE_SSR_TRANSPARENT _EMISSIVE_COLOR_MAP _MASKMAP _NORMALMAP _NORMALMAP_TANGENT_SPACE), so a glowing suit drops
        // double-sided and culls back faces like the Woodpecker does.
        static string[] plainKeywords, glowKeywords;
        static bool glowMenuNoted;

        static void SetGlow(Material m, Texture emis)
        {
            if (!m.HasProperty("_EmissiveColor")) return;
            if (plainKeywords == null)
            {
                plainKeywords = template.shaderKeywords;
                glowKeywords = plainKeywords.Where(k => k != "_DOUBLESIDED_ON").Concat(new[] { "_EMISSIVE_COLOR_MAP" }).Distinct().OrderBy(k => k).ToArray();
                Plugin.Log.LogInfo($"[ST] suit keywords: {string.Join(" ", plainKeywords)}; glowing suits use: {string.Join(" ", glowKeywords)}");
            }
            bool on = emis != null && templateIsGame;
            if (emis != null && !templateIsGame && !glowMenuNoted)
            {
                glowMenuNoted = true;
                Plugin.Log.LogInfo("[ST] glow can't show on MoreCompany's menu model until the game's suit material has been loaded (it shows in a lobby)");
            }
            m.shaderKeywords = on ? glowKeywords : plainKeywords;
            m.SetTexture("_EmissiveColorMap", on ? emis : null);
            m.SetColor("_EmissiveColor", on ? Color.white * GlowStrength : Color.black);
            if (m.HasProperty("_EmissiveColorLDR")) m.SetColor("_EmissiveColorLDR", on ? Color.white : Color.black);
            foreach (var (prop, glowValue) in new[] { ("_DoubleSidedEnable", 0f), ("_CullMode", 2f), ("_CullModeForward", 2f) })
                if (m.HasProperty(prop)) m.SetFloat(prop, on ? glowValue : template.GetFloat(prop));
        }

        static void Trim()
        {
            if (cache.Count <= MaxCached) return;
            var inUse = new HashSet<Material>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<SkinnedMeshRenderer>(true)) foreach (var m in r.sharedMaterials) if (m != null) inUse.Add(m);
            foreach (var kv in cache.Where(k => k.Value.Mat != null && !inUse.Contains(k.Value.Mat)).OrderBy(k => k.Value.Used).Take(cache.Count - MaxCached).ToList())
            {
                var m = kv.Value.Mat;
                var tex = m.HasProperty("_BaseColorMap") ? m.GetTexture("_BaseColorMap") : null;
                var emis = m.HasProperty("_EmissiveColorMap") ? m.GetTexture("_EmissiveColorMap") : null;
                UnityEngine.Object.Destroy(m);
                if (tex != null) UnityEngine.Object.Destroy(tex);
                if (emis != null) UnityEngine.Object.Destroy(emis);
                cache.Remove(kv.Key);
            }
        }

        // ------------------------------------------------------------ the painting itself (worker thread)

        static Painted Paint(Design d)
        {
            var outPx = (Color32[])basePx.Clone();
            bool glow = d.AnyGlow;
            var glowPx = glow ? new Color32[basePx.Length] : null;
            float height = upMax - upMin;
            var bp = d.Parts[Design.Backpack];
            // region -> part: 1 shirt, 2 pants, 3 straps, 4 helmet, 5 tanks, 7 tank bands, 8 air filters (straps), 9 gloves and boots
            var parts = new[] { null, d.Parts[Design.Shirt], d.PantsEffective, d.Parts[Design.Straps], d.Parts[Design.Helmet], bp, null, bp, d.Parts[Design.Straps], d.Parts[Design.Gear] };
            // per region: stripe / tile size and texture (looked up once; a missing texture draws colour 1)
            var size = new float[Regions];
            var texs = new Textures.Tex[Regions];
            for (int r = 1; r < Regions; r++)
            {
                if (parts[r] == null) continue;
                size[r] = height / Math.Max(2, (int)parts[r].Count);
                if (parts[r].Pattern == Pattern.Texture) texs[r] = Textures.Get(parts[r].Tex);
            }
            for (int i = 0; i < region.Length; i++)
            {
                int r = region[i];
                if (r == 0 || r >= Regions) continue;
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
                    if (glow && d.VisorGlow > 0) glowPx[i] = Scale(d.Visor, d.VisorGlow * a);
                    continue;
                }
                shade = Clamp(shade, 0.6f, 1.35f);
                var p = parts[r];
                float u = upMin + qUp[k] / 65535f * height;
                float s = sideMin + qSide[k] / 65535f * (sideMax - sideMin);
                float w = size[r];
                Color32 c;
                switch (p.Pattern)
                {
                    case Pattern.Vertical: c = Odd(s / w) ? p.B : p.A; break;
                    case Pattern.Horizontal: c = Odd(u / w) ? p.B : p.A; break;
                    case Pattern.DiagonalL: c = Odd((u + s) * 0.7071f / w) ? p.B : p.A; break;
                    case Pattern.DiagonalR: c = Odd((u - s) * 0.7071f / w) ? p.B : p.A; break;
                    case Pattern.Checker: c = (Floor(u / w) + Floor(s / w)) % 2 != 0 ? p.B : p.A; break;
                    case Pattern.TwoTone: c = r == 7 ? p.B : p.A; break;   // backpack: tanks / the bands round them
                    case Pattern.Rainbow: c = Rainbow((u - upMin + s - sideMin) / height * 2f); break;
                    case Pattern.Texture:
                        var t = texs[r];
                        c = t == null ? p.A : Lerp(p.B, p.A, Textures.Sample(t, s / w, u / w));   // white = colour 1, black = colour 2
                        break;
                    default: c = p.A; break;
                }
                outPx[i] = new Color32(B(c.r * shade), B(c.g * shade), B(c.b * shade), 255);
                if (glow && p.Glow > 0) glowPx[i] = Scale(c, p.Glow);
            }
            return new Painted { Albedo = outPx, Emis = glow ? Shrink(glowPx) : null };
        }

        static Color32 Lerp(Color32 a, Color32 b, float t) =>
            new Color32(B(a.r + (b.r - a.r) * t), B(a.g + (b.g - a.g) * t), B(a.b + (b.b - a.b) * t), 255);

        static Color32 Scale(Color32 c, float k) => new Color32(B(c.r * k), B(c.g * k), B(c.b * k), 255);

        /// <summary>Size x Size -> EmisSize x EmisSize, averaging blocks.</summary>
        static Color32[] Shrink(Color32[] px)
        {
            int f = Size / EmisSize;
            var o = new Color32[EmisSize * EmisSize];
            for (int y = 0; y < EmisSize; y++)
                for (int x = 0; x < EmisSize; x++)
                {
                    int r = 0, g = 0, b = 0;
                    for (int dy = 0; dy < f; dy++)
                        for (int dx = 0; dx < f; dx++)
                        {
                            var c = px[(y * f + dy) * Size + x * f + dx];
                            r += c.r; g += c.g; b += c.b;
                        }
                    int n = f * f;
                    o[y * EmisSize + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
                }
            return o;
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
