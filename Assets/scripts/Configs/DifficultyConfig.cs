using UnityEngine;

namespace Game.Configs
{
    [CreateAssetMenu(menuName="Game/Difficulty Config", fileName="DifficultyConfig")]
    public sealed class DiffficultyConfig : ScriptableObject
    {
        [Header("Scaling per level (0.1 = +10%)")]
        [Tooltip("Процент роста урона врагов за lvl")]
        public float DamageIncrementPerLevel = 0.10f;

        [Tooltip("Насколько процентов растет скорость врагов за lvl")]
        public float SpeedIncrementPerLevel = 0.05f;
        
        [Tooltip("Насколько быстрее спавнятся враги (уменьшение интервала)")]
        public float SpawnRateIncrementPerLevel = 0.1f;

        [Tooltip("Насколько растет хп врага")]
        public float HealthIncreasePerLevel  = 0.05f;

        [Tooltip("Прирост награды (деньги и опыт) за каждый уровень")]
         public float RewardIncreasePerLevel = 0.20f;

        public float GetDamageMultiplier(int level) => 1f + (level - 1) * DamageIncrementPerLevel;
        
        public float GetSpeedMultiplier(int level) => 1f + (level - 1) * SpeedIncrementPerLevel;

        public float GetSpawnIntervalMultiplier(int level) => 1f / (1f + (level - 1) * SpawnRateIncrementPerLevel);

        public float GetHealthMultiplier(int level) => 1f + (level - 1) * HealthIncreasePerLevel;

        public float GetRewardMultiplier(int level) => Mathf.Max(0.1f, 1f + (level - 1) * RewardIncreasePerLevel);

    }
}