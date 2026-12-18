using Game.Configs;
using Game.Core.Loop;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Связывает источник ввода с <see cref="PlayerMovement"/> и физическими тиками. Объект игрока остаётся в
    /// сцене даже при смене бойца, чьё тело управляется клавиатурой.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Player : MonoBehaviour
    {
        /// <summary>Исходное тело игрока, используемое при сборке до назначения лидера.</summary>
        [SerializeField] private Rigidbody _body;

        /// <summary>Настройки движения управляемого тела, общие для последовательных лидеров.</summary>
        [SerializeField] private PlayerConfig _config;

        /// <summary>Поставщик актуальных команд на каждом шаге физики.</summary>
        private IPlayerInput _input;
        /// <summary>Движение, которому можно переназначить тело без переподписки на цикл.</summary>
        private PlayerMovement _movement;
        /// <summary>Источник тиков и адрес для последующей отписки.</summary>
        private IGameLoop _loop;
        /// <summary>Текущий угол камеры, относительно которой переводится движение.</summary>
        private ICameraYawProvider _camera;

        /// <summary>Текущий обработчик движения либо <c>null</c> до сборки и после <see cref="Dispose"/>.</summary>
        public PlayerMovement Movement => _movement;

        /// <summary>
        /// Трансформ управляемого тела. При отсутствии обработчика движения используется собственный
        /// трансформ.
        /// </summary>
        public Transform Body => _movement != null ? _movementBodyTransform : transform;

        /// <summary>Последняя выбранная визуальная опора, не обязательно объект компонента <c>Player</c>.</summary>
        private Transform _movementBodyTransform;

        /// <summary>Переключает ввод на другое физическое тело и обновляет доступный снаружи трансформ.</summary>
        /// <param name="body">
        /// Тело лидера или резервное тело игрока. Для следующего шага движения требуется действительный
        /// <c>Rigidbody</c>.
        /// </param>
        public void SetControlledBody(Rigidbody body)
        {
            // За гашение остаточной скорости отвечает PlayerMovement. Здесь отдельно сохраняется Transform:
            // для свойства Body не нужен повторный поиск компонента.
            _movement?.SetBody(body);
            _movementBodyTransform = body != null ? body.transform : transform;
        }

        /// <summary>
        /// Подготавливает движение на исходном теле и подключает ровно один обработчик физического шага.
        /// </summary>
        /// <param name="input">Источник обеих осей; пока он отсутствует, команды не выдаются.</param>
        /// <param name="loop">Общий игровой цикл сцены.</param>
        public void Compose(IPlayerInput input, IGameLoop loop, ICameraYawProvider camera = null)
        {
            // Отписываемся до замены ссылки на цикл. Иначе после повторной сборки несколько обработчиков
            // могли бы менять скорость за один шаг.
            Dispose();

            _input = input;
            _loop = loop;
            _camera = camera;
            _movement = new PlayerMovement(_body, _config);
            _movementBodyTransform = transform;

            _loop.FixedUpdated += OnFixedTick;
        }

        /// <summary>Читает оси, бег и направление камеры в момент физического шага.</summary>
        /// <param name="_">Длительность шага не используется: задаётся скорость, а не смещение за шаг.</param>
        private void OnFixedTick(float _)
        {
            if (_input == null || _movement == null) return;

            float cameraYaw = _camera != null ? _camera.Yaw : 0f;
            _movement.Apply(
                _input.Horizontal,
                _input.Vertical,
                cameraYaw,
                _input.Sprint,
                _input.JumpHeld,
                _input.InteractHeld,
                _input.MeleeHeld);
        }

        /// <summary>
        /// Снимает подписку с прежнего цикла и освобождает ссылки на ввод и движение. Объекты сцены не
        /// уничтожает.
        /// </summary>
        public void Dispose()
        {
            if (_loop != null) _loop.FixedUpdated -= OnFixedTick;

            // Не оставляем зажатые команды и kinematic-лестницу в бойце после пересборки или уничтожения Player.
            _movement?.SetBody(null);
            _loop = null;
            _input = null;
            _camera = null;
            _movement = null;
            _movementBodyTransform = transform;
        }

        /// <summary>
        /// Отключает обработчик физики, даже если сцену разобрали без явного вызова <see cref="Dispose"/>.
        /// </summary>
        private void OnDestroy() => Dispose();
    }
}
