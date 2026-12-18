namespace Game.Core.States
{
    /// <summary>
    /// Одно состояние конечного автомата. Контекст хранит данные владельца, а состояние меняет его поведение
    /// на время нахождения в ветке.
    /// </summary>
    /// <typeparam name="TContext">Тип владельца автомата с общими для всех состояний данными.</typeparam>
    public interface IState<in TContext>
    {
        /// <summary>Вызывается один раз при входе в состояние.</summary>
        /// <param name="context">Владелец автомата.</param>
        void Enter(TContext context);

        /// <summary>Вызывается на каждом шаге, пока состояние активно.</summary>
        /// <param name="context">Владелец автомата.</param>
        /// <param name="deltaTime">Длительность шага в секундах.</param>
        void Tick(TContext context, float deltaTime);

        /// <summary>Вызывается один раз при выходе из состояния.</summary>
        /// <param name="context">Владелец автомата.</param>
        void Exit(TContext context);
    }
}
