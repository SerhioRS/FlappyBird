using UnityEngine;

namespace Game.Events
{
    public readonly struct WeaponFiredEvent
    {
        public readonly Vector3 Point;
        public readonly Vector3 Direction;

        public WeaponFiredEvent(Vector3 point, Vector3 direction)
        {
            Point = point;
            Direction = direction;
        }
    }
}