using UnityEngine;

namespace Game.Configs
{
    /// <summary>
    /// Вычисляет коэффициенты для новых врагов по уровню, выбранному <c>EnemyService</c>. Первый уровень даёт
    /// базовые значения, каждый последующий добавляет одну и ту же долю базы.
    /// </summary>
    /// <remarks>Коэффициенты применяются при выдаче экземпляра, уже появившиеся враги не пересчитываются.</remarks>
    [CreateAssetMenu(menuName="Game/Difficulty Config", fileName="DifficultyConfig")]
    public sealed class DiffficultyConfig : ScriptableObject
    {
        /// <summary>Прибавка к множителю контактного урона за уровень выше первого.</summary>
        [Header("Scaling per level (0.1 = +10%)")]
        [Tooltip("Доля базового урона атаки за уровень врага сверх первого. При 0.1 враг третьего уровня наносит 120% базового урона.")]
        public float DamageIncrementPerLevel = 0.12f;

        /// <summary>Прирост множителя скорости перемещения и воспроизведения анимации.</summary>
        [Tooltip("Прибавка к множителю движения и скорости Animator за уровень врага. 0.3 даёт +30% базовой скорости, не меняя интервал атак.")]
        public float SpeedIncrementPerLevel = 0.05f;
        
        /// <summary>
        /// Коэффициент роста частоты для <see cref="GetSpawnIntervalMultiplier"/>. Используется таймером
        /// <c>EnemyService</c> поверх базового интервала из сцены.
        /// </summary>
        [Tooltip("Прирост частоты за уровень для расчёта обратного множителя интервала. EnemyService умножает на него базовый Interval и ограничивает задержку снизу 0.4 с.")]
        public float SpawnRateIncrementPerLevel = 0.08f;

        /// <summary>Прибавка к множителю начального и максимального здоровья нового врага.</summary>
        [Tooltip("Доля базового запаса HP за уровень врага сверх первого. Например, 0.6 даёт 160% HP на втором уровне. Не меняет уже созданных врагов.")]
        public float HealthIncreasePerLevel  = 0.18f;

        /// <summary>Общий прирост денежных наград и опыта до округления и бонуса кошелька.</summary>
        [Tooltip("Доля базовой награды за уровень врага: 0.2 добавляет 20% монет и опыта. Множитель денег игрока применяется отдельно.")]
         public float RewardIncreasePerLevel = 0.15f;

        /// <summary>Масштабирует базовый урон одной атаки, а не её частоту.</summary>
        /// <param name="level">Уровень создаваемого врага, начиная с 1.</param>
        /// <returns>Единица плюс суммарная прибавка к урону за пройденные уровни.</returns>
        public float GetDamageMultiplier(int level) => 1f + (level - 1) * DamageIncrementPerLevel;
        
        /// <summary>Рассчитывает общий коэффициент движения и темпа анимации.</summary>
        /// <param name="level">Уровень врага, начиная с 1.</param>
        /// <returns>Множитель скорости относительно первого уровня.</returns>
        public float GetSpeedMultiplier(int level) => 1f + (level - 1) * SpeedIncrementPerLevel;

        /// <summary>
        /// Переводит линейный рост частоты в обратное изменение интервала.
        /// </summary>
        /// <remarks>Это расчётный метод, а не изменение расписания. Знаменатель должен быть положительным.</remarks>
        /// <param name="level">Уровень врага, начиная с 1.</param>
        /// <returns>Доля исходного интервала: при удвоении частоты возвращает 0,5.</returns>
        public float GetSpawnIntervalMultiplier(int level) => 1f / (1f + (level - 1) * SpawnRateIncrementPerLevel);

        /// <summary>Вычисляет масштаб здоровья, с которым враг начинает жизнь.</summary>
        /// <param name="level">Уровень создаваемого врага.</param>
        /// <returns>Множитель для <c>EnemyConfig.HitPoints</c>, без округления.</returns>
        public float GetHealthMultiplier(int level) => 1f + (level - 1) * HealthIncreasePerLevel;

        /// <summary>Рассчитывает общий множитель двух наград врага и ограничивает его снизу.</summary>
        /// <param name="level">Уровень врага на момент появления.</param>
        /// <returns>Коэффициент для монет и опыта, не меньше 0,1.</returns>
        public float GetRewardMultiplier(int level) => Mathf.Max(0.1f, 1f + (level - 1) * RewardIncreasePerLevel);

    }
}