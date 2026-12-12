using UnityEngine;

namespace Game.Buffs
{
    /// <summary>
    /// Стратегия применения подобранного предмета. Знак заряда маршрутизирует <see cref="BuffService"/>, а
    /// стратегия решает, как интерпретировать величину и позицию.
    /// </summary>
    public interface IBuffEffect
    {
        /// <summary>Применяет результат одного подбора к текущему состоянию игры.</summary>
        /// <param name="score">Заряд в момент подбора, включая знак и прибавки от попаданий.</param>
        /// <param name="origin">Мировая позиция предмета до его возврата в пул.</param>
        void Apply(int score, Vector3 origin);
    }
}
