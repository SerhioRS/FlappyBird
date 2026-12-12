namespace Game.Upgrades
{
    /// <summary>
    /// Увеличивает обычный урон всего отряда. Критическое попадание затем умножает уже изменённое значение.
    /// </summary>
    public sealed class DamageUpgrade : IUpgrageEffect
    {
        /// <summary>Модель, доступная обработчику попаданий всех бойцов.</summary>
        private readonly PlayerUpgrades _upgrades;
        /// <summary>Доля базового урона, добавляемая при каждой оплате.</summary>
        private readonly float _amount;

        /// <summary>Настраивает один повторяемый шаг покупки урона.</summary>
        /// <param name="upgrades">Общие характеристики отряда.</param>
        /// <param name="amount">Прибавка в долях базы, например 0,1 для 10%.</param>
        public DamageUpgrade(PlayerUpgrades upgrades, float amount)
        {
            _upgrades = upgrades;
            _amount = amount;
        }

        /// <summary>Повышает покупную часть множителя урона, не изменяя уровневый бонус.</summary>
        public void Apply() => _upgrades.AddDamage(_amount);

        /// <summary>Проверяет ограничения эффекта до оплаты.</summary>
        /// <returns>Всегда <c>true</c>: число улучшений урона не ограничено самой стратегией.</returns>
        public bool CanApply() => true;
    }
}