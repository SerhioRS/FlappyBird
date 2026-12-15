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
        /// Направление выстрела. Кровь и искры летят вдоль него, а не только вдоль нормали поверхности.
        /// </summary>
        public readonly Vector3 Direction;
        /// <summary>
        /// Итоговый урон после множителей игрока. Для препятствия равен нулю; используется для масштаба эффекта.
        /// </summary>
        public readonly float Damage;
        /// <summary>Признак критического попадания, известный обработчику луча до списания здоровья.</summary>
        public readonly bool IsCritical;
        /// <summary>
        /// Отличает живого зарегистрированного противника от прочих препятствий для выбора визуального
        /// отклика.
        /// </summary>
        public readonly bool IsEnemy;

        /// <summary>Запоминает геометрию и силу попадания для независимых получателей на шине.</summary>
        /// <param name="point">Место эффекта в мире.</param>
        /// <param name="normal">Ориентация поверхности или запасное направление.</param>
        /// <param name="direction">Направление выстрела в мировых координатах.</param>
        /// <param name="damage">Итоговый урон; для препятствия передаётся ноль.</param>
        /// <param name="isCritical">Был ли рассчитан критический урон.</param>
        /// <param name="isEnemy"><c>true</c> для попадания по живому противнику, <c>false</c> для препятствия.</param>
        public EntityHitEvent(Vector3 point, Vector3 normal, Vector3 direction, float damage, bool isCritical, bool isEnemy)
        {
            Point = point;
            Normal = normal;
            Direction = direction;
            Damage = damage;
            IsCritical = isCritical;
            IsEnemy = isEnemy;
        }
    }
}
