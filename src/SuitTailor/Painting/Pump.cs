using UnityEngine;

namespace SuitTailor
{
    /// <summary>Runs every frame: finishes paint jobs.</summary>
    internal class Pump : MonoBehaviour
    {
        void Update() { Painter.Pump(); SharedSuits.Tick(); WearAgainOnJoin.Tick(); }
    }
}
