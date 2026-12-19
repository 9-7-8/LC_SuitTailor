using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>The player's own saved designs plus the built-in presets (kept apart: presets can be worn or copied,
    /// never changed). Saved next to the game's own save files, so they survive new saves, other mod profiles and
    /// reinstalls of the mod.</summary>
    internal static class Library
    {
        class SaveFile { public List<string> designs = new List<string>(); public string worn; public bool lastPresets; public string lastName; public string lastShared; }

        /// <summary>The suit last picked in the Suits tab (folder and name), so the tab reopens on it.</summary>
        public static bool LastPresets;
        public static string LastName;

        /// <summary>The share code of the shared suit last put on, or null if the last suit was another kind.</summary>
        public static string LastShared { get; private set; }

        public static readonly List<Design> Mine = new List<Design>();
        public static readonly List<Design> Presets = new List<Design>();

        /// <summary>The design this player wears when they put on the Tailored Suit.</summary>
        public static Design Worn { get; private set; }
        public static event Action WornChanged;
        /// <summary>After every save (the saved designs may have changed).</summary>
        public static event Action MineChanged;

        static string Dir => Path.Combine(Application.persistentDataPath, "SuitTailor");
        static string FilePath => Path.Combine(Dir, "designs.json");

        public static void Load()
        {
            Presets.Clear();
            try
            {
                using (var s = typeof(Library).Assembly.GetManifestResourceStream("SuitTailor.presets.json"))
                using (var r = new StreamReader(s))
                    foreach (var p in JsonConvert.DeserializeObject<List<PresetJson>>(r.ReadToEnd()))
                        Presets.Add(Design.FromPreset(p));
            }
            catch (Exception e) { Plugin.Log.LogError($"Couldn't read the presets: {e}"); }

            Mine.Clear();
            Worn = null;
            try
            {
                if (File.Exists(FilePath))
                {
                    var f = JsonConvert.DeserializeObject<SaveFile>(File.ReadAllText(FilePath)) ?? new SaveFile();
                    foreach (var c in f.designs) if (Design.TryParse(c, out var d)) Mine.Add(d);
                    if (Design.TryParse(f.worn, out var w)) Worn = w;
                    LastPresets = f.lastPresets; LastName = f.lastName;
                    LastShared = f.lastShared;
                }
            }
            catch (Exception e) { Plugin.Log.LogError($"Couldn't read {FilePath}: {e.Message}"); }
            if (Worn == null) Worn = Mine.Count > 0 ? Mine[0].Clone() : Design.Default();
            Plugin.Log.LogInfo($"[ST] loaded {Mine.Count} saved designs, {Presets.Count} presets; wearing '{Worn.Name}'");
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                var f = new SaveFile { worn = Worn?.ToCode(), lastPresets = LastPresets, lastName = LastName, lastShared = LastShared };
                foreach (var d in Mine) f.designs.Add(d.ToCode());
                var tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonConvert.SerializeObject(f, Formatting.Indented));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e) { Plugin.Log.LogError($"Couldn't save designs: {e.Message}"); }
            MineChanged?.Invoke();
        }

        public static void Wear(Design d)
        {
            Worn = d.Clone();
            Save();
            Plugin.Log.LogInfo($"[ST] wearing '{Worn.Name}' {Worn.ToCode()}");
            WornChanged?.Invoke();
        }

        public static void RememberShared(string code)
        {
            if (LastShared == code) return;
            LastShared = code;
#if DEBUG
            if (SharedSuits.ExtraForTest != null) return;   // self-test: both copies share the real designs.json
#endif
            Save();
        }

#if DEBUG
        /// <summary>Self-test only: wear a design without saving it (both test copies share the real designs.json).</summary>
        internal static void WearForTest(Design d)
        {
            Worn = d.Clone();
            WornChanged?.Invoke();
        }

#endif
        /// <summary>A name not already used in "my suits".</summary>
        public static string FreeName(string want)
        {
            want = string.IsNullOrWhiteSpace(want) ? "New suit" : want.Trim();
            if (want.Length > Design.MaxName) want = want.Substring(0, Design.MaxName);
            if (!Mine.Exists(d => d.Name == want)) return want;
            for (int i = 2; ; i++)
            {
                var n = $"{want} {i}";
                if (n.Length > Design.MaxName) n = want.Substring(0, Design.MaxName - 3) + $" {i}";
                if (!Mine.Exists(d => d.Name == n)) return n;
            }
        }
    }
}
