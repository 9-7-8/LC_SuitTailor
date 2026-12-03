namespace SuitTailor
{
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
