using UnityEngine;

namespace Game.Configs
{
    [CreateAssetMenu(menuName = "Game/Weapon Config", fileName = "WeaponConfig")]
    public sealed class WeaponConfig : ScriptableObject
    {
        [field: SerializeField, Min(0.01f)] public float Interval { get; private set; } = 0.5f;
        [field: SerializeField, Min(0f)] public float ShootForce { get; private set; } = 4f;
        [field: SerializeField, Min(0f)] public float Damage { get; private set; } = 1f;
        [field: SerializeField, Min(0.01f)] public float BulletLifetime { get; private set; } = 5f;
    }
}