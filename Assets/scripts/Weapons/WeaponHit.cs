using UnityEngine;

namespace Game.Weapons
{
    /// <summary>
    /// Неизменяемые данные одного пересечения мгновенного игрового луча. Хранятся отдельно от буфера
    /// физического запроса: обработчик получает базовый урон и геометрию, а не объект снаряда.
    /// </summary>
    public readonly struct WeaponHit
    {
        /// <summary>Базовое значение из конфига до множителей отряда и критического попадания.</summary>
        public readonly float Damage;
        /// <summary>
        /// Мировое направление луча на момент запроса. Не совпадает в общем случае с нормалью поверхности.
        /// </summary>
        public readonly Vector3 Direction;
        /// <summary>Коллайдер, по объекту и родителям которого реестры определяют владельца.</summary>
        public readonly Collider Collider;
        /// <summary>Координаты пересечения, сообщённые физическим движком, до возможного уточнения.</summary>
        public readonly Vector3 Point;
        /// <summary>Нормаль из результата Unity, используемая при размещении визуальных эффектов.</summary>
        public readonly Vector3 Normal;

        /// <summary>
        /// Копирует только необходимые поля одного <c>RaycastHit</c> и связывает их с параметрами игрового
        /// выстрела.
        /// </summary>
        /// <param name="damage">Исходный урон из <c>WeaponConfig</c>.</param>
        /// <param name="direction">Направление, переданное в физический запрос.</param>
        /// <param name="hit">Результат из заполненной части переиспользуемого массива.</param>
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
