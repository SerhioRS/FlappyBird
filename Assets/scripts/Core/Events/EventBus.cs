using System;
using System.Collections.Generic;

namespace Game.Core.Events
{
    /// <summary>
    /// Шина событий: единственный канал связи между системами.
    /// Системы не держат ссылок друг на друга — только публикуют и слушают факты.
    /// </summary>
    public interface IEventBus
    {
        void Subscribe<TEvent>(Action<TEvent> handler);
        void Unsubscribe<TEvent>(Action<TEvent> handler);
        void Publish<TEvent>(TEvent gameEvent);
    }

    /// <summary>
    /// Реализация <see cref="IEventBus"/> на словаре типов событий.
    /// </summary>
    public sealed class EventBus : IEventBus
    {
        private readonly Dictionary<Type, Delegate> _handlers = new();

        public void Subscribe<TEvent>(Action<TEvent> handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            Type key = typeof(TEvent);
            _handlers[key] = _handlers.TryGetValue(key, out Delegate existing)
                ? Delegate.Combine(existing, handler)
                : handler;
        }

        public void Unsubscribe<TEvent>(Action<TEvent> handler)
        {
            if (handler == null) return;

            Type key = typeof(TEvent);
            if (!_handlers.TryGetValue(key, out Delegate existing)) return;

            Delegate remaining = Delegate.Remove(existing, handler);

            if (remaining == null) _handlers.Remove(key);
            else _handlers[key] = remaining;
        }

        public void Publish<TEvent>(TEvent gameEvent)
        {
            if (_handlers.TryGetValue(typeof(TEvent), out Delegate existing))
            {
                (existing as Action<TEvent>)?.Invoke(gameEvent);
            }
        }
    }
}
