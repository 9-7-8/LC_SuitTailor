using UnityEngine;
using UnityEngine.UI;

namespace SuitTailor
{
    /// <summary>Mouse wheel: a fixed number of rows per notch, whatever size the wheel reports.</summary>
    internal class WheelStep : MonoBehaviour, UnityEngine.EventSystems.IScrollHandler
    {
        ScrollRect sr; RectTransform content; float step;
        public void Init(ScrollRect s, RectTransform c, float px) { sr = s; content = c; step = px; }
        public void OnScroll(UnityEngine.EventSystems.PointerEventData e)
        {
            if (sr == null || Mathf.Approximately(e.scrollDelta.y, 0)) return;
            float view = ((RectTransform)sr.viewport).rect.height, total = content.rect.height;
            if (total <= view) return;
            var p = content.anchoredPosition;
            p.y = Mathf.Clamp(p.y - Mathf.Sign(e.scrollDelta.y) * step, 0, total - view);
            content.anchoredPosition = p;
        }
    }
}
