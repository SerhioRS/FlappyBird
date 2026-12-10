using UnityEngine;

namespace Game.Weapons
{
    /// <summary>
    /// Решение о попадании снаряда: фильтрация целей и нанесение урона.
    /// Отделяет снаряд (полёт) от правил боя.
    /// </summary>
    public interface IWeaponHitHandler
    {
        /// <summary>
        /// Возвращает true, если попадание принято.
        /// </summary>
        bool TryConsume(Bullet bullet, Collider other, out Vector3 point, out Vector3 normal);
    }
}
