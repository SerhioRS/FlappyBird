using UnityEngine;

namespace Game.Core.Motion
{
    /// <summary>
    /// Единственная ответственность: плавно поворачивать трансформ к точке.
    /// Без поиска целей, без знания о геймплее, без MonoBehaviour.
    /// </summary>
    public sealed class Facing
    {
        private const float MinDirectionSqr = 0.0001f;
        private const float YawOffsetThreshold = 0.01f;

        private readonly Transform _self;
        private readonly Rigidbody _body;
        private readonly float _turnSpeed;

        public Facing(Transform self, float turnSpeed = 600f, Rigidbody body = null)
        {
            _self = self;
            _body = body;
            _turnSpeed = turnSpeed;
        }

        public void RotateTowards(Vector3 worldPosition, float yawOffset = 0f)
        {
            Vector3 direction = worldPosition - _self.position;
            direction.y = 0f;

            if (direction.sqrMagnitude < MinDirectionSqr) return;

            Apply(Quaternion.LookRotation(direction), yawOffset);
        }

        public void SetYaw(float yaw) => Apply(Quaternion.Euler(0f, yaw, 0f), 0f);

        private void Apply(Quaternion targetRotation, float yawOffset)
        {
            if (Mathf.Abs(yawOffset) > YawOffsetThreshold)
            {
                targetRotation *= Quaternion.Euler(0f, yawOffset, 0f);
            }

            targetRotation.x = 0f;
            targetRotation.z = 0f;

            Quaternion nextRotation = Quaternion.RotateTowards(
                _self.rotation,
                targetRotation,
                _turnSpeed * Time.fixedDeltaTime);

            if (_body != null && !_body.isKinematic)
                _body.MoveRotation(nextRotation);
            else
                _self.rotation = nextRotation;
        }
    }
}
