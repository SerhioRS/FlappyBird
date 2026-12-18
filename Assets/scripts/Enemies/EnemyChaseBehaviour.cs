using Game.Core.Entities;
using Game.Core.States;
using Game.Enemies.States;
using Game.Units;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Отвечает за поведение одного врага через конечный автомат. Удерживает выбранную цель, пока её модель
    /// жива, и переключает состояния ожидания, преследования, атаки, отбрасывания и гибели.
    /// Атаки выполняет отдельная корутина <see cref="Enemy"/>, которая может выбрать другого бойца.
    /// </summary>
    public sealed class EnemyChaseBehaviour
    {
        /// <summary>Экземпляр, которому отправляются команды поворота и скорости.</summary>
        private readonly Enemy _enemy;
        /// <summary>Контекст и автомат состояний конкретной выдачи врага.</summary>
        private readonly EnemyBehaviorContext _context;

        /// <summary>Привязывает поведение к конкретной выдаче врага. До первого тика цель не назначается.</summary>
        /// <param name="enemy">Получатель команд.</param>
        /// <param name="units">Источник доступных бойцов.</param>
        /// <param name="searchRadius">
        /// Дистанция поиска; при неположительном значении реестр снимает ограничение.
        /// </param>
        public EnemyChaseBehaviour(Enemy enemy, EntityRegistry<Unit> units, float searchRadius)
        {
            _enemy = enemy;
            _context = new EnemyBehaviorContext(enemy, units, searchRadius);
        }

        /// <summary>Владелец поведения. По этой ссылке сервис снимает его с обновления при гибели.</summary>
        public Enemy Enemy => _enemy;

        /// <summary>
        /// Выбранный для преследования боец или <c>null</c>. Не гарантирует нахождения в радиусе атаки.
        /// </summary>
        public Unit Target => _context.Target;

        /// <summary>
        /// Выполняет один шаг автомата: проверяет жизненный цикл и отбрасывание, актуализирует цель и
        /// выбирает подходящее состояние движения.
        /// </summary>
        public void Tick()
        {
            if (_enemy == null) return;

            if (!_enemy.IsAlive)
            {
                ChangeState(EnemyStateCache.Dead);
                _context.Machine.Tick(Time.fixedDeltaTime);
                return;
            }

            if (_enemy.IsStaggered)
            {
                // Цель всё равно актуализируем, чтобы после окончания отбрасывания не бежать к погибшему
                // бойцу; движение при этом заменяется затуханием импульса внутри Enemy.SetVelocity.
                _context.UpdateTarget();
                ChangeState(EnemyStateCache.Stagger);
                _context.Machine.Tick(Time.fixedDeltaTime);
                return;
            }

            // Поворот и движение выполняются даже без цели: в этом случае враг возвращается к исходному
            // курсу и идёт вперёд.
            _context.UpdateTarget();

            IState<EnemyBehaviorContext> next;
            if (_context.Target == null)
            {
                next = EnemyStateCache.Wander;
            }
            else if (_context.PlanarDistanceToTarget() <= _enemy.AttackRange)
            {
                next = EnemyStateCache.Attack;
            }
            else
            {
                next = EnemyStateCache.Chase;
            }

            ChangeState(next);
            _context.Machine.Tick(Time.fixedDeltaTime);
        }

        /// <summary>Переводит автомат в новое состояние, если оно ещё не активно.</summary>
        private void ChangeState(IState<EnemyBehaviorContext> next)
        {
            if (_context.Machine.IsIn(next)) return;
            _context.Machine.ChangeState(next);
        }
    }
}
