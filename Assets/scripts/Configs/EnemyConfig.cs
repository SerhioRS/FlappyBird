using UnityEngine;

namespace Game.Configs
{
    [CreateAssetMenu(menuName = "Game/Enemy Config", fileName = "EnemyConfig")]
    public sealed class EnemyConfig : ScriptableObject
    {
        [field: SerializeField, Min(0f)] public float MoveSpeed { get; private set; } = 1.5f;
        [field: SerializeField, Min(1f)] public float HitPoints { get; private set; } = 3f;
        [field: SerializeField, Min(0f)] public float ContactDamage { get; private set; } = 1f;
        [field: SerializeField] public float TargetOffsetX {get; private set;} = 0.6f;

        [field: SerializeField] public float PlayerFindRadius {get; private set;} = 0.7f;

        [field: SerializeField, Min(0)] public int BaseMoneyReward { get; private set; } = 20;
        [field: SerializeField, Min(0f)] public float BaseExpReward { get; private set; } = 60f;
    }
}