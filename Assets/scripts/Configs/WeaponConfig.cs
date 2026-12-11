using UnityEngine;

namespace Game.Configs
{
    [CreateAssetMenu(menuName = "Game/Weapon Config", fileName = "WeaponConfig")]
    public sealed class WeaponConfig : ScriptableObject
    {
        [field: SerializeField, Min(0.01f)] public float Interval { get; private set; } = 0.5f;
        [field: SerializeField, Min(0f)] public float Damage { get; private set; } = 1f;

        /// <summary>
        /// Дальность hitscan-выстрела. Равна дистанции, которую пролетала пуля
        /// за время жизни (старые ShootForce / масса / BulletLifetime).
        /// </summary>
        [field: SerializeField, Min(0.01f)] public float Range { get; private set; } = 15f;
    }
}
