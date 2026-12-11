using Game.Configs;
using UnityEngine;

namespace Game.Upgrades
{
    public sealed class PlayerUpgrades
    {
        private float _shopDamageBonus = 0;
        private float _shopFireRateBonus = 0;

        private float _levelDamageBonus = 0f;
        private float _levelFireRateBonus = 0f;
        private float _levelHealthBonus = 0f;
        private float _levelMoveSpeedBonus = 0f;
        private float _levelMoneyBonus = 0f;

        // Базовые статы (читаются из конфига)
        private float _baseCritChance = 0.05f;
        private float _baseCritMultiplier = 1.5f;
        
        // Бонусы критов от магазина
        private float _shopCritChanceBonus = 0f;
        private float _shopCritDamageBonus = 0f;

        // --- СВОЙСТВА ---
        public float DamageMultiplier => 1f + _shopDamageBonus + _levelDamageBonus;
        public float FireRateMultiplier => 1f + _shopFireRateBonus + _levelFireRateBonus;
        public float MoveSpeedMultiplier => 1f + _levelMoveSpeedBonus;
        public float MoneyMultiplier => 1f + _levelMoneyBonus;
        public float HealthMultiplier => 1f + _levelHealthBonus;

        public float CritChance => Mathf.Clamp01(_baseCritChance + _shopCritChanceBonus);
        public float CritMultiplier => _baseCritMultiplier + _shopCritDamageBonus;

        public float ShopDamageBonus => _shopDamageBonus;
        public float ShopFireRateBonus => _shopFireRateBonus;

        // --- МЕТОДЫ ---

        // Инициализация базовых статов из конфига
        public void Init(UnitUpgradeConfig config)
        {
            if (config == null) return;
            _baseCritChance = config.BaseCritChance;
            _baseCritMultiplier = config.BaseCritMultiplier;
        }

        public void AddDamage(float amount) => _shopDamageBonus += amount;
        public void AddFireRate(float amount) => _shopFireRateBonus += amount;
        public void AddCritChance(float amount) => _shopCritChanceBonus += amount;
        public void AddCritDamage(float amount) => _shopCritDamageBonus += amount;

        // Прокачка от уровня
        public void ApplyLevel(int level, UnitUpgradeConfig config)
        {
            if (config == null) return;

            _levelDamageBonus = config.GetDamageMultiplier(level) - 1f;
            _levelFireRateBonus = config.GetFireRateMultiplier(level) - 1f;
            _levelMoveSpeedBonus = config.GetMoveSpeedMultiplier(level) - 1f;
            _levelMoneyBonus = config.GetMoneyMultiplier(level) - 1f;
            
            // Если хочешь, чтобы криты тоже росли от уровня:
            _baseCritChance = config.GetCritChance(level, config.BaseCritChance);
            _baseCritMultiplier = config.GetCritMultiplier(level, config.BaseCritMultiplier);
        }

        // ВОТ ОН, РОДНОЙ! Загрузка бонусов из сохранения
        public void LoadBonuses(float dmg, float fireRate, float savedCritChance, float savedCritDamage)
        {
            _shopDamageBonus = dmg;
            _shopFireRateBonus = fireRate;
            
            // Если в будущем захочешь сохранять и криты, сюда можно добавить:
            _shopCritChanceBonus = savedCritChance;
            _shopCritDamageBonus = savedCritDamage;
        }
    }
}