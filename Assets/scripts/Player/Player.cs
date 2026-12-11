using Game.Configs;
using Game.Core.Loop;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Точка сборки игрока: связывает ввод, движение и тик.
    /// Логика движения живёт в <see cref="PlayerMovement"/> — компонент не растёт.
    /// Все ссылки приходят из инспектора, поиска компонентов в рантайме нет.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Player : MonoBehaviour
    {
        [SerializeField] private Rigidbody _body;
        [SerializeField] private PlayerConfig _config;

        private IPlayerInput _input;
        private PlayerMovement _movement;
        private IGameLoop _loop;

        public PlayerMovement Movement => _movement;
        public Transform Body => _movement != null ? _movementBodyTransform : transform;
        private Transform _movementBodyTransform;

        public void SetControlledBody(Rigidbody body)
        {
            _movement?.SetBody(body);
            _movementBodyTransform = body != null ? body.transform : transform;
        }

        public void Compose(IPlayerInput input, IGameLoop loop)
        {
            Dispose();

            _input = input;
            _loop = loop;
            _movement = new PlayerMovement(_body, _config);
            _movementBodyTransform = transform;

            _loop.FixedUpdated += OnFixedTick;
        }

        private void OnFixedTick(float _)
        {
            if (_input == null || _movement == null) return;

            _movement.Apply(_input.Horizontal, _input.Vertical);
        }

        public void Dispose()
        {
            if (_loop != null) _loop.FixedUpdated -= OnFixedTick;

            _loop = null;
            _input = null;
            _movement = null;
        }

        private void OnDestroy() => Dispose();
    }
}
