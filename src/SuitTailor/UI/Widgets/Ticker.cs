using UnityEngine;

namespace SuitTailor
{
    /// <summary>Runs the tab's per-frame work while it's open, and finishes it when it closes.</summary>
    internal class Ticker : MonoBehaviour
    {
        public System.Action Tick, Stop;
        void Update() => Tick?.Invoke();
        void OnDisable() => Stop?.Invoke();
    }
}
