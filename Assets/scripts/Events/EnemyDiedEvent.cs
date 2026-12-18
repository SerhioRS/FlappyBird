using Game.Enemies;
using Game.Units;
using UnityEngine;

namespace Game.Events
{
    /// <summary>
    /// Факт гибели врага для сервиса противников, кошелька и опыта. Награды и позиция скопированы до
    /// публикации: даже после возврата экземпляра в пул слушатели получают те же значения.
    /// </summary>
    public readonly struct EnemyDiedEvent
    {
        /// <summary>Выбывший противник. Сервис использует ссылку для удаления поведения и записи реестра.</summary>
        public readonly Enemy Enemy;
        /// <summary>Округлённые монеты с учётом сложности, но ещё без множителя дохода игрока.</summary>
        public readonly int Reward;
        /// <summary>
        /// Опыт с учётом сложности врага. При публикации уже округлён, хотя хранится как <c>float</c>.
        /// </summary>
        public readonly float ExpReward;
        /// <summary>Мировая позиция в момент гибели для кровяных эффектов и декалей.</summary>
        public readonly Vector3 Position;
        /// <summary>Боец, нанёсший последний удар, либо <c>null</c>, если источник неизвестен.</summary>
        public readonly Unit Killer;

        /// <summary>Связывает выбывший экземпляр с рассчитанными наградами за одну жизнь.</summary>
        /// <param name="enemy">Противник, чья модель сообщила о смерти.</param>
        /// <param name="reward">Промежуточная денежная награда.</param>
        /// <param name="expReward">Количество опыта для <c>ExpirianceService.AddExp</c>.</param>
        /// <param name="position">Позиция врага до возможного возврата в пул.</param>
        /// <param name="killer">Стрелявший боец для начисления личного опыта.</param>
        public EnemyDiedEvent(Enemy enemy, int reward, float expReward, Vector3 position, Unit killer = null)
        {
            Enemy = enemy;
            Reward = reward;
            ExpReward = expReward;
            Position = position;
            Killer = killer;
        }
    }
}
