using UnityEngine;

namespace Game.Weapons
{
    /// <summary>
    /// Данные одного попадания луча (hitscan). Заменяет связку «префаб пули + коллайдер»:
    /// урон и направление выстрела плюс точная точка и нормаль поверхности из RaycastHit.
    /// Обычная структура, без MonoBehaviour и без аллокаций в горячем пути.
    /// </summary>
    public readonly struct WeaponHit
    {
        public readonly float Damage;
        public readonly Vector3 Direction;
        public readonly Collider Collider;
        public readonly Vector3 Point;
        public readonly Vector3 Normal;

        public WeaponHit(float damage, Vector3 direction, in RaycastHit hit)
        {
            Damage = damage;
            Direction = direction;
            Collider = hit.collider;
            Point = hit.point;
            Normal = hit.normal;
        }
    }
}
