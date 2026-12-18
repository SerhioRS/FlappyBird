using Game.Core.Entities;
using Game.Core.States;
using Game.Units;
using UnityEngine;

namespace Game.Enemies.States
{
    /// <summary>
    /// Общие данные автомата одного противника: владелец, реестр целей, выбранная жертва и автомат состояний.
    /// Состояния меняют поведение врага, но не хранят собственного изменяемого состояния.
    /// </summary>
    public sealed class EnemyBehaviorContext
    {
        /// <summary>Экземпляр, которому отправляются команды поворота и скорости.</summary>
        public readonly Enemy Enemy;
        /// <summary>Общий реестр бойцов для повторного поиска после потери цели.</summary>
        public readonly EntityRegistry<Unit> Units;
        /// <summary>Радиус первоначального захвата, не расстояние остановки и не предел преследования.</summary>
        public readonly float SearchRadius;
        /// <summary>Автомат состояний этого поведения.</summary>
        public readonly StateMachine<EnemyBehaviorContext> Machine;

        /// <summary>Выбранный для преследования боец либо <c>null</c>.</summary>
        public Unit Target { get; private set; }

        /// <summary>Создаёт контекст и связывает его с отдельным автоматом.</summary>
        public EnemyBehaviorContext(Enemy enemy, EntityRegistry<Unit> units, float searchRadius)
        {
            Enemy = enemy;
            Units = units;
            SearchRadius = searchRadius;
            Machine = new StateMachine<EnemyBehaviorContext>(this);
        }

        /// <summary>Сохраняет живую цель либо ищет ближайшего доступного бойца в реестре.</summary>
        public void UpdateTarget()
        {
            // Не сравниваем расстояния повторно, если цель жива. Выход за радиус, появление более близкого
            // бойца и удаление без потери HP сами по себе не сбрасывают ссылку.
            if (Target != null && Target.IsAlive) return;
            Target = Units != null
                ? Units.FindNearest(Enemy.transform.position, SearchRadius, unit => unit.IsAlive)
                : null;
        }

        /// <summary>Поворачивает врага к выбранной жертве или возвращает к углу ожидания.</summary>
        public void FaceTarget()
        {
            if (Target == null)
            {
                Enemy.ResetFacing();
                return;
            }

            Enemy.LookAt(Target.transform.position);
        }

        /// <summary>Горизонтальная дистанция до выбранной жертвы; при отсутствии цели возвращает бесконечность.</summary>
        public float PlanarDistanceToTarget()
        {
            if (Target == null) return float.PositiveInfinity;

            Vector3 offset = Target.transform.position - Enemy.transform.position;
            offset.y = 0f;
            return offset.magnitude;
        }

        /// <summary>Без цели идёт вперёд по текущему направлению модели.</summary>
        public void MoveForward() =>
            Enemy.SetVelocity(Enemy.transform.forward * Enemy.Config.MoveSpeed);

        /// <summary>Ведёт врага к жертве по плоскости XZ и останавливается в радиусе атаки.</summary>
        public void MoveTowardTarget()
        {
            if (Target == null)
            {
                MoveForward();
                return;
            }

            Vector3 offset = Target.transform.position - Enemy.transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance <= Enemy.AttackRange)
            {
                // Даже нулевая команда проходит через SetVelocity: именно там отсчитывается оставшееся
                // время отбрасывания.
                Enemy.SetVelocity(Vector3.zero);
                return;
            }

            Enemy.SetVelocity(offset / distance * Enemy.Config.MoveSpeed);
        }

        /// <summary>
        /// Передаёт нулевую команду через <see cref="Enemy.SetVelocity"/>, чтобы во время отбрасывания
        /// продолжил отсчитываться его таймер и гасилась горизонтальная скорость.
        /// </summary>
        public void Stop() => Enemy.SetVelocity(Vector3.zero);

        /// <summary>Останавливает физическое тело, если оно ещё не переведено в кинематический режим смертью.</summary>
        public void StopPhysicalBody()
        {
            if (Enemy == null) return;
            if (Enemy.Body == null || Enemy.Body.isKinematic) return;
            Enemy.SetVelocity(Vector3.zero);
        }
    }

    /// <summary>Кэш общих экземпляров состояний противников: состояния не хранят собственных данных.</summary>
    public static class EnemyStateCache
    {
        public static readonly EnemyWanderState Wander = new();
        public static readonly EnemyChaseState Chase = new();
        public static readonly EnemyAttackState Attack = new();
        public static readonly EnemyStaggerState Stagger = new();
        public static readonly EnemyDeadState Dead = new();
    }

    /// <summary>Свободное движение без цели: враг сохраняет угол ожидания и идёт вперёд.</summary>
    public sealed class EnemyWanderState : IState<EnemyBehaviorContext>
    {
        /// <inheritdoc/>
        public void Enter(EnemyBehaviorContext context) { }

        /// <inheritdoc/>
        public void Tick(EnemyBehaviorContext context, float deltaTime)
        {
            context.FaceTarget();
            context.MoveTowardTarget();
        }

        /// <inheritdoc/>
        public void Exit(EnemyBehaviorContext context) { }
    }

    /// <summary>Преследование выбранной жертвы до входа в радиус атаки.</summary>
    public sealed class EnemyChaseState : IState<EnemyBehaviorContext>
    {
        /// <inheritdoc/>
        public void Enter(EnemyBehaviorContext context) { }

        /// <inheritdoc/>
        public void Tick(EnemyBehaviorContext context, float deltaTime)
        {
            context.FaceTarget();
            context.MoveTowardTarget();
        }

        /// <inheritdoc/>
        public void Exit(EnemyBehaviorContext context) { }
    }

    /// <summary>Жертва в радиусе атаки: враг продолжает смотреть на неё и останавливает движение.</summary>
    public sealed class EnemyAttackState : IState<EnemyBehaviorContext>
    {
        /// <inheritdoc/>
        public void Enter(EnemyBehaviorContext context) { }

        /// <inheritdoc/>
        public void Tick(EnemyBehaviorContext context, float deltaTime)
        {
            context.FaceTarget();
            context.Stop();
        }

        /// <inheritdoc/>
        public void Exit(EnemyBehaviorContext context) { }
    }

    /// <summary>
    /// Окно отбрасывания после попадания. Команда скорости остаётся нулевой, но проходит через
    /// <see cref="Enemy.SetVelocity"/>, который уменьшает таймер и гасит горизонтальную скорость тела.
    /// </summary>
    public sealed class EnemyStaggerState : IState<EnemyBehaviorContext>
    {
        /// <inheritdoc/>
        public void Enter(EnemyBehaviorContext context) { }

        /// <inheritdoc/>
        public void Tick(EnemyBehaviorContext context, float deltaTime)
        {
            context.FaceTarget();
            context.Stop();
        }

        /// <inheritdoc/>
        public void Exit(EnemyBehaviorContext context) { }
    }

    /// <summary>Погибший враг больше не получает команд движения и поворота.</summary>
    public sealed class EnemyDeadState : IState<EnemyBehaviorContext>
    {
        /// <inheritdoc/>
        public void Enter(EnemyBehaviorContext context) => context.StopPhysicalBody();

        /// <inheritdoc/>
        public void Tick(EnemyBehaviorContext context, float deltaTime) { }

        /// <inheritdoc/>
        public void Exit(EnemyBehaviorContext context) { }
    }
}
