using UnityEngine;

namespace Game.Configs
{
    [CreateAssetMenu(menuName = "Game/Enemy Config", fileName = "EnemyConfig")]
    public sealed class EnemyConfig : ScriptableObject
    {
        [field: SerializeField, Min(0f)] public float MoveSpeed { get; private set; } = 1.2f;
        [field: SerializeField, Min(1f)] public float HitPoints { get; private set; } = 30f;
        [field: SerializeField, Min(0f)] public float ContactDamage { get; private set; } = 1f;
        [field: SerializeField, Min(0.1f)] public float PlayerFindRadius { get; private set; } = 2f;
    }
}
