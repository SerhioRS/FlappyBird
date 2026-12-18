using UnityEngine;

namespace Game.Configs
{
    /// <summary>
    /// Общие настройки игрока: скорость управляемого тела и вместимость отряда. Параметры ведомых читаются из
    /// <see cref="UnitConfig"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Player Config", fileName = "PlayerConfig")]
    public sealed class PlayerConfig : ScriptableObject
    {
        /// <summary>Скорость лидера при полном вводе; направление нормируется до её применения.</summary>
        [field: Tooltip("Скорость лидера в плоскости XZ, в единицах мира в секунду. Диагональный ввод не ускоряет движение. Скорость ведомых задаёт Unit Config.")]
        [field: SerializeField, Min(0f)] public float MoveSpeed {get; private set;} = 2f;

        /// <summary>Множитель скорости при беге: Shift вместе с движением вперёд.</summary>
        [field: Tooltip("Во сколько раз ускоряется лидер при зажатом Shift и движении вперёд. Значения не больше 1 игнорируются и заменяются запасным 1.6.")]
        [field: SerializeField, Min(1f)] public float SprintMultiplier {get; private set;} = 1.6f;

        /// <summary>
        /// Максимальный размер отряда для проверок магазина и положительных бонусов, включая лидера.
        /// </summary>
        [field: Tooltip("Лимит бойцов вместе с лидером. При заполнении покупка блокируется, а положительный бонус занимает только свободные места.")]
        [field: SerializeField, Min(1)] public int MaxUnits {get; private set;} = 17;
    }
}