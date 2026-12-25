using System;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace SuitTailor
{
    /// <summary>The embedded regions.bin (built by tools/bake_regions.py): which part of the suit each texel of the
    /// 1024x1024 suit texture belongs to, and where on the body it sits (so stripes run straight round the body).
    /// Loaded when the first suit template is set (the first lobby, or the first time the designer opens); read-only
    /// after that, so the paint worker threads can share it.</summary>
    internal static class RegionMap
    {
        public const int Size = 1024;
        public const int Count = 10;   // region numbers 0..9; 0 = not painted (see tools/bake_regions.py)

        /// <summary>Region of each texel, top-down.</summary>
        public static byte[] Region;
        /// <summary>Body coordinates of each painted texel (up the body, round it), quantised to 0..65535. One entry per
        /// texel whose region isn't 0, in texel order: walk Region and count.</summary>
        public static ushort[] QUp, QSide;
        public static float UpMin, UpMax, SideMin, SideMax;

        /// <summary>Reads regions.bin the first time it's called (main thread).</summary>
        public static void EnsureLoaded()
        {
            if (Region != null) return;
            using (var s = typeof(Painter).Assembly.GetManifestResourceStream("SuitTailor.regions.bin"))
            using (var gz = new GZipStream(s, CompressionMode.Decompress))
            using (var ms = new MemoryStream())
            {
                gz.CopyTo(ms);
                var b = ms.ToArray();
                // "STR1", size (2 bytes), UpMin, UpMax, SideMin, SideMax (4 bytes each), size x size region bytes,
                // then (up, side) as two 2-byte numbers for each texel whose region isn't 0
                if (b[0] != 'S' || b[1] != 'T' || b[2] != 'R' || b[3] != '1') throw new Exception("regions.bin: bad header");
                int size = BitConverter.ToUInt16(b, 4);
                if (size != Size) throw new Exception($"regions.bin is {size}, expected {Size}");
                UpMin = BitConverter.ToSingle(b, 6); UpMax = BitConverter.ToSingle(b, 10);
                SideMin = BitConverter.ToSingle(b, 14); SideMax = BitConverter.ToSingle(b, 18);
                var region = new byte[Size * Size];
                Buffer.BlockCopy(b, 22, region, 0, region.Length);
                int n = region.Count(r => r != 0), off = 22 + region.Length;
                QUp = new ushort[n]; QSide = new ushort[n];
                for (int k = 0; k < n; k++)
                {
                    QUp[k] = BitConverter.ToUInt16(b, off + k * 4);
                    QSide[k] = BitConverter.ToUInt16(b, off + k * 4 + 2);
                }
                Region = region;
                Plugin.Log.LogInfo($"[ST] regions loaded: {n} painted texels, body height {UpMax - UpMin:0.00}");
            }
        }
    }
}
