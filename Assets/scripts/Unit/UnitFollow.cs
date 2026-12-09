using Game.Core;
using UnityEngine;

namespace Game.Units
{
    public sealed class UnitFollow : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float _moveSpeed = 4f;
        [SerializeField, Min(0.001f)] private float _arrivalDistance = 0.03f;

        private static readonly int HorizontalMove = Animator.StringToHash("horisontalMove");

        private GameEvents _events;
        private Rigidbody _rb;
        private Animator _animator;
        private Transform _anchor;
        private Vector3 _formationOffset;
        private float _animationSpeed;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _animator = GetComponentInChildren<Animator>();
        }

        public void Initialize(GameEvents events, Transform anchor, Vector3 formationOffset)
        {
            _events = events;
            _anchor = anchor;
            _formationOffset = formationOffset;
            _animationSpeed = 0f;
            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
        }

        public void SetFormationOffset(Vector3 offset) => _formationOffset = offset;

        private void FixedUpdate()
        {
            if (_events == null || !_events.IsRunning || _rb == null || _anchor == null) return;

            Vector3 destination = _anchor.position + _formationOffset;
            destination.y = _rb.position.y;

            Vector3 offset = destination - _rb.position;
            offset.y = 0f;

            float targetSpeed = 0f;
            if (offset.sqrMagnitude > _arrivalDistance * _arrivalDistance)
            {
                float distance = offset.magnitude;
                Vector3 step = Vector3.ClampMagnitude(offset, _moveSpeed * Time.fixedDeltaTime);
                _rb.MovePosition(_rb.position + step);
                targetSpeed = Mathf.Clamp01(distance / Time.fixedDeltaTime / _moveSpeed);
            }

            _animationSpeed = Mathf.MoveTowards(
                _animationSpeed, targetSpeed, Time.fixedDeltaTime * 5f);
            _animator?.SetFloat(HorizontalMove, _animationSpeed);
        }
    }
}
