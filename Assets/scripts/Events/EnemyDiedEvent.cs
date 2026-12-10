using Game.Enemies;

namespace Game.Events
{
    /// <summary>
    /// Враг погиб. Публикует враг, слушает сервис врагов (возврат в пул).
    /// </summary>
    public readonly struct EnemyDiedEvent
    {
        public readonly Enemy Enemy;
        public readonly int Reward;
        public EnemyDiedEvent(Enemy enemy, int reward) { Enemy = enemy; Reward = reward;}
    }
}
