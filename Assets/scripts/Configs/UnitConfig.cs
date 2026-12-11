using UnityEngine;

namespace Game.Configs
{
    [CreateAssetMenu(menuName="Game/Unit Config", fileName="UnitConfig")]
    public sealed class UnitConfig : ScriptableObject
    {
         [field: SerializeField, Min(1f)] public float HitPoints { get; private set; } = 3f;
         [field: SerializeField, Min(0.01f)] public float UnitRadius {get; private set;} = 0.3f;
         [field: SerializeField, Min(0.01f)] public float SearchRadius {get; private set;} = 0.3f;
         [field: SerializeField, Min(1)] public int PlacementAttempts {get; private set;} = 16; 
         [field: SerializeField, Min(0.1f)] public float FindEnemyRadius {get; private set;} = 2f;
         [field: SerializeField, Min(0.1f)] public float MaxSearchRadius {get; private set;} = 1f;
         [field: SerializeField, Min(0f)] public float MoveSpeed { get; private set; } = 2f;
    }

    
}