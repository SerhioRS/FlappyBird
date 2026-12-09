using UnityEngine;

namespace Game.Configs
{
    [CreateAssetMenu(menuName = "Game/Buff Config", fileName = "BuffConfig")]
    public sealed class BuffConfig : ScriptableObject
    {
        [field: SerializeField] public int MinScore { get; private set; } = -2;
        [field: SerializeField] public int MaxScore { get; private set; } = 2;
        [field: SerializeField] public int ScorePerHit { get; private set; } = 1;
        [field: SerializeField, Min(0f)] public float MoveSpeed { get; private set; } = 2f;
        [field: SerializeField, Min(0.1f)] public float Lifetime { get; private set; } = 8f;
    }
}
