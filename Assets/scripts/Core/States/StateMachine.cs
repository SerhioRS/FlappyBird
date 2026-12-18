namespace Game.Core.States
{
    /// <summary>
    /// Универсальный конечный автомат с одним активным состоянием. Не знает о Unity и конкретных сущностях:
    /// владелец передаёт себя как контекст и сам выбирает моменты переходов.
    /// </summary>
    /// <typeparam name="TContext">Тип контекста, общего для состояний.</typeparam>
    public sealed class StateMachine<TContext>
    {
        /// <summary>Владелец, передаваемый во все вызовы состояний.</summary>
        private readonly TContext _context;

        /// <summary>Активное состояние либо <c>null</c> до первого перехода.</summary>
        private IState<TContext> _current;

        /// <summary>Создаёт автомат для указанного контекста без начального состояния.</summary>
        /// <param name="context">Владелец автомата.</param>
        public StateMachine(TContext context)
        {
            _context = context;
        }

        /// <summary>Текущее активное состояние или <c>null</c>.</summary>
        public IState<TContext> Current => _current;

        /// <summary>
        /// Меняет активное состояние. Повторный переход в то же состояние игнорируется, чтобы не вызывать
        /// лишние <c>Exit</c>/<c>Enter</c> на каждом шаге.
        /// </summary>
        /// <param name="next">Новое состояние; <c>null</c> останавливает автомат.</param>
        public void ChangeState(IState<TContext> next)
        {
            if (ReferenceEquals(_current, next)) return;

            _current?.Exit(_context);
            _current = next;
            _current?.Enter(_context);
        }

        /// <summary>Продвигает активное состояние на один шаг.</summary>
        /// <param name="deltaTime">Длительность шага в секундах.</param>
        public void Tick(float deltaTime)
        {
            _current?.Tick(_context, deltaTime);
        }

        /// <summary>Проверяет, совпадает ли активное состояние с переданным экземпляром.</summary>
        /// <param name="state">Состояние для сравнения по ссылке.</param>
        public bool IsIn(IState<TContext> state) => ReferenceEquals(_current, state);

        /// <summary>Вызывает выход из текущего состояния и очищает ссылку.</summary>
        public void Stop()
        {
            _current?.Exit(_context);
            _current = null;
        }
    }
}
