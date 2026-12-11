using UnityEngine;

namespace Game.Configs
{
    [CreateAssetMenu(menuName = "Game/Unit Upgrade Config", fileName = "UnitUpgradeConfig")]
    public sealed class UnitUpgradeConfig : ScriptableObject
    {
        [Header("Scaling per level (0.1 = +10%)")]
        [Tooltip("Насколько растет урон юнитов за уровень")]
        public float DamageIncrementPerLevel = 0.10f;

        [Tooltip("Насколько растет скорострельность за уровень")]
        public float FireRateIncrementPerLevel = 0.05f;

        [Tooltip("Насколько растет скорость передвижения юнитов за уровень")]
        public float MoveSpeedIncrementPerLevel = 0.05f;

        [Tooltip("Насколько растет множитель денег с убийств за уровень")]
        public float MoneyMultiplierIncrementPerLevel = 0.10f;

        // Возвращают общий множитель (например, на 3 уровне будет 1.2)
        public float GetDamageMultiplier(int level) => 1f + (level - 1) * DamageIncrementPerLevel;
        
        public float GetFireRateMultiplier(int level) => 1f + (level - 1) * FireRateIncrementPerLevel;
        
        public float GetMoveSpeedMultiplier(int level) => 1f + (level - 1) * MoveSpeedIncrementPerLevel;
        
        public float GetMoneyMultiplier(int level) => 1f + (level - 1) * MoneyMultiplierIncrementPerLevel;
    }
}