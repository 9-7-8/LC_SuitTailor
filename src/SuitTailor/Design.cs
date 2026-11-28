using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace SuitTailor
{
    internal enum Pattern : byte { Solid = 0, Vertical = 1, Horizontal = 2, DiagonalL = 3, DiagonalR = 4, Checker = 5, TwoTone = 6, Rainbow = 7 }

    /// <summary>One part of the suit: a pattern and its two colours (B is only used by patterns).</summary>
    internal class Part
    {
        public Pattern Pattern;
        public Color32 A, B;
        public Part Clone() => new Part { Pattern = Pattern, A = A, B = B };
    }

    /// <summary>A suit design. Everything a design is fits in a short share code, which is also how it is saved and
    /// sent to other players.</summary>
    internal class Design
    {
        public const string Prefix = "ST1-";
        public const int MaxName = 24;
        public const int PartCount = 5;
        public static readonly string[] PartNames = { "Shirt", "Pants", "Straps", "Helmet", "Backpack" };

        public string Name = "New suit";
        public Part[] Parts = new Part[PartCount];   // shirt, pants, straps, helmet, backpack
        public bool PantsMatch = true;               // pants use the shirt's part
        public Color32 Visor = new Color32(130, 150, 190, 255);
        public float VisorAlpha;                     // 0 = the normal visor; up to 1 = fully the visor colour
        public byte StripeCount = 28;                // stripes / checks per body height

        public Part Shirt => Parts[0];
        public Part PantsEffective => PantsMatch ? Parts[0] : Parts[1];

        public static Design Default()
        {
            var d = new Design { Name = "New suit" };
            d.Parts[0] = new Part { A = Hex("#e8661c"), B = Hex("#f2f2f2") };          // vanilla-ish orange
            d.Parts[1] = new Part { A = Hex("#e8661c"), B = Hex("#f2f2f2") };
            d.Parts[2] = new Part { A = Hex("#3a1010"), B = Hex("#d8d8d8") };          // dark red straps
            d.Parts[3] = new Part { A = Hex("#5a5148"), B = Hex("#d8d8d8") };          // brown-grey helmet
            d.Parts[4] = new Part { Pattern = Pattern.TwoTone, A = Hex("#e8e27a"), B = Hex("#2a2a2e") };
            return d;
        }

        public Design Clone()
        {
            var d = new Design { Name = Name, PantsMatch = PantsMatch, Visor = Visor, VisorAlpha = VisorAlpha, StripeCount = StripeCount };
            for (int i = 0; i < PartCount; i++) d.Parts[i] = Parts[i].Clone();
            return d;
        }

        // ------------------------------------------------------------ share codes
        // ST1-<base64url>: version, flags, stripe count, 5 x (pattern, rgb A, rgb B), visor rgb + alpha, name (utf8)

        public string ToCode() => Prefix + B64(ToBytes(true));

        /// <summary>The look only (no name): two designs that look the same share a texture.</summary>
        public string LookKey() => B64(ToBytes(false));

        byte[] ToBytes(bool withName)
        {
            var ms = new MemoryStream();
            ms.WriteByte(1);
            ms.WriteByte((byte)(PantsMatch ? 1 : 0));
            ms.WriteByte(StripeCount);
            foreach (var p in Parts)
            {
                ms.WriteByte((byte)p.Pattern);
                ms.WriteByte(p.A.r); ms.WriteByte(p.A.g); ms.WriteByte(p.A.b);
                ms.WriteByte(p.B.r); ms.WriteByte(p.B.g); ms.WriteByte(p.B.b);
            }
            ms.WriteByte(Visor.r); ms.WriteByte(Visor.g); ms.WriteByte(Visor.b);
            ms.WriteByte((byte)Mathf.RoundToInt(Mathf.Clamp01(VisorAlpha) * 255f));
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
                if (b.Length < 3 + PartCount * 7 + 4 || b[i++] != 1) return false;
                var x = new Design { PantsMatch = (b[i++] & 1) != 0, StripeCount = b[i++] };
                if (x.StripeCount < 4) x.StripeCount = 4;
                for (int p = 0; p < PartCount; p++)
                {
                    var pat = b[i++];
                    x.Parts[p] = new Part
                    {
                        Pattern = pat <= (byte)Pattern.Rainbow ? (Pattern)pat : Pattern.Solid,
                        A = new Color32(b[i++], b[i++], b[i++], 255),
                        B = new Color32(b[i++], b[i++], b[i++], 255)
                    };
                }
                x.Visor = new Color32(b[i++], b[i++], b[i++], 255);
                x.VisorAlpha = b[i++] / 255f;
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
            var parts = new[] { p.shirt, p.pants, p.straps, p.helmet, p.backpack };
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
        public PresetPartJson shirt, pants, straps, helmet, backpack;
    }
#pragma warning restore CS0649
}
