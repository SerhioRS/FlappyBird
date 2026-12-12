using Game.Buffs;
using Game.Core.Entities;
using Game.Enemies;
using Game.Units;

namespace Game.World
{
    /// <summary>
    /// Собирает три типизированных реестра одного игрового мира. Именно слой <c>Game.World</c> выбирает
    /// конкретные компоненты; универсальный <c>EntityRegistry&lt;T&gt;</c> из Core о них не знает.
    /// </summary>
    /// <remarks>
    /// Сервисы записывают изменения в свои реестры. Остальные системы получают те же экземпляры и видят
    /// актуальный состав без поиска по сцене.
    /// </remarks>
    public sealed class EntityIndex
    {
        /// <summary>Бойцы отряда в порядке регистрации. Первый используется миникартой как центр обзора.</summary>
        public EntityRegistry<Unit> Units { get; } = new();

        /// <summary>Противники, доступные для выбора цели и определения владельца коллайдера.</summary>
        public EntityRegistry<Enemy> Enemies { get; } = new();

        /// <summary>Выданные бонусы, по которым обработчик попаданий распознаёт изменение заряда.</summary>
        public EntityRegistry<BuffPickup> Buffs { get; } = new();

        /// <summary>
        /// Очищает все три реестра, сохраняя сами объекты реестров. Не возвращает компоненты в пулы и не
        /// посылает событий смерти.
        /// </summary>
        public void Clear()
        {
            // Очищаем содержимое на месте: у сервисов могут оставаться ссылки не на индекс, а
            // непосредственно на Units, Enemies или Buffs.
            Units.Clear();
            Enemies.Clear();
            Buffs.Clear();
        }
    }
}
