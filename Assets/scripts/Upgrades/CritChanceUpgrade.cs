namespace Game.Upgrades
{
    /// <summary>
    /// Покупка фиксированного числа процентных пунктов к вероятности критического попадания всех бойцов.
    /// </summary>
    public sealed class CritChanceUpgrade : IUpgrageEffect
    {
        /// <summary>Общая модель, из которой при каждом попадании читается актуальная вероятность.</summary>
        private readonly PlayerUpgrades _upgrades;
        /// <summary>Прибавка за одну оплату в долях единицы.</summary>
        private readonly float _amount;

        /// <summary>Создаёт эффект карточки без немедленного изменения вероятности.</summary>
        /// <param name="upgrades">Модель отряда текущей сессии.</param>
        /// <param name="amount">Значение 0,05 означает рост, например, с 5% до 10%.</param>
        public CritChanceUpgrade(PlayerUpgrades upgrades, float amount)
        {
            _upgrades = upgrades;
            _amount = amount;
        }

        /// <summary>
        /// Добавляет шаг к накопленной вероятности. Ограничение 100% применяется при чтении итогового
        /// свойства.
        /// </summary>
        public void Apply() => _upgrades.AddCritChance(_amount);

        /// <summary>Проверяет доступность эффекта без проверки баланса.</summary>
        /// <returns>Всегда <c>true</c>, даже при уже достигнутой итоговой вероятности 100%.</returns>
        public bool CanApply() => true;
    }
}