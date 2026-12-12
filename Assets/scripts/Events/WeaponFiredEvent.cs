using UnityEngine;

namespace Game.Events
{
    /// <summary>
    /// Описание начала выстрела для <c>CombatFeedbackService</c>. В текущем пути <c>UnitWeapon</c> сам
    /// запускает вспышку и звук и не публикует это сообщение.
    /// </summary>
    public readonly struct WeaponFiredEvent
    {
        /// <summary>Мировая точка начала эффекта, не точка встречи с препятствием.</summary>
        public readonly Vector3 Point;
        /// <summary>Вектор ориентации вспышки в мировых координатах.</summary>
        public readonly Vector3 Direction;

        /// <summary>Сохраняет исходную геометрию для воспроизведения эффекта без доступа к бойцу.</summary>
        /// <param name="point">Позиция источника визуального эффекта.</param>
        /// <param name="direction">Направление, в которое должен быть развёрнут эффект.</param>
        public WeaponFiredEvent(Vector3 point, Vector3 direction)
        {
            Point = point;
            Direction = direction;
        }
    }
}