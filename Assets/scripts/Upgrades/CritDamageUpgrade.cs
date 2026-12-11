namespace Game.Upgrades
{
    /// <summary>
    /// Улучшение: увеличивает множитель критического урона.
    /// </summary>
    public sealed class CritDamageUpgrade : IUpgrageEffect
    {
        private readonly PlayerUpgrades _upgrades;
        private readonly float _amount;

        public CritDamageUpgrade(PlayerUpgrades upgrades, float amount)
        {
            _upgrades = upgrades;
            _amount = amount;
        }

        public void Apply() => _upgrades.AddCritDamage(_amount);

        public bool CanApply() => true;
    }
}