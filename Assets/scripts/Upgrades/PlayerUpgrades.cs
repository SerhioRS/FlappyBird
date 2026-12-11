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


        public float DamageMultiplier => 1f + _shopDamageBonus + _levelDamageBonus;
        public float FireRateMultiplier => 1f + _shopFireRateBonus + _levelFireRateBonus;
        public float MoveSpeedMultiplier => 1f + _levelMoveSpeedBonus;
        public float MoneyMultiplier => 1f + _levelMoneyBonus;
        public float HealthMultiplier => 1f + _levelHealthBonus;

        public float ShopDamageBonus => _shopDamageBonus;
        public float ShopFireRateBonus => _shopFireRateBonus;

        public void AddDamage(float amount) => _shopDamageBonus += amount;
        public void AddFireRate(float amount) => _shopFireRateBonus += amount;

        public void ApplyLevel(int level, UnitUpgradeConfig config)
        {
            if (config == null) return;

            _levelDamageBonus = config.GetDamageMultiplier(level) - 1f;
            _levelFireRateBonus = config.GetFireRateMultiplier(level) - 1f;
            _levelMoveSpeedBonus = config.GetMoveSpeedMultiplier(level) - 1f;
            _levelMoneyBonus = config.GetMoneyMultiplier(level) - 1f;
            
            
            //_levelHealthBonus = config.GetHealthMultiplier(level) - 1f;
        }

        public void LoadBonuses(float dmg, float fireRate)
        {
            _shopDamageBonus = dmg;
            _shopFireRateBonus = fireRate;
        }
    }
}