using Game.Core.States;
using UnityEngine;

namespace Game.Units.States
{
    /// <summary>
    /// Данные одного ведомого бойца: ссылка на юнита, текущая позиция в строю и автомат состояний поведения.
    /// </summary>
    public sealed class AllyFollowerContext
    {
        /// <summary>Ведомый боец, которым управляет этот контекст.</summary>
        public readonly Unit Unit;
        /// <summary>Номер выдачи бойца из пула для обнаружения повторного использования компонента.</summary>
        public readonly int SpawnSerial;
        /// <summary>Сервис, предоставляющий расчёт скорости и препятствий.</summary>
        public readonly UnitFollowService Service;
        /// <summary>Автомат состояний этого ведомого.</summary>
        public readonly StateMachine<AllyFollowerContext> Machine;

        /// <summary>Порядковый номер ведомого среди всех союзников (0 — первый ведомый).</summary>
        public int Index;
        /// <summary>Общее число ведомых в текущем строю.</summary>
        public int FollowerCount;
        /// <summary>Текущий лидер отряда.</summary>
        public Unit Leader;
        /// <summary>Позиция лидера в начале шага.</summary>
        public Vector3 LeaderPosition;
        /// <summary>Направление строя — движение лидера либо его взгляд.</summary>
        public Vector3 LeaderForward = Vector3.forward;
        /// <summary>Мировая точка, которую должен занимать ведомый.</summary>
        public Vector3 SlotPosition;
        /// <summary>Желаемая скорость, рассчитанная активным состоянием.</summary>
        public Vector3 DesiredVelocity;
        /// <summary>Горизонтальная дистанция до лидера.</summary>
        public float LeaderDistance;
        /// <summary>Горизонтальная дистанция до своей точки строя.</summary>
        public float SlotDistance;
        /// <summary>Предел скорости, который выставляет активное состояние.</summary>
        public float MaxSpeed = 1f;
        /// <summary>Запрос на мгновенный перенос к строю при сильном отставании.</summary>
        public bool TeleportRequested;

        /// <summary>Создаёт контекст и запускает его с состояния сопровождения.</summary>
        public AllyFollowerContext(Unit unit, UnitFollowService service)
        {
            Unit = unit;
            SpawnSerial = unit.SpawnSerial;
            Service = service;
            Machine = new StateMachine<AllyFollowerContext>(this);
            Machine.ChangeState(AllyStateCache.Escort);
        }

        /// <summary>Сбрасывает временные команды перед новым физическим шагом.</summary>
        public void ResetTick()
        {
            DesiredVelocity = Vector3.zero;
            TeleportRequested = false;
        }

        /// <summary>Пересчитывает дистанции до лидера и точки строя по фактическим позициям.</summary>
        public void UpdateMetrics()
        {
            Vector3 position = Unit.transform.position;

            Vector3 toLeader = LeaderPosition - position;
            toLeader.y = 0f;
            LeaderDistance = toLeader.magnitude;

            Vector3 toSlot = SlotPosition - position;
            toSlot.y = 0f;
            SlotDistance = toSlot.magnitude;
        }

        /// <summary>Переводит автомат в указанное состояние, если оно ещё не активно.</summary>
        public void SetState(IState<AllyFollowerContext> state)
        {
            if (Machine.IsIn(state)) return;
            Machine.ChangeState(state);
        }
    }

    /// <summary>Кэш общих экземпляров состояний ведомых: состояния не хранят собственных данных.</summary>
    public static class AllyStateCache
    {
        public static readonly AllyEscortState Escort = new();
        public static readonly AllyCatchUpState CatchUp = new();
        public static readonly AllyCombatState Combat = new();
    }

    /// <summary>Обычное сопровождение: ведомый плавно занимает свою точку в строю позади лидера.</summary>
    public sealed class AllyEscortState : IState<AllyFollowerContext>
    {
        /// <inheritdoc/>
        public void Enter(AllyFollowerContext context) { }

        /// <inheritdoc/>
        public void Tick(AllyFollowerContext context, float deltaTime)
        {
            context.DesiredVelocity = context.Service.ComputeEscortVelocity(context);
        }

        /// <inheritdoc/>
        public void Exit(AllyFollowerContext context) { }
    }

    /// <summary>Догоняющее состояние: при сильном отрыве ведомый ускоряется и при необходимости переносится к строю.</summary>
    public sealed class AllyCatchUpState : IState<AllyFollowerContext>
    {
        /// <inheritdoc/>
        public void Enter(AllyFollowerContext context) { }

        /// <inheritdoc/>
        public void Tick(AllyFollowerContext context, float deltaTime)
        {
            context.DesiredVelocity = context.Service.ComputeCatchUpVelocity(context);
        }

        /// <inheritdoc/>
        public void Exit(AllyFollowerContext context) { }
    }

    /// <summary>Бой с целью: ведомый остаётся рядом со своей точкой строя, стрейфит и не мешает лидеру.</summary>
    public sealed class AllyCombatState : IState<AllyFollowerContext>
    {
        /// <inheritdoc/>
        public void Enter(AllyFollowerContext context) { }

        /// <inheritdoc/>
        public void Tick(AllyFollowerContext context, float deltaTime)
        {
            context.DesiredVelocity = context.Service.ComputeCombatVelocity(context);
        }

        /// <inheritdoc/>
        public void Exit(AllyFollowerContext context) { }
    }
}
