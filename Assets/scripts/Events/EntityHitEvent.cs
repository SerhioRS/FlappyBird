using UnityEngine;

namespace Game.Events
{
    /// <summary>
    /// Описание принятого попадания по живому врагу или окружению. Реакции звука, частиц и декалей отделены
    /// от вычисления урона. Попадание по бонусу этого события не создаёт.
    /// </summary>
    public readonly struct EntityHitEvent
    {
        /// <summary>Мировая точка пересечения после возможного уточнения поверхности.</summary>
        public readonly Vector3 Point;
        /// <summary>Нормаль поверхности или запасное направление для ориентации частиц.</summary>
        public readonly Vector3 Normal;
        /// <summary>
        /// Отличает живого зарегистрированного противника от прочих препятствий для выбора визуального
        /// отклика.
        /// </summary>
        public readonly bool IsEnemy;

        /// <summary>Запоминает геометрию попадания для независимых получателей на шине.</summary>
        /// <param name="point">Место эффекта в мире.</param>
        /// <param name="normal">Ориентация поверхности в мировых координатах.</param>
        /// <param name="isEnemy">
        /// <c>true</c> для попадания по живому противнику, <c>false</c> для прочего препятствия.
        /// </param>
        public EntityHitEvent(Vector3 point, Vector3 normal, bool isEnemy)
        {
            Point = point;
            Normal = normal;
            IsEnemy = isEnemy;
        }
    }
}