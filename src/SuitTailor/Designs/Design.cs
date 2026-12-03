using UnityEngine;

namespace SuitTailor
{
    /// <summary>A suit design. Everything a design is fits in a short share code, which is also how it is saved and
    /// sent to other players.</summary>
    internal partial class Design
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
}
