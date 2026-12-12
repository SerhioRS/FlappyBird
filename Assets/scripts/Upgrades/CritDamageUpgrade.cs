namespace Game.Upgrades
{
    /// <summary>
    /// Повышает множитель, применяемый только при критическом попадании. Не влияет на вероятность его
    /// возникновения.
    /// </summary>
    public sealed class CritDamageUpgrade : IUpgrageEffect
    {
        /// <summary>Источник общего критического множителя отряда.</summary>
        private readonly PlayerUpgrades _upgrades;
        /// <summary>Абсолютная прибавка к множителю за одну покупку.</summary>
        private readonly float _amount;

        /// <summary>Запоминает получателя и величину изменения.</summary>
        /// <param name="upgrades">Модель улучшений текущего отряда.</param>
        /// <param name="amount">Шаг множителя: 0,25 прибавит четверть обычного урона к критическому.</param>
        public CritDamageUpgrade(PlayerUpgrades upgrades, float amount)
        {
            _upgrades = upgrades;
            _amount = amount;
        }

        /// <summary>Передаёт модели одну прибавку к критическому множителю, не меняя базовый урон.</summary>
        public void Apply() => _upgrades.AddCritDamage(_amount);

        /// <summary>Проверяет наличие ограничений на критический множитель.</summary>
        /// <returns>Всегда <c>true</c>: верхний предел для этой покупки не задан.</returns>
        public bool CanApply() => true;
    }
}