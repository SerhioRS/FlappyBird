using UnityEngine;

namespace Game.Configs
{
    /// <summary>
    /// Задаёт базовые параметры критических попаданий и линейный рост характеристик отряда. Расчёты не
    /// включают покупки: их отдельно добавляет <c>PlayerUpgrades</c>.
    /// </summary>
    /// <remarks>
    /// Отсчёт ведётся от первого уровня. Например, шаг 0,1 даёт множитель 1,2 на третьем уровне, а не 1,21.
    /// </remarks>
    [CreateAssetMenu(menuName = "Game/Unit Upgrade Config", fileName = "UnitUpgradeConfig")]
    public sealed class UnitUpgradeConfig : ScriptableObject
    {
        /// <summary>Вероятность критического попадания первого уровня без покупок.</summary>
        [Header("Базовые статы (Криты)")]
        [Tooltip("Шанс критического попадания до повышения уровня и покупок. Доля от 0 до 1: 0.05 означает 5%.")]
        [Range(0f, 1f)] public float BaseCritChance = 0.05f;
        
        /// <summary>Исходное отношение критического урона к обычному.</summary>
        [Tooltip("Во сколько раз увеличить урон при критическом попадании. 1.5 означает 150% обычного урона, то есть на 50% больше.")]
        [Min(1f)] public float BaseCritMultiplier = 1.5f;

        /// <summary>Прирост множителя урона за каждый уровень выше первого.</summary>
        [Header("Scaling per level (0.1 = +10%)")]
        [Tooltip("Доля базового урона за уровень. При 0.1 на третьем уровне урон выше базового на 20% до учёта покупок.")]
        public float DamageIncrementPerLevel = 0.10f;

        /// <summary>Шаг коэффициента, вычитаемого из интервала в <c>UnitWeapon.Update</c>.</summary>
        [Tooltip("Прибавка к Fire Rate Multiplier за уровень. Сейчас коэффициент вычитается из Interval: шаг 0.05 уменьшает задержку на 0.05 с до минимума 0.01 с.")]
        public float FireRateIncrementPerLevel = 0.05f;

        /// <summary>Прибавка к множителю скорости, с которой ведомые восстанавливают строй.</summary>
        [Tooltip("Доля базовой скорости ведомых за уровень. 0.05 добавляет 5% за шаг. Управляемый лидер использует скорость из Player Config.")]
        public float MoveSpeedIncrementPerLevel = 0.05f;

        /// <summary>Рост денежной награды игрока, применяемый после множителя сложности врага.</summary>
        [Tooltip("Прибавка к множителю монет за уровень игрока. Например, 0.1 даёт +10% к награде за врага на втором уровне. На опыт не влияет.")]
        public float MoneyMultiplierIncrementPerLevel = 0.10f;
        
        /// <summary>
        /// Шаг вероятности до добавления покупок. Измеряется в долях единицы, не в относительных процентах.
        /// </summary>
        [Tooltip("Сколько прибавить к вероятности за уровень. 0.01 повышает шанс с 5% до 6% за шаг. Итоговая вероятность ограничена диапазоном 0–100%.")]
        public float CritChanceIncrementPerLevel = 0f;
        
        /// <summary>Абсолютная прибавка к множителю критического урона за уровень.</summary>
        [Tooltip("Прибавка к множителю крита за уровень. При шаге 0.1 базовый множитель 1.5 становится 1.6 на втором уровне.")]
        public float CritDamageIncrementPerLevel = 0f;

        /// <summary>Вычисляет множитель урона от уровня без бонусов магазина.</summary>
        /// <param name="level">Уровень игрока, считая от 1.</param>
        /// <returns>Коэффициент, из которого <c>PlayerUpgrades</c> вычитает единицу для получения надбавки.</returns>
        public float GetDamageMultiplier(int level) => 1f + (level - 1) * DamageIncrementPerLevel;

        /// <summary>Рассчитывает уровневый коэффициент скорострельности, а не длительность задержки.</summary>
        /// <param name="level">Текущий уровень игрока.</param>
        /// <returns>Базовая единица плюс шаг за каждый уровень после первого.</returns>
        public float GetFireRateMultiplier(int level) => 1f + (level - 1) * FireRateIncrementPerLevel;

        /// <summary>Определяет, как быстро ведомый возвращается на своё место в строю.</summary>
        /// <param name="level">Уровень игрока.</param>
        /// <returns>Множитель для <see cref="UnitConfig.MoveSpeed"/>.</returns>
        public float GetMoveSpeedMultiplier(int level) => 1f + (level - 1) * MoveSpeedIncrementPerLevel;

        /// <summary>Определяет долю награды за врага, зачисляемую игроку.</summary>
        /// <param name="level">Уровень игрока.</param>
        /// <returns>Множитель монет без поправки на уровень противника.</returns>
        public float GetMoneyMultiplier(int level) => 1f + (level - 1) * MoneyMultiplierIncrementPerLevel;
        
        /// <summary>Прибавляет линейный бонус уровня и ограничивает вероятность допустимым диапазоном.</summary>
        /// <param name="level">Уровень игрока, начиная с 1.</param>
        /// <param name="baseChance">Начальная вероятность попадания с критом в долях единицы.</param>
        /// <returns>Шанс от 0 до 1 до применения покупок.</returns>
        public float GetCritChance(int level, float baseChance) => Mathf.Clamp01(baseChance + (level - 1) * CritChanceIncrementPerLevel);

        /// <summary>Прибавляет к исходному критическому множителю шаг за каждый уровень после первого.</summary>
        /// <param name="level">Уровень игрока.</param>
        /// <param name="baseMult">Исходное отношение критического урона к обычному.</param>
        /// <returns>Коэффициент критического урона без бонуса магазина.</returns>
        public float GetCritMultiplier(int level, float baseMult) => baseMult + (level - 1) * CritDamageIncrementPerLevel;
    }
}