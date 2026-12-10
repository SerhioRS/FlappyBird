using Game.Buffs;
using Game.Core.Entities;
using Game.Enemies;
using Game.Units;

namespace Game.World
{
    /// <summary>
    /// Индекс всех живых сущностей мира. Создаётся один раз композиционным корнем
    /// и передаётся сервисам. тРазрывае циклические зависимости:
    /// враг не ищет детей игрока, юнит не знает о врагах, оружие не перебирает коллайдеры.
    /// Живёт в геймплейном слое, чтобы Core оставался независимым от домена.
    /// </summary>
    public sealed class EntityIndex
    {
        public EntityRegistry<Unit> Units { get; } = new();
        public EntityRegistry<Enemy> Enemies { get; } = new();
        public EntityRegistry<BuffPickup> Buffs { get; } = new();

        public void Clear()
        {
            Units.Clear();
            Enemies.Clear();
            Buffs.Clear();
        }
    }
}
