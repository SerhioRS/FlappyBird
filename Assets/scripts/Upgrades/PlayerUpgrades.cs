namespace Game.Upgrades
{
    public sealed class PlayerUpgrades
    {
        public float DamageMultiplier {get; private set;} = 0.001f;
        public float FireRateMultiplier {get; private set;} = 0.001f;

        public void AddDamage(float amount) => DamageMultiplier += amount;
        public void AddFireRate(float amount) => FireRateMultiplier += amount;
    }
}