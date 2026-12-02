using UnityEngine;
using Game.Configs;

namespace Game.Player
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Player : MonoBehaviour
    {
        [SerializeField] private Rigidbody _rb;
        public Rigidbody Rb => _rb;
        [SerializeField] private PlayerConfig _config;
        private IPlayerInput _input;

        public void Init(IPlayerInput input) => _input = input;


        private void FixedUpdate()
        {

            if (_input == null) return;

            Vector3 velocity = _rb.linearVelocity;
            velocity.z = _input.Horizontal * _config.MoveSpeed;
            _rb.linearVelocity = velocity;
        }
    }
}