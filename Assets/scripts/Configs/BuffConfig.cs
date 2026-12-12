using UnityEngine;

namespace Game.Configs
{
    /// <summary>
    /// Задаёт начальный заряд, движение и срок жизни одного бонуса. Время между появлениями задаёт
    /// <c>BuffService</c> в сцене, а не этот ассет.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Buff Config", fileName = "BuffConfig")]
    public sealed class BuffConfig : ScriptableObject
    {
        /// <summary>Нижняя граница случайного целого заряда при выдаче бонуса из пула, включительно.</summary>
        [field: Tooltip("Минимальный начальный заряд включительно. Отрицательный заряд при подборе отнимает бойцов. Не задавайте выше Max Score.")]
        [field: SerializeField] public int MinScore { get; private set; } = -3;

        /// <summary>Верхняя граница при создании. Последующие попадания могут увеличить заряд сверх неё.</summary>
        [field: Tooltip("Максимальный начальный заряд включительно. Положительный заряд добавляет бойцов; ноль ничего не меняет. Не ограничивает заряд после попаданий.")]
        [field: SerializeField] public int MaxScore { get; private set; } = 1;

        /// <summary>Знаковая прибавка к заряду за одно принятое попадание луча.</summary>
        [field: Tooltip("Сколько прибавить к заряду за одно попадание. Например, при +1 три попадания превратят −2 в +1. Урон выстрела не учитывается.")]
        [field: SerializeField] public int ScorePerHit { get; private set; } = 1;

        /// <summary>Скорость перемещения бонуса по мировой оси +X.</summary>
        [field: Tooltip("Скорость вдоль мировой оси +X в единицах Unity в секунду. При 0 бонус стоит на месте, но время его жизни продолжает идти.")]
        [field: SerializeField, Min(0f)] public float MoveSpeed { get; private set; } = 2f;

        /// <summary>Время до автоматического возврата в пул без применения эффекта, в секундах игры.</summary>
        [field: Tooltip("Сколько игровых секунд ждать подбора. По истечении срока бонус исчезает без изменения отряда; попадания таймер не продлевают.")]
        [field: SerializeField, Min(0.1f)] public float Lifetime { get; private set; } = 8f;
    }
}