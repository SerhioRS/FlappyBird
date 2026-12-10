using System;

namespace Game.Core.Loop
{
    /// <summary>
    /// Игровой цикл как события. Сервисы не наследуют MonoBehaviour-жизненный цикл,
    /// а подписываются на тики. Единственное место, где читается время Unity.
    /// </summary>
    public interface IGameLoop
    {
        event Action<float> Updated;
        event Action<float> FixedUpdated;
    }
}
