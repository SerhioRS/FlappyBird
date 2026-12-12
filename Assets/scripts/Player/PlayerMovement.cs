using Game.Configs;
using Game.Core.Motion;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Переводит команды двух осей в горизонтальную скорость выбранного <c>Rigidbody</c>. Не знает о клавишах
    /// и порядке бойцов, оставляет вертикальную скорость физике Unity.
    /// </summary>
    public sealed class PlayerMovement : IMovementSpeedProvider
    {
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

                // Обнуляем Y у локальной копии: чтение скорости не должно влиять на вертикальное движение
                // тела.
                Vector3 planarVelocity = _body.linearVelocity;
                planarVelocity.y = 0f;
                return planarVelocity.magnitude;
            }
        }

        /// <summary>
        /// Передаёт управление другому телу. При фактической смене убирает движение по XZ у старого и нового
        /// тела, сохраняя скорость по Y.
        /// </summary>
        /// <param name="body">
        /// Новый получатель команд. После передачи <c>null</c> нужно назначить тело до вызова
        /// <see cref="Apply"/>.
        /// </param>
        public void SetBody(Rigidbody body)
        {
            // GameBootstrap передаёт текущего лидера каждый кадр. Без проверки идентичности даже
            // продолжающий двигаться лидер постоянно останавливался бы.
            if (_body == body) return;
            if (_body != null)
            {
                Vector3 velocity = _body.linearVelocity;
                velocity.x = 0f;
                velocity.z = 0f;
                _body.linearVelocity = velocity;
            }

            // Новый лидер до этого мог следовать к точке строя. Его прежняя команда не должна переноситься
            // на управление с клавиатуры.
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
        /// Задаёт скорость по двум мировым осям. Вызывать на физическом шаге после назначения тела и
        /// настроек.
        /// </summary>
        /// <param name="horizontal">Поперечная команда для оси Z, от −1 до +1 при клавиатурном вводе.</param>
        /// <param name="vertical">Продольная команда для оси X, от −1 до +1 при клавиатурном вводе.</param>
        public void Apply(float horizontal, float vertical)
        {
            Vector3 velocity = _body.linearVelocity;

            // Порядок осей соответствует виду камеры: W/S меняют X, A/D меняют Z. Исходная компонента Y
            // останется в скопированной скорости.
            Vector3 moveDir = new Vector3(vertical, 0f, horizontal);

            // Длина диагонали от двух нажатых клавиш больше единицы. Ограничиваем только такие векторы,
            // чтобы слабый аналоговый ввод не превращался в полную скорость.
            if(moveDir.sqrMagnitude > 1f)
            {
                moveDir.Normalize();
            }

            // Скорость измеряется в единицах мира за секунду. Время шага учитывает сама физика при расчёте
            // новой позиции, поэтому множитель deltaTime здесь не нужен.
            velocity.x = moveDir.x * _config.MoveSpeed;
            velocity.z = moveDir.z * _config.MoveSpeed;

            _body.linearVelocity = velocity;
        }
    }
}
