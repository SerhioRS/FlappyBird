using Game.Units;
using UnityEngine;

namespace Game.Upgrades
{
    /// <summary>
    /// Покупка одного бойца. В отличие от числовых улучшений, меняет только состав текущего отряда и требует
    /// свободного места.
    /// </summary>
    public sealed class SpawnUnitUpgrade : IUpgrageEffect
    {
        /// <summary>Сервис, который знает лимит и выполняет размещение бойца.</summary>
        private readonly UnitService _units;
        /// <summary>Трансформ опорной точки. Положение считывается при покупке, а не при создании товара.</summary>
        private readonly Transform _spawnpoint;

        /// <summary>Связывает карточку найма со сценой, не создавая бойца при регистрации.</summary>
        /// <param name="units">Владелец текущего отряда.</param>
        /// <param name="spawnPoint">
        /// Опора для размещения первого бойца; при наличии лидера отсчёт пойдёт от него.
        /// </param>
        public SpawnUnitUpgrade(UnitService units, Transform spawnPoint)
        {
            _units = units;
            _spawnpoint = spawnPoint;
        }

        /// <summary>Сверяет текущее число участников с лимитом отряда до списания монет.</summary>
        /// <returns><c>true</c>, если в отряде есть хотя бы одно место.</returns>
        public bool CanApply() => _units.HasFreeSlot;

        /// <summary>
        /// Запрашивает одну выдачу у сервиса после успешной оплаты. Повторной проверки лимита внутри метода
        /// нет.
        /// </summary>
        public void Apply() => _units.Spawn(_spawnpoint.position);
    }
}