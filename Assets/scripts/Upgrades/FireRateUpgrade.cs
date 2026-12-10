namespace Game.Upgrades
{
    public sealed class FirerateUpgrade : IUpgrageEffect
    {
        private readonly PlayerUpgrades _upgrades;

        private readonly float _amount;

        public FirerateUpgrade(PlayerUpgrades upgrades, float amount)
        {
            _upgrades = upgrades;
            _amount = amount;
        }

        public void Apply() => _upgrades.AddFireRate(_amount);

        public bool CanApply() => true;
    }
}