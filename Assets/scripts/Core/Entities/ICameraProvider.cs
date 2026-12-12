using UnityEngine;

namespace Game.Core.Entities
{
    /// <summary>
    /// Отделяет получение камеры от её использования. Компонентам, которые лишь следуют за камерой,
    /// достаточно её трансформа.
    /// </summary>
    public interface ICameraProvider
    {
        /// <summary>Камера для проекции мировых координат на экран; может отсутствовать при загрузке сцены.</summary>
        Camera Camera { get; }

        /// <summary>Положение и ориентация предоставляемой камеры либо <c>null</c> при её отсутствии.</summary>
        Transform Transform { get; }
    }
}
