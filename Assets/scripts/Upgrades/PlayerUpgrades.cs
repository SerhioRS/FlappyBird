namespace Game.Upgrades
{
    public sealed class PlayerUpgrades
    {
        private float _shopDamageBonus = 0;
        private float _shopFireRateBonus = 0;

        private float _levelDamageBonus = 0f;
         private float _levelFireRateBonus = 0.004f;
        private float _levelHealthBonus = 0f;

        public float DamageMultiplier => 1f + _shopDamageBonus + _levelDamageBonus;
        public float FireRateMultiplier => 0.001f + _shopFireRateBonus + _levelFireRateBonus;
        public float HealthMultiplier => 1f + _levelHealthBonus;

        public float ShopDamageBonus => _shopDamageBonus;
        public float ShopFireRateBonus => _shopFireRateBonus;

        public void AddDamage(float amount) => _shopDamageBonus += amount;
        public void AddFireRate(float amount) => _shopFireRateBonus += amount;

         public void ApplyLevel(int level)
        {
            _levelDamageBonus = (level - 1) * 0.10f;
            _levelHealthBonus = (level - 1) * 0.15f;
            _levelFireRateBonus = (level - 1) * 0.002f;
        }

        public void LoadBonuses(float dmg, float fireRate)
        {
            _shopDamageBonus = dmg;
            _shopFireRateBonus = fireRate;
        }
    }
}