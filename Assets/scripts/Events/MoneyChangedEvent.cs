namespace Game.Events
{
    /// <summary>
    /// Снимок баланса после успешной операции. Интерфейс выводит остаток как есть и отдельно анимирует
    /// изменение, не повторяя арифметику кошелька.
    /// </summary>
    public readonly struct MoneyChangedEvent
    {
        /// <summary>Итоговый баланс после начисления или списания.</summary>
        public readonly int Current;
        /// <summary>Изменение со знаком: доход положителен, расход отрицателен.</summary>
        public readonly int Delta;

        /// <summary>Фиксирует результат одной операции кошелька.</summary>
        /// <param name="current">Новое общее число монет.</param>
        /// <param name="delta">Разница между новым и предыдущим балансом.</param>
        public MoneyChangedEvent(int current, int delta)
        {
            Current = current;
            Delta = delta;
        }
    }
}