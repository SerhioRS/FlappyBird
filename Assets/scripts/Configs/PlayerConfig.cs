using UnityEngine;

namespace Game.Configs
{
    [CreateAssetMenu(menuName = "Game/Player Config", fileName = "PlayerConfig")]
    public sealed class PlayerConfig : ScriptableObject
    {
        [field: SerializeField, Min(0f)] public float MoveSpeed {get; private set;} = 2f;
        [field: SerializeField, Min(1)] public int MaxUnits {get; private set;} = 17;
    }
}