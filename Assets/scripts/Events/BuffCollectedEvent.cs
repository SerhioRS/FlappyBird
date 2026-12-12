using UnityEngine;

namespace Game.Events
{
    /// <summary>
    /// Факт подбора бонуса бойцом. Передаются только значения, поэтому получатель не зависит от последующего
    /// выключения или повторной выдачи предмета.
    /// </summary>
    public readonly struct BuffCollectedEvent
    {
        /// <summary>
        /// Итоговый заряд. Знак выбирает эффект, а модуль определяет запрошенное изменение состава.
        /// </summary>
        public readonly int Score;
        /// <summary>Мировая позиция бонуса на момент входа бойца в триггер.</summary>
        public readonly Vector3 Position;

        /// <summary>Фиксирует результат подбора до возврата предмета в пул.</summary>
        /// <param name="score">Заряд после всех принятых попаданий.</param>
        /// <param name="position">Точка подбора для стратегии эффекта.</param>
        public BuffCollectedEvent(int score, Vector3 position)
        {
            Score = score;
            Position = position;
        }
    }
}
