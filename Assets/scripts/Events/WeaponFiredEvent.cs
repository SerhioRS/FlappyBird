using UnityEngine;

namespace Game.Events
{
    /// <summary>
    /// Описание начала выстрела для <c>CombatFeedbackService</c>. Публикуется после физического запроса,
    /// поэтому конечная точка уже известна и трассер заканчивается на фактическом препятствии.
    /// </summary>
    public readonly struct WeaponFiredEvent
    {
        /// <summary>Мировая точка начала эффекта, обычно позиция дула.</summary>
        public readonly Vector3 Point;
        /// <summary>Вектор направления выстрела в мировых координатах.</summary>
        public readonly Vector3 Direction;
        /// <summary>
        /// Точка окончания трассера: первое принятое пересечение или конец дистанции оружия при промахе.
        /// </summary>
        public readonly Vector3 EndPoint;

        /// <summary>Сохраняет исходную геометрию для воспроизведения эффекта без доступа к бойцу.</summary>
        /// <param name="point">Позиция источника визуального эффекта.</param>
        /// <param name="direction">Направление, в которое должен быть развёрнут эффект.</param>
        /// <param name="endPoint">Точка окончания трассера.</param>
        public WeaponFiredEvent(Vector3 point, Vector3 direction, Vector3 endPoint)
        {
            Point = point;
            Direction = direction;
            EndPoint = endPoint;
        }
    }
}
