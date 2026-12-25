using System;
using System.IO;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SuitTailor
{
    /// <summary>Without MoreCompany: Suit Tailor's own button in the lower right, laid out like MoreCompany's cosmetics
    /// button (same place, size and scale, but our own picture), on the main menu and in the quick menu. It opens Suit
    /// Tailor's own screen straight into the suit designer, with a live 3D preview (<see cref="PreviewModel"/>).
    /// With MoreCompany installed none of this is built: the designer is a tab in MoreCompany's screen instead.</summary>
    internal static class OwnMenu
    {
        static Transform globalScale;     // like MoreCompany's GlobalScale: holds the button and the screen
        static GameObject button, screen;
        static TailorTab tab;
        static PreviewModel preview;
        static bool inGame;
        static Sprite buttonSprite;

        public static bool Built => globalScale != null;
        public static GameObject Button => button;
        public static GameObject Screen => screen;
        public static PreviewModel Preview => preview;
        public static TailorTab Tab => tab;

        /// <summary>Main menu: an overlay canvas of our own (MoreCompany uses its own canvas there too).</summary>
        public static void BuildForMainMenu()
        {
            if (MoreCompanyUi.Present) return;
            var canvasGo = new GameObject("SuitTailorCanvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            Build(canvasGo.transform, 2f, false);
        }

        /// <summary>In a lobby: on the game's own HUD canvas, shown with the quick menu (as MoreCompany does).</summary>
        public static void BuildForQuickMenu()
        {
            if (MoreCompanyUi.Present) return;
            var hud = GameObject.Find("Systems/UI/Canvas/");
            if (hud == null) { Plugin.Log.LogWarning("[ST] the game's HUD canvas wasn't found; no suit button in the quick menu"); return; }
            Build(hud.transform, 0.9f, true);
            button.SetActive(false);
            if (globalScale != null) globalScale.gameObject.AddComponent<QuickMenuWatcher>();
        }

        /// <summary>Follows the quick menu opening and closing (its isMenuOpen), instead of patching
        /// QuickMenuManager.OpenQuickMenu and CloseQuickMenu. Lives on our own HUD object, so it goes with the lobby.</summary>
        internal class QuickMenuWatcher : MonoBehaviour
        {
            bool wasOpen;
            void Update()
            {
                bool open = QuickMenuIsOpen();
                if (open == wasOpen) return;
                wasOpen = open;
                QuickMenuToggled(open);
            }
        }

        static void Build(Transform parent, float scale, bool game)
        {
            try
            {
                inGame = game;
                var gs = new GameObject("SuitTailorGlobalScale", typeof(RectTransform)).GetComponent<RectTransform>();
                gs.SetParent(parent, false);
                gs.anchorMin = gs.anchorMax = gs.pivot = new Vector2(0.5f, 0.5f);
                gs.sizeDelta = new Vector2(100f, 100f);
                gs.anchoredPosition = Vector2.zero;
                gs.localScale = Vector3.one * scale;
                globalScale = gs;

                // the button: where MoreCompany puts its party hat
                var b = Ui.Rect("SuitTailorButton", gs, 441.6f, -219.4f, 100f, 100f);
                b.localScale = Vector3.one * 0.52f;
                var img = b.gameObject.AddComponent<Image>();
                img.sprite = ButtonSprite();
                img.preserveAspect = true;
                var btn = b.gameObject.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = img;
                var colors = btn.colors; colors.highlightedColor = Ui.Orange; colors.pressedColor = Ui.Disabled; btn.colors = colors;
                btn.onClick.AddListener(() => Show(true));
                button = b.gameObject;

                // the screen: the same size as MoreCompany's cosmetics screen, so the designer's layout fits it the same way
                var s = Ui.Rect("SuitTailorScreen", gs, 0f, 0f, 1385.7f, 774.8f);
                screen = s.gameObject;
                // dim everything behind it, as MoreCompany's screen does
                var dim = Ui.Rect("SuitTailorBackdrop", s, 0f, 0f, 6000f, 4000f);
                Ui.Box(dim, new Color(0f, 0f, 0f, 0.88f));
                var font = UnityEngine.Object.FindObjectOfType<TextMeshProUGUI>()?.font;
                if (font != null && Ui.Font == null) Ui.Font = font;
                // the model on the right, where MoreCompany shows its
                var view = Ui.Rect("SuitTailorPreview", s, 290f, -20f, 360f, 470f);
                Ui.Box(view, Ui.PreviewBack);
                Ui.Border(view);
                var raw = Ui.Rect("Image", view, 0f, 0f, 356f, 466f).gameObject.AddComponent<RawImage>();
                preview = PreviewModel.Create(raw, 356, 466);
                Ui.Text(Ui.TL("Hint", view, 8, 444, 344, 20), "Drag to turn", 12, TextAlignmentOptions.Center);
                Ui.Button(Ui.Rect("SuitTailorClose", s, 450f, 225f, 40f, 34f), "X", () => Show(false), 18);
                tab = TailorTab.AttachOwn(s, preview?.Model);
                screen.SetActive(false);
                Plugin.Log.LogInfo($"[ST] own suit button and screen built ({(game ? "quick menu" : "main menu")}); preview model: {(preview?.Model != null ? "yes" : "none")}");
            }
            catch (Exception e) { Plugin.Log.LogError($"[ST] couldn't build Suit Tailor's own menu: {e}"); }
        }

        public static void Show(bool open)
        {
            if (screen == null) return;
            screen.SetActive(open);
            preview?.SetActive(open);
            tab?.Opened(open);
            if (inGame) button.SetActive(!open && QuickMenuIsOpen());
            else button.SetActive(!open);
        }

        static bool QuickMenuIsOpen()
        {
            var q = GameNetworkManager.Instance?.localPlayerController?.quickMenuManager;
            return q != null && q.isMenuOpen;
        }

        /// <summary>Quick menu opened or closed: the button shows with it, and the screen closes with it.</summary>
        public static void QuickMenuToggled(bool open)
        {
            if (!inGame || button == null) return;
            if (!open && screen.activeSelf) Show(false);
            button.SetActive(open && !screen.activeSelf);
        }

        static Sprite ButtonSprite()
        {
            if (buttonSprite != null) return buttonSprite;
            using (var s = typeof(OwnMenu).Assembly.GetManifestResourceStream("SuitTailor.button.png"))
            using (var m = new MemoryStream())
            {
                s.CopyTo(m);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "SuitTailor button" };
                tex.LoadImage(m.ToArray());
                tex.wrapMode = TextureWrapMode.Clamp;
                buttonSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            return buttonSprite;
        }
    }

    /// <summary>The main menu has loaded: without MoreCompany, this is where Suit Tailor's own button goes on it.</summary>
    [HarmonyPatch(typeof(MenuManager), "Start")]
    internal static class OwnMenuMainMenuPatch
    {
        static void Postfix(MenuManager __instance)
        {
            if (__instance.isInitScene || MoreCompanyUi.Present) return;
            OwnMenu.BuildForMainMenu();
        }
    }

    /// <summary>A lobby's quick menu exists: without MoreCompany, this is where Suit Tailor's own button goes on the HUD.</summary>
    [HarmonyPatch(typeof(QuickMenuManager), "Start")]
    internal static class OwnMenuQuickMenuPatch
    {
        static void Postfix()
        {
            if (MoreCompanyUi.Present) return;
            OwnMenu.BuildForQuickMenu();
        }
    }
}
