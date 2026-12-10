using UnityEngine;

namespace Game.Events
{
    public readonly struct EntityHitEvent
    {
        public readonly Vector3 Point;
        public readonly Vector3 Normal;

        public EntityHitEvent(Vector3 point, Vector3 noraml)
        {
            Point = point;
            Normal = noraml;
        }
    }
}