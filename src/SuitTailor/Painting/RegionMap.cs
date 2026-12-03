using System;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace SuitTailor
{
    /// <summary>The embedded regions.bin (built by tools/bake_regions.py): which part of the suit each texel of the
    /// 1024x1024 suit texture belongs to, and where on the body it sits (so stripes run straight round the body).
    /// Loaded once at start-up; read-only after that, so the paint worker threads can share it.</summary>
    internal static class RegionMap
    {
        public const int Size = 1024;
        public const int Count = 10;   // region numbers 0..9; 0 = not painted (see tools/bake_regions.py)

        /// <summary>Region of each texel, top-down.</summary>
        public static byte[] Region;
        /// <summary>Body coordinates of each painted texel (up the body, round it), quantised to 0..65535.</summary>
        public static ushort[] QUp, QSide;
        /// <summary>Texel -> index into QUp/QSide (-1 if the texel isn't painted).</summary>
        public static int[] CoordIndex;
        public static float UpMin, UpMax, SideMin, SideMax;

        public static void Load()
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
                UpMin = BitConverter.ToSingle(b, 6); UpMax = BitConverter.ToSingle(b, 10);
                SideMin = BitConverter.ToSingle(b, 14); SideMax = BitConverter.ToSingle(b, 18);
                Region = new byte[Size * Size];
                Buffer.BlockCopy(b, 22, Region, 0, Region.Length);
                int n = Region.Count(r => r != 0), off = 22 + Region.Length;
                QUp = new ushort[n]; QSide = new ushort[n];
                CoordIndex = new int[Region.Length];
                int k = 0;
                for (int i = 0; i < Region.Length; i++)
                {
                    if (Region[i] == 0) { CoordIndex[i] = -1; continue; }
                    CoordIndex[i] = k;
                    QUp[k] = BitConverter.ToUInt16(b, off + k * 4);
                    QSide[k] = BitConverter.ToUInt16(b, off + k * 4 + 2);
                    k++;
                }
                Plugin.Log.LogInfo($"[ST] regions loaded: {n} painted texels, body height {UpMax - UpMin:0.00}");
            }
        }
    }
}
