using System;
using System.IO;
using System.IO.Compression;

namespace SuitTailor
{
    /// <summary>The Skeleton pattern's bone mask: the embedded skeleton.bin (built by tools/make_skeleton.py from More
    /// Suits' skeleton suit, MIT licence, x753). One byte per texel, laid out like regions.bin: 0 = suit, 255 = bone.
    /// Bones are drawn on the shirt (ribs, spine, arms), pants (pelvis, legs) and gloves and boots (hands).</summary>
    internal static class SkeletonMask
    {
        public static byte[] Bone;

        /// <summary>Whether a design part (Design.Shirt etc.) has bones to show.</summary>
        public static bool HasBones(int part) => part == Design.Shirt || part == Design.Pants || part == Design.Gear;

        public static void Load()
        {
            try
            {
                using (var s = typeof(SkeletonMask).Assembly.GetManifestResourceStream("SuitTailor.skeleton.bin"))
                using (var gz = new GZipStream(s, CompressionMode.Decompress))
                using (var ms = new MemoryStream())
                {
                    gz.CopyTo(ms);
                    var b = ms.ToArray();
                    if (b[0] != 'S' || b[1] != 'T' || b[2] != 'K' || b[3] != '1') throw new Exception("bad header");
                    int size = BitConverter.ToUInt16(b, 4);
                    if (size != RegionMap.Size) throw new Exception($"size {size}, expected {RegionMap.Size}");
                    Bone = new byte[size * size];
                    Buffer.BlockCopy(b, 6, Bone, 0, Bone.Length);
                }
            }
            catch (Exception e) { Bone = null; Plugin.Log.LogError($"[ST] skeleton.bin couldn't be read ({e.Message}); the Skeleton pattern draws colour 1"); }
        }
    }
}
