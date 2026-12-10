using UnityEngine;

namespace Game.Events
{
    public readonly struct DamageNumberEvent
    {
        public readonly Vector3 Position;
        public readonly float Amount;
        public readonly bool IsCritical;

        public DamageNumberEvent(Vector3 position, float amount, bool isCritical = false){
            Position = position;
            Amount = amount;
            IsCritical = isCritical;
        }

    }
}