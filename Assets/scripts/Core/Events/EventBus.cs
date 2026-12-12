using System;
using System.Collections.Generic;

namespace Game.Core.Events
{
    /// <summary>
    /// Канал для фактов, которым может соответствовать несколько независимых реакций. Отправителю достаточно
    /// знать тип и данные сообщения, а не состав подписчиков.
    /// </summary>
    public interface IEventBus
    {
        /// <summary>Регистрирует реакцию на сообщения указанного типа.</summary>
        /// <typeparam name="TEvent">Точный тип события, общий для издателя и слушателя.</typeparam>
        /// <param name="handler">Обработчик; для последующей отписки нужна эквивалентная ссылка на делегат.</param>
        void Subscribe<TEvent>(Action<TEvent> handler);

        /// <summary>Снимает регистрацию обработчика, не затрагивая другие типы событий.</summary>
        /// <typeparam name="TEvent">Тип, с которым была выполнена подписка.</typeparam>
        /// <param name="handler">Ранее зарегистрированный обработчик.</param>
        void Unsubscribe<TEvent>(Action<TEvent> handler);

        /// <summary>Передаёт событие подписчикам его типа.</summary>
        /// <typeparam name="TEvent">Тип, по которому будут выбраны обработчики.</typeparam>
        /// <param name="gameEvent">Снимок данных, подготовленный издателем.</param>
        void Publish<TEvent>(TEvent gameEvent);
    }

    /// <summary>
    /// Синхронная реализация <see cref="IEventBus"/>. Каждый тип сопоставлен с цепочкой делегатов, вызываемых
    /// в порядке подписки. Очереди между кадрами и хранения истории нет.
    /// </summary>
    /// <remarks>
    /// Обработчик может сразу опубликовать другое событие. Вложенный вызов завершится до продолжения исходной
    /// цепочки; исключения обработчиков шина не перехватывает.
    /// </remarks>
    public sealed class EventBus : IEventBus
    {
        /// <summary>
        /// Ключ — точный тип сообщения, значение — совместимый с ним делегат <c>Action&lt;TEvent&gt;</c>.
        /// </summary>
        private readonly Dictionary<Type, Delegate> _handlers = new();

        /// <summary>
        /// Добавляет получателя в конец цепочки. Повторная регистрация приводит к повторному вызову.
        /// </summary>
        /// <typeparam name="TEvent">Тип сообщения, служащий ключом словаря.</typeparam>
        /// <param name="handler">Синхронная реакция на одно сообщение.</param>
        /// <exception cref="ArgumentNullException">Вместо обработчика передан <c>null</c>.</exception>
        public void Subscribe<TEvent>(Action<TEvent> handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            // Первая подписка сразу становится значением словаря. Для следующих Combine создаёт новую
            // цепочку, не изменяя ту, которая могла уже начать рассылку.
            Type key = typeof(TEvent);
            _handlers[key] = _handlers.TryGetValue(key, out Delegate existing)
                ? Delegate.Combine(existing, handler)
                : handler;
        }

        /// <summary>Снимает последнее совпадение делегата. Пустая ссылка и отсутствие подписки безопасны.</summary>
        /// <typeparam name="TEvent">Тип, под которым был записан обработчик.</typeparam>
        /// <param name="handler">Делегат с тем же методом и получателем, что при подписке.</param>
        public void Unsubscribe<TEvent>(Action<TEvent> handler)
        {
            if (handler == null) return;

            Type key = typeof(TEvent);
            if (!_handlers.TryGetValue(key, out Delegate existing)) return;

            // Remove возвращает новую цепочку. Когда удалён последний слушатель, ключ тоже больше не нужен.
            Delegate remaining = Delegate.Remove(existing, handler);

            if (remaining == null) _handlers.Remove(key);
            else _handlers[key] = remaining;
        }

        /// <summary>
        /// Немедленно вызывает цепочку для точного типа сообщения; при отсутствии слушателей ничего не
        /// делает.
        /// </summary>
        /// <typeparam name="TEvent">
        /// Тип, выбранный при вызове. Базовые типы и интерфейсы автоматически не обходятся.
        /// </typeparam>
        /// <param name="gameEvent">Данные, которые будут переданы каждому получателю.</param>
        public void Publish<TEvent>(TEvent gameEvent)
        {
            // Локальная ссылка фиксирует цепочку на время вызова. Отписка внутри реакции меняет последующие
            // публикации, но не прерывает текущий обход.
            if (_handlers.TryGetValue(typeof(TEvent), out Delegate existing))
            {
                (existing as Action<TEvent>)?.Invoke(gameEvent);
            }
        }
    }
}
