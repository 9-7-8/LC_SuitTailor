using TMPro;
using UnityEngine;

namespace SuitTailor
{
    /// <summary>Up / down arrows step through the list (held: repeats), unless a text box is being typed in.</summary>
    internal class ArrowKeys : MonoBehaviour
    {
        const float FirstRepeat = 0.35f, NextRepeat = 0.07f;   // seconds a held key waits before repeating, then between repeats
        public System.Action<int> Step;
        float next;
        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null || Step == null) return;
            var focus = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
            var typing = focus != null ? focus.GetComponent<TMP_InputField>() : null;
            if (typing != null && typing.isFocused) return;
            int d = kb.upArrowKey.isPressed ? -1 : kb.downArrowKey.isPressed ? 1 : 0;
            if (d == 0) { next = 0; return; }
            bool first = kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame;
            if (first) { Step(d); next = Time.unscaledTime + FirstRepeat; }
            else if (Time.unscaledTime >= next) { Step(d); next = Time.unscaledTime + NextRepeat; }
        }
    }
}
