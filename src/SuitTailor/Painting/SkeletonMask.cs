using System;
using System.IO;
using System.IO.Compression;

namespace SuitTailor
{
    /// <summary>The Skeleton pattern's bone mask: the embedded skeleton.bin (built by tools/make_skeleton.py from More
    /// Suits' skeleton suit, MIT licence, x753). One byte per texel, laid out like regions.bin: 0 = suit, 255 = bone.
    /// Bones are drawn on the shirt (ribs, spine, arms), pants (pelvis, legs) and gloves and boots (hands).
    /// Read the first time a design with the Skeleton pattern is painted (1 MB that most lobbies never need).</summary>
    internal static class SkeletonMask
    {
        static byte[] bone;
        static bool read;
        static readonly object gate = new object();

        /// <summary>The mask, or null if it couldn't be read. Safe to ask for from the paint worker threads.</summary>
        public static byte[] Bone
        {
            get
            {
                if (read) return bone;
                lock (gate)
                {
                    if (!read) { bone = Read(); read = true; }
                    return bone;
                }
            }
        }

        /// <summary>Whether a design part (Design.Shirt etc.) has bones to show.</summary>
        public static bool HasBones(int part) => part == Design.Shirt || part == Design.Pants || part == Design.Gear;

        static byte[] Read()
        {
            try
            {
                using (var s = typeof(SkeletonMask).Assembly.GetManifestResourceStream("SuitTailor.skeleton.bin"))
                using (var gz = new GZipStream(s, CompressionMode.Decompress))
                using (var ms = new MemoryStream())
                {
                    gz.CopyTo(ms);
                    var b = ms.ToArray();
                    // "STK1", size (2 bytes), size x size mask bytes
                    if (b[0] != 'S' || b[1] != 'T' || b[2] != 'K' || b[3] != '1') throw new Exception("bad header");
                    int size = BitConverter.ToUInt16(b, 4);
                    if (size != RegionMap.Size) throw new Exception($"size {size}, expected {RegionMap.Size}");
                    var mask = new byte[size * size];
                    Buffer.BlockCopy(b, 6, mask, 0, mask.Length);
                    return mask;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"[ST] skeleton.bin couldn't be read ({e.Message}); the Skeleton pattern draws colour 1");
                return null;
            }
        }
    }
}
