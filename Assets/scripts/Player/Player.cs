using Game.Configs;
using Game.Core;
using UnityEngine;

namespace Game.Player
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Player : MonoBehaviour
    {
        [SerializeField] private Rigidbody _rb;
        [SerializeField] private PlayerConfig _config;

        private GameEvents _events;
        private float _horizontal;
        private Vector3 _spawnPosition;

        public Transform Transform => transform;

        private void Awake()
        {
            if (_rb == null) _rb = GetComponent<Rigidbody>();
            _spawnPosition = transform.position;
        }

        public void Initialize(GameEvents events)
        {
            Unsubscribe();
            _events = events;
            _events.PlayerMoved += OnPlayerMoved;
            _events.GameStarted += OnGameStarted;
        }

        private void FixedUpdate()
        {
            if (_rb == null) return;

            Vector3 velocity = _rb.linearVelocity;
            velocity.z = _events != null && _events.IsRunning
                ? _horizontal * _config.MoveSpeed
                : 0f;
            _rb.linearVelocity = velocity;
        }

        private void OnPlayerMoved(PlayerMoveInput input) => _horizontal = input.Horizontal;

        private void OnGameStarted()
        {
            _horizontal = 0f;
            transform.SetPositionAndRotation(_spawnPosition, Quaternion.identity);
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }

        private void OnDestroy() => Unsubscribe();

        private void Unsubscribe()
        {
            if (_events == null) return;
            _events.PlayerMoved -= OnPlayerMoved;
            _events.GameStarted -= OnGameStarted;
        }
    }
}
