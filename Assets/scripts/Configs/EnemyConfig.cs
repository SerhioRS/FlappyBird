using UnityEngine;

namespace Game.Configs
{
    /// <summary>
    /// Базовые характеристики противника до применения <see cref="DiffficultyConfig"/>. Дистанция и период
    /// самой атаки задаются отдельно на компоненте <c>Enemy</c> префаба.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Enemy Config", fileName = "EnemyConfig")]
    public sealed class EnemyConfig : ScriptableObject
    {
        /// <summary>Скорость в плоскости XZ до умножения на коэффициент сложности.</summary>
        [field: Tooltip("Скорость преследования и движения без цели, в единицах мира в секунду. Итоговая скорость зависит от уровня врага.")]
        [field: SerializeField, Min(0f)] public float MoveSpeed { get; private set; } = 1.5f;

        /// <summary>База для максимума здоровья, восстанавливаемого при каждом появлении.</summary>
        [field: Tooltip("Запас HP врага первого уровня. При появлении умножается на коэффициент здоровья из Difficulty Config.")]
        [field: SerializeField, Min(1f)] public float HitPoints { get; private set; } = 3f;

        /// <summary>Базовый урон одному ближайшему бойцу за успешную проверку дистанции.</summary>
        [field: Tooltip("Урон за одну атаку в радиусе Attack Range, до поправки на уровень. Это не урон в секунду и не урон от физического столкновения.")]
        [field: SerializeField, Min(0f)] public float ContactDamage { get; private set; } = 1f;

        /// <summary>
        /// Сохранённое смещение по X. В расчёте цели <c>EnemyChaseBehaviour</c> сейчас не участвует.
        /// </summary>
        [field: Tooltip("Резервное смещение цели по X в единицах мира. Текущее преследование идёт к позиции юнита и не читает это поле.")]
        [field: SerializeField] public float TargetOffsetX {get; private set;} = 0.6f;

        /// <summary>
        /// Радиус захвата новой цели. Выбранного живого бойца враг продолжает преследовать и за его
        /// пределами.
        /// </summary>
        [field: Tooltip("Радиус поиска живого бойца в единицах мира, не радиус атаки. При значении 0 или ниже реестр ищет без ограничения дальности.")]
        [field: SerializeField] public float PlayerFindRadius {get; private set;} = 0.7f;

        /// <summary>Исходное число монет до коэффициентов уровня врага и дохода игрока.</summary>
        [field: Tooltip("Базовые монеты за победу над врагом. Сначала учитывается уровень врага, затем множитель денег игрока. Оба результата округляются.")]
        [field: SerializeField, Min(0)] public int BaseMoneyReward { get; private set; } = 20;

        /// <summary>Исходный опыт за врага. Денежный множитель игрока на него не действует.</summary>
        [field: Tooltip("Опыт за врага до множителя награды от сложности. Результат округляется до целого и передаётся в сервис опыта.")]
        [field: SerializeField, Min(0f)] public float BaseExpReward { get; private set; } = 60f;
    }
}