using UnityEngine;

namespace SuitTailor
{
    /// <summary>The mod's one per-frame hook: paint jobs, texture transfers, and the shared suits' and the
    /// wear-again-on-join timers.</summary>
    internal class Pump : MonoBehaviour
    {
        void Update() { Painter.Pump(); TexShare.Tick(); SharedSuits.Tick(); WearAgainOnJoin.Tick(); }
    }
}
