using UnityEngine;

namespace Game.Events
{
    public readonly struct EntityHitEvent
    {
        public readonly Vector3 Point;
        public readonly Vector3 Normal;
        public readonly bool IsEnemy;

        public EntityHitEvent(Vector3 point, Vector3 normal, bool isEnemy)
        {
            Point = point;
            Normal = normal;
            IsEnemy = isEnemy;
        }
    }
}