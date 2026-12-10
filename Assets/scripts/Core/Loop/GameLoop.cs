using System;
using UnityEngine;

namespace Game.Core.Loop
{
    /// <summary>
    /// Unity-реализация игрового цикла: единственный компонент, знающий про Update/FixedUpdate.
    /// </summary>
    public sealed class GameLoop : MonoBehaviour, IGameLoop
    {
        public event Action<float> Updated;
        public event Action<float> FixedUpdated;

        private void Update() => Updated?.Invoke(Time.deltaTime);

        private void FixedUpdate() => FixedUpdated?.Invoke(Time.fixedDeltaTime);
    }
}
