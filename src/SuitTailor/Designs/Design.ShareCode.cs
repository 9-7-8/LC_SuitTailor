using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace SuitTailor
{
    // Share codes: how a design is saved, sent to other players and copied between friends.
    internal partial class Design
    {
        // ST1-<base64url> of:
        //   version 3: 3, flags, 6 x (pattern, rgb A, rgb B, glow, count, texture name length, texture name), visor rgb,
        //              alpha, glow, name length, name (utf8)
        //   version 2: 2, flags, stripe count, 6 x (pattern, rgb A, rgb B, glow), visor rgb, alpha, glow, name
        //   version 1 (0.1.0): 1, flags, stripe count, 5 x (pattern, rgb A, rgb B), visor rgb, alpha, name

        const byte CodeVersion = 3;        // the layout ToBytes writes
        const int PatternBits = 0x3F;      // a part's first byte: the pattern in the low six bits,
        const int GlowOnShift = 6;         //   which colour glows (GlowOn) in the top two
        const int MaxTexName = 32;

        public string ToCode() => Prefix + B64(ToBytes(true));

        /// <summary>The look only (no name): two designs that look the same share a texture.</summary>
        public string LookKey() => B64(ToBytes(false));

        /// <summary>The share code to send to other players: custom textures named by their shared id (TexShare), never by
        /// their file name. Main thread.</summary>
        public string NetCode()
        {
            var d = Clone();
            foreach (var p in d.Parts) if (p != null && p.Pattern == Pattern.Texture) p.Tex = TexShare.NetName(p.Tex);
            return d.ToCode();
        }

        static byte Byte01(float x) => (byte)Mathf.RoundToInt(Mathf.Clamp01(x) * 255f);

        byte[] ToBytes(bool withName)
        {
            var ms = new MemoryStream();
            ms.WriteByte(CodeVersion);
            ms.WriteByte((byte)(PantsMatch ? 1 : 0));
            foreach (var p in Parts)
            {
                ms.WriteByte((byte)((byte)p.Pattern | ((byte)p.GlowOn << GlowOnShift)));
                ms.WriteByte(p.A.r); ms.WriteByte(p.A.g); ms.WriteByte(p.A.b);
                ms.WriteByte(p.B.r); ms.WriteByte(p.B.g); ms.WriteByte(p.B.b);
                ms.WriteByte(Byte01(p.Glow));
                ms.WriteByte(p.Count);
                var tex = p.Pattern == Pattern.Texture ? Encoding.UTF8.GetBytes(ClipTex(p.Tex)) : Array.Empty<byte>();
                ms.WriteByte((byte)tex.Length); ms.Write(tex, 0, tex.Length);
            }
            ms.WriteByte(Visor.r); ms.WriteByte(Visor.g); ms.WriteByte(Visor.b);
            ms.WriteByte(Byte01(VisorAlpha));
            ms.WriteByte(Byte01(VisorGlow));
            if (withName)
            {
                var name = Encoding.UTF8.GetBytes(Clip(Name ?? ""));
                ms.WriteByte((byte)name.Length); ms.Write(name, 0, name.Length);
            }
            return ms.ToArray();
        }

        public static bool TryParse(string code, out Design d)
        {
            d = null;
            if (string.IsNullOrWhiteSpace(code)) return false;
            code = code.Trim();
            if (code.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) code = code.Substring(Prefix.Length);
            try
            {
                var b = UnB64(code);
                int i = 0;
                int ver = b[i++];
                if (ver < 1 || ver > CodeVersion) return false;
                int parts = ver == 1 ? 5 : 6;
                bool glow = ver >= 2;
                var x = new Design { PantsMatch = (b[i++] & 1) != 0 };
                byte count = ver < 3 ? b[i++] : Part.DefaultCount;   // older codes: one stripe size for the whole suit
                for (int p = 0; p < parts; p++)
                {
                    var raw = b[i++];
                    var pat = (byte)(raw & PatternBits);
                    var part = new Part
                    {
                        Pattern = pat <= (byte)Pattern.Skeleton ? (Pattern)pat : Pattern.Solid,   // a newer pattern this version lacks: solid colour 1
                        A = new Color32(b[i++], b[i++], b[i++], 255),
                        B = new Color32(b[i++], b[i++], b[i++], 255),
                        Count = count,
                        GlowOn = (GlowOn)(raw >> GlowOnShift)   // 0..3, all known
                    };
                    if (glow) part.Glow = b[i++] / 255f;
                    if (ver >= 3)
                    {
                        part.Count = b[i++];
                        int tl = b[i++];
                        part.Tex = tl > 0 ? ClipTex(Encoding.UTF8.GetString(b, i, tl)) : "";
                        i += tl;
                    }
                    if (part.Count < Part.MinCount) part.Count = Part.MinCount;
                    x.Parts[p] = part;
                }
                if (parts < PartCount) x.Parts[Gear] = x.Parts[Straps].Clone();   // older codes: gloves and boots match the straps
                x.Visor = new Color32(b[i++], b[i++], b[i++], 255);
                x.VisorAlpha = b[i++] / 255f;
                if (glow) x.VisorGlow = b[i++] / 255f;
                x.Name = "Shared suit";
                if (i < b.Length)
                {
                    int n = b[i++];
                    if (n > 0 && i + n <= b.Length) x.Name = Clip(Encoding.UTF8.GetString(b, i, n));
                }
                d = x;
                return true;
            }
            catch { return false; }   // not a share code (bad base64, or cut short): the caller is told so
        }

        /// <summary>Texture names are file names: no folders, at most 32 characters.</summary>
        public static string ClipTex(string s)
        {
            s = (s ?? "").Replace('\\', '/');
            s = s.Substring(s.LastIndexOf('/') + 1);
            if (s.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) s = s.Substring(0, s.Length - 4);
            return s.Length > MaxTexName ? s.Substring(0, MaxTexName) : s;
        }

        static string Clip(string s)
        {
            s = s.Replace("\n", " ").Replace("\r", " ").Trim();
            while (Encoding.UTF8.GetByteCount(s) > MaxName * 2 || s.Length > MaxName) s = s.Substring(0, s.Length - 1);
            return s;
        }

        static string B64(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        static byte[] UnB64(string s)
        {
            s = s.Replace('-', '+').Replace('_', '/').Replace(" ", "");
            switch (s.Length % 4) { case 2: s += "=="; break; case 3: s += "="; break; }
            return Convert.FromBase64String(s);
        }
    }
}
