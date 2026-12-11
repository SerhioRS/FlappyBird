using UnityEngine;

namespace Game.Configs
{
    [CreateAssetMenu(menuName = "Game/Unit Upgrade Config", fileName = "UnitUpgradeConfig")]
    public sealed class UnitUpgradeConfig : ScriptableObject
    {
        [Header("Базовые статы (Криты)")]
        [Tooltip("Базовый шанс крита (0.05 = 5%)")]
        [Range(0f, 1f)] public float BaseCritChance = 0.05f;
        
        [Tooltip("Базовый множитель крит. урона (1.5 = 150%)")]
        [Min(1f)] public float BaseCritMultiplier = 1.5f;

        [Header("Scaling per level (0.1 = +10%)")]
        public float DamageIncrementPerLevel = 0.10f;
        public float FireRateIncrementPerLevel = 0.05f;
        public float MoveSpeedIncrementPerLevel = 0.05f;
        public float MoneyMultiplierIncrementPerLevel = 0.10f;
        
        [Tooltip("Насколько растет шанс крита за уровень (0.01 = +1%)")]
        public float CritChanceIncrementPerLevel = 0f;
        
        [Tooltip("Насколько растет множитель крита за уровень (0.1 = +10%)")]
        public float CritDamageIncrementPerLevel = 0f;

        // Множители
        public float GetDamageMultiplier(int level) => 1f + (level - 1) * DamageIncrementPerLevel;
        public float GetFireRateMultiplier(int level) => 1f + (level - 1) * FireRateIncrementPerLevel;
        public float GetMoveSpeedMultiplier(int level) => 1f + (level - 1) * MoveSpeedIncrementPerLevel;
        public float GetMoneyMultiplier(int level) => 1f + (level - 1) * MoneyMultiplierIncrementPerLevel;
        
        public float GetCritChance(int level, float baseChance) => Mathf.Clamp01(baseChance + (level - 1) * CritChanceIncrementPerLevel);
        public float GetCritMultiplier(int level, float baseMult) => baseMult + (level - 1) * CritDamageIncrementPerLevel;
    }
}