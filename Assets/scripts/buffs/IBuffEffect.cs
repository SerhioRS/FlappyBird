using UnityEngine;

namespace Game.Buffs
{
    public interface IBuffEffect
    {
        void Apply(int score, Vector3 origin);
    }
}