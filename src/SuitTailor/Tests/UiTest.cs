using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using UnityEngine;
using UnityEngine.UI;

namespace SuitTailor
{
    /// <summary>Debug builds only. With --st-ui: on the main menu, checks Suit Tailor's own button and screen (when
    /// MoreCompany isn't installed) or the Suits tab in MoreCompany's screen (when it is), takes screenshots, writes
    /// BepInEx/SuitTailor-uitest.txt and quits. <see cref="QuickMenu"/> is the in-lobby part, run by SelfTest.</summary>
    internal class UiTest : MonoBehaviour
    {
        readonly List<string> lines = new List<string>();
        int pass, fail;
        static string Out => Path.Combine(Paths.BepInExRootPath, "SuitTailor-uitest.txt");

        public static void Start(GameObject host)
        {
            if (!Environment.GetCommandLineArgs().Contains("--st-ui")) return;
            File.WriteAllText(Out, "RUNNING\n");
            host.AddComponent<UiTest>();
        }

        void Check(string what, Func<string> problem)
        {
            string p;
            try { p = problem(); } catch (Exception e) { p = "exception: " + e.GetBaseException().Message; }
            if (p == null) { pass++; lines.Add("PASS  " + what); } else { fail++; lines.Add($"FAIL  {what}  ({p})"); }
            Plugin.Log.LogInfo("[ST-TEST] " + lines.Last());
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            float t0 = Time.realtimeSinceStartup;
            PreInitSceneScript pre = null;
            while (pre == null && Time.realtimeSinceStartup - t0 < 120f) { pre = FindObjectOfType<PreInitSceneScript>(); yield return new WaitForSecondsRealtime(0.5f); }
            if (pre != null) pre.ChooseLaunchOption(false);   // LAN: the game's first screen asks Online or LAN
            while (Time.realtimeSinceStartup - t0 < 120f && (FindObjectOfType<MenuManager>() == null || FindObjectOfType<MenuManager>().isInitScene)) yield return new WaitForSecondsRealtime(1f);
            yield return new WaitForSecondsRealtime(6f);
            // the game's LAN notice covers the menu in the pictures: close it, as its Confirm button does
            var mm = FindObjectOfType<MenuManager>();
            if (mm != null && mm.lanWarningContainer != null) mm.lanWarningContainer.SetActive(false);
            lines.Add($"NOTE  MoreCompany: {MoreCompanyUi.Present}; screen {Screen.width}x{Screen.height}");
            if (MoreCompanyUi.Present)
            {
                Check("MoreCompany: the Suits tab is in its cosmetics screen", () => Resources.FindObjectsOfTypeAll<RectTransform>().Any(r => r.name == "SuitTailorPanel") ? null : "no panel");
                Check("MoreCompany: Suit Tailor doesn't add its own button", () => !OwnMenu.Built ? null : "it did");
            }
            else
            {
                yield return Menu(this, "menu", false);
            }
            Finish();
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }

