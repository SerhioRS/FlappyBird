using System;

namespace Game.Core.Loop
{
    /// <summary>
    /// Два сигнала для игровых сервисов: кадр и шаг физической симуляции. Подписчик получает время аргументом
    /// и не обязан иметь собственный метод Unity.
    /// </summary>
    public interface IGameLoop
    {
        /// <summary>Кадровый сигнал с длительностью прошедшего кадра в секундах игрового времени.</summary>
        event Action<float> Updated;

        /// <summary>
        /// Сигнал физического шага с его длительностью в секундах. За кадр может прийти несколько раз или ни
        /// разу.
        /// </summary>
        event Action<float> FixedUpdated;
    }
}
