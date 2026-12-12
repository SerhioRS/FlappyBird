using UnityEngine;

namespace Game.Core.Motion
{
    /// <summary>
    /// Выполняет один ограниченный шаг поворота вокруг вертикали. Точку и частоту вызовов задаёт владелец:
    /// класс сам не ищет цель и не хранит команду между вызовами.
    /// </summary>
    public sealed class Facing
    {
        /// <summary>Порог для квадрата горизонтального направления, ниже которого поворот не определён.</summary>
        private const float MinDirectionSqr = 0.0001f;
        /// <summary>
        /// Порог в градусах: поправка применяется, только если её модуль строго больше этого значения.
        /// </summary>
        private const float YawOffsetThreshold = 0.01f;

        /// <summary>Источник мировой позиции и текущей ориентации.</summary>
        private readonly Transform _self;
        /// <summary>Необязательное физическое тело, для которого доступен <c>MoveRotation</c>.</summary>
        private readonly Rigidbody _body;
        /// <summary>Угловая скорость в градусах в секунду при одном вызове на шаг физики.</summary>
        private readonly float _turnSpeed;

        /// <summary>Связывает объект с ограничителем скорости вращения.</summary>
        /// <param name="self">Трансформ, ориентация которого меняется.</param>
        /// <param name="turnSpeed">Предельная скорость в градусах в секунду при вызове каждый физический шаг.</param>
        /// <param name="body">
        /// Тело для физического поворота; для кинематического или отсутствующего тела меняется трансформ.
        /// </param>
        public Facing(Transform self, float turnSpeed = 600f, Rigidbody body = null)
        {
            _self = self;
            _body = body;
            _turnSpeed = turnSpeed;
        }

        /// <summary>Поворачивает объект на один шаг в сторону проекции точки на горизонтальную плоскость.</summary>
        /// <param name="worldPosition">Мировая точка, а не вектор направления.</param>
        /// <param name="yawOffset">
        /// Поправка в градусах для модели, ось которой не совпадает с направлением взгляда.
        /// </param>
        public void RotateTowards(Vector3 worldPosition, float yawOffset = 0f)
        {
            // Разницу высот отбрасываем до проверки длины. Для цели точно над объектом горизонтального
            // направления нет, поэтому сохраняем прежнюю ориентацию.
            Vector3 direction = worldPosition - _self.position;
            direction.y = 0f;

            if (direction.sqrMagnitude < MinDirectionSqr) return;

            Apply(Quaternion.LookRotation(direction), yawOffset);
        }

        /// <summary>Делает один шаг к заданному абсолютному углу без дополнительной поправки модели.</summary>
        /// <param name="yaw">Желаемый мировой угол вокруг оси Y в градусах.</param>
        public void SetYaw(float yaw) => Apply(Quaternion.Euler(0f, yaw, 0f), 0f);

        /// <summary>Добавляет поправку, ограничивает поворот за вызов и выбирает способ записи результата.</summary>
        /// <param name="targetRotation">Желаемая ориентация вокруг вертикали.</param>
        /// <param name="yawOffset">Относительный угол вокруг локальной Y в градусах.</param>
        private void Apply(Quaternion targetRotation, float yawOffset)
        {
            // Поправку применяем к цели, а не накапливаем поверх текущего поворота. Иначе модель продолжала
            // бы вращаться даже при неподвижной цели.
            if (Mathf.Abs(yawOffset) > YawOffsetThreshold)
            {
                targetRotation *= Quaternion.Euler(0f, yawOffset, 0f);
            }

            targetRotation.x = 0f;
            targetRotation.z = 0f;

            // Ограничение рассчитано ровно на один fixedDeltaTime. Если вызывать метод реже, пропущенные
            // шаги не компенсируются.
            Quaternion nextRotation = Quaternion.RotateTowards(
                _self.rotation,
                targetRotation,
                _turnSpeed * Time.fixedDeltaTime);

            // Динамическому телу задаём поворот через физику, чтобы сохранить интерполяцию. При отсутствии
            // такого тела результат записывается непосредственно в Transform.
            if (_body != null && !_body.isKinematic)
                _body.MoveRotation(nextRotation);
            else
                _self.rotation = nextRotation;
        }
    }
}
