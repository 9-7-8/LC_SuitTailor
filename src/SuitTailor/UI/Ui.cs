using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SuitTailor
{
    /// <summary>Small helpers for building uGUI from code (inside MoreCompany's cosmetics screen or Suit Tailor's own), in the game's own style (the style book,
    /// lethal-company/STYLEBOOK.md): the terminal's font in capitals, one orange tint, a near-black panel, square corners,
    /// 2 px orange lines, no fills but the panel and the selected (or hovered) choice, whose text turns black.</summary>
    internal static class Ui
    {
        /// <summary>The one orange (style book `orange`). Every other tint here is made from it.</summary>
        public static readonly Color Orange = new Color(1f, 0.42f, 0f, 1f);
        /// <summary>Choices you can't pick right now: the orange at 40%.</summary>
        public static readonly Color Disabled = new Color(1f, 0.42f, 0f, 0.4f);
        public static readonly Color Panel = Color.black; // opaque (STYLEBOOK.md): see-through let the HUD and menu art show behind the text
        public static readonly Color Field = Color.black;
        public static readonly Color Clear = new Color(0f, 0f, 0f, 0f);
        /// <summary>Behind the 3D suit preview: dark grey rather than black, so a black suit still shows.</summary>
        public static readonly Color PreviewBack = new Color(0.12f, 0.12f, 0.13f, 1f);
        public const float Line = 2f;

        static TMP_FontAsset font;
        /// <summary>The game's terminal font: the ship terminal's when it's there, else the game's own 3270 font that is
        /// loaded (the menus use it too). Never one of ours, and never TextMeshPro's default.</summary>
        public static TMP_FontAsset Font
        {
            get
            {
                var term = UnityEngine.Object.FindObjectOfType<Terminal>()?.screenText?.textComponent?.font;
                if (term != null) return font = term;
                if (font == null)
                    font = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault(f => f != null && f.name.StartsWith("3270"));
                return font;
            }
            set { if (value != null && font == null) font = value; }
        }

        public static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>A rectangle placed by its top-left corner, which is easier for laying out rows.</summary>
        public static RectTransform TL(string name, Transform parent, float left, float top, float w, float h)
        {
            var rt = Rect(name, parent, 0, 0, w, h);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(left, -top);
            return rt;
        }

        public static Image Box(RectTransform rt, Color c)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c;
            return img;
        }

        /// <summary>A 2 px orange frame just inside the rectangle (four thin boxes; they don't catch the mouse).</summary>
        public static Image[] Border(RectTransform rt, Color? col = null)
        {
            var c = col ?? Orange;
            var sides = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var s = Rect("Border" + i, rt, 0, 0, 0, 0);
                bool horiz = i < 2;
                s.anchorMin = horiz ? new Vector2(0, i) : new Vector2(i - 2, 0);
                s.anchorMax = horiz ? new Vector2(1, i) : new Vector2(i - 2, 1);
                s.pivot = horiz ? new Vector2(0.5f, i) : new Vector2(i - 2, 0.5f);
                s.sizeDelta = horiz ? new Vector2(0, Line) : new Vector2(Line, 0);
                s.anchoredPosition = Vector2.zero;
                sides[i] = Box(s, c);
                sides[i].raycastTarget = false;
            }
            return sides;
        }

        /// <summary>A 2 px orange rule across a panel.</summary>
        public static Image Rule(Transform parent, float left, float top, float w)
        {
            var img = Box(TL("Rule", parent, left, top, w, Line), Orange);
            img.raycastTarget = false;
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, float size, TextAlignmentOptions align = TextAlignmentOptions.Center, Color? col = null)
        {
            var rt = Rect("Text", parent, 0, 0, 0, 0);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            var f = Font;
            if (f != null) t.font = f;
            t.text = text; t.fontSize = size; t.alignment = align; t.color = col ?? Orange;
            t.fontStyle = FontStyles.UpperCase;   // the style book: menus are in capitals
            t.enableWordWrapping = false; t.overflowMode = TextOverflowModes.Ellipsis;
            t.raycastTarget = false;
            t.margin = new Vector4(6, 0, 6, 0);
            return t;
        }

        /// <summary>A choice: orange text in an orange frame; selected or under the mouse it fills orange with black text,
        /// and when it can't be used it dims to 40%. List rows go without the frame.</summary>
        public static UiButton Button(RectTransform rt, string label, UnityAction onClick, float size = 15, bool framed = true)
        {
            var img = Box(rt, Clear);   // see-through, but still catches the mouse
            var b = rt.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.targetGraphic = img;
            b.onClick.AddListener(onClick);
            var t = Text(rt, label, size);
            var ub = new UiButton { Button = b, Image = img, Label = t, Frame = framed ? Border(rt) : null };
            rt.gameObject.AddComponent<UiHover>().B = ub;
            ub.Paint();
            return ub;
        }

        public static TMP_InputField Input(RectTransform rt, string placeholder, int limit, Action<string> onChange)
        {
            Box(rt, Field);
            Border(rt);
            var area = Rect("Text Area", rt, 0, 0, 0, 0);
            area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one; area.sizeDelta = new Vector2(-12, -4);
            area.gameObject.AddComponent<RectMask2D>();
            var ph = Text(area, placeholder, 15, TextAlignmentOptions.Left, Disabled);
            ph.margin = Vector4.zero;
            var tx = Text(area, "", 15, TextAlignmentOptions.Left);
            tx.margin = Vector4.zero;
            tx.raycastTarget = true;
            var f = rt.gameObject.AddComponent<TMP_InputField>();
            f.textViewport = area; f.textComponent = tx; f.placeholder = ph;
            f.fontAsset = Font; f.pointSize = 15;
            f.characterLimit = limit;
            f.lineType = TMP_InputField.LineType.SingleLine;
            f.caretColor = Orange; f.selectionColor = Disabled;
            f.onValueChanged.AddListener(s => onChange?.Invoke(s));
            return f;
        }

        public static Slider Slider(RectTransform rt, float min, float max, bool whole, Action<float> onChange)
        {
            var bg = Rect("Background", rt, 0, 0, 0, 8);
            bg.anchorMin = new Vector2(0, 0.5f); bg.anchorMax = new Vector2(1, 0.5f); bg.sizeDelta = new Vector2(0, 8);
            Box(bg, Field);
            Border(bg);
            var fillArea = Rect("Fill Area", rt, 0, 0, 0, 8);
            fillArea.anchorMin = new Vector2(0, 0.5f); fillArea.anchorMax = new Vector2(1, 0.5f); fillArea.sizeDelta = new Vector2(-16, 8);
            var fill = Rect("Fill", fillArea, 0, 0, 0, 0);
            fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0, 1); fill.sizeDelta = Vector2.zero;
            Box(fill, Orange);
            var handleArea = Rect("Handle Slide Area", rt, 0, 0, 0, 0);
            handleArea.anchorMin = Vector2.zero; handleArea.anchorMax = Vector2.one; handleArea.sizeDelta = new Vector2(-16, 0);
            var handle = Rect("Handle", handleArea, 0, 0, 16, 0);
            handle.anchorMin = new Vector2(0, 0); handle.anchorMax = new Vector2(0, 1); handle.sizeDelta = new Vector2(16, 0);
            var hImg = Box(handle, Orange);
            var s = rt.gameObject.AddComponent<Slider>();
            s.fillRect = fill; s.handleRect = handle; s.targetGraphic = hImg;
            s.transition = Selectable.Transition.None;
            s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue = min; s.maxValue = max; s.wholeNumbers = whole;
            s.onValueChanged.AddListener(v => onChange?.Invoke(v));
            return s;
        }

        public static Scrollbar Scrollbar(RectTransform rt)
        {
            Box(rt, Field);
            Border(rt);
            var area = Rect("Sliding Area", rt, 0, 0, 0, 0);
            area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one; area.sizeDelta = new Vector2(-6, -6);
            var handle = Rect("Handle", area, 0, 0, 0, 0);
            handle.anchorMin = Vector2.zero; handle.anchorMax = Vector2.one; handle.sizeDelta = Vector2.zero;
            var img = Box(handle, Orange);
            var sb = rt.gameObject.AddComponent<Scrollbar>();
            sb.handleRect = handle; sb.targetGraphic = img;
            sb.transition = Selectable.Transition.None;
            sb.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
            return sb;
        }

        /// <summary>Makes <paramref name="view"/> a clipped, vertically scrolling list: rows added to
        /// <paramref name="content"/> stack top-down, and the mouse wheel moves <paramref name="wheelStep"/> pixels a notch.</summary>
        public static ScrollRect ScrollList(RectTransform view, Color background, float width, float wheelStep, out RectTransform content)
        {
            Box(view, background);
            Border(view);
            view.gameObject.AddComponent<RectMask2D>();
            content = TL("Content", view, 0, 0, width, 0);
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 2; vl.childControlHeight = false; vl.childControlWidth = true; vl.childForceExpandHeight = false;
            vl.padding = new RectOffset(4, 4, 4, 4);   // inside the 2 px frame
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content; sr.viewport = view; sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 0;   // the wheel's raw value is ~120 per notch here; WheelStep scrolls by rows instead
            sr.inertia = false;
            view.gameObject.AddComponent<WheelStep>().Init(sr, content, wheelStep);
            return sr;
        }

        public static void SetOn(UiButton b, bool on)
        {
            b.On = on;
            b.Paint();
        }
    }
}
