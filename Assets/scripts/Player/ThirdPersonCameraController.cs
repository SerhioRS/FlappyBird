using Game.Buffs;
using Game.Enemies;
using Game.Units;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Орбитальная камера от третьего лица. Вращается правой кнопкой мыши, приближается колесом и плавно
    /// следует за текущим лидером. Запоминает полученный при сборке угол обзора и не привязана к сцене.
    /// </summary>
    public sealed class ThirdPersonCameraController : ICameraYawProvider
    {
        /// <summary>Пределы наклона камеры по вертикали в градусах.</summary>
        private const float MinPitch = -5f;
        private const float MaxPitch = 68f;

        /// <summary>Пределы удаления камеры от опорной точки.</summary>
        private const float MinDistance = 3f;
        private const float MaxDistance = 10f;

        /// <summary>Минимальное расстояние от опорной точки при столкновении камеры с геометрией.</summary>
        private const float MinCollisionDistance = 0.9f;

        /// <summary>Угол обзора в режиме прицеливания по правой кнопке мыши.</summary>
        private const float AimFieldOfView = 40f;

        /// <summary>Боковое смещение опорной точки взгляда в режиме прицеливания, чтобы лидер не закрывал прицел.</summary>
        private const float AimShoulderOffset = 0.72f;

        /// <summary>Скорость плавного перехода в прицел и обратно в единицах доли за секунду.</summary>
        private const float AimBlendSpeed = 12f;

        /// <summary>
        /// Сколько первых кадров после входа в прицел не читать смещение мыши. Блокировка курсора может
        /// сгенерировать большой скачок дельты при переносе указателя в центр экрана.
        /// </summary>
        private const int AimLookGraceFrames = 3;

        /// <summary>Предохранительный предел дельты мыши за кадр в пикселях от случайного скачка ввода.</summary>
        private const float MaxLookDeltaPerFrame = 350f;

        /// <summary>Буфер физических пересечений для предотвращения прохода камеры сквозь стены.</summary>
        private readonly RaycastHit[] _hits = new RaycastHit[16];

        private readonly Transform _camera;
        private readonly Camera _cameraComponent;
        private readonly float _baseFieldOfView;
        private readonly IPlayerInput _input;

        private readonly float _pivotHeight;
        private readonly float _shoulderOffset;
        private readonly float _lookSensitivity;
        private readonly float _smoothTime;

        private Vector3 _followVelocity;
        private float _yaw;
        private float _pitch = 32f;
        private float _distance = 6.5f;
        private float _aimBlend;
        private bool _wasAiming;
        private int _aimLookGraceFrames;

        /// <summary>Текущий угол камеры вокруг вертикали в градусах.</summary>
        public float Yaw => _yaw;

        /// <summary>Создаёт контроллер для уже отсоединённой камеры и запоминает её исходный курс.</summary>
        /// <param name="camera">Трансформ главной камеры.</param>
        /// <param name="input">Источник мыши для вращения и приближения.</param>
        /// <param name="pivotHeight">Высота опорной точки над позицией лидера.</param>
        /// <param name="shoulderOffset">Боковое смещение камеры вправо от опорной точки.</param>
        /// <param name="lookSensitivity">Градусы поворота на пиксель движения мыши.</param>
        /// <param name="smoothTime">Время сглаживания позиции камеры.</param>
        public ThirdPersonCameraController(
            Transform camera,
            IPlayerInput input,
            float pivotHeight = 1.5f,
            float shoulderOffset = 0.45f,
            float lookSensitivity = 0.16f,
            float smoothTime = 0.07f)
        {
            _camera = camera;
            _cameraComponent = camera != null ? camera.GetComponent<Camera>() : null;
            _baseFieldOfView = _cameraComponent != null ? _cameraComponent.fieldOfView : 60f;
            _input = input;
            _pivotHeight = pivotHeight;
            _shoulderOffset = shoulderOffset;
            _lookSensitivity = lookSensitivity;
            _smoothTime = smoothTime;

            if (_camera != null)
            {
                Vector3 euler = _camera.eulerAngles;
                _yaw = euler.y;

                float initialPitch = euler.x > 180f ? euler.x - 360f : euler.x;
                // Старая камера сцены смотрела почти сверху вниз. Для третьего лица такой наклон слишком
                // крутой, поэтому вне рабочего диапазона берём комфортное значение по умолчанию.
                _pitch = initialPitch >= 10f && initialPitch <= 60f
                    ? initialPitch
                    : 32f;
            }
        }

        /// <summary>
        /// Применяет ввод обзора, вычисляет желаемую позицию за спиной цели, корректирует её по препятствиям
        /// и плавно переносит камеру.
        /// </summary>
        /// <param name="target">Текущий лидер либо объект игрока при пустом отряде.</param>
        /// <param name="deltaTime">Длительность кадра в секундах.</param>
        public void Tick(Transform target, float deltaTime)
        {
            if (_camera == null || target == null) return;

            bool aiming = _input != null && _input.AimHeld;
            if (aiming && !_wasAiming) _aimLookGraceFrames = AimLookGraceFrames;
            if (!aiming) _aimLookGraceFrames = 0;
            _wasAiming = aiming;

            if (_input != null)
            {
                // Правая кнопка мыши одновременно вводит в прицел и разрешает вращение камеры мышью.
                // Первые кадры после блокировки курсора пропускаем: перенос указателя в центр экрана
                // иначе превращается в рывок камеры вверх или вниз.
                if (aiming)
                {
                    if (_aimLookGraceFrames > 0)
                    {
                        _aimLookGraceFrames--;
                    }
                    else
                    {
                        Vector2 look = _input.LookDelta;
                        // Скачок больше предела считаем артефактом захвата курсора и кадр не применяем:
                        // даже один такой рывок поднимает камеру в небо.
                        if (look.sqrMagnitude <= MaxLookDeltaPerFrame * MaxLookDeltaPerFrame)
                        {
                            _yaw += look.x * _lookSensitivity;
                            _pitch = Mathf.Clamp(_pitch - look.y * _lookSensitivity, MinPitch, MaxPitch);
                        }
                    }
                }

                float zoom = _input.ZoomDelta;
                if (Mathf.Abs(zoom) > 0.001f)
                {
                    _distance = Mathf.Clamp(_distance - zoom * 0.01f, MinDistance, MaxDistance);
                }
            }

            _aimBlend = Mathf.MoveTowards(_aimBlend, aiming ? 1f : 0f, AimBlendSpeed * deltaTime);

            Vector3 pivot = target.position + Vector3.up * _pivotHeight;
            Quaternion orbit = Quaternion.Euler(_pitch, _yaw, 0f);
            float shoulder = Mathf.Lerp(_shoulderOffset, AimShoulderOffset, _aimBlend);
            float distance = Mathf.Lerp(_distance, Mathf.Clamp(_distance * 0.55f, 2.6f, 4.2f), _aimBlend);
            Vector3 offset = orbit * new Vector3(shoulder, 0f, -distance);
            Vector3 desired = ResolveCollision(pivot, pivot + offset);

            _camera.position = Vector3.SmoothDamp(
                _camera.position, desired, ref _followVelocity, _smoothTime, Mathf.Infinity, deltaTime);

            // В прицеле точка взгляда смещается вправо вместе с камерой: лидер уходит влево от центра, а
            // перекрестие точно совпадает с направлением луча камеры.
            Vector3 lookTarget = pivot + orbit * Vector3.right * (shoulder * _aimBlend);
            Vector3 lookDirection = lookTarget - _camera.position;
            if (lookDirection.sqrMagnitude > 0.0001f)
            {
                _camera.rotation = Quaternion.LookRotation(lookDirection, Vector3.up);
            }

            if (_cameraComponent != null)
            {
                _cameraComponent.fieldOfView = Mathf.Lerp(_baseFieldOfView, AimFieldOfView, _aimBlend);
            }
        }

        /// <summary>
        /// Сокращает дистанцию, если на пути от опорной точки к камере есть геометрия. Бойцы, противники и
        /// бонусы не считаются препятствиями.
        /// </summary>
        private Vector3 ResolveCollision(Vector3 pivot, Vector3 desired)
        {
            Vector3 direction = desired - pivot;
            float distance = direction.magnitude;
            if (distance < 0.001f) return desired;
            direction /= distance;

            int count = Physics.RaycastNonAlloc(
                pivot, direction, _hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            float nearest = distance;
            for (int i = 0; i < count; i++)
            {
                Collider collider = _hits[i].collider;
                if (collider == null || IsCharacterCollider(collider)) continue;
                if (_hits[i].distance < nearest) nearest = _hits[i].distance;
            }

            if (nearest < distance)
            {
                return pivot + direction * Mathf.Max(MinCollisionDistance, nearest - 0.15f);
            }

            return desired;
        }

        /// <summary>Проверяет, принадлежит ли коллайдер игровой сущности, сквозь которую камера не должна упираться.</summary>
        private static bool IsCharacterCollider(Collider collider)
        {
            return collider.GetComponentInParent<Unit>() != null
                   || collider.GetComponentInParent<Enemy>() != null
                   || collider.GetComponentInParent<BuffPickup>() != null;
        }
    }
}
