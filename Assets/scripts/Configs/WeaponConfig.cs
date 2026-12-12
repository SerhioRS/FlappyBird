using UnityEngine;

namespace Game.Configs
{
    /// <summary>
    /// Параметры автоматического выстрела бойца. Луч проверяет пересечения сразу, поэтому скорости полёта и
    /// времени жизни снаряда здесь нет.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Weapon Config", fileName = "WeaponConfig")]
    public sealed class WeaponConfig : ScriptableObject
    {
        /// <summary>
        /// Базовый интервал в секундах, из которого <c>UnitWeapon.Update</c> вычитает коэффициент
        /// скорострельности.
        /// </summary>
        [field: Tooltip("Исходная задержка в секундах. Из неё вычитается Fire Rate Multiplier (на старте 1). При 1.3 без бонусов получается 0.3 с; минимум 0.01 с.")]
        [field: SerializeField, Min(0.01f)] public float Interval { get; private set; } = 0.5f;

        /// <summary>Базовое значение одного попадания до улучшений отряда и проверки критического урона.</summary>
        [field: Tooltip("Урон за принятое попадание по врагу до множителя отряда и возможного крита. На заряд бонуса действует Score Per Hit из Buff Config.")]
        [field: SerializeField, Min(0f)] public float Damage { get; private set; } = 1f;

        /// <summary>
        /// Максимальная длина мгновенного луча от точки <c>_muzzle</c> вдоль её локальной оси вперёд.
        /// </summary>
        [field: Tooltip("Длина луча в единицах мира. Не меняет радиус поиска цели: если Range меньше Find Enemy Radius, боец может стрелять, не доставая до врага.")]
        [field: SerializeField, Min(0.01f)] public float Range { get; private set; } = 15f;
    }
}
