using Game.Enemies;

namespace Game.Events
{
    /// <summary>
    /// Враг погиб. Публикует враг, слушает сервис врагов (возврат в пул).
    /// </summary>
    public readonly struct EnemyDiedEvent
    {
        public readonly Enemy Enemy;

        public EnemyDiedEvent(Enemy enemy) => Enemy = enemy;
    }
}
