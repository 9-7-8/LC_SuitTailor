using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace SuitTailor
{
    internal enum Pattern : byte { Solid = 0, Vertical = 1, Horizontal = 2, DiagonalL = 3, DiagonalR = 4, Checker = 5, TwoTone = 6, Rainbow = 7, Texture = 8 }

    /// <summary>One part of the suit: a pattern, its two colours (B is only used by patterns), how much it glows,
    /// how big its stripes / tiles are and, for the Texture pattern, which texture.</summary>
    internal class Part
    {
        public Pattern Pattern;
        public Color32 A, B;
        public float Glow;            // 0..1
        public byte Count = 28;       // stripes or tiles per body height
        public string Tex = "";       // texture file name without .png (Pattern.Texture)
        public Part Clone() => new Part { Pattern = Pattern, A = A, B = B, Glow = Glow, Count = Count, Tex = Tex };
    }

    /// <summary>A suit design. Everything a design is fits in a short share code, which is also how it is saved and
    /// sent to other players.</summary>
    internal class Design
    {
        public const string Prefix = "ST1-";
        public const int MaxName = 24;
        public const int PartCount = 6;
        // shirt, pants, straps (also the mask's air filters), helmet, backpack (tanks / bands), gloves and boots
        public const int Shirt = 0, Pants = 1, Straps = 2, Helmet = 3, Backpack = 4, Gear = 5;

        public string Name = "New suit";
        public Part[] Parts = new Part[PartCount];
        public bool PantsMatch = true;               // pants use the shirt's part
        public Color32 Visor = new Color32(130, 150, 190, 255);
        public float VisorAlpha;                     // 0 = the normal visor; up to 1 = fully the visor colour
        public float VisorGlow;

        public Part PantsEffective => PantsMatch ? Parts[Shirt] : Parts[Pants];
        public bool AnyGlow
        {
            get
            {
                if (VisorGlow > 0 && VisorAlpha > 0) return true;
                for (int i = 0; i < PartCount; i++) if (i != Pants || !PantsMatch) if (Parts[i].Glow > 0) return true;
                return false;
            }
        }

        public static Design Default()
        {
            var d = new Design { Name = "New suit" };
            d.Parts[Shirt] = new Part { A = Hex("#e8661c"), B = Hex("#f2f2f2") };          // vanilla-ish orange
            d.Parts[Pants] = new Part { A = Hex("#e8661c"), B = Hex("#f2f2f2") };
            d.Parts[Straps] = new Part { A = Hex("#3a1010"), B = Hex("#d8d8d8") };         // dark red straps
            d.Parts[Helmet] = new Part { A = Hex("#5a5148"), B = Hex("#d8d8d8") };         // brown-grey helmet
            d.Parts[Backpack] = new Part { Pattern = Pattern.TwoTone, A = Hex("#e8e27a"), B = Hex("#9a9ca0") };  // yellow tanks, grey bands
            d.Parts[Gear] = new Part { A = Hex("#3a1010"), B = Hex("#d8d8d8") };           // gloves and boots match the straps
            return d;
        }

        public Design Clone()
        {
            var d = new Design { Name = Name, PantsMatch = PantsMatch, Visor = Visor, VisorAlpha = VisorAlpha, VisorGlow = VisorGlow };
            for (int i = 0; i < PartCount; i++) d.Parts[i] = Parts[i].Clone();
            return d;
        }

        // ------------------------------------------------------------ share codes
        // ST1-<base64url> of:
        //   version 3: 3, flags, 6 x (pattern, rgb A, rgb B, glow, count, texture name length, texture name), visor rgb,
        //              alpha, glow, name length, name (utf8)
        //   version 2: 2, flags, stripe count, 6 x (pattern, rgb A, rgb B, glow), visor rgb, alpha, glow, name
        //   version 1 (0.1.0): 1, flags, stripe count, 5 x (pattern, rgb A, rgb B), visor rgb, alpha, name

        public string ToCode() => Prefix + B64(ToBytes(true));

        /// <summary>The look only (no name): two designs that look the same share a texture.</summary>
        public string LookKey() => B64(ToBytes(false));

        static byte Byte01(float x) => (byte)Mathf.RoundToInt(Mathf.Clamp01(x) * 255f);

        byte[] ToBytes(bool withName)
        {
            var ms = new MemoryStream();
            ms.WriteByte(3);
            ms.WriteByte((byte)(PantsMatch ? 1 : 0));
            foreach (var p in Parts)
            {
                ms.WriteByte((byte)p.Pattern);
                ms.WriteByte(p.A.r); ms.WriteByte(p.A.g); ms.WriteByte(p.A.b);
                ms.WriteByte(p.B.r); ms.WriteByte(p.B.g); ms.WriteByte(p.B.b);
                ms.WriteByte(Byte01(p.Glow));
                ms.WriteByte(p.Count);
                var tex = p.Pattern == Pattern.Texture ? Encoding.UTF8.GetBytes(ClipTex(p.Tex)) : new byte[0];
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
                if (ver < 1 || ver > 3) return false;
                int parts = ver == 1 ? 5 : 6;
                bool glow = ver >= 2;
                var x = new Design { PantsMatch = (b[i++] & 1) != 0 };
                byte count = ver < 3 ? b[i++] : (byte)28;   // older codes: one stripe size for the whole suit
                for (int p = 0; p < parts; p++)
                {
                    var pat = b[i++];
                    var part = new Part
                    {
                        Pattern = pat <= (byte)Pattern.Texture ? (Pattern)pat : Pattern.Solid,
                        A = new Color32(b[i++], b[i++], b[i++], 255),
                        B = new Color32(b[i++], b[i++], b[i++], 255),
                        Count = count
                    };
                    if (glow) part.Glow = b[i++] / 255f;
                    if (ver >= 3)
                    {
                        part.Count = b[i++];
                        int tl = b[i++];
                        part.Tex = tl > 0 ? ClipTex(Encoding.UTF8.GetString(b, i, tl)) : "";
                        i += tl;
                    }
                    if (part.Count < 2) part.Count = 2;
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
            catch { return false; }
        }

        /// <summary>Texture names are file names: no folders, at most 32 characters.</summary>
        public static string ClipTex(string s)
        {
            s = (s ?? "").Replace('\\', '/');
            s = s.Substring(s.LastIndexOf('/') + 1);
            if (s.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) s = s.Substring(0, s.Length - 4);
            return s.Length > 32 ? s.Substring(0, 32) : s;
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

        // ------------------------------------------------------------ colours

        public static Color32 Hex(string hx)
        {
            if (ColorUtility.TryParseHtmlString(hx.StartsWith("#") ? hx : "#" + hx, out var c)) return c;
            return new Color32(255, 0, 255, 255);
        }

        public static string ToHex(Color32 c) => $"#{c.r:X2}{c.g:X2}{c.b:X2}";

        /// <summary>Builds a design from the presets file's JSON form.</summary>
        public static Design FromPreset(PresetJson p)
        {
            var d = new Design { Name = p.name, PantsMatch = p.pantsMatch, Visor = Hex(p.visor), VisorAlpha = p.visorAlpha };
            var parts = new[] { p.shirt, p.pants, p.straps, p.helmet, p.backpack, p.gear ?? p.straps };
            for (int i = 0; i < PartCount; i++)
                d.Parts[i] = new Part { Pattern = (Pattern)parts[i].pattern, A = Hex(parts[i].a), B = Hex(parts[i].b) };
            return d;
        }
    }

#pragma warning disable CS0649   // filled in by the JSON reader
    internal class PresetPartJson { public int pattern; public string a, b; }
    internal class PresetJson
    {
        public string name, visor;
        public float visorAlpha;
        public bool pantsMatch;
        public PresetPartJson shirt, pants, straps, helmet, backpack, gear;
    }
#pragma warning restore CS0649
}
