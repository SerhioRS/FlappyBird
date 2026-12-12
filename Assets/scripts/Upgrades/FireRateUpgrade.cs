namespace Game.Upgrades
{
    /// <summary>
    /// Увеличивает коэффициент, который компонент стрельбы вычитает из базового интервала. Число берётся из
    /// параметра эффекта, а не из подписи товара.
    /// </summary>
    public sealed class FirerateUpgrade : IUpgrageEffect
    {
        /// <summary>Модель, из которой оружие каждого бойца получает коэффициент задержки.</summary>
        private readonly PlayerUpgrades _upgrades;

        /// <summary>Прибавка к коэффициенту за одну оплату, не готовый процент.</summary>
        private readonly float _amount;

        /// <summary>Подготавливает повторяемый эффект скорострельности.</summary>
        /// <param name="upgrades">Общая модель улучшений.</param>
        /// <param name="amount">Абсолютный шаг для <c>PlayerUpgrades.AddFireRate</c>.</param>
        public FirerateUpgrade(PlayerUpgrades upgrades, float amount)
        {
            _upgrades = upgrades;
            _amount = amount;
        }

        /// <summary>
        /// Прибавляет один шаг. Новое значение будет прочитано при следующей проверке таймера стрельбы.
        /// </summary>
        public void Apply() => _upgrades.AddFireRate(_amount);

        /// <summary>Проверяет доступность покупки независимо от достигнутого интервала.</summary>
        /// <returns>Всегда <c>true</c>, даже если фактическая задержка уже ограничена снизу.</returns>
        public bool CanApply() => true;
    }
}