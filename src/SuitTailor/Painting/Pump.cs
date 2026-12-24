using UnityEngine;

namespace SuitTailor
{
    /// <summary>Runs every frame: finishes paint jobs.</summary>
    internal class Pump : MonoBehaviour
    {
        void Update() { Painter.Pump(); TexShare.Tick(); SharedSuits.Tick(); WearAgainOnJoin.Tick(); }
    }
}
