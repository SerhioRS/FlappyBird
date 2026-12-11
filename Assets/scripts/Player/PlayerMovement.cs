using Game.Configs;
using Game.Core.Motion;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Единственная ответственность: превратить горизонтальный ввод в скорость тела игрока.
    /// Ничего не знает о клавишах, юнитах и сцене.
    /// </summary>
    public sealed class PlayerMovement : IMovementSpeedProvider
    {
        private readonly Rigidbody _body;
        private readonly PlayerConfig _config;

        public PlayerMovement(Rigidbody body, PlayerConfig config)
        {
            _body = body;
            _config = config;
        }

        public float Speed => _body != null ? _body.linearVelocity.magnitude : 0f;

        public void Apply(float horizontal, float vertical)
        {
            Vector3 velocity = _body.linearVelocity;

            Vector3 moveDir = new Vector3(vertical, 0f, horizontal);

            if(moveDir.sqrMagnitude > 1f)
            {
                moveDir.Normalize();
            }

            velocity.x = moveDir.x * _config.MoveSpeed;
            velocity.z = moveDir.z * _config.MoveSpeed;

            _body.linearVelocity = velocity;
        }
    }
}
