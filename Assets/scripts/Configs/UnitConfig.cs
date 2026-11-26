using UnityEngine;

namespace Game.Configs
{
    [CreateAssetMenu(menuName="Game/Unit Config", fileName="UnitConfig")]
    public sealed class UnitConfig : ScriptableObject
    {
         [field: SerializeField, Min(1f)] public float HitPoints { get; private set; } = 3f;
    }
}