using System;
using UnityEngine;

namespace Game.Core.Loop
{
    /// <summary>
    /// Адаптер Unity для <see cref="IGameLoop"/>. Рассылает два вида тиков сервисам сцены, не подменяя
    /// собственные <c>Update</c> представлений, корутины и <c>LateUpdate</c> камеры.
    /// </summary>
    public sealed class GameLoop : MonoBehaviour, IGameLoop
    {
        /// <summary>Время кадра для таймеров появления врагов и бонусов.</summary>
        public event Action<float> Updated;

        /// <summary>Фиксированный шаг для управления, выбора целей, преследования и следования за лидером.</summary>
        public event Action<float> FixedUpdated;

        /// <summary>
        /// Передаёт подписчикам <c>Time.deltaTime</c>. Изменение масштаба времени Unity уже учтено в
        /// аргументе.
        /// </summary>
        private void Update() => Updated?.Invoke(Time.deltaTime);

        /// <summary>
        /// Вызывает обработчики в порядке подписки на каждом шаге физики и передаёт
        /// <c>Time.fixedDeltaTime</c>.
        /// </summary>
        private void FixedUpdate() => FixedUpdated?.Invoke(Time.fixedDeltaTime);
    }
}
