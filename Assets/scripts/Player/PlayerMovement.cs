using Game.Configs;
using Game.Core.Motion;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Переводит команды двух осей в горизонтальную скорость выбранного <c>Rigidbody</c> относительно
    /// направления камеры. Не знает о клавишах и порядке бойцов, оставляет вертикальную скорость физике Unity.
    /// </summary>
    public sealed class PlayerMovement : IMovementSpeedProvider
    {
        /// <summary>Запасной множитель бега, если поле конфига не заполнено в старом ассете.</summary>
        private const float DefaultSprintMultiplier = 1.6f;

        /// <summary>Получатель команды движения. При замене лидера меняется только эта ссылка.</summary>
        private Rigidbody _body;
        /// <summary>Источник предельной скорости, не зависящий от характеристик ведомых.</summary>
        private readonly PlayerConfig _config;

        /// <summary>Создаёт обработчик для начального тела без изменения его скорости.</summary>
        /// <param name="body">Исходное тело, которое можно заменить через <see cref="SetBody"/>.</param>
        /// <param name="config">Настройки скорости игрока.</param>
        public PlayerMovement(Rigidbody body, PlayerConfig config)
        {
            _body = body;
            _config = config;
        }

        /// <summary>Модуль скорости по XZ в единицах мира в секунду или 0 без тела. Падение не учитывается.</summary>
        public float Speed
        {
            get
            {
                if (_body == null) return 0f;

                Vector3 planarVelocity = _body.linearVelocity;
                planarVelocity.y = 0f;
                return planarVelocity.magnitude;
            }
        }

        /// <summary>
        /// Передаёт управление другому телу. При фактической смене убирает движение по XZ у старого и нового
        /// тела, сохраняя скорость по Y.
        /// </summary>
        /// <param name="body">Новый получатель команд. После передачи <c>null</c> нужно назначить тело до вызова <see cref="Apply"/>.</param>
        public void SetBody(Rigidbody body)
        {
            if (_body == body) return;
            if (_body != null)
            {
                Vector3 velocity = _body.linearVelocity;
                velocity.x = 0f;
                velocity.z = 0f;
                _body.linearVelocity = velocity;
            }

            _body = body;
            if (_body != null)
            {
                Vector3 velocity = _body.linearVelocity;
                velocity.x = 0f;
                velocity.z = 0f;
                _body.linearVelocity = velocity;
            }
        }

        /// <summary>
        /// Задаёт горизонтальную скорость в системе координат камеры. W/S идут вдоль взгляда камеры, A/D —
        /// поперёк. При включённом беге скорость умножается на <see cref="PlayerConfig.SprintMultiplier"/>.
        /// </summary>
        /// <param name="horizontal">Поперечный ввод от −1 до +1.</param>
        /// <param name="vertical">Продольный ввод: +1 вперёд, −1 назад.</param>
        /// <param name="cameraYaw">Текущий угол камеры вокруг Y в градусах.</param>
        /// <param name="sprint">Ускорение Shift+вперёд.</param>
        public void Apply(float horizontal, float vertical, float cameraYaw, bool sprint)
        {
            if (_body == null || _config == null) return;

            Vector3 velocity = _body.linearVelocity;

            Quaternion yawRotation = Quaternion.Euler(0f, cameraYaw, 0f);
            Vector3 forward = yawRotation * Vector3.forward;
            Vector3 right = yawRotation * Vector3.right;
            Vector3 moveDir = forward * vertical + right * horizontal;

            // Длина диагонали от двух нажатых клавиш больше единицы. Ограничиваем только такие векторы,
            // чтобы слабый аналоговый ввод не превращался в полную скорость.
            if (moveDir.sqrMagnitude > 1f)
            {
                moveDir.Normalize();
            }

            float sprintMultiplier = sprint
                ? Mathf.Max(_config.SprintMultiplier, DefaultSprintMultiplier)
                : 1f;
            float speed = _config.MoveSpeed * sprintMultiplier;

            velocity.x = moveDir.x * speed;
            velocity.z = moveDir.z * speed;
            _body.linearVelocity = velocity;
        }

        /// <summary>Совместимая перегрузка без привязки к камере: движение по мировым осям без бега.</summary>
        public void Apply(float horizontal, float vertical) => Apply(horizontal, vertical, 0f, false);
    }
}