        /// <summary>The button, opening the screen, the preview, closing it. Also used in a lobby (SelfTest).</summary>
        public static IEnumerator Menu(MonoBehaviour owner, string name, bool inGame)
        {
            var t = owner as UiTest;
            Action<string, Func<string>> check = t != null ? (Action<string, Func<string>>)t.Check : SelfTest.CheckFor;
            check($"{name}: Suit Tailor's own button is showing", () => OwnMenu.Button != null && OwnMenu.Button.activeInHierarchy ? null : OwnMenu.Button == null ? "none" : "hidden");
            check($"{name}: it's in the lower right, like MoreCompany's", () =>
            {
                var rt = OwnMenu.Button.GetComponent<RectTransform>();
                var corners = new Vector3[4]; rt.GetWorldCorners(corners);
                var canvas = rt.GetComponentInParent<Canvas>().rootCanvas;
                var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                var c = RectTransformUtility.WorldToScreenPoint(cam, (corners[0] + corners[2]) / 2f);
                return c.x > Screen.width * 0.75f && c.y < Screen.height * 0.3f ? null : $"centre at {c.x:0},{c.y:0} of {Screen.width}x{Screen.height}";
            });
            yield return Shot($"SuitTailor-{name}-button.png");
            OwnMenu.Button.GetComponent<Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(3f);
            check($"{name}: clicking it opens the designer", () => OwnMenu.Screen.activeInHierarchy && OwnMenu.Screen.GetComponentsInChildren<RectTransform>().Any(r => r.name == "SuitTailorPanel" && r.gameObject.activeInHierarchy) ? null : "not open");
            check($"{name}: the button hides while it's open", () => !OwnMenu.Button.activeInHierarchy ? null : "still showing");
            check($"{name}: the preview shows the player model in the worn suit", () =>
            {
                var p = OwnMenu.Preview;
                if (p == null || p.Model == null) return "no preview model";
                var mats = p.Model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.name.StartsWith("LOD")).Select(r => r.sharedMaterial?.name).Distinct().ToList();
                if (!mats.All(m => m != null && m.StartsWith("SuitTailor"))) return "materials: " + string.Join(", ", mats);
                int lit = LitPixels(p.Texture);
                return lit > 3 ? null : $"only {lit}% of the picture isn't background";
            });
            yield return Shot($"SuitTailor-{name}-open.png");
            // the style book (lethal-company/STYLEBOOK.md): the game's 3270 terminal font in capitals, the one orange
            check($"{name}: every text is in the game's terminal font, in capitals", () =>
            {
                var bad = OwnMenu.Screen.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true).FirstOrDefault(x => x.font == null || !x.font.name.StartsWith("3270") || x.fontStyle != TMPro.FontStyles.UpperCase);
                return bad == null ? null : $"{bad.text}: {bad.font?.name}, {bad.fontStyle}";
            });
            check($"{name}: every text is the orange (black when selected, 40% when it can't be used)", () =>
            {
                var bad = OwnMenu.Screen.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true).FirstOrDefault(x => x.color != Ui.Orange && x.color != Color.black && x.color != Ui.Disabled);
                return bad == null ? null : $"{bad.text}: {bad.color}";
            });
            if (!inGame)
            {
                // the Skeleton pattern: black suit, white bones on shirt, pants, gloves and boots
                var d = Design.Default(); d.Name = "Skeleton test";
                foreach (var k in new[] { Design.Shirt, Design.Pants, Design.Gear })
                    d.Parts[k] = new Part { Pattern = Pattern.Skeleton, A = new Color32(240, 240, 235, 255), B = new Color32(20, 20, 24, 255) };
                OwnMenu.Tab.ShowForTest(d);
                yield return new WaitForSecondsRealtime(4f);
                check($"{name}: the Skeleton pattern's bone mask loaded", () => SkeletonMask.Bone != null && SkeletonMask.Bone.Any(b => b > 200) ? null : "no mask");
                check($"{name}: the preview shows white bones on the black suit", () =>
                {
                    int white = WhitePixels(OwnMenu.Preview.Texture);
                    return white > 5 ? null : $"only {white} per thousand light";
                });
                yield return Shot($"SuitTailor-{name}-skeleton.png");

                // which colour glows: bones only, then suit only
                foreach (var which in new[] { GlowOn.First, GlowOn.Second, GlowOn.Both })
                {
                    var g = d.Clone();
                    g.Parts[Design.Shirt] = new Part { Pattern = Pattern.Skeleton, A = new Color32(240, 240, 235, 255), B = new Color32(200, 40, 40, 255), Glow = 1f, GlowOn = which };
                    check($"{name}: glow on {which}: the share code keeps it", () => Design.TryParse(g.ToCode(), out var back) && back.Parts[Design.Shirt].GlowOn == which ? null : "lost");
                    check($"{name}: glow on {which}: the right colour glows", () =>
                    {
                        var emis = Painter.GlowForTest(g);
                        if (emis == null) return "nothing glows";
                        GlowMeans(emis, out float bone, out float suit);
                        bool ok = which == GlowOn.First ? bone > 40 && suit < 3 : which == GlowOn.Second ? suit > 20 && bone < 3 : bone > 40 && suit > 20;
                        return ok ? null : $"bones {bone:0}, suit {suit:0}";
                    });
                }
                var lit = d.Clone();
                foreach (var k in new[] { Design.Shirt, Design.Pants, Design.Gear }) { lit.Parts[k].Glow = 1f; lit.Parts[k].GlowOn = GlowOn.First; }
                OwnMenu.Tab.ShowForTest(lit);
                yield return new WaitForSecondsRealtime(4f);
                yield return Shot($"SuitTailor-{name}-skeleton-glow.png");
            }
            check($"{name}: unsaved edits survive switching to My suits and back to Presets", () => OwnMenu.Tab.KeepEditsForTest());
            OwnMenu.Show(false);
            yield return new WaitForSecondsRealtime(1f);
            check($"{name}: closing it brings the button back", () => !OwnMenu.Screen.activeInHierarchy && OwnMenu.Button.activeInHierarchy == (!inGame || QuickOpen()) ? null : $"screen {OwnMenu.Screen.activeInHierarchy}, button {OwnMenu.Button.activeInHierarchy}");
        }

        static bool QuickOpen() => GameNetworkManager.Instance?.localPlayerController?.quickMenuManager?.isMenuOpen == true;

        /// <summary>In a lobby without MoreCompany: the button comes and goes with the quick menu.</summary>
        public static IEnumerator QuickMenu(MonoBehaviour owner)
        {
            var q = GameNetworkManager.Instance.localPlayerController.quickMenuManager;
            SelfTest.CheckFor("quick menu closed: no suit button", () => OwnMenu.Button != null && !OwnMenu.Button.activeInHierarchy ? null : OwnMenu.Button == null ? "none built" : "showing");
            q.OpenQuickMenu();
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Menu(owner, "quick-menu", true);
            OwnMenu.Button.GetComponent<Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(1f);
            q.CloseQuickMenu();
            yield return new WaitForSecondsRealtime(1f);
            SelfTest.CheckFor("closing the quick menu closes the designer and hides the button", () => !OwnMenu.Screen.activeInHierarchy && !OwnMenu.Button.activeInHierarchy ? null : $"screen {OwnMenu.Screen.activeInHierarchy}, button {OwnMenu.Button.activeInHierarchy}");
        }

        /// <summary>How much of a render texture (in %) differs clearly from the preview's background colour.</summary>
        static int LitPixels(RenderTexture rt)
        {
            var was = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = was;
            var bg = Ui.PreviewBack;
            var px = tex.GetPixels();
            int n = px.Count(c => Mathf.Abs(c.r - bg.r) + Mathf.Abs(c.g - bg.g) + Mathf.Abs(c.b - bg.b) > 0.08f);
            File.WriteAllBytes(Path.Combine(Paths.BepInExRootPath, "SuitTailor-preview-texture.png"), tex.EncodeToPNG());
            Destroy(tex);
            return n * 100 / Math.Max(1, px.Length);
        }

        /// <summary>Mean glow brightness on shirt texels that are all bone, and on shirt texels with no bone.</summary>
        static void GlowMeans(Color32[] emis, out float bone, out float suit)
        {
            int es = Painter.EmisSizeForTest, f = RegionMap.Size / es;
            double sb = 0, ss = 0; int nb = 0, ns = 0;
            for (int i = 0; i < RegionMap.Region.Length; i++)
            {
                if (RegionMap.Region[i] != 1) continue;
                int x = i % RegionMap.Size, y = i / RegionMap.Size;
                var e = emis[(y / f) * es + x / f];
                float v = (e.r + e.g + e.b) / 3f;
                byte m = SkeletonMask.Bone[i];
                // only texels whose whole glow block is one kind (bone or not)
                bool allBone = true, noBone = true;
                for (int dy = 0; dy < f; dy++) for (int dx = 0; dx < f; dx++)
                {
                    int j = (y / f * f + dy) * RegionMap.Size + x / f * f + dx;
                    if (RegionMap.Region[j] != 1 || SkeletonMask.Bone[j] < 250) allBone = false;
                    if (RegionMap.Region[j] != 1 || SkeletonMask.Bone[j] > 0) noBone = false;
                }
                if (allBone) { sb += v; nb++; } else if (noBone) { ss += v; ns++; }
            }
            bone = nb > 0 ? (float)(sb / nb) : -1; suit = ns > 0 ? (float)(ss / ns) : -1;
        }

        static int WhitePixels(RenderTexture rt)
        {
            var was = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = was;
            var px = tex.GetPixels();
            int n = px.Count(c => c.r > 0.55f && c.g > 0.55f && c.b > 0.55f);
            Destroy(tex);
            return n * 1000 / Math.Max(1, px.Length);
        }

        static IEnumerator Shot(string file)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Paths.BepInExRootPath, file), tex.EncodeToPNG());
            Destroy(tex);
        }

        void Finish()
        {
            var head = fail == 0 ? $"ALL PASSED: {pass} passed" : $"{fail} FAILED: {pass} passed, {fail} failed";
            File.WriteAllText(Out, head + $"  ({DateTime.Now:yyyy-MM-dd HH:mm:ss}, Suit Tailor {Plugin.Version})\n" + string.Join("\n", lines) + "\n");
        }
    }
}
