using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>Tiling textures for the Texture pattern: black-and-white PNGs in a folder players can add to. White
    /// takes the part's colour 1, black colour 2, greys blend; transparent counts as black. The folder sits next to the
    /// saved designs (…/LocalLow/ZeekerssRBLX/Lethal Company/SuitTailor/textures) and starts with a heart and a star.</summary>
    internal static class Textures
    {
        internal class Tex { public string Name; public int W, H; public byte[] Grey; public DateTime Stamp; public bool Stock; }

        const int MaxSide = 1024;
        static readonly Dictionary<string, Tex> loaded = new Dictionary<string, Tex>(StringComparer.OrdinalIgnoreCase);
        static readonly string[] Examples = { "heart", "star" };

        public static string Folder => Path.Combine(Application.persistentDataPath, "SuitTailor", "textures");

        /// <summary>Names (without .png) of the textures in the folder, sorted.</summary>
        public static List<string> Names { get { lock (loaded) return loaded.Keys.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList(); } }

        /// <summary>The folder's textures changed (one added, edited or removed). Main thread.</summary>
        public static event Action Changed;

        /// <summary>The texture, or null if this player doesn't have it (the part is then drawn in colour 1). A name that is
        /// a shared texture's id ("~…", see TexShare) is looked up among the textures shared in the lobby. Any thread.</summary>
        public static Tex Get(string name)
        {
            if (TexShare.IsId(name)) return TexShare.Resolve(name);
            lock (loaded) return name != null && loaded.TryGetValue(name, out var t) ? t : null;
        }

        /// <summary>Creates the folder with the examples the first time, then (re)loads every PNG in it. Main thread.</summary>
        public static void Refresh()
        {
            try
            {
                if (!Directory.Exists(Folder))
                {
                    Directory.CreateDirectory(Folder);
                    foreach (var ex in Examples)
                        using (var s = typeof(Textures).Assembly.GetManifestResourceStream($"SuitTailor.textures.{ex}.png"))
                        using (var f = File.Create(Path.Combine(Folder, ex + ".png")))
                            s.CopyTo(f);
                    Plugin.Log.LogInfo($"[ST] made the textures folder with examples: {Folder}");
                }
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                bool changed = false;
                foreach (var file in Directory.GetFiles(Folder, "*.png"))
                {
                    var name = Design.ClipTex(file);
                    if (name.Length == 0 || !seen.Add(name)) continue;
                    var stamp = File.GetLastWriteTimeUtc(file);
                    var old = Get(name);
                    if (old != null && old.Stamp == stamp) continue;
                    var t = Load(file, name, stamp);
                    if (t != null) { lock (loaded) loaded[name] = t; changed = true; }
                }
                lock (loaded) foreach (var gone in loaded.Keys.Where(k => !seen.Contains(k)).ToList()) { loaded.Remove(gone); changed = true; }
                if (changed) Changed?.Invoke();
            }
            catch (Exception e) { Plugin.Log.LogError($"[ST] couldn't read the textures folder: {e.Message}"); }
        }

        static Tex Load(string file, string name, DateTime stamp)
        {
            var img = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(img, File.ReadAllBytes(file))) { Plugin.Log.LogWarning($"[ST] {file} isn't a PNG I can read"); return null; }
                if (img.width > MaxSide || img.height > MaxSide) { Plugin.Log.LogWarning($"[ST] {name}.png is {img.width}x{img.height}; textures can be at most {MaxSide}x{MaxSide}"); return null; }
                var px = img.GetPixels32();
                var grey = new byte[px.Length];
                for (int i = 0; i < px.Length; i++)
                {
                    var c = px[i];
                    grey[i] = (byte)((0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) * c.a / 255f + 0.5f);
                }
                Plugin.Log.LogInfo($"[ST] texture '{name}' {img.width}x{img.height}");
                return new Tex { Name = name, W = img.width, H = img.height, Grey = grey, Stamp = stamp, Stock = IsExample(name, file) };
            }
            catch (Exception e) { Plugin.Log.LogWarning($"[ST] couldn't load {file}: {e.Message}"); return null; }
            finally { UnityEngine.Object.Destroy(img); }
        }

        /// <summary>One of the examples that come with the mod, unchanged: shared by its name, since everyone has it.</summary>
        static bool IsExample(string name, string file)
        {
            if (!Examples.Contains(name.ToLowerInvariant())) return false;
            using (var s = typeof(Textures).Assembly.GetManifestResourceStream($"SuitTailor.textures.{name.ToLowerInvariant()}.png"))
            using (var ms = new MemoryStream())
            {
                if (s == null) return false;
                s.CopyTo(ms);
                return ms.ToArray().SequenceEqual(File.ReadAllBytes(file));
            }
        }

        /// <summary>0..1 at a point in tile space (wraps), bilinear. Safe off the main thread.</summary>
        public static float Sample(Tex t, float x, float y)
        {
            x = (x - (float)Math.Floor(x)) * t.W - 0.5f;
            y = (y - (float)Math.Floor(y)) * t.H - 0.5f;
            int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
            float fx = x - x0, fy = y - y0;
            int x1 = Wrap(x0 + 1, t.W), y1 = Wrap(y0 + 1, t.H);
            x0 = Wrap(x0, t.W); y0 = Wrap(y0, t.H);
            float a = t.Grey[y0 * t.W + x0], b = t.Grey[y0 * t.W + x1], c = t.Grey[y1 * t.W + x0], d = t.Grey[y1 * t.W + x1];
            return ((a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy) / 255f;
        }

        static int Wrap(int v, int n) => ((v % n) + n) % n;

        public static void OpenFolder()
        {
            Refresh();
            Application.OpenURL("file:///" + Folder.Replace('\\', '/'));
        }
    }
}
