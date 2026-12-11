namespace Game.Upgrades
{
    /// <summary>
    /// Улучшение: увеличивает шанс критического удара.
    /// </summary>
    public sealed class CritChanceUpgrade : IUpgrageEffect
    {
        private readonly PlayerUpgrades _upgrades;
        private readonly float _amount;

        public CritChanceUpgrade(PlayerUpgrades upgrades, float amount)
        {
            _upgrades = upgrades;
            _amount = amount;
        }

        public void Apply() => _upgrades.AddCritChance(_amount);

        public bool CanApply() => true;
    }
}