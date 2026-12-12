using Game.Units;

namespace Game.Events
{
    /// <summary>
    /// Боец завершает <c>Compose</c>. Событие приходит до добавления в список отряда и реестр; уже
    /// существующие противники используют переданную ссылку для настройки столкновений.
    /// </summary>
    public readonly struct UnitSpawnedEvent
    {
        /// <summary>Боец с подготовленными коллайдерами и восстановленным здоровьем.</summary>
        public readonly Units.Unit Unit;

        /// <summary>Сообщает о конкретной выдаче, в том числе повторной выдаче из пула.</summary>
        /// <param name="unit">Вновь активированный участник отряда.</param>
        public UnitSpawnedEvent(Unit unit) => Unit = unit;
    }

    /// <summary>
    /// Снимок HP бойца для наблюдателей. В начале жизни приходит от <c>Health.ResetTo</c> и повторно после
    /// сообщения о появлении, поэтому не является счётчиком полученных ударов.
    /// </summary>
    public readonly struct UnitHealthChangedEvent
    {
        /// <summary>Владелец модели, для которой зафиксировано состояние.</summary>
        public readonly Units.Unit Unit;
        /// <summary>Текущее число HP в момент публикации, не величина изменения.</summary>
        public readonly float Current;
        /// <summary>Верхняя граница из той же модели в момент публикации.</summary>
        public readonly float Max;

        /// <summary>Копирует обе величины, чтобы получателю не пришлось заново читать изменяемую модель.</summary>
        /// <param name="unit">Боец, у которого изменилось состояние.</param>
        /// <param name="current">Текущее здоровье в очках.</param>
        /// <param name="max">Максимум здоровья на этот момент.</param>
        public UnitHealthChangedEvent(Units.Unit unit, float current, float max)
        {
            Unit = unit;
            Current = current;
            Max = max;
        }
    }
}