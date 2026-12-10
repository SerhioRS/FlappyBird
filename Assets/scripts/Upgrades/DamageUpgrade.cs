namespace Game.Upgrades
{
    public sealed class DamageUpgrade : IUpgrageEffect
    {
        private readonly PlayerUpgrades _upgrades;
        private readonly float _amount;

        public DamageUpgrade(PlayerUpgrades upgrades, float amount)
        {
            _upgrades = upgrades;
            _amount = amount;
        }

        public void Apply() => _upgrades.AddDamage(_amount);

        public bool CanApply() => true;
    }
}